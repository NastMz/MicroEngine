using System.Text.RegularExpressions;

namespace MicroEngine.Natives;

/// <summary>
/// Moves a manifest's pin to another upstream tag: the tag, version and commit, every download URL and folder that
/// names them, and every SHA-256, recomputed from the new downloads. The manifest's text is edited in place, so its
/// comments and layout stay; the result is validated like any manifest, the source archive's signature and recorded
/// commit are checked, and nothing is written when any of it fails. Nothing here names a library: what changes is read
/// from the manifest and its update policy.
/// </summary>
internal static class Updater
{
    /// <summary>What an update changed.</summary>
    public sealed record Result(string Library, string FromTag, string ToTag, string Version, string Commit, int Downloads, string? Signer);

    /// <summary>
    /// The version a tag stands for under the update policy: the pattern's group named <c>version</c> when it has one,
    /// otherwise its numeric groups joined with dots; null when the policy does not accept the tag.
    /// </summary>
    public static string? VersionOf(UpdatePolicy policy, string tag)
    {
        var match = new Regex(policy.TagPattern).Match(tag);
        if (!match.Success) return null;
        if (match.Groups["version"] is { Success: true } named) return named.Value;
        var numbers = match.Groups.Cast<Group>().Skip(1)
            .Where(g => g.Success && g.Value.Length > 0 && g.Value.All(char.IsAsciiDigit))
            .Select(g => g.Value).ToList();
        return numbers.Count > 0 ? string.Join('.', numbers) : null;
    }

    /// <summary>
    /// The tag a manifest was moved to without the rest of its pin (by a watcher that edits only the tag, such as
    /// Renovate): its tag stands for a version other than the manifest's. Null when tag and version agree.
    /// </summary>
    public static string? Pending(Manifest manifest) =>
        manifest.Upstream.Updates is { } policy && VersionOf(policy, manifest.Upstream.Tag) is { } version && version != manifest.Upstream.Version
            ? manifest.Upstream.Tag
            : null;

    /// <summary>
    /// The manifest's text with the old commit, tag and version replaced. Tag and version are replaced where they stand
    /// alone: not as part of a longer number (3.4.2 is not replaced inside 3.4.22).
    /// </summary>
    public static string Rewrite(string text, Upstream old, string tag, string version, string commit)
    {
        text = text.Replace(old.Commit, commit, StringComparison.Ordinal);
        text = Token(text, old.Tag, tag);
        return Token(text, old.Version, version);
    }

    static string Token(string text, string from, string to) =>
        from == to ? text : Regex.Replace(text, $@"(?<![\d.]){Regex.Escape(from)}(?!\d|\.\d)", to.Replace("$", "$$"));

    /// <summary>
    /// Every pinned download of a manifest in a fixed order (the source, its modules, then each runtime's official artifact), so the
    /// downloads of two versions of one manifest pair up.
    /// </summary>
    public static List<Download> Downloads(Manifest manifest) =>
        [manifest.Upstream.Source, .. manifest.Upstream.Modules, .. manifest.Runtimes.OrderBy(r => r.Key, StringComparer.Ordinal).Select(r => r.Value.Official).OfType<OfficialArtifact>()];

    /// <summary>
    /// Replaces each old SHA-256 with the hash of the download that took its place, in one pass so that no new hash is
    /// replaced again. One old hash (one file used by several runtimes) must become one new hash.
    /// </summary>
    public static string Rehash(string text, Manifest before, Manifest after, Func<string, string> sha256Of)
    {
        var (old, next) = (Downloads(before), Downloads(after));
        if (old.Count != next.Count) throw new NativesException("the update changed the number of downloads.");
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i < old.Count; i++)
        {
            var hash = sha256Of(next[i].Url);
            if (map.TryGetValue(old[i].Sha256, out var seen) && seen != hash)
                throw new NativesException($"{next[i].Url}: one pinned file of the old version became two different files ({seen}, {hash}).");
            map[old[i].Sha256] = hash;
        }
        return Regex.Replace(text, "(?<![0-9a-f])[0-9a-f]{64}(?![0-9a-f])", m => map.GetValueOrDefault(m.Value, m.Value));
    }

    /// <summary>
    /// Moves the manifest to <paramref name="tag"/>, which its update policy must accept. Downloads every new file (kept
    /// by its hash in the work folder), verifies the source archive's signature and recorded commit, and writes the
    /// manifest only when all of it holds.
    /// </summary>
    /// <param name="moduleCommit">The commit the upstream commit records at a submodule's path (repository, commit, path).</param>
    public static Result Update(Manifest manifest, string tag, string commit, Fetcher fetcher, string work, Func<string, string, string, string>? moduleCommit = null)
    {
        var policy = manifest.Upstream.Updates ?? throw new NativesException($"{manifest.Name} has no update policy (upstream.updates).");
        var version = VersionOf(policy, tag) ?? throw new NativesException($"{manifest.Name}: the update policy ({policy.TagPattern}) does not accept {tag}.");
        var path = Path.Combine(manifest.Directory, "native.json");
        var text = Rewrite(File.ReadAllText(path), manifest.Upstream, tag, version, commit);
        if (manifest.Upstream.Modules.Count > 0)
        {
            moduleCommit ??= Outdated.ModuleCommit;
            text = MoveModules(text, manifest.Upstream.Modules, m => moduleCommit(manifest.Upstream.Repository, commit, m.Path));
        }
        var moved = Parse(text, manifest.Directory);
        var hashes = new Dictionary<string, string>(StringComparer.Ordinal);
        text = Rehash(text, manifest, moved, url => hashes.TryGetValue(url, out var known) ? known : hashes[url] = fetcher.DownloadUnpinned(url).Sha256);
        var next = Parse(text, manifest.Directory);
        if (next.Upstream.Tag != tag || next.Upstream.Version != version || next.Upstream.Commit != commit)
            throw new NativesException($"{manifest.Name}: after the update the manifest pins {next.Upstream.Tag} {next.Upstream.Version} {next.Upstream.Commit}, not {tag} {version} {commit}.");
        var signer = VerifySource(next, fetcher, work);
        File.WriteAllText(path, text);
        return new(manifest.Name, manifest.Upstream.Tag, tag, version, commit, hashes.Count, signer);
    }

    /// <summary>Each module's commit replaced, wherever it appears (its commit, URL and folder), by the one <paramref name="next"/> gives.</summary>
    public static string MoveModules(string text, IEnumerable<SourceModule> modules, Func<SourceModule, string> next)
    {
        foreach (var module in modules)
        {
            var commit = next(module);
            if (!System.Text.RegularExpressions.Regex.IsMatch(commit, "^[0-9a-f]{40}$")) throw new NativesException($"module {module.Path}: '{commit}' is not a commit id.");
            text = text.Replace(module.Commit, commit, StringComparison.Ordinal);
        }
        return text;
    }

    /// <summary>The source archive's signature (when the manifest names one) and its recorded commit (when it has one).</summary>
    public static string? VerifySource(Manifest manifest, Fetcher fetcher, string work)
    {
        var source = manifest.Upstream.Source;
        string? signer = null;
        if (source.Signature is { } signature)
        {
            var archive = fetcher.Download(source);
            var sig = fetcher.DownloadUnpinned(signature.Url).Path;
            signer = Signatures.Verify(archive, sig, Path.Combine(manifest.Directory, signature.Keys), signature.Fingerprints);
        }
        new Builder(manifest, Toolchains.Load(), fetcher, work).Sources();
        return signer;
    }

    static Manifest Parse(string text, string directory)
    {
        var temp = Path.Combine(directory, $"native.json.{Guid.NewGuid():N}.tmp");
        File.WriteAllText(temp, text);
        try { return Manifest.Load(temp); }
        finally { File.Delete(temp); }
    }
}

/// <summary>Detached OpenPGP signatures, checked with gpg in a keyring that holds only the manifest's keys.</summary>
internal static class Signatures
{
    /// <summary>Returns the primary-key fingerprint that made the signature; throws unless it is one of <paramref name="fingerprints"/>.</summary>
    public static string Verify(string file, string signature, string keys, IReadOnlyCollection<string> fingerprints)
    {
        if (!File.Exists(keys)) throw new NativesException($"{keys}: the signing keys are missing.");
        var gpg = Tools.Gpg();
        // gpg puts sockets in its home, and a Unix socket path has a limit of about 100 bytes: macOS's temporary folder
        // (/var/folders/...) is too long for it, so on Unix the home goes under /tmp.
        var home = Path.Combine(OperatingSystem.IsWindows() ? Path.GetTempPath() : "/tmp", "ng-" + Guid.NewGuid().ToString("N")[..12]);
        Directory.CreateDirectory(home);
        try
        {
            string P(string path) => Argument(gpg, path);
            string[] common = ["--homedir", P(home), "--batch", "--no-tty", "--no-autostart"];
            Shell.Run(gpg, [.. common, "--quiet", "--import", P(keys)], capture: true);
            var (code, output) = Shell.Capture(gpg, [.. common, "--status-fd", "1", "--verify", P(signature), P(file)]);
            var signers = SignersOf(output);
            // Every signature in the file must verify: one made with a key the manifest does not hold fails, so a new
            // upstream key is a reviewed change to the manifest's keys, never accepted on its own.
            if (code != 0 || signers.Count == 0)
                throw new NativesException($"{Path.GetFileName(file)}: the signature {Path.GetFileName(signature)} does not verify with the manifest's keys.\n{output}".TrimEnd());
            if (signers.FirstOrDefault(s => !fingerprints.Contains(s, StringComparer.OrdinalIgnoreCase)) is { } stranger)
                throw new NativesException($"{Path.GetFileName(file)}: signed by {stranger}, which is not one of the manifest's fingerprints ({string.Join(", ", fingerprints)}).");
            return string.Join(", ", signers);
        }
        finally
        {
            try { Directory.Delete(home, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    /// <summary>A path as gpg takes it: Git for Windows' gpg is an MSYS program, which takes /c/x for C:\x.</summary>
    public static string Argument(string gpg, string path)
    {
        var msys = OperatingSystem.IsWindows() && File.Exists(Path.Combine(Path.GetDirectoryName(gpg) ?? "", "msys-2.0.dll"));
        return msys && path.Length > 2 && path[1] == ':' ? "/" + char.ToLowerInvariant(path[0]) + path[2..].Replace('\\', '/') : path;
    }

    /// <summary>The primary-key fingerprints of gpg's VALIDSIG status lines (their last field), one per valid signature.</summary>
    public static List<string> SignersOf(string status) =>
        status.Split('\n').Select(l => l.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .Where(f => f.Length >= 3 && f[0] == "[GNUPG:]" && f[1] == "VALIDSIG")
            .Select(f => f[^1].ToUpperInvariant()).ToList();
}

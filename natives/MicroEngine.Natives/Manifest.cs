using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace MicroEngine.Natives;

/// <summary>
/// One native library as data (natives/&lt;library&gt;/native.json). Nothing in the driver names a library: a new library
/// or a new version is a change to a manifest. Unknown properties are rejected, so a misspelt key never passes silently.
/// </summary>
internal sealed record Manifest
{
    public required string Name { get; init; }
    public required Upstream Upstream { get; init; }
    public required PackageInfo Package { get; init; }
    public required Dictionary<string, RuntimeEntry> Runtimes { get; init; }
    /// <summary>How the library's C# bindings are generated from its headers (NATIVES-1 §6.3); none when it has no bindings.</summary>
    public BindingsSpec? Bindings { get; init; }
    /// <summary>C sources built next to the library and bound by the same generator (NATIVES-1 §6.4).</summary>
    public CompanionSpec? Companion { get; init; }
    /// <summary>What the validation gates run besides the generic checks: smoke calls and the library's own tests (NATIVES-1 §6.5).</summary>
    public TestsSpec? Tests { get; init; }

    /// <summary>The folder that holds native.json; set by <see cref="Load"/>.</summary>
    [JsonIgnore] public string Directory { get; init; } = "";

    internal static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
    };

    public static Manifest Load(string path)
    {
        var full = Path.GetFullPath(path);
        if (System.IO.Directory.Exists(full)) full = Path.Combine(full, "native.json");
        Manifest manifest;
        try
        {
            manifest = JsonSerializer.Deserialize<Manifest>(File.ReadAllText(full), Json)
                ?? throw new NativesException($"{full}: empty manifest.");
        }
        catch (JsonException e)
        {
            throw new NativesException($"{full}: {e.Message}");
        }
        manifest = manifest with { Directory = Path.GetDirectoryName(full)! };
        var errors = manifest.Validate();
        if (errors.Count > 0) throw new NativesException($"{full}:\n  " + string.Join("\n  ", errors));
        return manifest;
    }

    /// <summary>Finds natives/&lt;name&gt;/native.json above the current directory, or takes a path.</summary>
    public static Manifest Find(string nameOrPath)
    {
        if (File.Exists(nameOrPath) || System.IO.Directory.Exists(nameOrPath) && File.Exists(Path.Combine(nameOrPath, "native.json")))
            return Load(nameOrPath);
        return Load(Path.Combine(Repository.NativesRoot(), nameOrPath, "native.json"));
    }

    public RuntimeEntry Runtime(string rid) =>
        Runtimes.TryGetValue(rid, out var entry)
            ? entry
            : throw new NativesException($"{Name} has no runtime {rid} (it has: {string.Join(", ", Runtimes.Keys)}).");

    public List<string> Validate()
    {
        var errors = new List<string>();
        if (!Regex.IsMatch(Name, "^[a-z0-9][a-z0-9-]*$")) errors.Add($"name '{Name}' must be lower case letters, digits and dashes.");
        if (!Regex.IsMatch(Upstream.Commit, "^[0-9a-f]{40}$")) errors.Add("upstream.commit must be a full 40-character commit id.");
        CheckDownload(errors, "upstream.source", Upstream.Source);
        if (Upstream.Source.Root is { } root && (root.Contains("..") || Path.IsPathRooted(root))) errors.Add("upstream.source.root must be a relative path.");
        if (Upstream.Source.Signature is { } signature)
        {
            if (!Uri.TryCreate(signature.Url, UriKind.Absolute, out var sigUri) || sigUri.Scheme is not ("https" or "file"))
                errors.Add("upstream.source.signature.url must be an absolute https (or file) URL.");
            if (signature.Keys.Contains("..") || Path.IsPathRooted(signature.Keys)) errors.Add("upstream.source.signature.keys must be a path inside the manifest's folder.");
            else if (!File.Exists(Path.Combine(Directory, signature.Keys))) errors.Add($"upstream.source.signature.keys: {signature.Keys} does not exist.");
            if (signature.Fingerprints.Count == 0) errors.Add("upstream.source.signature.fingerprints is empty.");
            foreach (var f in signature.Fingerprints)
                if (!Regex.IsMatch(f, "^[0-9A-F]{40}$")) errors.Add($"upstream.source.signature.fingerprints: '{f}' must be 40 upper-case hex digits.");
        }
        var modulePaths = new HashSet<string>(StringComparer.Ordinal);
        foreach (var module in Upstream.Modules)
        {
            var at = $"upstream.modules.{module.Path}";
            if (module.Path.Length == 0 || module.Path.Contains("..") || module.Path.Contains('\\') || Path.IsPathRooted(module.Path) || module.Path.EndsWith('/'))
                errors.Add($"{at}: the path must be a relative folder of the sources, with forward slashes.");
            if (!modulePaths.Add(module.Path)) errors.Add($"{at}: the same path twice.");
            if (!Regex.IsMatch(module.Commit, "^[0-9a-f]{40}$")) errors.Add($"{at}.commit must be a full 40-character commit id.");
            if (!module.Url.Contains(module.Commit, StringComparison.Ordinal)) errors.Add($"{at}.url must name the module's commit, so an update that moves the commit moves the download.");
            CheckDownload(errors, at, module);
            if (module.Root is { } moduleRoot && (moduleRoot.Contains("..") || Path.IsPathRooted(moduleRoot))) errors.Add($"{at}.root must be a relative path.");
        }
        if (Upstream.Updates is { } updates)
        {
            try
            {
                var regex = new Regex(updates.TagPattern);
                if (!regex.IsMatch(Upstream.Tag)) errors.Add($"upstream.updates.tagPattern does not match the pinned tag {Upstream.Tag}.");
            }
            catch (ArgumentException e) { errors.Add($"upstream.updates.tagPattern: {e.Message}"); }
        }
        if (!Regex.IsMatch(Package.Id, @"^[A-Za-z0-9][A-Za-z0-9.]*$")) errors.Add($"package.id '{Package.Id}' is not a valid package id.");
        if (Package.AndroidBind is { } transforms && !File.Exists(Path.Combine(Directory, transforms)))
            errors.Add($"package.androidBind: {transforms} does not exist.");
        if (Runtimes.Count == 0) errors.Add("runtimes is empty.");
        foreach (var (rid, entry) in Runtimes)
        {
            var at = $"runtimes.{rid}";
            if (!Rids.Families.ContainsKey(rid)) errors.Add($"{at}: unknown runtime (known: {string.Join(", ", Rids.Families.Keys)}).");
            if ((entry.Official is null) == (entry.Build is null)) { errors.Add($"{at}: exactly one of 'official' or 'build' is needed."); continue; }
            if (entry.Official is { } official)
            {
                CheckDownload(errors, $"{at}.official", official);
                CheckFiles(errors, $"{at}.official.files", official.Files);
            }
            if (entry.Build is { } build)
            {
                if (!Toolchains.Known.Contains(build.Toolchain)) errors.Add($"{at}.build.toolchain '{build.Toolchain}' is not one of {string.Join(", ", Toolchains.Known)}.");
                CheckFiles(errors, $"{at}.build.outputs", build.Outputs);
                if (build.Project is { } project)
                {
                    if (project.Contains("..") || Path.IsPathRooted(project)) errors.Add($"{at}.build.project must be a relative path inside the library's folder.");
                    else if (!File.Exists(Path.Combine(Directory, project, "CMakeLists.txt"))) errors.Add($"{at}.build.project: {project}/CMakeLists.txt does not exist.");
                }
                foreach (var t in build.Targets.Where(t => !System.Text.RegularExpressions.Regex.IsMatch(t, "^[A-Za-z0-9_.+-]+$")))
                    errors.Add($"{at}.build.targets: '{t}' is not a CMake target name.");
                foreach (var d in build.Disabled)
                    if (string.IsNullOrWhiteSpace(d.Reason)) errors.Add($"{at}.build.disabled: {d.Option} has no reason (a capability is disabled only for a technical reason).");
                foreach (var option in build.Options.Keys.Intersect(build.Disabled.Select(d => d.Option)))
                    errors.Add($"{at}.build: {option} is both in options and disabled.");
            }
        }
        if (Bindings is { } bindings) bindings.Validate(errors);
        if (Companion is { } companion)
        {
            if (Bindings is null) errors.Add("companion: a companion needs bindings.");
            companion.Validate(errors, this);
        }
        if (Tests is { } tests)
        {
            if (Bindings is null && tests.Smoke.Count > 0) errors.Add("tests.smoke: smoke calls need bindings.");
            tests.Validate(errors, this);
        }
        return errors;
    }

    static void CheckDownload(List<string> errors, string at, Download download)
    {
        if (!Uri.TryCreate(download.Url, UriKind.Absolute, out var uri) || uri.Scheme is not ("https" or "file"))
            errors.Add($"{at}.url must be an absolute https (or file) URL.");
        if (!Regex.IsMatch(download.Sha256, "^[0-9a-f]{64}$")) errors.Add($"{at}.sha256 must be 64 lower-case hex digits.");
    }

    static void CheckFiles(List<string> errors, string at, Dictionary<string, string> files)
    {
        if (files.Count == 0) errors.Add($"{at} is empty.");
        foreach (var (name, source) in files)
        {
            if (name.Contains('/') || name.Contains('\\') || name is "." or ".." or "LICENSE.txt" or "SHA256SUMS" or "build.json")
                errors.Add($"{at}: '{name}' must be a plain file or folder name, not a reserved one.");
            if (source.Split("!/").Any(p => p.Contains("..") || Path.IsPathRooted(p)))
                errors.Add($"{at}.{name}: '{source}' must be relative and stay inside the archive.");
        }
    }
}

internal sealed record Upstream
{
    public required string Repository { get; init; }
    public required string Version { get; init; }
    public required string Tag { get; init; }
    public required string Commit { get; init; }
    public required SourceDownload Source { get; init; }
    /// <summary>
    /// The Git submodules the sources need, each pinned to the commit the upstream commit records for its path: an
    /// archive of a commit leaves submodule folders empty, so each is downloaded and extracted into its path.
    /// </summary>
    public List<SourceModule> Modules { get; init; } = [];
    /// <summary>The licence file, relative to the source root; copied next to every runtime's files.</summary>
    public required string License { get; init; }
    public UpdatePolicy? Updates { get; init; }
}

/// <summary>Which upstream tags are candidates for an update: every numeric group of the pattern is compared in order.</summary>
internal sealed record UpdatePolicy
{
    public required string TagPattern { get; init; }
    public string? Note { get; init; }
}

internal record Download
{
    public required string Url { get; init; }
    public required string Sha256 { get; init; }
}

internal sealed record SourceDownload : Download
{
    /// <summary>The folder inside the archive that holds the sources, when it has one.</summary>
    public string? Root { get; init; }
    /// <summary>A file in the source root that records the commit the archive was made from; checked when given.</summary>
    public string? CommitFile { get; init; }
    /// <summary>The archive's detached OpenPGP signature, checked by `natives fetch` and `natives update`.</summary>
    public SourceSignature? Signature { get; init; }
}

/// <summary>
/// One Git submodule of the sources: its folder, its repository and the commit the upstream commit records there, and
/// an archive of that commit (the URL names the commit). `natives update` reads the new commit of each path from the
/// upstream repository.
/// </summary>
internal sealed record SourceModule : Download
{
    /// <summary>The submodule's folder, relative to the source root (forward slashes).</summary>
    public required string Path { get; init; }
    public required string Repository { get; init; }
    public required string Commit { get; init; }
    /// <summary>The folder inside the archive that holds the module, when it has one.</summary>
    public string? Root { get; init; }
}

/// <summary>A detached signature of the source archive and the keys allowed to make it.</summary>
internal sealed record SourceSignature
{
    public required string Url { get; init; }
    /// <summary>Armored public keys, relative to the manifest's folder, imported into a keyring of their own.</summary>
    public required string Keys { get; init; }
    /// <summary>The primary-key fingerprints a valid signature may come from.</summary>
    public required List<string> Fingerprints { get; init; }
}

internal sealed record OfficialArtifact : Download
{
    /// <summary>Output name → path inside the archive; "a.zip!/b" reaches into an archive inside the archive.</summary>
    public required Dictionary<string, string> Files { get; init; }
    /// <summary>The licence inside the archive; when absent, the one in the pinned sources is used.</summary>
    public string? License { get; init; }
}

internal sealed record RuntimeEntry
{
    public OfficialArtifact? Official { get; init; }
    public BuildRecipe? Build { get; init; }
}

internal sealed record BuildRecipe
{
    /// <summary>The platform's toolchain (see <see cref="Toolchains.Known"/>); never a library's.</summary>
    public required string Toolchain { get; init; }
    public string BuildType { get; init; } = "Release";
    /// <summary>
    /// A CMake project in the manifest's folder that builds the runtime instead of the sources' own CMakeLists (a
    /// library whose shipped binary links a companion with the library, for example). The pinned sources reach it as
    /// NATIVES_SOURCE_DIR; outputs are paths in its build tree.
    /// </summary>
    public string? Project { get; init; }
    /// <summary>CMake cache settings that are not capabilities (static or shared, tests, install rules).</summary>
    public Dictionary<string, string> Options { get; init; } = [];
    /// <summary>Capabilities switched off, each with the technical reason; passed as -D&lt;option&gt;=OFF.</summary>
    public List<DisabledOption> Disabled { get; init; } = [];
    /// <summary>System packages the build needs inside a container toolchain (headers of optional backends).</summary>
    public List<string> Packages { get; init; } = [];
    /// <summary>
    /// The CMake targets to build, when the outputs need only some of the project's (a compiler whose project also
    /// builds tools nothing ships); empty builds the default targets.
    /// </summary>
    public List<string> Targets { get; init; } = [];
    /// <summary>Output name → path inside the build tree.</summary>
    public required Dictionary<string, string> Outputs { get; init; }
}

internal sealed record DisabledOption
{
    public required string Option { get; init; }
    public required string Reason { get; init; }
}

internal sealed record PackageInfo
{
    /// <summary>Prefix of the native packages; one package per platform family is made from it.</summary>
    public required string Id { get; init; }
    public required string Description { get; init; }
    public required string License { get; init; }
    /// <summary>
    /// The binding transforms (Metadata.xml, relative to native.json) with which the Android package binds the library's
    /// Java archive to C#, so an app's classes can derive from the library's; without it the archive is only included.
    /// </summary>
    public string? AndroidBind { get; init; }
    /// <summary>
    /// Whether the generated bindings are a package of their own (<see cref="Id"/>, depending on the Desktop and Browser
    /// packages) that engine packages consume; otherwise the bindings project is not packable.
    /// </summary>
    public bool BindingsPackage { get; init; }
}

internal sealed class NativesException(string message) : Exception(message);

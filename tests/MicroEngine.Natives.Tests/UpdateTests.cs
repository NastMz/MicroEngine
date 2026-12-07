using System.IO.Compression;

namespace MicroEngine.Natives.Tests;

/// <summary>
/// `natives update` against a simulated upstream: a local Git repository with a tag per release and, per release, a
/// source archive that records its commit and an official runtime archive, all reached through file:// URLs.
/// </summary>
[TestClass]
public sealed class UpdateTests
{
    string _dir = "";

    [TestInitialize]
    public void Setup()
    {
        _dir = Path.Combine(Path.GetTempPath(), "natives-update-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (!Directory.Exists(_dir)) return;
        foreach (var file in Directory.EnumerateFiles(_dir, "*", SearchOption.AllDirectories)) File.SetAttributes(file, FileAttributes.Normal);
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { }
    }

    static string Git(string cwd, params string[] args) =>
        Shell.Run("git", ["-c", "user.name=Test", "-c", "user.email=test@example.org", "-c", "commit.gpgsign=false", "-c", "tag.gpgsign=false", .. args], cwd, capture: true).Trim();

    string Repo => Path.Combine(_dir, "upstream");
    string Releases => Path.Combine(_dir, "releases");
    string Work => Path.Combine(_dir, "work");
    string ManifestPath => Path.Combine(_dir, "natives", "demo", "native.json");

    /// <summary>Tags v&lt;version&gt; (the first lightweight, the rest annotated) and makes each release's archives.</summary>
    Dictionary<string, string> Upstream(params string[] versions)
    {
        Directory.CreateDirectory(Repo);
        Directory.CreateDirectory(Releases);
        Git(Repo, "init", "-q");
        var commits = new Dictionary<string, string>();
        for (var i = 0; i < versions.Length; i++)
        {
            var version = versions[i];
            File.WriteAllText(Path.Combine(Repo, "version.txt"), version);
            Git(Repo, "add", "version.txt");
            Git(Repo, "commit", "-q", "-m", $"release {version}");
            if (i == 0) Git(Repo, "tag", $"v{version}");
            else Git(Repo, "tag", "-a", "-m", $"release {version}", $"v{version}");
            commits[version] = Git(Repo, "rev-parse", "HEAD");
            Release(version, commits[version]);
        }
        return commits;
    }

    void Release(string version, string recordedCommit)
    {
        Zip(Path.Combine(Releases, $"demo-{version}.zip"), ($"demo-{version}/LICENSE", $"licence of {version}"), ($"demo-{version}/.git-hash", recordedCommit + "\n"));
        Zip(Path.Combine(Releases, $"demo-{version}-win.zip"), ("bin/demo.dll", $"binary of {version}"));
    }

    static void Zip(string path, params (string Name, string Text)[] entries)
    {
        if (File.Exists(path)) File.Delete(path);
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
        foreach (var (name, text) in entries)
            using (var writer = new StreamWriter(zip.CreateEntry(name).Open())) writer.Write(text);
    }

    string Url(string file) => new Uri(Path.Combine(Releases, file)).AbsoluteUri;
    string Sha(string file) => Hashing.Sha256File(Path.Combine(Releases, file));

    Manifest Pin(string version, string commit, string? tag = null, (string Path, string Repository, string Commit)[]? modules = null)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ManifestPath)!);
        var moduleList = modules is null ? "" : ", \"modules\": [ " + string.Join(", ", modules.Select(m =>
            $$"""{ "path": "{{m.Path}}", "repository": "{{m.Repository}}", "commit": "{{m.Commit}}", "url": "{{Url($"module-{m.Commit}.zip")}}", "sha256": "{{Sha($"module-{m.Commit}.zip")}}", "root": "module-{{m.Commit}}" }""")) + " ]";
        File.WriteAllText(ManifestPath, $$"""
            {
              // demo {{version}}, from its releases.
              "name": "demo",
              "upstream": {
                "repository": "{{new Uri(Repo).AbsoluteUri}}",
                "version": "{{version}}",
                "tag": "{{tag ?? "v" + version}}",
                "commit": "{{commit}}",
                "source": { "url": "{{Url($"demo-{version}.zip")}}", "sha256": "{{Sha($"demo-{version}.zip")}}", "root": "demo-{{version}}", "commitFile": ".git-hash" }{{moduleList}},
                "license": "LICENSE",
                "updates": { "tagPattern": "^v(\\d+)\\.(\\d+)\\.(\\d+)$" }
              },
              "package": { "id": "Demo.Native", "description": "Demo.", "license": "MIT" },
              "runtimes": {
                "win-x64": { "official": { "url": "{{Url($"demo-{version}-win.zip")}}", "sha256": "{{Sha($"demo-{version}-win.zip")}}", "files": { "demo.dll": "bin/demo.dll" } } }
              }
            }
            """);
        return Manifest.Load(ManifestPath);
    }

    [TestMethod]
    public void TheVersionOfATagIsReadThroughThePolicy()
    {
        Assert.AreEqual("3.4.22", Updater.VersionOf(new UpdatePolicy { TagPattern = @"^release-(3)\.(\d*[02468])\.(\d+)$" }, "release-3.4.22"));
        Assert.IsNull(Updater.VersionOf(new UpdatePolicy { TagPattern = @"^release-(3)\.(\d*[02468])\.(\d+)$" }, "release-3.5.0"));
        Assert.AreEqual("2024.1", Updater.VersionOf(new UpdatePolicy { TagPattern = @"^vulkan-sdk-(?<version>(\d+)\.(\d+))$" }, "vulkan-sdk-2024.1"));
    }

    [TestMethod]
    public void TagVersionAndCommitAreReplacedOnlyWhereTheyStandAlone()
    {
        var old = new Upstream { Repository = "r", Version = "3.4.2", Tag = "v3.4.2", Commit = new string('a', 40), License = "L", Source = new SourceDownload { Url = "u", Sha256 = "s" } };
        var text = $"v3.4.2 3.4.2 3.4.22 13.4.2 3.4.2.1 demo-3.4.2.zip {new string('a', 40)}";
        Assert.AreEqual($"v3.6.0 3.6.0 3.4.22 13.4.2 3.4.2.1 demo-3.6.0.zip {new string('b', 40)}", Updater.Rewrite(text, old, "v3.6.0", "3.6.0", new string('b', 40)));
    }

    [TestMethod]
    public void ASimulatedReleaseIsPinnedWithItsHashesAndCommit()
    {
        var commits = Upstream("1.2.0", "1.3.0");
        var manifest = Pin("1.2.0", commits["1.2.0"]);
        var newer = Outdated.Newer(manifest, Outdated.RemoteTags(manifest.Upstream.Repository));
        CollectionAssert.AreEqual(new[] { "v1.3.0" }, newer);
        var commit = Outdated.RemoteCommit(manifest.Upstream.Repository, "v1.3.0");
        Assert.AreEqual(commits["1.3.0"], commit, "an annotated tag resolves to its commit, not to the tag object");

        var result = Updater.Update(manifest, "v1.3.0", commit, new Fetcher(Work), Work);

        Assert.AreEqual(("v1.2.0", "v1.3.0", 2), (result.FromTag, result.ToTag, result.Downloads));
        var updated = Manifest.Load(ManifestPath);
        Assert.AreEqual(("1.3.0", "v1.3.0", commits["1.3.0"]), (updated.Upstream.Version, updated.Upstream.Tag, updated.Upstream.Commit));
        Assert.AreEqual((Url("demo-1.3.0.zip"), Sha("demo-1.3.0.zip"), "demo-1.3.0"), (updated.Upstream.Source.Url, updated.Upstream.Source.Sha256, updated.Upstream.Source.Root));
        var official = updated.Runtime("win-x64").Official!;
        Assert.AreEqual((Url("demo-1.3.0-win.zip"), Sha("demo-1.3.0-win.zip")), (official.Url, official.Sha256));
        StringAssert.Contains(File.ReadAllText(ManifestPath), "// demo 1.3.0, from its releases.", "comments are kept");
        Assert.IsEmpty(Outdated.Newer(updated, Outdated.RemoteTags(updated.Upstream.Repository)));
    }

    [TestMethod]
    public void ATagMovedAloneIsCompletedForThatTag()
    {
        var commits = Upstream("1.2.0", "1.3.0");
        var manifest = Pin("1.2.0", commits["1.2.0"], tag: "v1.3.0");
        Assert.AreEqual("v1.3.0", Updater.Pending(manifest));
        Assert.IsNull(Updater.Pending(Pin("1.2.0", commits["1.2.0"])));

        Updater.Update(Pin("1.2.0", commits["1.2.0"], tag: "v1.3.0"), "v1.3.0", commits["1.3.0"], new Fetcher(Work), Work);

        var updated = Manifest.Load(ManifestPath);
        Assert.AreEqual(("1.3.0", Url("demo-1.3.0.zip"), Sha("demo-1.3.0-win.zip")), (updated.Upstream.Version, updated.Upstream.Source.Url, updated.Runtime("win-x64").Official!.Sha256));
        Assert.IsNull(Updater.Pending(updated));
    }

    [TestMethod]
    public void ASourceArchiveThatRecordsAnotherCommitIsRefusedAndNothingIsWritten()
    {
        var commits = Upstream("1.2.0", "1.3.0");
        Release("1.3.0", commits["1.2.0"]);
        var manifest = Pin("1.2.0", commits["1.2.0"]);
        var before = File.ReadAllText(ManifestPath);

        var e = Assert.ThrowsExactly<NativesException>(() => Updater.Update(manifest, "v1.3.0", commits["1.3.0"], new Fetcher(Work), Work));

        StringAssert.Contains(e.Message, $"the sources record commit {commits["1.2.0"]}");
        Assert.AreEqual(before, File.ReadAllText(ManifestPath));
    }

    [TestMethod]
    public void ATagThePolicyDoesNotAcceptIsRefused()
    {
        var commits = Upstream("1.2.0");
        var e = Assert.ThrowsExactly<NativesException>(() => Updater.Update(Pin("1.2.0", commits["1.2.0"]), "nightly", commits["1.2.0"], new Fetcher(Work), Work));
        StringAssert.Contains(e.Message, "does not accept nightly");
    }

    [TestMethod]
    public void OneFileOfTheOldVersionMustStayOneFile()
    {
        var commits = Upstream("1.2.0");
        var manifest = Pin("1.2.0", commits["1.2.0"]);
        var text = File.ReadAllText(ManifestPath);
        var hashes = new Dictionary<string, string> { [manifest.Upstream.Source.Url] = new('c', 64), [manifest.Runtime("win-x64").Official!.Url] = new('d', 64) };
        // Both downloads pinned to one file: their new files must be one file too.
        var shared = Manifest.Load(Rewritten(text.Replace(manifest.Runtime("win-x64").Official!.Sha256, manifest.Upstream.Source.Sha256)));
        var e = Assert.ThrowsExactly<NativesException>(() => Updater.Rehash(text, shared, shared, url => hashes[url]));
        StringAssert.Contains(e.Message, "became two different files");
    }

    [TestMethod]
    public void AnUpdateMovesEachSubmoduleToTheCommitTheNewTagRecords()
    {
        // The module: its own repository with two commits, each with an archive named after it.
        var moduleRepo = Path.Combine(_dir, "module");
        Directory.CreateDirectory(moduleRepo);
        Git(moduleRepo, "init", "-q");
        var moduleCommits = new List<string>();
        foreach (var text in new[] { "module one", "module two" })
        {
            File.WriteAllText(Path.Combine(moduleRepo, "module.txt"), text);
            Git(moduleRepo, "add", "module.txt");
            Git(moduleRepo, "commit", "-q", "-m", text);
            var commit = Git(moduleRepo, "rev-parse", "HEAD");
            moduleCommits.Add(commit);
            Directory.CreateDirectory(Releases);
            Zip(Path.Combine(Releases, $"module-{commit}.zip"), ($"module-{commit}/module.txt", text));
        }
        // The upstream records the first module commit at 1.2.0 and the second at 1.3.0 (gitlinks, as a submodule does).
        Directory.CreateDirectory(Repo);
        Git(Repo, "init", "-q");
        var commits = new Dictionary<string, string>();
        foreach (var (version, recorded) in new[] { ("1.2.0", moduleCommits[0]), ("1.3.0", moduleCommits[1]) })
        {
            File.WriteAllText(Path.Combine(Repo, "version.txt"), version);
            Git(Repo, "add", "version.txt");
            Git(Repo, "update-index", "--add", "--cacheinfo", $"160000,{recorded},external/module");
            Git(Repo, "commit", "-q", "-m", $"release {version}");
            Git(Repo, "tag", $"v{version}");
            commits[version] = Git(Repo, "rev-parse", "HEAD");
            Release(version, commits[version]);
        }
        Assert.AreEqual(moduleCommits[1], Outdated.ModuleCommit(new Uri(Repo).AbsoluteUri, commits["1.3.0"], "external/module"));

        var manifest = Pin("1.2.0", commits["1.2.0"], modules: [("external/module", new Uri(moduleRepo).AbsoluteUri, moduleCommits[0])]);
        var result = Updater.Update(manifest, "v1.3.0", commits["1.3.0"], new Fetcher(Work), Work);

        Assert.AreEqual(3, result.Downloads, "the source, the module and the official runtime");
        var module = Manifest.Load(ManifestPath).Upstream.Modules.Single();
        Assert.AreEqual((moduleCommits[1], Url($"module-{moduleCommits[1]}.zip"), Sha($"module-{moduleCommits[1]}.zip"), $"module-{moduleCommits[1]}"),
            (module.Commit, module.Url, module.Sha256, module.Root));
        var sources = new Builder(Manifest.Load(ManifestPath), Toolchains.Load(), new Fetcher(Work), Work).Sources();
        Assert.AreEqual("module two", File.ReadAllText(Path.Combine(sources, "external", "module", "module.txt")), "the module is extracted into its folder");
        Assert.AreEqual("licence of 1.3.0", File.ReadAllText(Path.Combine(sources, "LICENSE")));
    }

    string Rewritten(string text)
    {
        File.WriteAllText(ManifestPath, text);
        return ManifestPath;
    }

    /// <summary>
    /// Fixtures/signatures holds two throwaway ed25519 test keys (public parts only) and detached signatures of the
    /// seven bytes "sources": a.sig by key A, ab.sig by A and B. Committed rather than generated, because making keys
    /// needs a gpg-agent, which CI runners cannot always start; verifying does not.
    /// </summary>
    const string KeyA = "1EC498110E522F5E5617373262EDA170D3C80928";
    const string KeyB = "50F7B01F7D01DBABDE346FEFC53F78E3A14E54B7";

    static string Fixture(string name) => Path.Combine(AppContext.BaseDirectory, "Fixtures", "signatures", name);

    [TestMethod]
    public void EverySignatureMustComeFromTheManifestsKeys()
    {
        try { Tools.Gpg(); }
        catch (NativesException) { Assert.Inconclusive("gpg is not installed."); return; }
        var file = Path.Combine(_dir, "archive.tar.gz");
        File.WriteAllText(file, "sources");
        var (keysA, keysAb, byA, byAb) = (Fixture("a.asc"), Fixture("ab.asc"), Fixture("a.sig"), Fixture("ab.sig"));

        Assert.AreEqual(KeyA, Signatures.Verify(file, byA, keysA, [KeyA]));
        Assert.AreEqual($"{KeyA}, {KeyB}", Signatures.Verify(file, byAb, keysAb, [KeyA, KeyB]));
        StringAssert.Contains(Assert.ThrowsExactly<NativesException>(() => Signatures.Verify(file, byAb, keysA, [KeyA])).Message, "does not verify",
            "a second signature by a key the manifest does not hold fails");
        StringAssert.Contains(Assert.ThrowsExactly<NativesException>(() => Signatures.Verify(file, byAb, keysAb, [KeyA])).Message, $"signed by {KeyB}");
        File.WriteAllText(file, "sources, changed");
        StringAssert.Contains(Assert.ThrowsExactly<NativesException>(() => Signatures.Verify(file, byA, keysA, [KeyA])).Message, "does not verify");
    }

    [TestMethod]
    public void VerifiedSignersAreReadFromGpgStatus()
    {
        const string status = """
            [GNUPG:] NEWSIG
            [GNUPG:] GOODSIG 30A59377A7763BE6 Someone <s@example.org>
            [GNUPG:] VALIDSIG 1528635D8053A57F77D1E08630A59377A7763BE6 2026-12-01 1796140972 0 4 0 17 2 00 1528635D8053A57F77D1E08630A59377A7763BE6
            [GNUPG:] ERRSIG D913FE7D4B61D39B 1 8 00 1793728953 9 0900104363B4C9D4223DE149D913FE7D4B61D39B
            """;
        CollectionAssert.AreEqual(new[] { "1528635D8053A57F77D1E08630A59377A7763BE6" }, Signatures.SignersOf(status));
    }
}

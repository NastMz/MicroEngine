using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace MicroEngine.Natives.Tests;

[TestClass]
public sealed class DriverTests
{
    static readonly string Empty64 = new('a', 64);
    string _dir = "";

    [TestInitialize]
    public void Setup()
    {
        _dir = Path.Combine(Path.GetTempPath(), "natives-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    // A minimal valid manifest; runtimes are given as JSON text.
    static string ManifestJson(string runtimes, string extra = "") => $$"""
        {
          "name": "demo",
          "upstream": {
            "repository": "https://example.org/demo.git",
            "version": "1.2.0",
            "tag": "v1.2.0",
            "commit": "{{new string('0', 40)}}",
            "source": { "url": "https://example.org/demo-1.2.0.tar.gz", "sha256": "{{Empty64}}" },
            "license": "LICENSE",
            "updates": { "tagPattern": "^v(\\d+)\\.(\\d+)\\.(\\d+)$" }{{extra}}
          },
          "package": { "id": "Demo.Native", "description": "Demo.", "license": "MIT" },
          "runtimes": { {{runtimes}} }
        }
        """;

    const string Official = """
        "win-x64": { "official": { "url": "https://example.org/demo-win.zip", "sha256": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "files": { "demo.dll": "bin/demo.dll" } } }
        """;

    Manifest Write(string json)
    {
        var dir = Path.Combine(_dir, "demo");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "native.json"), json);
        return Manifest.Load(dir);
    }

    string Fails(string json)
    {
        var e = Assert.ThrowsExactly<NativesException>(() => Write(json));
        return e.Message;
    }

    [TestMethod]
    public void TheRepositoryManifestsAndToolchainsAreValid()
    {
        var manifests = Directory.GetDirectories(Repository.NativesRoot()).Where(d => File.Exists(Path.Combine(d, "native.json"))).ToList();
        Assert.IsNotEmpty(manifests);
        foreach (var dir in manifests) Assert.IsEmpty(Manifest.Load(dir).Validate(), dir);
        Assert.IsTrue(Toolchains.Load().LinuxContainer.Image.Contains("@sha256:"), "the Linux image is pinned by digest");
    }

    [TestMethod]
    public void AValidManifestLoads()
    {
        var manifest = Write(ManifestJson(Official));
        Assert.AreEqual("demo", manifest.Name);
        Assert.AreEqual("bin/demo.dll", manifest.Runtime("win-x64").Official!.Files["demo.dll"]);
    }

    [TestMethod]
    public void AnUnknownPropertyIsRejected() =>
        StringAssert.Contains(Fails(ManifestJson(Official, ", \"tagpattern\": \"x\"")), "tagpattern");

    [TestMethod]
    public void ADisabledCapabilityNeedsAReason()
    {
        var build = """
            "linux-x64": { "build": { "toolchain": "linux-container", "disabled": [ { "option": "DEMO_AUDIO", "reason": " " } ], "outputs": { "libdemo.so": "libdemo.so" } } }
            """;
        StringAssert.Contains(Fails(ManifestJson(build)), "DEMO_AUDIO has no reason");
    }

    [TestMethod]
    public void HashesRuntimesAndToolchainsAreChecked()
    {
        StringAssert.Contains(Fails(ManifestJson(Official.Replace(new string('b', 64), "B" + new string('b', 63)))), "sha256 must be 64 lower-case hex digits");
        StringAssert.Contains(Fails(ManifestJson(Official.Replace("win-x64", "win-x86"))), "unknown runtime");
        StringAssert.Contains(Fails(ManifestJson("""
            "linux-x64": { "build": { "toolchain": "gcc-on-my-machine", "outputs": { "a.so": "a.so" } } }
            """)), "is not one of");
        StringAssert.Contains(Fails(ManifestJson("""
            "linux-x64": { "build": { "toolchain": "linux-container", "outputs": { "a.so": "../../etc/passwd" } } }
            """)), "must be relative");
        StringAssert.Contains(Fails(ManifestJson("\"win-x64\": { }")), "exactly one of 'official' or 'build'");
    }

    static string Module(string path, string commit, string? url = null) => $$"""
        , "modules": [ { "path": "{{path}}", "repository": "https://example.org/module.git", "commit": "{{commit}}", "url": "{{url ?? $"https://example.org/module/{commit}.tar.gz"}}", "sha256": "{{new string('d', 64)}}" } ]
        """;

    [TestMethod]
    public void ASubmoduleIsARelativeFolderPinnedToACommitItsUrlNames()
    {
        var commit = new string('1', 40);
        Assert.HasCount(1, Write(ManifestJson(Official, Module("external/module", commit))).Upstream.Modules);
        StringAssert.Contains(Fails(ManifestJson(Official, Module("../outside", commit))), "must be a relative folder");
        StringAssert.Contains(Fails(ManifestJson(Official, Module("external\\\\module", commit))), "must be a relative folder");
        StringAssert.Contains(Fails(ManifestJson(Official, Module("external/module", "main"))), "full 40-character commit id");
        StringAssert.Contains(Fails(ManifestJson(Official, Module("external/module", commit, "https://example.org/module/latest.tar.gz"))), "must name the module's commit");
    }

    [TestMethod]
    public void ABuiltRuntimesKeyChangesWithItsSubmodules()
    {
        const string build = """
            "linux-x64": { "build": { "toolchain": "linux-container", "outputs": { "libdemo.so": "libdemo.so" } } }
            """;
        var key = Builder(Write(ManifestJson(build, Module("external/module", new string('1', 40))))).Key("linux-x64");
        Assert.AreNotEqual(key, Builder(Write(ManifestJson(build, Module("external/module", new string('1', 40)).Replace(new string('d', 64), new string('e', 64))))).Key("linux-x64"));
        Assert.AreNotEqual(key, Builder(Write(ManifestJson(build))).Key("linux-x64"));
        // An official artifact is not built from the sources: their modules do not change its key.
        Assert.AreEqual(Builder(Write(ManifestJson(Official))).Key("win-x64"), Builder(Write(ManifestJson(Official, Module("external/module", new string('1', 40))))).Key("win-x64"));
    }

    [TestMethod]
    public void TheUpdatePatternMustMatchThePinnedTag() =>
        StringAssert.Contains(Fails(ManifestJson(Official).Replace("\"tag\": \"v1.2.0\"", "\"tag\": \"release-1.2.0\"")), "does not match the pinned tag");

    [TestMethod]
    public void AKeyChangesWithEveryInputOfTheBytes()
    {
        var builder = Builder(Write(ManifestJson(Official)));
        var key = builder.Key("win-x64");
        Assert.AreEqual(key, builder.Key("win-x64"));
        StringAssert.StartsWith(key, "demo-win-x64-000000000000-");
        Assert.AreNotEqual(key, Builder(Write(ManifestJson(Official.Replace("bin/demo.dll", "bin/x64/demo.dll")))).Key("win-x64"));
        Assert.AreNotEqual(key, Builder(Write(ManifestJson(Official.Replace(new string('b', 64), new string('c', 64))))).Key("win-x64"));
    }

    Builder Builder(Manifest manifest) => new(manifest, Toolchains.Load(), new Fetcher(_dir), _dir);

    [TestMethod]
    public void DisabledCapabilitiesBecomeOffSettingsAfterTheOptions()
    {
        var recipe = new BuildRecipe
        {
            Toolchain = "emscripten",
            Options = new() { ["DEMO_SHARED"] = "OFF" },
            Disabled = [new DisabledOption { Option = "DEMO_THREADS", Reason = "single-threaded runtime" }],
            Outputs = new() { ["demo.a"] = "libdemo.a" },
        };
        CollectionAssert.AreEqual(new[] { "-DDEMO_SHARED=OFF", "-DDEMO_THREADS=OFF" }, Natives.Builder.CacheEntries(recipe));
    }

    [TestMethod]
    public void ADownloadWhoseHashDiffersIsRefusedAndNotKept()
    {
        var file = Path.Combine(_dir, "payload.bin");
        File.WriteAllText(file, "payload");
        var fetcher = new Fetcher(Path.Combine(_dir, "work"));
        var good = fetcher.Download(new OfficialArtifact { Url = new Uri(file).AbsoluteUri, Sha256 = Hashing.Sha256File(file), Files = [] });
        Assert.AreEqual("payload", File.ReadAllText(good));
        var e = Assert.ThrowsExactly<NativesException>(() => fetcher.Download(new OfficialArtifact { Url = new Uri(file).AbsoluteUri, Sha256 = Empty64, Files = [] }));
        StringAssert.Contains(e.Message, "nothing was kept");
        Assert.IsFalse(Directory.Exists(Path.Combine(_dir, "work", "downloads", Empty64)) && Directory.EnumerateFiles(Path.Combine(_dir, "work", "downloads", Empty64)).Any());
    }

    [TestMethod]
    public void APathReachesIntoAnArchiveInsideAnArchive()
    {
        var inner = Path.Combine(_dir, "inner.aar");
        using (var zip = ZipFile.Open(inner, ZipArchiveMode.Create))
            using (var writer = new StreamWriter(zip.CreateEntry("libs/x86_64/libdemo.so").Open()))
                writer.Write("elf");
        var outer = Path.Combine(_dir, "outer.zip");
        using (var zip = ZipFile.Open(outer, ZipArchiveMode.Create)) zip.CreateEntryFromFile(inner, "demo.aar");
        var fetcher = new Fetcher(Path.Combine(_dir, "work"));
        var extracted = fetcher.Extract(outer);
        Assert.AreEqual("elf", File.ReadAllText(fetcher.Resolve(extracted, "demo.aar!/libs/x86_64/libdemo.so")));
        Assert.IsTrue(File.Exists(fetcher.Resolve(extracted, "demo.aar")));
        StringAssert.Contains(Assert.ThrowsExactly<NativesException>(() => fetcher.Resolve(extracted, "demo.aar!/libs/arm64/libdemo.so")).Message, "is not in the archive");
    }

    [TestMethod]
    public void ChecksumsFindChangedMissingAndUnlistedFiles()
    {
        var dir = Path.Combine(_dir, "out");
        Directory.CreateDirectory(Path.Combine(dir, "Demo.framework"));
        File.WriteAllText(Path.Combine(dir, "demo.dll"), "a");
        File.WriteAllText(Path.Combine(dir, "Demo.framework", "Demo"), "b");
        var sums = Checksums.Write(dir);
        CollectionAssert.AreEqual(new[] { "Demo.framework/Demo", "demo.dll" }, sums.Keys.ToArray());
        Assert.IsEmpty(Checksums.Verify(dir));
        File.WriteAllText(Path.Combine(dir, "demo.dll"), "changed");
        File.WriteAllText(Path.Combine(dir, "stray.txt"), "c");
        File.Delete(Path.Combine(dir, "Demo.framework", "Demo"));
        CollectionAssert.AreEquivalent(new[] { "demo.dll", "Demo.framework/Demo", "stray.txt" }, Checksums.Verify(dir));
    }

    [TestMethod]
    public void TheNewestGlibcAnElfLibraryNeedsIsFound()
    {
        var elf = Path.Combine(_dir, "libdemo.so");
        File.WriteAllBytes(elf, [0x7F, .. "ELF"u8, 0, .. "GLIBC_2.2.5\0GLIBC_2.34\0GLIBC_2.17\0"u8]);
        Assert.AreEqual(new Version(2, 34), Natives.Builder.RequiredGlibc(elf));
        var other = Path.Combine(_dir, "demo.dll");
        File.WriteAllBytes(other, [.. "MZ GLIBC_2.40"u8]);
        Assert.IsNull(Natives.Builder.RequiredGlibc(other));
    }

    [TestMethod]
    public void OnlyNewerTagsTheUpdatePolicyAcceptsAreOffered()
    {
        var manifest = Write(ManifestJson(Official).Replace(@"^v(\\d+)\\.(\\d+)\\.(\\d+)$", @"^v(\\d+)\\.(\\d*[02468])\\.(\\d+)$"));
        var tags = new[] { "v1.2.0", "v1.2.10", "v1.2.9", "v1.3.0", "v1.4.0", "v1.10.1", "v0.9.0", "nightly", "v2.0.0-rc1" };
        CollectionAssert.AreEqual(new[] { "v1.10.1", "v1.4.0", "v1.2.10", "v1.2.9" }, Outdated.Newer(manifest, tags));
    }

    [TestMethod]
    public void PackagedFilesThatDotNetDoesNotFindGetAnItem()
    {
        var targets = Packer.Targets([
            new("a", "runtimes/win-x64/native/demo.dll", null, "win-x64"),
            new("b", "runtimes/browser-wasm/native/demo.a", "NativeFileReference", "browser-wasm"),
            new("c", "runtimes/ios-arm64/native/Demo.framework", "NativeReference", "ios-arm64"),
            new("d", "android/demo.aar", "AndroidLibrary", null, " Bind=\"false\""),
        ]);
        Assert.DoesNotContain("demo.dll", targets);
        StringAssert.Contains(targets, "<NativeFileReference Include=\"$(MSBuildThisFileDirectory)../runtimes/browser-wasm/native/demo.a\" />");
        StringAssert.Contains(targets, "Condition=\"&apos;$(RuntimeIdentifier)&apos; == &apos;ios-arm64&apos;\"");
        StringAssert.Contains(targets, "Kind=\"Framework\"");
        StringAssert.Contains(targets, "<AndroidLibrary Include=\"$(MSBuildThisFileDirectory)../android/demo.aar\" Bind=\"false\" />");
    }

    [TestMethod]
    public void AFileWithoutAnExtensionKeepsItsNameInThePackage()
    {
        // NuGet reads a PackagePath without an extension as a folder: runtimes/linux-x64/native/tool would pack the
        // executable as native/tool/tool, where nothing looks for it.
        var tool = Path.Combine(_dir, "tool");
        File.WriteAllText(tool, "#!/bin/sh");
        var items = Packer.Items([new(tool, "runtimes/linux-x64/native/tool", null, "linux-x64"), new(tool + ".so", "runtimes/linux-x64/native/libdemo.so", null, "linux-x64")]);
        StringAssert.Contains(items, "PackagePath=\"runtimes/linux-x64/native/\"");
        StringAssert.Contains(items, "PackagePath=\"runtimes/linux-x64/native/libdemo.so\"");
    }

    [TestMethod]
    public void AnAndroidArchiveWithBindingMetadataIsBoundInTheApp()
    {
        var targets = Packer.Targets([
            new("d", "android/demo.aar", "AndroidLibrary", null, " Bind=\"true\""),
            new("m", "android/Metadata.xml", "TransformFile", null),
        ]);
        StringAssert.Contains(targets, "<AndroidLibrary Include=\"$(MSBuildThisFileDirectory)../android/demo.aar\" Bind=\"true\" />");
        StringAssert.Contains(targets, "<TransformFile Include=\"$(MSBuildThisFileDirectory)../android/Metadata.xml\" />");
        Assert.AreEqual(2, Regex.Matches(targets, "&apos;\\$\\(TargetPlatformIdentifier\\)&apos; == &apos;android&apos;").Count, "both items only in Android builds");
    }

    [TestMethod]
    public void AShallowFrameworkKeepsOnlyWhatAnAppEmbeds()
    {
        var framework = Path.Combine(_dir, "Demo.framework");
        foreach (var folder in new[] { "Headers", "CMake", "_CodeSignature", "en.lproj" }) Directory.CreateDirectory(Path.Combine(framework, folder));
        foreach (var file in new[] { "Demo", "Info.plist", "default.metallib", "README.md", "INSTALL.md", "LICENSE.txt", "Headers/demo.h", "en.lproj/strings" })
            File.WriteAllText(Path.Combine(framework, file), file);
        MicroEngine.Natives.Builder.TrimFramework(framework);
        var left = Directory.EnumerateFileSystemEntries(framework, "*", SearchOption.AllDirectories)
            .Select(p => Path.GetRelativePath(framework, p).Replace('\\', '/')).Order().ToList();
        CollectionAssert.AreEqual(new[] { "Demo", "default.metallib", "en.lproj", "en.lproj/strings", "Info.plist" }.Order().ToList(), left);
    }

    [TestMethod]
    public void AnIosStaticArchiveIsForceLoadedIntoTheApp()
    {
        var targets = Packer.Targets([new("a", "runtimes/ios-arm64/native/libdemo.a", "NativeReference", "ios-arm64")]);
        StringAssert.Contains(targets, "<NativeReference Include=\"$(MSBuildThisFileDirectory)../runtimes/ios-arm64/native/libdemo.a\" Kind=\"Static\" ForceLoad=\"true\" />");
        Assert.DoesNotContain("Framework", targets);
    }

    const string ProjectRecipe = """
        "linux-x64": { "build": { "toolchain": "linux-container", "project": "wrapper", "outputs": { "libdemo.so": "libdemo.so" } } }
        """;

    [TestMethod]
    public void AProjectRecipeIsAFolderOfTheLibraryWithItsOwnCMakeLists()
    {
        StringAssert.Contains(Fails(ManifestJson(ProjectRecipe)), "wrapper/CMakeLists.txt does not exist");
        StringAssert.Contains(Fails(ManifestJson(ProjectRecipe.Replace("\"wrapper\"", "\"../wrapper\""))), "must be a relative path inside");
        Directory.CreateDirectory(Path.Combine(_dir, "demo", "wrapper"));
        File.WriteAllText(Path.Combine(_dir, "demo", "wrapper", "CMakeLists.txt"), "project(demo C)\n");
        var manifest = Write(ManifestJson(ProjectRecipe));
        Assert.AreEqual("wrapper", manifest.Runtime("linux-x64").Build!.Project);
        var key = Builder(manifest).Key("linux-x64");
        File.WriteAllText(Path.Combine(_dir, "demo", "wrapper", "CMakeLists.txt"), "project(demo C)\r\n");
        Assert.AreEqual(key, Builder(manifest).Key("linux-x64"), "line endings of a checkout do not change the key");
        File.WriteAllText(Path.Combine(_dir, "demo", "wrapper", "CMakeLists.txt"), "project(demo C CXX)\n");
        Assert.AreNotEqual(key, Builder(manifest).Key("linux-x64"), "a change to the project changes the key");
    }

    [TestMethod]
    public void TheDriverNamesNoLibrary()
    {
        var names = Directory.GetDirectories(Repository.NativesRoot()).Where(d => File.Exists(Path.Combine(d, "native.json")))
            .Select(d => Manifest.Load(d)).SelectMany(m => new[] { m.Name, m.Package.Id }).ToList();
        var source = new StringBuilder();
        foreach (var file in Directory.GetFiles(Path.Combine(Repository.NativesRoot(), "MicroEngine.Natives"), "*.cs")) source.Append(File.ReadAllText(file));
        foreach (var name in names)
            Assert.IsFalse(Regex.IsMatch(source.ToString(), $@"\b{Regex.Escape(name)}\b", RegexOptions.IgnoreCase), $"the driver mentions {name}");
    }
}

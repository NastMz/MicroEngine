using System.Text;
using System.Text.RegularExpressions;

namespace MicroEngine.Natives;

/// <summary>
/// Produces artifacts/natives/&lt;library&gt;/&lt;rid&gt;: the runtime's files (taken from an official artifact or built from
/// the pinned sources), the library's licence, SHA256SUMS and build.json (key, revision, toolchain).
/// </summary>
internal sealed class Builder(Manifest manifest, Toolchains toolchains, Fetcher fetcher, string work)
{
    public const string Record = "build.json";

    /// <summary>
    /// The cache key of one runtime: every input that decides its bytes (the driver's sources, the pinned revision and
    /// archives, the runtime's recipe, the toolchain's identity). CI reuses a cached runtime exactly when it is equal.
    /// </summary>
    public string Key(string rid)
    {
        var entry = manifest.Runtime(rid);
        var inputs = new
        {
            driver = Hashing.Driver(),
            library = manifest.Name,
            commit = manifest.Upstream.Commit,
            source = entry.Build is null ? null : manifest.Upstream.Source.Sha256,
            modules = entry.Build is null || manifest.Upstream.Modules.Count == 0 ? null : manifest.Upstream.Modules.Select(m => new { m.Path, m.Sha256 }).ToList(),
            license = manifest.Upstream.License,
            rid,
            entry,
            toolchain = entry.Build is { } build ? toolchains.Describe(build.Toolchain) : null,
            companion = CompanionInputs(rid),
            project = entry.Build?.Project is { } project ? ProjectInputs(project) : null,
        };
        return $"{manifest.Name}-{rid}-{manifest.Upstream.Commit[..12]}-{Hashing.Sha256(JsonText.Canonical(inputs))[..16]}";
    }

    /// <summary>Makes the runtime's output unless it is already there with the same key and intact files.</summary>
    public string Make(string rid, bool force = false)
    {
        var entry = manifest.Runtime(rid);
        var key = Key(rid);
        var output = Repository.Output(manifest.Name, rid);
        if (!force && IsCurrent(output, key))
        {
            Console.Error.WriteLine($"{manifest.Name} {rid}: up to date ({key}).");
            return output;
        }
        var stage = output + ".tmp";
        if (Directory.Exists(stage)) Directory.Delete(stage, recursive: true);
        Directory.CreateDirectory(stage);
        string? toolchain = null;
        List<string>? packages = null;
        if (entry.Official is { } official) Acquire(official, stage);
        else
        {
            var build = entry.Build!;
            toolchain = toolchains.Describe(build.Toolchain);
            packages = Compile(rid, build, stage);
            // A recipe with a project of its own builds and links the companion itself.
            if (manifest.Companion is { } companion && companion.Runtimes.Contains(rid) && build.Project is null) BuildCompanion(companion, rid, build, stage);
        }
        if (!File.Exists(Path.Combine(stage, "LICENSE.txt"))) File.Copy(Path.Combine(Sources(), manifest.Upstream.License), Path.Combine(stage, "LICENSE.txt"));
        CheckGlibc(stage);
        var sums = Checksums.Write(stage);
        var record = new BuildRecord(key, manifest.Name, manifest.Upstream.Version, manifest.Upstream.Tag, manifest.Upstream.Commit, rid,
            entry.Official is not null ? "official" : "build", entry.Official?.Url, toolchain, packages, sums);
        File.WriteAllText(Path.Combine(stage, Record), JsonText.Write(record));
        if (Directory.Exists(output)) Directory.Delete(output, recursive: true);
        Directory.Move(stage, output);
        Console.Error.WriteLine($"{manifest.Name} {rid}: {output} ({key}).");
        return output;
    }

    public static bool IsCurrent(string output, string key)
    {
        var path = Path.Combine(output, Record);
        if (!File.Exists(path)) return false;
        var record = System.Text.Json.JsonSerializer.Deserialize<BuildRecord>(File.ReadAllText(path), Manifest.Json);
        return record?.Key == key && Checksums.Verify(output).Count == 0;
    }

    void Acquire(OfficialArtifact official, string stage)
    {
        var extracted = fetcher.Extract(fetcher.Download(official));
        foreach (var (name, source) in official.Files)
        {
            Fetcher.Copy(fetcher.Resolve(extracted, source), Path.Combine(stage, name));
            if (name.EndsWith(".framework", StringComparison.OrdinalIgnoreCase) && !Directory.Exists(Path.Combine(stage, name, "Versions")))
                TrimFramework(Path.Combine(stage, name));
        }
        if (official.License is { } license) Fetcher.Copy(fetcher.Resolve(extracted, license), Path.Combine(stage, "LICENSE.txt"));
    }

    /// <summary>
    /// What an app embeds of a shallow (iOS) framework: its binary, Info.plist and resources. Headers, CMake files,
    /// documents and the upstream signature are for building against it, and codesign refuses to sign an app whose
    /// framework holds them in its root ("unsealed contents present in the bundle root").
    /// </summary>
    internal static void TrimFramework(string framework)
    {
        foreach (var dir in new[] { "Headers", "PrivateHeaders", "Modules", "CMake", "_CodeSignature" })
            if (Directory.Exists(Path.Combine(framework, dir))) Directory.Delete(Path.Combine(framework, dir), recursive: true);
        foreach (var file in Directory.GetFiles(framework))
            if (Path.GetExtension(file).Equals(".md", StringComparison.OrdinalIgnoreCase) || Path.GetFileName(file).StartsWith("LICENSE", StringComparison.OrdinalIgnoreCase))
                File.Delete(file);
    }

    /// <summary>
    /// The pinned sources, extracted, with their commit checked when the archive records it. With submodules, a tree of
    /// its own (work/sources/&lt;hash of every archive&gt;) holds the sources with each module extracted into its folder.
    /// </summary>
    public string Sources()
    {
        var source = manifest.Upstream.Source;
        var extracted = fetcher.Extract(fetcher.Download(source));
        var root = source.Root is null ? extracted : Path.Combine(extracted, source.Root);
        if (source.CommitFile is { } commitFile)
        {
            var recorded = File.ReadAllText(Path.Combine(root, commitFile)).Trim();
            if (recorded != manifest.Upstream.Commit)
                throw new NativesException($"the sources record commit {recorded}; the manifest pins {manifest.Upstream.Commit}.");
        }
        return manifest.Upstream.Modules.Count == 0 ? root : WithModules(root);
    }

    string WithModules(string root)
    {
        var modules = manifest.Upstream.Modules;
        var id = Hashing.Sha256(string.Join(' ', modules.Select(m => $"{m.Path} {m.Sha256}").Prepend(manifest.Upstream.Source.Sha256)))[..16];
        var tree = Path.Combine(work, "sources", $"{manifest.Name}-{id}");
        var done = Path.Combine(tree, ".complete");
        if (File.Exists(done)) return tree;
        if (Directory.Exists(tree)) Directory.Delete(tree, recursive: true);
        Fetcher.Copy(root, tree);
        foreach (var module in modules)
        {
            var extracted = fetcher.Extract(fetcher.Download(module));
            var from = module.Root is null ? extracted : Path.Combine(extracted, module.Root);
            if (!Directory.Exists(from)) throw new NativesException($"module {module.Path}: {module.Root} is not in its archive.");
            var into = Path.Combine(tree, module.Path);
            if (Directory.Exists(into) && Directory.EnumerateFileSystemEntries(into).Any())
                throw new NativesException($"module {module.Path}: the sources already have files there; a module's folder is empty in an archive of the upstream commit.");
            Fetcher.Copy(from, into);
        }
        File.WriteAllText(done, "");
        return tree;
    }

    List<string>? Compile(string rid, BuildRecipe build, string stage)
    {
        var sources = Sources();
        var tree = Path.Combine(work, "build", manifest.Name, rid);
        if (Directory.Exists(tree)) Directory.Delete(tree, recursive: true);
        Directory.CreateDirectory(tree);
        var project = build.Project is { } p ? Path.Combine(manifest.Directory, p) : null;
        var defines = CacheEntries(build);
        if (project is not null && build.Toolchain != "linux-container") defines.Add($"-DNATIVES_SOURCE_DIR={Slash(sources)}");
        var cmake = Tools.CMake();
        var flags = PrefixMaps(Slash(sources), project is null ? null : Slash(project));
        switch (build.Toolchain)
        {
            case "emscripten":
                BuildEmscripten(project ?? sources, tree, build, defines, flags);
                break;
            case "linux-container":
                return BuildInContainer(sources, project, tree, build, defines, stage);
            case "msvc":
                if (!toolchains.Msvc.Platforms.TryGetValue(rid, out var platform)) throw new NativesException($"toolchains.json has no msvc platform for {rid}.");
                Shell.Run(cmake, ["-S", Slash(project ?? sources), "-B", Slash(tree), "-A", platform, .. defines]);
                Shell.Run(cmake, ["--build", Slash(tree), "--config", build.BuildType, "--parallel", .. Targets(build)]);
                break;
            case "android-ndk":
            {
                var ndk = toolchains.AndroidNdk;
                if (!ndk.Abis.TryGetValue(rid, out var abi)) throw new NativesException($"toolchains.json has no Android ABI for {rid}.");
                Shell.Run(cmake, ["-S", Slash(project ?? sources), "-B", Slash(tree), "-G", "Ninja", $"-DCMAKE_MAKE_PROGRAM={Slash(Tools.Ninja())}",
                    $"-DCMAKE_TOOLCHAIN_FILE={Slash(Path.Combine(ndk.Root(), "build", "cmake", "android.toolchain.cmake"))}",
                    $"-DANDROID_ABI={abi}", $"-DANDROID_PLATFORM=android-{ndk.Platform}", "-DANDROID_SUPPORT_FLEXIBLE_PAGE_SIZES=ON",
                    $"-DCMAKE_BUILD_TYPE={build.BuildType}", $"-DCMAKE_C_FLAGS={flags}", $"-DCMAKE_CXX_FLAGS={flags}", .. defines]);
                Shell.Run(cmake, ["--build", Slash(tree), .. Targets(build)]);
                break;
            }
            case "apple":
            {
                var apple = toolchains.Apple;
                if (!apple.DeploymentTargets.TryGetValue(rid, out var target)) throw new NativesException($"toolchains.json has no Apple deployment target for {rid}.");
                var arch = rid.EndsWith("-x64", StringComparison.Ordinal) ? "x86_64" : "arm64";
                List<string> system = rid.StartsWith("ios", StringComparison.Ordinal)
                    ? ["-DCMAKE_SYSTEM_NAME=iOS", $"-DCMAKE_OSX_SYSROOT={(rid.StartsWith("iossimulator", StringComparison.Ordinal) ? "iphonesimulator" : "iphoneos")}"]
                    : [];
                var env = apple.Environment();
                Shell.Run(cmake, ["-S", Slash(project ?? sources), "-B", Slash(tree), .. system, $"-DCMAKE_OSX_ARCHITECTURES={arch}",
                    $"-DCMAKE_OSX_DEPLOYMENT_TARGET={target}", $"-DCMAKE_BUILD_TYPE={build.BuildType}",
                    $"-DCMAKE_C_FLAGS={flags}", $"-DCMAKE_CXX_FLAGS={flags}", .. defines], env: env);
                // A job count, because --parallel alone gives Make unlimited jobs: building a large project (an LLVM
                // fork) that way starves a macOS runner until it stops answering.
                Shell.Run(cmake, ["--build", Slash(tree), "--config", build.BuildType, "--parallel", Environment.ProcessorCount.ToString(System.Globalization.CultureInfo.InvariantCulture), .. Targets(build)], env: env);
                break;
            }
            default:
                throw new NativesException($"toolchain {build.Toolchain} cannot build here.");
        }
        foreach (var (name, path) in build.Outputs) Fetcher.Copy(Path.Combine(tree, path), Path.Combine(stage, name));
        return null;
    }

    /// <summary>A recipe's own project, by content: a change to it changes the key.</summary>
    object ProjectInputs(string project)
    {
        var dir = Path.Combine(manifest.Directory, project);
        return Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal)
            .ToDictionary(f => Path.GetRelativePath(dir, f).Replace('\\', '/'), f => Hashing.Sha256(File.ReadAllText(f).ReplaceLineEndings("\n")));
    }

    /// <summary>The companion's sources and header, by content, when the runtime builds it.</summary>
    object? CompanionInputs(string rid) => manifest.Companion is { } c && c.Runtimes.Contains(rid)
        ? new { c.Library, files = c.Sources.Append(c.Header).ToDictionary(f => f, f => Hashing.Sha256File(Path.Combine(manifest.Directory, f))) }
        : null;

    /// <summary>
    /// Builds the companion's C sources against the library's headers into a static library of its own, named after
    /// the companion (its imports' library name), next to the library's files.
    /// </summary>
    void BuildCompanion(CompanionSpec companion, string rid, BuildRecipe build, string stage)
    {
        if (build.Toolchain != "emscripten") throw new NativesException($"a companion is built with Emscripten only; {rid} uses {build.Toolchain}.");
        var project = Path.Combine(work, "build", manifest.Name, rid + "-companion");
        if (Directory.Exists(project)) Directory.Delete(project, recursive: true);
        Directory.CreateDirectory(project);
        var include = Path.Combine(Sources(), manifest.Bindings!.Include);
        // The companion's files are copied next to the generated project: paths in the build are the same everywhere.
        foreach (var file in companion.Sources.Append(companion.Header))
        {
            var target = Path.Combine(project, "src", file);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(Path.Combine(manifest.Directory, file), target);
        }
        var header = Path.GetDirectoryName(companion.Header) is { Length: > 0 } folder ? $"src/{Slash(folder)}" : "src";
        File.WriteAllText(Path.Combine(project, "CMakeLists.txt"), $"""
            cmake_minimum_required(VERSION 3.16)
            project(companion C)
            add_library(companion STATIC {string.Join(' ', companion.Sources.Select(f => $"\"src/{Slash(f)}\""))})
            target_include_directories(companion PRIVATE "{Slash(include)}" "{header}")
            set_target_properties(companion PROPERTIES OUTPUT_NAME "{companion.Library}" PREFIX "" SUFFIX ".a")

            """);
        var tree = Path.Combine(project, "build");
        BuildEmscripten(project, tree, build with { Options = [], Disabled = [], Targets = [] }, [], PrefixMaps(Slash(project), null));
        Fetcher.Copy(Path.Combine(tree, companion.Library + ".a"), Path.Combine(stage, companion.Library + ".a"));
    }

    /// <summary>`--target` and the recipe's targets, or nothing when it builds the project's default targets.</summary>
    internal static List<string> Targets(BuildRecipe build) => build.Targets.Count == 0 ? [] : ["--target", .. build.Targets];

    /// <summary>-D settings: the recipe's options, then every disabled capability as OFF.</summary>
    internal static List<string> CacheEntries(BuildRecipe build) =>
        [.. build.Options.Select(o => $"-D{o.Key}={o.Value}"), .. build.Disabled.Select(d => $"-D{d.Option}=OFF")];

    internal void BuildEmscripten(string sources, string tree, BuildRecipe build, List<string> defines, string flags)
    {
        var (sdk, node, python, cache) = toolchains.Emscripten.Packs();
        var exe = OperatingSystem.IsWindows() ? ".exe" : "";
        var env = new Dictionary<string, string?>
        {
            ["DOTNET_EMSCRIPTEN_LLVM_ROOT"] = Path.Combine(sdk, "bin"),
            ["DOTNET_EMSCRIPTEN_BINARYEN_ROOT"] = sdk,
            ["DOTNET_EMSCRIPTEN_NODE_JS"] = Path.Combine(node, "bin", "node" + exe),
            ["EM_CACHE"] = Path.Combine(cache, "emscripten", "cache"),
            ["EM_FROZEN_CACHE"] = "1",
            ["PYTHONUTF8"] = "1",
            ["PATH"] = string.Join(Path.PathSeparator, Path.Combine(sdk, "bin"), Path.Combine(sdk, "emscripten"), Environment.GetEnvironmentVariable("PATH")),
        };
        if (python is not null)
        {
            env["EMSDK_PYTHON"] = Path.Combine(python, "python" + exe);
            env["PYTHONPATH"] = python;
            env["PYTHONHOME"] = null;
        }
        var cmake = Tools.CMake();
        Shell.Run(cmake, [
            "-S", Slash(sources), "-B", Slash(tree), "-G", "Ninja", $"-DCMAKE_MAKE_PROGRAM={Slash(Tools.Ninja())}",
            $"-DCMAKE_TOOLCHAIN_FILE={Slash(Path.Combine(sdk, "emscripten", "cmake", "Modules", "Platform", "Emscripten.cmake"))}",
            $"-DCMAKE_BUILD_TYPE={build.BuildType}", $"-DCMAKE_C_FLAGS={flags}", $"-DCMAKE_CXX_FLAGS={flags}",
            .. defines], env: env);
        Shell.Run(cmake, ["--build", Slash(tree), .. Targets(build)], env: env);
    }

    List<string> BuildInContainer(string sources, string? project, string tree, BuildRecipe build, List<string> defines, string stage)
    {
        var container = toolchains.LinuxContainer;
        var script = new List<string>(container.Setup);
        if (build.Packages.Count > 0) script.Add(container.Install.Replace("{packages}", string.Join(' ', build.Packages.Select(Sh))));
        var flags = PrefixMaps("/src", project is null ? null : "/project");
        script.Add(string.Join(' ', new[] { "cmake", "-S", project is null ? "/src" : "/project", "-B", "/build", "-G", "Ninja", $"-DCMAKE_BUILD_TYPE={build.BuildType}",
            $"-DCMAKE_C_FLAGS={flags}", $"-DCMAKE_CXX_FLAGS={flags}" }.Concat(defines).Concat(project is null ? [] : ["-DNATIVES_SOURCE_DIR=/src"]).Select(Sh)));
        script.Add(string.Join(" ", new[] { "cmake", "--build", "/build" }.Concat(Targets(build)).Select(Sh)));
        // Copied inside the container with links followed: a library's versioned name and its links become one file.
        foreach (var (name, path) in build.Outputs) script.Add($"cp -RL {Sh("/build/" + path)} {Sh("/out/" + name)}");
        script.Add($"{container.PackageList} > /out/.packages");
        if (!OperatingSystem.IsWindows()) script.Add($"chown -R {Shell.Run("id", ["-u"], capture: true).Trim()}:{Shell.Run("id", ["-g"], capture: true).Trim()} /out /build");
        List<string> mounts = project is null ? [] : ["-v", $"{project}:/project:ro"];
        Shell.Run(Tools.Docker(), ["run", "--rm", "-v", $"{sources}:/src:ro", .. mounts, "-v", $"{tree}:/build", "-v", $"{stage}:/out",
            container.Image, "bash", "-euo", "pipefail", "-c", string.Join(" && ", script)]);
        var list = Path.Combine(stage, ".packages");
        var packages = File.ReadAllLines(list).Where(l => l.Length > 0).Order(StringComparer.Ordinal).ToList();
        File.Delete(list);
        return packages;
    }

    /// <summary>
    /// Builds the runtime's recipe again with the suite's options in a tree of its own and runs the suite's command in
    /// it, in the same container; throws with the output when the command fails.
    /// </summary>
    public string RunSuite(string rid, SuiteSpec suite)
    {
        var build = manifest.Runtime(rid).Build ?? throw new NativesException($"{rid} is not built by the driver; its tests cannot be built.");
        if (build.Toolchain != "linux-container") throw new NativesException($"{rid} builds with {build.Toolchain}; the driver runs tests in the Linux container only.");
        var sources = Sources();
        var tree = Path.Combine(work, "tests", manifest.Name, rid);
        if (Directory.Exists(tree)) Directory.Delete(tree, recursive: true);
        Directory.CreateDirectory(tree);
        var recipe = build with { Options = new Dictionary<string, string>(build.Options.Concat(suite.Options).GroupBy(o => o.Key).Select(g => g.Last())) };
        var container = toolchains.LinuxContainer;
        var script = new List<string>(container.Setup);
        if (build.Packages.Count > 0) script.Add(container.Install.Replace("{packages}", string.Join(' ', build.Packages.Select(Sh))));
        script.Add(string.Join(' ', new[] { "cmake", "-S", "/src", "-B", "/build", "-G", "Ninja", $"-DCMAKE_BUILD_TYPE={build.BuildType}" }
            .Concat(CacheEntries(recipe)).Select(Sh)));
        script.Add("cmake --build /build");
        script.Add("cd /build && " + string.Join(' ', suite.Environment.Select(e => $"{e.Key}={Sh(e.Value)}").Concat(suite.Command.Select(Sh))));
        var (code, log) = Shell.Capture(Tools.Docker(), ["run", "--rm", "-v", $"{sources}:/src:ro", "-v", $"{tree}:/build",
            container.Image, "bash", "-euo", "pipefail", "-c", string.Join(" && ", script)]);
        if (code != 0) throw new NativesException($"the tests failed (exit code {code}):\n{string.Join('\n', log.Trim().Split('\n').TakeLast(40))}");
        return log;
    }

    /// <summary>No build machine's path in the binaries: the sources and the recipe's project are mapped to fixed names.</summary>
    string PrefixMaps(string sources, string? project) =>
        $"-ffile-prefix-map={sources}={manifest.Name}" + (project is null ? "" : $" -ffile-prefix-map={project}={manifest.Name}-project");

    /// <summary>Linux libraries must not need a newer C library than the oldest MicroEngine supports.</summary>
    void CheckGlibc(string stage)
    {
        var floor = Version.Parse(toolchains.LinuxContainer.GlibcFloor);
        foreach (var file in Directory.EnumerateFiles(stage, "*", SearchOption.AllDirectories))
            if (RequiredGlibc(file) is { } needed && needed > floor)
                throw new NativesException($"{Path.GetFileName(file)} needs glibc {needed}; MicroEngine supports glibc {floor} and later.");
    }

    /// <summary>The newest GLIBC_x.y version an ELF file references, or null when it is not ELF or references none.</summary>
    internal static Version? RequiredGlibc(string file)
    {
        var bytes = File.ReadAllBytes(file);
        if (bytes.Length < 4 || bytes[0] != 0x7F || bytes[1] != (byte)'E' || bytes[2] != (byte)'L' || bytes[3] != (byte)'F') return null;
        return Regex.Matches(Encoding.Latin1.GetString(bytes), @"GLIBC_(\d+\.\d+(?:\.\d+)?)").Select(m => Version.Parse(m.Groups[1].Value)).DefaultIfEmpty().Max();
    }

    static string Slash(string path) => path.Replace('\\', '/');
    static string Sh(string s) => Regex.IsMatch(s, @"^[A-Za-z0-9_./=:+,-]+$") ? s : "'" + s.Replace("'", "'\\''") + "'";
}

internal sealed record BuildRecord(string Key, string Library, string Version, string Tag, string Commit, string Rid, string Kind,
    string? Artifact, string? Toolchain, List<string>? Packages, SortedDictionary<string, string> Files);

/// <summary>SHA256SUMS of a runtime's files, in the format sha256sum -c reads.</summary>
internal static class Checksums
{
    public const string File = "SHA256SUMS";

    public static SortedDictionary<string, string> Write(string dir)
    {
        var sums = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(dir, file).Replace('\\', '/');
            if (relative is File or Builder.Record) continue;
            sums[relative] = Hashing.Sha256File(file);
        }
        System.IO.File.WriteAllText(Path.Combine(dir, File), string.Concat(sums.Select(s => $"{s.Value}  {s.Key}\n")));
        return sums;
    }

    /// <summary>The files that are missing, changed or unlisted; empty when the folder matches its SHA256SUMS.</summary>
    public static List<string> Verify(string dir)
    {
        var path = Path.Combine(dir, File);
        if (!System.IO.File.Exists(path)) return [File];
        var problems = new List<string>();
        var listed = new HashSet<string>(StringComparer.Ordinal);
        foreach (var line in System.IO.File.ReadAllLines(path).Where(l => l.Length > 0))
        {
            var hash = line[..64];
            var name = line[66..];
            listed.Add(name);
            var file = Path.Combine(dir, name);
            if (!System.IO.File.Exists(file) || Hashing.Sha256File(file) != hash) problems.Add(name);
        }
        foreach (var file in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(dir, file).Replace('\\', '/');
            if (relative is not (File or Builder.Record) && !listed.Contains(relative)) problems.Add(relative);
        }
        return problems;
    }
}

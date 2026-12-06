using System.Text.Json;
using System.Text.RegularExpressions;

namespace MicroEngine.Natives;

/// <summary>
/// The platforms' toolchains, pinned in natives/toolchains.json where the platform allows it. A toolchain belongs to a
/// platform, never to a library: a library chooses one by name and adds data (options, packages).
/// </summary>
internal sealed record Toolchains
{
    /// <summary>The toolchains this driver can build with. More are added when a library needs them (NATIVES-1 §8).</summary>
    public static readonly string[] Known = ["linux-container", "emscripten", "msvc", "android-ndk", "apple"];

    public required LinuxContainer LinuxContainer { get; init; }
    public required EmscriptenToolchain Emscripten { get; init; }
    public required MsvcToolchain Msvc { get; init; }
    public required AndroidNdkToolchain AndroidNdk { get; init; }
    public required AppleToolchain Apple { get; init; }
    public required BindingsToolchain Bindings { get; init; }
    /// <summary>The CI runner image each toolchain builds on ("official" for runtimes taken from upstream's artifacts).</summary>
    public required Dictionary<string, string> Runners { get; init; }

    public string Runner(RuntimeEntry entry) =>
        Runners.TryGetValue(entry.Build?.Toolchain ?? "official", out var runner)
            ? runner : throw new NativesException($"toolchains.json has no runner for {entry.Build?.Toolchain ?? "official"}.");

    public static Toolchains Load()
    {
        var path = Path.Combine(Repository.NativesRoot(), "toolchains.json");
        try
        {
            return JsonSerializer.Deserialize<Toolchains>(File.ReadAllText(path), Manifest.Json)
                ?? throw new NativesException($"{path}: empty.");
        }
        catch (JsonException e) { throw new NativesException($"{path}: {e.Message}"); }
    }

    /// <summary>What identifies a toolchain in a cache key: pinned identities and the versions of tools found here.</summary>
    public string Describe(string toolchain) => toolchain switch
    {
        "linux-container" => $"image {LinuxContainer.Image}; setup {string.Join(" && ", LinuxContainer.Setup)}; glibc <= {LinuxContainer.GlibcFloor}",
        "emscripten" => $"emscripten {Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(Emscripten.Packs().Sdk))!)}; {Tools.CMakeVersion()}; ninja {Tools.NinjaVersion()}",
        "msvc" => $"msvc {Msvc.Version()}; {Tools.CMakeVersion()}",
        "android-ndk" => $"ndk {AndroidNdk.Version}; api {AndroidNdk.Platform}; {Tools.CMakeVersion()}; ninja {Tools.NinjaVersion()}",
        "apple" => $"{Apple.Version()}; targets {string.Join(", ", Apple.DeploymentTargets.Select(t => $"{t.Key} {t.Value}"))}; {Tools.CMakeVersion()}",
        _ => throw new NativesException($"unknown toolchain {toolchain}."),
    };
}

/// <summary>Linux builds run in a pinned container whose C library is the oldest MicroEngine supports.</summary>
internal sealed record LinuxContainer
{
    public required string Image { get; init; }
    public required string GlibcFloor { get; init; }
    /// <summary>Shell commands that install the compilers and CMake inside the image.</summary>
    public required List<string> Setup { get; init; }
    /// <summary>The command that installs a recipe's packages; {packages} is replaced by them.</summary>
    public required string Install { get; init; }
    /// <summary>How the container lists installed packages, recorded in build.json.</summary>
    public required string PackageList { get; init; }
}

/// <summary>The Emscripten of the .NET browser workload (the version .NET links browser builds with), never one typed here.</summary>
internal sealed record EmscriptenToolchain
{
    /// <summary>Package-name prefix of the workload packs (…Sdk, …Node, …Python, …Cache).</summary>
    public required string PackPrefix { get; init; }

    public (string Sdk, string Node, string? Python, string Cache) Packs()
    {
        string? Find(string kind)
        {
            foreach (var packs in PackRoots())
            {
                if (!Directory.Exists(packs)) continue;
                var dir = Directory.GetDirectories(packs, $"{PackPrefix}.*.{kind}.*").Order(StringComparer.Ordinal).LastOrDefault();
                if (dir is null) continue;
                var tools = Directory.GetDirectories(dir).Select(v => Path.Combine(v, "tools")).FirstOrDefault(Directory.Exists);
                if (tools is not null) return tools;
            }
            return null;
        }
        var sdk = Find("Sdk");
        var node = Find("Node");
        var cache = Find("Cache");
        if (sdk is null || node is null || cache is null)
            throw new NativesException($"no Emscripten workload packs ({PackPrefix}.*) under {string.Join(" or ", PackRoots())}: run web/setup.sh, or install the wasm-tools workload.");
        return (sdk, node, Find("Python"), cache);
    }

    static IEnumerable<string> PackRoots()
    {
        var web = Environment.GetEnvironmentVariable("MICROENGINE_WEB_TOOLS") is { Length: > 0 } w
            ? w
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".microengine", "web-tools");
        yield return Path.Combine(web, "dotnet", "packs");
        if (Environment.GetEnvironmentVariable("DOTNET_ROOT") is { Length: > 0 } root) yield return Path.Combine(root, "packs");
    }
}

/// <summary>
/// Visual Studio's C compiler (win-x64). Hosted runners decide its exact version, so it is recorded, not pinned: the
/// version vswhere reports is part of the key. The C runtime is linked statically by the library's own project.
/// </summary>
internal sealed record MsvcToolchain
{
    /// <summary>The CMake platform (-A) of each runtime.</summary>
    public required Dictionary<string, string> Platforms { get; init; }

    public string Version()
    {
        if (!OperatingSystem.IsWindows()) throw new NativesException("the msvc toolchain builds on Windows.");
        var vswhere = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft Visual Studio", "Installer", "vswhere.exe");
        if (!File.Exists(vswhere)) throw new NativesException("Visual Studio is not installed (no vswhere).");
        var version = Shell.Run(vswhere, ["-latest", "-products", "*", "-requires", "Microsoft.VisualStudio.Component.VC.Tools.x86.x64", "-property", "catalog_productDisplayVersion"], capture: true).Trim();
        return version.Length > 0 ? version : throw new NativesException("Visual Studio has no C compiler for x64 (VC.Tools.x86.x64).");
    }
}

/// <summary>The Android NDK, pinned by version: CI installs exactly it; a local build takes it from the SDK or ANDROID_NDK.</summary>
internal sealed record AndroidNdkToolchain
{
    public required string Version { get; init; }
    /// <summary>The minimum Android API level (ANDROID_PLATFORM).</summary>
    public required int Platform { get; init; }
    /// <summary>The ABI of each runtime.</summary>
    public required Dictionary<string, string> Abis { get; init; }

    /// <summary>The NDK of the pinned version: $ANDROID_NDK when it is that version, else &lt;sdk&gt;/ndk/&lt;version&gt;.</summary>
    public string Root()
    {
        var candidates = new List<string>();
        if (Environment.GetEnvironmentVariable("ANDROID_NDK") is { Length: > 0 } ndk) candidates.Add(ndk);
        foreach (var sdk in new[] { Environment.GetEnvironmentVariable("ANDROID_HOME"), Environment.GetEnvironmentVariable("ANDROID_SDK_ROOT"),
                     OperatingSystem.IsWindows() ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Android", "Sdk") : null })
            if (sdk is { Length: > 0 }) candidates.Add(Path.Combine(sdk, "ndk", Version));
        foreach (var root in candidates)
        {
            var properties = Path.Combine(root, "source.properties");
            if (File.Exists(properties) && File.ReadAllLines(properties).Any(l => Regex.IsMatch(l, $@"^Pkg\.Revision\s*=\s*{Regex.Escape(Version)}\s*$")))
                return root;
        }
        throw new NativesException($"Android NDK {Version} not found (install ndk;{Version} with sdkmanager, or set ANDROID_NDK).");
    }
}

/// <summary>
/// Xcode (osx-*, ios-*): the version named here is used when it is installed as /Applications/Xcode_&lt;version&gt;.app
/// (as on CI runners); otherwise the selected Xcode is used. Either way the version built with is part of the key.
/// </summary>
internal sealed record AppleToolchain
{
    public required string Xcode { get; init; }
    /// <summary>The minimum OS version of each runtime (CMAKE_OSX_DEPLOYMENT_TARGET).</summary>
    public required Dictionary<string, string> DeploymentTargets { get; init; }

    /// <summary>DEVELOPER_DIR when the pinned Xcode is installed side by side.</summary>
    public Dictionary<string, string?> Environment()
    {
        var app = $"/Applications/Xcode_{Xcode}.app";
        return Directory.Exists(app) ? new() { ["DEVELOPER_DIR"] = Path.Combine(app, "Contents", "Developer") } : [];
    }

    public string Version()
    {
        if (!OperatingSystem.IsMacOS()) throw new NativesException("the apple toolchain builds on macOS.");
        return Shell.Run("xcodebuild", ["-version"], env: Environment(), capture: true).Trim().ReplaceLineEndings(" ");
    }
}

/// <summary>
/// What bindings are generated with (NATIVES-1 §6.3): ClangSharpPInvokeGenerator, pinned here and installed into the work tree,
/// parses a library's headers once per runtime with that runtime's target, against the compiler's freestanding headers
/// and the hosted headers in <see cref="Headers"/>, which declare nothing: a library's API is read as the library
/// declares it, the same on every machine, without any platform's SDK.
/// </summary>
internal sealed record BindingsToolchain
{
    /// <summary>The dotnet tool that generates C#.</summary>
    public required string Tool { get; init; }
    /// <summary>
    /// Its pinned version. The driver installs it in its own folder of the work tree, not in the repository's tool
    /// manifest: a tool with per-platform packages breaks the restore of the manifest's other tools on Linux.
    /// </summary>
    public required string Version { get; init; }
    /// <summary>The folder of hosted C headers, relative to natives/.</summary>
    public required string Headers { get; init; }
    /// <summary>The C target of each runtime: its clang triple and the type rules ClangSharp applies (windows or unix).</summary>
    public required Dictionary<string, BindingsTarget> Targets { get; init; }

    public string HeadersPath() => Path.Combine(Repository.NativesRoot(), Headers);

    public BindingsTarget Target(string rid) =>
        Targets.TryGetValue(rid, out var target) ? target : throw new NativesException($"toolchains.json has no bindings target for {rid}.");
}

internal sealed record BindingsTarget
{
    public required string Triple { get; init; }
    public required string Types { get; init; }
}

/// <summary>CMake, Ninja, Docker and archive tools, found the same way on every system.</summary>
internal static class Tools
{
    public static string CMake()
    {
        if (Environment.GetEnvironmentVariable("CMAKE") is { Length: > 0 } env) return env;
        if (OperatingSystem.IsWindows() && File.Exists(@"C:\Program Files\CMake\bin\cmake.exe")) return @"C:\Program Files\CMake\bin\cmake.exe";
        return Shell.Which("cmake") ?? throw new NativesException("CMake not found (set CMAKE=<path>).");
    }

    public static string Ninja()
    {
        if (Environment.GetEnvironmentVariable("NINJA") is { Length: > 0 } env) return env;
        if (Shell.Which("ninja") is { } found) return found;
        if (OperatingSystem.IsWindows())
        {
            var vs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Microsoft Visual Studio");
            if (Directory.Exists(vs))
                foreach (var file in Directory.EnumerateFiles(vs, "ninja.exe", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
                    return file;
        }
        throw new NativesException("Ninja not found (set NINJA=<path>; on Windows Visual Studio's CMake tools include it).");
    }

    public static string Docker() => Shell.Which("docker") ?? throw new NativesException("Docker is needed for the linux-container toolchain.");

    /// <summary>GnuPG checks signed source archives; on Windows the one Git for Windows installs is used.</summary>
    public static string Gpg()
    {
        if (Environment.GetEnvironmentVariable("GPG") is { Length: > 0 } env) return env;
        if (Shell.Which("gpg") is { } found) return found;
        if (OperatingSystem.IsWindows() && File.Exists(@"C:\Program Files\Git\usr\bin\gpg.exe")) return @"C:\Program Files\Git\usr\bin\gpg.exe";
        throw new NativesException("GnuPG (gpg) is needed to check a signed source archive (set GPG=<path>).");
    }

    /// <summary>7-Zip reads disk images on systems without hdiutil.</summary>
    public static string? SevenZip()
    {
        foreach (var name in new[] { "7z", "7zz" })
            if (Shell.Which(name) is { } found) return found;
        if (OperatingSystem.IsWindows() && File.Exists(@"C:\Program Files\7-Zip\7z.exe")) return @"C:\Program Files\7-Zip\7z.exe";
        return null;
    }

    public static string CMakeVersion() => FirstLine(Shell.Run(CMake(), ["--version"], capture: true));
    public static string NinjaVersion() => FirstLine(Shell.Run(Ninja(), ["--version"], capture: true));

    static string FirstLine(string text) => Regex.Split(text.Trim(), "\r?\n")[0];
}

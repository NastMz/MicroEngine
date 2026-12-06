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
    public static readonly string[] Known = ["linux-container", "emscripten"];

    public required LinuxContainer LinuxContainer { get; init; }
    public required EmscriptenToolchain Emscripten { get; init; }
    public required BindingsToolchain Bindings { get; init; }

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

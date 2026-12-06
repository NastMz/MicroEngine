using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace MicroEngine.Natives;

/// <summary>Where things are: the repository, its natives folder, the work folder and the output folder.</summary>
internal static class Repository
{
    public static string Root()
    {
        foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
            for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
                if (File.Exists(Path.Combine(dir.FullName, "MicroEngine.slnx")) && Directory.Exists(Path.Combine(dir.FullName, "natives")))
                    return dir.FullName;
        throw new NativesException("run inside the MicroEngine repository (no MicroEngine.slnx with a natives folder above here).");
    }

    public static string NativesRoot() => Path.Combine(Root(), "natives");

    /// <summary>Sources, downloads and build trees: $MICROENGINE_NATIVES_WORK, or ~/.microengine/natives-work.</summary>
    public static string Work() =>
        Environment.GetEnvironmentVariable("MICROENGINE_NATIVES_WORK") is { Length: > 0 } work
            ? Path.GetFullPath(work)
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".microengine", "natives-work");

    /// <summary>The built or acquired files of one runtime: artifacts/natives/&lt;library&gt;/&lt;rid&gt;.</summary>
    public static string Output(string library, string rid) => Path.Combine(Root(), "artifacts", "natives", library, rid);

    public static string Packages() => Path.Combine(Root(), "artifacts", "natives", "packages");
}

/// <summary>The runtimes MicroEngine ships to and the platform family each belongs to (one native package each).</summary>
internal static class Rids
{
    public static readonly IReadOnlyDictionary<string, string> Families = new Dictionary<string, string>
    {
        ["win-x64"] = "Desktop",
        ["win-arm64"] = "Desktop",
        ["linux-x64"] = "Desktop",
        ["osx-arm64"] = "Desktop",
        ["osx-x64"] = "Desktop",
        ["browser-wasm"] = "Browser",
        ["android-arm64"] = "Android",
        ["android-x64"] = "Android",
        ["ios-arm64"] = "iOS",
        ["iossimulator-arm64"] = "iOS",
    };
}

/// <summary>The operating-system platform name of each runtime, as [SupportedOSPlatform] spells it.</summary>
internal static class Platforms
{
    public static readonly IReadOnlyDictionary<string, string> Names = new Dictionary<string, string>
    {
        ["win-x64"] = "windows",
        ["win-arm64"] = "windows",
        ["linux-x64"] = "linux",
        ["osx-arm64"] = "macos",
        ["osx-x64"] = "macos",
        ["browser-wasm"] = "browser",
        ["android-arm64"] = "android",
        ["android-x64"] = "android",
        ["ios-arm64"] = "ios",
        ["iossimulator-arm64"] = "ios",
    };
}

internal static class Hashing
{
    public static string Sha256File(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }

    public static string Sha256(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    /// <summary>A hash of the driver's own sources: a change to how things are built changes every key.</summary>
    public static string Driver()
    {
        var dir = Path.Combine(Repository.NativesRoot(), "MicroEngine.Natives");
        var text = new StringBuilder();
        foreach (var file in Directory.GetFiles(dir, "*.cs").Order(StringComparer.Ordinal))
            text.Append(Path.GetFileName(file)).Append('\n').Append(File.ReadAllText(file).ReplaceLineEndings("\n"));
        return Sha256(text.ToString())[..16];
    }
}

internal static class Shell
{
    public static bool Verbose { get; set; } = true;

    /// <summary>Runs a program; throws with its output when it fails.</summary>
    public static string Run(string file, IEnumerable<string> args, string? cwd = null, IDictionary<string, string?>? env = null, bool capture = false)
    {
        var info = new ProcessStartInfo(file) { UseShellExecute = false, RedirectStandardOutput = capture, RedirectStandardError = capture };
        foreach (var arg in args) info.ArgumentList.Add(arg);
        if (cwd is not null) info.WorkingDirectory = cwd;
        if (env is not null) foreach (var (k, v) in env) info.Environment[k] = v;
        if (Verbose && !capture) Console.Error.WriteLine($"> {file} {string.Join(' ', info.ArgumentList.Select(Quote))}");
        using var process = Process.Start(info) ?? throw new NativesException($"cannot start {file}.");
        string output = "", error = "";
        if (capture)
        {
            var err = process.StandardError.ReadToEndAsync();
            output = process.StandardOutput.ReadToEnd();
            error = err.Result;
        }
        process.WaitForExit();
        if (process.ExitCode != 0) throw new NativesException($"{Path.GetFileName(file)} failed with exit code {process.ExitCode}.\n{output}{error}".TrimEnd());
        return output;
    }

    /// <summary>Runs a program and returns its exit code with its output and errors, interleaved as they came.</summary>
    public static (int Code, string Output) Capture(string file, IEnumerable<string> args, string? cwd = null, IDictionary<string, string?>? env = null)
    {
        var info = new ProcessStartInfo(file) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var arg in args) info.ArgumentList.Add(arg);
        if (cwd is not null) info.WorkingDirectory = cwd;
        if (env is not null) foreach (var (k, v) in env) info.Environment[k] = v;
        using var process = new Process { StartInfo = info };
        var text = new StringBuilder();
        void Append(object _, DataReceivedEventArgs e) { if (e.Data is not null) lock (text) text.Append(e.Data).Append('\n'); }
        process.OutputDataReceived += Append;
        process.ErrorDataReceived += Append;
        if (!process.Start()) throw new NativesException($"cannot start {file}.");
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        process.WaitForExit();
        return (process.ExitCode, text.ToString());
    }

    /// <summary>Runs a program with its output written to a file; throws with its errors when it fails.</summary>
    public static void ToFile(string file, IEnumerable<string> args, string output)
    {
        var info = new ProcessStartInfo(file) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var arg in args) info.ArgumentList.Add(arg);
        using var process = Process.Start(info) ?? throw new NativesException($"cannot start {file}.");
        var error = process.StandardError.ReadToEndAsync();
        using (var stream = File.Create(output)) process.StandardOutput.BaseStream.CopyTo(stream);
        process.WaitForExit();
        if (process.ExitCode != 0) throw new NativesException($"{Path.GetFileName(file)} failed with exit code {process.ExitCode}.\n{error.Result}".TrimEnd());
    }

    public static string? Which(string name)
    {
        var exts = OperatingSystem.IsWindows() ? new[] { ".exe", ".cmd", "" } : [""];
        foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            foreach (var ext in exts)
            {
                var candidate = Path.Combine(dir, name + ext);
                if (File.Exists(candidate)) return candidate;
            }
        return null;
    }

    static string Quote(string s) => s.Contains(' ') ? $"\"{s}\"" : s;
}

internal static class JsonText
{
    static readonly JsonSerializerOptions Indented = new(Manifest.Json) { WriteIndented = true };
    public static string Write<T>(T value) => JsonSerializer.Serialize(value, Indented);
    public static string Canonical<T>(T value) => JsonSerializer.Serialize(value, Manifest.Json);
}

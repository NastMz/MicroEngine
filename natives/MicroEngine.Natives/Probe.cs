using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace MicroEngine.Natives;

/// <summary>
/// A program built against a library's bindings and run on one runtime with that runtime's binary (NATIVES-1 §6.5):
/// it prints the size and field offsets .NET gives every generated struct there, and the values of the manifest's
/// smoke calls. Desktop runtimes run natively on a machine of that runtime; the browser runtime runs under Node or in
/// a browser page. The layout gate compares the printed layout with what C computes for the same target; the smoke
/// gate compares the calls with their expected values.
/// </summary>
internal sealed class Probe(Manifest manifest, Toolchains toolchains, string work)
{
    readonly BindingsSpec spec = manifest.Bindings ?? throw new NativesException($"{manifest.Name} has no bindings.");

    /// <summary>A generated struct: its name and the fields that have a C name (anonymous members have none).</summary>
    internal sealed record Struct(string Name, IReadOnlyList<string> Platforms, IReadOnlyList<(string Name, bool Fixed)> Fields);

    /// <summary>The structs of the generated code that C can name: non-empty, top-level, with their fields.</summary>
    public static List<Struct> Structs(string bindings)
    {
        var structs = new List<Struct>();
        foreach (var file in Directory.GetFiles(Path.Combine(bindings, Generator.GeneratedFolder), "*.cs", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            var root = CSharpSyntaxTree.ParseText(File.ReadAllText(file)).GetRoot();
            foreach (var type in root.DescendantNodes().OfType<StructDeclarationSyntax>())
            {
                if (type.Parent is TypeDeclarationSyntax || type.Identifier.Text.StartsWith('_')) continue;
                if (type.AttributeLists.SelectMany(l => l.Attributes).Any(a => a.Name.ToString().EndsWith("InlineArray", StringComparison.Ordinal))) continue;
                var fields = type.Members.OfType<FieldDeclarationSyntax>()
                    .Where(f => !f.Modifiers.Any(SyntaxKind.StaticKeyword) && !f.Modifiers.Any(SyntaxKind.ConstKeyword))
                    .SelectMany(f => f.Declaration.Variables.Select(v => (Name: v.Identifier.ValueText, Fixed: f.Modifiers.Any(SyntaxKind.FixedKeyword))))
                    .ToList();
                if (fields.Count == 0) continue;
                var platforms = type.AttributeLists.SelectMany(l => l.Attributes)
                    .Where(a => a.Name.ToString().EndsWith("SupportedOSPlatform", StringComparison.Ordinal))
                    .Select(a => ((LiteralExpressionSyntax)a.ArgumentList!.Arguments[0].Expression).Token.ValueText).ToList();
                structs.Add(new Struct(type.Identifier.Text, platforms,
                    fields.Where(f => !Regex.IsMatch(f.Name, @"^Anonymous\d*$")).ToList()));
            }
        }
        return structs;
    }

    /// <summary>What the program printed on the runtime.</summary>
    internal sealed record Result(string Rid, string Where, List<(string Type, string Member, long Value)> Layouts, int Expected,
        List<(int Index, string Value)> Calls, List<SmokeCall> Smokes)
    {
        public (List<string>, string) Smoke()
        {
            var problems = new List<string>();
            for (var i = 0; i < Smokes.Count; i++)
            {
                var printed = Calls.FirstOrDefault(c => c.Index == i).Value;
                if (printed is null) problems.Add($"`{Smokes[i].CSharp}` printed nothing.");
                else if (printed != Smokes[i].Value.ToString(System.Globalization.CultureInfo.InvariantCulture))
                    problems.Add($"`{Smokes[i].CSharp}` gives {printed}; expected {Smokes[i].Value}.");
            }
            return (problems, $"{Smokes.Count} calls into the loaded library, {Where}");
        }

        /// <summary>The printed layout against C's, compiled for the runtime's target with one assertion per value.</summary>
        public (List<string>, string) Layout(Toolchains toolchains, Manifest manifest, Builder builder, string work)
        {
            if (Layouts.Count != Expected) return ([$"the program printed {Layouts.Count} of {Expected} layout values."], Where);
            var spec = manifest.Bindings!;
            var generator = new Generator(manifest, toolchains, builder, work);
            var include = Path.Combine(builder.Sources(), spec.Include);
            var dir = Path.Combine(work, "layout", manifest.Name, Rid);
            Directory.CreateDirectory(dir);
            var c = new StringBuilder("#include <stddef.h>\n");
            foreach (var header in spec.Headers) c.Append($"#include <{header}>\n");
            c.Append('\n');
            foreach (var (type, member, value) in Layouts)
            {
                var expression = member == "" ? $"sizeof({type})" : $"offsetof({type}, {member})";
                c.Append($"_Static_assert({expression} == {value}, \"{type}{(member == "" ? " size" : "." + member)}\");\n");
            }
            var file = Path.Combine(dir, "layout.c");
            File.WriteAllText(file, c.ToString());
            var target = toolchains.Bindings.Target(Rid);
            var (code, log) = Shell.Capture(generator.Clang, [.. generator.ClangArguments(target, [include]), "-fsyntax-only", "-ferror-limit=0", file]);
            var errors = log.Split('\n').Where(l => l.Contains("error:")).Select(l => Regex.Replace(l, @"^.*?error: ", "")).ToList();
            if (code != 0 && errors.Count == 0) errors.Add(log.Trim());
            var structs = Layouts.Count(l => l.Member == "");
            return (errors, $"{structs} structs, {Layouts.Count - structs} field offsets printed {Where} against C for {target.Triple}");
        }
    }

    /// <summary>Builds the program for the runtime and runs it where it can run; throws when it cannot run here.</summary>
    public Result Run(string rid, string output, bool browser)
    {
        var platform = Platforms.Names[rid];
        var bindings = Path.Combine(manifest.Directory, "bindings");
        var structs = Structs(bindings).Where(s => s.Platforms.Count == 0 || s.Platforms.Contains(platform)).ToList();
        var smokes = manifest.Tests?.Smoke.Where(s => s.AppliesTo(rid)).ToList() ?? [];
        var dir = Path.Combine(work, "probe", manifest.Name, rid + (browser ? "-page" : ""));
        if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        Directory.CreateDirectory(dir);
        // The work folder is outside the repository: the program builds with the repository's SDK (and the workloads
        // installed for it), never whichever newer SDK the machine also has.
        File.Copy(Path.Combine(Repository.Root(), "global.json"), Path.Combine(dir, "global.json"), overwrite: true);
        File.WriteAllText(Path.Combine(dir, "Probe.cs"), Program(structs, smokes));
        var libraries = new List<string> { spec.Library };
        if (manifest.Companion is { } companion && companion.Runtimes.Contains(rid)) libraries.Add(companion.Library);
        var natives = new List<string>();
        foreach (var library in libraries.Distinct())
        {
            var files = Exports.LibraryFiles(rid, library, output);
            if (files.Count == 0) throw new NativesException($"{Exports.LibraryFile(rid, library)} is missing: run `natives build {manifest.Name} {rid}`.");
            natives.AddRange(files.Where(f => !natives.Contains(f)));
        }
        if (browser && platform != "browser") throw new NativesException($"browser-page runs the browser runtime; {rid} is not one.");
        var (printed, where) = platform switch
        {
            "browser" => RunBrowser(dir, natives, browser),
            "android" => RunAndroid(dir, rid, natives, output),
            "ios" => RunIos(dir, rid, natives, Exports.Imports(bindings)
                .Where(i => libraries.Contains(i.Library) && i.AppliesTo(platform)).Select(i => i.Symbol).Distinct().Order(StringComparer.Ordinal).ToList()),
            _ => RunDesktop(dir, rid, natives),
        };
        var layouts = new List<(string, string, long)>();
        var calls = new List<(int, string)>();
        foreach (var line in printed.ReplaceLineEndings("\n").Split('\n'))
        {
            // A host may prefix each line (the iOS simulator's console writes through NSLog: "date Probe[pid:tid] ...").
            var all = line.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var start = Array.FindIndex(all, p => p is "layout" or "smoke");
            if (start < 0) continue;
            var parts = all[start..];
            if (parts is ["layout", var type, "#size", var size]) layouts.Add((type, "", long.Parse(size)));
            else if (parts is ["layout", var t, var field, var offset]) layouts.Add((t, field, long.Parse(offset)));
            else if (parts is ["smoke", var index, var value]) calls.Add((int.Parse(index), value));
            else if (parts is ["smoke", var i, "error", ..]) calls.Add((int.Parse(i), string.Join(' ', parts[2..])));
        }
        if (!printed.Contains("probe done")) throw new NativesException($"the program did not finish {where}:\n{Tail(printed)}");
        return new Result(rid, where, layouts, structs.Sum(s => 1 + s.Fields.Count), calls, smokes);
    }

    /// <summary>The probe itself, the same on every runtime; each host calls ProbeBody.Run with how it prints a line.</summary>
    string Program(List<Struct> structs, List<SmokeCall> smokes)
    {
        var p = new StringBuilder($"using System;\nusing {spec.Namespace};\nusing static {spec.Namespace}.{spec.Class};\n\n");
        p.Append("static unsafe class ProbeBody\n{\n    public static void Run(Action<string> print)\n    {\n");
        foreach (var s in structs)
        {
            // Offsets from a local value: the runtime places the fields, and nothing is dereferenced.
            p.Append($"        {{\n            {s.Name} v = default;\n            print(\"layout {s.Name} #size \" + sizeof({s.Name}));\n");
            foreach (var (name, isFixed) in s.Fields)
            {
                var member = SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None ? "@" + name : name;
                var address = isFixed ? $"(byte*)v.{member}" : $"(byte*)&v.{member}";
                p.Append($"            print(\"layout {s.Name} {name} \" + (long)({address} - (byte*)&v));\n");
            }
            p.Append("        }\n");
        }
        for (var i = 0; i < smokes.Count; i++)
            p.Append($"        try {{ print(\"smoke {i} \" + Value.Of({smokes[i].CSharp})); }} catch (Exception e) {{ print(\"smoke {i} error \" + e.GetType().Name + \": \" + e.Message.Replace('\\n', ' ')); }}\n");
        p.Append("        print(\"probe done\");\n    }\n}\n\n");
        p.Append("""
            static class Value
            {
                public static long Of(long v) => v;
                public static long Of(ulong v) => unchecked((long)v);
                public static long Of(bool v) => v ? 1 : 0;
                public static long Of<T>(T v) where T : struct, Enum => Convert.ToInt64(v);
            }

            """);
        return p.ToString();
    }

    const string ApplicationId = "dev.microengine.natives.probe";

    const string Entry = "ProbeBody.Run(System.Console.WriteLine);\n";

    const string Properties = """
            <OutputType>Exe</OutputType>
            <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
            <ImplicitUsings>disable</ImplicitUsings>
            <Nullable>disable</Nullable>
            <InvariantGlobalization>true</InvariantGlobalization>
            <!-- Platform-only declarations are called only on the runtime they belong to. -->
            <NoWarn>CA1416;CS8321</NoWarn>
        """;

    string Reference() => $"<ProjectReference Include=\"{Path.Combine(manifest.Directory, "bindings", manifest.Package.Id + ".csproj")}\" />";

    (string, string) RunDesktop(string dir, string rid, List<string> natives)
    {
        var host = RuntimeInformation.RuntimeIdentifier;
        if (host != rid) throw new NativesException($"{rid} runs natively on a {rid} machine; this one is {host}.");
        File.WriteAllText(Path.Combine(dir, "Program.cs"), Entry);
        File.WriteAllText(Path.Combine(dir, "Probe.csproj"), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
            {Properties}
              </PropertyGroup>
              <ItemGroup>
                {Reference()}
              </ItemGroup>
            </Project>

            """);
        var bin = Path.Combine(dir, "bin");
        var (built, log) = Shell.Capture("dotnet", ["build", Path.Combine(dir, "Probe.csproj"), "-c", "Release", "-nologo", "-v", "q", "-p:MicroEngineNativesProbe=true", "-o", bin], dir);
        if (built != 0) throw new NativesException($"the program did not build:\n{Tail(log)}");
        // The runtime's own file, next to the program, under the name .NET looks for.
        foreach (var n in natives) File.Copy(n, Path.Combine(bin, Path.GetFileName(n)), overwrite: true);
        var (code, printed) = Shell.Capture("dotnet", [Path.Combine(bin, "Probe.dll")], bin);
        if (code != 0) throw new NativesException($"the program failed natively on {rid} (exit code {code}):\n{Tail(printed)}");
        return (printed, $"natively on {rid}");
    }

    (string, string) RunBrowser(string dir, List<string> natives, bool page)
    {
        File.WriteAllText(Path.Combine(dir, "Program.cs"), Entry);
        File.WriteAllText(Path.Combine(dir, "Probe.csproj"), $"""
            <Project Sdk="Microsoft.NET.Sdk.WebAssembly">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
            {Properties}
                <RuntimeIdentifier>browser-wasm</RuntimeIdentifier>
                <WasmBuildNative>true</WasmBuildNative>
                <DebugType>none</DebugType>
              </PropertyGroup>
              <ItemGroup>
                {Reference()}
                {string.Concat(natives.Select(n => $"<NativeFileReference Include=\"{n}\" />"))}
              </ItemGroup>
            </Project>

            """);
        var root = Path.Combine(dir, "wwwroot");
        Directory.CreateDirectory(root);
        // The same program in both hosts: it prints with Console, which reaches Node's output or the page's console.
        File.WriteAllText(Path.Combine(root, "main.mjs"), """
            import { dotnet } from './_framework/dotnet.js';
            const code = await dotnet.run();
            if (typeof process !== 'undefined') process.exit(code);
            else console.log(`probe exit ${code}`);

            """);
        File.WriteAllText(Path.Combine(root, "index.html"), "<!DOCTYPE html>\n<html><head><meta charset=\"utf-8\"><title>probe</title><script type=\"module\" src=\"main.mjs\"></script></head><body></body></html>\n");
        var (dotnet, env) = WebDotnet();
        var publish = Path.Combine(dir, "publish");
        var (code, log) = Shell.Capture(dotnet, ["publish", Path.Combine(dir, "Probe.csproj"), "-c", "Release", "-nologo", "-v", "q", "-p:MicroEngineNativesProbe=true", "-o", publish], dir, env);
        if (code != 0) throw new NativesException($"the browser program did not build:\n{Tail(log)}");
        var site = Path.Combine(publish, "wwwroot");
        // Node reads the runtime's .js files as ES modules, as browsers do.
        File.WriteAllText(Path.Combine(site, "package.json"), "{ \"type\": \"module\" }\n");
        var node =Path.Combine(toolchains.Emscripten.Packs().Node, "bin", OperatingSystem.IsWindows() ? "node.exe" : "node");
        if (!page)
        {
            var (exit, printed) = Shell.Capture(node, [Path.Combine(site, "main.mjs")], site);
            if (exit != 0) throw new NativesException($"the program failed under Node (exit code {exit}):\n{Tail(printed)}");
            return (printed, "under Node");
        }
        var script = Path.Combine(Repository.NativesRoot(), "probe-page.mjs");
        var (pageExit, pageOutput) = Shell.Capture(Shell.Which("node") ?? node, [script, site], Repository.Root());
        if (pageExit != 0) throw new NativesException($"the page did not run the program:\n{Tail(pageOutput)}");
        return (pageOutput, "in a browser page");
    }

    /// <summary>
    /// An APK with the runtime's library, installed on the connected device or emulator of that ABI (adb; ANDROID_SERIAL
    /// picks one), started, and read back from the log. Needs the android workload.
    /// </summary>
    (string, string) RunAndroid(string dir, string rid, List<string> natives, string output)
    {
        var abi = rid switch { "android-arm64" => "arm64-v8a", "android-x64" => "x86_64", _ => throw new NativesException($"no Android ABI for {rid}.") };
        var adb = Adb();
        var (listed, devices) = Shell.Capture(adb, ["devices"]);
        if (listed != 0 || !devices.Split('\n').Skip(1).Any(l => l.TrimEnd().EndsWith("\tdevice", StringComparison.Ordinal)))
            throw new NativesException($"{rid} runs on an Android device or emulator; adb lists none (platforms.yml starts an emulator).");
        var abis = Shell.Run(adb, ["shell", "getprop", "ro.product.cpu.abilist"], capture: true).Trim();
        if (!abis.Split(',').Contains(abi)) throw new NativesException($"{rid} needs an {abi} device; the connected one runs {abis}.");
        File.WriteAllText(Path.Combine(dir, "MainActivity.cs"), $$"""
            [Android.App.Activity(Name = "{{ApplicationId}}.MainActivity", MainLauncher = true, Exported = true)]
            public sealed class MainActivity : Android.App.Activity
            {
                protected override void OnCreate(Android.OS.Bundle savedInstanceState)
                {
                    base.OnCreate(savedInstanceState);
                    ProbeBody.Run(line => Android.Util.Log.Info("natives-probe", line));
                    FinishAndRemoveTask();
                }
            }

            """);
        // The runtime's Android archives carry the library's Java side, which its JNI_OnLoad may need; apps receive
        // them from the package (AndroidLibrary), and so does the program.
        var archives = Directory.GetFiles(output, "*.aar");
        File.WriteAllText(Path.Combine(dir, "Probe.csproj"), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0-android</TargetFramework>
                <SupportedOSPlatformVersion>24</SupportedOSPlatformVersion>
                <RuntimeIdentifier>{rid}</RuntimeIdentifier>
                <ApplicationId>{ApplicationId}</ApplicationId>
                <AndroidPackageFormat>apk</AndroidPackageFormat>
            {Properties}
              </PropertyGroup>
              <ItemGroup>
                {Reference()}
                {string.Concat(natives.Select(n => $"<AndroidNativeLibrary Include=\"{n}\" Abi=\"{abi}\" />"))}
                {string.Concat(archives.Select(a => $"<AndroidLibrary Include=\"{a}\" Bind=\"false\" />"))}
              </ItemGroup>
            </Project>

            """);
        var publish = Path.Combine(dir, "publish");
        var (built, log) = Shell.Capture("dotnet", ["publish", Path.Combine(dir, "Probe.csproj"), "-c", "Release", "-nologo", "-v", "q", "-p:MicroEngineNativesProbe=true", "-o", publish], dir);
        if (built != 0) throw new NativesException($"the Android program did not build:\n{Tail(log)}");
        var apk = Directory.GetFiles(publish, "*-Signed.apk").FirstOrDefault() ?? throw new NativesException($"no signed APK in {publish}.");
        Shell.Run(adb, ["install", "-r", apk], capture: true);
        Shell.Run(adb, ["logcat", "-c"], capture: true);
        Shell.Run(adb, ["shell", "am", "start", "-W", "-n", $"{ApplicationId}/{ApplicationId}.MainActivity"], capture: true);
        var printed = "";
        for (var waited = 0; waited < 120 && !printed.Contains("probe done"); waited++)
        {
            Thread.Sleep(1000);
            printed = Shell.Run(adb, ["logcat", "-d", "-v", "raw", "-s", "natives-probe:I"], capture: true);
        }
        Shell.Capture(adb, ["uninstall", ApplicationId]);
        var model = Shell.Run(adb, ["shell", "getprop", "ro.product.model"], capture: true).Trim();
        return (printed, $"on an Android {abi} device ({model})");
    }

    static string Adb()
    {
        foreach (var root in new[] { Environment.GetEnvironmentVariable("ANDROID_HOME"), Environment.GetEnvironmentVariable("ANDROID_SDK_ROOT") })
            if (root is { Length: > 0 } && Path.Combine(root, "platform-tools", OperatingSystem.IsWindows() ? "adb.exe" : "adb") is var path && File.Exists(path)) return path;
        return Shell.Which("adb") ?? throw new NativesException("adb not found (set ANDROID_HOME).");
    }

    /// <summary>
    /// An app for the iOS simulator with the runtime's frameworks or static archives, installed on the booted simulator and launched with
    /// its output attached (xcrun simctl). A device runtime runs on a device, which no machine here offers. Needs macOS,
    /// Xcode and the ios workload. The app's executable exports only the symbols .NET knows it needs
    /// (-exported_symbols_list) and the native linker drops the rest, so every function the bindings import from a
    /// static archive is named as a ReferenceNativeSymbol: kept, exported and found through the main program.
    /// </summary>
    (string, string) RunIos(string dir, string rid, List<string> natives, List<string> symbols)
    {
        if (rid != "iossimulator-arm64") throw new NativesException($"{rid} runs on an iOS device; the simulator runs iossimulator-arm64.");
        if (!OperatingSystem.IsMacOS()) throw new NativesException($"{rid} runs in the iOS simulator, on macOS.");
        // A framework is not a library .NET finds by its import name: each import is pointed at its framework, and a
        // library linked statically into the app at the main program.
        File.WriteAllText(Path.Combine(dir, "Program.cs"), $$"""
            using System;
            using System.IO;
            using System.Runtime.InteropServices;

            NativeLibrary.SetDllImportResolver(typeof({{spec.Namespace}}.{{spec.Class}}).Assembly, (name, assembly, path) =>
            {
                var framework = Path.Combine(Foundation.NSBundle.MainBundle.PrivateFrameworksPath, name + ".framework", name);
                return File.Exists(framework) ? NativeLibrary.Load(framework) : NativeLibrary.GetMainProgramHandle();
            });
            ProbeBody.Run(Console.WriteLine);
            Environment.Exit(0);

            """);
        File.WriteAllText(Path.Combine(dir, "Probe.csproj"), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0-ios</TargetFramework>
                <SupportedOSPlatformVersion>15.0</SupportedOSPlatformVersion>
                <RuntimeIdentifier>{rid}</RuntimeIdentifier>
                <ApplicationId>{ApplicationId}</ApplicationId>
                <ApplicationTitle>Natives probe</ApplicationTitle>
            {Properties}
              </PropertyGroup>
              <ItemGroup>
                {Reference()}
                {string.Concat(natives.Select(n => n.EndsWith(".a", StringComparison.Ordinal)
                    ? $"<NativeReference Include=\"{n}\" Kind=\"Static\" ForceLoad=\"true\" />"
                    : $"<NativeReference Include=\"{Path.GetDirectoryName(n)}\" Kind=\"Framework\" />"))}
                {(natives.Any(n => n.EndsWith(".a", StringComparison.Ordinal))
                    ? string.Concat(symbols.Select(s => $"<ReferenceNativeSymbol Include=\"{s}\" SymbolType=\"Function\" />"))
                    : "")}
              </ItemGroup>
            </Project>

            """);
        var bin = Path.Combine(dir, "bin");
        var (built, log) = Shell.Capture("dotnet", ["build", Path.Combine(dir, "Probe.csproj"), "-c", "Release", "-nologo", "-v", "q", "-p:MicroEngineNativesProbe=true", "-o", bin], dir);
        if (built != 0) throw new NativesException($"the iOS program did not build:\n{Tail(log)}");
        var app = Directory.GetDirectories(bin, "*.app").FirstOrDefault() ?? throw new NativesException($"no .app in {bin}.");
        // DIAGNOSTIC (temporary)
        {
            var exe = Path.Combine(app, Path.GetFileNameWithoutExtension(app));
            Console.Error.WriteLine($"DIAG symbols={symbols.Count} archives={natives.Count(n => n.EndsWith(".a", StringComparison.Ordinal))} exe={exe} exists={File.Exists(exe)}");
            Console.Error.WriteLine("DIAG ls app: " + string.Join(", ", Directory.GetFileSystemEntries(app).Select(Path.GetFileName)));
            foreach (var list in Directory.GetFiles(dir, "mtouch-symbols.list", SearchOption.AllDirectories))
                Console.Error.WriteLine($"DIAG {list}: {File.ReadAllLines(list).Length} lines, me_api_version={File.ReadAllText(list).Contains("me_api_version")}");
            var (_, nmAll) = Shell.Capture("nm", ["-m", exe]);
            foreach (var l in nmAll.Split('\n').Where(l => l.Contains("me_api_version") || l.Contains("_b2IsValidFloat") || l.Contains("me_box2d_version"))) Console.Error.WriteLine("DIAG nm: " + l);
            var (_, dyld) = Shell.Capture("dyld_info", ["-exports", exe]);
            Console.Error.WriteLine("DIAG dyld exports lines=" + dyld.Split('\n').Length + " me_api=" + dyld.Contains("me_api_version"));
            Console.Error.WriteLine("DIAG build log tail:\n" + Tail(log));
        }
        var (booted, devices) = Shell.Capture("xcrun", ["simctl", "list", "devices", "booted"]);
        if (booted != 0 || !devices.Contains("(Booted)")) throw new NativesException($"{rid} runs in a booted iOS simulator; none is booted (xcrun simctl boot).");
        Shell.Run("xcrun", ["simctl", "install", "booted", app], capture: true);
        var (code, printed) = Shell.Capture("xcrun", ["simctl", "launch", "--console-pty", "--terminate-running-process", "booted", ApplicationId]);
        Shell.Capture("xcrun", ["simctl", "uninstall", "booted", ApplicationId]);
        if (code != 0) throw new NativesException($"the program failed in the simulator (exit code {code}):\n{Tail(printed)}");
        return (printed, "in the iOS simulator");
    }

    /// <summary>The .NET SDK with the browser workload: web/setup.sh's private one, or the machine's.</summary>
    static (string, Dictionary<string, string?>?) WebDotnet()
    {
        var tools = Environment.GetEnvironmentVariable("MICROENGINE_WEB_TOOLS") is { Length: > 0 } w
            ? w : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".microengine", "web-tools");
        var dotnet = Path.Combine(tools, "dotnet", OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet");
        if (!File.Exists(dotnet)) return ("dotnet", null);
        return (dotnet, new() { ["DOTNET_ROOT"] = Path.GetDirectoryName(dotnet), ["DOTNET_MULTILEVEL_LOOKUP"] = "0", ["MSBuildSDKsPath"] = null, ["MSBUILD_EXE_PATH"] = null });
    }

    static string Tail(string text) => string.Join('\n', text.Trim().Split('\n').TakeLast(30));
}

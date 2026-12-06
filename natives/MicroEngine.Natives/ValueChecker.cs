using System.Text;

namespace MicroEngine.Natives;

/// <summary>
/// Checks the hand-ported macros and inline functions of a library's bindings (NATIVES-1 §6.4): each expression of
/// bindings.checks is computed by a C program built from the library's headers (Emscripten, run with Node, the same on
/// every machine) and linked with the library's own Emscripten build, and by a C# program that uses the bindings; the
/// values must be equal.
/// </summary>
internal sealed class ValueChecker(Manifest manifest, Toolchains toolchains, Builder builder, Generator generator, string work)
{
    readonly BindingsSpec spec = manifest.Bindings ?? throw new NativesException($"{manifest.Name} has no bindings.");

    public List<string> Run()
    {
        if (spec.Checks.Count == 0) return [];
        var include = Path.Combine(builder.Sources(), spec.Include);
        var tree = Path.Combine(work, "values", manifest.Name);
        if (Directory.Exists(tree)) Directory.Delete(tree, recursive: true);
        var rid = manifest.Runtimes.FirstOrDefault(r => r.Value.Build?.Toolchain == "emscripten").Key
            ?? throw new NativesException($"natives values runs the C side with Emscripten; {manifest.Name} has no runtime it builds with Emscripten.");
        var library = builder.Make(rid);
        var c = CValues(include, Directory.GetFiles(library, "*.a").Order(StringComparer.Ordinal).ToList(), Path.Combine(tree, "c"));
        var cs = CSharpValues(Path.Combine(tree, "cs"));
        var failures = new List<string>();
        if (c.Count != spec.Checks.Count || cs.Count != spec.Checks.Count)
            return [$"expected {spec.Checks.Count} values; C printed {c.Count}, C# printed {cs.Count}."];
        for (var i = 0; i < spec.Checks.Count; i++)
            if (c[i] != cs[i]) failures.Add($"`{spec.Checks[i].C}`: C gives {c[i]}, C# `{spec.Checks[i].CSharp}` gives {cs[i]}.");
        return failures;
    }

    List<string> CValues(string include, List<string> archives, string dir)
    {
        Directory.CreateDirectory(dir);
        var program = new StringBuilder("#include <stdio.h>\n");
        foreach (var header in spec.Headers) program.Append($"#include <{header}>\n");
        program.Append("\nint main(void)\n{\n");
        foreach (var check in spec.Checks) program.Append($"    printf(\"%lld\\n\", (long long)({check.C}));\n");
        program.Append("    return 0;\n}\n");
        File.WriteAllText(Path.Combine(dir, "values.c"), program.ToString());
        File.WriteAllText(Path.Combine(dir, "CMakeLists.txt"), $"""
            cmake_minimum_required(VERSION 3.16)
            project(values C)
            add_executable(values values.c)
            target_include_directories(values PRIVATE "{include.Replace('\\', '/')}")
            target_compile_definitions(values PRIVATE {string.Join(' ', spec.Defines.Select(d => d.Name))})
            target_link_libraries(values PRIVATE {string.Join(' ', archives.Select(a => $"\"{a.Replace('\\', '/')}\""))})

            """);
        var build = Path.Combine(dir, "build");
        builder.BuildEmscripten(dir, build, new BuildRecipe { Toolchain = "emscripten", Outputs = [] }, [], "");
        var node = Path.Combine(toolchains.Emscripten.Packs().Node, "bin", OperatingSystem.IsWindows() ? "node.exe" : "node");
        return Lines(Shell.Run(node, [Path.Combine(build, "values.js")], capture: true));
    }

    List<string> CSharpValues(string dir)
    {
        Directory.CreateDirectory(dir);
        var project = Path.Combine(generator.Folder, $"{generator.ProjectName}.csproj");
        File.WriteAllText(Path.Combine(dir, "Values.csproj"), $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <OutputType>Exe</OutputType>
                <TargetFramework>net10.0</TargetFramework>
                <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
                <ImplicitUsings>disable</ImplicitUsings>
                <Nullable>disable</Nullable>
                <NoWarn>CS8321</NoWarn>
              </PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="{project}" />
              </ItemGroup>
            </Project>

            """);
        var program = new StringBuilder($"using System;\nusing {spec.Namespace};\nusing static {spec.Namespace}.{spec.Class};\n\nunsafe\n{{\n");
        foreach (var check in spec.Checks) program.Append($"    Console.WriteLine(Value.Of({check.CSharp}));\n");
        program.Append("""
            }

            static class Value
            {
                public static long Of(long v) => v;
                public static long Of(ulong v) => unchecked((long)v);
                public static long Of(bool v) => v ? 1 : 0;
                public static long Of<T>(T v) where T : struct, Enum => Convert.ToInt64(v);
            }

            """);
        File.WriteAllText(Path.Combine(dir, "Program.cs"), program.ToString());
        return Lines(Shell.Run("dotnet", ["run", "--project", Path.Combine(dir, "Values.csproj"), "-c", "Release", "-p:MicroEngineNativesProbe=true", "--", ""], capture: true));
    }

    static List<string> Lines(string text) => text.ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.Trim()).ToList();
}

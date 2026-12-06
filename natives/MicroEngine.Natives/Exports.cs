using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace MicroEngine.Natives;

/// <summary>A function the bindings import: its library, its symbol and the platforms it is declared for (all when empty).</summary>
internal sealed record Import(string Library, string Symbol, IReadOnlyList<string> Platforms)
{
    public bool AppliesTo(string platform) => Platforms.Count == 0 || Platforms.Contains(platform);
}

/// <summary>
/// The export gate (NATIVES-1 §6.5): every function the generated bindings import for a runtime is exported by that
/// runtime's binary, and every symbol a shared library exports is bound, listed in the coverage report, or declared
/// private in the manifest with its reason. A static archive defines the library's internal functions too, so only the
/// first direction is checked there.
/// </summary>
internal static class Exports
{
    /// <summary>The DllImport functions of the generated code in a bindings folder.</summary>
    public static List<Import> Imports(string bindings)
    {
        var folder = Path.Combine(bindings, Generator.GeneratedFolder);
        if (!Directory.Exists(folder)) throw new NativesException($"{folder} does not exist: run `natives generate`.");
        var imports = new List<Import>();
        foreach (var file in Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            var root = CSharpSyntaxTree.ParseText(File.ReadAllText(file)).GetRoot();
            foreach (var method in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
            {
                var attributes = method.AttributeLists.SelectMany(l => l.Attributes).ToList();
                var import = attributes.FirstOrDefault(a => Simple(a) is "DllImport" or "DllImportAttribute");
                if (import?.ArgumentList is not { } args) continue;
                var library = Literal(args.Arguments[0].Expression);
                var entry = args.Arguments.FirstOrDefault(a => a.NameEquals?.Name.Identifier.Text == "EntryPoint") is { } e ? Literal(e.Expression) : method.Identifier.Text;
                var platforms = method.Ancestors().OfType<MemberDeclarationSyntax>().Prepend(method)
                    .SelectMany(m => m.AttributeLists.SelectMany(l => l.Attributes))
                    .Where(a => Simple(a) is "SupportedOSPlatform" or "SupportedOSPlatformAttribute")
                    .Select(a => Literal(a.ArgumentList!.Arguments[0].Expression)).Distinct().Order(StringComparer.Ordinal).ToList();
                imports.Add(new Import(library, entry, platforms));
            }
        }
        return imports;
    }

    static string Simple(AttributeSyntax a) => a.Name switch
    {
        QualifiedNameSyntax q => q.Right.Identifier.Text,
        SimpleNameSyntax s => s.Identifier.Text,
        _ => a.Name.ToString(),
    };

    static string Literal(ExpressionSyntax e) => e is LiteralExpressionSyntax l && l.IsKind(SyntaxKind.StringLiteralExpression)
        ? l.Token.ValueText
        : throw new NativesException($"expected a string literal, found `{e}`.");

    /// <summary>The declarations the coverage report lists as not bound (its "Not bound" section: each reason, then its names).</summary>
    public static HashSet<string> CoverageNames(string bindings)
    {
        var path = Path.Combine(bindings, "coverage.md");
        var names = new HashSet<string>(StringComparer.Ordinal);
        if (!File.Exists(path)) return names;
        var section = "";
        foreach (var line in File.ReadLines(path))
        {
            if (line.StartsWith("## ", StringComparison.Ordinal)) section = line[3..].Trim();
            else if (section == "Not bound" && Regex.Match(line, @"\(\d+\): (.*)$") is { Success: true } m)
                foreach (Match name in Regex.Matches(m.Groups[1].Value, "`([^`]+)`")) names.Add(name.Groups[1].Value);
        }
        return names;
    }

    /// <summary>Where a runtime's binary of a library is, by the name its imports load (how .NET looks for it).</summary>
    public static string LibraryFile(string rid, string library) => Platforms.Names[rid] switch
    {
        "windows" => $"{library}.dll",
        "linux" or "android" => $"lib{library}.so",
        "macos" => $"lib{library}.dylib",
        "ios" => $"{library}.framework/{library}",
        "browser" => $"{library}.a",
        var p => throw new NativesException($"no library file convention for {p}."),
    };

    /// <summary>
    /// The files that hold a library on a made runtime: its shared library or framework binary, or, on a runtime whose
    /// libraries are static archives (the browser; iOS without a framework, as lib&lt;name&gt;.a), every archive of the
    /// runtime, because a program links all of them and a symbol may be in any. Empty when none is there.
    /// </summary>
    public static List<string> LibraryFiles(string rid, string library, string output)
    {
        var conventional = Path.Combine(output, LibraryFile(rid, library));
        if (File.Exists(conventional) && !conventional.EndsWith(".a", StringComparison.Ordinal)) return [conventional];
        var staticLibrary = File.Exists(conventional) || Platforms.Names[rid] == "ios" && File.Exists(Path.Combine(output, $"lib{library}.a"));
        return staticLibrary ? [.. Directory.GetFiles(output, "*.a").Order(StringComparer.Ordinal)] : [];
    }

    /// <summary>The gate on one made runtime: what is wrong, and one line per binary on what was compared.</summary>
    public static (List<string> Problems, List<string> Report) Check(Manifest manifest, string rid, string output)
    {
        var spec = manifest.Bindings ?? throw new NativesException($"{manifest.Name} has no bindings.");
        var bindings = Path.Combine(manifest.Directory, "bindings");
        var imports = Imports(bindings);
        var platform = Platforms.Names[rid];
        var problems = new List<string>();
        var report = new List<string>();
        var libraries = new List<string> { spec.Library };
        if (manifest.Companion is { } companion && companion.Runtimes.Contains(rid)) libraries.Add(companion.Library);
        var bound = imports.Select(i => i.Symbol).ToHashSet(StringComparer.Ordinal);
        var listed = CoverageNames(bindings);
        var privates = spec.PrivateExports.Select(p => (p, Regex: new Regex("^" + Regex.Escape(p.Name).Replace(@"\*", ".*") + "$"))).ToList();
        foreach (var library in libraries.Distinct())
        {
            var files = LibraryFiles(rid, library, output);
            if (files.Count == 0) { problems.Add($"{LibraryFile(rid, library)} is not in the runtime."); continue; }
            var read = files.Select(f => Binaries.Read(f, rid)).ToList();
            var symbols = read.Count == 1 ? read[0] : new Binaries.Symbols(Binaries.Kind.Archive, [.. read.SelectMany(r => r.Names)]);
            var wanted = imports.Where(i => i.Library == library && i.AppliesTo(platform)).Select(i => i.Symbol).Distinct().ToList();
            var missing = wanted.Where(s => !symbols.Names.Contains(s)).Order(StringComparer.Ordinal).ToList();
            var named = string.Join(" + ", files.Select(Path.GetFileName));
            foreach (var m in missing) problems.Add($"{library}: {m} is imported by the bindings but {named} does not export it.");
            var extra = new List<string>();
            if (symbols.IsInterface)
            {
                extra = symbols.Names.Where(s => !bound.Contains(s) && !listed.Contains(s) && !privates.Any(p => p.Regex.IsMatch(s)))
                    .Order(StringComparer.Ordinal).ToList();
                foreach (var x in extra)
                    problems.Add($"{library}: {LibraryFile(rid, library)} exports {x}, which is neither bound, listed in coverage.md nor in bindings.privateExports.");
            }
            report.Add($"{library} ({named}, {symbols.Kind}, {symbols.Names.Count} symbols): {wanted.Count} imports, {missing.Count} missing"
                + (symbols.IsInterface ? $", {extra.Count} exports unaccounted for" : " (a static archive: its internal functions are global too)"));
        }
        return (problems, report);
    }
}

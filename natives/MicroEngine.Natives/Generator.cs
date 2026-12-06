using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace MicroEngine.Natives;

/// <summary>
/// Generates a library's bindings (NATIVES-1 §6.3, ADR 0084): one ClangSharp pass per runtime, with that runtime's C
/// target, merged into one assembly. A declaration that reads the same on every runtime is bound once; one that exists
/// on some runtimes only is bound with [SupportedOSPlatform]; one whose shape differs between runtimes is not bound and
/// is listed in the coverage report with the runtimes it differs on.
/// </summary>
internal sealed class Generator(Manifest manifest, Toolchains toolchains, Builder builder, string work)
{
    public const string GeneratedFolder = "Generated";
    readonly BindingsSpec spec = manifest.Bindings ?? throw new NativesException($"{manifest.Name} has no bindings.");

    /// <summary>natives/&lt;library&gt;/bindings: the bindings project, its generated code and its coverage report.</summary>
    public string Folder => Path.Combine(manifest.Directory, "bindings");

    public string ProjectName => manifest.Package.Id;

    /// <summary>Every generated file, by path relative to <see cref="Folder"/>, and the coverage of the headers.</summary>
    public (SortedDictionary<string, string> Files, Coverage Coverage) Generate()
    {
        var sources = builder.Sources();
        var tree = Path.Combine(work, "bindings", manifest.Name);
        if (Directory.Exists(tree)) Directory.Delete(tree, recursive: true);
        Directory.CreateDirectory(tree);
        var include = Path.Combine(sources, spec.Include);
        var api = Path.Combine(sources, spec.Api);
        var (traversed, skipped) = ApiHeaders(api);
        var unit = Path.Combine(tree, "unit.h");
        File.WriteAllText(unit, string.Concat(spec.Headers.Select(h => $"#include <{h}>\n")));

        var rids = manifest.Runtimes.Keys.ToList();
        var passes = new List<Pass>();
        var inventory = new Inventory();
        foreach (var rid in rids)
        {
            var target = toolchains.Bindings.Target(rid);
            var output = Path.Combine(tree, $"{rid}.cs");
            RunGenerator(unit, [include], traversed, spec.Library, target, spec.Exclude.Select(e => e.Name), output);
            passes.Add(new Pass(rid, File.ReadAllText(output)));
            inventory.Read(Clang, ClangArguments(target, [include]), unit, traversed, rid, tree);
        }
        var merged = Compilable(Merge(passes, spec.Class), spec.Namespace, spec.Class);

        var files = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var header = Header();
        files[$"{GeneratedFolder}/{spec.Class}.g.cs"] = Emit(header, merged, spec.Namespace, spec.Class, assemblyAttributes: true);

        Merged? companion = null;
        if (manifest.Companion is { } c)
        {
            var companionHeader = Path.Combine(manifest.Directory, c.Header);
            var companionPasses = new List<Pass>();
            foreach (var rid in c.Runtimes)
            {
                var target = toolchains.Bindings.Target(rid);
                var output = Path.Combine(tree, $"companion-{rid}.cs");
                RunGenerator(companionHeader, [include, Path.GetDirectoryName(companionHeader)!], [companionHeader], c.Library, target, [], output);
                companionPasses.Add(new Pass(rid, File.ReadAllText(output)));
            }
            companion = Merge(companionPasses, spec.Class, allRuntimes: rids);
            // Helper attributes are already in the library's file.
            companion = companion with { Types = [.. companion.Types.Where(t => !merged.Types.Any(m => m.Name == t.Name))] };
            files[$"{GeneratedFolder}/{spec.Class}.Companion.g.cs"] = Emit(header, companion, spec.Namespace, spec.Class, assemblyAttributes: false);
        }

        files[$"{ProjectName}.csproj"] = Project();
        var ported = Ported();
        var coverage = Coverage.Compute(spec, inventory, merged, companion, ported, skipped, rids);
        files["coverage.md"] = coverage.Report(manifest, Describe());
        return (files, coverage);
    }

    /// <summary>The generated files that differ from what is on disk, and generated files on disk nothing generates now.</summary>
    public static List<string> Compare(string folder, SortedDictionary<string, string> files)
    {
        var differences = files.Where(f => !File.Exists(Path.Combine(folder, f.Key)) || File.ReadAllText(Path.Combine(folder, f.Key)).ReplaceLineEndings("\n") != f.Value)
            .Select(f => f.Key).ToList();
        differences.AddRange(Stale(folder, files));
        return differences;
    }

    public static void Write(string folder, SortedDictionary<string, string> files)
    {
        foreach (var stale in Stale(folder, files)) File.Delete(Path.Combine(folder, stale));
        foreach (var (path, content) in files)
        {
            var full = Path.Combine(folder, path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, content);
        }
    }

    static IEnumerable<string> Stale(string folder, SortedDictionary<string, string> files)
    {
        var generated = Path.Combine(folder, GeneratedFolder);
        if (!Directory.Exists(generated)) return [];
        return Directory.GetFiles(generated, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(folder, f).Replace('\\', '/')).Where(f => !files.ContainsKey(f)).ToList();
    }

    /// <summary>The headers in the API folder that are traversed, and those skipped with their reason.</summary>
    (List<string> Traversed, List<(string File, string Reason)> Skipped) ApiHeaders(string api)
    {
        if (!Directory.Exists(api)) throw new NativesException($"bindings.api: {api} does not exist.");
        var traversed = new List<string>();
        var skipped = new List<(string, string)>();
        var used = new HashSet<string>();
        foreach (var file in Directory.GetFiles(api, "*.h").Order(StringComparer.Ordinal))
        {
            var name = Path.GetFileName(file);
            var skip = spec.SkipHeaders.FirstOrDefault(s => Glob(s.Name).IsMatch(name));
            if (skip is null) traversed.Add(file);
            else { skipped.Add((name, skip.Reason)); used.Add(skip.Name); }
        }
        foreach (var unused in spec.SkipHeaders.Where(s => !used.Contains(s.Name)))
            throw new NativesException($"bindings.skipHeaders: {unused.Name} matches no header in {spec.Api}.");
        return (traversed, skipped);
    }

    static Regex Glob(string pattern) => new("^" + Regex.Escape(pattern).Replace(@"\*", ".*") + "$");

    /// <summary>What decides the generated code besides the headers: the generator and the compiler headers.</summary>
    public string Describe() => $"{toolchains.Bindings.Tool} {ToolVersion()}, clang builtin headers {Path.GetFileName(ResourceDirectory())}";

    internal List<string> ClangArguments(BindingsTarget target, IEnumerable<string> includes) =>
    [
        $"--target={target.Triple}", "-ffreestanding", "-std=c17", "-Wno-error=implicit-function-declaration",
        .. includes.Select(i => $"-I{Slash(i)}"),
        $"-I{Slash(toolchains.Bindings.HeadersPath())}",
        .. spec.Defines.Select(d => $"-D{d.Name}"),
    ];

    void RunGenerator(string file, IEnumerable<string> includes, IEnumerable<string> traverse, string library, BindingsTarget target,
        IEnumerable<string> exclude, string output)
    {
        var rsp = new List<string>
        {
            "--language", "c", "--std", "c17", "--file", Slash(file),
            "--resource-directory", Slash(ResourceDirectory()),
            "--library-path", library, "--namespace", spec.Namespace, "--method-class-name", spec.Class,
            "--config", "file=single", "--config", $"types={target.Types}",
            "--generate", "file-scoped-namespaces", "--generate", "macro-bindings", "--generate", "funcs-with-body=false",
            "--generate", "disable-runtime-marshalling", "--generate", "helper-types",
            "--remap", "char=byte",
            "--output", Slash(output),
        };
        foreach (var i in includes.Append(toolchains.Bindings.HeadersPath())) rsp.AddRange(["--include-directory", Slash(i)]);
        foreach (var d in spec.Defines) rsp.AddRange(["--define-macro", d.Name]);
        foreach (var t in traverse) rsp.AddRange(["--traverse", Slash(t)]);
        foreach (var e in exclude) rsp.AddRange(["--exclude", e]);
        foreach (var a in new[] { $"--target={target.Triple}", "-ffreestanding", "-Wno-error=implicit-function-declaration" }) rsp.AddRange(["--additional", a]);
        var rspFile = output + ".rsp";
        File.WriteAllLines(rspFile, rsp);
        // The generator's exit code counts its diagnostics, warnings included: a failure is a skipped file or an error.
        var (_, log) = Shell.Capture(Tool(), ["@" + rspFile], Repository.Root());
        File.WriteAllText(output + ".log", log);
        if (!File.Exists(output) || Regex.IsMatch(log, @"(^|\s)(fatal )?error:|Skipping '", RegexOptions.Multiline))
            throw new NativesException($"{toolchains.Bindings.Tool} failed for {target.Triple}:\n{string.Join('\n', log.Split('\n').Where(l => l.Contains("error") || l.Contains("Skipping")).Take(20))}");
    }

    string ResourceDirectory()
    {
        var clang = Path.Combine(toolchains.Emscripten.Packs().Sdk, "lib", "clang");
        return Directory.GetDirectories(clang).OrderBy(d => int.TryParse(Path.GetFileName(d), out var v) ? v : 0).LastOrDefault()
            ?? throw new NativesException($"no clang builtin headers under {clang}.");
    }

    internal string Clang => Path.Combine(toolchains.Emscripten.Packs().Sdk, "bin", OperatingSystem.IsWindows() ? "clang.exe" : "clang");

    string ToolVersion() => toolchains.Bindings.Version;

    /// <summary>The generator's executable, installed at its pinned version into the work tree the first time.</summary>
    string Tool()
    {
        var folder = Path.Combine(work, "tools", $"{toolchains.Bindings.Tool}-{toolchains.Bindings.Version}".ToLowerInvariant());
        // The launcher dotnet writes: an executable, or on Windows a .cmd for a tool with per-platform packages.
        string? Launcher() => (OperatingSystem.IsWindows() ? new[] { ".exe", ".cmd" } : [""])
            .Select(extension => Path.Combine(folder, toolchains.Bindings.Tool + extension)).FirstOrDefault(File.Exists);
        if (Launcher() is { } installed) return installed;
        Shell.Run("dotnet", ["tool", "install", toolchains.Bindings.Tool, "--version", toolchains.Bindings.Version, "--tool-path", folder]);
        return Launcher() ?? throw new NativesException($"dotnet tool install wrote no launcher for {toolchains.Bindings.Tool} in {folder}.");
    }

    /// <summary>The names the hand-written files of the bindings folder declare in the class (ported macros and inline functions).</summary>
    public SortedDictionary<string, string> Ported()
    {
        var names = new SortedDictionary<string, string>(StringComparer.Ordinal);
        if (!Directory.Exists(Folder)) return names;
        foreach (var file in Directory.GetFiles(Folder, "*.cs", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            var relative = Path.GetRelativePath(Folder, file).Replace('\\', '/');
            if (relative.StartsWith(GeneratedFolder + "/", StringComparison.Ordinal) || relative.StartsWith("obj/", StringComparison.Ordinal) || relative.StartsWith("bin/", StringComparison.Ordinal)) continue;
            var root = CSharpSyntaxTree.ParseText(File.ReadAllText(file)).GetCompilationUnitRoot();
            foreach (var type in root.DescendantNodes().OfType<ClassDeclarationSyntax>().Where(c => c.Identifier.Text == spec.Class))
                foreach (var member in type.Members)
                    foreach (var name in MemberNames(member))
                        names[name] = relative;
        }
        return names;
    }

    string Header() =>
        $"""
        // <auto-generated>
        //   Generated by `natives generate {manifest.Name}` from the headers of {manifest.Upstream.Repository} {manifest.Upstream.Version}
        //   (commit {manifest.Upstream.Commit}) with {Describe()}. Do not edit: regenerate.
        // </auto-generated>
        """;

    string Project() => manifest.Package.BindingsPackage ? PackageProject() : $"""
        <Project Sdk="Microsoft.NET.Sdk">
          <!-- Generated by `natives generate {manifest.Name}` (natives/README.md): the C# bindings of {manifest.Upstream.Repository.Split('/').Last()} {manifest.Upstream.Version}, every
               declaration of its API that .NET can call, generated from its headers. What is not bound, and why, is in
               coverage.md. Hand-written files next to this project port the C macros and inline functions. -->
          <PropertyGroup>
            <AssemblyName>{ProjectName}</AssemblyName>
            <RootNamespace>{spec.Namespace}</RootNamespace>
            <IsTrimmable>true</IsTrimmable>
            <IsAotCompatible>true</IsAotCompatible>
            <IsPackable>false</IsPackable>
          </PropertyGroup>
        </Project>

        """;

    /// <summary>The bindings as a package engine packages depend on (<c>package.bindingsPackage</c>).</summary>
    string PackageProject() =>
        $"""
        <Project Sdk="Microsoft.NET.Sdk">
          <!-- Generated by `natives generate {manifest.Name}` (natives/README.md): the C# bindings of {manifest.Upstream.Repository.Split('/').Last()} {manifest.Upstream.Version}, every
               declaration of its API that .NET can call, generated from its headers. What is not bound, and why, is in
               coverage.md. Hand-written files next to this project port the C macros and inline functions. -->
          <PropertyGroup>
            <AssemblyName>{ProjectName}</AssemblyName>
            <RootNamespace>{spec.Namespace}</RootNamespace>
            <IsTrimmable>true</IsTrimmable>
            <IsAotCompatible>true</IsAotCompatible>
            <PackageId>{manifest.Package.Id}</PackageId>
            <Description>{System.Security.SecurityElement.Escape($"C# bindings of {manifest.Upstream.Repository.Split('/').Last()} {manifest.Upstream.Version} (commit {manifest.Upstream.Commit}): every declaration of its API that .NET can call, generated from its headers.")}</Description>
          </PropertyGroup>
          <!-- The natives these declarations call: desktop and browser games get them with this package. An Android or
               iOS app references {manifest.Package.Id}.Android or .iOS itself (natives/README.md, Packages). The
               driver's probes pass the natives they test themselves, before any package of them exists. -->
          <ItemGroup Condition="'$(MicroEngineNativesProbe)' != 'true'">
        {NativeReferences()}  </ItemGroup>
        </Project>

        """;

    string NativeReferences() =>
        string.Concat(NativeFamilies().Select(f => $"    <PackageReference Include=\"{manifest.Package.Id}.{f}\" Version=\"$(Version)\" />" + "\n"));

    /// <summary>The native packages the bindings package depends on: the families every game of a framework restores.</summary>
    IEnumerable<string> NativeFamilies() => Packer.Families(manifest).Where(f => f is "Desktop" or "Browser");

    // ---------------------------------------------------------------- merging

    internal sealed record Pass(string Rid, string Text);

    /// <summary>One top-level type or one member of the functions class, as each runtime generated it.</summary>
    internal sealed record Unit(string Key, string Name, bool IsType, string Text, IReadOnlyList<string> Runtimes);

    internal sealed record Dropped(string Name, bool IsType, string Reason);

    internal sealed record Merged(List<Unit> Types, List<Unit> Members, List<Dropped> Dropped)
    {
        public IEnumerable<string> BoundNames => Types.Concat(Members).Select(u => u.Name);
    }

    /// <summary>
    /// Merges the runtimes' passes. Declarations are compared by shape: ClangSharp's type-name annotations are ignored,
    /// and integer types of the same size compare equal (an enum is int on Windows and unsigned elsewhere; the call is
    /// the same). The text emitted is the one most runtimes generated.
    /// </summary>
    internal static Merged Merge(List<Pass> passes, string className, IReadOnlyList<string>? allRuntimes = null)
    {
        var everyRuntime = allRuntimes ?? passes.Select(p => p.Rid).ToList();
        var order = new List<string>();
        var variants = new Dictionary<string, List<(string Rid, MemberDeclarationSyntax Node, string Text, string Shape)>>();
        foreach (var pass in passes)
        {
            var root = CSharpSyntaxTree.ParseText(pass.Text).GetCompilationUnitRoot();
            var ns = root.Members.OfType<BaseNamespaceDeclarationSyntax>().Single();
            foreach (var member in ns.Members)
            {
                if (member is ClassDeclarationSyntax c && c.Identifier.Text == className)
                    foreach (var inner in c.Members) Add("member", inner, pass.Rid);
                else Add("type", member, pass.Rid);
            }
        }

        void Add(string kind, MemberDeclarationSyntax node, string rid)
        {
            node = (MemberDeclarationSyntax)new LongRewriter().Visit(node)!;
            var key = $"{kind}:{string.Join(",", MemberNames(node))}";
            if (!variants.TryGetValue(key, out var list)) { variants[key] = list = []; order.Add(key); }
            var text = node.NormalizeWhitespace().ToFullString();
            list.Add((rid, node, text, Shape(node)));
        }

        var types = new List<Unit>();
        var members = new List<Unit>();
        var dropped = new List<Dropped>();
        foreach (var key in order)
        {
            var list = variants[key];
            var isType = key.StartsWith("type:", StringComparison.Ordinal);
            var name = key[(key.IndexOf(':') + 1)..];
            if (list.Any(v => v.Node.ContainsDiagnostics))
            {
                dropped.Add(new Dropped(name, isType, "the generator writes no valid C# for it (its value is something only a C compiler provides, such as `__func__`)"));
                continue;
            }
            var shapes = list.GroupBy(v => v.Shape).ToList();
            if (shapes.Count > 1)
            {
                var groups = string.Join("; ", shapes.Select(s => string.Join(", ", s.Select(v => v.Rid))));
                var reason = list.Any(v => v.Text.Contains("\"va_list\"", StringComparison.Ordinal))
                    ? "takes a `va_list`, whose layout differs between platforms; a companion binds it when needed"
                    : $"its declaration differs between runtimes ({groups})";
                dropped.Add(new Dropped(name, isType, reason));
                continue;
            }
            var text = list.GroupBy(v => v.Text).OrderByDescending(g => g.Count()).ThenBy(g => everyRuntime.ToList().IndexOf(g.First().Rid)).First().Key;
            var present = list.Select(v => v.Rid).ToList();
            if (present.Count < everyRuntime.Count)
            {
                var platforms = present.Select(r => Platforms.Names[r]).Distinct().Order(StringComparer.Ordinal);
                text = string.Concat(platforms.Select(p => $"[System.Runtime.Versioning.SupportedOSPlatform(\"{p}\")]\n")) + text;
            }
            (isType ? types : members).Add(new Unit(key, name, isType, text, present));
        }

        // A declaration that names a type which is not bound cannot be bound either.
        for (var changed = true; changed;)
        {
            changed = false;
            var missing = dropped.Where(d => d.IsType).Select(d => d.Name).ToHashSet(StringComparer.Ordinal);
            foreach (var list in new[] { types, members })
                foreach (var unit in list.ToList())
                {
                    var uses = CSharpSyntaxTree.ParseText(unit.Text).GetRoot().DescendantNodes().OfType<IdentifierNameSyntax>()
                        .Select(i => i.Identifier.Text).FirstOrDefault(missing.Contains);
                    if (uses is null) continue;
                    list.Remove(unit);
                    dropped.Add(new Dropped(unit.Name, unit.IsType, $"uses `{uses}`, which is not bound"));
                    changed = true;
                }
        }
        return new Merged(types, members, dropped);
    }

    /// <summary>The names a member declares: a method's, a field's variables, a property's, a type's.</summary>
    internal static IEnumerable<string> MemberNames(MemberDeclarationSyntax member) => member switch
    {
        BaseTypeDeclarationSyntax t => [t.Identifier.Text],
        DelegateDeclarationSyntax d => [d.Identifier.Text],
        MethodDeclarationSyntax m => [m.Identifier.Text],
        BaseFieldDeclarationSyntax f => f.Declaration.Variables.Select(v => v.Identifier.Text),
        PropertyDeclarationSyntax p => [p.Identifier.Text],
        _ => [],
    };

    static readonly Dictionary<string, string> IntegerSizes = new()
    {
        ["sbyte"] = "i8", ["byte"] = "i8", ["short"] = "i16", ["ushort"] = "i16", ["int"] = "i32", ["uint"] = "i32",
        ["long"] = "i64", ["ulong"] = "i64", ["nint"] = "iptr", ["nuint"] = "iptr",
    };

    /// <summary>What two runtimes must agree on for one binding to serve both.</summary>
    internal static string Shape(MemberDeclarationSyntax node)
    {
        var stripped = (MemberDeclarationSyntax)new ValueNormalizer().Visit(new AnnotationRemover().Visit(node)!)!;
        // A constant's C# type follows how the C literal is spelled (UL on LP64, ULL elsewhere): its value is what calls use.
        if (stripped is FieldDeclarationSyntax f && f.Modifiers.Any(SyntaxKind.ConstKeyword))
            stripped = f.WithDeclaration(f.Declaration.WithType(SyntaxFactory.IdentifierName("constant")));
        if (stripped is EnumDeclarationSyntax { BaseList: null } e)
            stripped = e.WithBaseList(SyntaxFactory.BaseList(SyntaxFactory.SingletonSeparatedList<BaseTypeSyntax>(SyntaxFactory.SimpleBaseType(SyntaxFactory.ParseTypeName("int")))));
        var text = stripped.NormalizeWhitespace().ToFullString();
        return Regex.Replace(text, @"\b(sbyte|byte|short|ushort|int|uint|long|ulong|nint|nuint)\b", m => IntegerSizes[m.Value]);
    }

    /// <summary>
    /// Writes values as numbers alone: ClangSharp casts an enum's values to its underlying type when that type is not
    /// the literal's (int on Windows, unsigned elsewhere), and a literal's suffix follows the C spelling.
    /// </summary>
    sealed class ValueNormalizer : CSharpSyntaxRewriter
    {
        public override SyntaxNode? VisitCastExpression(CastExpressionSyntax node) =>
            node.Type is PredefinedTypeSyntax p && IntegerSizes.ContainsKey(p.Keyword.Text) ? Visit(node.Expression) : base.VisitCastExpression(node);

        public override SyntaxNode? VisitCheckedExpression(CheckedExpressionSyntax node) =>
            node.IsKind(SyntaxKind.UncheckedExpression) ? Visit(node.Expression) : base.VisitCheckedExpression(node);

        public override SyntaxNode? VisitParenthesizedExpression(ParenthesizedExpressionSyntax node)
        {
            var inner = Visit(node.Expression);
            return inner is LiteralExpressionSyntax or IdentifierNameSyntax or ParenthesizedExpressionSyntax ? inner : node.WithExpression((ExpressionSyntax)inner!);
        }

        public override SyntaxNode? VisitLiteralExpression(LiteralExpressionSyntax node)
        {
            if (!node.IsKind(SyntaxKind.NumericLiteralExpression)) return node;
            var text = node.Token.Text;
            var trimmed = text.TrimEnd('u', 'U', 'l', 'L');
            return trimmed == text ? node : node.WithToken(SyntaxFactory.ParseToken(trimmed));
        }
    }

    /// <summary>Removes [NativeTypeName] and other annotations that describe the C source, not the call.</summary>
    sealed class AnnotationRemover : CSharpSyntaxRewriter
    {
        public override SyntaxNode? VisitAttributeList(AttributeListSyntax node)
        {
            var kept = node.Attributes.Where(a => a.Name.ToString() is not ("NativeTypeName" or "NativeAnnotation")).ToList();
            if (kept.Count == node.Attributes.Count) return node;
            return kept.Count == 0 ? null : node.WithAttributes(SyntaxFactory.SeparatedList(kept));
        }
    }

    /// <summary>
    /// C's long is 32 bits on Windows and pointer-sized elsewhere; ClangSharp writes int or nint accordingly. Written as
    /// .NET's CLong and CULong, one declaration serves every runtime.
    /// </summary>
    sealed class LongRewriter : CSharpSyntaxRewriter
    {
        static readonly Regex Long = new(@"^(const )?(unsigned )?long( const)?(?<stars>( ?\*)*)$");

        static TypeSyntax? Replace(SyntaxList<AttributeListSyntax> lists, TypeSyntax type, bool returnTarget)
        {
            foreach (var list in lists)
            {
                if (returnTarget != (list.Target?.Identifier.Text == "return")) continue;
                foreach (var a in list.Attributes)
                {
                    if (a.Name.ToString() != "NativeTypeName" || a.ArgumentList?.Arguments.FirstOrDefault()?.Expression is not LiteralExpressionSyntax lit) continue;
                    var m = Long.Match(lit.Token.ValueText);
                    if (!m.Success) continue;
                    var stars = m.Groups["stars"].Value.Count(ch => ch == '*');
                    return SyntaxFactory.ParseTypeName((m.Groups[2].Success ? "CULong" : "CLong") + new string('*', stars)).WithTriviaFrom(type);
                }
            }
            return null;
        }

        public override SyntaxNode? VisitParameter(ParameterSyntax node) =>
            node.Type is { } t && Replace(node.AttributeLists, t, false) is { } r ? node.WithType(r) : base.VisitParameter(node);

        public override SyntaxNode? VisitMethodDeclaration(MethodDeclarationSyntax node)
        {
            var visited = (MethodDeclarationSyntax)base.VisitMethodDeclaration(node)!;
            return Replace(node.AttributeLists, visited.ReturnType, true) is { } r ? visited.WithReturnType(r) : visited;
        }

        public override SyntaxNode? VisitFieldDeclaration(FieldDeclarationSyntax node) =>
            Replace(node.AttributeLists, node.Declaration.Type, false) is { } r && !node.Modifiers.Any(SyntaxKind.ConstKeyword)
                ? node.WithDeclaration(node.Declaration.WithType(r))
                : base.VisitFieldDeclaration(node);
    }

    /// <summary>
    /// Compiles what would be emitted and drops each declaration the C# compiler rejects (a macro whose value C
    /// accepts and C# does not, such as an int used as a condition), with the compiler's message, until it compiles.
    /// </summary>
    internal static Merged Compilable(Merged merged, string ns, string className)
    {
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Select(p => MetadataReference.CreateFromFile(p)).ToList();
        var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true);
        for (var round = 0; ; round++)
        {
            var text = Emit("", merged, ns, className, assemblyAttributes: true);
            var syntax = CSharpSyntaxTree.ParseText(text, path: "generated.cs");
            var errors = CSharpCompilation.Create("check", [syntax], references, options).GetDiagnostics()
                .Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
            if (errors.Count == 0) return merged;
            if (round == 20) throw new NativesException($"the generated code does not compile: {errors[0]}");
            var root = syntax.GetRoot();
            var rejected = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var error in errors)
            {
                var member = root.FindNode(error.Location.SourceSpan).AncestorsAndSelf().OfType<MemberDeclarationSyntax>()
                    .FirstOrDefault(m => m.Parent is BaseNamespaceDeclarationSyntax || m.Parent is ClassDeclarationSyntax c && c.Identifier.Text == className && c.Parent is BaseNamespaceDeclarationSyntax);
                if (member is null || member is ClassDeclarationSyntax { Identifier.Text: var n } && n == className)
                    throw new NativesException($"the generated code does not compile: {error}");
                foreach (var name in MemberNames(member)) rejected.TryAdd(name, error.GetMessage(System.Globalization.CultureInfo.InvariantCulture));
            }
            var dropped = merged.Dropped.Concat(rejected.Select(r =>
                new Dropped(r.Key, merged.Types.Any(t => t.Name == r.Key), $"the generator writes C# that does not compile for it ({r.Value.TrimEnd('.')})")));
            merged = new Merged([.. merged.Types.Where(t => !rejected.ContainsKey(t.Name))], [.. merged.Members.Where(m => !rejected.ContainsKey(m.Name))], [.. dropped]);
        }
    }

    static string Emit(string header, Merged merged, string ns, string className, bool assemblyAttributes)
    {
        var text = new StringBuilder();
        text.Append(header).Append("\n\n");
        text.Append("using System;\nusing System.Diagnostics;\nusing System.Runtime.CompilerServices;\nusing System.Runtime.InteropServices;\n\n");
        if (assemblyAttributes) text.Append("[assembly: DisableRuntimeMarshalling]\n\n");
        text.Append("namespace ").Append(ns).Append(";\n");
        foreach (var unit in merged.Types) text.Append('\n').Append(unit.Text.Replace("\r\n", "\n")).Append('\n');
        if (merged.Members.Count > 0)
        {
            text.Append($"\npublic static unsafe partial class {className}\n{{\n");
            var first = true;
            foreach (var unit in merged.Members)
            {
                if (!first) text.Append('\n');
                first = false;
                foreach (var line in unit.Text.Replace("\r\n", "\n").Split('\n')) text.Append(line.Length == 0 ? "" : "    " + line).Append('\n');
            }
            text.Append("}\n");
        }
        return text.ToString();
    }

    static string Slash(string path) => path.Replace('\\', '/');
}

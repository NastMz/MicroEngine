using System.Text.RegularExpressions;

namespace MicroEngine.Natives;

/// <summary>
/// How a library's bindings are generated (NATIVES-1 §6.3): the headers a program includes, the folder whose headers
/// declare the library's API, and every choice that leaves something out, each with its reason. The generated code,
/// the coverage report and the bindings project live in natives/&lt;library&gt;/bindings.
/// </summary>
internal sealed record BindingsSpec
{
    /// <summary>The namespace of the generated code.</summary>
    public required string Namespace { get; init; }
    /// <summary>The static class that holds the functions and constants.</summary>
    public required string Class { get; init; }
    /// <summary>The library name the imports load (DllImport): the runtime files are named after it.</summary>
    public required string Library { get; init; }
    /// <summary>The include folder, relative to the source root.</summary>
    public required string Include { get; init; }
    /// <summary>What a program includes to use the library, as written after #include.</summary>
    public required List<string> Headers { get; init; }
    /// <summary>The folder, relative to the source root, whose headers declare the library's API.</summary>
    public required string Api { get; init; }
    /// <summary>Headers in <see cref="Api"/> that do not declare the library's API (file names, * allowed).</summary>
    public List<Reasoned> SkipHeaders { get; init; } = [];
    /// <summary>Preprocessor definitions for generation, each with why.</summary>
    public List<Reasoned> Defines { get; init; } = [];
    /// <summary>Declarations left out on purpose.</summary>
    public List<Reasoned> Exclude { get; init; } = [];
    /// <summary>Declarations the generator cannot bind (C macros and inline functions) and that are not ported, each with why.</summary>
    public List<Reasoned> NotBound { get; init; } = [];
    /// <summary>
    /// Symbols a shared library exports that its API headers do not declare (entry points the platform calls, the
    /// library's own internals), each with why; * matches any text. The export gate fails on any other unbound export.
    /// </summary>
    public List<Reasoned> PrivateExports { get; init; } = [];
    /// <summary>
    /// Expressions that use the ported macros and inline functions, evaluated by a C program built from the same headers
    /// and by C# with the bindings; every ported name appears in one.
    /// </summary>
    public List<ValueCheck> Checks { get; init; } = [];

    public void Validate(List<string> errors)
    {
        if (!Regex.IsMatch(Namespace, @"^[A-Za-z_][A-Za-z0-9_]*(\.[A-Za-z_][A-Za-z0-9_]*)*$")) errors.Add($"bindings.namespace '{Namespace}' is not a namespace.");
        if (!Regex.IsMatch(Class, "^[A-Za-z_][A-Za-z0-9_]*$")) errors.Add($"bindings.class '{Class}' is not a class name.");
        if (!Regex.IsMatch(Library, @"^[A-Za-z0-9_.-]+$")) errors.Add($"bindings.library '{Library}' is not a library name.");
        if (Headers.Count == 0) errors.Add("bindings.headers is empty.");
        foreach (var path in new[] { Include, Api })
            if (path.Contains("..") || Path.IsPathRooted(path)) errors.Add($"bindings: '{path}' must be a relative path inside the sources.");
        foreach (var (list, at) in new[] { (SkipHeaders, "skipHeaders"), (Defines, "defines"), (Exclude, "exclude"), (NotBound, "notBound"), (PrivateExports, "privateExports") })
        {
            foreach (var item in list)
                if (string.IsNullOrWhiteSpace(item.Reason)) errors.Add($"bindings.{at}: {item.Name} has no reason.");
            foreach (var name in list.GroupBy(i => i.Name).Where(g => g.Count() > 1).Select(g => g.Key))
                errors.Add($"bindings.{at}: {name} is listed twice.");
        }
        foreach (var name in Exclude.Select(e => e.Name).Intersect(NotBound.Select(n => n.Name)))
            errors.Add($"bindings: {name} is both excluded and not bound.");
        foreach (var check in Checks)
            if (string.IsNullOrWhiteSpace(check.C) || string.IsNullOrWhiteSpace(check.CSharp)) errors.Add("bindings.checks: every check needs both expressions.");
    }

    /// <summary>A check whose expression reads the same in C and C# can be written once.</summary>
    public static ValueCheck Same(string expression) => new() { C = expression, CSharp = expression };
}

/// <summary>A name with the reason it is treated as it is.</summary>
internal sealed record Reasoned
{
    public required string Name { get; init; }
    public required string Reason { get; init; }
}

/// <summary>
/// One value computed by C and by C#; integers are compared as 64-bit values. <c>expression</c> sets both forms when
/// they read the same; <c>c</c> and <c>cSharp</c> set them apart.
/// </summary>
internal sealed record ValueCheck
{
    public string? Expression
    {
        get => C == CSharp ? C : null;
        init { C = value; CSharp = value; }
    }

    public string? C { get; init; }
    public string? CSharp { get; init; }
}

/// <summary>
/// A companion (NATIVES-1 §6.4): C sources that call the library with signatures .NET can use everywhere (a fixed
/// format for a variadic function, pointers for structs passed by value), built for the listed runtimes into a library
/// of their own in the same native package, and bound by the same generator.
/// </summary>
internal sealed record CompanionSpec
{
    /// <summary>The companion library's name (its file and the imports' library name).</summary>
    public required string Library { get; init; }
    /// <summary>C sources, relative to the manifest's folder.</summary>
    public required List<string> Sources { get; init; }
    /// <summary>The header that declares what the companion exports, relative to the manifest's folder.</summary>
    public required string Header { get; init; }
    /// <summary>
    /// The runtimes the companion is built for; its bindings are marked as supported on those platforms only. A runtime
    /// whose recipe has a project of its own builds the companion there (linked with the library), any toolchain.
    /// </summary>
    public required List<string> Runtimes { get; init; }

    public void Validate(List<string> errors, Manifest manifest)
    {
        if (!Regex.IsMatch(Library, @"^[A-Za-z0-9_.-]+$")) errors.Add($"companion.library '{Library}' is not a library name.");
        if (Sources.Count == 0) errors.Add("companion.sources is empty.");
        foreach (var path in Sources.Append(Header))
        {
            if (path.Contains("..") || Path.IsPathRooted(path)) errors.Add($"companion: '{path}' must be a relative path inside the library's folder.");
            else if (!File.Exists(Path.Combine(manifest.Directory, path))) errors.Add($"companion: {path} does not exist.");
        }
        if (Runtimes.Count == 0) errors.Add("companion.runtimes is empty.");
        foreach (var rid in Runtimes)
        {
            if (!manifest.Runtimes.TryGetValue(rid, out var entry)) errors.Add($"companion.runtimes: {manifest.Name} has no runtime {rid}.");
            else if (entry.Build is null) errors.Add($"companion.runtimes: {rid} uses an official artifact; a companion is built only with a runtime the driver builds.");
            else if (entry.Build.Toolchain != "emscripten" && entry.Build.Project is null)
                errors.Add($"companion.runtimes: {rid} builds with {entry.Build.Toolchain}; the driver builds companions with Emscripten only, and other toolchains through the recipe's own project.");
        }
    }
}

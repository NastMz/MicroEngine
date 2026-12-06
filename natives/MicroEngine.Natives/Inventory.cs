using System.Text.Json;
using System.Text.RegularExpressions;

namespace MicroEngine.Natives;

/// <summary>
/// Every declaration a library's API headers make, read by clang independently of the generator: functions (with
/// whether they are variadic or inline), structs, unions, enums, typedefs, variables and macros. The coverage report
/// compares it with what was bound, so nothing the headers declare goes missing unnoticed.
/// </summary>
internal sealed class Inventory
{
    internal sealed record Declaration(string Name, string Kind, string File)
    {
        public SortedSet<string> Runtimes { get; } = new(StringComparer.Ordinal);
    }

    /// <summary>Kinds: function, variadic, inline, struct, union, enum, constant, typedef, variable, macro, function-macro, empty-macro.</summary>
    public SortedDictionary<string, Declaration> Items { get; } = new(StringComparer.Ordinal);

    public void Read(string clang, List<string> arguments, string unit, List<string> headers, string rid, string tree)
    {
        var files = headers.ToDictionary(Normalize, h => Path.GetFileName(h));
        var ast = Path.Combine(tree, $"{rid}.ast.json");
        Shell.ToFile(clang, [.. arguments, "-fsyntax-only", "-Xclang", "-ast-dump=json", Slash(unit)], ast);
        ReadAst(File.ReadAllBytes(ast), files, rid);
        File.Delete(ast);
        var macros = Path.Combine(tree, $"{rid}.macros.txt");
        Shell.ToFile(clang, [.. arguments, "-E", "-dD", Slash(unit)], macros);
        ReadMacros(File.ReadAllLines(macros), files, rid);
    }

    void Add(string name, string kind, string file, string rid)
    {
        if (!Items.TryGetValue(name, out var item)) Items[name] = item = new Declaration(name, kind, file);
        item.Runtimes.Add(rid);
    }

    internal void ReadAst(byte[] json, Dictionary<string, string> files, string rid)
    {
        using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 4096 });
        // Clang writes a location's file only when it changes from the previous location written: the walk follows them
        // all in document order.
        string? last = null;
        foreach (var node in doc.RootElement.GetProperty("inner").EnumerateArray())
        {
            string? file = null;
            foreach (var property in node.EnumerateObject())
            {
                if (property.Name == "loc") file = Location(property.Value, ref last) ?? last;
                else if (property.Name is "range" or "inner") Walk(property.Value, ref last);
            }
            if (file is null || !files.TryGetValue(Normalize(file), out var header)) continue;
            if (node.TryGetProperty("isImplicit", out var implicitFlag) && implicitFlag.GetBoolean()) continue;
            var kind = node.GetProperty("kind").GetString();
            var name = node.TryGetProperty("name", out var n) ? n.GetString() : null;
            switch (kind)
            {
                case "FunctionDecl" when name is not null:
                    var type = node.GetProperty("type").GetProperty("qualType").GetString() ?? "";
                    var inline = node.TryGetProperty("inline", out var i) && i.GetBoolean()
                        || node.TryGetProperty("storageClass", out var s) && s.GetString() == "static";
                    Add(name, type.Contains("...)") ? "variadic" : inline ? "inline" : "function", header, rid);
                    break;
                case "RecordDecl" when name is not null:
                    Add(name, node.TryGetProperty("tagUsed", out var tag) ? tag.GetString()! : "struct", header, rid);
                    break;
                case "EnumDecl" when name is not null:
                    Add(name, "enum", header, rid);
                    break;
                case "EnumDecl":
                    // An unnamed enum's constants are declarations of their own.
                    if (node.TryGetProperty("inner", out var constants))
                        foreach (var c in constants.EnumerateArray())
                            if (c.GetProperty("kind").GetString() == "EnumConstantDecl") Add(c.GetProperty("name").GetString()!, "constant", header, rid);
                    break;
                case "TypedefDecl" when name is not null:
                    Add(name, "typedef", header, rid);
                    break;
                case "VarDecl" when name is not null:
                    Add(name, "variable", header, rid);
                    break;
            }
        }
    }

    static void Walk(JsonElement element, ref string? last)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject())
                {
                    if (property.Name == "includedFrom") continue;
                    if (property.Name == "file" && property.Value.ValueKind == JsonValueKind.String) last = property.Value.GetString();
                    else Walk(property.Value, ref last);
                }
                break;
            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray()) Walk(item, ref last);
                break;
        }
    }

    /// <summary>The file of a declaration's location (where a macro expansion places it), updating the last file seen.</summary>
    static string? Location(JsonElement loc, ref string? last)
    {
        string? spelling = null;
        string? expansion = null;
        foreach (var property in loc.EnumerateObject())
        {
            if (property.Name == "file") { last = property.Value.GetString(); spelling = last; }
            else if (property.Name == "spellingLoc") { Walk(property.Value, ref last); spelling = last; }
            else if (property.Name == "expansionLoc") { Walk(property.Value, ref last); expansion = last; }
        }
        return expansion ?? spelling;
    }

    static readonly Regex LineMarker = new("^# \\d+ \"(?<file>(?:[^\"\\\\]|\\\\.)*)\"");
    static readonly Regex Define = new(@"^#define (?<name>[A-Za-z_][A-Za-z0-9_]*)(?<params>\([^)]*\))?(?<body>.*)$");

    internal void ReadMacros(IEnumerable<string> lines, Dictionary<string, string> files, string rid)
    {
        string? header = null;
        foreach (var line in lines)
        {
            if (LineMarker.Match(line) is { Success: true } marker)
            {
                var file = marker.Groups["file"].Value.Replace("\\\\", "\\");
                header = files.TryGetValue(Normalize(file), out var h) ? h : null;
                continue;
            }
            if (header is null || Define.Match(line) is not { Success: true } define) continue;
            var kind = define.Groups["params"].Success ? "function-macro" : define.Groups["body"].Value.Trim().Length == 0 ? "empty-macro" : "macro";
            Add(define.Groups["name"].Value, kind, header, rid);
        }
    }

    internal static string Normalize(string path)
    {
        var full = Path.GetFullPath(path.Replace('\\', '/')).Replace('\\', '/');
        return OperatingSystem.IsWindows() ? full.ToLowerInvariant() : full;
    }

    static string Slash(string path) => path.Replace('\\', '/');
}

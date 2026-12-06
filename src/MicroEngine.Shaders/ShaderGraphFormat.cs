using System.Numerics;
using System.Text;
using System.Text.Json;

namespace MicroEngine.Shaders;

/// <summary>What <see cref="ShaderGraphFormat.Read"/> found.</summary>
public enum ShaderGraphReadStatus
{
    /// <summary>Read.</summary>
    Loaded,
    /// <summary>Written in a later format of the engine: not read (update the SDK).</summary>
    UnsupportedFormat,
    /// <summary>Not a shader graph: not JSON, or a field that is missing, unknown or of the wrong kind.</summary>
    Corrupt,
}

/// <summary>The outcome of <see cref="ShaderGraphFormat.Read"/>: the graph when it could be read, and why not otherwise.</summary>
/// <param name="Status">What was found.</param>
/// <param name="Graph">The graph, for <see cref="ShaderGraphReadStatus.Loaded"/>.</param>
/// <param name="Error">What went wrong, for the other statuses: the field's path and the problem.</param>
public sealed record ShaderGraphReadResult(ShaderGraphReadStatus Status, ShaderGraph? Graph, string? Error)
{
    /// <summary>True when <see cref="Graph"/> holds the graph.</summary>
    public bool Succeeded => Status == ShaderGraphReadStatus.Loaded;
}

/// <summary>
/// The shader graph file (<c>*.shadergraph.json</c>): what a node editor, a build or a review tool reads and writes,
/// without the game's code or a C# runtime (it is plain JSON). Writing is deterministic: the same graph gives the same
/// bytes (fields in a fixed order, maps sorted by key, floats in their shortest exact form, '\n' line endings), so
/// files diff cleanly and a hash of the file is a cache key. A file looks like this:
/// <code>
/// {
///   "format": 1,
///   "name": "tint",
///   "stage": "fragment",
///   "parameters": [
///     { "name": "Tint", "type": "float4", "default": [1, 1, 1, 1], "color": true }
///   ],
///   "nodes": [
///     { "id": "main", "type": "input.main-texture" },
///     { "id": "uv", "type": "input.uv" },
///     { "id": "sprite", "type": "texture.sample", "inputs": { "texture": { "node": "main" }, "uv": { "node": "uv" } } },
///     { "id": "tint", "type": "parameter", "properties": { "name": "Tint" } },
///     { "id": "tinted", "type": "math.multiply", "inputs": { "a": { "node": "sprite", "output": "rgba" }, "b": { "node": "tint" } },
///       "position": [320, 80] }
///   ],
///   "outputs": { "color": { "node": "tinted" } }
/// }
/// </code>
/// An input is a link (<c>{ "node": id, "output": name }</c>, the output omitted when it is <c>out</c>) or a value
/// (a number, or an array of one number per component). <c>"format"</c> is the engine's (<see cref="CurrentFormat"/>):
/// a later engine reads earlier formats; this one refuses later ones. Tools keep their own data in <c>"metadata"</c>
/// (of the graph) and in a node's <c>"position"</c> and <c>"comment"</c>; the engine never reads them. Comments and
/// trailing commas are accepted when reading.
/// </summary>
public static class ShaderGraphFormat
{
    /// <summary>The engine's format number this version writes and reads.</summary>
    public const int CurrentFormat = 1;
    /// <summary>The file name ending.</summary>
    public const string FileExtension = ".shadergraph.json";

    private static readonly JsonDocumentOptions ReadOptions = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    /// <summary>The file's text for <paramref name="graph"/> (UTF-8 when saved, without a byte order mark).</summary>
    public static string Write(ShaderGraph graph)
    {
        ArgumentNullException.ThrowIfNull(graph);
        using var stream = new MemoryStream();
        using (var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true, NewLine = "\n" }))
        {
            w.WriteStartObject();
            w.WriteNumber("format", CurrentFormat);
            w.WriteString("name", graph.Name);
            w.WriteString("stage", graph.Stage == ShaderGraphStage.Vertex ? "vertex" : "fragment");
            if (graph.Description is not null) w.WriteString("description", graph.Description);
            if (graph.Parameters.Count > 0)
            {
                w.WriteStartArray("parameters");
                foreach (var p in graph.Parameters) WriteParameter(w, p);
                w.WriteEndArray();
            }
            WriteNodes(w, graph.Nodes);
            WriteInputs(w, "outputs", graph.Outputs);
            if (graph.Functions.Count > 0)
            {
                w.WriteStartArray("functions");
                foreach (var f in graph.Functions)
                {
                    w.WriteStartObject();
                    w.WriteString("name", f.Name);
                    if (f.Description is not null) w.WriteString("description", f.Description);
                    WritePorts(w, "inputs", f.Inputs);
                    WritePorts(w, "outputs", f.Outputs);
                    WriteNodes(w, f.Nodes);
                    WriteInputs(w, "results", f.Results);
                    w.WriteEndObject();
                }
                w.WriteEndArray();
            }
            WriteStrings(w, "metadata", graph.Metadata);
            w.WriteEndObject();
        }
        return Encoding.UTF8.GetString(stream.ToArray()) + "\n";
    }

    private static void WriteParameter(Utf8JsonWriter w, ShaderGraphParameter p)
    {
        w.WriteStartObject();
        w.WriteString("name", p.Name);
        w.WriteString("type", p.Type.Name());
        if (p.Default is { } value) WriteNumbers(w, "default", value);
        if (p.IsColor) w.WriteBoolean("color", true);
        if (p.Minimum is { } min) w.WriteNumber("min", min);
        if (p.Maximum is { } max) w.WriteNumber("max", max);
        if (p.Description is not null) w.WriteString("description", p.Description);
        w.WriteEndObject();
    }

    private static void WritePorts(Utf8JsonWriter w, string name, List<ShaderGraphFunctionPort> ports)
    {
        w.WriteStartArray(name);
        foreach (var port in ports)
        {
            w.WriteStartObject();
            w.WriteString("name", port.Name);
            w.WriteString("type", port.Type.Name());
            w.WriteEndObject();
        }
        w.WriteEndArray();
    }

    private static void WriteNodes(Utf8JsonWriter w, List<ShaderGraphNode> nodes)
    {
        w.WriteStartArray("nodes");
        foreach (var node in nodes)
        {
            w.WriteStartObject();
            w.WriteString("id", node.Id);
            w.WriteString("type", node.Type);
            WriteInputs(w, "inputs", node.Inputs);
            WriteStrings(w, "properties", node.Properties);
            if (node.Position is { } position) WriteNumbers(w, "position", [position.X, position.Y]);
            if (node.Comment is not null) w.WriteString("comment", node.Comment);
            w.WriteEndObject();
        }
        w.WriteEndArray();
    }

    private static void WriteInputs(Utf8JsonWriter w, string name, SortedDictionary<string, ShaderGraphInput> inputs)
    {
        if (inputs.Count == 0) return;
        w.WriteStartObject(name);
        foreach (var (port, input) in inputs)
        {
            if (input.Link is { } link)
            {
                w.WriteStartObject(port);
                w.WriteString("node", link.Node);
                if (link.Output != ShaderGraphPort.DefaultOutput) w.WriteString("output", link.Output);
                w.WriteEndObject();
            }
            else if (input.Values!.Count == 1) w.WriteNumber(port, input.Values[0]);
            else WriteNumbers(w, port, input.Values);
        }
        w.WriteEndObject();
    }

    private static void WriteStrings(Utf8JsonWriter w, string name, SortedDictionary<string, string> values)
    {
        if (values.Count == 0) return;
        w.WriteStartObject(name);
        foreach (var (key, value) in values) w.WriteString(key, value);
        w.WriteEndObject();
    }

    private static void WriteNumbers(Utf8JsonWriter w, string name, IReadOnlyList<float> values)
    {
        w.WriteStartArray(name);
        foreach (float v in values) w.WriteNumberValue(v);
        w.WriteEndArray();
    }

    /// <summary>Reads a graph from a file's text.</summary>
    public static ShaderGraphReadResult Read(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        try
        {
            using var document = JsonDocument.Parse(json, ReadOptions);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return Corrupt("$", "a shader graph is a JSON object.");
            if (!root.TryGetProperty("format", out var format) || format.ValueKind != JsonValueKind.Number || !format.TryGetInt32(out int number) || number < 1)
                return Corrupt("$.format", "the engine's format number is missing.");
            if (number > CurrentFormat)
                return new(ShaderGraphReadStatus.UnsupportedFormat, null, $"the file is in shader graph format {number}; this SDK reads up to {CurrentFormat}. Update the SDK.");
            return new(ShaderGraphReadStatus.Loaded, ReadGraph(root), null);
        }
        catch (JsonException e) { return Corrupt("$", e.Message); }
        catch (FormatException e) { return new(ShaderGraphReadStatus.Corrupt, null, e.Message); }
    }

    private static ShaderGraphReadResult Corrupt(string path, string message) => new(ShaderGraphReadStatus.Corrupt, null, $"{path}: {message}");

    private static ShaderGraph ReadGraph(JsonElement root)
    {
        Only(root, "$", "format", "name", "stage", "description", "parameters", "nodes", "outputs", "functions", "metadata");
        string stage = String(root, "$", "stage", required: false) ?? "fragment";
        var graph = new ShaderGraph(String(root, "$", "name")!, stage switch
        {
            "fragment" => ShaderGraphStage.Fragment,
            "vertex" => ShaderGraphStage.Vertex,
            _ => throw new FormatException($"$.stage: '{stage}' is not fragment or vertex."),
        })
        { Description = String(root, "$", "description", required: false) };
        foreach (var (p, path) in Array(root, "$", "parameters"))
        {
            Only(p, path, "name", "type", "default", "color", "min", "max", "description");
            graph.Parameters.Add(new ShaderGraphParameter(String(p, path, "name")!, Type(p, path))
            {
                Default = p.TryGetProperty("default", out var value) ? Numbers(value, path + ".default") : null,
                IsColor = p.TryGetProperty("color", out var color) && Bool(color, path + ".color"),
                Minimum = p.TryGetProperty("min", out var min) ? Number(min, path + ".min") : null,
                Maximum = p.TryGetProperty("max", out var max) ? Number(max, path + ".max") : null,
                Description = String(p, path, "description", required: false),
            });
        }
        ReadNodes(root, "$", graph.Nodes);
        ReadInputs(root, "$", "outputs", graph.Outputs);
        foreach (var (f, path) in Array(root, "$", "functions"))
        {
            Only(f, path, "name", "description", "inputs", "outputs", "nodes", "results");
            var function = new ShaderGraphFunction(String(f, path, "name")!) { Description = String(f, path, "description", required: false) };
            foreach (var (port, portPath) in Array(f, path, "inputs")) function.Inputs.Add(Port(port, portPath));
            foreach (var (port, portPath) in Array(f, path, "outputs")) function.Outputs.Add(Port(port, portPath));
            ReadNodes(f, path, function.Nodes);
            ReadInputs(f, path, "results", function.Results);
            graph.Functions.Add(function);
        }
        ReadStrings(root, "$", "metadata", graph.Metadata);
        return graph;
    }

    private static ShaderGraphFunctionPort Port(JsonElement port, string path)
    {
        Only(port, path, "name", "type");
        return new(String(port, path, "name")!, Type(port, path));
    }

    private static void ReadNodes(JsonElement parent, string path, List<ShaderGraphNode> into)
    {
        foreach (var (n, nodePath) in Array(parent, path, "nodes"))
        {
            Only(n, nodePath, "id", "type", "inputs", "properties", "position", "comment");
            var node = new ShaderGraphNode(String(n, nodePath, "id")!, String(n, nodePath, "type")!) { Comment = String(n, nodePath, "comment", required: false) };
            ReadInputs(n, nodePath, "inputs", node.Inputs);
            ReadStrings(n, nodePath, "properties", node.Properties);
            if (n.TryGetProperty("position", out var position))
            {
                var xy = Numbers(position, nodePath + ".position");
                if (xy.Length != 2) throw new FormatException($"{nodePath}.position: a position is [x, y].");
                node.Position = new Vector2(xy[0], xy[1]);
            }
            into.Add(node);
        }
    }

    private static void ReadInputs(JsonElement parent, string path, string name, SortedDictionary<string, ShaderGraphInput> into)
    {
        if (!parent.TryGetProperty(name, out var inputs)) return;
        if (inputs.ValueKind != JsonValueKind.Object) throw new FormatException($"{path}.{name}: an object of inputs by name is expected.");
        foreach (var input in inputs.EnumerateObject())
        {
            string inputPath = $"{path}.{name}.{input.Name}";
            if (input.Value.ValueKind == JsonValueKind.Object)
            {
                Only(input.Value, inputPath, "node", "output");
                into[input.Name] = ShaderGraphInput.From(String(input.Value, inputPath, "node")!, String(input.Value, inputPath, "output", required: false) ?? ShaderGraphPort.DefaultOutput);
            }
            else
            {
                var values = Numbers(input.Value, inputPath);
                if (values.Length is 0 or > 16) throw new FormatException($"{inputPath}: a value has 1 to 16 numbers.");
                into[input.Name] = ShaderGraphInput.Constant(values);
            }
        }
    }

    private static void ReadStrings(JsonElement parent, string path, string name, SortedDictionary<string, string> into)
    {
        if (!parent.TryGetProperty(name, out var values)) return;
        if (values.ValueKind != JsonValueKind.Object) throw new FormatException($"{path}.{name}: an object of strings is expected.");
        foreach (var value in values.EnumerateObject())
            into[value.Name] = value.Value.ValueKind == JsonValueKind.String ? value.Value.GetString()! : throw new FormatException($"{path}.{name}.{value.Name}: a string is expected.");
    }

    private static void Only(JsonElement element, string path, params string[] fields)
    {
        if (element.ValueKind != JsonValueKind.Object) throw new FormatException($"{path}: an object is expected.");
        foreach (var property in element.EnumerateObject())
            if (System.Array.IndexOf(fields, property.Name) < 0)
                throw new FormatException($"{path}.{property.Name}: not a field of this object ({string.Join(", ", fields)}); keep a tool's own data in \"metadata\".");
    }

    private static IEnumerable<(JsonElement Element, string Path)> Array(JsonElement parent, string path, string name)
    {
        if (!parent.TryGetProperty(name, out var array)) yield break;
        if (array.ValueKind != JsonValueKind.Array) throw new FormatException($"{path}.{name}: an array is expected.");
        int i = 0;
        foreach (var element in array.EnumerateArray()) yield return (element, $"{path}.{name}[{i++}]");
    }

    private static string? String(JsonElement parent, string path, string name, bool required = true)
    {
        if (!parent.TryGetProperty(name, out var value))
            return required ? throw new FormatException($"{path}.{name}: missing.") : null;
        return value.ValueKind == JsonValueKind.String ? value.GetString() : throw new FormatException($"{path}.{name}: a string is expected.");
    }

    private static ShaderType Type(JsonElement parent, string path)
    {
        string name = String(parent, path, "type")!;
        return ShaderTypes.TryParse(name, out var type) ? type : throw new FormatException($"{path}.type: '{name}' is not a type (bool, float, float2, float3, float4, float2x2, float3x3, float4x4, texture2d).");
    }

    private static bool Bool(JsonElement value, string path) => value.ValueKind switch
    {
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        _ => throw new FormatException($"{path}: true or false is expected."),
    };

    private static float Number(JsonElement value, string path) =>
        value.ValueKind == JsonValueKind.Number && value.TryGetSingle(out float f) && float.IsFinite(f) ? f : throw new FormatException($"{path}: a finite number is expected.");

    private static float[] Numbers(JsonElement value, string path)
    {
        if (value.ValueKind == JsonValueKind.Number) return [Number(value, path)];
        if (value.ValueKind != JsonValueKind.Array) throw new FormatException($"{path}: a number or an array of numbers is expected.");
        int i = 0;
        return [.. value.EnumerateArray().Select(v => Number(v, $"{path}[{i++}]"))];
    }
}

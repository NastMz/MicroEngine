using System.Numerics;

namespace MicroEngine.Shaders;

/// <summary>The stage of the pipeline a graph is a program of.</summary>
public enum ShaderGraphStage
{
    /// <summary>The colour of each pixel a draw covers: a 2D material (the engine supplies the vertex stage).</summary>
    Fragment,
    /// <summary>
    /// Where each vertex goes. Part of the model so a file and an editor can name it, refused by validation today:
    /// 2D materials take the engine's vertex stage, and the 3D path has no material yet.
    /// </summary>
    Vertex,
}

/// <summary>
/// A shader as a graph: typed nodes from <see cref="ShaderNodes"/> joined by links, named parameters a game sets, the
/// stage's outputs and reusable functions. It is the canonical model of a material: the fluent C# builder
/// (<c>ShaderGraphBuilder</c>) makes one, <c>ShaderGraphFormat</c> writes and reads it as
/// <c>*.shadergraph.json</c>, a node editor edits the same object, and <c>ShaderGraphHlsl</c> turns it into the
/// HLSL that <c>microengine shaders</c> compiles. It holds no code and no backend detail (no register, no binding
/// slot), so a tool reads and writes it without the game or a compiler.
/// <code>
/// var graph = new ShaderGraph("tint");
/// graph.Parameters.Add(new ShaderGraphParameter("Tint", ShaderType.Float4) { IsColor = true, Default = [1, 1, 1, 1] });
/// graph.Node("sprite", "texture.sample").Link("texture", "main").Link("uv", "uv");
/// graph.Node("main", "input.main-texture");
/// graph.Node("uv", "input.uv");
/// graph.Node("tint", "parameter").Set("name", "Tint");
/// graph.Node("tinted", "math.multiply").Link("a", "sprite").Link("b", "tint");
/// graph.Output("color", "tinted");
/// </code>
/// </summary>
public sealed class ShaderGraph
{
    /// <summary>An empty graph of <paramref name="stage"/> named <paramref name="name"/>.</summary>
    /// <param name="name">What the compiled file is called (<c>name.frag.shader</c>): letters, digits, '-' and '_'.</param>
    /// <param name="stage">The stage it is a program of.</param>
    public ShaderGraph(string name, ShaderGraphStage stage = ShaderGraphStage.Fragment)
    {
        ArgumentNullException.ThrowIfNull(name);
        (Name, Stage) = (name, stage);
    }

    /// <summary>The graph's name: its file is <c>Name.shadergraph.json</c> and its compiled shader <c>Name.frag.shader</c>.</summary>
    public string Name { get; set; }
    /// <summary>The stage it is a program of.</summary>
    public ShaderGraphStage Stage { get; set; }
    /// <summary>What it does, for people and an editor's list; null for nothing.</summary>
    public string? Description { get; set; }
    /// <summary>The values and textures a game sets on the material, in order (their order is the uniform block's).</summary>
    public List<ShaderGraphParameter> Parameters { get; } = [];
    /// <summary>The nodes, in order. Order is kept by files; it does not change what the graph computes.</summary>
    public List<ShaderGraphNode> Nodes { get; } = [];
    /// <summary>Reusable functions (subgraphs) the graph's <c>function.call</c> nodes run.</summary>
    public List<ShaderGraphFunction> Functions { get; } = [];
    /// <summary>
    /// The stage's outputs and what gives them, by name. A fragment graph has <c>color</c> (float4, premultiplied by
    /// alpha like every colour the 2D renderer draws; required) and <c>alpha-clip</c> (float; optional: a pixel whose
    /// colour alpha is below it is not drawn at all).
    /// </summary>
    public SortedDictionary<string, ShaderGraphInput> Outputs { get; } = new(StringComparer.Ordinal);
    /// <summary>Data of tools (an editor's view, the outputs' place on its canvas...), kept by files and ignored by the engine.</summary>
    public SortedDictionary<string, string> Metadata { get; } = new(StringComparer.Ordinal);

    /// <summary>Adds a node with <paramref name="id"/> and node type <paramref name="type"/> at the end, and returns it to configure it.</summary>
    public ShaderGraphNode Node(string id, string type)
    {
        var node = new ShaderGraphNode(id, type);
        Nodes.Add(node);
        return node;
    }

    /// <summary>The first node whose id is <paramref name="id"/>, or null.</summary>
    public ShaderGraphNode? Find(string id) => Nodes.Find(n => n.Id == id);

    /// <summary>Connects the stage's output <paramref name="output"/> to <paramref name="node"/>'s output <paramref name="port"/>.</summary>
    /// <returns>This graph, for chaining.</returns>
    public ShaderGraph Output(string output, string node, string port = ShaderGraphPort.DefaultOutput)
    {
        Outputs[output] = ShaderGraphInput.From(node, port);
        return this;
    }

    /// <summary>
    /// Every problem the graph has on every platform (<see cref="ShaderTargets.All"/>), errors and warnings, each with
    /// its code, node and port: unknown node types and ports, links to nothing, types that do not fit, cycles, a missing
    /// output, undeclared parameters, operations the stage cannot run and the limits of every platform's graphics API.
    /// An empty list, or warnings only, means the graph generates a shader that runs everywhere.
    /// </summary>
    public IReadOnlyList<ShaderGraphDiagnostic> Validate() => Validate(ShaderTargets.All);

    /// <summary>
    /// Every problem the graph has on <paramref name="targets"/>: what <see cref="Validate()"/> reports, with the limits
    /// of a platform's graphics API (<see cref="ShaderGraphCodes.BackendLimit"/>) only for the platforms in
    /// <paramref name="targets"/>. <see cref="ShaderTargets.None"/> checks only what every platform needs.
    /// </summary>
    /// <param name="targets">The platforms the game ships on.</param>
    public IReadOnlyList<ShaderGraphDiagnostic> Validate(ShaderTargets targets) => ShaderGraphChecker.Check(this, targets).Diagnostics;

    /// <summary>
    /// The type of output <paramref name="output"/> of node <paramref name="node"/> (in <paramref name="function"/>, for
    /// one of its nodes) as resolved from what feeds it: what an editor colours a wire with. Null when it cannot be
    /// known (the node or one it reads has errors).
    /// </summary>
    public ShaderType? TypeOf(string node, string output = ShaderGraphPort.DefaultOutput, string? function = null)
    {
        var check = ShaderGraphChecker.Check(this);
        var scope = function is null ? check.Main : check.Functions.GetValueOrDefault(function);
        return scope is not null && scope.Nodes.TryGetValue(node, out var info) && info.Resolved && info.OutputTypes.TryGetValue(output, out var type) ? type : null;
    }

    /// <summary>
    /// The parameters the material takes, in order: those declared in <see cref="Parameters"/>, then <c>Time</c> and
    /// <c>ScreenSize</c> when <c>input.time</c> and <c>input.screen-size</c> read them and the graph does not declare them.
    /// </summary>
    public IReadOnlyList<ShaderGraphParameter> MaterialParameters() => ShaderGraphChecker.Check(this).Parameters;

    /// <inheritdoc/>
    public override string ToString() => $"shader graph '{Name}' ({Stage}, {Nodes.Count} nodes)";
}

/// <summary>
/// One node of a graph: a stable id, a node type from <see cref="ShaderNodes"/>, what feeds its inputs (links to
/// other nodes' outputs, or values), its properties (a swizzle's mask, a parameter's name, a blend mode) and where an
/// editor shows it. The fluent methods return the node, so one statement configures it.
/// </summary>
public sealed class ShaderGraphNode
{
    /// <summary>A node with <paramref name="id"/> of node type <paramref name="type"/>, with nothing connected.</summary>
    public ShaderGraphNode(string id, string type)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(type);
        (Id, Type) = (id, type);
    }

    /// <summary>The stable id: unique in its graph (or function), kept by files, what links name.</summary>
    public string Id { get; set; }
    /// <summary>The node type's id (<see cref="ShaderNodeType.Id"/>), such as <c>math.add</c>.</summary>
    public string Type { get; set; }
    /// <summary>What feeds each input, by port name; an input not listed takes its port's default.</summary>
    public SortedDictionary<string, ShaderGraphInput> Inputs { get; } = new(StringComparer.Ordinal);
    /// <summary>The node's settings, by name (<see cref="ShaderNodeType.Properties"/>); one not listed takes its default.</summary>
    public SortedDictionary<string, string> Properties { get; } = new(StringComparer.Ordinal);
    /// <summary>Where an editor draws the node, in its canvas units; null when no tool placed it.</summary>
    public Vector2? Position { get; set; }
    /// <summary>A note for people; null for none.</summary>
    public string? Comment { get; set; }

    /// <summary>Connects input <paramref name="input"/> to output <paramref name="port"/> of node <paramref name="node"/>.</summary>
    public ShaderGraphNode Link(string input, string node, string port = ShaderGraphPort.DefaultOutput)
    {
        Inputs[input] = ShaderGraphInput.From(node, port);
        return this;
    }

    /// <summary>Gives input <paramref name="input"/> a value: one number for a float (or every component of a vector), or one per component.</summary>
    public ShaderGraphNode Value(string input, params float[] values)
    {
        Inputs[input] = ShaderGraphInput.Constant(values);
        return this;
    }

    /// <summary>Sets property <paramref name="property"/>.</summary>
    public ShaderGraphNode Set(string property, string value)
    {
        Properties[property] = value;
        return this;
    }

    /// <inheritdoc/>
    public override string ToString() => $"{Id} ({Type})";
}

/// <summary>An output of a node: the node's id and the output port's name.</summary>
/// <param name="Node">The node's id.</param>
/// <param name="Output">The output port's name (<c>out</c> for a node with one output).</param>
public readonly record struct ShaderGraphPort(string Node, string Output = ShaderGraphPort.DefaultOutput)
{
    /// <summary>The name of a node's only output (and its first one): <c>out</c>.</summary>
    public const string DefaultOutput = "out";

    /// <inheritdoc/>
    public override string ToString() => Output == DefaultOutput ? Node : $"{Node}.{Output}";
}

/// <summary>What feeds an input: a link to an output (<see cref="Link"/>) or a value (<see cref="Values"/>).</summary>
public sealed class ShaderGraphInput
{
    private ShaderGraphInput(ShaderGraphPort? link, float[]? values) => (Link, _values) = (link, values);

    private readonly float[]? _values;

    /// <summary>The output it is connected to, or null for a value.</summary>
    public ShaderGraphPort? Link { get; }
    /// <summary>The value's numbers (one, or one per component; a bool is 0 or 1), or null for a link.</summary>
    public IReadOnlyList<float>? Values => _values;

    /// <summary>A link to output <paramref name="port"/> of node <paramref name="node"/>.</summary>
    public static ShaderGraphInput From(string node, string port = ShaderGraphPort.DefaultOutput)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(port);
        return new(new ShaderGraphPort(node, port), null);
    }

    /// <summary>A link to <paramref name="port"/>.</summary>
    public static ShaderGraphInput From(ShaderGraphPort port) => From(port.Node, port.Output);

    /// <summary>A value: one number (repeated over a vector's components), or one per component.</summary>
    /// <exception cref="ArgumentException">No number, or more than 16.</exception>
    public static ShaderGraphInput Constant(params float[] values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (values.Length is 0 or > 16) throw new ArgumentException("a value has 1 to 16 numbers", nameof(values));
        return new(null, [.. values]);
    }

    /// <summary>A bool value.</summary>
    public static ShaderGraphInput Constant(bool value) => new(null, [value ? 1 : 0]);

    /// <inheritdoc/>
    public override string ToString() => Link is { } link ? link.ToString() : "[" + string.Join(", ", _values!) + "]";
}

/// <summary>
/// A value or texture a game sets on the material by name (<c>Material2D.Set</c>, <c>Material2D.SetTexture</c>): the
/// graph's <c>parameter</c> nodes read it. Its name is the one reflection finds in the compiled shader.
/// </summary>
public sealed class ShaderGraphParameter
{
    /// <summary>A parameter named <paramref name="name"/> of <paramref name="type"/>.</summary>
    /// <param name="name">An identifier: a letter, then letters, digits and '_'.</param>
    /// <param name="type">A float, a float vector, a 4 x 4 matrix or a texture.</param>
    public ShaderGraphParameter(string name, ShaderType type)
    {
        ArgumentNullException.ThrowIfNull(name);
        (Name, Type) = (name, type);
    }

    /// <summary>The name a game sets it by.</summary>
    public string Name { get; set; }
    /// <summary>What it holds.</summary>
    public ShaderType Type { get; set; }
    /// <summary>The value a material starts with (one number per component, or one for all); null for zeros. Ignored for textures.</summary>
    public float[]? Default { get; set; }
    /// <summary>Whether it is a colour (an editor shows a colour picker); for float3 and float4.</summary>
    public bool IsColor { get; set; }
    /// <summary>The smallest value an editor offers, for a float; null for no limit.</summary>
    public float? Minimum { get; set; }
    /// <summary>The largest value an editor offers, for a float; null for no limit.</summary>
    public float? Maximum { get; set; }
    /// <summary>What it does, for people; null for nothing.</summary>
    public string? Description { get; set; }

    /// <inheritdoc/>
    public override string ToString() => $"{Name} ({Type.Name()})";
}

/// <summary>A port of a <see cref="ShaderGraphFunction"/>: a name and a type.</summary>
public sealed record ShaderGraphFunctionPort(string Name, ShaderType Type);

/// <summary>
/// A reusable function (a subgraph): typed inputs, its own nodes and typed outputs. A <c>function.call</c> node runs it
/// with the function's inputs as its input ports and outputs as its output ports; inside, <c>function.input</c> nodes
/// read the inputs. A function reads no parameter and no built-in input (UV, vertex colour): what it needs comes in
/// through its inputs, so it means the same wherever it is called.
/// </summary>
public sealed class ShaderGraphFunction
{
    /// <summary>An empty function named <paramref name="name"/>.</summary>
    public ShaderGraphFunction(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        Name = name;
    }

    /// <summary>The name <c>function.call</c> nodes give in their <c>function</c> property.</summary>
    public string Name { get; set; }
    /// <summary>What it does, for people; null for nothing.</summary>
    public string? Description { get; set; }
    /// <summary>Its inputs, in order.</summary>
    public List<ShaderGraphFunctionPort> Inputs { get; } = [];
    /// <summary>Its outputs, in order.</summary>
    public List<ShaderGraphFunctionPort> Outputs { get; } = [];
    /// <summary>Its nodes.</summary>
    public List<ShaderGraphNode> Nodes { get; } = [];
    /// <summary>What gives each output, by output name.</summary>
    public SortedDictionary<string, ShaderGraphInput> Results { get; } = new(StringComparer.Ordinal);

    /// <summary>Adds a node to the function and returns it.</summary>
    public ShaderGraphNode Node(string id, string type)
    {
        var node = new ShaderGraphNode(id, type);
        Nodes.Add(node);
        return node;
    }

    /// <inheritdoc/>
    public override string ToString() => $"function '{Name}'";
}

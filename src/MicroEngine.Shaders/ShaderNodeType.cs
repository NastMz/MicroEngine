namespace MicroEngine.Shaders;

/// <summary>
/// The type of a node's port: one <see cref="ShaderType"/>, or <see cref="Dynamic"/> (a float or float vector that
/// takes the widest float vector connected to the node's dynamic inputs, as Unity's "dynamic vector"; a float
/// connected to it is repeated over the components, any other width is an error).
/// </summary>
public readonly record struct ShaderPortType
{
    private ShaderPortType(ShaderType? fixedType) => Fixed = fixedType;

    /// <summary>The port's one type, or null for a dynamic port.</summary>
    public ShaderType? Fixed { get; }
    /// <summary>Whether the port is dynamic.</summary>
    public bool IsDynamic => Fixed is null;

    /// <summary>A dynamic float or float vector.</summary>
    public static ShaderPortType Dynamic => new(null);

    /// <summary>A port of exactly <paramref name="type"/>.</summary>
    public static ShaderPortType Of(ShaderType type) => new(type);

    /// <summary>The type, or "dynamic".</summary>
    public override string ToString() => Fixed?.Name() ?? "dynamic";

    /// <summary>A port of exactly <paramref name="type"/>.</summary>
    public static implicit operator ShaderPortType(ShaderType type) => Of(type);
}

/// <summary>An input or output of a node type.</summary>
/// <param name="Name">The port's name, what links and files use (<c>a</c>, <c>uv</c>, <c>out</c>).</param>
/// <param name="Type">What it carries.</param>
/// <param name="Default">For an input, its value when nothing is connected (one number, or one per component); null for zero, or for an input that must be connected (a texture).</param>
/// <param name="Description">What it is, for an editor's tooltip.</param>
public sealed record ShaderNodePort(string Name, ShaderPortType Type, float[]? Default = null, string Description = "");

/// <summary>A setting of a node type: a value that is not a connection (a blend mode, a swizzle's mask).</summary>
/// <param name="Name">The property's name in <see cref="ShaderGraphNode.Properties"/>.</param>
/// <param name="Default">Its value when a node does not set it.</param>
/// <param name="Choices">The values it accepts, or empty for free text the node type checks.</param>
/// <param name="Description">What it does.</param>
public sealed record ShaderNodeProperty(string Name, string Default, IReadOnlyList<string> Choices, string Description);

/// <summary>
/// A kind of node: its id, category, ports and properties, as an editor's palette lists it (<see cref="ShaderNodes"/>).
/// A few node types have ports that depend on the node (<c>parameter</c> has the parameter's type, <c>function.call</c>
/// the function's ports, <c>vector.swizzle</c> as many components as its mask): their <see cref="Inputs"/> and
/// <see cref="Outputs"/> show the general shape, and <see cref="ShaderNodes.PortsOf"/> gives a node's actual ports.
/// </summary>
public sealed class ShaderNodeType
{
    internal ShaderNodeType(string id, string title, string description, ShaderNodePort[] inputs, ShaderNodePort[] outputs, Emitter? emit)
    {
        (Id, Title, Description, Inputs, Outputs, Emit) = (id, title, description, inputs, outputs, emit);
        Category = id.Contains('.') ? id[..id.IndexOf('.')] : id;
    }

    /// <summary>The stable id graphs and files use: <c>category.name</c> (<c>math.add</c>, <c>uv.twirl</c>).</summary>
    public string Id { get; }
    /// <summary>The part of <see cref="Id"/> before the dot: <c>input</c>, <c>math</c>, <c>vector</c>, <c>texture</c>...</summary>
    public string Category { get; }
    /// <summary>A short name for an editor's palette ("Add", "Twirl").</summary>
    public string Title { get; }
    /// <summary>What it computes, in a sentence.</summary>
    public string Description { get; }
    /// <summary>Its inputs, in order.</summary>
    public IReadOnlyList<ShaderNodePort> Inputs { get; }
    /// <summary>Its outputs, in order; a node with one output calls it <c>out</c>.</summary>
    public IReadOnlyList<ShaderNodePort> Outputs { get; }
    /// <summary>Its settings.</summary>
    public IReadOnlyList<ShaderNodeProperty> Properties { get; internal init; } = [];
    /// <summary>Whether it runs in fragment graphs only (derivatives, and sampling with automatic mip selection, need neighbouring pixels).</summary>
    public bool FragmentOnly { get; internal init; }
    /// <summary>Whether it may be used inside a <see cref="ShaderGraphFunction"/> (built-in inputs and parameters may not).</summary>
    public bool AllowedInFunctions { get; internal init; } = true;
    /// <summary>
    /// The platforms whose graphics API cannot run it (WebGL 2 for coarse and fine derivatives, reading a texture by
    /// pixel and asking its size): a graph that uses it is refused for those targets only (<see cref="ShaderGraphCodes.UnsupportedTarget"/>).
    /// </summary>
    public ShaderTargets UnsupportedTargets { get; internal init; }

    /// <summary>How the node becomes HLSL, given its inputs' expressions; null for the node types the generator writes itself.</summary>
    internal Emitter? Emit { get; }
    /// <summary>HLSL helper functions (by name in <see cref="ShaderNodes"/>' helper table) the emitted code calls.</summary>
    internal string[] Helpers { get; init; } = [];
    /// <summary>For node types whose ports depend on the node: its actual ports, or null after reporting why there are none.</summary>
    internal PortsResolver? Ports { get; init; }
    /// <summary>For node types whose output types follow their inputs in a way dynamic ports cannot say.</summary>
    internal TypeResolver? Resolve { get; init; }
    /// <summary>For free-text properties: the property and what is wrong with its value, or null when it is valid.</summary>
    internal Func<ShaderGraphNode, (string Property, string Error)?>? CheckProperties { get; init; }

    /// <inheritdoc/>
    public override string ToString() => Id;
}

/// <summary>The HLSL expression of output <c>output</c> of a node.</summary>
internal delegate string Emitter(NodeEmit node, string output);

/// <summary>A node's actual ports, or null after reporting the problem through <paramref name="report"/>.</summary>
internal delegate (ShaderNodePort[] Inputs, ShaderNodePort[] Outputs)? PortsResolver(ShaderGraphNode node, PortScope scope, Action<string, string, string?> report);

/// <summary>
/// Output types from the actual input types (<paramref name="inputs"/>, by port; unconnected inputs absent): fills
/// <paramref name="outputs"/> and the type each input is converted to (<paramref name="expected"/>), or returns an error.
/// </summary>
internal delegate string? TypeResolver(IReadOnlyDictionary<string, ShaderType> inputs, ShaderGraphNode node, Dictionary<string, ShaderType> expected, Dictionary<string, ShaderType> outputs);

/// <summary>What a <see cref="PortsResolver"/> may look at: the graph's parameters and functions, and the function being checked.</summary>
internal sealed record PortScope(ShaderGraph Graph, ShaderGraphFunction? Function);

/// <summary>What an <see cref="Emitter"/> works with: the node's converted inputs, properties and resolved types.</summary>
internal abstract class NodeEmit
{
    /// <summary>The node.</summary>
    public abstract ShaderGraphNode Node { get; }
    /// <summary>The HLSL expression of input <paramref name="port"/>, already of the type the port expects.</summary>
    public abstract string In(string port);
    /// <summary>The texture and sampler names of texture input <paramref name="port"/>.</summary>
    public abstract (string Texture, string Sampler) Texture(string port);
    /// <summary>The type of input <paramref name="port"/> as converted.</summary>
    public abstract ShaderType InType(string port);
    /// <summary>The type of output <paramref name="port"/>.</summary>
    public abstract ShaderType OutType(string port);
    /// <summary>The node's dynamic type (the widest of its dynamic inputs), Float when it has none.</summary>
    public abstract ShaderType T { get; }
    /// <summary>Property <paramref name="name"/>, or its default.</summary>
    public abstract string Prop(string name);
    /// <summary>Declares a local of <paramref name="type"/> set to <paramref name="expression"/> before the node's outputs, and returns its name.</summary>
    public abstract string Temp(ShaderType type, string expression);
    /// <summary>The HLSL name of <paramref name="type"/>.</summary>
    public static string Hlsl(ShaderType type) => type == ShaderType.Texture2D ? "Texture2D<float4>" : type.Name();
}

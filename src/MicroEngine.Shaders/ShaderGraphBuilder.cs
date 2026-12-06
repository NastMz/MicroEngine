using System.Numerics;

namespace MicroEngine.Shaders;

/// <summary>
/// Builds a <see cref="ShaderGraph"/> from C#: the draw's inputs and the material's parameters are typed values, and
/// operators and <see cref="ShaderMath"/> add the nodes that combine them. The graph it makes is the same model a
/// <c>*.shadergraph.json</c> file holds, so it validates, saves and generates exactly as one.
/// <code>
/// ShaderGraph tint = ShaderGraphBuilder.Fragment("tint", g =>
///     g.MainTexture.Sample(g.UV) * g.Color("Tint", Vector4.One));
/// </code>
/// </summary>
public sealed class ShaderGraphBuilder
{
    private readonly Dictionary<string, IShaderValue> _cache = new(StringComparer.Ordinal);
    private int _count;

    /// <summary>A builder of a new fragment graph named <paramref name="name"/>.</summary>
    /// <param name="name">What the compiled file is called (<c>name.frag.shader</c>): letters, digits, '-' and '_'.</param>
    public ShaderGraphBuilder(string name) => Graph = new ShaderGraph(name);

    /// <summary>
    /// The fragment graph named <paramref name="name"/> whose colour <paramref name="color"/> gives, checked: a graph
    /// with errors throws a <see cref="ShaderGraphException"/> listing each one with its node and port. A platform's
    /// limits are not checked here, where the game's platforms are not known: the shader tool checks them for the
    /// targets the project declares.
    /// </summary>
    /// <param name="name">What the compiled file is called (<c>name.frag.shader</c>): letters, digits, '-' and '_'.</param>
    /// <param name="color">Gives the pixel's colour, premultiplied by its alpha like every colour the 2D renderer draws.</param>
    /// <exception cref="ShaderGraphException">The graph has errors.</exception>
    public static ShaderGraph Fragment(string name, Func<ShaderGraphBuilder, ShaderFloat4> color)
    {
        ArgumentNullException.ThrowIfNull(color);
        var builder = new ShaderGraphBuilder(name);
        builder.Color(color(builder));
        return builder.Build();
    }

    /// <summary>The graph being built.</summary>
    public ShaderGraph Graph { get; }

    /// <summary>The texture coordinate of the pixel in the draw's texture: (0, 0) top-left, (1, 1) bottom-right.</summary>
    public ShaderFloat2 UV => Input<ShaderFloat2>("input.uv");
    /// <summary>The draw's colour at the pixel (the tint a draw call passes), premultiplied by its alpha.</summary>
    public ShaderFloat4 VertexColor => Input<ShaderFloat4>("input.vertex-color");
    /// <summary>The texture the draw call passes (a sprite's image, a render target), with the draw's sampler.</summary>
    public ShaderTexture MainTexture => Input<ShaderTexture>("input.main-texture");
    /// <summary>The pixel's position in the target being drawn, in pixels from its top-left corner (pixel centres at .5).</summary>
    public ShaderFloat2 ScreenPosition => Input<ShaderFloat2>("input.screen-position");
    /// <summary>Seconds of the game's clock: the float parameter <c>Time</c>, which the game sets on the material.</summary>
    public ShaderFloat Time => Input<ShaderFloat>("input.time");
    /// <summary>The size of the target being drawn, in pixels: the float2 parameter <c>ScreenSize</c>, which the game sets.</summary>
    public ShaderFloat2 ScreenSize => Input<ShaderFloat2>("input.screen-size");

    /// <summary>A float parameter the game sets by <paramref name="name"/>, starting at <paramref name="value"/>.</summary>
    /// <param name="name">The name: a letter, then letters, digits and '_'.</param>
    /// <param name="value">The value a material starts with.</param>
    /// <param name="minimum">The smallest value an editor offers; null for no limit.</param>
    /// <param name="maximum">The largest value an editor offers; null for no limit.</param>
    /// <param name="description">What it does, for people.</param>
    public ShaderFloat Float(string name, float value = 0, float? minimum = null, float? maximum = null, string? description = null) =>
        Parameter<ShaderFloat>(name, [value], false, description, minimum, maximum);

    /// <summary>A float2 parameter the game sets by <paramref name="name"/>, starting at <paramref name="value"/>.</summary>
    public ShaderFloat2 Float2(string name, Vector2 value = default, string? description = null) =>
        Parameter<ShaderFloat2>(name, [value.X, value.Y], false, description);

    /// <summary>A float3 parameter the game sets by <paramref name="name"/>, starting at <paramref name="value"/>.</summary>
    public ShaderFloat3 Float3(string name, Vector3 value = default, string? description = null) =>
        Parameter<ShaderFloat3>(name, [value.X, value.Y, value.Z], false, description);

    /// <summary>A float4 parameter the game sets by <paramref name="name"/>, starting at <paramref name="value"/>.</summary>
    public ShaderFloat4 Float4(string name, Vector4 value = default, string? description = null) =>
        Parameter<ShaderFloat4>(name, [value.X, value.Y, value.Z, value.W], false, description);

    /// <summary>
    /// A colour parameter (r, g, b, a, straight) the game sets by <paramref name="name"/>, starting at
    /// <paramref name="value"/>; an editor shows a colour picker. Premultiply it before using it as a drawn colour.
    /// </summary>
    public ShaderFloat4 Color(string name, Vector4 value, string? description = null) =>
        Parameter<ShaderFloat4>(name, [value.X, value.Y, value.Z, value.W], true, description);

    /// <summary>A 4 x 4 matrix parameter the game sets by <paramref name="name"/> (the identity at first).</summary>
    public ShaderFloat4x4 Matrix(string name, string? description = null) =>
        Parameter<ShaderFloat4x4>(name, [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1], false, description);

    /// <summary>A texture parameter the game sets by <paramref name="name"/>, with its sampler.</summary>
    public ShaderTexture Texture(string name, string? description = null) =>
        Parameter<ShaderTexture>(name, null, false, description);

    /// <summary>A float constant as a node of the graph: where a computation starts from numbers alone.</summary>
    public ShaderFloat Constant(float value) => Constant<ShaderFloat>("constant.float", value);
    /// <summary>A float2 constant as a node of the graph.</summary>
    public ShaderFloat2 Constant(Vector2 value) => Constant<ShaderFloat2>("constant.float2", value.X, value.Y);
    /// <summary>A float3 constant as a node of the graph.</summary>
    public ShaderFloat3 Constant(Vector3 value) => Constant<ShaderFloat3>("constant.float3", value.X, value.Y, value.Z);
    /// <summary>A float4 constant as a node of the graph.</summary>
    public ShaderFloat4 Constant(Vector4 value) => Constant<ShaderFloat4>("constant.float4", value.X, value.Y, value.Z, value.W);

    /// <summary>Connects the pixel's colour, premultiplied by its alpha.</summary>
    public ShaderGraphBuilder Color(ShaderFloat4 color)
    {
        Graph.Outputs["color"] = Attach(color).Input;
        return this;
    }

    /// <summary>Pixels whose colour alpha is below <paramref name="threshold"/> are not drawn at all (cut-outs, dissolves).</summary>
    public ShaderGraphBuilder AlphaClip(ShaderFloat threshold)
    {
        Graph.Outputs["alpha-clip"] = Attach(threshold).Input;
        return this;
    }

    /// <summary>
    /// Adds a node of any catalog type (<see cref="ShaderNodes"/>) and returns it to connect and configure, for a node
    /// <see cref="ShaderMath"/> has no method for; <see cref="Output{T}"/> reads its outputs.
    /// </summary>
    public ShaderGraphNode Node(string type)
    {
        ArgumentNullException.ThrowIfNull(type);
        int dot = type.LastIndexOf('.');
        return Graph.Node($"{type[(dot + 1)..]}-{++_count}", type);
    }

    /// <summary>Output <paramref name="output"/> of <paramref name="node"/> as a value of type <typeparamref name="T"/>.</summary>
    public T Output<T>(ShaderGraphNode node, string output = ShaderGraphPort.DefaultOutput) where T : struct, IShaderValue<T> =>
        T.From(this, new ShaderGraphPort(node.Id, output));

    /// <summary>
    /// The graph, checked for what every platform needs (<see cref="ShaderGraph.Validate(ShaderTargets)"/> with
    /// <see cref="ShaderTargets.None"/>): it throws a <see cref="ShaderGraphException"/> when it has errors.
    /// </summary>
    /// <exception cref="ShaderGraphException">The graph has errors.</exception>
    public ShaderGraph Build()
    {
        var diagnostics = Graph.Validate(ShaderTargets.None);
        if (diagnostics.Any(d => d.IsError)) throw new ShaderGraphException(Graph.Name, diagnostics);
        return Graph;
    }

    private T Input<T>(string type) where T : struct, IShaderValue<T>
    {
        if (_cache.TryGetValue(type, out var known)) return (T)known;
        var value = Output<T>(Node(type));
        _cache[type] = value;
        return value;
    }

    private T Parameter<T>(string name, float[]? value, bool color, string? description, float? minimum = null, float? maximum = null)
        where T : struct, IShaderValue<T>
    {
        ArgumentNullException.ThrowIfNull(name);
        string key = "parameter:" + name;
        if (_cache.TryGetValue(key, out var known))
            return known is T same ? same : throw new InvalidOperationException($"the parameter '{name}' is already a {known.Type.Name()}, not a {T.ValueType.Name()}.");
        Graph.Parameters.Add(new ShaderGraphParameter(name, T.ValueType)
        {
            Default = value is null || value.All(v => v == 0) ? null : value,
            IsColor = color,
            Minimum = minimum,
            Maximum = maximum,
            Description = description,
        });
        var result = Output<T>(Node("parameter").Set("name", name));
        _cache[key] = result;
        return result;
    }

    private T Constant<T>(string type, params float[] value) where T : struct, IShaderValue<T> =>
        Output<T>(Node(type).Value("value", value));

    /// <summary>A value of this builder's graph: a C# constant becomes a constant node.</summary>
    private T Attach<T>(T value) where T : struct, IShaderValue<T>
    {
        if (value.Builder is null)
        {
            var node = Node("constant." + T.ValueType.Name());
            node.Inputs["value"] = value.Input;
            return Output<T>(node);
        }
        if (!ReferenceEquals(value.Builder, this)) throw new InvalidOperationException("the value comes from another graph's builder.");
        return value;
    }
}

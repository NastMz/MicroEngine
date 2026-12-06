using System.Numerics;

namespace MicroEngine.Shaders;

/// <summary>
/// A value in a graph a <see cref="ShaderGraphBuilder"/> is building: a node's output, or a constant that becomes an
/// input's value. Operators and <see cref="ShaderMath"/> add nodes; nothing runs in C#.
/// </summary>
public interface IShaderValue
{
    /// <summary>What the value is.</summary>
    ShaderType Type { get; }
    /// <summary>The builder whose graph holds the value's node, or null for a constant.</summary>
    ShaderGraphBuilder? Builder { get; }
    /// <summary>What an input connected to the value gets: a link to the node's output, or the constant.</summary>
    ShaderGraphInput Input { get; }
}

/// <summary>A value type of the builder, with its <see cref="ShaderType"/> and how a node output becomes one.</summary>
public interface IShaderValue<TSelf> : IShaderValue where TSelf : struct, IShaderValue<TSelf>
{
    /// <summary>The type every value of <typeparamref name="TSelf"/> has.</summary>
    static abstract ShaderType ValueType { get; }
    /// <summary>The value of output <paramref name="port"/> in <paramref name="builder"/>'s graph.</summary>
    static abstract TSelf From(ShaderGraphBuilder builder, ShaderGraphPort port);
}

/// <summary>A float or float vector: what arithmetic and most of <see cref="ShaderMath"/> take.</summary>
public interface IShaderVector<TSelf> : IShaderValue<TSelf> where TSelf : struct, IShaderVector<TSelf>
{
    /// <summary>A constant with every component <paramref name="value"/>.</summary>
    static abstract TSelf Splat(float value);
}

/// <summary>A float in a graph being built.</summary>
public readonly struct ShaderFloat : IShaderVector<ShaderFloat>
{
    private readonly ShaderGraphInput? _input;
    private ShaderFloat(ShaderGraphBuilder? builder, ShaderGraphInput input) => (Builder, _input) = (builder, input);

    /// <inheritdoc/>
    public ShaderType Type => ShaderType.Float;
    /// <inheritdoc/>
    public ShaderGraphBuilder? Builder { get; }
    /// <inheritdoc/>
    public ShaderGraphInput Input => _input ?? ShaderGraphInput.Constant(0f);
    /// <inheritdoc/>
    public static ShaderType ValueType => ShaderType.Float;
    /// <inheritdoc/>
    public static ShaderFloat From(ShaderGraphBuilder builder, ShaderGraphPort port) => new(builder, ShaderGraphInput.From(port));
    /// <inheritdoc/>
    public static ShaderFloat Splat(float value) => new(null, ShaderGraphInput.Constant(value));

    /// <summary>A constant.</summary>
    public static implicit operator ShaderFloat(float value) => Splat(value);
    public static ShaderFloat operator +(ShaderFloat a, ShaderFloat b) => ShaderOps.Binary<ShaderFloat>("math.add", a, b);
    public static ShaderFloat operator -(ShaderFloat a, ShaderFloat b) => ShaderOps.Binary<ShaderFloat>("math.subtract", a, b);
    public static ShaderFloat operator *(ShaderFloat a, ShaderFloat b) => ShaderOps.Binary<ShaderFloat>("math.multiply", a, b);
    public static ShaderFloat operator /(ShaderFloat a, ShaderFloat b) => ShaderOps.Binary<ShaderFloat>("math.divide", a, b);
    public static ShaderFloat operator %(ShaderFloat a, ShaderFloat b) => ShaderOps.Binary<ShaderFloat>("math.modulo", a, b);
    public static ShaderFloat operator -(ShaderFloat a) => ShaderOps.Unary<ShaderFloat>("math.negate", a);
    public static ShaderBool operator <(ShaderFloat a, ShaderFloat b) => ShaderOps.Compare("less", a, b);
    public static ShaderBool operator >(ShaderFloat a, ShaderFloat b) => ShaderOps.Compare("greater", a, b);
    public static ShaderBool operator <=(ShaderFloat a, ShaderFloat b) => ShaderOps.Compare("less-equal", a, b);
    public static ShaderBool operator >=(ShaderFloat a, ShaderFloat b) => ShaderOps.Compare("greater-equal", a, b);

    /// <summary>Whether this equals <paramref name="other"/> on the GPU (a node; not C# equality).</summary>
    public ShaderBool EqualTo(ShaderFloat other) => ShaderOps.Compare("equal", this, other);
    /// <summary>Whether this differs from <paramref name="other"/> on the GPU.</summary>
    public ShaderBool NotEqualTo(ShaderFloat other) => ShaderOps.Compare("not-equal", this, other);
    /// <summary>This float in every component of a float2.</summary>
    public ShaderFloat2 XX => ShaderOps.Swizzle<ShaderFloat2>(this, "xx");
    /// <summary>This float in every component of a float3.</summary>
    public ShaderFloat3 XXX => ShaderOps.Swizzle<ShaderFloat3>(this, "xxx");
    /// <summary>This float in every component of a float4.</summary>
    public ShaderFloat4 XXXX => ShaderOps.Swizzle<ShaderFloat4>(this, "xxxx");
}

/// <summary>A float2 in a graph being built: a texture coordinate, a position, a size.</summary>
public readonly struct ShaderFloat2 : IShaderVector<ShaderFloat2>
{
    private readonly ShaderGraphInput? _input;
    private ShaderFloat2(ShaderGraphBuilder? builder, ShaderGraphInput input) => (Builder, _input) = (builder, input);

    /// <inheritdoc/>
    public ShaderType Type => ShaderType.Float2;
    /// <inheritdoc/>
    public ShaderGraphBuilder? Builder { get; }
    /// <inheritdoc/>
    public ShaderGraphInput Input => _input ?? ShaderGraphInput.Constant(0f, 0f);
    /// <inheritdoc/>
    public static ShaderType ValueType => ShaderType.Float2;
    /// <inheritdoc/>
    public static ShaderFloat2 From(ShaderGraphBuilder builder, ShaderGraphPort port) => new(builder, ShaderGraphInput.From(port));
    /// <inheritdoc/>
    public static ShaderFloat2 Splat(float value) => new(null, ShaderGraphInput.Constant(value, value));

    /// <summary>A constant.</summary>
    public static implicit operator ShaderFloat2(Vector2 value) => new(null, ShaderGraphInput.Constant(value.X, value.Y));
    /// <summary>A constant with both components <paramref name="value"/>.</summary>
    public static implicit operator ShaderFloat2(float value) => Splat(value);
    /// <summary>A float repeated in both components.</summary>
    public static implicit operator ShaderFloat2(ShaderFloat value) => value.Builder is null ? Splat(value.Input.Values![0]) : value.XX;
    public static ShaderFloat2 operator +(ShaderFloat2 a, ShaderFloat2 b) => ShaderOps.Binary<ShaderFloat2>("math.add", a, b);
    public static ShaderFloat2 operator -(ShaderFloat2 a, ShaderFloat2 b) => ShaderOps.Binary<ShaderFloat2>("math.subtract", a, b);
    public static ShaderFloat2 operator *(ShaderFloat2 a, ShaderFloat2 b) => ShaderOps.Binary<ShaderFloat2>("math.multiply", a, b);
    public static ShaderFloat2 operator /(ShaderFloat2 a, ShaderFloat2 b) => ShaderOps.Binary<ShaderFloat2>("math.divide", a, b);
    public static ShaderFloat2 operator *(ShaderFloat2 a, ShaderFloat b) => ShaderOps.Binary<ShaderFloat2>("math.multiply", a, b);
    public static ShaderFloat2 operator *(ShaderFloat a, ShaderFloat2 b) => ShaderOps.Binary<ShaderFloat2>("math.multiply", a, b);
    public static ShaderFloat2 operator /(ShaderFloat2 a, ShaderFloat b) => ShaderOps.Binary<ShaderFloat2>("math.divide", a, b);
    public static ShaderFloat2 operator -(ShaderFloat2 a) => ShaderOps.Unary<ShaderFloat2>("math.negate", a);

    /// <summary>The x component.</summary>
    public ShaderFloat X => ShaderOps.Component(this, "x");
    /// <summary>The y component.</summary>
    public ShaderFloat Y => ShaderOps.Component(this, "y");
    /// <summary>(y, x).</summary>
    public ShaderFloat2 YX => ShaderOps.Swizzle<ShaderFloat2>(this, "yx");
}

/// <summary>A float3 in a graph being built: a colour without alpha, a direction.</summary>
public readonly struct ShaderFloat3 : IShaderVector<ShaderFloat3>
{
    private readonly ShaderGraphInput? _input;
    private ShaderFloat3(ShaderGraphBuilder? builder, ShaderGraphInput input) => (Builder, _input) = (builder, input);

    /// <inheritdoc/>
    public ShaderType Type => ShaderType.Float3;
    /// <inheritdoc/>
    public ShaderGraphBuilder? Builder { get; }
    /// <inheritdoc/>
    public ShaderGraphInput Input => _input ?? ShaderGraphInput.Constant(0f, 0f, 0f);
    /// <inheritdoc/>
    public static ShaderType ValueType => ShaderType.Float3;
    /// <inheritdoc/>
    public static ShaderFloat3 From(ShaderGraphBuilder builder, ShaderGraphPort port) => new(builder, ShaderGraphInput.From(port));
    /// <inheritdoc/>
    public static ShaderFloat3 Splat(float value) => new(null, ShaderGraphInput.Constant(value, value, value));

    /// <summary>A constant.</summary>
    public static implicit operator ShaderFloat3(Vector3 value) => new(null, ShaderGraphInput.Constant(value.X, value.Y, value.Z));
    /// <summary>A constant with every component <paramref name="value"/>.</summary>
    public static implicit operator ShaderFloat3(float value) => Splat(value);
    /// <summary>A float repeated in every component.</summary>
    public static implicit operator ShaderFloat3(ShaderFloat value) => value.Builder is null ? Splat(value.Input.Values![0]) : value.XXX;
    public static ShaderFloat3 operator +(ShaderFloat3 a, ShaderFloat3 b) => ShaderOps.Binary<ShaderFloat3>("math.add", a, b);
    public static ShaderFloat3 operator -(ShaderFloat3 a, ShaderFloat3 b) => ShaderOps.Binary<ShaderFloat3>("math.subtract", a, b);
    public static ShaderFloat3 operator *(ShaderFloat3 a, ShaderFloat3 b) => ShaderOps.Binary<ShaderFloat3>("math.multiply", a, b);
    public static ShaderFloat3 operator /(ShaderFloat3 a, ShaderFloat3 b) => ShaderOps.Binary<ShaderFloat3>("math.divide", a, b);
    public static ShaderFloat3 operator *(ShaderFloat3 a, ShaderFloat b) => ShaderOps.Binary<ShaderFloat3>("math.multiply", a, b);
    public static ShaderFloat3 operator *(ShaderFloat a, ShaderFloat3 b) => ShaderOps.Binary<ShaderFloat3>("math.multiply", a, b);
    public static ShaderFloat3 operator /(ShaderFloat3 a, ShaderFloat b) => ShaderOps.Binary<ShaderFloat3>("math.divide", a, b);
    public static ShaderFloat3 operator -(ShaderFloat3 a) => ShaderOps.Unary<ShaderFloat3>("math.negate", a);

    /// <summary>The x (red) component.</summary>
    public ShaderFloat X => ShaderOps.Component(this, "x");
    /// <summary>The y (green) component.</summary>
    public ShaderFloat Y => ShaderOps.Component(this, "y");
    /// <summary>The z (blue) component.</summary>
    public ShaderFloat Z => ShaderOps.Component(this, "z");
    /// <summary>(x, y).</summary>
    public ShaderFloat2 XY => ShaderOps.Swizzle<ShaderFloat2>(this, "xy");
}

/// <summary>A float4 in a graph being built: a colour with alpha.</summary>
public readonly struct ShaderFloat4 : IShaderVector<ShaderFloat4>
{
    private readonly ShaderGraphInput? _input;
    private ShaderFloat4(ShaderGraphBuilder? builder, ShaderGraphInput input) => (Builder, _input) = (builder, input);

    /// <inheritdoc/>
    public ShaderType Type => ShaderType.Float4;
    /// <inheritdoc/>
    public ShaderGraphBuilder? Builder { get; }
    /// <inheritdoc/>
    public ShaderGraphInput Input => _input ?? ShaderGraphInput.Constant(0f, 0f, 0f, 0f);
    /// <inheritdoc/>
    public static ShaderType ValueType => ShaderType.Float4;
    /// <inheritdoc/>
    public static ShaderFloat4 From(ShaderGraphBuilder builder, ShaderGraphPort port) => new(builder, ShaderGraphInput.From(port));
    /// <inheritdoc/>
    public static ShaderFloat4 Splat(float value) => new(null, ShaderGraphInput.Constant(value, value, value, value));

    /// <summary>A constant.</summary>
    public static implicit operator ShaderFloat4(Vector4 value) => new(null, ShaderGraphInput.Constant(value.X, value.Y, value.Z, value.W));
    /// <summary>A constant with every component <paramref name="value"/>.</summary>
    public static implicit operator ShaderFloat4(float value) => Splat(value);
    /// <summary>A float repeated in every component.</summary>
    public static implicit operator ShaderFloat4(ShaderFloat value) => value.Builder is null ? Splat(value.Input.Values![0]) : value.XXXX;
    public static ShaderFloat4 operator +(ShaderFloat4 a, ShaderFloat4 b) => ShaderOps.Binary<ShaderFloat4>("math.add", a, b);
    public static ShaderFloat4 operator -(ShaderFloat4 a, ShaderFloat4 b) => ShaderOps.Binary<ShaderFloat4>("math.subtract", a, b);
    public static ShaderFloat4 operator *(ShaderFloat4 a, ShaderFloat4 b) => ShaderOps.Binary<ShaderFloat4>("math.multiply", a, b);
    public static ShaderFloat4 operator /(ShaderFloat4 a, ShaderFloat4 b) => ShaderOps.Binary<ShaderFloat4>("math.divide", a, b);
    public static ShaderFloat4 operator *(ShaderFloat4 a, ShaderFloat b) => ShaderOps.Binary<ShaderFloat4>("math.multiply", a, b);
    public static ShaderFloat4 operator *(ShaderFloat a, ShaderFloat4 b) => ShaderOps.Binary<ShaderFloat4>("math.multiply", a, b);
    public static ShaderFloat4 operator /(ShaderFloat4 a, ShaderFloat b) => ShaderOps.Binary<ShaderFloat4>("math.divide", a, b);
    public static ShaderFloat4 operator -(ShaderFloat4 a) => ShaderOps.Unary<ShaderFloat4>("math.negate", a);

    /// <summary>The x (red) component.</summary>
    public ShaderFloat X => ShaderOps.Component(this, "x");
    /// <summary>The y (green) component.</summary>
    public ShaderFloat Y => ShaderOps.Component(this, "y");
    /// <summary>The z (blue) component.</summary>
    public ShaderFloat Z => ShaderOps.Component(this, "z");
    /// <summary>The w (alpha) component.</summary>
    public ShaderFloat W => ShaderOps.Component(this, "w");
    /// <summary>The alpha (w) component.</summary>
    public ShaderFloat A => W;
    /// <summary>(x, y).</summary>
    public ShaderFloat2 XY => ShaderOps.Swizzle<ShaderFloat2>(this, "xy");
    /// <summary>The colour without alpha (x, y, z).</summary>
    public ShaderFloat3 RGB => ShaderOps.Swizzle<ShaderFloat3>(this, "xyz");
}

/// <summary>True or false in a graph being built: what comparisons give and <see cref="ShaderMath.Select{T}"/> takes.</summary>
public readonly struct ShaderBool : IShaderValue<ShaderBool>
{
    private readonly ShaderGraphInput? _input;
    private ShaderBool(ShaderGraphBuilder? builder, ShaderGraphInput input) => (Builder, _input) = (builder, input);

    /// <inheritdoc/>
    public ShaderType Type => ShaderType.Bool;
    /// <inheritdoc/>
    public ShaderGraphBuilder? Builder { get; }
    /// <inheritdoc/>
    public ShaderGraphInput Input => _input ?? ShaderGraphInput.Constant(false);
    /// <inheritdoc/>
    public static ShaderType ValueType => ShaderType.Bool;
    /// <inheritdoc/>
    public static ShaderBool From(ShaderGraphBuilder builder, ShaderGraphPort port) => new(builder, ShaderGraphInput.From(port));

    /// <summary>A constant.</summary>
    public static implicit operator ShaderBool(bool value) => new(null, ShaderGraphInput.Constant(value));
    public static ShaderBool operator &(ShaderBool a, ShaderBool b) => ShaderOps.Node<ShaderBool>("logic.and", ("a", a), ("b", b));
    public static ShaderBool operator |(ShaderBool a, ShaderBool b) => ShaderOps.Node<ShaderBool>("logic.or", ("a", a), ("b", b));
    public static ShaderBool operator !(ShaderBool a) => ShaderOps.Node<ShaderBool>("logic.not", ("in", a));

    /// <summary>1 when true, 0 when false.</summary>
    public ShaderFloat ToFloat() => ShaderOps.Node<ShaderFloat>("logic.to-float", ("in", this));
}

/// <summary>A texture (with its sampler) in a graph being built: the draw's (<see cref="ShaderGraphBuilder.MainTexture"/>) or a parameter.</summary>
public readonly struct ShaderTexture : IShaderValue<ShaderTexture>
{
    private ShaderTexture(ShaderGraphBuilder builder, ShaderGraphPort port) => (Builder, Port) = (builder, port);

    /// <inheritdoc/>
    public ShaderType Type => ShaderType.Texture2D;
    /// <inheritdoc/>
    public ShaderGraphBuilder? Builder { get; }
    /// <summary>The node output it is.</summary>
    public ShaderGraphPort Port { get; }
    /// <inheritdoc/>
    public ShaderGraphInput Input => ShaderGraphInput.From(Port);
    /// <inheritdoc/>
    public static ShaderType ValueType => ShaderType.Texture2D;
    /// <inheritdoc/>
    public static ShaderTexture From(ShaderGraphBuilder builder, ShaderGraphPort port) => new(builder, port);

    /// <summary>The colour at <paramref name="uv"/> (premultiplied, for the engine's textures), its mip level chosen from neighbouring pixels.</summary>
    public ShaderFloat4 Sample(ShaderFloat2 uv) => ShaderOps.Node<ShaderFloat4>("texture.sample", "rgba", ("texture", this), ("uv", uv));
    /// <summary>The colour at <paramref name="uv"/> from mip level <paramref name="lod"/>.</summary>
    public ShaderFloat4 SampleLevel(ShaderFloat2 uv, ShaderFloat lod) => ShaderOps.Node<ShaderFloat4>("texture.sample-level", "rgba", ("texture", this), ("uv", uv), ("lod", lod));
    /// <summary>The colour at <paramref name="uv"/>, its chosen mip level moved by <paramref name="bias"/>.</summary>
    public ShaderFloat4 SampleBias(ShaderFloat2 uv, ShaderFloat bias) => ShaderOps.Node<ShaderFloat4>("texture.sample-bias", "rgba", ("texture", this), ("uv", uv), ("bias", bias));
    /// <summary>The colour at <paramref name="uv"/>, the mip level chosen from the given derivatives of uv.</summary>
    public ShaderFloat4 SampleGradient(ShaderFloat2 uv, ShaderFloat2 ddx, ShaderFloat2 ddy) =>
        ShaderOps.Node<ShaderFloat4>("texture.sample-gradient", "rgba", ("texture", this), ("uv", uv), ("ddx", ddx), ("ddy", ddy));
    /// <summary>The texel at <paramref name="pixel"/> (whole pixels from the top-left), unfiltered. Not in web browsers (<see cref="ShaderTargets.Browser"/>).</summary>
    public ShaderFloat4 Load(ShaderFloat2 pixel) => ShaderOps.Node<ShaderFloat4>("texture.load", "rgba", ("texture", this), ("pixel", pixel));
    /// <summary>The texel at <paramref name="pixel"/> of mip level <paramref name="lod"/>, unfiltered. Not in web browsers (<see cref="ShaderTargets.Browser"/>).</summary>
    public ShaderFloat4 Load(ShaderFloat2 pixel, ShaderFloat lod) => ShaderOps.Node<ShaderFloat4>("texture.load", "rgba", ("texture", this), ("pixel", pixel), ("lod", lod));
    /// <summary>The width and height in pixels. Not in web browsers (<see cref="ShaderTargets.Browser"/>).</summary>
    public ShaderFloat2 Size() => ShaderOps.Node<ShaderFloat2>("texture.size", ("texture", this));
    /// <summary>The width and height in pixels of mip level <paramref name="lod"/>. Not in web browsers (<see cref="ShaderTargets.Browser"/>).</summary>
    public ShaderFloat2 Size(ShaderFloat lod) => ShaderOps.Node<ShaderFloat2>("texture.size", ("texture", this), ("lod", lod));
}

/// <summary>A 2 x 2 matrix in a graph being built.</summary>
public readonly struct ShaderFloat2x2 : IShaderValue<ShaderFloat2x2>
{
    private ShaderFloat2x2(ShaderGraphBuilder builder, ShaderGraphPort port) => (Builder, Input) = (builder, ShaderGraphInput.From(port));
    /// <inheritdoc/>
    public ShaderType Type => ShaderType.Float2x2;
    /// <inheritdoc/>
    public ShaderGraphBuilder? Builder { get; }
    /// <inheritdoc/>
    public ShaderGraphInput Input { get; }
    /// <inheritdoc/>
    public static ShaderType ValueType => ShaderType.Float2x2;
    /// <inheritdoc/>
    public static ShaderFloat2x2 From(ShaderGraphBuilder builder, ShaderGraphPort port) => new(builder, port);
    /// <summary>The matrix times a vector.</summary>
    public static ShaderFloat2 operator *(ShaderFloat2x2 m, ShaderFloat2 v) => ShaderOps.Node<ShaderFloat2>("matrix.multiply", ("a", m), ("b", v));
    /// <summary>The product of two matrices.</summary>
    public static ShaderFloat2x2 operator *(ShaderFloat2x2 a, ShaderFloat2x2 b) => ShaderOps.Node<ShaderFloat2x2>("matrix.multiply", ("a", a), ("b", b));
}

/// <summary>A 3 x 3 matrix in a graph being built.</summary>
public readonly struct ShaderFloat3x3 : IShaderValue<ShaderFloat3x3>
{
    private ShaderFloat3x3(ShaderGraphBuilder builder, ShaderGraphPort port) => (Builder, Input) = (builder, ShaderGraphInput.From(port));
    /// <inheritdoc/>
    public ShaderType Type => ShaderType.Float3x3;
    /// <inheritdoc/>
    public ShaderGraphBuilder? Builder { get; }
    /// <inheritdoc/>
    public ShaderGraphInput Input { get; }
    /// <inheritdoc/>
    public static ShaderType ValueType => ShaderType.Float3x3;
    /// <inheritdoc/>
    public static ShaderFloat3x3 From(ShaderGraphBuilder builder, ShaderGraphPort port) => new(builder, port);
    /// <summary>The matrix times a vector (a colour through a colour matrix).</summary>
    public static ShaderFloat3 operator *(ShaderFloat3x3 m, ShaderFloat3 v) => ShaderOps.Node<ShaderFloat3>("matrix.multiply", ("a", m), ("b", v));
    /// <summary>The product of two matrices.</summary>
    public static ShaderFloat3x3 operator *(ShaderFloat3x3 a, ShaderFloat3x3 b) => ShaderOps.Node<ShaderFloat3x3>("matrix.multiply", ("a", a), ("b", b));
}

/// <summary>A 4 x 4 matrix in a graph being built.</summary>
public readonly struct ShaderFloat4x4 : IShaderValue<ShaderFloat4x4>
{
    private ShaderFloat4x4(ShaderGraphBuilder builder, ShaderGraphPort port) => (Builder, Input) = (builder, ShaderGraphInput.From(port));
    /// <inheritdoc/>
    public ShaderType Type => ShaderType.Float4x4;
    /// <inheritdoc/>
    public ShaderGraphBuilder? Builder { get; }
    /// <inheritdoc/>
    public ShaderGraphInput Input { get; }
    /// <inheritdoc/>
    public static ShaderType ValueType => ShaderType.Float4x4;
    /// <inheritdoc/>
    public static ShaderFloat4x4 From(ShaderGraphBuilder builder, ShaderGraphPort port) => new(builder, port);
    /// <summary>The matrix times a vector (a colour matrix on rgba).</summary>
    public static ShaderFloat4 operator *(ShaderFloat4x4 m, ShaderFloat4 v) => ShaderOps.Node<ShaderFloat4>("matrix.multiply", ("a", m), ("b", v));
    /// <summary>The product of two matrices.</summary>
    public static ShaderFloat4x4 operator *(ShaderFloat4x4 a, ShaderFloat4x4 b) => ShaderOps.Node<ShaderFloat4x4>("matrix.multiply", ("a", a), ("b", b));
}

/// <summary>How the value types add nodes.</summary>
internal static class ShaderOps
{
    /// <summary>The builder of the first value that has one.</summary>
    internal static ShaderGraphBuilder BuilderOf(string type, params ReadOnlySpan<IShaderValue> values)
    {
        ShaderGraphBuilder? builder = null;
        foreach (var value in values)
        {
            if (value.Builder is null) continue;
            if (builder is not null && !ReferenceEquals(builder, value.Builder))
                throw new InvalidOperationException($"{type}: the values come from two different graphs; build each graph's values with its own builder.");
            builder = value.Builder;
        }
        return builder ?? throw new InvalidOperationException($"{type}: every value is a C# constant, so there is no graph to add the node to; compute the constant in C#, or start from a builder value (ShaderGraphBuilder.Constant).");
    }

    internal static T Node<T>(string type, params ReadOnlySpan<(string Port, IShaderValue Value)> inputs) where T : struct, IShaderValue<T> =>
        Node<T>(type, ShaderGraphPort.DefaultOutput, inputs);

    internal static T Node<T>(string type, string output, params ReadOnlySpan<(string Port, IShaderValue Value)> inputs) where T : struct, IShaderValue<T>
    {
        var values = new IShaderValue[inputs.Length];
        for (int i = 0; i < inputs.Length; i++) values[i] = inputs[i].Value;
        var builder = BuilderOf(type, values);
        var node = builder.Node(type);
        foreach (var (port, value) in inputs) node.Inputs[port] = value.Input;
        return T.From(builder, new ShaderGraphPort(node.Id, output));
    }

    internal static T Unary<T>(string type, T a) where T : struct, IShaderValue<T> => Node<T>(type, ("in", a));
    internal static T Binary<T>(string type, IShaderValue a, IShaderValue b) where T : struct, IShaderValue<T> => Node<T>(type, ("a", a), ("b", b));
    internal static ShaderBool Compare(string operation, ShaderFloat a, ShaderFloat b) =>
        Set(Node<ShaderBool>("logic.compare", ("a", a), ("b", b)), ("operation", operation));

    internal static T Swizzle<T>(IShaderValue value, string mask) where T : struct, IShaderValue<T> =>
        Set(Node<T>("vector.swizzle", ("in", value)), ("mask", mask));

    /// <summary>Sets properties of the node <paramref name="value"/> is an output of, and returns the value.</summary>
    internal static T Set<T>(T value, params ReadOnlySpan<(string Name, string Value)> properties) where T : struct, IShaderValue<T>
    {
        var node = value.Builder!.Graph.Find(value.Input.Link!.Value.Node)!;
        foreach (var (name, text) in properties) node.Set(name, text);
        return value;
    }

    internal static ShaderFloat Component(IShaderValue value, string component) => Node<ShaderFloat>("vector.split", component, ("in", value));
}

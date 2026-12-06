using System.Globalization;

namespace MicroEngine.Shaders;

/// <summary>
/// The node catalog: every node type a graph may use, by category. It is the industry baseline of Unity's Shader
/// Graph, Unreal's Material Editor and Godot's VisualShader for 2D materials: built-in inputs, constants and parameters, arithmetic and functions on
/// floats and vectors, vector construction and swizzles, comparisons and branches, UV transforms, texture sampling,
/// derivatives, colour conversions, adjustments and blend modes, gradients, noise and procedural shapes, matrices, and
/// functions (subgraphs). An editor lists <see cref="All"/>; a graph names a type by its <see cref="ShaderNodeType.Id"/>.
/// </summary>
public static partial class ShaderNodes
{
    private static readonly Dictionary<string, ShaderNodeType> s_byId;

    static ShaderNodes()
    {
        All = [.. Inputs(), .. Constants(), .. MathNodes(), .. VectorNodes(), .. MatrixNodes(), .. LogicNodes(), .. UvNodes(),
            .. TextureNodes(), .. DerivativeNodes(), .. ColorNodes(), .. NoiseNodes(), .. ShapeNodes(), .. FunctionNodes()];
        s_byId = All.ToDictionary(t => t.Id, StringComparer.Ordinal);
    }

    /// <summary>Every node type, grouped by category.</summary>
    public static IReadOnlyList<ShaderNodeType> All { get; }

    /// <summary>The node type with <paramref name="id"/>, or null.</summary>
    public static ShaderNodeType? Find(string id) => s_byId.GetValueOrDefault(id);

    /// <summary>
    /// The actual ports of <paramref name="node"/> in <paramref name="graph"/> (inside <paramref name="function"/> when
    /// it is one of its nodes): the node type's ports, or for a <c>parameter</c>, <c>function.call</c>,
    /// <c>function.input</c> or <c>vector.swizzle</c> node, the ports its properties give. Null when the node type is
    /// unknown or its properties name nothing (validation says why).
    /// </summary>
    public static (IReadOnlyList<ShaderNodePort> Inputs, IReadOnlyList<ShaderNodePort> Outputs)? PortsOf(ShaderGraphNode node, ShaderGraph graph, ShaderGraphFunction? function = null)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(graph);
        if (Find(node.Type) is not { } type) return null;
        if (type.Ports is null) return (type.Inputs, type.Outputs);
        return type.Ports(node, new PortScope(graph, function), static (_, _, _) => { }) is { } ports ? (ports.Inputs, ports.Outputs) : null;
    }

    private static readonly ShaderPortType D = ShaderPortType.Dynamic;
    private const ShaderType B = ShaderType.Bool, F = ShaderType.Float, F2 = ShaderType.Float2, F3 = ShaderType.Float3, F4 = ShaderType.Float4, Tex = ShaderType.Texture2D;

    private static ShaderNodePort P(string name, ShaderPortType type, string description = "", params float[] value) =>
        new(name, type, value.Length == 0 ? null : value, description);

    private static ShaderNodePort O(ShaderPortType type, string name = ShaderGraphPort.DefaultOutput, string description = "") => new(name, type, null, description);

    /// <summary>One dynamic input "in", one dynamic output: <c>function(in)</c>.</summary>
    private static ShaderNodeType Unary(string id, string title, string function, string description) =>
        new(id, title, description, [P("in", D)], [O(D)], (e, _) => $"{function}({e.In("in")})");

    /// <summary>Two dynamic inputs "a" and "b", one dynamic output: <c>a op b</c>, or <c>function(a, b)</c> when op is a name.</summary>
    private static ShaderNodeType Binary(string id, string title, string op, string description, float a = 0, float b = 0) =>
        new(id, title, description, [P("a", D, "", a), P("b", D, "", b)], [O(D)],
            char.IsLetter(op[0]) ? (e, _) => $"{op}({e.In("a")}, {e.In("b")})" : (e, _) => $"({e.In("a")} {op} {e.In("b")})");

    private static ShaderNodeProperty Choice(string name, string description, params string[] choices) => new(name, choices[0], choices, description);

    /// <summary>A float as HLSL writes it: shortest round-trip form with a decimal point or exponent and the f suffix (an unsuffixed literal can pick an intrinsic's double overload).</summary>
    internal static string Literal(float value)
    {
        string s = value.ToString("R", CultureInfo.InvariantCulture);
        return (s.Contains('.') || s.Contains('E') ? s : s + ".0") + "f";
    }

    private static IEnumerable<ShaderNodeType> Inputs()
    {
        yield return new ShaderNodeType("input.uv", "UV", "The texture coordinate of the pixel in the draw's texture: (0, 0) at its top-left corner, (1, 1) at its bottom-right.",
            [], [O(F2)], (_, _) => "input.TexCoord") { AllowedInFunctions = false };
        yield return new ShaderNodeType("input.vertex-color", "Vertex Color", "The draw's colour at the pixel (the tint a draw call passes), premultiplied by its alpha.",
            [], [O(F4)], (_, _) => "input.Color") { AllowedInFunctions = false };
        yield return new ShaderNodeType("input.main-texture", "Main Texture", "The texture the draw call passes (a sprite's image, a render target), with the draw's sampler.",
            [], [O(Tex)], null) { AllowedInFunctions = false };
        yield return new ShaderNodeType("input.screen-position", "Screen Position", "The pixel's position in the target being drawn, in pixels from its top-left corner (pixel centres at .5).",
            [], [O(F2)], (_, _) => "input.Position.xy") { AllowedInFunctions = false, FragmentOnly = true };
        yield return new ShaderNodeType("input.time", "Time", "Seconds of the game's clock: the float parameter 'Time', which the game sets (a paused or slowed game keeps its effects in step).",
            [], [O(F)], null) { AllowedInFunctions = false };
        yield return new ShaderNodeType("input.screen-size", "Screen Size", "The size of the target being drawn, in pixels: the float2 parameter 'ScreenSize', which the game sets.",
            [], [O(F2)], null) { AllowedInFunctions = false };
        yield return new ShaderNodeType("parameter", "Parameter", "A value or texture the game sets on the material by name; its type is the parameter's.",
            [], [O(D)], null)
        {
            AllowedInFunctions = false,
            Properties = [new("name", "", [], "The declared parameter it reads.")],
            Ports = static (node, scope, report) =>
            {
                string name = node.Properties.GetValueOrDefault("name") ?? "";
                var parameter = scope.Graph.Parameters.Find(p => p.Name == name);
                if (parameter is null)
                {
                    report(ShaderGraphCodes.MissingParameter, name.Length == 0 ? "a parameter node needs the property 'name'." : $"no parameter is named '{name}'; declare it in the graph's parameters ({string.Join(", ", scope.Graph.Parameters.Select(p => p.Name).DefaultIfEmpty("none declared"))}).", "name");
                    return null;
                }
                return ([], [O(parameter.Type)]);
            },
        };
    }

    private static IEnumerable<ShaderNodeType> Constants()
    {
        foreach (var (type, title) in new[] { (F, "Float"), (F2, "Vector 2"), (F3, "Vector 3"), (F4, "Vector 4") })
            yield return new ShaderNodeType("constant." + type.Name(), title, $"A {type.Name()} value.", [P("value", type)], [O(type)], (e, _) => e.In("value"));
        yield return new ShaderNodeType("constant.color", "Color", "A colour (r, g, b, a), straight (not premultiplied).", [P("value", F4, "", 1, 1, 1, 1)], [O(F4)], (e, _) => e.In("value"));
        yield return new ShaderNodeType("constant.bool", "Boolean", "True or false.", [P("value", B)], [O(B)], (e, _) => e.In("value"));
        yield return new ShaderNodeType("constant.math", "Constant", "A mathematical constant: pi, tau (2 pi), e, sqrt2, or phi (the golden ratio).", [], [O(F)],
            (e, _) => e.Prop("name") switch
            {
                "tau" => "6.28318530717958647692",
                "e" => "2.71828182845904523536",
                "sqrt2" => "1.41421356237309504880",
                "phi" => "1.61803398874989484820",
                _ => "3.14159265358979323846",
            })
        { Properties = [Choice("name", "Which constant.", "pi", "tau", "e", "sqrt2", "phi")] };
    }

    private static IEnumerable<ShaderNodeType> MathNodes()
    {
        yield return Binary("math.add", "Add", "+", "a + b.");
        yield return Binary("math.subtract", "Subtract", "-", "a - b.");
        yield return Binary("math.multiply", "Multiply", "*", "a * b, component by component.", 1, 1);
        yield return Binary("math.divide", "Divide", "/", "a / b, component by component.", 1, 1);
        yield return Binary("math.power", "Power", "pow", "a raised to b (a must not be negative).", 1, 1);
        yield return Binary("math.minimum", "Minimum", "min", "The smaller of a and b.");
        yield return Binary("math.maximum", "Maximum", "max", "The larger of a and b.");
        yield return Binary("math.modulo", "Modulo", "fmod", "The remainder of a / b, with the sign of a.", 0, 1);
        yield return Binary("math.atan2", "Arctangent 2", "atan2", "The angle of the point (b, a) in radians, from -pi to pi: a is y, b is x.");
        yield return Unary("math.absolute", "Absolute", "abs", "The value without its sign.");
        yield return Unary("math.negate", "Negate", "-", "-in.");
        yield return new ShaderNodeType("math.reciprocal", "Reciprocal", "1 / in.", [P("in", D, "", 1)], [O(D)], (e, _) => $"(1.0 / {e.In("in")})");
        yield return new ShaderNodeType("math.one-minus", "One Minus", "1 - in.", [P("in", D)], [O(D)], (e, _) => $"(1.0 - {e.In("in")})");
        yield return new ShaderNodeType("math.square", "Square", "in * in.", [P("in", D)], [O(D)], (e, _) => $"({e.In("in")} * {e.In("in")})");
        yield return Unary("math.square-root", "Square Root", "sqrt", "The square root.");
        yield return Unary("math.reciprocal-square-root", "Reciprocal Square Root", "rsqrt", "1 / sqrt(in).");
        yield return Unary("math.sign", "Sign", "sign", "-1, 0 or 1.");
        yield return Unary("math.floor", "Floor", "floor", "The largest whole number not above in.");
        yield return Unary("math.ceiling", "Ceiling", "ceil", "The smallest whole number not below in.");
        yield return Unary("math.round", "Round", "round", "The nearest whole number.");
        yield return Unary("math.truncate", "Truncate", "trunc", "The whole part, towards zero.");
        yield return Unary("math.fraction", "Fraction", "frac", "in - floor(in).");
        yield return Unary("math.saturate", "Saturate", "saturate", "in clamped to [0, 1].");
        yield return Unary("math.exp", "Exponential", "exp", "e raised to in.");
        yield return Unary("math.exp2", "Exponential 2", "exp2", "2 raised to in.");
        yield return Unary("math.log", "Log", "log", "The natural logarithm.");
        yield return Unary("math.log2", "Log 2", "log2", "The base-2 logarithm.");
        yield return Unary("math.log10", "Log 10", "log10", "The base-10 logarithm.");
        yield return Unary("math.sine", "Sine", "sin", "The sine of an angle in radians.");
        yield return Unary("math.cosine", "Cosine", "cos", "The cosine of an angle in radians.");
        yield return Unary("math.tangent", "Tangent", "tan", "The tangent of an angle in radians.");
        yield return Unary("math.arcsine", "Arcsine", "asin", "The angle whose sine is in.");
        yield return Unary("math.arccosine", "Arccosine", "acos", "The angle whose cosine is in.");
        yield return Unary("math.arctangent", "Arctangent", "atan", "The angle whose tangent is in.");
        yield return Unary("math.hyperbolic-sine", "Hyperbolic Sine", "sinh", "sinh(in).");
        yield return Unary("math.hyperbolic-cosine", "Hyperbolic Cosine", "cosh", "cosh(in).");
        yield return Unary("math.hyperbolic-tangent", "Hyperbolic Tangent", "tanh", "tanh(in).");
        yield return Unary("math.degrees-to-radians", "Degrees To Radians", "radians", "Degrees to radians.");
        yield return Unary("math.radians-to-degrees", "Radians To Degrees", "degrees", "Radians to degrees.");
        yield return new ShaderNodeType("math.clamp", "Clamp", "in kept between min and max.", [P("in", D), P("min", D), P("max", D, "", 1)], [O(D)],
            (e, _) => $"clamp({e.In("in")}, {e.In("min")}, {e.In("max")})");
        yield return new ShaderNodeType("math.step", "Step", "1 where in is at least edge, else 0.", [P("edge", D, "", 0.5f), P("in", D)], [O(D)],
            (e, _) => $"step({e.In("edge")}, {e.In("in")})");
        yield return new ShaderNodeType("math.smoothstep", "Smoothstep", "0 below edge0, 1 above edge1, a smooth curve between.", [P("edge0", D), P("edge1", D, "", 1), P("in", D)], [O(D)],
            (e, _) => $"smoothstep({e.In("edge0")}, {e.In("edge1")}, {e.In("in")})");
        yield return new ShaderNodeType("math.lerp", "Lerp", "a + (b - a) * t: a at t = 0, b at t = 1.", [P("a", D), P("b", D, "", 1), P("t", D, "", 0.5f)], [O(D)],
            (e, _) => $"lerp({e.In("a")}, {e.In("b")}, {e.In("t")})");
        yield return new ShaderNodeType("math.inverse-lerp", "Inverse Lerp", "Where value lies between a and b: 0 at a, 1 at b.", [P("a", D), P("b", D, "", 1), P("value", D, "", 0.5f)], [O(D)],
            (e, _) => $"(({e.In("value")} - {e.In("a")}) / ({e.In("b")} - {e.In("a")}))");
        yield return new ShaderNodeType("math.remap", "Remap", "in moved from the range [in-min, in-max] to [out-min, out-max].",
            [P("in", D), P("in-min", D), P("in-max", D, "", 1), P("out-min", D), P("out-max", D, "", 1)], [O(D)],
            (e, _) => $"({e.In("out-min")} + ({e.In("in")} - {e.In("in-min")}) * ({e.In("out-max")} - {e.In("out-min")}) / ({e.In("in-max")} - {e.In("in-min")}))");
        yield return new ShaderNodeType("math.posterize", "Posterize", "in rounded down to steps levels per unit.", [P("in", D), P("steps", D, "", 4)], [O(D)],
            (e, _) => $"(floor({e.In("in")} * {e.In("steps")}) / {e.In("steps")})");
        yield return new ShaderNodeType("math.multiply-add", "Multiply Add", "a * b + c.", [P("a", D), P("b", D, "", 1), P("c", D)], [O(D)],
            (e, _) => $"mad({e.In("a")}, {e.In("b")}, {e.In("c")})");
    }

    private static IEnumerable<ShaderNodeType> VectorNodes()
    {
        yield return new ShaderNodeType("vector.length", "Length", "The vector's length.", [P("in", D)], [O(F)], (e, _) => $"length({e.In("in")})");
        yield return new ShaderNodeType("vector.distance", "Distance", "The distance between two points.", [P("a", D), P("b", D)], [O(F)], (e, _) => $"distance({e.In("a")}, {e.In("b")})");
        yield return new ShaderNodeType("vector.dot", "Dot Product", "a . b.", [P("a", D), P("b", D)], [O(F)], (e, _) => $"dot({e.In("a")}, {e.In("b")})");
        yield return new ShaderNodeType("vector.cross", "Cross Product", "a x b, for three-component vectors.", [P("a", F3), P("b", F3)], [O(F3)], (e, _) => $"cross({e.In("a")}, {e.In("b")})");
        yield return Unary("vector.normalize", "Normalize", "normalize", "The vector scaled to length 1.");
        yield return new ShaderNodeType("vector.reflect", "Reflect", "in reflected about a surface whose normal is normal (of length 1).", [P("in", D), P("normal", D)], [O(D)],
            (e, _) => $"reflect({e.In("in")}, {e.In("normal")})");
        yield return new ShaderNodeType("vector.refract", "Refract", "in bent through a surface whose normal is normal, by the ratio of refraction indices eta.",
            [P("in", D), P("normal", D), P("eta", F, "", 1)], [O(D)], (e, _) => $"refract({e.In("in")}, {e.In("normal")}, {e.In("eta")})");
        yield return new ShaderNodeType("vector.project", "Projection", "The part of a along b.", [P("a", D), P("b", D, "", 1)], [O(D)],
            (e, _) => $"({e.In("b")} * (dot({e.In("a")}, {e.In("b")}) / dot({e.In("b")}, {e.In("b")})))");
        yield return new ShaderNodeType("vector.reject", "Rejection", "The part of a across b (a minus its projection).", [P("a", D), P("b", D, "", 1)], [O(D)],
            (e, _) => $"({e.In("a")} - {e.In("b")} * (dot({e.In("a")}, {e.In("b")}) / dot({e.In("b")}, {e.In("b")})))");
        yield return new ShaderNodeType("vector.float2", "Make Vector 2", "A float2 from two floats.", [P("x", F), P("y", F)], [O(F2)], (e, _) => $"float2({e.In("x")}, {e.In("y")})");
        yield return new ShaderNodeType("vector.float3", "Make Vector 3", "A float3 from three floats.", [P("x", F), P("y", F), P("z", F)], [O(F3)],
            (e, _) => $"float3({e.In("x")}, {e.In("y")}, {e.In("z")})");
        yield return new ShaderNodeType("vector.float4", "Make Vector 4", "A float4 from four floats.", [P("x", F), P("y", F), P("z", F), P("w", F)], [O(F4)],
            (e, _) => $"float4({e.In("x")}, {e.In("y")}, {e.In("z")}, {e.In("w")})");
        yield return new ShaderNodeType("vector.combine", "Combine", "Channels into colours: rgba (float4), rgb (float3) and rg (float2).",
            [P("r", F), P("g", F), P("b", F), P("a", F, "", 1)], [O(F4, "rgba"), O(F3, "rgb"), O(F2, "rg")],
            (e, o) => o switch
            {
                "rgba" => $"float4({e.In("r")}, {e.In("g")}, {e.In("b")}, {e.In("a")})",
                "rgb" => $"float3({e.In("r")}, {e.In("g")}, {e.In("b")})",
                _ => $"float2({e.In("r")}, {e.In("g")})",
            });
        yield return new ShaderNodeType("vector.split", "Split", "A vector's components; those it does not have are 0.", [P("in", D)], [O(F, "x"), O(F, "y"), O(F, "z"), O(F, "w")],
            (e, o) =>
            {
                int index = "xyzw".IndexOf(o, StringComparison.Ordinal), width = e.InType("in").Components();
                return index >= width ? "0.0" : width == 1 ? e.In("in") : $"{e.In("in")}.{o}";
            });
        yield return new ShaderNodeType("vector.swizzle", "Swizzle", "Components picked and reordered by a mask of 1 to 4 of x, y, z, w (or r, g, b, a): \"yx\", \"rgb\", \"xxxx\".",
            [P("in", D)], [O(D)], (e, _) => $"({e.In("in")}).{Mask(e.Prop("mask"))}")
        {
            Properties = [new("mask", "xyzw", [], "1 to 4 of x, y, z, w or of r, g, b, a.")],
            Ports = static (node, _, report) =>
            {
                string mask = node.Properties.GetValueOrDefault("mask") ?? "xyzw";
                if (Mask(mask) is not { } m)
                {
                    report(ShaderGraphCodes.InvalidProperty, $"the mask '{mask}' is not 1 to 4 of x, y, z, w (or of r, g, b, a, not mixed).", "mask");
                    return null;
                }
                return ([P("in", D)], [O(ShaderTypes.Vector(m.Length))]);
            },
            Resolve = static (inputs, node, expected, outputs) =>
            {
                string mask = Mask(node.Properties.GetValueOrDefault("mask") ?? "xyzw")!;
                var input = inputs.GetValueOrDefault("in", F);
                if (!input.IsNumeric()) return $"a swizzle takes a float or a float vector, not a {input.Name()}.";
                int width = input.Components();
                if (mask.Any(c => "xyzw".IndexOf(c) >= width))
                    return $"the mask '{node.Properties.GetValueOrDefault("mask") ?? "xyzw"}' reads components a {input.Name()} does not have.";
                expected["in"] = input;
                outputs["out"] = ShaderTypes.Vector(mask.Length);
                return null;
            },
        };
        yield return new ShaderNodeType("vector.append", "Append", "a's components followed by b's (a float2 and a float make a float3); at most 4.", [P("a", D), P("b", D)], [O(D)],
            (e, _) => $"{e.OutType("out").Name()}({e.In("a")}, {e.In("b")})")
        {
            Resolve = static (inputs, _, expected, outputs) =>
            {
                var a = inputs.GetValueOrDefault("a", F);
                var b = inputs.GetValueOrDefault("b", F);
                if (!a.IsNumeric() || !b.IsNumeric()) return $"append takes floats and float vectors, not a {(a.IsNumeric() ? b : a).Name()}.";
                int width = a.Components() + b.Components();
                if (width > 4) return $"a {a.Name()} and a {b.Name()} make {width} components; a vector has at most 4.";
                (expected["a"], expected["b"], outputs["out"]) = (a, b, ShaderTypes.Vector(width));
                return null;
            },
        };
    }

    /// <summary>A swizzle mask as x, y, z, w letters, or null when it is not one.</summary>
    internal static string? Mask(string? mask)
    {
        if (mask is not { Length: >= 1 and <= 4 }) return null;
        if (mask.All(c => "xyzw".Contains(c))) return mask;
        if (mask.All(c => "rgba".Contains(c))) return new string([.. mask.Select(c => "xyzw"["rgba".IndexOf(c)])]);
        return null;
    }

    private static IEnumerable<ShaderNodeType> MatrixNodes()
    {
        foreach (var (type, size) in new[] { (ShaderType.Float2x2, 2), (ShaderType.Float3x3, 3), (ShaderType.Float4x4, 4) })
        {
            var row = ShaderTypes.Vector(size);
            var rows = Enumerable.Range(0, size).Select(i => P("row" + i, row, "", [.. Enumerable.Range(0, size).Select(j => i == j ? 1f : 0f)])).ToArray();
            yield return new ShaderNodeType($"matrix.{type.Name()}", $"Matrix {size}x{size}", $"A {size} x {size} matrix from its rows (the identity by default).", rows, [O(type)],
                (e, _) => $"{type.Name()}({string.Join(", ", Enumerable.Range(0, size).Select(i => e.In("row" + i)))})");
        }
        yield return new ShaderNodeType("matrix.multiply", "Matrix Multiply", "a * b: a matrix times a vector of its size (a transformed vector), or two matrices of one size.",
            [P("a", ShaderType.Float4x4), P("b", D)], [O(D)], (e, _) => $"mul({e.In("a")}, {e.In("b")})")
        {
            Resolve = static (inputs, _, expected, outputs) =>
            {
                if (!inputs.TryGetValue("a", out var a) || !a.IsMatrix()) return "a must be connected to a matrix.";
                int size = (int)Math.Sqrt(a.Components());
                var b = inputs.GetValueOrDefault("b", F);
                if (b == a) (expected["a"], expected["b"], outputs["out"]) = (a, a, a);
                else if (b == ShaderTypes.Vector(size) || b == F) (expected["a"], expected["b"], outputs["out"]) = (a, ShaderTypes.Vector(size), ShaderTypes.Vector(size));
                else return $"a {a.Name()} multiplies a float{size} or a {a.Name()}, not a {b.Name()}.";
                return null;
            },
        };
        yield return new ShaderNodeType("matrix.transpose", "Transpose", "The matrix with rows and columns swapped.", [P("in", ShaderType.Float4x4)], [O(ShaderType.Float4x4)], (e, _) => $"transpose({e.In("in")})")
        { Resolve = static (inputs, _, expected, outputs) => SameMatrix(inputs, expected, outputs, outputs: true) };
        yield return new ShaderNodeType("matrix.determinant", "Determinant", "The matrix's determinant.", [P("in", ShaderType.Float4x4)], [O(F)], (e, _) => $"determinant({e.In("in")})")
        { Resolve = static (inputs, _, expected, outputs) => SameMatrix(inputs, expected, outputs, outputs: false) };
    }

    private static string? SameMatrix(IReadOnlyDictionary<string, ShaderType> inputs, Dictionary<string, ShaderType> expected, Dictionary<string, ShaderType> result, bool outputs)
    {
        if (!inputs.TryGetValue("in", out var m) || !m.IsMatrix()) return "in must be connected to a matrix.";
        expected["in"] = m;
        result["out"] = outputs ? m : F;
        return null;
    }

    private static IEnumerable<ShaderNodeType> LogicNodes()
    {
        yield return new ShaderNodeType("logic.compare", "Comparison", "Whether a compares to b as the operation says.", [P("a", F), P("b", F)], [O(B)],
            (e, _) => $"({e.In("a")} {e.Prop("operation") switch { "not-equal" => "!=", "less" => "<", "less-equal" => "<=", "greater" => ">", "greater-equal" => ">=", _ => "==" }} {e.In("b")})")
        { Properties = [Choice("operation", "How a and b compare.", "equal", "not-equal", "less", "less-equal", "greater", "greater-equal")] };
        yield return new ShaderNodeType("logic.and", "And", "Both a and b.", [P("a", B), P("b", B)], [O(B)], (e, _) => $"({e.In("a")} && {e.In("b")})");
        yield return new ShaderNodeType("logic.or", "Or", "a, b or both.", [P("a", B), P("b", B)], [O(B)], (e, _) => $"({e.In("a")} || {e.In("b")})");
        yield return new ShaderNodeType("logic.nand", "Nand", "Not both a and b.", [P("a", B), P("b", B)], [O(B)], (e, _) => $"(!({e.In("a")} && {e.In("b")}))");
        yield return new ShaderNodeType("logic.not", "Not", "The opposite of in.", [P("in", B)], [O(B)], (e, _) => $"(!{e.In("in")})");
        yield return new ShaderNodeType("logic.branch", "Branch", "true when the predicate holds, false otherwise.", [P("predicate", B), P("true", D, "", 1), P("false", D)], [O(D)],
            (e, _) => $"({e.In("predicate")} ? {e.In("true")} : {e.In("false")})");
        yield return new ShaderNodeType("logic.all", "All", "Whether every component of in is not zero.", [P("in", D)], [O(B)], (e, _) => $"all({e.In("in")})");
        yield return new ShaderNodeType("logic.any", "Any", "Whether a component of in is not zero.", [P("in", D)], [O(B)], (e, _) => $"any({e.In("in")})");
        yield return new ShaderNodeType("logic.is-nan", "Is NaN", "Whether in is not a number.", [P("in", F)], [O(B)], (e, _) => $"isnan({e.In("in")})");
        yield return new ShaderNodeType("logic.is-infinite", "Is Infinite", "Whether in is infinite.", [P("in", F)], [O(B)], (e, _) => $"isinf({e.In("in")})");
        yield return new ShaderNodeType("logic.to-float", "Bool To Float", "1 for true, 0 for false.", [P("in", B)], [O(F)], (e, _) => $"({e.In("in")} ? 1.0 : 0.0)");
    }

    private static IEnumerable<ShaderNodeType> UvNodes()
    {
        var uv = P("uv", F2, "The coordinate to change; connect input.uv for the draw's.");
        var center = P("center", F2, "", 0.5f, 0.5f);
        yield return new ShaderNodeType("uv.tiling-offset", "Tiling And Offset", "uv * tiling + offset: repeats and moves a texture.", [uv, P("tiling", F2, "", 1, 1), P("offset", F2)], [O(F2)],
            (e, _) => $"({e.In("uv")} * {e.In("tiling")} + {e.In("offset")})");
        yield return new ShaderNodeType("uv.rotate", "Rotate", "uv turned about center by angle, in radians (what is read through it turns the other way).", [uv, center, P("angle", F)], [O(F2)],
            (e, _) => $"me_rotate({e.In("uv")}, {e.In("center")}, {e.In("angle")})") { Helpers = ["me_rotate"] };
        yield return new ShaderNodeType("uv.twirl", "Twirl", "A whirl around center, stronger with distance.", [uv, center, P("strength", F, "", 10), P("offset", F2)], [O(F2)],
            (e, _) => $"me_twirl({e.In("uv")}, {e.In("center")}, {e.In("strength")}, {e.In("offset")})") { Helpers = ["me_twirl"] };
        yield return new ShaderNodeType("uv.spherize", "Spherize", "A fisheye bulge around center.", [uv, center, P("strength", F2, "", 10, 10), P("offset", F2)], [O(F2)],
            (e, _) => $"me_spherize({e.In("uv")}, {e.In("center")}, {e.In("strength")}, {e.In("offset")})") { Helpers = ["me_spherize"] };
        yield return new ShaderNodeType("uv.radial-shear", "Radial Shear", "A swirl that grows with the square of the distance from center.", [uv, center, P("strength", F2, "", 10, 10), P("offset", F2)], [O(F2)],
            (e, _) => $"me_radial_shear({e.In("uv")}, {e.In("center")}, {e.In("strength")}, {e.In("offset")})") { Helpers = ["me_radial_shear"] };
        yield return new ShaderNodeType("uv.polar", "Polar Coordinates", "(distance from center x 2 x radial-scale, angle in turns x length-scale).",
            [uv, center, P("radial-scale", F, "", 1), P("length-scale", F, "", 1)], [O(F2)],
            (e, _) => $"me_polar({e.In("uv")}, {e.In("center")}, {e.In("radial-scale")}, {e.In("length-scale")})") { Helpers = ["me_polar"] };
        yield return new ShaderNodeType("uv.flipbook", "Flipbook", "uv inside cell tile of a sheet of columns x rows cells, read left to right and top to bottom (tile wraps around).",
            [uv, P("columns", F, "", 1), P("rows", F, "", 1), P("tile", F)], [O(F2)],
            (e, _) => $"me_flipbook({e.In("uv")}, {e.In("columns")}, {e.In("rows")}, {e.In("tile")})") { Helpers = ["me_flipbook"] };
        yield return new ShaderNodeType("uv.pixelate", "Pixelate", "uv snapped to the centres of a grid of resolution cells: big pixels.", [uv, P("resolution", F2, "", 64, 64)], [O(F2)],
            (e, _) => $"((floor({e.In("uv")} * {e.In("resolution")}) + 0.5) / {e.In("resolution")})");
    }

    private static IEnumerable<ShaderNodeType> TextureNodes()
    {
        var texture = P("texture", Tex, "Connect input.main-texture or a texture parameter.");
        var uv = P("uv", F2, "Where to read; connect input.uv for the draw's coordinate.");
        var rgba = new[] { O(F4, "rgba", "The colour as the texture holds it (premultiplied for the engine's textures)."), O(F, "r"), O(F, "g"), O(F, "b"), O(F, "a") };
        Emitter Channels(Func<NodeEmit, string, string> sample) => (e, o) =>
        {
            string value = e.Temp(F4, sample(e, e.Texture("texture").Texture));
            return o == "rgba" ? value : $"{value}.{o}";
        };
        yield return new ShaderNodeType("texture.sample", "Sample Texture", "The texture's colour at uv, filtered with the sampler, its mip level chosen from neighbouring pixels.", [texture, uv], rgba,
            Channels((e, t) => $"{t}.Sample({e.Texture("texture").Sampler}, {e.In("uv")})")) { FragmentOnly = true };
        yield return new ShaderNodeType("texture.sample-level", "Sample Texture LOD", "The texture's colour at uv from mip level lod (0 is the full image).", [texture, uv, P("lod", F)], rgba,
            Channels((e, t) => $"{t}.SampleLevel({e.Texture("texture").Sampler}, {e.In("uv")}, {e.In("lod")})"));
        yield return new ShaderNodeType("texture.sample-bias", "Sample Texture Bias", "As Sample Texture, with the chosen mip level moved by bias.", [texture, uv, P("bias", F)], rgba,
            Channels((e, t) => $"{t}.SampleBias({e.Texture("texture").Sampler}, {e.In("uv")}, {e.In("bias")})")) { FragmentOnly = true };
        yield return new ShaderNodeType("texture.sample-gradient", "Sample Texture Gradient", "The texture's colour at uv with the mip level chosen from the given derivatives of uv.",
            [texture, uv, P("ddx", F2), P("ddy", F2)], rgba,
            Channels((e, t) => $"{t}.SampleGrad({e.Texture("texture").Sampler}, {e.In("uv")}, {e.In("ddx")}, {e.In("ddy")})"));
        // WebGL 2's GLSL ES reads a texel or a size only through a combined sampler, which the browser's device does
        // not bind for these: they run everywhere else.
        yield return new ShaderNodeType("texture.load", "Load Texel", "The texel at pixel (whole pixels from the top-left, fractions dropped) of mip level lod, unfiltered.",
            [texture, P("pixel", F2, "Which texel, in pixels."), P("lod", F)], rgba,
            Channels((e, t) => $"{t}.Load(int3(int2({e.In("pixel")}), (int){e.In("lod")}))")) { UnsupportedTargets = ShaderTargets.Browser };
        yield return new ShaderNodeType("texture.size", "Texture Size", "The width and height in pixels of the texture's mip level lod (0 is the full image).",
            [texture, P("lod", F)], [O(F2)],
            (e, _) => $"me_texture_size({e.Texture("texture").Texture}, {e.In("lod")})") { Helpers = ["me_texture_size"], UnsupportedTargets = ShaderTargets.Browser };
    }

    private static IEnumerable<ShaderNodeType> DerivativeNodes()
    {
        yield return new ShaderNodeType("derivative.ddx", "DDX", "How in changes from this pixel to the next one across.", [P("in", D)], [O(D)], (e, _) => $"ddx({e.In("in")})") { FragmentOnly = true };
        yield return new ShaderNodeType("derivative.ddy", "DDY", "How in changes from this pixel to the next one down.", [P("in", D)], [O(D)], (e, _) => $"ddy({e.In("in")})") { FragmentOnly = true };
        yield return new ShaderNodeType("derivative.fwidth", "DDXY", "abs(ddx(in)) + abs(ddy(in)): how fast in changes around the pixel.", [P("in", D)], [O(D)], (e, _) => $"fwidth({e.In("in")})") { FragmentOnly = true };
        // GLSL ES 3.00 (WebGL 2) has only the plain derivatives.
        foreach (var (axis, across) in new[] { ("x", "across"), ("y", "down") })
        {
            yield return new ShaderNodeType($"derivative.dd{axis}-coarse", $"DD{axis.ToUpperInvariant()} Coarse",
                $"How in changes {across}, one value per 2×2 block of pixels: cheaper, and the same for the block's four pixels.", [P("in", D)], [O(D)],
                (e, _) => $"dd{axis}_coarse({e.In("in")})") { FragmentOnly = true, UnsupportedTargets = ShaderTargets.Browser };
            yield return new ShaderNodeType($"derivative.dd{axis}-fine", $"DD{axis.ToUpperInvariant()} Fine",
                $"How in changes {across}, from this pixel's own neighbour: the most precise derivative.", [P("in", D)], [O(D)],
                (e, _) => $"dd{axis}_fine({e.In("in")})") { FragmentOnly = true, UnsupportedTargets = ShaderTargets.Browser };
        }
    }

    private static IEnumerable<ShaderNodeType> ColorNodes()
    {
        var rgb = P("in", F3, "A straight (not premultiplied) colour.");
        yield return new ShaderNodeType("color.rgb-to-hsv", "RGB To HSV", "Hue (in turns, 0 to 1), saturation and value of a colour.", [rgb], [O(F3)], (e, _) => $"me_rgb_to_hsv({e.In("in")})") { Helpers = ["me_rgb_to_hsv"] };
        yield return new ShaderNodeType("color.hsv-to-rgb", "HSV To RGB", "The colour of a hue (in turns), saturation and value.", [P("in", F3)], [O(F3)], (e, _) => $"me_hsv_to_rgb({e.In("in")})") { Helpers = ["me_hsv_to_rgb"] };
        yield return new ShaderNodeType("color.srgb-to-linear", "sRGB To Linear", "A colour as stored in sRGB images, in linear light.", [rgb], [O(F3)], (e, _) => $"me_srgb_to_linear({e.In("in")})") { Helpers = ["me_srgb_to_linear"] };
        yield return new ShaderNodeType("color.linear-to-srgb", "Linear To sRGB", "A colour in linear light, as sRGB images store it.", [rgb], [O(F3)], (e, _) => $"me_linear_to_srgb({e.In("in")})") { Helpers = ["me_linear_to_srgb"] };
        yield return new ShaderNodeType("color.luminance", "Luminance", "How bright a colour looks (Rec. 709 weights).", [rgb], [O(F)], (e, _) => $"dot({e.In("in")}, float3(0.2126729, 0.7151522, 0.072175))");
        yield return new ShaderNodeType("color.hue", "Hue", "The colour with its hue turned by offset (in turns: 0.5 is the opposite hue).", [rgb, P("offset", F)], [O(F3)],
            (e, _) => $"me_hue({e.In("in")}, {e.In("offset")})") { Helpers = ["me_rgb_to_hsv", "me_hsv_to_rgb", "me_hue"] };
        yield return new ShaderNodeType("color.saturation", "Saturation", "The colour with its saturation scaled (0 grey, 1 unchanged).", [rgb, P("saturation", F, "", 1)], [O(F3)],
            (e, _) => $"me_saturation({e.In("in")}, {e.In("saturation")})") { Helpers = ["me_saturation"] };
        yield return new ShaderNodeType("color.contrast", "Contrast", "The colour's contrast around mid grey scaled (1 unchanged).", [rgb, P("contrast", F, "", 1)], [O(F3)],
            (e, _) => $"(({e.In("in")} - 0.5) * {e.In("contrast")} + 0.5)");
        yield return new ShaderNodeType("color.white-balance", "White Balance", "The colour as if lit warmer or cooler (temperature) and greener or more magenta (tint), each from -1 to 1.",
            [rgb, P("temperature", F), P("tint", F)], [O(F3)], (e, _) => $"me_white_balance({e.In("in")}, {e.In("temperature")}, {e.In("tint")})") { Helpers = ["me_white_balance"] };
        yield return new ShaderNodeType("color.invert", "Invert Colors", "The colour's inverse with its alpha kept, for a premultiplied colour (alpha - rgb; 1 - rgb where it is opaque).", [P("in", F4)], [O(F4)],
            (e, _) => $"me_invert({e.In("in")})") { Helpers = ["me_invert"] };
        yield return new ShaderNodeType("color.replace", "Replace Color", "Colours within range of from become to, blending over fuzziness.",
            [rgb, P("from", F3), P("to", F3), P("range", F), P("fuzziness", F)], [O(F3)],
            (e, _) => $"lerp({e.In("to")}, {e.In("in")}, saturate((distance({e.In("from")}, {e.In("in")}) - {e.In("range")}) / max({e.In("fuzziness")}, 1e-5)))");
        yield return new ShaderNodeType("color.channel-mixer", "Channel Mixer", "Each output channel as a weighted sum of the input's red, green and blue.",
            [rgb, P("red", F3, "", 1, 0, 0), P("green", F3, "", 0, 1, 0), P("blue", F3, "", 0, 0, 1)], [O(F3)],
            (e, _) => $"float3(dot({e.In("in")}, {e.In("red")}), dot({e.In("in")}, {e.In("green")}), dot({e.In("in")}, {e.In("blue")}))");
        yield return new ShaderNodeType("color.premultiply", "Premultiply", "A straight colour premultiplied by its alpha, as the renderer draws colours.", [P("in", F4)], [O(F4)],
            (e, _) => $"float4({e.In("in")}.rgb * {e.In("in")}.a, {e.In("in")}.a)");
        yield return new ShaderNodeType("color.unpremultiply", "Unpremultiply", "A premultiplied colour as a straight one (black where alpha is 0).", [P("in", F4)], [O(F4)],
            (e, _) => $"me_unpremultiply({e.In("in")})") { Helpers = ["me_unpremultiply"] };
        yield return new ShaderNodeType("color.blend", "Blend", "blend over base with a blend mode, mixed in by opacity (straight colours).",
            [P("base", D), P("blend", D), P("opacity", F, "", 1)], [O(D)], EmitBlend)
        { Properties = [Choice("mode", "How the colours combine.", BlendModes)] };
        yield return new ShaderNodeType("color.gradient", "Gradient", "The colour of a gradient at t (0 to 1), from 2 to 8 keys \"position:#rrggbbaa\" (straight colours, positions ascending).",
            [P("t", F)], [O(F4)], EmitGradient)
        {
            Properties = [new("keys", "0:#000000ff 1:#ffffffff", [], "Space-separated keys, each position:#rrggbb or position:#rrggbbaa."), Choice("interpolation", "Between keys: blend, or hold each key until the next.", "linear", "fixed")],
            CheckProperties = static node => GradientKeys(node.Properties.GetValueOrDefault("keys") ?? "0:#000000ff 1:#ffffffff").Error is { } error ? ("keys", error) : null,
        };
        yield return new ShaderNodeType("color.dither", "Dither", "in minus a 4 x 4 ordered-dither threshold at a pixel: compare the result with 0 for dithered transparency.",
            [P("in", F), P("pixel", F2, "Connect input.screen-position.")], [O(F)], (e, _) => $"me_dither({e.In("in")}, {e.In("pixel")})") { Helpers = ["me_dither"] };
    }

    /// <summary>The modes of <c>color.blend</c>.</summary>
    internal static readonly string[] BlendModes =
        ["overwrite", "multiply", "screen", "overlay", "darken", "lighten", "add", "subtract", "difference", "exclusion", "divide",
         "burn", "dodge", "linear-burn", "linear-dodge", "linear-light", "hard-light", "soft-light", "vivid-light", "pin-light", "hard-mix", "negation"];

    private static string EmitBlend(NodeEmit e, string output)
    {
        string a = e.Temp(e.T, e.In("base")), b = e.Temp(e.T, e.In("blend"));
        string t = e.T.Name();
        string result = e.Prop("mode") switch
        {
            "multiply" => $"{a} * {b}",
            "screen" => $"1.0 - (1.0 - {b}) * (1.0 - {a})",
            "overlay" => $"lerp(2.0 * {a} * {b}, 1.0 - 2.0 * (1.0 - {a}) * (1.0 - {b}), step(({t})0.5, {a}))",
            "darken" => $"min({a}, {b})",
            "lighten" => $"max({a}, {b})",
            "add" or "linear-dodge" => $"{a} + {b}",
            "subtract" => $"{a} - {b}",
            "difference" => $"abs({b} - {a})",
            "exclusion" => $"{b} + {a} - 2.0 * {b} * {a}",
            "divide" => $"{a} / ({b} + 1e-6)",
            "burn" => $"1.0 - (1.0 - {b}) / max({a}, 1e-6)",
            "dodge" => $"{a} / max(1.0 - {b}, 1e-6)",
            "linear-burn" => $"{a} + {b} - 1.0",
            "linear-light" => $"lerp(max({a} + 2.0 * {b} - 1.0, 0.0), min({a} + 2.0 * ({b} - 0.5), 1.0), step(({t})0.5, {b}))",
            "hard-light" => $"lerp(2.0 * {a} * {b}, 1.0 - 2.0 * (1.0 - {a}) * (1.0 - {b}), step(({t})0.5, {b}))",
            "soft-light" => $"lerp(2.0 * {a} * {b} + {a} * {a} * (1.0 - 2.0 * {b}), sqrt(max({a}, 0.0)) * (2.0 * {b} - 1.0) + 2.0 * {a} * (1.0 - {b}), step(({t})0.5, {b}))",
            "vivid-light" => $"lerp(1.0 - (1.0 - {b}) / max(2.0 * {a}, 1e-6), {b} / max(2.0 * (1.0 - {a}), 1e-6), step(({t})0.5, {a}))",
            "pin-light" => $"lerp(min(2.0 * {a}, {b}), max(2.0 * ({a} - 0.5), {b}), step(({t})0.5, {b}))",
            "hard-mix" => $"step(1.0 - {a}, {b})",
            "negation" => $"1.0 - abs(1.0 - {b} - {a})",
            _ => b,
        };
        return $"lerp({a}, ({t})({result}), {e.In("opacity")})";
    }

    /// <summary>The keys of a <c>color.gradient</c> node's property, or an error.</summary>
    internal static (List<(float Position, float[] Color)>? Keys, string? Error) GradientKeys(string? text)
    {
        var keys = new List<(float, float[])>();
        foreach (string key in (text ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            int colon = key.IndexOf(':');
            if (colon < 0 || !float.TryParse(key[..colon], NumberStyles.Float, CultureInfo.InvariantCulture, out float position) || !float.IsFinite(position))
                return (null, $"'{key}' is not position:#rrggbb or position:#rrggbbaa.");
            string hex = key[(colon + 1)..];
            if (!hex.StartsWith('#') || hex.Length is not (7 or 9) || !uint.TryParse(hex[1..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint value))
                return (null, $"'{key}': the colour is not #rrggbb or #rrggbbaa.");
            if (hex.Length == 7) value = value << 8 | 0xff;
            keys.Add((position, [(value >> 24) / 255f, (value >> 16 & 0xff) / 255f, (value >> 8 & 0xff) / 255f, (value & 0xff) / 255f]));
        }
        if (keys.Count is < 2 or > 8) return (null, $"a gradient has 2 to 8 keys, not {keys.Count}.");
        for (int i = 1; i < keys.Count; i++)
            if (keys[i].Item1 < keys[i - 1].Item1) return (null, "the keys' positions must not decrease.");
        return (keys, null);
    }

    private static string EmitGradient(NodeEmit e, string output)
    {
        var keys = GradientKeys(e.Prop("keys")).Keys!;
        string t = e.Temp(F, e.In("t"));
        bool hold = e.Prop("interpolation") == "fixed";
        string Color(float[] c) => $"float4({string.Join(", ", c.Select(Literal))})";
        string value = Color(keys[0].Color);
        for (int i = 1; i < keys.Count; i++)
        {
            var (p0, p1) = (keys[i - 1].Position, keys[i].Position);
            string amount = hold ? $"step({Literal(p1)}, {t})" : p1 > p0 ? $"saturate(({t} - {Literal(p0)}) / {Literal(p1 - p0)})" : $"step({Literal(p1)}, {t})";
            value = $"lerp({value}, {Color(keys[i].Color)}, {amount})";
        }
        return value;
    }

    private static IEnumerable<ShaderNodeType> NoiseNodes()
    {
        var uv = P("uv", F2, "Where to read the noise; connect input.uv.");
        yield return new ShaderNodeType("noise.random", "Random", "A pseudo-random number in [0, 1) for each seed: the same seed always gives the same number.", [P("seed", F2)], [O(F)],
            (e, _) => $"me_hash21({e.In("seed")})") { Helpers = ["me_hash"] };
        yield return new ShaderNodeType("noise.random-range", "Random Range", "A pseudo-random number between min and max for each seed.", [P("seed", F2), P("min", F), P("max", F, "", 1)], [O(F)],
            (e, _) => $"lerp({e.In("min")}, {e.In("max")}, me_hash21({e.In("seed")}))") { Helpers = ["me_hash"] };
        yield return new ShaderNodeType("noise.value", "Simple Noise", "Value noise in [0, 1]: random values at whole coordinates of uv * scale, smoothly blended.", [uv, P("scale", F, "", 10)], [O(F)],
            (e, _) => $"me_value_noise({e.In("uv")} * {e.In("scale")})") { Helpers = ["me_hash", "me_value_noise"] };
        yield return new ShaderNodeType("noise.gradient", "Gradient Noise", "Gradient (Perlin) noise in [0, 1] of uv * scale.", [uv, P("scale", F, "", 10)], [O(F)],
            (e, _) => $"me_gradient_noise({e.In("uv")} * {e.In("scale")})") { Helpers = ["me_hash", "me_gradient_noise"] };
        yield return new ShaderNodeType("noise.fractal", "Fractal Noise", "Octaves of gradient noise added (fractal Brownian motion), in [0, 1]: each octave lacunarity times finer and gain times weaker.",
            [uv, P("scale", F, "", 4), P("lacunarity", F, "", 2), P("gain", F, "", 0.5f)], [O(F)],
            (e, _) => $"me_fractal_noise({e.In("uv")} * {e.In("scale")}, {e.In("lacunarity")}, {e.In("gain")}, {e.Prop("octaves")})")
        { Helpers = ["me_hash", "me_gradient_noise", "me_fractal_noise"], Properties = [Choice("octaves", "How many octaves.", "4", "1", "2", "3", "5", "6", "7", "8")] };
        yield return new ShaderNodeType("noise.voronoi", "Voronoi", "Cells around random points: out is the distance to the nearest point, cells a random value per cell.",
            [uv, P("angle-offset", F, "Moves the points: animate it for drifting cells.", 2), P("density", F, "", 5)], [O(F), O(F, "cells")],
            (e, o) =>
            {
                string v = e.Temp(F2, $"me_voronoi({e.In("uv")}, {e.In("angle-offset")}, {e.In("density")})");
                return o == "cells" ? $"{v}.y" : $"{v}.x";
            })
        { Helpers = ["me_hash", "me_voronoi"] };
    }

    private static IEnumerable<ShaderNodeType> ShapeNodes()
    {
        var uv = P("uv", F2, "Connect input.uv; the shape fills [0, 1] by default.");
        yield return new ShaderNodeType("shape.ellipse", "Ellipse", "1 inside an ellipse centred at (0.5, 0.5) of width and height, 0 outside, antialiased.", [uv, P("width", F, "", 0.5f), P("height", F, "", 0.5f)], [O(F)],
            (e, _) => $"me_ellipse({e.In("uv")}, {e.In("width")}, {e.In("height")})") { Helpers = ["me_ellipse"], FragmentOnly = true };
        yield return new ShaderNodeType("shape.rectangle", "Rectangle", "1 inside a centred rectangle of width and height, 0 outside, antialiased.", [uv, P("width", F, "", 0.5f), P("height", F, "", 0.5f)], [O(F)],
            (e, _) => $"me_rectangle({e.In("uv")}, {e.In("width")}, {e.In("height")})") { Helpers = ["me_rectangle"], FragmentOnly = true };
        yield return new ShaderNodeType("shape.rounded-rectangle", "Rounded Rectangle", "1 inside a centred rectangle with rounded corners of radius, 0 outside, antialiased.",
            [uv, P("width", F, "", 0.5f), P("height", F, "", 0.5f), P("radius", F, "", 0.1f)], [O(F)],
            (e, _) => $"me_rounded_rectangle({e.In("uv")}, {e.In("width")}, {e.In("height")}, {e.In("radius")})") { Helpers = ["me_rounded_rectangle"], FragmentOnly = true };
        yield return new ShaderNodeType("shape.polygon", "Polygon", "1 inside a centred regular polygon of sides sides, 0 outside, antialiased.",
            [uv, P("sides", F, "", 6), P("width", F, "", 0.5f), P("height", F, "", 0.5f)], [O(F)],
            (e, _) => $"me_polygon({e.In("uv")}, {e.In("sides")}, {e.In("width")}, {e.In("height")})") { Helpers = ["me_polygon"], FragmentOnly = true };
        yield return new ShaderNodeType("shape.checkerboard", "Checkerboard", "Squares of color-a and color-b, frequency squares across and down.",
            [uv, P("color-a", F3, "", 0.2f, 0.2f, 0.2f), P("color-b", F3, "", 0.7f, 0.7f, 0.7f), P("frequency", F2, "", 8, 8)], [O(F3)],
            (e, _) => $"lerp({e.In("color-a")}, {e.In("color-b")}, me_checker({e.In("uv")} * {e.In("frequency")}))") { Helpers = ["me_checker"] };
    }

    private static IEnumerable<ShaderNodeType> FunctionNodes()
    {
        yield return new ShaderNodeType("function.call", "Function", "Runs one of the graph's functions: its inputs and outputs are the function's.", [], [], null)
        {
            Properties = [new("function", "", [], "The function's name.")],
            Ports = static (node, scope, report) =>
            {
                string name = node.Properties.GetValueOrDefault("function") ?? "";
                var function = scope.Graph.Functions.Find(f => f.Name == name);
                if (function is null)
                {
                    report(ShaderGraphCodes.MissingFunction, name.Length == 0 ? "a function node needs the property 'function'." : $"the graph has no function '{name}' ({string.Join(", ", scope.Graph.Functions.Select(f => f.Name).DefaultIfEmpty("none"))}).", "function");
                    return null;
                }
                return ([.. function.Inputs.Select(p => P(p.Name, p.Type))], [.. function.Outputs.Select(p => O(p.Type, p.Name))]);
            },
        };
        yield return new ShaderNodeType("function.input", "Function Input", "Inside a function: the value of one of its inputs.", [], [O(D)], null)
        {
            Properties = [new("name", "", [], "The function input it reads.")],
            Ports = static (node, scope, report) =>
            {
                if (scope.Function is null)
                {
                    report(ShaderGraphCodes.UnsupportedNode, "function.input reads a function's input; it can only be used inside a function.", null);
                    return null;
                }
                string name = node.Properties.GetValueOrDefault("name") ?? "";
                var input = scope.Function.Inputs.Find(p => p.Name == name);
                if (input is null)
                {
                    report(ShaderGraphCodes.MissingFunction, $"the function '{scope.Function.Name}' has no input '{name}' ({string.Join(", ", scope.Function.Inputs.Select(p => p.Name).DefaultIfEmpty("none"))}).", "name");
                    return null;
                }
                return ([], [O(input.Type)]);
            },
        };
    }
}

namespace MicroEngine.Shaders;

/// <summary>
/// The node catalog as C# methods over the builder's values (<see cref="ShaderGraphBuilder"/>): each call adds one node
/// of <see cref="ShaderNodes"/> and returns its output. Methods over vectors take a float, float2, float3 or float4;
/// where a parameter is a <see cref="ShaderFloat"/>, it applies to every component.
/// </summary>
public static class ShaderMath
{
    /// <summary>pi.</summary>
    public const float Pi = MathF.PI;
    /// <summary>tau (2 pi): a full turn in radians.</summary>
    public const float Tau = MathF.Tau;

    // Math.
    /// <summary>The value without its sign.</summary>
    public static T Abs<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.absolute", x);
    /// <summary>-1, 0 or 1.</summary>
    public static T Sign<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.sign", x);
    /// <summary>The largest whole number not above x.</summary>
    public static T Floor<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.floor", x);
    /// <summary>The smallest whole number not below x.</summary>
    public static T Ceiling<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.ceiling", x);
    /// <summary>The nearest whole number.</summary>
    public static T Round<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.round", x);
    /// <summary>The whole part, towards zero.</summary>
    public static T Truncate<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.truncate", x);
    /// <summary>x - floor(x).</summary>
    public static T Fraction<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.fraction", x);
    /// <summary>x clamped to [0, 1].</summary>
    public static T Saturate<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.saturate", x);
    /// <summary>The square root.</summary>
    public static T Sqrt<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.square-root", x);
    /// <summary>1 / sqrt(x).</summary>
    public static T ReciprocalSqrt<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.reciprocal-square-root", x);
    /// <summary>1 / x.</summary>
    public static T Reciprocal<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.reciprocal", x);
    /// <summary>1 - x.</summary>
    public static T OneMinus<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.one-minus", x);
    /// <summary>x * x.</summary>
    public static T Square<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.square", x);
    /// <summary>e raised to x.</summary>
    public static T Exp<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.exp", x);
    /// <summary>2 raised to x.</summary>
    public static T Exp2<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.exp2", x);
    /// <summary>The natural logarithm.</summary>
    public static T Log<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.log", x);
    /// <summary>The base-2 logarithm.</summary>
    public static T Log2<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.log2", x);
    /// <summary>The base-10 logarithm.</summary>
    public static T Log10<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.log10", x);
    /// <summary>The sine of an angle in radians.</summary>
    public static T Sin<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.sine", x);
    /// <summary>The cosine of an angle in radians.</summary>
    public static T Cos<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.cosine", x);
    /// <summary>The tangent of an angle in radians.</summary>
    public static T Tan<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.tangent", x);
    /// <summary>The angle whose sine is x.</summary>
    public static T Asin<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.arcsine", x);
    /// <summary>The angle whose cosine is x.</summary>
    public static T Acos<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.arccosine", x);
    /// <summary>The angle whose tangent is x.</summary>
    public static T Atan<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.arctangent", x);
    /// <summary>The angle of the point (x, y) in radians, from -pi to pi.</summary>
    public static T Atan2<T>(T y, T x) where T : struct, IShaderVector<T> => ShaderOps.Binary<T>("math.atan2", y, x);
    /// <summary>sinh(x).</summary>
    public static T Sinh<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.hyperbolic-sine", x);
    /// <summary>cosh(x).</summary>
    public static T Cosh<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.hyperbolic-cosine", x);
    /// <summary>tanh(x).</summary>
    public static T Tanh<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.hyperbolic-tangent", x);
    /// <summary>Degrees to radians.</summary>
    public static T Radians<T>(T degrees) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.degrees-to-radians", degrees);
    /// <summary>Radians to degrees.</summary>
    public static T Degrees<T>(T radians) where T : struct, IShaderVector<T> => ShaderOps.Unary("math.radians-to-degrees", radians);
    /// <summary>x raised to y (x must not be negative).</summary>
    public static T Pow<T>(T x, T y) where T : struct, IShaderVector<T> => ShaderOps.Binary<T>("math.power", x, y);
    /// <summary>x raised to y in every component.</summary>
    public static T Pow<T>(T x, ShaderFloat y) where T : struct, IShaderVector<T> => ShaderOps.Binary<T>("math.power", x, y);
    /// <summary>The smaller of a and b.</summary>
    public static T Min<T>(T a, T b) where T : struct, IShaderVector<T> => ShaderOps.Binary<T>("math.minimum", a, b);
    /// <summary>The larger of a and b.</summary>
    public static T Max<T>(T a, T b) where T : struct, IShaderVector<T> => ShaderOps.Binary<T>("math.maximum", a, b);
    /// <summary>x kept between min and max.</summary>
    public static T Clamp<T>(T x, T min, T max) where T : struct, IShaderVector<T> => ShaderOps.Node<T>("math.clamp", ("in", x), ("min", min), ("max", max));
    /// <summary>x kept between min and max in every component.</summary>
    public static T Clamp<T>(T x, ShaderFloat min, ShaderFloat max) where T : struct, IShaderVector<T> => ShaderOps.Node<T>("math.clamp", ("in", x), ("min", min), ("max", max));
    /// <summary>1 where x is at least edge, else 0.</summary>
    public static T Step<T>(T edge, T x) where T : struct, IShaderVector<T> => ShaderOps.Node<T>("math.step", ("edge", edge), ("in", x));
    /// <summary>1 where x is at least edge, else 0, in every component.</summary>
    public static T Step<T>(ShaderFloat edge, T x) where T : struct, IShaderVector<T> => ShaderOps.Node<T>("math.step", ("edge", edge), ("in", x));
    /// <summary>0 below edge0, 1 above edge1, a smooth curve between.</summary>
    public static T Smoothstep<T>(T edge0, T edge1, T x) where T : struct, IShaderVector<T> => ShaderOps.Node<T>("math.smoothstep", ("edge0", edge0), ("edge1", edge1), ("in", x));
    /// <summary>0 below edge0, 1 above edge1, a smooth curve between, in every component.</summary>
    public static T Smoothstep<T>(ShaderFloat edge0, ShaderFloat edge1, T x) where T : struct, IShaderVector<T> => ShaderOps.Node<T>("math.smoothstep", ("edge0", edge0), ("edge1", edge1), ("in", x));
    /// <summary>a + (b - a) * t: a at t = 0, b at t = 1.</summary>
    public static T Lerp<T>(T a, T b, T t) where T : struct, IShaderVector<T> => ShaderOps.Node<T>("math.lerp", ("a", a), ("b", b), ("t", t));
    /// <summary>a + (b - a) * t with one t for every component.</summary>
    public static T Lerp<T>(T a, T b, ShaderFloat t) where T : struct, IShaderVector<T> => ShaderOps.Node<T>("math.lerp", ("a", a), ("b", b), ("t", t));
    /// <summary>Where value lies between a and b: 0 at a, 1 at b.</summary>
    public static T InverseLerp<T>(T a, T b, T value) where T : struct, IShaderVector<T> => ShaderOps.Node<T>("math.inverse-lerp", ("a", a), ("b", b), ("value", value));
    /// <summary>x moved from the range [inMin, inMax] to [outMin, outMax].</summary>
    public static T Remap<T>(T x, T inMin, T inMax, T outMin, T outMax) where T : struct, IShaderVector<T> =>
        ShaderOps.Node<T>("math.remap", ("in", x), ("in-min", inMin), ("in-max", inMax), ("out-min", outMin), ("out-max", outMax));
    /// <summary>x rounded down to steps levels per unit.</summary>
    public static T Posterize<T>(T x, ShaderFloat steps) where T : struct, IShaderVector<T> => ShaderOps.Node<T>("math.posterize", ("in", x), ("steps", steps));
    /// <summary>a * b + c.</summary>
    public static T MultiplyAdd<T>(T a, T b, T c) where T : struct, IShaderVector<T> => ShaderOps.Node<T>("math.multiply-add", ("a", a), ("b", b), ("c", c));

    // Vectors.
    /// <summary>The vector's length.</summary>
    public static ShaderFloat Length<T>(T v) where T : struct, IShaderVector<T> => ShaderOps.Node<ShaderFloat>("vector.length", ("in", v));
    /// <summary>The distance between two points.</summary>
    public static ShaderFloat Distance<T>(T a, T b) where T : struct, IShaderVector<T> => ShaderOps.Node<ShaderFloat>("vector.distance", ("a", a), ("b", b));
    /// <summary>a . b.</summary>
    public static ShaderFloat Dot<T>(T a, T b) where T : struct, IShaderVector<T> => ShaderOps.Node<ShaderFloat>("vector.dot", ("a", a), ("b", b));
    /// <summary>a x b.</summary>
    public static ShaderFloat3 Cross(ShaderFloat3 a, ShaderFloat3 b) => ShaderOps.Node<ShaderFloat3>("vector.cross", ("a", a), ("b", b));
    /// <summary>The vector scaled to length 1.</summary>
    public static T Normalize<T>(T v) where T : struct, IShaderVector<T> => ShaderOps.Unary("vector.normalize", v);
    /// <summary>v reflected about a surface whose normal is normal (of length 1).</summary>
    public static T Reflect<T>(T v, T normal) where T : struct, IShaderVector<T> => ShaderOps.Node<T>("vector.reflect", ("in", v), ("normal", normal));
    /// <summary>v bent through a surface whose normal is normal, by the ratio of refraction indices eta.</summary>
    public static T Refract<T>(T v, T normal, ShaderFloat eta) where T : struct, IShaderVector<T> => ShaderOps.Node<T>("vector.refract", ("in", v), ("normal", normal), ("eta", eta));
    /// <summary>The part of a along b.</summary>
    public static T Project<T>(T a, T b) where T : struct, IShaderVector<T> => ShaderOps.Binary<T>("vector.project", a, b);
    /// <summary>The part of a across b.</summary>
    public static T Reject<T>(T a, T b) where T : struct, IShaderVector<T> => ShaderOps.Binary<T>("vector.reject", a, b);
    /// <summary>A float2 from two floats.</summary>
    public static ShaderFloat2 Float2(ShaderFloat x, ShaderFloat y) => ShaderOps.Node<ShaderFloat2>("vector.float2", ("x", x), ("y", y));
    /// <summary>A float3 from three floats.</summary>
    public static ShaderFloat3 Float3(ShaderFloat x, ShaderFloat y, ShaderFloat z) => ShaderOps.Node<ShaderFloat3>("vector.float3", ("x", x), ("y", y), ("z", z));
    /// <summary>A float3 from a float2 and a float.</summary>
    public static ShaderFloat3 Float3(ShaderFloat2 xy, ShaderFloat z) => ShaderOps.Binary<ShaderFloat3>("vector.append", xy, z);
    /// <summary>A float4 from four floats.</summary>
    public static ShaderFloat4 Float4(ShaderFloat x, ShaderFloat y, ShaderFloat z, ShaderFloat w) =>
        ShaderOps.Node<ShaderFloat4>("vector.float4", ("x", x), ("y", y), ("z", z), ("w", w));
    /// <summary>A float4 from a float3 and a float: a colour and its alpha.</summary>
    public static ShaderFloat4 Float4(ShaderFloat3 xyz, ShaderFloat w) => ShaderOps.Binary<ShaderFloat4>("vector.append", xyz, w);
    /// <summary>A float4 from two float2.</summary>
    public static ShaderFloat4 Float4(ShaderFloat2 xy, ShaderFloat2 zw) => ShaderOps.Binary<ShaderFloat4>("vector.append", xy, zw);
    /// <summary>Components of <paramref name="v"/> picked and reordered by <paramref name="mask"/> (1 to 4 of x, y, z, w or r, g, b, a).</summary>
    /// <typeparam name="T">The result: its size is the mask's length.</typeparam>
    public static T Swizzle<T>(IShaderValue v, string mask) where T : struct, IShaderValue<T> => ShaderOps.Swizzle<T>(v, mask);

    // Matrices.
    /// <summary>A 2 x 2 matrix from its rows.</summary>
    public static ShaderFloat2x2 Float2x2(ShaderFloat2 row0, ShaderFloat2 row1) => ShaderOps.Node<ShaderFloat2x2>("matrix.float2x2", ("row0", row0), ("row1", row1));
    /// <summary>A 3 x 3 matrix from its rows (a colour matrix).</summary>
    public static ShaderFloat3x3 Float3x3(ShaderFloat3 row0, ShaderFloat3 row1, ShaderFloat3 row2) =>
        ShaderOps.Node<ShaderFloat3x3>("matrix.float3x3", ("row0", row0), ("row1", row1), ("row2", row2));
    /// <summary>A 4 x 4 matrix from its rows.</summary>
    public static ShaderFloat4x4 Float4x4(ShaderFloat4 row0, ShaderFloat4 row1, ShaderFloat4 row2, ShaderFloat4 row3) =>
        ShaderOps.Node<ShaderFloat4x4>("matrix.float4x4", ("row0", row0), ("row1", row1), ("row2", row2), ("row3", row3));
    /// <summary>The matrix with rows and columns swapped.</summary>
    public static T Transpose<T>(T m) where T : struct, IShaderValue<T> => ShaderOps.Node<T>("matrix.transpose", ("in", m));
    /// <summary>The matrix's determinant.</summary>
    public static ShaderFloat Determinant(IShaderValue m) => ShaderOps.Node<ShaderFloat>("matrix.determinant", ("in", m));

    // Logic.
    /// <summary><paramref name="whenTrue"/> where <paramref name="predicate"/> holds, else <paramref name="whenFalse"/>.</summary>
    public static T Select<T>(ShaderBool predicate, T whenTrue, T whenFalse) where T : struct, IShaderValue<T> =>
        ShaderOps.Node<T>("logic.branch", ("predicate", predicate), ("true", whenTrue), ("false", whenFalse));
    /// <summary>Not both a and b.</summary>
    public static ShaderBool Nand(ShaderBool a, ShaderBool b) => ShaderOps.Node<ShaderBool>("logic.nand", ("a", a), ("b", b));
    /// <summary>Whether every component of v is not zero.</summary>
    public static ShaderBool All<T>(T v) where T : struct, IShaderVector<T> => ShaderOps.Node<ShaderBool>("logic.all", ("in", v));
    /// <summary>Whether a component of v is not zero.</summary>
    public static ShaderBool Any<T>(T v) where T : struct, IShaderVector<T> => ShaderOps.Node<ShaderBool>("logic.any", ("in", v));
    /// <summary>Whether x is not a number.</summary>
    public static ShaderBool IsNaN(ShaderFloat x) => ShaderOps.Node<ShaderBool>("logic.is-nan", ("in", x));
    /// <summary>Whether x is infinite.</summary>
    public static ShaderBool IsInfinite(ShaderFloat x) => ShaderOps.Node<ShaderBool>("logic.is-infinite", ("in", x));

    // Derivatives.
    /// <summary>How x changes from this pixel to the next one across.</summary>
    public static T Ddx<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("derivative.ddx", x);
    /// <summary>How x changes from this pixel to the next one down.</summary>
    public static T Ddy<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("derivative.ddy", x);
    /// <summary>abs(ddx(x)) + abs(ddy(x)): how fast x changes around the pixel.</summary>
    public static T Fwidth<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("derivative.fwidth", x);
    /// <summary>How x changes across, one value per 2×2 block of pixels. Not in web browsers (<see cref="ShaderTargets.Browser"/>).</summary>
    public static T DdxCoarse<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("derivative.ddx-coarse", x);
    /// <summary>How x changes down, one value per 2×2 block of pixels. Not in web browsers (<see cref="ShaderTargets.Browser"/>).</summary>
    public static T DdyCoarse<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("derivative.ddy-coarse", x);
    /// <summary>How x changes across, from this pixel's own neighbour. Not in web browsers (<see cref="ShaderTargets.Browser"/>).</summary>
    public static T DdxFine<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("derivative.ddx-fine", x);
    /// <summary>How x changes down, from this pixel's own neighbour. Not in web browsers (<see cref="ShaderTargets.Browser"/>).</summary>
    public static T DdyFine<T>(T x) where T : struct, IShaderVector<T> => ShaderOps.Unary("derivative.ddy-fine", x);

    // Texture coordinates.
    /// <summary>uv * tiling + offset: repeats and moves a texture.</summary>
    public static ShaderFloat2 TilingOffset(ShaderFloat2 uv, ShaderFloat2 tiling, ShaderFloat2 offset) =>
        ShaderOps.Node<ShaderFloat2>("uv.tiling-offset", ("uv", uv), ("tiling", tiling), ("offset", offset));
    /// <summary>uv turned about center by angle, in radians.</summary>
    public static ShaderFloat2 Rotate(ShaderFloat2 uv, ShaderFloat2 center, ShaderFloat angle) =>
        ShaderOps.Node<ShaderFloat2>("uv.rotate", ("uv", uv), ("center", center), ("angle", angle));
    /// <summary>A whirl around center, stronger with distance.</summary>
    public static ShaderFloat2 Twirl(ShaderFloat2 uv, ShaderFloat2 center, ShaderFloat strength, ShaderFloat2 offset = default) =>
        ShaderOps.Node<ShaderFloat2>("uv.twirl", ("uv", uv), ("center", center), ("strength", strength), ("offset", offset));
    /// <summary>A fisheye bulge around center.</summary>
    public static ShaderFloat2 Spherize(ShaderFloat2 uv, ShaderFloat2 center, ShaderFloat2 strength, ShaderFloat2 offset = default) =>
        ShaderOps.Node<ShaderFloat2>("uv.spherize", ("uv", uv), ("center", center), ("strength", strength), ("offset", offset));
    /// <summary>A swirl that grows with the square of the distance from center.</summary>
    public static ShaderFloat2 RadialShear(ShaderFloat2 uv, ShaderFloat2 center, ShaderFloat2 strength, ShaderFloat2 offset = default) =>
        ShaderOps.Node<ShaderFloat2>("uv.radial-shear", ("uv", uv), ("center", center), ("strength", strength), ("offset", offset));
    /// <summary>(distance from center x 2 x radialScale, angle in turns x lengthScale).</summary>
    public static ShaderFloat2 Polar(ShaderFloat2 uv, ShaderFloat2 center, ShaderFloat radialScale, ShaderFloat lengthScale) =>
        ShaderOps.Node<ShaderFloat2>("uv.polar", ("uv", uv), ("center", center), ("radial-scale", radialScale), ("length-scale", lengthScale));
    /// <summary>uv inside cell tile of a sheet of columns x rows cells, left to right and top to bottom.</summary>
    public static ShaderFloat2 Flipbook(ShaderFloat2 uv, ShaderFloat columns, ShaderFloat rows, ShaderFloat tile) =>
        ShaderOps.Node<ShaderFloat2>("uv.flipbook", ("uv", uv), ("columns", columns), ("rows", rows), ("tile", tile));
    /// <summary>uv snapped to the centres of a grid of resolution cells.</summary>
    public static ShaderFloat2 Pixelate(ShaderFloat2 uv, ShaderFloat2 resolution) => ShaderOps.Node<ShaderFloat2>("uv.pixelate", ("uv", uv), ("resolution", resolution));

    // Colour.
    /// <summary>Hue (in turns), saturation and value of a straight colour.</summary>
    public static ShaderFloat3 RgbToHsv(ShaderFloat3 rgb) => ShaderOps.Node<ShaderFloat3>("color.rgb-to-hsv", ("in", rgb));
    /// <summary>The colour of a hue (in turns), saturation and value.</summary>
    public static ShaderFloat3 HsvToRgb(ShaderFloat3 hsv) => ShaderOps.Node<ShaderFloat3>("color.hsv-to-rgb", ("in", hsv));
    /// <summary>A colour as stored in sRGB images, in linear light.</summary>
    public static ShaderFloat3 SrgbToLinear(ShaderFloat3 rgb) => ShaderOps.Node<ShaderFloat3>("color.srgb-to-linear", ("in", rgb));
    /// <summary>A colour in linear light, as sRGB images store it.</summary>
    public static ShaderFloat3 LinearToSrgb(ShaderFloat3 rgb) => ShaderOps.Node<ShaderFloat3>("color.linear-to-srgb", ("in", rgb));
    /// <summary>How bright a colour looks (Rec. 709 weights).</summary>
    public static ShaderFloat Luminance(ShaderFloat3 rgb) => ShaderOps.Node<ShaderFloat>("color.luminance", ("in", rgb));
    /// <summary>The colour with its hue turned by offset, in turns.</summary>
    public static ShaderFloat3 Hue(ShaderFloat3 rgb, ShaderFloat offset) => ShaderOps.Node<ShaderFloat3>("color.hue", ("in", rgb), ("offset", offset));
    /// <summary>The colour with its saturation scaled (0 grey, 1 unchanged).</summary>
    public static ShaderFloat3 Saturation(ShaderFloat3 rgb, ShaderFloat saturation) => ShaderOps.Node<ShaderFloat3>("color.saturation", ("in", rgb), ("saturation", saturation));
    /// <summary>The colour's contrast around mid grey scaled (1 unchanged).</summary>
    public static ShaderFloat3 Contrast(ShaderFloat3 rgb, ShaderFloat contrast) => ShaderOps.Node<ShaderFloat3>("color.contrast", ("in", rgb), ("contrast", contrast));
    /// <summary>The colour as if lit warmer or cooler (temperature) and greener or more magenta (tint), each from -1 to 1.</summary>
    public static ShaderFloat3 WhiteBalance(ShaderFloat3 rgb, ShaderFloat temperature, ShaderFloat tint) =>
        ShaderOps.Node<ShaderFloat3>("color.white-balance", ("in", rgb), ("temperature", temperature), ("tint", tint));
    /// <summary>A premultiplied colour's inverse with its alpha kept.</summary>
    public static ShaderFloat4 Invert(ShaderFloat4 color) => ShaderOps.Node<ShaderFloat4>("color.invert", ("in", color));
    /// <summary>Colours within range of from become to, blending over fuzziness.</summary>
    public static ShaderFloat3 ReplaceColor(ShaderFloat3 rgb, ShaderFloat3 from, ShaderFloat3 to, ShaderFloat range, ShaderFloat fuzziness) =>
        ShaderOps.Node<ShaderFloat3>("color.replace", ("in", rgb), ("from", from), ("to", to), ("range", range), ("fuzziness", fuzziness));
    /// <summary>Each output channel as a weighted sum of the input's red, green and blue.</summary>
    public static ShaderFloat3 ChannelMixer(ShaderFloat3 rgb, ShaderFloat3 red, ShaderFloat3 green, ShaderFloat3 blue) =>
        ShaderOps.Node<ShaderFloat3>("color.channel-mixer", ("in", rgb), ("red", red), ("green", green), ("blue", blue));
    /// <summary>A straight colour premultiplied by its alpha, as the renderer draws colours.</summary>
    public static ShaderFloat4 Premultiply(ShaderFloat4 color) => ShaderOps.Node<ShaderFloat4>("color.premultiply", ("in", color));
    /// <summary>A premultiplied colour as a straight one (black where alpha is 0).</summary>
    public static ShaderFloat4 Unpremultiply(ShaderFloat4 color) => ShaderOps.Node<ShaderFloat4>("color.unpremultiply", ("in", color));
    /// <summary>blend over base with <paramref name="mode"/> (one of <c>color.blend</c>'s modes), mixed in by opacity (straight colours).</summary>
    public static T Blend<T>(T @base, T blend, ShaderFloat opacity, string mode = "normal") where T : struct, IShaderVector<T> =>
        ShaderOps.Set(ShaderOps.Node<T>("color.blend", ("base", @base), ("blend", blend), ("opacity", opacity)), ("mode", mode));
    /// <summary>
    /// The colour of a gradient at t (0 to 1), from 2 to 8 keys <c>"position:#rrggbbaa"</c> separated by spaces
    /// (straight colours, positions ascending); <paramref name="smooth"/> false holds each key until the next.
    /// </summary>
    public static ShaderFloat4 Gradient(ShaderFloat t, string keys, bool smooth = true) =>
        ShaderOps.Set(ShaderOps.Node<ShaderFloat4>("color.gradient", ("t", t)), ("keys", keys), ("interpolation", smooth ? "linear" : "fixed"));
    /// <summary>value minus a 4 x 4 ordered-dither threshold at pixel: compare with 0 for dithered transparency.</summary>
    public static ShaderFloat Dither(ShaderFloat value, ShaderFloat2 pixel) => ShaderOps.Node<ShaderFloat>("color.dither", ("in", value), ("pixel", pixel));

    // Noise.
    /// <summary>A pseudo-random number in [0, 1) for each seed.</summary>
    public static ShaderFloat Random(ShaderFloat2 seed) => ShaderOps.Node<ShaderFloat>("noise.random", ("seed", seed));
    /// <summary>A pseudo-random number between min and max for each seed.</summary>
    public static ShaderFloat Random(ShaderFloat2 seed, ShaderFloat min, ShaderFloat max) => ShaderOps.Node<ShaderFloat>("noise.random-range", ("seed", seed), ("min", min), ("max", max));
    /// <summary>Value noise in [0, 1] of uv * scale.</summary>
    public static ShaderFloat ValueNoise(ShaderFloat2 uv, ShaderFloat scale) => ShaderOps.Node<ShaderFloat>("noise.value", ("uv", uv), ("scale", scale));
    /// <summary>Gradient (Perlin) noise in [0, 1] of uv * scale.</summary>
    public static ShaderFloat GradientNoise(ShaderFloat2 uv, ShaderFloat scale) => ShaderOps.Node<ShaderFloat>("noise.gradient", ("uv", uv), ("scale", scale));
    /// <summary><paramref name="octaves"/> (1 to 8) octaves of gradient noise added, in [0, 1].</summary>
    public static ShaderFloat FractalNoise(ShaderFloat2 uv, ShaderFloat scale, int octaves = 4, ShaderFloat lacunarity = default, ShaderFloat gain = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(octaves, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(octaves, 8);
        var value = ShaderOps.Node<ShaderFloat>("noise.fractal", ("uv", uv), ("scale", scale),
            ("lacunarity", lacunarity.Builder is null && lacunarity.Input.Values![0] == 0 ? (ShaderFloat)2f : lacunarity),
            ("gain", gain.Builder is null && gain.Input.Values![0] == 0 ? (ShaderFloat)0.5f : gain));
        return ShaderOps.Set(value, ("octaves", octaves.ToString(System.Globalization.CultureInfo.InvariantCulture)));
    }
    /// <summary>Voronoi cells around random points: the distance to the nearest point, and a random value per cell.</summary>
    public static (ShaderFloat Distance, ShaderFloat Cells) Voronoi(ShaderFloat2 uv, ShaderFloat angleOffset, ShaderFloat density)
    {
        var distance = ShaderOps.Node<ShaderFloat>("noise.voronoi", ("uv", uv), ("angle-offset", angleOffset), ("density", density));
        var builder = distance.Builder!;
        return (distance, ShaderFloat.From(builder, distance.Input.Link!.Value with { Output = "cells" }));
    }

    // Shapes.
    /// <summary>1 inside an ellipse centred at (0.5, 0.5) of width and height, 0 outside, antialiased.</summary>
    public static ShaderFloat Ellipse(ShaderFloat2 uv, ShaderFloat width, ShaderFloat height) => ShaderOps.Node<ShaderFloat>("shape.ellipse", ("uv", uv), ("width", width), ("height", height));
    /// <summary>1 inside a centred rectangle of width and height, 0 outside, antialiased.</summary>
    public static ShaderFloat Rectangle(ShaderFloat2 uv, ShaderFloat width, ShaderFloat height) => ShaderOps.Node<ShaderFloat>("shape.rectangle", ("uv", uv), ("width", width), ("height", height));
    /// <summary>1 inside a centred rectangle with corners of radius, 0 outside, antialiased.</summary>
    public static ShaderFloat RoundedRectangle(ShaderFloat2 uv, ShaderFloat width, ShaderFloat height, ShaderFloat radius) =>
        ShaderOps.Node<ShaderFloat>("shape.rounded-rectangle", ("uv", uv), ("width", width), ("height", height), ("radius", radius));
    /// <summary>1 inside a centred regular polygon of sides sides, 0 outside, antialiased.</summary>
    public static ShaderFloat Polygon(ShaderFloat2 uv, ShaderFloat sides, ShaderFloat width, ShaderFloat height) =>
        ShaderOps.Node<ShaderFloat>("shape.polygon", ("uv", uv), ("sides", sides), ("width", width), ("height", height));
    /// <summary>Squares of colorA and colorB, frequency squares across and down.</summary>
    public static ShaderFloat3 Checkerboard(ShaderFloat2 uv, ShaderFloat3 colorA, ShaderFloat3 colorB, ShaderFloat2 frequency) =>
        ShaderOps.Node<ShaderFloat3>("shape.checkerboard", ("uv", uv), ("color-a", colorA), ("color-b", colorB), ("frequency", frequency));
}

namespace MicroEngine.Shaders;

public static partial class ShaderNodes
{
    /// <summary>
    /// The HLSL functions node types call, by name, in the order the generator writes them (a helper may call those
    /// before it). Names start with <c>me_</c>, which parameter names may not, so they never collide.
    /// </summary>
    internal static readonly (string Name, string Code)[] Helpers =
    [
        ("me_hash", """
            float me_hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }
            float2 me_hash22(float2 p)
            {
                float3 a = frac(float3(p.x, p.y, p.x) * float3(123.34, 234.34, 345.65));
                a += dot(a, a + 34.45);
                return frac(float2(a.x * a.y, a.y * a.z));
            }
            """),
        ("me_value_noise", """
            float me_value_noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = me_hash21(i), b = me_hash21(i + float2(1.0, 0.0)), c = me_hash21(i + float2(0.0, 1.0)), d = me_hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }
            """),
        ("me_gradient_noise", """
            float me_gradient_dot(float2 cell, float2 f)
            {
                float angle = me_hash21(cell) * 6.28318530718;
                return dot(float2(cos(angle), sin(angle)), f);
            }
            float me_gradient_noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);
                float a = me_gradient_dot(i, f);
                float b = me_gradient_dot(i + float2(1.0, 0.0), f - float2(1.0, 0.0));
                float c = me_gradient_dot(i + float2(0.0, 1.0), f - float2(0.0, 1.0));
                float d = me_gradient_dot(i + float2(1.0, 1.0), f - float2(1.0, 1.0));
                return saturate(0.5 + 0.70710678 * lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y));
            }
            """),
        ("me_fractal_noise", """
            float me_fractal_noise(float2 p, float lacunarity, float gain, int octaves)
            {
                float sum = 0.0, amplitude = 1.0, total = 0.0;
                [unroll(8)] for (int i = 0; i < octaves; i++)
                {
                    sum += me_gradient_noise(p) * amplitude;
                    total += amplitude;
                    p *= lacunarity;
                    amplitude *= gain;
                }
                return sum / max(total, 1e-6);
            }
            """),
        ("me_voronoi", """
            float2 me_voronoi(float2 uv, float angleOffset, float density)
            {
                float2 cell = floor(uv * density);
                float2 f = frac(uv * density);
                float nearest = 8.0, value = 0.0;
                [unroll] for (int y = -1; y <= 1; y++)
                [unroll] for (int x = -1; x <= 1; x++)
                {
                    float2 lattice = float2(x, y);
                    float2 h = me_hash22(cell + lattice);
                    float2 site = 0.5 + 0.5 * sin(angleOffset + 6.28318530718 * h);
                    float d = distance(lattice + site, f);
                    if (d < nearest) { nearest = d; value = h.x; }
                }
                return float2(nearest, value);
            }
            """),
        ("me_rotate", """
            float2 me_rotate(float2 uv, float2 center, float angle)
            {
                float s = sin(angle), c = cos(angle);
                float2 d = uv - center;
                return float2(d.x * c + d.y * s, -d.x * s + d.y * c) + center;
            }
            """),
        ("me_twirl", """
            float2 me_twirl(float2 uv, float2 center, float strength, float2 offset)
            {
                float2 d = uv - center;
                float angle = strength * length(d);
                float s = sin(angle), c = cos(angle);
                return float2(c * d.x - s * d.y, s * d.x + c * d.y) + center + offset;
            }
            """),
        ("me_spherize", """
            float2 me_spherize(float2 uv, float2 center, float2 strength, float2 offset)
            {
                float2 d = uv - center;
                float d2 = dot(d, d);
                return uv + d * (d2 * d2 * strength) + offset;
            }
            """),
        ("me_radial_shear", """
            float2 me_radial_shear(float2 uv, float2 center, float2 strength, float2 offset)
            {
                float2 d = uv - center;
                return uv + float2(d.y, -d.x) * (dot(d, d) * strength) + offset;
            }
            """),
        ("me_polar", """
            float2 me_polar(float2 uv, float2 center, float radialScale, float lengthScale)
            {
                float2 d = uv - center;
                return float2(length(d) * 2.0 * radialScale, atan2(d.x, d.y) * 0.15915494309 * lengthScale);
            }
            """),
        ("me_flipbook", """
            float2 me_flipbook(float2 uv, float columns, float rows, float tile)
            {
                float count = max(columns * rows, 1.0);
                tile = floor(tile - floor(tile / count) * count);
                float row = floor(tile / max(columns, 1.0));
                return (uv + float2(tile - row * columns, row)) / float2(columns, rows);
            }
            """),
        ("me_rgb_to_hsv", """
            float3 me_rgb_to_hsv(float3 c)
            {
                float4 k = float4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
                float4 p = lerp(float4(c.b, c.g, k.w, k.z), float4(c.g, c.b, k.x, k.y), step(c.b, c.g));
                float4 q = lerp(float4(p.x, p.y, p.w, c.r), float4(c.r, p.y, p.z, p.x), step(p.x, c.r));
                float d = q.x - min(q.w, q.y);
                return float3(abs(q.z + (q.w - q.y) / (6.0 * d + 1e-10)), d / (q.x + 1e-10), q.x);
            }
            """),
        ("me_hsv_to_rgb", """
            float3 me_hsv_to_rgb(float3 c)
            {
                float3 p = abs(frac(c.xxx + float3(1.0, 2.0 / 3.0, 1.0 / 3.0)) * 6.0 - 3.0);
                return c.z * lerp(float3(1.0, 1.0, 1.0), saturate(p - 1.0), c.y);
            }
            """),
        ("me_hue", """
            float3 me_hue(float3 c, float offset)
            {
                float3 hsv = me_rgb_to_hsv(c);
                hsv.x = frac(hsv.x + offset);
                return me_hsv_to_rgb(hsv);
            }
            """),
        ("me_saturation", """
            float3 me_saturation(float3 c, float saturation)
            {
                float luma = dot(c, float3(0.2126729, 0.7151522, 0.072175));
                return luma + saturation * (c - luma);
            }
            """),
        ("me_srgb_to_linear", """
            float3 me_srgb_to_linear(float3 c)
            {
                float3 high = pow(max((c + 0.055) / 1.055, 0.0), 2.4);
                return lerp(high, c / 12.92, step(c, 0.04045));
            }
            """),
        ("me_linear_to_srgb", """
            float3 me_linear_to_srgb(float3 c)
            {
                float3 high = 1.055 * pow(max(c, 0.0), 1.0 / 2.4) - 0.055;
                return lerp(high, c * 12.92, step(c, 0.0031308));
            }
            """),
        ("me_white_balance", """
            float3 me_white_balance(float3 c, float temperature, float tint)
            {
                // A von Kries adaptation in the CAT02 LMS space, from the white point the temperature and tint move along
                // the daylight locus (CIE 1931 xy) back to D65.
                float t1 = temperature * 10.0 / 6.0, t2 = tint * 10.0 / 6.0;
                float x = 0.31271 - t1 * (t1 < 0.0 ? 0.1 : 0.05);
                float y = 2.87 * x - 3.0 * x * x - 0.27509507 + t2 * 0.05;
                float3 xyz = float3(x / y, 1.0, (1.0 - x - y) / y);
                float3 lms = float3(0.7328 * xyz.x + 0.4296 * xyz.y - 0.1624 * xyz.z,
                                    -0.7036 * xyz.x + 1.6975 * xyz.y + 0.0061 * xyz.z,
                                    0.003 * xyz.x + 0.0136 * xyz.y + 0.9834 * xyz.z);
                float3 balance = float3(0.949237, 1.03542, 1.08728) / lms;
                float3x3 toLms = float3x3(0.390405, 0.549941, 0.00892632, 0.0708416, 0.963172, 0.00135775, 0.0231082, 0.128021, 0.936245);
                float3x3 fromLms = float3x3(2.85847, -1.62879, -0.024891, -0.210182, 1.1582, 0.000324281, -0.041812, -0.118169, 1.06867);
                return mul(fromLms, mul(toLms, c) * balance);
            }
            """),
        ("me_invert", """
            float4 me_invert(float4 c)
            {
                return float4(c.a - c.rgb, c.a);
            }
            """),
        ("me_unpremultiply", """
            float4 me_unpremultiply(float4 c)
            {
                return c.a > 0.0 ? float4(c.rgb / c.a, c.a) : float4(0.0, 0.0, 0.0, 0.0);
            }
            """),
        ("me_dither", """
            float me_dither(float value, float2 pixel)
            {
                const float thresholds[16] = { 1.0, 9.0, 3.0, 11.0, 13.0, 5.0, 15.0, 7.0, 4.0, 12.0, 2.0, 10.0, 16.0, 8.0, 14.0, 6.0 };
                uint2 p = uint2(max(pixel, 0.0)) % 4u;
                return value - thresholds[p.y * 4u + p.x] / 17.0;
            }
            """),
        ("me_ellipse", """
            float me_ellipse(float2 uv, float width, float height)
            {
                float d = length((uv * 2.0 - 1.0) / float2(width, height));
                return saturate((1.0 - d) / max(fwidth(d), 1e-6));
            }
            """),
        ("me_rectangle", """
            float me_rectangle(float2 uv, float width, float height)
            {
                float2 d = abs(uv * 2.0 - 1.0) - float2(width, height);
                d = 1.0 - d / max(fwidth(d), 1e-6);
                return saturate(min(d.x, d.y));
            }
            """),
        ("me_rounded_rectangle", """
            float me_rounded_rectangle(float2 uv, float width, float height, float radius)
            {
                radius = max(min(min(abs(radius * 2.0), abs(width)), abs(height)), 1e-5);
                float2 p = abs(uv * 2.0 - 1.0) - float2(width, height) + radius;
                float d = length(max(p, 0.0)) / radius;
                return saturate((1.0 - d) / max(fwidth(d), 1e-6));
            }
            """),
        ("me_polygon", """
            float me_polygon(float2 uv, float sides, float width, float height)
            {
                sides = max(sides, 3.0);
                float slice = 6.28318530718 / sides;
                float2 p = (uv * 2.0 - 1.0) / float2(width * cos(3.14159265359 / sides), height * cos(3.14159265359 / sides));
                p.y = -p.y;
                float angle = atan2(p.x, p.y);
                float d = cos(floor(0.5 + angle / slice) * slice - angle) * length(p);
                return saturate((1.0 - d) / max(fwidth(d), 1e-6));
            }
            """),
        ("me_checker", """
            float me_checker(float2 p)
            {
                float2 cell = floor(p);
                return frac((cell.x + cell.y) * 0.5) * 2.0;
            }
            """),
        ("me_texture_size", """
            float2 me_texture_size(Texture2D<float4> t, float lod)
            {
                uint w, h, levels;
                t.GetDimensions((uint)lod, w, h, levels);
                return float2(w, h);
            }
            """),
    ];
}

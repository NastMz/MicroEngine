namespace MicroEngine.Shaders;

/// <summary>
/// The type of a value in a shader graph: what a port carries and a parameter holds. Numbers are 32-bit floats, as in
/// Unity's Shader Graph and Unreal's materials; a whole number is a float (<c>math.floor</c>, <c>math.modulo</c>).
/// </summary>
public enum ShaderType
{
    /// <summary>True or false: what comparisons give and branches take.</summary>
    Bool,
    /// <summary>One number.</summary>
    Float,
    /// <summary>Two numbers (x, y): a texture coordinate, a position, a size.</summary>
    Float2,
    /// <summary>Three numbers (x, y, z or r, g, b): a colour without alpha, a direction.</summary>
    Float3,
    /// <summary>Four numbers (x, y, z, w or r, g, b, a): a colour with alpha.</summary>
    Float4,
    /// <summary>A 2 x 2 matrix, row by row.</summary>
    Float2x2,
    /// <summary>A 3 x 3 matrix, row by row.</summary>
    Float3x3,
    /// <summary>A 4 x 4 matrix, row by row.</summary>
    Float4x4,
    /// <summary>A texture with the sampler it is read through (the sampler is the draw's or the material's, set in C#).</summary>
    Texture2D,
}

/// <summary>What a <see cref="ShaderType"/> is made of, and its name in graph files.</summary>
public static class ShaderTypes
{
    /// <summary>How many numbers a value of <paramref name="type"/> holds (a bool 1, a texture 0).</summary>
    public static int Components(this ShaderType type) => type switch
    {
        ShaderType.Bool or ShaderType.Float => 1,
        ShaderType.Float2 => 2,
        ShaderType.Float3 => 3,
        ShaderType.Float4 or ShaderType.Float2x2 => 4,
        ShaderType.Float3x3 => 9,
        ShaderType.Float4x4 => 16,
        _ => 0,
    };

    /// <summary>Whether <paramref name="type"/> is a float or a vector of floats (what arithmetic nodes take).</summary>
    public static bool IsNumeric(this ShaderType type) => type is ShaderType.Float or ShaderType.Float2 or ShaderType.Float3 or ShaderType.Float4;

    /// <summary>Whether <paramref name="type"/> is a matrix.</summary>
    public static bool IsMatrix(this ShaderType type) => type is ShaderType.Float2x2 or ShaderType.Float3x3 or ShaderType.Float4x4;

    /// <summary>The float or float vector with <paramref name="components"/> numbers (1 to 4).</summary>
    /// <exception cref="ArgumentOutOfRangeException">Not 1 to 4.</exception>
    public static ShaderType Vector(int components) => components switch
    {
        1 => ShaderType.Float,
        2 => ShaderType.Float2,
        3 => ShaderType.Float3,
        4 => ShaderType.Float4,
        _ => throw new ArgumentOutOfRangeException(nameof(components), components, "a vector has 1 to 4 components"),
    };

    /// <summary>The name graph files and diagnostics use: "bool", "float", "float2"..., "float4x4", "texture2d".</summary>
    public static string Name(this ShaderType type) => type switch
    {
        ShaderType.Bool => "bool",
        ShaderType.Float => "float",
        ShaderType.Float2 => "float2",
        ShaderType.Float3 => "float3",
        ShaderType.Float4 => "float4",
        ShaderType.Float2x2 => "float2x2",
        ShaderType.Float3x3 => "float3x3",
        ShaderType.Float4x4 => "float4x4",
        ShaderType.Texture2D => "texture2d",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
    };

    /// <summary>The type named <paramref name="name"/> (see <see cref="Name"/>).</summary>
    public static bool TryParse(string? name, out ShaderType type)
    {
        foreach (var candidate in Enum.GetValues<ShaderType>())
            if (candidate.Name() == name)
            {
                type = candidate;
                return true;
            }
        type = default;
        return false;
    }
}

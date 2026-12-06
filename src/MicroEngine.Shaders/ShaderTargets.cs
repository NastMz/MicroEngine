namespace MicroEngine.Shaders;

/// <summary>
/// The platforms a game's shaders are compiled for. A limit of one platform's graphics API is checked only when that
/// platform is a target (<see cref="ShaderGraph.Validate(ShaderTargets)"/>), and the shader tool writes only the code
/// formats the targets run (<c>microengine shaders --targets</c>, <c>MicroEngineShaderTargets</c> in the project).
/// </summary>
[Flags]
public enum ShaderTargets
{
    /// <summary>No platform: only what every platform needs is checked.</summary>
    None = 0,
    /// <summary>Windows (Direct3D 12 or Vulkan).</summary>
    Windows = 1,
    /// <summary>Linux (Vulkan).</summary>
    Linux = 2,
    /// <summary>macOS (Metal).</summary>
    MacOS = 4,
    /// <summary>Android (Vulkan).</summary>
    Android = 8,
    /// <summary>iPhone and iPad (Metal).</summary>
    IOS = 16,
    /// <summary>Web browsers (WebGL 2), whose limits are the strictest: at most 16 textures per material and 224 parameter vectors.</summary>
    Browser = 32,
    /// <summary>Every platform.</summary>
    All = Windows | Linux | MacOS | Android | IOS | Browser,
}

/// <summary>
/// What WebGL 2 guarantees a shader, which web browsers (<see cref="ShaderTargets.Browser"/>) are held to: every other
/// target accepts more. The shader tool checks graphs and hand-written HLSL against them when browsers are a target.
/// </summary>
public static class BrowserShaderLimits
{
    /// <summary>The most textures a shader samples, a material's draw texture included (MAX_TEXTURE_IMAGE_UNITS).</summary>
    public const int Textures = 16;
    /// <summary>The most 16-byte vectors a fragment shader's parameters take (MAX_FRAGMENT_UNIFORM_VECTORS).</summary>
    public const int FragmentVectors = 224;
    /// <summary>The most 16-byte vectors a vertex shader's parameters take (MAX_VERTEX_UNIFORM_VECTORS).</summary>
    public const int VertexVectors = 256;
}

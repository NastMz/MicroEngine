using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;

namespace MicroEngine.Graphics.WebGL;

/// <summary>
/// The calls the device makes into the page's WebGL 2 context (webgl.js, module "webgl" of the page's "microengine"
/// imports). Resources are integers the device chooses; the page keeps the WebGL objects behind them. Every call is
/// synchronous: spans are read or written before it returns.
/// </summary>
internal interface IWebGlContext
{
    /// <summary>Creates the context on the page's canvas; null when the page has no WebGL 2, otherwise its facts.</summary>
    WebGlFacts? Start();

    /// <summary>An immutable 2D texture with its levels; <paramref name="data"/> (level 0, rows top first) may be empty.</summary>
    void Texture(int id, int format, int width, int height, int levels, Span<byte> data);

    /// <summary>A framebuffer on colour texture <paramref name="colorId"/>, with a depth buffer of <paramref name="depthFormat"/> or none (-1).</summary>
    void Target(int id, int colorId, int width, int height, int depthFormat);

    /// <summary>A sampler object (filters and address modes as the contract's enum values).</summary>
    void Sampler(int id, int min, int mag, int mip, int u, int v);

    /// <summary>A buffer of <paramref name="size"/> bytes, bound as indices when <paramref name="index"/> (WebGL never lets one buffer be both).</summary>
    void Buffer(int id, int size, bool index);

    /// <summary>Compiles GLSL ES source; returns the compiler's log when it fails, otherwise an empty string.</summary>
    string Shader(int id, int stage, string source);

    /// <summary>Links a program and records its fixed state (<see cref="WebGlDevice"/> writes the layout); returns the link log on failure.</summary>
    string Program(int id, int vertexId, int fragmentId, Span<int> state);

    /// <summary>Deletes what <paramref name="id"/> names.</summary>
    void Delete(int id);

    /// <summary>Executes one encoded command list (<see cref="WebGlCommands"/>) with its payload.</summary>
    void Submit(Span<int> commands, Span<byte> payload);

    /// <summary>Reads a region of a target's colour (rows top first) into <paramref name="destination"/>, packed in the target's format.</summary>
    void Read(int targetId, int x, int y, int width, int height, int format, Span<byte> destination);

    /// <summary>Shows the surface target on the canvas (the page composites it at its next frame).</summary>
    void Present(int targetId, int width, int height);
}

/// <summary>What the page's context reports when it starts.</summary>
/// <param name="MaxTextureSize">MAX_TEXTURE_SIZE.</param>
/// <param name="MaxUniformBytes">The smaller of the vertex and fragment uniform vector limits, in bytes.</param>
/// <param name="FloatTargets">Whether 16-bit float textures can be rendered to (EXT_color_buffer_float or EXT_color_buffer_half_float).</param>
/// <param name="Renderer">The GPU as the page may name it (WEBGL_debug_renderer_info), or empty.</param>
internal readonly record struct WebGlFacts(int MaxTextureSize, int MaxUniformBytes, bool FloatTargets, string Renderer)
{
    /// <summary>Reads "maxTexture|maxUniformBytes|floatTargets|renderer", the form webgl.js returns.</summary>
    public static WebGlFacts? Parse(string? text)
    {
        if (string.IsNullOrEmpty(text)) return null;
        var parts = text.Split('|', 4);
        if (parts.Length < 4) throw new InvalidOperationException($"webgl.js reported '{text}', not maxTexture|maxUniformBytes|floatTargets|renderer");
        var invariant = System.Globalization.CultureInfo.InvariantCulture;
        return new WebGlFacts(int.Parse(parts[0], invariant), int.Parse(parts[1], invariant), parts[2] == "1", parts[3]);
    }
}

/// <summary>The page's webgl.js, through [JSImport].</summary>
[SupportedOSPlatform("browser")]
internal sealed partial class BrowserWebGl : IWebGlContext
{
    public WebGlFacts? Start() => WebGlFacts.Parse(JsStart());
    public void Texture(int id, int format, int width, int height, int levels, Span<byte> data) => JsTexture(id, format, width, height, levels, data);
    public void Target(int id, int colorId, int width, int height, int depthFormat) => JsTarget(id, colorId, width, height, depthFormat);
    public void Sampler(int id, int min, int mag, int mip, int u, int v) => JsSampler(id, min, mag, mip, u, v);
    public void Buffer(int id, int size, bool index) => JsBuffer(id, size, index);
    public string Shader(int id, int stage, string source) => JsShader(id, stage, source);
    public string Program(int id, int vertexId, int fragmentId, Span<int> state) => JsProgram(id, vertexId, fragmentId, state);
    public void Delete(int id) => JsDelete(id);
    public void Submit(Span<int> commands, Span<byte> payload) => JsSubmit(commands, payload);
    public void Read(int targetId, int x, int y, int width, int height, int format, Span<byte> destination) => JsRead(targetId, x, y, width, height, format, destination);
    public void Present(int targetId, int width, int height) => JsPresent(targetId, width, height);

    [JSImport("webgl.start", "microengine")]
    private static partial string JsStart();

    [JSImport("webgl.texture", "microengine")]
    private static partial void JsTexture(int id, int format, int width, int height, int levels, [JSMarshalAs<JSType.MemoryView>] Span<byte> data);

    [JSImport("webgl.target", "microengine")]
    private static partial void JsTarget(int id, int colorId, int width, int height, int depthFormat);

    [JSImport("webgl.sampler", "microengine")]
    private static partial void JsSampler(int id, int min, int mag, int mip, int u, int v);

    [JSImport("webgl.buffer", "microengine")]
    private static partial void JsBuffer(int id, int size, bool index);

    [JSImport("webgl.shader", "microengine")]
    private static partial string JsShader(int id, int stage, string source);

    [JSImport("webgl.program", "microengine")]
    private static partial string JsProgram(int id, int vertexId, int fragmentId, [JSMarshalAs<JSType.MemoryView>] Span<int> state);

    [JSImport("webgl.remove", "microengine")]
    private static partial void JsDelete(int id);

    [JSImport("webgl.submit", "microengine")]
    private static partial void JsSubmit([JSMarshalAs<JSType.MemoryView>] Span<int> commands, [JSMarshalAs<JSType.MemoryView>] Span<byte> payload);

    [JSImport("webgl.read", "microengine")]
    private static partial void JsRead(int targetId, int x, int y, int width, int height, int format, [JSMarshalAs<JSType.MemoryView>] Span<byte> destination);

    [JSImport("webgl.present", "microengine")]
    private static partial void JsPresent(int targetId, int width, int height);
}

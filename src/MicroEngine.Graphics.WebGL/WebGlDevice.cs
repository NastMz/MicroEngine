using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using MicroEngine.Graphics.Devices;
using MicroEngine.Platform;

namespace MicroEngine.Graphics.WebGL;

/// <summary>Factory of the browser tier-1 device: WebGL 2 on the page's canvas.</summary>
[SupportedOSPlatform("browser")]
public sealed class WebGlBackendFactory : IGraphicsBackendFactory
{
    /// <inheritdoc />
    public string Name => WebGlDevice.BackendName;

    /// <inheritdoc />
    public string? UnsupportedReason(ISurface? surface) =>
        OperatingSystem.IsBrowser() ? null : "WebGL 2 runs only in a browser page";

    /// <inheritdoc />
    public IGraphicsDevice Create(ISurface? surface, GraphicsDeviceOptions options)
    {
        if (UnsupportedReason(surface) is { } reason) throw new NotSupportedException(reason);
        return new WebGlDevice(new BrowserWebGl(), surface, options);
    }
}

/// <summary>
/// The tier-1 graphics device of browser pages: WebGL 2 on the page's canvas, named by
/// <see cref="GraphicsCapabilities.ApiName"/> "webgl2". It runs the shaders <c>microengine shaders</c> compiles (their
/// GLSL ES 3.00), so materials, render targets and post-processing chains behave as on the desktop's SDL_GPU device.
/// <para>A submitted list is encoded into one array of integers and one payload and executed by the page in one call
/// (webgl.js): WebGL's state machine lives on the JavaScript side, the contract's validation on this side. Every pass
/// renders into a framebuffer whose row 0 is the image's top (the shaders flip y), so viewports, scissors, texture
/// rows and readback map directly; the surface target is a framebuffer of the canvas's size, copied to the canvas
/// upside down at <see cref="IGraphicsDevice.Present"/>. Readback is synchronous (<c>readPixels</c>).</para>
/// <para>Declared features: render targets, repeat and mirror addressing, custom blend, shaders, depth, instancing,
/// separate filters and mipmaps. Texture formats: RGBA8 (linear and sRGB), R8, RG8 and 16-bit float RGBA (a render
/// target only where the page offers float colour buffers), depth 16, 24+8 and 32F; no BGRA and no block-compressed
/// formats. Limits are the context's own.</para>
/// </summary>
public sealed class WebGlDevice : GraphicsDeviceBase
{
    /// <summary>The backend name.</summary>
    public const string BackendName = "webgl2";

    /// <summary>The optional features this device declares.</summary>
    public const GraphicsFeatures DeclaredFeatures = GraphicsFeatures.RenderTargets | GraphicsFeatures.AddressRepeat | GraphicsFeatures.AddressMirror
        | GraphicsFeatures.CustomBlend | GraphicsFeatures.Shaders | GraphicsFeatures.DepthBuffer | GraphicsFeatures.Instancing | GraphicsFeatures.SeparateFilters
        | GraphicsFeatures.Mipmaps;

    private readonly IWebGlContext _gl;
    private readonly ISurface? _surface;
    private int _nextId;
    private int _spriteVertex, _spriteFragment;
    private int _surfaceTarget, _surfaceColor;
    private (int W, int H) _surfaceSize;
    private int[] _encoded = new int[256];

    /// <summary>Creates the device on the page's canvas.</summary>
    /// <exception cref="NotSupportedException">The page has no WebGL 2 context.</exception>
    [SupportedOSPlatform("browser")]
    public WebGlDevice(ISurface? surface, GraphicsDeviceOptions options) : this(new BrowserWebGl(), surface, options) { }

    internal WebGlDevice(IWebGlContext gl, ISurface? surface, GraphicsDeviceOptions options)
    {
        ArgumentNullException.ThrowIfNull(gl);
        ArgumentNullException.ThrowIfNull(options);
        _gl = gl;
        _surface = surface;
        var facts = gl.Start() ?? throw new NotSupportedException("this browser has no WebGL 2 context for the page's canvas");
        Facts = facts;
        var formats = new Dictionary<TextureFormat, TextureUsage>
        {
            [TextureFormat.Rgba8Unorm] = TextureUsage.Sampled | TextureUsage.RenderTarget,
            [TextureFormat.Rgba8UnormSrgb] = TextureUsage.Sampled | TextureUsage.RenderTarget,
            [TextureFormat.R8Unorm] = TextureUsage.Sampled | TextureUsage.RenderTarget,
            [TextureFormat.Rg8Unorm] = TextureUsage.Sampled | TextureUsage.RenderTarget,
            [TextureFormat.Rgba16Float] = TextureUsage.Sampled | (facts.FloatTargets ? TextureUsage.RenderTarget : TextureUsage.None),
            [TextureFormat.D16Unorm] = TextureUsage.DepthStencil,
            [TextureFormat.D24UnormS8] = TextureUsage.DepthStencil,
            [TextureFormat.D32Float] = TextureUsage.DepthStencil,
        };
        // WebGL 2 guarantees 16 texture units and 16 vertex attributes; the uniform space is the context's.
        var limits = new GraphicsLimits(facts.MaxTextureSize, facts.MaxTextureSize, MaxTextureSlots: 16, MaxUniformBytes: facts.MaxUniformBytes, MaxVertexAttributes: 16);
        // The page paces its frames (requestAnimationFrame) and the browser composites them: the requested mode is the one there is.
        Capabilities = new GraphicsCapabilities(BackendName, GraphicsTier.Tier1, DeclaredFeatures, ShaderFormat.GlslEs, formats,
            new HashSet<BlendState>(BlendState.Presets), new HashSet<PresentMode> { options.PresentMode }, limits, BackendName,
            facts.Renderer.Length > 0 ? facts.Renderer : null);
    }

    /// <inheritdoc />
    public override GraphicsCapabilities Capabilities { get; }

    /// <summary>What the page's context reported when the device started.</summary>
    internal WebGlFacts Facts { get; }

    /// <summary>Copies of the surface to the canvas made by <see cref="IGraphicsDevice.Present"/>.</summary>
    public long SurfaceCopies { get; private set; }

    private int NewId() => ++_nextId;

    /// <inheritdoc />
    protected override Texture CreateTextureCore(in TextureDescription description, ReadOnlySpan<byte> initialData)
    {
        int id = NewId();
        _gl.Texture(id, (int)description.Format, description.Width, description.Height, description.MipLevels, Writable(initialData));
        return new WebGlTexture(this, description, id, owner: null);
    }

    /// <inheritdoc />
    protected override RenderTarget CreateRenderTargetCore(in RenderTargetDescription description)
    {
        int color = NewId(), target = NewId();
        _gl.Texture(color, (int)description.Format, description.Width, description.Height, 1, default);
        _gl.Target(target, color, description.Width, description.Height, description.Depth is { } d ? (int)d : -1);
        return new WebGlRenderTarget(this, description, target, color, isSurface: false);
    }

    /// <inheritdoc />
    protected override Sampler CreateSamplerCore(in SamplerDescription description)
    {
        int id = NewId();
        _gl.Sampler(id, (int)description.Min, (int)description.Mag, (int)description.Mip, (int)description.U, (int)description.V);
        return new WebGlSampler(this, description, id);
    }

    /// <inheritdoc />
    protected override GpuBuffer CreateBufferCore(in BufferDescription description)
    {
        int id = NewId();
        _gl.Buffer(id, description.SizeInBytes, (description.Usage & BufferUsage.Index) != 0);
        return new WebGlBuffer(this, description, id);
    }

    /// <inheritdoc />
    protected override Shader CreateShaderCore(in ShaderDescription description)
    {
        if (description.Format != ShaderFormat.GlslEs)
            throw new GraphicsCapabilityException("CreateShader", BackendName, GraphicsFeatures.None, $"ShaderFormat.GlslEs (got {description.Format})");
        return new WebGlShader(this, description, CompileShader(description.Stage, description.Code.Span));
    }

    /// <inheritdoc />
    protected override Pipeline CreatePipelineCore(PipelineDescription d)
    {
        var vertex = (WebGlShader)d.Vertex;
        var fragment = (WebGlShader)d.Fragment;
        int id = LinkProgram(builtIn: false, vertex.Id, fragment.Id, d.Layout, d.Blend, d.Depth, d.Raster, vertex.Resources, fragment.Resources);
        return new WebGlPipeline(this, null, d.Layout, d.Blend, d.ColorFormat, d.DepthFormat, vertex.Resources, fragment.Resources, id);
    }

    /// <inheritdoc />
    protected override Pipeline CreateBuiltInPipelineCore(BuiltInPipeline kind, BlendState blend, TextureFormat colorFormat, TextureFormat? depthFormat)
    {
        if (_spriteVertex == 0)
        {
            _spriteVertex = LoadBuiltInShader("sprite.vert", ShaderStage.Vertex, new ShaderResources(UniformBuffers: 1));
            _spriteFragment = LoadBuiltInShader("sprite.frag", ShaderStage.Fragment, new ShaderResources(Samplers: 1));
        }
        // The page uploads the viewport projection to the built-in program's vertex slot 0 itself: callers see no uniforms.
        int id = LinkProgram(builtIn: true, _spriteVertex, _spriteFragment, VertexLayout.Vertex2D, blend, DepthState.None, new RasterState(),
            new ShaderResources(UniformBuffers: 1), new ShaderResources(Samplers: 1));
        return new WebGlPipeline(this, kind, VertexLayout.Vertex2D, blend, colorFormat, depthFormat, default, new ShaderResources(Samplers: 1), id);
    }

    /// <inheritdoc />
    protected override void SubmitCore(CommandList commands)
    {
        int length = WebGlCommands.Encode(commands, ref _encoded, out int payloadLength);
        var payload = commands.Payload(new Command(CommandKind.SetUniforms, PayloadOffset: 0, PayloadLength: payloadLength));
        _gl.Submit(_encoded.AsSpan(0, length), Writable(payload));
    }

    /// <inheritdoc />
    protected override ReadbackRequest ReadPixelsCore(RenderTarget target, RectI region)
    {
        var pixels = new byte[TextureFormats.ByteCount(target.ColorFormat, region.Width, region.Height)];
        _gl.Read(((WebGlRenderTarget)target).Id, region.X, region.Y, region.Width, region.Height, (int)target.ColorFormat, pixels);
        return new WebGlReadback(region, target.ColorFormat, pixels);
    }

    /// <inheritdoc />
    protected override RenderTarget? TryAcquireSurfaceTargetCore()
    {
        if (_surface is null || _surface.IsMinimized) return null;
        var (w, h) = _surface.PixelSize;
        if (w <= 0 || h <= 0) return null;
        if (_surfaceTarget == 0 || _surfaceSize != (w, h))
        {
            if (_surfaceTarget != 0) { _gl.Delete(_surfaceTarget); _gl.Delete(_surfaceColor); }
            _surfaceColor = NewId();
            _surfaceTarget = NewId();
            _gl.Texture(_surfaceColor, (int)TextureFormat.Rgba8Unorm, w, h, 1, default);
            _gl.Target(_surfaceTarget, _surfaceColor, w, h, -1);
            _surfaceSize = (w, h);
        }
        return new WebGlRenderTarget(this, new RenderTargetDescription(w, h, TextureFormat.Rgba8Unorm, Name: "surface"), _surfaceTarget, _surfaceColor, isSurface: true);
    }

    /// <inheritdoc />
    protected override void PresentCore(RenderTarget surfaceTarget)
    {
        _gl.Present(_surfaceTarget, _surfaceSize.W, _surfaceSize.H);
        SurfaceCopies++;
        ((WebGlRenderTarget)surfaceTarget).ExpireSurface();
    }

    /// <inheritdoc />
    protected override void DisposeCore(IReadOnlyList<Pipeline> builtIns, IReadOnlyList<Sampler> samplers)
    {
        foreach (var p in builtIns) ((WebGlPipeline)p).Destroy();
        foreach (var s in samplers) _gl.Delete(((WebGlSampler)s).Id);
        if (_spriteVertex != 0) _gl.Delete(_spriteVertex);
        if (_spriteFragment != 0) _gl.Delete(_spriteFragment);
        if (_surfaceTarget != 0) { _gl.Delete(_surfaceTarget); _gl.Delete(_surfaceColor); }
    }

    private int CompileShader(ShaderStage stage, ReadOnlySpan<byte> code)
    {
        int id = NewId();
        string log = _gl.Shader(id, (int)stage, Encoding.UTF8.GetString(code));
        if (log.Length > 0) throw new InvalidOperationException($"WebGL could not compile a {stage} shader: {log}");
        return id;
    }

    private int LoadBuiltInShader(string name, ShaderStage stage, ShaderResources resources)
    {
        // The built-ins are the desktop device's compiled sprite shaders, embedded; their GLSL ES is this device's.
        using var stream = typeof(WebGlDevice).Assembly.GetManifestResourceStream($"builtin/{name}{CompiledShader.FileExtension}")
                           ?? throw new InvalidOperationException($"missing embedded shader builtin/{name}{CompiledShader.FileExtension}");
        var bytes = new byte[stream.Length];
        stream.ReadExactly(bytes);
        var compiled = CompiledShader.Parse(bytes);
        if (compiled.Stage != stage || compiled.Resources != resources)
            throw new InvalidOperationException($"embedded {name} is a {compiled.Stage} shader with {compiled.Resources}; the built-in pipeline needs {stage} with {resources}");
        return CompileShader(stage, compiled.DescriptionFor(Capabilities).Code.Span);
    }

    private int LinkProgram(bool builtIn, int vertex, int fragment, VertexLayout layout, BlendState blend, DepthState depth, RasterState raster,
        ShaderResources vertexResources, ShaderResources fragmentResources)
    {
        int id = NewId();
        var state = ProgramState(builtIn, layout, blend, depth, raster, vertexResources, fragmentResources);
        string log = _gl.Program(id, vertex, fragment, state);
        // Linking checks the stages against each other: a mismatch fails here, never at draw.
        if (log.Length > 0) throw new InvalidOperationException($"WebGL could not link the pipeline's shaders: {log}");
        return id;
    }

    /// <summary>
    /// The fixed state webgl.js keeps with a program: built-in flag, blend (enabled, six factors and operations), depth
    /// (test, write, compare), raster (cull, front face), uniform blocks per stage and fragment samplers, then the vertex
    /// layout (stride, count, location/format/offset triples). Enum values are the contract's.
    /// </summary>
    internal static int[] ProgramState(bool builtIn, VertexLayout layout, BlendState blend, DepthState depth, RasterState raster,
        ShaderResources vertexResources, ShaderResources fragmentResources)
    {
        var state = new int[18 + 3 * layout.Attributes.Count];
        state[0] = builtIn ? 1 : 0;
        state[1] = blend != BlendState.Opaque ? 1 : 0;
        state[2] = (int)blend.SrcColor; state[3] = (int)blend.DstColor; state[4] = (int)blend.ColorOp;
        state[5] = (int)blend.SrcAlpha; state[6] = (int)blend.DstAlpha; state[7] = (int)blend.AlphaOp;
        state[8] = depth.Test ? 1 : 0; state[9] = depth.Write ? 1 : 0; state[10] = (int)depth.Compare;
        state[11] = (int)raster.Cull; state[12] = (int)raster.Front;
        state[13] = vertexResources.UniformBuffers; state[14] = fragmentResources.UniformBuffers; state[15] = fragmentResources.Samplers;
        state[16] = layout.Stride; state[17] = layout.Attributes.Count;
        for (int i = 0; i < layout.Attributes.Count; i++)
        {
            var a = layout.Attributes[i];
            state[18 + 3 * i] = a.Location; state[19 + 3 * i] = (int)a.Format; state[20 + 3 * i] = a.Offset;
        }
        return state;
    }

    // [JSImport] marshals spans it may write to; these are only read on the page's side.
    private static Span<byte> Writable(ReadOnlySpan<byte> data) => MemoryMarshal.CreateSpan(ref MemoryMarshal.GetReference(data), data.Length);

    // Deleting is valid after disposal too: the page's context outlives the device.
    internal void Delete(int id) => _gl.Delete(id);
}

/// <summary>The encoded form of a command list that webgl.js executes: an opcode, then its integers.</summary>
internal static class WebGlCommands
{
    public const int BeginPass = 1, EndPass = 2, SetViewport = 3, SetScissor = 4, SetPipeline = 5, SetTexture = 6, SetVertices = 7,
        SetIndices = 8, SetUniforms = 9, Draw = 10, DrawIndexed = 11, UpdateBuffer = 12, UpdateTexture = 13, GenerateMipmaps = 14;

    /// <summary>The most integers one command takes (BeginPass).</summary>
    private const int MaxCommandLength = 11;

    /// <summary>
    /// Encodes <paramref name="list"/> into <paramref name="buffer"/> (grown as needed) and returns its length;
    /// <paramref name="payloadLength"/> is how much of the list's payload the commands refer to.
    /// <list type="bullet">
    /// <item>BeginPass: target, colour load, clear r g b a (float bits), depth target (0 = none), depth load, clear depth (float bits)</item>
    /// <item>SetViewport, SetScissor: x y width height (rows from the top)</item>
    /// <item>SetPipeline: program; SetTexture: slot, texture, sampler; SetVertices: buffer; SetIndices: buffer, bytes per index</item>
    /// <item>SetUniforms: stage, slot, payload offset, length; Draw: count, instances, first; DrawIndexed: count, instances, first, base vertex</item>
    /// <item>UpdateBuffer: buffer, offset, payload offset, length; UpdateTexture: texture, x y width height, payload offset, length; GenerateMipmaps: texture</item>
    /// </list>
    /// </summary>
    public static int Encode(CommandList list, ref int[] buffer, out int payloadLength)
    {
        int n = 0;
        payloadLength = 0;
        foreach (ref readonly var c in list.Commands)
        {
            if (buffer.Length - n < MaxCommandLength) Array.Resize(ref buffer, Math.Max(buffer.Length * 2, n + MaxCommandLength));
            var b = buffer;
            switch (c.Kind)
            {
                case CommandKind.BeginPass:
                {
                    var color = c.Pass.Color;
                    b[n++] = BeginPass; b[n++] = ((WebGlRenderTarget)color.Target).Id; b[n++] = (int)color.Load;
                    b[n++] = BitConverter.SingleToInt32Bits(color.Clear.R); b[n++] = BitConverter.SingleToInt32Bits(color.Clear.G);
                    b[n++] = BitConverter.SingleToInt32Bits(color.Clear.B); b[n++] = BitConverter.SingleToInt32Bits(color.Clear.A);
                    if (c.Pass.Depth is { } depth)
                    {
                        b[n++] = ((WebGlRenderTarget)depth.Target).Id; b[n++] = (int)depth.Load; b[n++] = BitConverter.SingleToInt32Bits(depth.ClearDepth);
                    }
                    else { b[n++] = 0; b[n++] = 0; b[n++] = 0; }
                    break;
                }
                case CommandKind.EndPass: b[n++] = EndPass; break;
                case CommandKind.SetViewport:
                case CommandKind.SetScissor:
                    b[n++] = c.Kind == CommandKind.SetViewport ? SetViewport : SetScissor;
                    b[n++] = c.Rect.X; b[n++] = c.Rect.Y; b[n++] = c.Rect.Width; b[n++] = c.Rect.Height;
                    break;
                case CommandKind.SetPipeline: b[n++] = SetPipeline; b[n++] = ((WebGlPipeline)c.Resource!).Id; break;
                case CommandKind.SetTexture:
                    b[n++] = SetTexture; b[n++] = c.Slot; b[n++] = ((WebGlTexture)c.Resource!).Id; b[n++] = ((WebGlSampler)c.Sampler!).Id;
                    break;
                case CommandKind.SetVertices: b[n++] = SetVertices; b[n++] = ((WebGlBuffer)c.Resource!).Id; break;
                case CommandKind.SetIndices:
                    b[n++] = SetIndices; b[n++] = ((WebGlBuffer)c.Resource!).Id; b[n++] = c.IndexSize == IndexSize.Bits32 ? 4 : 2;
                    break;
                case CommandKind.SetUniforms:
                    b[n++] = SetUniforms; b[n++] = (int)c.Stage; b[n++] = c.Slot; b[n++] = c.PayloadOffset; b[n++] = c.PayloadLength;
                    break;
                case CommandKind.Draw: b[n++] = Draw; b[n++] = c.Count; b[n++] = c.Instances; b[n++] = c.First; break;
                case CommandKind.DrawIndexed:
                    b[n++] = DrawIndexed; b[n++] = c.Count; b[n++] = c.Instances; b[n++] = c.First; b[n++] = c.BaseVertex;
                    break;
                case CommandKind.UpdateBuffer:
                    b[n++] = UpdateBuffer; b[n++] = ((WebGlBuffer)c.Resource!).Id; b[n++] = c.First; b[n++] = c.PayloadOffset; b[n++] = c.PayloadLength;
                    break;
                case CommandKind.UpdateTexture:
                    b[n++] = UpdateTexture; b[n++] = ((WebGlTexture)c.Resource!).Id;
                    b[n++] = c.Rect.X; b[n++] = c.Rect.Y; b[n++] = c.Rect.Width; b[n++] = c.Rect.Height;
                    b[n++] = c.PayloadOffset; b[n++] = c.PayloadLength;
                    break;
                case CommandKind.GenerateMipmaps: b[n++] = GenerateMipmaps; b[n++] = ((WebGlTexture)c.Resource!).Id; break;
                default: throw new NotSupportedException(c.Kind.ToString());
            }
            if (c.PayloadLength > 0) payloadLength = Math.Max(payloadLength, c.PayloadOffset + c.PayloadLength);
        }
        return n;
    }
}

internal sealed class WebGlTexture(WebGlDevice device, in TextureDescription description, int id, WebGlRenderTarget? owner) : Texture(device, description)
{
    public int Id { get; } = id;
    public override RenderTarget? OwnerTarget => owner;
    protected override string? OwnedBy => owner is null ? null : "its render target";
    protected override void Release() { if (owner is null) ((WebGlDevice)Device).Delete(Id); }
    internal void ExpireOwned() => Expire();
}

internal sealed class WebGlRenderTarget : RenderTarget
{
    private readonly WebGlTexture? _color;

    public WebGlRenderTarget(WebGlDevice device, in RenderTargetDescription description, int id, int colorId, bool isSurface) : base(device, description, isSurface)
    {
        Id = id;
        ColorId = colorId;
        if (!isSurface) _color = new WebGlTexture(device, new TextureDescription(description.Width, description.Height, description.Format, Name: description.Name), colorId, this);
    }

    /// <summary>The framebuffer (and its depth buffer).</summary>
    public int Id { get; }

    /// <summary>The colour texture.</summary>
    public int ColorId { get; }

    public override Texture? Color => _color;
    protected override string? OwnedBy => IsSurface ? "its device until Present" : null;

    protected override void Release()
    {
        if (IsSurface) return; // the surface framebuffer belongs to the device
        _color?.ExpireOwned();
        var device = (WebGlDevice)Device;
        device.Delete(Id);
        device.Delete(ColorId);
    }

    internal void ExpireSurface() => Expire();
}

internal sealed class WebGlSampler(WebGlDevice device, in SamplerDescription description, int id) : Sampler(device, description)
{
    public int Id { get; } = id;
}

internal sealed class WebGlBuffer(WebGlDevice device, in BufferDescription description, int id) : GpuBuffer(device, description)
{
    public int Id { get; } = id;
    protected override void Release() => ((WebGlDevice)Device).Delete(Id);
}

internal sealed class WebGlShader(WebGlDevice device, in ShaderDescription description, int id) : Shader(device, description)
{
    public int Id { get; } = id;
    protected override void Release() => ((WebGlDevice)Device).Delete(Id);
}

internal sealed class WebGlPipeline(WebGlDevice device, BuiltInPipeline? kind, VertexLayout layout, BlendState blend, TextureFormat color,
    TextureFormat? depth, ShaderResources vertexResources, ShaderResources fragmentResources, int id)
    : Pipeline(device, kind, layout, blend, color, depth, vertexResources, fragmentResources)
{
    public int Id { get; } = id;
    protected override void Release() => ((WebGlDevice)Device).Delete(Id);
    internal void Destroy() => Expire();
}

/// <summary>A readback WebGL already finished: <c>readPixels</c> is synchronous.</summary>
internal sealed class WebGlReadback(RectI region, TextureFormat format, byte[] pixels) : ReadbackRequest(region, format)
{
    public override bool IsCompleted => true;
    public override void Wait() { }
    protected override byte[] Collect() => pixels;
}

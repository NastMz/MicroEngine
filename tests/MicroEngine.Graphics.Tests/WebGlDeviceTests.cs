using System.Text;
using MicroEngine.Conformance.Graphics;
using MicroEngine.Graphics.Devices;
using MicroEngine.Graphics.WebGL;
using MicroEngine.Platform;

namespace MicroEngine.Graphics.Tests;

/// <summary>
/// The browser tier-1 device's .NET half against a recorded page context: what it declares, what it asks the page
/// to create, and the encoded lists webgl.js executes. The page half runs only in browsers (web/tests).
/// </summary>
[TestClass]
public sealed class WebGlDeviceTests
{
    private sealed class RecordingContext(WebGlFacts? facts = null) : IWebGlContext
    {
        public readonly List<string> Calls = [];
        public readonly Dictionary<int, string> Sources = [];
        public int[] ProgramState = [];
        public int[] Commands = [];
        public byte[] Payload = [];
        public string ShaderLog = "";
        public byte Fill = 7;

        public WebGlFacts? Start() => facts;
        public void Texture(int id, int format, int width, int height, int levels, Span<byte> data) =>
            Calls.Add($"texture {id} {(TextureFormat)format} {width}x{height} levels {levels} data {data.Length}");
        public void Target(int id, int colorId, int width, int height, int depthFormat) =>
            Calls.Add($"target {id} color {colorId} {width}x{height} depth {(depthFormat < 0 ? "none" : ((TextureFormat)depthFormat).ToString())}");
        public void Sampler(int id, int min, int mag, int mip, int u, int v) => Calls.Add($"sampler {id}");
        public void Buffer(int id, int size, bool index) => Calls.Add($"buffer {id} {size} {(index ? "index" : "vertex")}");
        public string Shader(int id, int stage, string source)
        {
            Sources[id] = source;
            Calls.Add($"shader {id} {(ShaderStage)stage}");
            return ShaderLog;
        }
        public string Program(int id, int vertexId, int fragmentId, Span<int> state)
        {
            ProgramState = state.ToArray();
            Calls.Add($"program {id} {vertexId} {fragmentId}");
            return "";
        }
        public void Delete(int id) => Calls.Add($"delete {id}");
        public void Submit(Span<int> commands, Span<byte> payload)
        {
            Commands = commands.ToArray();
            Payload = payload.ToArray();
        }
        public void Read(int targetId, int x, int y, int width, int height, int format, Span<byte> destination)
        {
            Calls.Add($"read {targetId} {x},{y} {width}x{height} {(TextureFormat)format} into {destination.Length}");
            destination.Fill(Fill);
        }
        public void Present(int targetId, int width, int height) => Calls.Add($"present {targetId} {width}x{height}");
    }

    private sealed class PageSurface : ISurface
    {
        public nint NativeWindow => 1;
        public (int Width, int Height) PixelSize { get; set; } = (320, 180);
        public float PixelDensity => 1;
        public bool IsMinimized => false;
        public event Action? Resized { add { } remove { } }
        public event Action? Lost { add { } remove { } }
    }

    private static readonly WebGlFacts Desktop = new(16384, 65536, FloatTargets: true, "ANGLE (Test GPU)");

    private static WebGlDevice Create(RecordingContext gl, ISurface? surface = null) => new(gl, surface, new GraphicsDeviceOptions(PresentMode.Immediate));

    [TestMethod]
    public void Capabilities_AreTier1WebGl2_WithGlslEs_AndTheFormatsWebGl2Has()
    {
        using var device = Create(new RecordingContext(Desktop));
        var caps = device.Capabilities;
        Assert.AreEqual(("webgl2", GraphicsTier.Tier1, "webgl2", "ANGLE (Test GPU)"), (caps.Backend, caps.Tier, caps.ApiName, caps.Adapter));
        Assert.AreEqual(ShaderFormat.GlslEs, caps.ShaderFormats);
        Assert.AreEqual(WebGlDevice.DeclaredFeatures, caps.Features);
        Assert.AreEqual(16384, caps.Limits.MaxTextureSize);
        Assert.AreEqual(65536, caps.Limits.MaxUniformBytes);
        Assert.AreEqual(TextureUsage.Sampled | TextureUsage.RenderTarget, caps.Formats[TextureFormat.Rgba16Float]);
        Assert.IsFalse(caps.Formats.ContainsKey(TextureFormat.Bgra8Unorm), "WebGL 2 has no BGRA textures");
        Assert.IsFalse(caps.Formats.ContainsKey(TextureFormat.Bc7));
        Assert.AreEqual(TextureUsage.DepthStencil, caps.Formats[TextureFormat.D24UnormS8]);
    }

    [TestMethod]
    public void FloatRenderTargets_AreDeclaredOnlyWhereThePageOffersThem()
    {
        using var device = Create(new RecordingContext(Desktop with { FloatTargets = false }));
        Assert.AreEqual(TextureUsage.Sampled, device.Capabilities.Formats[TextureFormat.Rgba16Float]);
        Assert.ThrowsExactly<GraphicsCapabilityException>(() => device.CreateRenderTarget(new RenderTargetDescription(4, 4, TextureFormat.Rgba16Float)));
    }

    [TestMethod]
    public void APageWithoutWebGl2_RefusesTheDevice_SayingWhy()
    {
        var e = Assert.ThrowsExactly<NotSupportedException>(() => Create(new RecordingContext(facts: null)));
        Assert.Contains("WebGL 2", e.Message);
    }

    [TestMethod]
    public void Facts_ReadTheFormWebGlJsReturns()
    {
        Assert.AreEqual(new WebGlFacts(4096, 3584, false, "Adreno (TM) 650"), WebGlFacts.Parse("4096|3584|0|Adreno (TM) 650"));
        Assert.AreEqual(new WebGlFacts(8192, 16384, true, ""), WebGlFacts.Parse("8192|16384|1|"));
        Assert.IsNull(WebGlFacts.Parse(""), "an empty answer is a page without WebGL 2");
        Assert.ThrowsExactly<InvalidOperationException>(() => WebGlFacts.Parse("4096"));
    }

    [TestMethod]
    public void RenderTargets_AreAColourTextureAndAFramebuffer_WithTheirDepth()
    {
        var gl = new RecordingContext(Desktop);
        using var device = Create(gl);
        using var target = device.CreateRenderTarget(new RenderTargetDescription(64, 32, TextureFormat.Rgba8Unorm, TextureFormat.D24UnormS8));
        CollectionAssert.AreEqual(new[] { "texture 1 Rgba8Unorm 64x32 levels 1 data 0", "target 2 color 1 64x32 depth D24UnormS8" }, gl.Calls);
        target.Dispose();
        CollectionAssert.IsSubsetOf(new[] { "delete 2", "delete 1" }, gl.Calls);
    }

    [TestMethod]
    public void Shaders_AreGlslEsOnly_AndACompilerErrorNamesTheLog()
    {
        var gl = new RecordingContext(Desktop);
        using var device = Create(gl);
        Assert.ThrowsExactly<GraphicsCapabilityException>(() => device.CreateShader(ShaderFiles.Load("color.frag", ShaderFormat.SpirV)));
        using (device.CreateShader(ShaderFiles.Load("color.frag", ShaderFormat.GlslEs))) { }
        StringAssert.StartsWith(gl.Sources.Values.Single(), "#version 300 es");
        gl.ShaderLog = "ERROR: 0:3: 'x' : undeclared identifier";
        var e = Assert.ThrowsExactly<InvalidOperationException>(() => device.CreateShader(ShaderFiles.Load("color.frag", ShaderFormat.GlslEs)));
        Assert.Contains("undeclared identifier", e.Message);
    }

    [TestMethod]
    public void TheBuiltInPipeline_RunsTheEmbeddedSpriteShadersGlslEs()
    {
        var gl = new RecordingContext(Desktop);
        using var device = Create(gl);
        var pipeline = device.GetBuiltInPipeline(BuiltInPipeline.Textured, BlendState.AlphaPremultiplied, TextureFormat.Rgba8Unorm);
        Assert.AreEqual(2, gl.Sources.Count);
        Assert.IsTrue(gl.Sources.Values.All(s => s.StartsWith("#version 300 es", StringComparison.Ordinal)));
        Assert.IsTrue(gl.Sources.Values.Any(s => s.Contains("uniform vec4 me_v0[4];", StringComparison.Ordinal)), "the projection is the vertex stage's slot 0");
        Assert.AreEqual(1, gl.ProgramState[0], "the page uploads the built-in projection itself");
        Assert.AreEqual(1, gl.ProgramState[1], "premultiplied alpha blends");
        Assert.AreEqual(VertexLayout.Vertex2D.Stride, gl.ProgramState[16]);
        Assert.AreEqual(default, pipeline.VertexResources, "callers see no uniforms");
    }

    [TestMethod]
    public void ProgramState_CarriesBlendDepthRasterAndTheLayout()
    {
        var state = WebGlDevice.ProgramState(false, MeshVertex.Layout, BlendState.Opaque, new DepthState(true, true, CompareOp.LessOrEqual),
            new RasterState(CullMode.Back, FrontFace.Clockwise), new ShaderResources(UniformBuffers: 1), new ShaderResources(Samplers: 2, UniformBuffers: 1));
        CollectionAssert.AreEqual(new[]
        {
            0, 0, (int)BlendFactor.One, (int)BlendFactor.Zero, (int)BlendOp.Add, (int)BlendFactor.One, (int)BlendFactor.Zero, (int)BlendOp.Add,
            1, 1, (int)CompareOp.LessOrEqual, (int)CullMode.Back, (int)FrontFace.Clockwise, 1, 1, 2,
            28, 2, 0, (int)VertexFormat.Float3, 0, 1, (int)VertexFormat.Float4, 12,
        }, state);
    }

    [TestMethod]
    public void AList_IsEncodedInRecordingOrder_WithItsPayload()
    {
        var gl = new RecordingContext(Desktop);
        using var device = Create(gl);
        using var texture = device.CreateTexture(new TextureDescription(2, 2), new byte[16]);
        using var target = device.CreateRenderTarget(new RenderTargetDescription(8, 8));
        using var vertices = device.CreateBuffer(new BufferDescription(4 * Vertex2D.SizeInBytes, BufferUsage.Vertex));
        using var indices = device.CreateBuffer(new BufferDescription(12, BufferUsage.Index));
        var sampler = device.GetSampler(new SamplerDescription());
        using var vertex = device.CreateShader(ShaderFiles.Load("pixel.vert", ShaderFormat.GlslEs));
        using var fragment = device.CreateShader(ShaderFiles.Load("grayscale.frag", ShaderFormat.GlslEs));
        using var pipeline = device.CreatePipeline(new PipelineDescription(vertex, fragment, VertexLayout.Vertex2D, BlendState.Opaque,
            DepthState.None, new RasterState(), TextureFormat.Rgba8Unorm, null));
        var ids = (Texture: Id(gl, "texture 1"), Target: 3, Vertices: 4, Indices: 5);

        var list = device.BeginCommands();
        list.UpdateBuffer(indices, 0, new byte[] { 0, 0, 1, 0, 2, 0, 2, 0, 3, 0, 0, 0 });
        list.BeginPass(new PassDescription(new ColorAttachment(target, LoadOp.Clear, Clear: new ColorF(1, 0.5f, 0, 1))));
        list.SetViewport(new RectI(1, 2, 3, 4));
        list.SetPipeline(pipeline);
        list.SetTexture(0, texture, sampler);
        list.SetVertices(vertices);
        list.SetIndices(indices);
        list.SetUniforms(ShaderStage.Vertex, 0, new byte[64]);
        list.SetUniforms(ShaderStage.Fragment, 0, new byte[] { 1, 2, 3, 4 });
        list.DrawIndexed(6, firstIndex: 0, baseVertex: 1);
        list.EndPass();
        device.Submit(list);

        int samplerId = gl.Calls.Where(c => c.StartsWith("sampler ", StringComparison.Ordinal)).Select(c => int.Parse(c.Split(' ')[1])).Single();
        int programId = gl.Calls.Where(c => c.StartsWith("program ", StringComparison.Ordinal)).Select(c => int.Parse(c.Split(' ')[1])).Single();
        static int F(float f) => BitConverter.SingleToInt32Bits(f);
        CollectionAssert.AreEqual(new[]
        {
            WebGlCommands.UpdateBuffer, ids.Indices, 0, 0, 12,
            WebGlCommands.BeginPass, ids.Target, (int)LoadOp.Clear, F(1), F(0.5f), F(0), F(1), 0, 0, 0,
            WebGlCommands.SetViewport, 1, 2, 3, 4,
            WebGlCommands.SetPipeline, programId,
            WebGlCommands.SetTexture, 0, ids.Texture, samplerId,
            WebGlCommands.SetVertices, ids.Vertices,
            WebGlCommands.SetIndices, ids.Indices, 2,
            WebGlCommands.SetUniforms, (int)ShaderStage.Vertex, 0, 12, 64,
            WebGlCommands.SetUniforms, (int)ShaderStage.Fragment, 0, 76, 4,
            WebGlCommands.DrawIndexed, 6, 1, 0, 1,
            WebGlCommands.EndPass,
        }, gl.Commands);
        CollectionAssert.AreEqual((byte[])[0, 0, 1, 0, 2, 0, 2, 0, 3, 0, 0, 0, .. new byte[64], 1, 2, 3, 4], gl.Payload);
    }

    private static int Id(RecordingContext gl, string prefix) => int.Parse(gl.Calls.First(c => c.StartsWith(prefix, StringComparison.Ordinal)).Split(' ')[1]);

    [TestMethod]
    public void Readback_IsSynchronous_PackedInTheTargetsFormat()
    {
        var gl = new RecordingContext(Desktop);
        using var device = Create(gl);
        using var target = device.CreateRenderTarget(new RenderTargetDescription(8, 8, TextureFormat.Rg8Unorm));
        var request = device.ReadPixels(target, new RectI(1, 2, 3, 2));
        Assert.IsTrue(request.IsCompleted);
        Assert.AreEqual(3 * 2 * 2, request.Pixels.Length);
        Assert.IsTrue(request.Pixels.ToArray().All(b => b == 7));
        Assert.AreEqual("read 2 1,2 3x2 Rg8Unorm into 12", gl.Calls[^1]);
    }

    [TestMethod]
    public void TheSurface_FollowsTheCanvasSize_AndPresentShowsIt()
    {
        var gl = new RecordingContext(Desktop);
        var surface = new PageSurface();
        using var device = Create(gl, surface);
        Assert.IsTrue(device.TryAcquireSurfaceTarget(out var first));
        Assert.AreEqual((320, 180, TextureFormat.Rgba8Unorm), (first.Width, first.Height, first.ColorFormat));
        device.Present();
        Assert.AreEqual("present 2 320x180", gl.Calls[^1]);
        Assert.AreEqual(1, device.SurfaceCopies);

        surface.PixelSize = (640, 360);
        int before = gl.Calls.Count;
        Assert.IsTrue(device.TryAcquireSurfaceTarget(out var second));
        Assert.AreEqual((640, 360), (second.Width, second.Height));
        CollectionAssert.AreEqual(new[] { "delete 2", "delete 1", "texture 3 Rgba8Unorm 640x360 levels 1 data 0", "target 4 color 3 640x360 depth none" },
            gl.Calls.Skip(before).ToArray());
        device.Present();
    }

    [TestMethod]
    public void TheSuitesShaders_CarryTheGlslEsTheDeviceNeeds()
    {
        foreach (var name in new[] { "mesh.vert", "color.frag", "pixel.vert", "palette.frag", "grayscale.frag" })
        {
            var source = Encoding.UTF8.GetString(ShaderFiles.Load(name, ShaderFormat.GlslEs).Code.Span);
            StringAssert.StartsWith(source, "#version 300 es", name);
        }
    }
}

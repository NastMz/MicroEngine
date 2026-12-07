using MicroEngine.Graphics.Devices;

namespace MicroEngine.Cli.Tests;

/// <summary>
/// `microengine shaders`: the repository's own shaders (the SDL_GPU device's built-ins, the conformance suite's and the
/// samples') are committed as compiled .shader files, and compiling their HLSL again with this tool gives the same
/// content; a compilation error names the file; the tool carries the DXC it runs, the same release on every desktop system.
/// </summary>
[TestClass]
public sealed class ShadersTests
{
    private static string Repository()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "MicroEngine.slnx"))) return dir.FullName;
        throw new InvalidOperationException("MicroEngine.slnx not found above the test output");
    }

    /// <summary>Every folder of HLSL shaders in the repository and where its compiled files live.</summary>
    public static IEnumerable<object[]> ShaderFolders()
    {
        var root = Repository();
        foreach (var folder in Directory.GetDirectories(root, "Shaders", SearchOption.AllDirectories))
        {
            if (folder.Contains($"{Path.DirectorySeparatorChar}experiments{Path.DirectorySeparatorChar}") || folder.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                || folder.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") || !Directory.EnumerateFiles(folder, "*.hlsl").Any()) continue;
            var compiled = Path.Combine(folder, "compiled");
            yield return [Path.GetRelativePath(root, folder), Directory.Exists(compiled) ? Path.GetRelativePath(root, compiled) : Path.GetRelativePath(root, Path.Combine(folder, "..", "Content", "shaders"))];
        }
    }

    [TestMethod]
    public void TheRepositoryHasShaderFoldersToCheck()
    {
        var folders = ShaderFolders().Select(f => (string)f[0]).ToList();
        Assert.IsTrue(folders.Any(f => f.Contains("MicroEngine.Graphics.SdlGpu")), string.Join(", ", folders));
        Assert.IsTrue(folders.Any(f => f.Contains("Shared")), string.Join(", ", folders));
    }

    [TestMethod]
    [DynamicData(nameof(ShaderFolders))]
    public void CommittedShaders_AreWhatTheirHlslCompilesTo(string source, string output)
    {
        var root = Repository();
        var result = Shaders.Compile(Path.Combine(root, source), Path.Combine(root, output), check: true);
        Assert.IsEmpty(result.Written, $"out of date (run microengine shaders --source {source} --out {output}): {string.Join(", ", result.Written)}");
        Assert.IsNotEmpty(result.Unchanged);
        foreach (var file in result.Unchanged)
        {
            var shader = CompiledShader.Parse(File.ReadAllBytes(file));
            Assert.AreEqual(ShaderFormat.Dxil | ShaderFormat.SpirV | ShaderFormat.Msl | ShaderFormat.GlslEs, shader.Formats, file);
            Assert.IsTrue(shader.TryGetCode(ShaderFormat.Msl, out var msl) && msl.EntryPoint == "main0", "SPIRV-Cross names the MSL entry point main0");
        }
    }

    [TestMethod]
    public void Compile_ReflectsResourceCountsAndStage()
    {
        var root = Repository();
        var palette = Shaders.CompileFile(Path.Combine(root, "tests", "Shared", "Graphics", "Shaders", "palette.frag.hlsl"));
        Assert.AreEqual(ShaderStage.Fragment, palette.Stage);
        Assert.AreEqual(new ShaderResources(Samplers: 2), palette.Resources);
        var grayscale = Shaders.CompileFile(Path.Combine(root, "tests", "Shared", "Graphics", "Shaders", "grayscale.frag.hlsl"));
        Assert.AreEqual(new ShaderResources(Samplers: 1, UniformBuffers: 1), grayscale.Resources);
        var vertex = Shaders.CompileFile(Path.Combine(root, "tests", "Shared", "Graphics", "Shaders", "pixel.vert.hlsl"));
        Assert.AreEqual(ShaderStage.Vertex, vertex.Stage);
        Assert.AreEqual(new ShaderResources(UniformBuffers: 1), vertex.Resources);
    }

    [TestMethod]
    public void Compile_ReflectsTheNamesPlacesAndSizesOfEveryParameter()
    {
        var scratch = Directory.CreateTempSubdirectory("microengine-shaders-test-");
        try
        {
            // A block whose HLSL packing differs from std140: Direction (a float3) follows Time in the same 16 bytes.
            string file = Path.Combine(scratch.FullName, "named.frag.hlsl");
            File.WriteAllText(file, """
                Texture2D<float4> Scene : register(t0, space2);
                SamplerState SceneSampler : register(s0, space2);
                Texture2D<float4> Glow : register(t1, space2);
                SamplerState GlowSampler : register(s1, space2);
                cbuffer Look : register(b0, space3)
                {
                    float4 Tint;
                    float Time;
                    float3 Direction;
                    float2 Step;
                    float4x4 Colours;
                };
                struct Input { float2 TexCoord : TEXCOORD0; float4 Color : TEXCOORD1; };
                float4 main(Input input) : SV_Target0
                {
                    float4 c = Scene.Sample(SceneSampler, input.TexCoord + Step * Time) + Glow.Sample(GlowSampler, input.TexCoord) * Direction.x;
                    return mul(Colours, c) * Tint * input.Color;
                }

                """);
            var reflection = Shaders.CompileFile(file).Reflection;
            Assert.IsNotNull(reflection);
            Assert.HasCount(1, reflection.Blocks);
            var block = reflection.Blocks[0];
            Assert.AreEqual(("Look", 0, 112), (block.Name, block.Slot, block.Size), "the block's size is a multiple of 16, as Direct3D lays it out");
            CollectionAssert.AreEqual(new[]
            {
                new ShaderUniform("Tint", 0, 16), new ShaderUniform("Time", 16, 4), new ShaderUniform("Direction", 20, 12),
                new ShaderUniform("Step", 32, 8), new ShaderUniform("Colours", 48, 64),
            }, block.Uniforms.ToArray(), string.Join(", ", block.Uniforms));
            CollectionAssert.AreEqual(new[] { new ShaderTextureSlot("Scene", 0), new ShaderTextureSlot("Glow", 1) }, reflection.Textures.ToArray());
        }
        finally { scratch.Delete(recursive: true); }
    }

    [TestMethod]
    public void Compile_WritesGlslEsWithTheWebGlDevicesConventions()
    {
        var scratch = Directory.CreateTempSubdirectory("microengine-shaders-test-");
        try
        {
            // Direct3D packing that std140 would lay out differently (Direction shares Time's row), two textures and a matrix.
            string fragment = Path.Combine(scratch.FullName, "look.frag.hlsl");
            File.WriteAllText(fragment, """
                Texture2D<float4> Scene : register(t0, space2);
                SamplerState SceneSampler : register(s0, space2);
                Texture2D<float4> Glow : register(t1, space2);
                SamplerState GlowSampler : register(s1, space2);
                cbuffer Look : register(b0, space3) { float4 Tint; float Time; float3 Direction; float4x4 Colours; };
                struct Input { float2 TexCoord : TEXCOORD0; float4 Color : TEXCOORD1; };
                float4 main(Input input) : SV_Target0
                {
                    float4 c = Scene.Sample(SceneSampler, input.TexCoord * Time) + Glow.Sample(GlowSampler, input.TexCoord) * Direction.x;
                    return mul(Colours, c) * Tint * input.Color;
                }

                """);
            var shader = Shaders.CompileFile(fragment);
            Assert.IsTrue(shader.TryGetCode(ShaderFormat.GlslEs, out var code));
            Assert.AreEqual("main", code.EntryPoint);
            string glsl = System.Text.Encoding.UTF8.GetString(code.Bytes.Span);
            StringAssert.StartsWith(glsl, "#version 300 es");
            // 96 bytes in Direct3D's packing: six rows, read from the reflection's offsets, not from std140's.
            StringAssert.Contains(glsl, "uniform vec4 me_f0[6];");
            StringAssert.Contains(glsl, "uniform highp sampler2D me_t0;");
            StringAssert.Contains(glsl, "uniform highp sampler2D me_t1;");
            StringAssert.Contains(glsl, "in vec2 me_io0;");
            StringAssert.Contains(glsl, "in vec4 me_io1;");
            Assert.DoesNotContain("SceneSampler", glsl, "textures and samplers are combined and named by slot");

            var vertex = Shaders.CompileFile(Path.Combine(Repository(), "src", "MicroEngine.Graphics.SdlGpu", "Shaders", "sprite.vert.hlsl"));
            Assert.IsTrue(vertex.TryGetCode(ShaderFormat.GlslEs, out var vertexCode));
            string vertexGlsl = System.Text.Encoding.UTF8.GetString(vertexCode.Bytes.Span);
            StringAssert.Contains(vertexGlsl, "uniform vec4 me_v0[4];");
            StringAssert.Contains(vertexGlsl, "out vec2 me_io0;");
            StringAssert.Contains(vertexGlsl, "layout(location = 0) in vec2");
            StringAssert.Contains(vertexGlsl, "gl_Position.z = 2.0 * gl_Position.z - gl_Position.w;", "depth from [0, 1] to [-1, 1]");
            StringAssert.Contains(vertexGlsl, "gl_Position.y = -gl_Position.y;", "row 0 of every framebuffer object is the target's top");
        }
        finally { scratch.Delete(recursive: true); }
    }

    [TestMethod]
    public void Compile_AnHlslError_FailsNamingTheFileAndWritesNothing()
    {
        var scratch = Directory.CreateTempSubdirectory("microengine-shaders-test-");
        try
        {
            File.WriteAllText(Path.Combine(scratch.FullName, "broken.frag.hlsl"), "float4 main() : SV_Target0 { return undefinedThing; }\n");
            var output = Path.Combine(scratch.FullName, "out");
            var e = Assert.ThrowsExactly<CliException>(() => Shaders.Compile(scratch.FullName, output, check: false));
            Assert.Contains("broken.frag.hlsl", e.Message);
            Assert.Contains("undefinedThing", e.Message);
            Assert.IsFalse(Directory.Exists(output) && Directory.EnumerateFiles(output).Any(), "nothing written");
        }
        finally { scratch.Delete(recursive: true); }
    }

    [TestMethod]
    public void TheToolCarriesTheSameDxcOnEverySystem()
    {
        if (Environment.GetEnvironmentVariable("MICROENGINE_DXC") is { Length: > 0 }) Assert.Inconclusive("MICROENGINE_DXC names another dxc");
        CollectionAssert.Contains(Shaders.Runtimes.ToList(), Shaders.Runtime, "the test machines are systems the tool supports");
        string dxc = Shaders.LocateDxc();
        Assert.StartsWith(Path.GetFullPath(AppContext.BaseDirectory), Path.GetFullPath(dxc), "the tool's own DXC, next to it");
        // The fixed version of DXC's sources (natives/dxc): every system names the compiler the same way in the DXIL.
        // `dxc --version` cannot show it outside Windows (DXC reads it from the DLL's version resource there), so the
        // DXIL's own compiler identity is read.
        var scratch = Directory.CreateTempSubdirectory("microengine-dxc-ident-");
        try
        {
            File.WriteAllText(Path.Combine(scratch.FullName, "ident.frag.hlsl"), "float4 main() : SV_Target0 { return 1; }\n");
            string disassembly = Shaders.Dxc("-T ps_6_0 -E main ident.frag.hlsl", scratch.FullName);
            Assert.Contains("\"dxcoob 1.8.2505.0\"", disassembly);
        }
        finally { scratch.Delete(recursive: true); }
    }
}

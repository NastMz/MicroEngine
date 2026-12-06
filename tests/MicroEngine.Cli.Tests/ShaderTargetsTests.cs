using System.Text;
using MicroEngine.Graphics.Devices;
using MicroEngine.Shaders;

namespace MicroEngine.Cli.Tests;

/// <summary>
/// `microengine shaders --targets`: the platforms a game ships on decide the code formats each file carries, and WebGL
/// 2's limits hold graphs and hand-written HLSL alike only when web browsers are a target.
/// </summary>
[TestClass]
public sealed class ShaderTargetsTests
{
    [TestMethod]
    public void ParseTargets_ReadsNamesInAnyCaseSeparatedByCommasOrSemicolons()
    {
        Assert.AreEqual(ShaderTargets.Windows | ShaderTargets.Browser, Shaders.ParseTargets("Windows, browser"));
        Assert.AreEqual(ShaderTargets.Linux | ShaderTargets.Android | ShaderTargets.IOS | ShaderTargets.MacOS, Shaders.ParseTargets("linux;android;IOS;macos"));
        Assert.AreEqual(ShaderTargets.Browser, Shaders.ParseTargets("web"));
        Assert.AreEqual(ShaderTargets.All, Shaders.ParseTargets("all"));
    }

    [TestMethod]
    public void ParseTargets_AnUnknownNameOrNone_IsRefusedWithTheNames()
    {
        var unknown = Assert.ThrowsExactly<CliException>(() => Shaders.ParseTargets("windows,playstation"));
        Assert.AreEqual(2, unknown.ExitCode);
        Assert.Contains("'playstation'", unknown.Message);
        Assert.Contains(Shaders.TargetNames, unknown.Message);
        Assert.AreEqual(2, Assert.ThrowsExactly<CliException>(() => Shaders.ParseTargets(" ; ")).ExitCode);
    }

    [TestMethod]
    public void FormatsFor_GivesTheFormatsEachPlatformsGraphicsApiRuns()
    {
        Assert.AreEqual(ShaderFormat.Dxil | ShaderFormat.SpirV, Shaders.FormatsFor(ShaderTargets.Windows));
        Assert.AreEqual(ShaderFormat.SpirV, Shaders.FormatsFor(ShaderTargets.Linux | ShaderTargets.Android));
        Assert.AreEqual(ShaderFormat.Msl, Shaders.FormatsFor(ShaderTargets.MacOS | ShaderTargets.IOS));
        Assert.AreEqual(ShaderFormat.GlslEs, Shaders.FormatsFor(ShaderTargets.Browser));
        Assert.AreEqual(Shaders.AllFormats, Shaders.FormatsFor(ShaderTargets.All));
        Assert.ThrowsExactly<CliException>(() => Shaders.FormatsFor(ShaderTargets.None));
    }

    /// <summary>A fragment shader that samples <paramref name="textures"/> textures and reads <paramref name="vectors"/> float4 parameters.</summary>
    private static string Hlsl(int textures, int vectors)
    {
        var code = new StringBuilder();
        code.AppendLine($"cbuffer Parameters : register(b0, space3) {{ float4 Values[{vectors}]; }};");
        for (int i = 0; i < textures; i++)
            code.AppendLine($"Texture2D T{i} : register(t{i}, space2); SamplerState S{i} : register(s{i}, space2);");
        code.AppendLine("struct Input { float2 UV : TEXCOORD0; float4 Color : TEXCOORD1; };");
        code.AppendLine("float4 main(Input input) : SV_Target0 {");
        code.AppendLine($"    float4 sum = Values[{vectors - 1}];");
        for (int i = 0; i < textures; i++) code.AppendLine($"    sum += T{i}.Sample(S{i}, input.UV);");
        code.AppendLine("    return sum * input.Color; }");
        return code.ToString();
    }

    private static T InScratch<T>(Func<string, T> body)
    {
        var scratch = Directory.CreateTempSubdirectory("microengine-shader-targets-test-");
        try { return body(scratch.FullName); }
        finally { scratch.Delete(recursive: true); }
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Compile_WritesOnlyTheTargetsFormats_AndEveryFormatWithoutTargets()
    {
        var formats = InScratch(dir =>
        {
            File.WriteAllText(Path.Combine(dir, "tint.frag.hlsl"), Hlsl(1, 1));
            ShaderFormat Compiled(ShaderTargets? targets)
            {
                string output = Path.Combine(dir, "out-" + targets);
                if (targets is { } t) Shaders.Compile(dir, output, check: false, targets: t);
                else Shaders.Compile(dir, output, check: false);
                return CompiledShader.Parse(File.ReadAllBytes(Path.Combine(output, "tint.frag.shader"))).Formats;
            }
            return (Compiled(ShaderTargets.Windows), Compiled(ShaderTargets.Browser | ShaderTargets.Android), Compiled(ShaderTargets.IOS), Compiled(null));
        });
        Assert.AreEqual(ShaderFormat.Dxil | ShaderFormat.SpirV, formats.Item1);
        Assert.AreEqual(ShaderFormat.GlslEs | ShaderFormat.SpirV, formats.Item2);
        Assert.AreEqual(ShaderFormat.Msl, formats.Item3);
        Assert.AreEqual(Shaders.AllFormats, formats.Item4);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow(17, 1, "17 textures", DisplayName = "textures")]
    [DataRow(1, 225, "225 16-byte vectors", DisplayName = "parameters")]
    public void Compile_HandWrittenHlslOverWebGl2sLimits_FailsForBrowsersOnly(int textures, int vectors, string said)
    {
        var (elsewhere, browser) = InScratch(dir =>
        {
            File.WriteAllText(Path.Combine(dir, "heavy.frag.hlsl"), Hlsl(textures, vectors));
            var written = Shaders.Compile(dir, Path.Combine(dir, "desktop"), check: false, targets: ShaderTargets.All & ~ShaderTargets.Browser).Written.Count;
            var e = Assert.ThrowsExactly<CliException>(() => Shaders.Compile(dir, Path.Combine(dir, "web"), check: false, targets: ShaderTargets.Windows | ShaderTargets.Browser));
            return (written, e);
        });
        Assert.AreEqual(1, elsewhere);
        Assert.AreEqual(1, browser.ExitCode);
        Assert.Contains("heavy.frag.hlsl", browser.Message);
        Assert.Contains(said, browser.Message);
        Assert.Contains("web browsers", browser.Message);
        Assert.Contains("leave browser out of the shader targets", browser.Message);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Compile_AGraphWithNodesBrowsersCannotRun_CompilesForTheOtherPlatformsOnly()
    {
        // An outline: the texel one pixel to the right, found by the texture's size, edged with a fine derivative.
        var graph = ShaderGraphBuilder.Fragment("outline", g =>
        {
            var texture = g.MainTexture;
            var pixel = g.UV * texture.Size();
            var right = texture.Load(pixel + new System.Numerics.Vector2(1, 0));
            var edge = ShaderMath.Abs(ShaderMath.DdxFine(right.A)) + ShaderMath.Abs(ShaderMath.DdyCoarse(right.A));
            return texture.Sample(g.UV) + right * edge;
        });
        var (shader, browser) = InScratch(dir =>
        {
            File.WriteAllText(Path.Combine(dir, "outline" + ShaderGraphFormat.FileExtension), ShaderGraphFormat.Write(graph));
            Shaders.Compile(dir, Path.Combine(dir, "native"), check: false, targets: ShaderTargets.Windows | ShaderTargets.Linux | ShaderTargets.MacOS);
            var compiled = CompiledShader.Parse(File.ReadAllBytes(Path.Combine(dir, "native", "outline.frag.shader")));
            var e = Assert.ThrowsExactly<CliException>(() => Shaders.Compile(dir, Path.Combine(dir, "web"), check: false, targets: ShaderTargets.Windows | ShaderTargets.Browser));
            return (compiled, e);
        });
        Assert.AreEqual(ShaderFormat.Dxil | ShaderFormat.SpirV | ShaderFormat.Msl, shader.Formats);
        Assert.Contains(ShaderGraphCodes.UnsupportedTarget, browser.Message);
        foreach (var type in new[] { "texture.size", "texture.load", "derivative.ddx-fine", "derivative.ddy-coarse" })
            Assert.Contains(type, browser.Message);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Compile_AGraphOverWebGl2sLimits_FailsForBrowsersOnly()
    {
        var graph = ShaderGraphBuilder.Fragment("many-textures", g =>
        {
            var color = g.VertexColor;
            for (int i = 0; i < 16; i++) color *= g.Texture("T" + i).Sample(g.UV);
            return color;
        });
        var (elsewhere, browser) = InScratch(dir =>
        {
            File.WriteAllText(Path.Combine(dir, "many-textures" + ShaderGraphFormat.FileExtension), ShaderGraphFormat.Write(graph));
            var written = Shaders.Compile(dir, Path.Combine(dir, "desktop"), check: false, targets: ShaderTargets.Windows | ShaderTargets.Linux).Written.Count;
            var e = Assert.ThrowsExactly<CliException>(() => Shaders.Compile(dir, Path.Combine(dir, "web"), check: false, targets: ShaderTargets.Browser));
            return (written, e);
        });
        Assert.AreEqual(1, elsewhere);
        Assert.Contains(ShaderGraphCodes.BackendLimit, browser.Message);
        Assert.Contains("web browsers", browser.Message);
    }
}

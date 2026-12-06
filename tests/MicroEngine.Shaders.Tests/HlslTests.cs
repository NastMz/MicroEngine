namespace MicroEngine.Shaders.Tests;

/// <summary>The HLSL a graph generates: what it declares for the material and that it is the same every time.</summary>
[TestClass]
public sealed class HlslTests
{
    [TestMethod]
    public void ATint_DeclaresItsParameterAndTheDrawsTexture()
    {
        string hlsl = ShaderGraphHlsl.Generate(ValidationTests.Tint());
        Assert.Contains("float4 main(Input input) : SV_Target0", hlsl);
        Assert.Contains("register(t0, space2)", hlsl);
        Assert.Contains("register(b0, space3)", hlsl);
        Assert.Contains("float4 Tint;", hlsl);
        Assert.AreEqual("tint.frag.hlsl", ShaderGraphHlsl.FileName(ValidationTests.Tint()));
    }

    [TestMethod]
    public void Generating_IsDeterministic()
    {
        Assert.AreEqual(ShaderGraphHlsl.Generate(ValidationTests.Tint()), ShaderGraphHlsl.Generate(ValidationTests.Tint()));
    }

    [TestMethod]
    public void ATextureParameterNothingReads_IsNotDeclared()
    {
        var graph = ValidationTests.Tint();
        graph.Parameters.Add(new ShaderGraphParameter("Unused", ShaderType.Texture2D));
        Assert.DoesNotContain("Unused", ShaderGraphHlsl.Generate(graph));
    }

    [TestMethod]
    public void ATextureParameter_TakesTheSlotAfterTheDrawsTexture()
    {
        var graph = ShaderGraphBuilder.Fragment("mask", g => g.MainTexture.Sample(g.UV) * g.Texture("Mask").Sample(g.UV).A);
        string hlsl = ShaderGraphHlsl.Generate(graph);
        Assert.Contains("Texture2D<float4> Mask : register(t1, space2)", hlsl);
    }

    [TestMethod]
    public void AGraphThatDoesNotUseTheDrawsTexture_StillBindsItInSlotZero()
    {
        // The batcher binds the draw's texture to slot 0 and material textures after it, so slot 0 must stay declared.
        var graph = ShaderGraphBuilder.Fragment("mask-only", g => g.Texture("Mask").Sample(g.UV));
        string hlsl = ShaderGraphHlsl.Generate(graph);
        Assert.Contains("register(t0, space2)", hlsl);
        Assert.Contains("Texture2D<float4> Mask : register(t1, space2)", hlsl);
    }

    [TestMethod]
    public void AnAlphaClip_Clips()
    {
        var graph = ShaderGraphBuilder.Fragment("cut", g =>
        {
            g.AlphaClip(g.Float("Threshold", 0.5f));
            return g.MainTexture.Sample(g.UV);
        });
        Assert.Contains("clip(", ShaderGraphHlsl.Generate(graph));
    }

    [TestMethod]
    public void AGraphWithErrors_GeneratesNothing()
    {
        var graph = ValidationTests.Tint();
        graph.Outputs.Clear();
        var e = Assert.ThrowsExactly<ShaderGraphException>(() => ShaderGraphHlsl.Generate(graph));
        Assert.IsTrue(e.Diagnostics.Any(d => d.Code == ShaderGraphCodes.MissingOutputLink));
    }

    [TestMethod]
    public void EveryNodeType_HasADescriptionAndACategory()
    {
        foreach (var type in ShaderNodes.All)
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(type.Description), type.Id);
            Assert.IsFalse(string.IsNullOrWhiteSpace(type.Category), type.Id);
            Assert.AreSame(type, ShaderNodes.Find(type.Id));
        }
        Assert.IsGreaterThan(120, ShaderNodes.All.Count);
    }
}

using System.Numerics;
using static MicroEngine.Shaders.ShaderMath;

namespace MicroEngine.Shaders.Tests;

/// <summary>The fluent builder: the graph it makes, what it declares, and its mistakes reported early.</summary>
[TestClass]
public sealed class BuilderTests
{
    [TestMethod]
    public void ATint_BuildsTheSameGraphAsByHand()
    {
        var graph = ShaderGraphBuilder.Fragment("tint", g => g.MainTexture.Sample(g.UV) * g.Color("Tint", Vector4.One));
        Assert.IsEmpty(graph.Validate());
        var tint = graph.Parameters.Single();
        Assert.AreEqual(("Tint", ShaderType.Float4, true), (tint.Name, tint.Type, tint.IsColor));
        CollectionAssert.AreEqual(new[] { 1f, 1, 1, 1 }, tint.Default);
        Assert.AreEqual(ShaderType.Float4, graph.TypeOf(graph.Outputs["color"].Link!.Value.Node));
    }

    [TestMethod]
    public void ARichGraph_Validates()
    {
        var graph = ShaderGraphBuilder.Fragment("dissolve", g =>
        {
            var uv = g.UV;
            var noise = FractalNoise(uv, g.Float("Scale", 6, 1, 32), octaves: 5);
            var edge = Smoothstep(g.Float("Amount", 0.5f), g.Float("Amount") + 0.05f, noise);
            var wave = Sin(g.Time * 4f) * 0.5f + 0.5f;
            var sprite = g.MainTexture.Sample(Twirl(uv, new Vector2(0.5f, 0.5f), wave));
            var burn = Gradient(edge, "0:#ff4000ff 1:#ffffff00");
            var rgb = Lerp(burn.RGB * sprite.A, sprite.RGB, edge);
            g.AlphaClip(Select<ShaderFloat>(noise > 0.1f, 0f, 1f));
            return Float4(Saturation(rgb, 1.2f), sprite.A) * g.VertexColor.A;
        });
        Assert.IsEmpty(graph.Validate().Where(d => d.IsError), string.Join("\n", graph.Validate()));
        CollectionAssert.AreEqual(new[] { "Scale", "Amount", "Time" }, graph.MaterialParameters().Select(p => p.Name).ToArray());
        Assert.IsTrue(graph.Outputs.ContainsKey("alpha-clip"));
        Assert.AreEqual("5", graph.Nodes.Single(n => n.Type == "noise.fractal").Properties["octaves"]);
    }

    [TestMethod]
    public void TheSameParameter_IsOneNode()
    {
        var builder = new ShaderGraphBuilder("p");
        var a = builder.Float("Speed", 2);
        var b = builder.Float("Speed");
        Assert.AreEqual(a.Input.Link, b.Input.Link);
        Assert.HasCount(1, builder.Graph.Parameters);
        Assert.ThrowsExactly<InvalidOperationException>(() => builder.Float2("Speed"));
    }

    [TestMethod]
    public void ConstantsBecomeValues_NotNodes()
    {
        var graph = ShaderGraphBuilder.Fragment("c", g => g.VertexColor * 0.5f);
        var multiply = graph.Nodes.Single(n => n.Type == "math.multiply");
        CollectionAssert.AreEqual(new[] { 0.5f }, multiply.Inputs["b"].Values!.ToArray());
        Assert.HasCount(2, graph.Nodes);
    }

    [TestMethod]
    public void AConstantColour_BecomesAConstantNode()
    {
        var graph = ShaderGraphBuilder.Fragment("red", _ => new Vector4(1, 0, 0, 1));
        Assert.AreEqual("constant.float4", graph.Nodes.Single().Type);
        Assert.IsEmpty(graph.Validate());
    }

    [TestMethod]
    public void ComputingOnlyConstants_SaysToStartFromTheBuilder()
    {
        var e = Assert.ThrowsExactly<InvalidOperationException>(() => Sin((ShaderFloat)1f));
        Assert.Contains("ShaderGraphBuilder.Constant", e.Message);
    }

    [TestMethod]
    public void ValuesOfTwoGraphs_DoNotMix()
    {
        var a = new ShaderGraphBuilder("a");
        var b = new ShaderGraphBuilder("b");
        Assert.ThrowsExactly<InvalidOperationException>(() => a.UV + b.UV);
    }

    [TestMethod]
    public void AGraphWithErrors_ThrowsWithItsDiagnostics()
    {
        var e = Assert.ThrowsExactly<ShaderGraphException>(() => ShaderGraphBuilder.Fragment("bad", g =>
            g.VertexColor * g.Float("me_value")));   // a name the generator reserves
        Assert.IsTrue(e.Diagnostics.Any(d => d.Code == ShaderGraphCodes.InvalidName));
        Assert.Contains("SG0013", e.Message);
    }

    [TestMethod]
    public void APlatformsLimit_IsNotThrownByTheBuilder_AndIsReportedForThatPlatform()
    {
        // Seventeen textures with the draw's: over WebGL 2's limit, within every other platform's.
        var graph = ShaderGraphBuilder.Fragment("many-textures", g =>
        {
            for (int i = 0; i < 16; i++) g.Texture("T" + i);
            return g.VertexColor;
        });
        Assert.IsEmpty(graph.Validate(ShaderTargets.Windows | ShaderTargets.Linux | ShaderTargets.Android).Where(d => d.IsError));
        Assert.IsTrue(graph.Validate(ShaderTargets.Browser).Any(d => d.Code == ShaderGraphCodes.BackendLimit));
        Assert.IsTrue(graph.Validate().Any(d => d.Code == ShaderGraphCodes.BackendLimit));
    }

    [TestMethod]
    public void ACustomNode_IsReachedThroughNodeAndOutput()
    {
        var graph = ShaderGraphBuilder.Fragment("custom", g =>
        {
            var node = g.Node("color.channel-mixer");
            node.Inputs["in"] = g.VertexColor.RGB.Input;
            return Float4(g.Output<ShaderFloat3>(node), 1f);
        });
        Assert.IsEmpty(graph.Validate().Where(d => d.IsError));
    }

    [TestMethod]
    public void Operators_AddTheCatalogNodes()
    {
        var builder = new ShaderGraphBuilder("ops");
        var x = builder.Float("X");
        _ = x + 1f;
        _ = x - 1f;
        _ = x / 2f;
        _ = x % 2f;
        _ = -x;
        _ = x <= 1f;
        _ = !(x > 1f) & (x < 2f) | x.EqualTo(3f);
        string[] types = [.. builder.Graph.Nodes.Select(n => n.Type).Distinct()];
        foreach (string type in new[] { "math.add", "math.subtract", "math.divide", "math.modulo", "math.negate", "logic.compare", "logic.not", "logic.and", "logic.or" })
            CollectionAssert.Contains(types, type);
        string[] operations = [.. builder.Graph.Nodes.Where(n => n.Type == "logic.compare").Select(n => n.Properties["operation"])];
        CollectionAssert.AreEquivalent(new[] { "less-equal", "greater", "less", "equal" }, operations);
    }
}

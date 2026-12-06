using System.Numerics;
using MicroEngine.Graphics.Devices;
using MicroEngine.Shaders;
using static MicroEngine.Shaders.ShaderMath;

namespace MicroEngine.Cli.Tests;

/// <summary>
/// The HLSL a shader graph generates compiles through the tool's own chain (DXC, SPIRV-Cross) into every format, for
/// every node type of the catalog, and its reflection is what the graph declares: the parameters' names, the draw's
/// texture in slot 0 and texture parameters after it.
/// </summary>
[TestClass]
public sealed class ShaderGraphCompileTests
{
    public static IEnumerable<object[]> NodeTypes() =>
        ShaderNodes.All.Where(t => t.Id is not ("function.call" or "function.input" or "input.main-texture")).Select(t => new object[] { t.Id });

    /// <summary>A graph whose colour comes from one node of <paramref name="typeId"/>, every input at its default, textures from the draw's.</summary>
    internal static ShaderGraph OneNode(string typeId)
    {
        var type = ShaderNodes.Find(typeId)!;
        var graph = new ShaderGraph("node-" + typeId.Replace('.', '-'));
        graph.Node("main", "input.main-texture");
        graph.Node("uv", "input.uv");
        var node = graph.Node("n", typeId);
        if (typeId == "parameter")
        {
            graph.Parameters.Add(new ShaderGraphParameter("Amount", ShaderType.Float4) { Default = [1, 0, 0, 1] });
            node.Set("name", "Amount");
        }
        foreach (var port in type.Inputs)
        {
            if (port.Type.Fixed == ShaderType.Texture2D) node.Link(port.Name, "main");
            else if (port.Name == "uv") node.Link("uv", "uv");
            else if (port.Type.Fixed is { } fixedType && fixedType.IsMatrix() || typeId is "matrix.multiply" && port.Name == "a")
            {
                graph.Node("m", "matrix.float4x4");
                node.Link(port.Name, "m");
            }
        }
        if (typeId == "matrix.multiply") node.Value("b", 1, 2, 3, 4);
        if (typeId == "vector.swizzle") node.Set("mask", "xxx");
        var first = ShaderNodes.PortsOf(node, graph)!.Value.Outputs[0];
        string output = first.Name;
        // Whatever the output, it becomes a float4 colour.
        var check = graph.Validate(ShaderTargets.All & ~type.UnsupportedTargets);
        Assert.IsFalse(check.Any(d => d.IsError && d.Node == "n"), string.Join("\n", check));
        var outputType = graph.TypeOf("n", output) ?? throw new AssertFailedException("unresolved: " + string.Join("\n", check));
        string colorNode = outputType switch
        {
            ShaderType.Float4 => "n",
            ShaderType.Bool => Add(graph, "logic.to-float", n => n.Link("in", "n", output)),
            ShaderType.Float2x2 or ShaderType.Float3x3 or ShaderType.Float4x4 => Add(graph, "matrix.determinant", n => n.Link("in", "n", output)),
            ShaderType.Float => "n",
            _ => Add(graph, "vector.append", n => n.Link("a", "n", output).Value("b", [.. Enumerable.Repeat(1f, 4 - outputType.Components())])),
        };
        graph.Output("color", colorNode, colorNode == "n" ? output : ShaderGraphPort.DefaultOutput);
        return graph;
    }

    private static string Add(ShaderGraph graph, string type, Action<ShaderGraphNode> configure)
    {
        var node = graph.Node("adapt", type);
        configure(node);
        return "adapt";
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DynamicData(nameof(NodeTypes))]
    public void EveryNodeType_GeneratesHlslThatCompilesToTheFormatsOfEveryPlatformItRunsOn(string typeId)
    {
        var graph = OneNode(typeId);
        var formats = Shaders.FormatsFor(ShaderTargets.All & ~ShaderNodes.Find(typeId)!.UnsupportedTargets);
        var shader = Compile(graph, formats);
        Assert.AreEqual(formats, shader.Formats);
        Assert.AreEqual(ShaderStage.Fragment, shader.Stage);
    }

    /// <summary>A graph from the fluent builder that uses every kind of parameter, a function and an alpha clip.</summary>
    internal static ShaderGraph Rich()
    {
        var graph = ShaderGraphBuilder.Fragment("rich", g =>
        {
            var uv = Twirl(g.UV, new Vector2(0.5f, 0.5f), g.Float("Twirl", 2));
            var sprite = g.MainTexture.Sample(uv);
            var mask = g.Texture("Mask").Sample(g.UV).A;
            var noise = FractalNoise(g.UV + g.Time * 0.1f, g.Float("Scale", 6), octaves: 3);
            var tint = Premultiply(g.Color("Tint", Vector4.One));
            var matrix = g.Matrix("ColorMatrix");
            g.AlphaClip(g.Float("Cut", 0.01f));
            var color = matrix * (sprite * tint) * mask;
            return Lerp(color, Float4(Hue(color.RGB, noise), color.A), g.Float2("Mix", new Vector2(0.5f, 1)).X) * g.VertexColor;
        });
        var twice = new ShaderGraphFunction("double");
        twice.Inputs.Add(new("x", ShaderType.Float4));
        twice.Outputs.Add(new("y", ShaderType.Float4));
        twice.Node("x", "function.input").Set("name", "x");
        twice.Node("y", "math.multiply").Link("a", "x").Value("b", 2);
        twice.Results["y"] = ShaderGraphInput.From("y");
        graph.Functions.Add(twice);
        string color = graph.Outputs["color"].Link!.Value.Node;
        graph.Node("call", "function.call").Set("function", "double").Link("x", color);
        graph.Output("color", "call", "y");
        return graph;
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void ARichGraph_CompilesAndItsReflectionIsWhatTheGraphDeclares()
    {
        var graph = Rich();
        var shader = Compile(graph);
        Assert.AreEqual(ShaderFormat.Dxil | ShaderFormat.SpirV | ShaderFormat.Msl | ShaderFormat.GlslEs, shader.Formats);
        var reflection = shader.Reflection!;
        var values = graph.MaterialParameters().Where(p => p.Type != ShaderType.Texture2D).ToList();
        var uniforms = reflection.Blocks.Single().Uniforms;
        CollectionAssert.AreEqual(values.Select(p => p.Name).ToArray(), uniforms.Select(u => u.Name).ToArray());
        CollectionAssert.AreEqual(values.Select(p => p.Type.Components() * 4).ToArray(), uniforms.Select(u => u.Size).ToArray());
        CollectionAssert.AreEqual(new[] { ("MainTexture", 0), ("Mask", 1) }, reflection.Textures.Select(t => (t.Name, t.Slot)).ToArray());
        Assert.AreEqual(2, shader.Resources.Samplers);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void AGraphThatNeverReadsTheDrawsTexture_StillHasItInSlotZero()
    {
        var shader = Compile(ShaderGraphBuilder.Fragment("mask-only", g => g.Texture("Mask").Sample(g.UV)));
        CollectionAssert.AreEqual(new[] { ("MainTexture", 0), ("Mask", 1) }, shader.Reflection!.Textures.Select(t => (t.Name, t.Slot)).ToArray());
    }

    /// <summary>Generates <paramref name="graph"/>'s HLSL into a scratch folder and compiles it with the tool.</summary>
    internal static CompiledShader Compile(ShaderGraph graph, ShaderFormat formats = Shaders.AllFormats)
    {
        string scratch = Path.Combine(Path.GetTempPath(), "me-graph-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(scratch);
        try
        {
            string file = Path.Combine(scratch, ShaderGraphHlsl.FileName(graph));
            string hlsl = ShaderGraphHlsl.Generate(graph);
            File.WriteAllText(file, hlsl);
            try { return Shaders.CompileFile(file, formats); }
            catch (CliException e) { throw new AssertFailedException(e.Message + "\n" + hlsl); }
        }
        finally { Directory.Delete(scratch, recursive: true); }
    }
}

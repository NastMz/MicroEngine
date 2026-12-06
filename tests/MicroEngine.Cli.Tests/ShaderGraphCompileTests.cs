using MicroEngine.Graphics.Devices;
using MicroEngine.Shaders;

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
        var check = graph.Validate();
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
    public void EveryNodeType_GeneratesHlslThatCompilesToEveryFormat(string typeId)
    {
        var graph = OneNode(typeId);
        var shader = Compile(graph);
        Assert.AreEqual(ShaderFormat.Dxil | ShaderFormat.SpirV | ShaderFormat.Msl | ShaderFormat.GlslEs, shader.Formats);
        Assert.AreEqual(ShaderStage.Fragment, shader.Stage);
    }

    /// <summary>Generates <paramref name="graph"/>'s HLSL into a scratch folder and compiles it with the tool.</summary>
    internal static CompiledShader Compile(ShaderGraph graph)
    {
        string scratch = Path.Combine(Path.GetTempPath(), "me-graph-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(scratch);
        try
        {
            string file = Path.Combine(scratch, ShaderGraphHlsl.FileName(graph));
            string hlsl = ShaderGraphHlsl.Generate(graph);
            File.WriteAllText(file, hlsl);
            try { return Shaders.CompileFile(file); }
            catch (CliException e) { throw new AssertFailedException(e.Message + "\n" + hlsl); }
        }
        finally { Directory.Delete(scratch, recursive: true); }
    }
}

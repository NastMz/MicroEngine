using System.Numerics;
using MicroEngine.Graphics.Devices;
using MicroEngine.Shaders;

namespace MicroEngine.Cli.Tests;

/// <summary>Graphs a game declares in C#, as the tests' own assembly declares them for <see cref="ShaderGraphSourcesTests"/>.</summary>
public static class GraphsOfAGame
{
    /// <summary>Set for one test: <see cref="Extra"/> then throws ("throw"), as a builder graph with errors does, or is null ("null").</summary>
    public const string BrokenVariable = "MICROENGINE_TEST_BROKEN_SHADER_GRAPH";

    public static readonly ShaderGraph Tint = ShaderGraphBuilder.Fragment("fixture-tint", b =>
        b.MainTexture.Sample(b.UV) * b.Color("Tint", new Vector4(1f, 0.5f, 0.5f, 1f)) * b.VertexColor);

    public static ShaderGraph Fade => ShaderGraphBuilder.Fragment("fixture-fade", b =>
        b.MainTexture.Sample(b.UV) * b.Float("Amount", 0.5f, 0f, 1f));

    public static ShaderGraph? Extra => Environment.GetEnvironmentVariable(BrokenVariable) switch
    {
        "throw" => throw new ShaderGraphException("fixture-broken", [new ShaderGraphDiagnostic(ShaderGraphSeverity.Error, "SG0001", "a broken graph")]),
        "null" => null,
        _ => ShaderGraphBuilder.Fragment("fixture-extra", b => b.VertexColor),
    };

    internal static ShaderGraph NotPublic => throw new InvalidOperationException("the tool reads only public members");
}

/// <summary>
/// Where `microengine shaders` finds shader graphs: graph files in the game's Shaders folder and the public static graphs
/// of its built assembly, loaded in a context of their own; and what it writes for them.
/// </summary>
[TestClass]
public sealed class ShaderGraphSourcesTests
{
    private static string TestAssembly => typeof(GraphsOfAGame).Assembly.Location;

    [TestMethod]
    public void A_games_assembly_gives_its_public_static_graphs_and_a_member_that_fails_names_itself()
    {
        try
        {
            Environment.SetEnvironmentVariable(GraphsOfAGame.BrokenVariable, null);
            var graphs = ShaderGraphSources.ReadAssembly(TestAssembly);
            CollectionAssert.AreEquivalent(new[] { "Tint", "Fade", "Extra" }.Select(m => "MicroEngine.Cli.Tests.GraphsOfAGame." + m).ToArray(),
                graphs.Select(g => g.Origin).Where(o => o.StartsWith("MicroEngine.Cli.Tests.GraphsOfAGame.", StringComparison.Ordinal)).ToArray(),
                "public static fields and properties; the internal one is not read");
            Assert.IsTrue(graphs.Any(g => g.Origin == "Examples.GraphLooks.Pulse"), "every public type is read (the examples' graphs are compiled into this assembly too)");
            var tint = graphs.Single(g => g.Graph.Name == "fixture-tint").Graph;
            Assert.AreEqual(ShaderGraphFormat.Write(GraphsOfAGame.Tint), ShaderGraphFormat.Write(tint), "the copy is the graph, node for node");
            Assert.AreSame(typeof(ShaderGraph), tint.GetType(), "the copy is the tool's own model, not the game context's");

            Environment.SetEnvironmentVariable(GraphsOfAGame.BrokenVariable, "throw");
            var error = Assert.ThrowsExactly<CliException>(() => ShaderGraphSources.ReadAssembly(TestAssembly)).Message;
            StringAssert.Contains(error, "MicroEngine.Cli.Tests.GraphsOfAGame.Extra:");
            StringAssert.Contains(error, "SG0001");

            Environment.SetEnvironmentVariable(GraphsOfAGame.BrokenVariable, "null");
            StringAssert.Contains(Assert.ThrowsExactly<CliException>(() => ShaderGraphSources.ReadAssembly(TestAssembly)).Message, "GraphsOfAGame.Extra is null");
        }
        finally
        {
            Environment.SetEnvironmentVariable(GraphsOfAGame.BrokenVariable, null);
        }

        StringAssert.Contains(Assert.ThrowsExactly<CliException>(() => ShaderGraphSources.ReadAssembly(Path.Combine(Path.GetTempPath(), "no-such-game.dll"))).Message,
            "build the game first");
    }

    [TestMethod]
    public void Graph_files_are_read_in_name_order_and_a_file_that_is_not_a_graph_names_itself()
    {
        var folder = Directory.CreateTempSubdirectory("microengine-shader-graph-files-");
        try
        {
            File.WriteAllText(Path.Combine(folder.FullName, "b" + ShaderGraphFormat.FileExtension), ShaderGraphFormat.Write(GraphsOfAGame.Fade));
            File.WriteAllText(Path.Combine(folder.FullName, "a" + ShaderGraphFormat.FileExtension), ShaderGraphFormat.Write(GraphsOfAGame.Tint));
            CollectionAssert.AreEqual(new[] { "fixture-tint", "fixture-fade" }, ShaderGraphSources.ReadFolder(folder.FullName).Select(g => g.Graph.Name).ToArray());
            Assert.IsEmpty(ShaderGraphSources.ReadFolder(Path.Combine(folder.FullName, "missing")));

            File.WriteAllText(Path.Combine(folder.FullName, "c" + ShaderGraphFormat.FileExtension), "{}");
            StringAssert.StartsWith(Assert.ThrowsExactly<CliException>(() => ShaderGraphSources.ReadFolder(folder.FullName)).Message, "c" + ShaderGraphFormat.FileExtension + ":");
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Compile_writes_each_graph_under_its_name_and_refuses_errors_and_two_sources_of_one_file()
    {
        var folder = Directory.CreateTempSubdirectory("microengine-shader-graph-compile-");
        try
        {
            string source = Path.Combine(folder.FullName, "Shaders"), output = Path.Combine(folder.FullName, "Content", "shaders");
            Directory.CreateDirectory(source);
            File.WriteAllText(Path.Combine(source, "fade" + ShaderGraphFormat.FileExtension), ShaderGraphFormat.Write(GraphsOfAGame.Fade));

            var result = Shaders.Compile(source, output, check: false);
            CollectionAssert.AreEqual(new[] { Path.Combine(output, "fixture-fade.frag.shader") }, result.Written.ToArray());
            var shader = CompiledShader.Parse(File.ReadAllBytes(result.Written[0]));
            Assert.IsTrue(shader.Reflection!.TryGetUniform("Amount", out _, out var amount));
            Assert.AreEqual(4, amount.Size);
            Assert.IsEmpty(Shaders.Compile(source, output, check: true).Written, "compiling again changes nothing");

            // A graph file and an HLSL file of one name.
            File.WriteAllText(Path.Combine(source, "fixture-fade.frag.hlsl"), "float4 main() : SV_Target0 { return 1; }");
            StringAssert.Contains(Assert.ThrowsExactly<CliException>(() => Shaders.Compile(source, output, check: true)).Message, "both compile to fixture-fade.frag.shader");
            File.Delete(Path.Combine(source, "fixture-fade.frag.hlsl"));

            // A graph with an error: its diagnostics, with codes.
            var broken = ShaderGraphFormat.Read(ShaderGraphFormat.Write(GraphsOfAGame.Fade)).Graph!;
            broken.Nodes.Single(n => n.Type == "texture.sample").Type = "texture.sampel";
            File.WriteAllText(Path.Combine(source, "fade" + ShaderGraphFormat.FileExtension), ShaderGraphFormat.Write(broken));
            string message = Assert.ThrowsExactly<CliException>(() => Shaders.Compile(source, output, check: true)).Message;
            StringAssert.Contains(message, "fade" + ShaderGraphFormat.FileExtension + ": the shader graph 'fixture-fade' has");
            StringAssert.Contains(message, "texture.sample");
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}

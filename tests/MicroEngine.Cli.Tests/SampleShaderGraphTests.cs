using System.Reflection;
using MicroEngine.Graphics.Devices;
using MicroEngine.Shaders;

namespace MicroEngine.Cli.Tests;

/// <summary>
/// The examples' shader graphs (samples/Examples/ShaderGraphs.cs, compiled into this project) are committed as compiled
/// files in samples/Examples/Content/shaders; compiling the graphs again gives the same bytes. Inside the repository the
/// sample's build does not run the tool (samples/Directory.Build.targets), so this is what keeps the files current.
/// </summary>
[TestClass]
public sealed class SampleShaderGraphTests
{
    public static IEnumerable<object[]> Graphs() =>
        typeof(Examples.GraphLooks).GetFields(BindingFlags.Public | BindingFlags.Static).Select(f => new object[] { f.Name });

    [TestMethod]
    public void TheExamplesDeclareGraphs() => Assert.IsGreaterThanOrEqualTo(3, Graphs().Count());

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DynamicData(nameof(Graphs))]
    public void CommittedGraphShaders_AreWhatTheirGraphsCompileTo(string member)
    {
        var graph = (ShaderGraph)typeof(Examples.GraphLooks).GetField(member)!.GetValue(null)!;
        string root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "MicroEngine.slnx"))) root = Path.GetDirectoryName(root)!;
        string file = Path.Combine(root, "samples", "Examples", "Content", "shaders", graph.Name + ".frag" + CompiledShader.FileExtension);
        Assert.IsTrue(File.Exists(file), $"{file} is missing: build samples/Examples and run microengine shaders --source samples/Examples/Shaders --out samples/Examples/Content/shaders --assembly <the built Examples.dll>");
        // Compared through the parsed file, as the tool compares: a checkout may change the JSON's line endings (autocrlf).
        CollectionAssert.AreEqual(Shaders.CompileGraph(graph).ToBytes(), CompiledShader.Parse(File.ReadAllBytes(file)).ToBytes(),
            $"{Path.GetFileName(file)} is out of date: run microengine shaders --source samples/Examples/Shaders --out samples/Examples/Content/shaders --assembly <the built Examples.dll>");
    }
}

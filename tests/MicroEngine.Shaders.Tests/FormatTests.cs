using System.Numerics;

namespace MicroEngine.Shaders.Tests;

/// <summary>The <c>*.shadergraph.json</c> file: what it writes, what it reads back, versions and bad input.</summary>
[TestClass]
public sealed class FormatTests
{
    private static ShaderGraph Everything()
    {
        var graph = ValidationTests.Tint();
        graph.Description = "A sprite tinted by a colour.";
        graph.Metadata["editor.zoom"] = "1.5";
        graph.Parameters.Add(new ShaderGraphParameter("Strength", ShaderType.Float) { Default = [0.5f], Minimum = 0, Maximum = 2, Description = "How much." });
        graph.Find("tinted")!.Position = new Vector2(120, -40.5f);
        graph.Find("tinted")!.Comment = "the tint";
        graph.Node("blend", "color.blend").Set("mode", "overlay").Link("base", "tinted").Value("blend", 0.25f, 0.5f, 1, 1).Value("opacity", 0.75f);
        graph.Output("color", "blend");
        graph.Node("clip", "parameter").Set("name", "Strength");
        graph.Output("alpha-clip", "clip");
        var f = new ShaderGraphFunction("double") { Description = "Twice." };
        f.Inputs.Add(new("x", ShaderType.Float));
        f.Outputs.Add(new("y", ShaderType.Float));
        f.Node("x", "function.input").Set("name", "x");
        f.Node("twice", "math.multiply").Link("a", "x").Value("b", 2);
        f.Results["y"] = ShaderGraphInput.From("twice");
        graph.Functions.Add(f);
        return graph;
    }

    [TestMethod]
    public void AGraph_ReadsBackAsItWasWritten()
    {
        string json = ShaderGraphFormat.Write(Everything());
        var read = ShaderGraphFormat.Read(json);
        Assert.IsTrue(read.Succeeded, read.Error);
        Assert.AreEqual(json, ShaderGraphFormat.Write(read.Graph!));
        var graph = read.Graph!;
        Assert.AreEqual("A sprite tinted by a colour.", graph.Description);
        Assert.AreEqual("1.5", graph.Metadata["editor.zoom"]);
        Assert.AreEqual(new Vector2(120, -40.5f), graph.Find("tinted")!.Position);
        Assert.AreEqual("the tint", graph.Find("tinted")!.Comment);
        Assert.AreEqual("overlay", graph.Find("blend")!.Properties["mode"]);
        var strength = graph.Parameters.Find(p => p.Name == "Strength")!;
        Assert.AreEqual((0f, 2f, "How much."), (strength.Minimum!.Value, strength.Maximum!.Value, strength.Description));
        Assert.IsTrue(graph.Parameters[0].IsColor);
        Assert.AreEqual("Twice.", graph.Functions[0].Description);
        Assert.IsEmpty(graph.Validate().Where(d => d.IsError), string.Join("\n", graph.Validate()));
    }

    [TestMethod]
    public void Writing_IsDeterministic()
    {
        Assert.AreEqual(ShaderGraphFormat.Write(Everything()), ShaderGraphFormat.Write(Everything()));
        string json = ShaderGraphFormat.Write(Everything());
        Assert.DoesNotContain("\r", json);
        Assert.EndsWith("\n", json);
        StringAssert.StartsWith(json, "{\n  \"format\": 1,\n  \"name\": \"tint\"");
    }

    [TestMethod]
    public void InputsAndPropertiesAreWrittenInNameOrder()
    {
        var a = new ShaderGraph("g");
        a.Node("n", "math.lerp").Value("t", 0.5f).Value("a", 1).Value("b", 2);
        var b = new ShaderGraph("g");
        b.Node("n", "math.lerp").Value("b", 2).Value("a", 1).Value("t", 0.5f);
        Assert.AreEqual(ShaderGraphFormat.Write(a), ShaderGraphFormat.Write(b));
    }

    [TestMethod]
    public void ANewerFormat_IsUnsupported()
    {
        string json = ShaderGraphFormat.Write(Everything()).Replace("\"format\": 1", "\"format\": 2");
        var read = ShaderGraphFormat.Read(json);
        Assert.AreEqual(ShaderGraphReadStatus.UnsupportedFormat, read.Status);
        Assert.IsNull(read.Graph);
        Assert.Contains("2", read.Error!);
    }

    [TestMethod]
    public void AnUnknownField_IsCorruptAndNamed()
    {
        string json = ShaderGraphFormat.Write(Everything()).Replace("\"name\": \"tint\"", "\"name\": \"tint\", \"colour\": 1");
        var read = ShaderGraphFormat.Read(json);
        Assert.AreEqual(ShaderGraphReadStatus.Corrupt, read.Status);
        Assert.Contains("colour", read.Error!);
    }

    [TestMethod]
    public void TextThatIsNotJson_IsCorrupt()
    {
        Assert.AreEqual(ShaderGraphReadStatus.Corrupt, ShaderGraphFormat.Read("{ nope").Status);
        Assert.AreEqual(ShaderGraphReadStatus.Corrupt, ShaderGraphFormat.Read("[]").Status);
    }

    [TestMethod]
    public void AGraphWithProblems_StillReads()
    {
        // A file holds what an editor saved, problems included; validation reports them.
        var graph = ValidationTests.Tint();
        graph.Node("x", "math.unknown");
        var read = ShaderGraphFormat.Read(ShaderGraphFormat.Write(graph));
        Assert.IsTrue(read.Succeeded, read.Error);
        Assert.IsTrue(read.Graph!.Validate().Any(d => d.Code == ShaderGraphCodes.UnknownNodeType));
    }

    [TestMethod]
    public void AHandWrittenFile_Reads()
    {
        const string json = """
            {
              // A comment, as people write by hand.
              "format": 1,
              "name": "fade",
              "parameters": [ { "name": "Amount", "type": "float", "default": 0.5 } ],
              "nodes": [
                { "id": "uv", "type": "input.uv" },
                { "id": "main", "type": "input.main-texture" },
                { "id": "sprite", "type": "texture.sample", "inputs": { "texture": { "node": "main" }, "uv": { "node": "uv" } } },
                { "id": "amount", "type": "parameter", "properties": { "name": "Amount" } },
                { "id": "faded", "type": "math.multiply", "inputs": { "a": { "node": "sprite", "output": "rgba" }, "b": { "node": "amount" } } },
              ],
              "outputs": { "color": { "node": "faded" } }
            }
            """;
        var read = ShaderGraphFormat.Read(json);
        Assert.IsTrue(read.Succeeded, read.Error);
        Assert.IsEmpty(read.Graph!.Validate());
    }
}

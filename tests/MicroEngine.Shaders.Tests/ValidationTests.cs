namespace MicroEngine.Shaders.Tests;

/// <summary>What validation reports: each problem with its code, node and port, and nothing for a valid graph.</summary>
[TestClass]
public sealed class ValidationTests
{
    /// <summary>A valid graph: the draw's texture times a colour parameter.</summary>
    internal static ShaderGraph Tint()
    {
        var graph = new ShaderGraph("tint");
        graph.Parameters.Add(new ShaderGraphParameter("Tint", ShaderType.Float4) { IsColor = true, Default = [1, 1, 1, 1] });
        graph.Node("main", "input.main-texture");
        graph.Node("uv", "input.uv");
        graph.Node("sprite", "texture.sample").Link("texture", "main").Link("uv", "uv");
        graph.Node("tint", "parameter").Set("name", "Tint");
        graph.Node("tinted", "math.multiply").Link("a", "sprite", "rgba").Link("b", "tint");
        graph.Output("color", "tinted");
        return graph;
    }

    private static ShaderGraphDiagnostic Single(ShaderGraph graph, string code)
    {
        var found = graph.Validate().Where(d => d.Code == code).ToList();
        Assert.HasCount(1, found, string.Join("\n", graph.Validate()));
        return found[0];
    }

    [TestMethod]
    public void AValidGraph_HasNoDiagnostics()
    {
        Assert.IsEmpty(Tint().Validate());
    }

    [TestMethod]
    public void AnUnknownNodeType_IsReportedWithTheClosestName()
    {
        var graph = Tint();
        graph.Node("x", "math.multiplly");
        var d = Single(graph, ShaderGraphCodes.UnknownNodeType);
        Assert.AreEqual("x", d.Node);
        Assert.Contains("math.multiply", d.Message);
        Assert.IsTrue(d.IsError);
    }

    [TestMethod]
    public void TwoNodesWithOneId_AreReported()
    {
        var graph = Tint();
        graph.Node("uv", "input.uv");
        Assert.AreEqual("uv", Single(graph, ShaderGraphCodes.DuplicateId).Node);
    }

    [TestMethod]
    public void ALinkToANodeThatDoesNotExist_NamesTheInput()
    {
        var graph = Tint();
        graph.Find("tinted")!.Link("b", "nowhere");
        var d = Single(graph, ShaderGraphCodes.MissingNode);
        Assert.AreEqual(("tinted", "b"), (d.Node, d.Port));
    }

    [TestMethod]
    public void ALinkToAnOutputTheNodeDoesNotHave_IsReported()
    {
        var graph = Tint();
        graph.Find("tinted")!.Link("a", "sprite", "rgb");
        Assert.AreEqual("tinted", Single(graph, ShaderGraphCodes.MissingOutput).Node);
    }

    [TestMethod]
    public void AnInputTheNodeTypeDoesNotHave_IsReported()
    {
        var graph = Tint();
        graph.Find("tinted")!.Value("c", 1);
        var d = Single(graph, ShaderGraphCodes.UnknownPort);
        Assert.AreEqual(("tinted", "c"), (d.Node, d.Port));
    }

    [TestMethod]
    public void VectorsOfDifferentSizes_DoNotMix()
    {
        var graph = Tint();
        graph.Find("tinted")!.Link("b", "uv");
        var d = Single(graph, ShaderGraphCodes.TypeMismatch);
        Assert.AreEqual("tinted", d.Node);
    }

    [TestMethod]
    public void AFloat3Colour_IsRefusedWithAHint()
    {
        var graph = Tint();
        graph.Node("rgb", "vector.swizzle").Link("in", "tinted").Set("mask", "rgb");
        graph.Output("color", "rgb");
        Assert.Contains("vector.append", Single(graph, ShaderGraphCodes.TypeMismatch).Message);
    }

    [TestMethod]
    public void ACycle_IsReported()
    {
        var graph = Tint();
        graph.Node("a", "math.add").Link("a", "b");
        graph.Node("b", "math.add").Link("a", "a");
        graph.Find("tinted")!.Link("b", "a");
        Assert.IsTrue(graph.Validate().Any(d => d.Code == ShaderGraphCodes.Cycle), string.Join("\n", graph.Validate()));
    }

    [TestMethod]
    public void AGraphWithoutAColour_IsReported()
    {
        var graph = Tint();
        graph.Outputs.Clear();
        Assert.AreEqual("color", Single(graph, ShaderGraphCodes.MissingOutputLink).Port);
    }

    [TestMethod]
    public void AParameterNodeOfAnUndeclaredName_ListsTheDeclaredOnes()
    {
        var graph = Tint();
        graph.Find("tint")!.Set("name", "Tnt");
        var d = Single(graph, ShaderGraphCodes.MissingParameter);
        Assert.Contains("Tint", d.Message);
    }

    [TestMethod]
    public void AVertexGraph_IsRefused()
    {
        var graph = Tint();
        graph.Stage = ShaderGraphStage.Vertex;
        Assert.IsTrue(graph.Validate().Any(d => d.Code == ShaderGraphCodes.UnsupportedStage));
    }

    [TestMethod]
    public void AFunctionInputOutsideAFunction_IsRefused()
    {
        var graph = Tint();
        graph.Node("in", "function.input").Set("name", "x");
        Assert.AreEqual("in", Single(graph, ShaderGraphCodes.UnsupportedNode).Node);
    }

    [TestMethod]
    public void APropertyOutsideItsChoices_IsReported()
    {
        var graph = Tint();
        graph.Node("blend", "color.blend").Set("mode", "glow");
        graph.Find("tinted")!.Link("b", "blend");
        Assert.AreEqual("blend", Single(graph, ShaderGraphCodes.InvalidProperty).Node);
    }

    [TestMethod]
    public void AParameterNameThatIsNotAnIdentifier_IsReported()
    {
        var graph = Tint();
        graph.Parameters.Add(new ShaderGraphParameter("me_value", ShaderType.Float));
        Assert.AreEqual("me_value", Single(graph, ShaderGraphCodes.InvalidName).Port);
    }

    [TestMethod]
    public void MoreTexturesThanWebGl2Guarantees_AreRefused()
    {
        var graph = Tint();
        for (int i = 0; i < 16; i++) graph.Parameters.Add(new ShaderGraphParameter("T" + i, ShaderType.Texture2D));
        Assert.Contains("16", Single(graph, ShaderGraphCodes.BackendLimit).Message);
    }

    [TestMethod]
    public void WebGl2Limits_AreCheckedOnlyWhenBrowsersAreATarget()
    {
        var textures = Tint();
        for (int i = 0; i < 16; i++) textures.Parameters.Add(new ShaderGraphParameter("T" + i, ShaderType.Texture2D));
        var vectors = Tint();
        for (int i = 0; i < 60; i++) vectors.Parameters.Add(new ShaderGraphParameter("M" + i, ShaderType.Float4x4));
        foreach (var graph in new[] { textures, vectors })
        {
            Assert.IsEmpty(graph.Validate(ShaderTargets.All & ~ShaderTargets.Browser), string.Join("\n", graph.Validate()));
            Assert.IsEmpty(graph.Validate(ShaderTargets.None));
            var found = graph.Validate(ShaderTargets.Windows | ShaderTargets.Browser).Single(d => d.Code == ShaderGraphCodes.BackendLimit);
            Assert.Contains("web browsers", found.Message);
            Assert.Contains("leave Browser out", found.Message);
        }
    }

    [TestMethod]
    [DataRow("derivative.ddx-coarse", "derivative.ddx")]
    [DataRow("derivative.ddy-coarse", "derivative.ddx")]
    [DataRow("derivative.ddx-fine", "derivative.ddx")]
    [DataRow("derivative.ddy-fine", "derivative.ddx")]
    [DataRow("texture.load", "texture.sample-level")]
    [DataRow("texture.size", "as a parameter")]
    public void ANodeBrowsersCannotRun_IsRefusedForBrowserTargetsOnly(string type, string alternative)
    {
        Assert.AreEqual(ShaderTargets.Browser, ShaderNodes.Find(type)!.UnsupportedTargets);
        var graph = Tint();
        var node = graph.Node("n", type);
        if (type.StartsWith("texture.", StringComparison.Ordinal)) node.Link("texture", "main");
        else node.Link("in", "tinted");
        // Used: the colour depends on it, as a float4.
        string value = "n", port = type == "texture.load" ? "rgba" : ShaderGraphPort.DefaultOutput;
        if (type == "texture.size")
        {
            graph.Node("wide", "vector.append").Link("a", "n").Value("b", 1, 1);
            (value, port) = ("wide", ShaderGraphPort.DefaultOutput);
        }
        graph.Node("used", "math.add").Link("a", "tinted").Link("b", value, port);
        graph.Output("color", "used");

        Assert.IsEmpty(graph.Validate(ShaderTargets.All & ~ShaderTargets.Browser).Where(d => d.IsError), string.Join("\n", graph.Validate()));
        Assert.IsEmpty(graph.Validate(ShaderTargets.None).Where(d => d.IsError));
        var found = graph.Validate(ShaderTargets.Windows | ShaderTargets.Browser).Where(d => d.IsError).Single();
        Assert.AreEqual(ShaderGraphCodes.UnsupportedTarget, found.Code);
        Assert.AreEqual("n", found.Node);
        Assert.Contains("Browser", found.Message);
        Assert.Contains(alternative, found.Message);
        Assert.AreEqual(ShaderGraphCodes.UnsupportedTarget, graph.Validate().Single(d => d.IsError).Code);
    }

    [TestMethod]
    public void ANodeBrowsersCannotRun_ThatNothingReads_IsOnlyAWarning()
    {
        var graph = Tint();
        graph.Node("spare", "derivative.ddx-fine").Link("in", "uv");
        Assert.IsEmpty(graph.Validate(ShaderTargets.Browser).Where(d => d.IsError));
    }

    [TestMethod]
    public void ANodeNothingReads_IsAWarning()
    {
        var graph = Tint();
        graph.Node("spare", "math.add");
        var d = Single(graph, ShaderGraphCodes.UnusedNode);
        Assert.IsFalse(d.IsError);
        Assert.AreEqual("spare", d.Node);
    }

    [TestMethod]
    public void ACallOfAFunctionThatDoesNotExist_IsReported()
    {
        var graph = Tint();
        graph.Node("call", "function.call").Set("function", "glow");
        graph.Find("tinted")!.Link("b", "call");
        Assert.AreEqual("call", Single(graph, ShaderGraphCodes.MissingFunction).Node);
    }

    [TestMethod]
    public void AValueOfTheWrongSize_IsReported()
    {
        var graph = Tint();
        graph.Node("tiled", "uv.tiling-offset").Link("uv", "uv").Value("tiling", 1, 2, 3);
        graph.Find("sprite")!.Link("uv", "tiled");
        var d = Single(graph, ShaderGraphCodes.InvalidValue);
        Assert.AreEqual(("tiled", "tiling"), (d.Node, d.Port));
    }

    [TestMethod]
    public void TypeOf_GivesTheResolvedTypeOfAnOutput()
    {
        var graph = Tint();
        Assert.AreEqual(ShaderType.Float4, graph.TypeOf("tinted"));
        Assert.AreEqual(ShaderType.Float, graph.TypeOf("sprite", "a"));
        Assert.IsNull(graph.TypeOf("nowhere"));
    }

    [TestMethod]
    public void MaterialParameters_AddTimeWhenTheGraphReadsIt()
    {
        var graph = Tint();
        graph.Node("time", "input.time");
        graph.Node("pulse", "math.sine").Link("in", "time");
        graph.Node("scaled", "math.multiply").Link("a", "tinted").Link("b", "pulse");
        graph.Output("color", "scaled");
        var parameters = graph.MaterialParameters();
        CollectionAssert.AreEqual(new[] { "Tint", "Time" }, parameters.Select(p => p.Name).ToArray());
        Assert.AreEqual(ShaderType.Float, parameters[1].Type);
    }

    [TestMethod]
    public void AFunction_RunsWithTheTypesOfItsPorts()
    {
        var graph = Tint();
        var glow = new ShaderGraphFunction("glow");
        glow.Inputs.Add(new("color", ShaderType.Float4));
        glow.Inputs.Add(new("strength", ShaderType.Float));
        glow.Outputs.Add(new("result", ShaderType.Float4));
        glow.Node("c", "function.input").Set("name", "color");
        glow.Node("s", "function.input").Set("name", "strength");
        glow.Node("m", "math.multiply").Link("a", "c").Link("b", "s");
        glow.Results["result"] = ShaderGraphInput.From("m");
        graph.Functions.Add(glow);
        graph.Node("call", "function.call").Set("function", "glow").Link("color", "tinted").Value("strength", 2);
        graph.Output("color", "call", "result");
        Assert.IsEmpty(graph.Validate(), string.Join("\n", graph.Validate()));
        Assert.AreEqual(ShaderType.Float4, graph.TypeOf("call", "result"));
    }

    [TestMethod]
    public void ADiagnostic_ReadsAsALine()
    {
        var graph = Tint();
        graph.Find("tinted")!.Value("c", 1);
        string text = Single(graph, ShaderGraphCodes.UnknownPort).ToString();
        StringAssert.StartsWith(text, "error SG0005 at node 'tinted' port 'c'");
    }
}

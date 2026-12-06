using System.Numerics;
using System.Reflection;
using MicroEngine.Core;
using MicroEngine.Graphics;
using MicroEngine.Shaders;
using Dev = MicroEngine.Graphics.Devices;

namespace MicroEngine.Tests;

/// <summary>
/// The material of a shader graph (<see cref="AssetCache.Material(ShaderGraph, MaterialFallback)"/>): the compiled file
/// the graph's name gives, checked against the graph's parameters, with their defaults set once. The compiled files
/// here are fakes whose reflection is what the tool writes for these graphs; the real compilation is in
/// tests/MicroEngine.Cli.Tests/ShaderGraphCompileTests.cs.
/// </summary>
[TestClass]
public sealed class ShaderGraphMaterialTests
{
    private static ShaderGraph Glow(bool withAmount = true) => ShaderGraphBuilder.Fragment("glow", b =>
    {
        var colour = b.MainTexture.Sample(b.UV) * b.Color("Tint", new Vector4(1f, 0.5f, 0.25f, 1f));
        return withAmount ? colour * b.Float("Amount", 0.75f) : colour;
    });

    /// <summary>What the tool writes for <see cref="Glow"/>: the parameters in one block, the draw's texture in slot 0.</summary>
    private static Dev.CompiledShader Compiled(bool withAmount) => new(Dev.ShaderStage.Fragment,
        new Dev.ShaderResources(Samplers: 1, UniformBuffers: 1),
        new Dictionary<Dev.ShaderFormat, Dev.ShaderCode> { [Dev.ShaderFormat.SpirV] = new(new byte[] { 3, 2, 35, 7 }, "main") }, "glow.frag.hlsl",
        new Dev.ShaderReflection(
            [new Dev.ShaderUniformBlock("Parameters", 0, 32, withAmount
                ? [new Dev.ShaderUniform("Tint", 0, 16), new Dev.ShaderUniform("Amount", 16, 4)]
                : [new Dev.ShaderUniform("Tint", 0, 16)])],
            [new Dev.ShaderTextureSlot("MainTexture", 0)]));

    private static (AssetCache Assets, DirectoryInfo Folder) Content(bool withAmount = true)
    {
        var folder = Directory.CreateTempSubdirectory("microengine-shader-graph-");
        Directory.CreateDirectory(Path.Combine(folder.FullName, "shaders"));
        File.WriteAllBytes(Path.Combine(folder.FullName, "shaders", "glow.frag.shader"), Compiled(withAmount).ToBytes());
        return (new AssetCache(new HeadlessGraphicsDevice(), folder.FullName), folder);
    }

    private static float[] Uniforms(Material2D material)
    {
        var uniforms = (byte[]?[])typeof(Material2D).GetField("_uniforms", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(material)!;
        return System.Runtime.InteropServices.MemoryMarshal.Cast<byte, float>(uniforms[0]).ToArray();
    }

    [TestMethod]
    public void A_graphs_material_is_its_compiled_file_with_the_graphs_defaults_set_once()
    {
        var (assets, folder) = Content();
        try
        {
            var material = assets.Material(Glow());
            Assert.AreSame(material, assets.Material("shaders/glow.frag.shader"), "the graph's material is the material of its compiled file");
            CollectionAssert.AreEqual(new[] { 1f, 0.5f, 0.25f, 1f, 0.75f }, Uniforms(material)[..5], "each parameter starts at the graph's default");

            material.Set("Amount", 0.2f);
            Assert.AreSame(material, assets.Material(Glow()), "the same graph gives the same material");
            Assert.AreEqual(0.2f, Uniforms(material)[4], "what the game set stays: defaults are set when the material is created");
        }
        finally
        {
            assets.Dispose();
            folder.Delete(recursive: true);
        }
    }

    [TestMethod]
    public void A_compiled_file_older_than_its_graph_is_refused_with_what_to_do()
    {
        var (assets, folder) = Content(withAmount: false);
        try
        {
            string message = Assert.ThrowsExactly<InvalidOperationException>(() => assets.Material(Glow())).Message;
            StringAssert.Contains(message, "'Amount'");
            StringAssert.Contains(message, "older version of the graph");
            StringAssert.Contains(message, "Build the game again");

            StringAssert.Contains(Assert.ThrowsExactly<AssetLoadException>(() => assets.Material(ShaderGraphBuilder.Fragment("missing", b => b.VertexColor))).Message,
                "not found");
        }
        finally
        {
            assets.Dispose();
            folder.Delete(recursive: true);
        }
    }
}

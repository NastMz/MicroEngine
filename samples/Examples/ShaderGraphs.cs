using System.Numerics;
using MicroEngine.Shaders;
using static MicroEngine.Shaders.ShaderMath;

namespace Examples;

/// <summary>
/// Shaders written as graphs in C#, with no HLSL: each public static <see cref="ShaderGraph"/> here is compiled by
/// `microengine shaders` into Content/shaders/&lt;name&gt;.frag.shader (at each build with MicroEngineShaderGraphs, see
/// Examples.csproj) and drawn with <c>Assets.Material(graph)</c> (Examples/ShaderGraphExample.cs).
/// </summary>
public static class GraphLooks
{
    #region pulse
    // Tint and pulse: the sprite's colour, pulled toward a glow colour and back with the game's clock.
    public static readonly ShaderGraph Pulse = ShaderGraphBuilder.Fragment("graph-pulse", g =>
    {
        var colour = g.MainTexture.Sample(g.UV) * g.VertexColor;
        var glow = g.Color("Glow", new Vector4(1f, 0.85f, 0.3f, 1f), "The colour the sprite pulses toward.");
        var pulse = Sin(g.Time * g.Float("Speed", 4f, description: "Radians per second.")) * 0.5f + 0.5f;
        // Colours are premultiplied: the glow is scaled by the sprite's alpha, so transparent pixels stay transparent.
        return Float4(Lerp(colour.RGB, glow.RGB * colour.A, pulse * g.Float("Strength", 0.6f, 0f, 1f)), colour.A);
    });
    #endregion

    #region water
    // Distortion: the water of Shaders/water.frag.hlsl, node for node. The picture above the surface, mirrored about
    // it and pushed sideways by a sine wave that travels with time, then mixed with the water's colour.
    public static readonly ShaderGraph Water = ShaderGraphBuilder.Fragment("graph-water", g =>
    {
        var surface = g.Float("Surface", 0.65f, 0f, 1f, "The v coordinate of the water line.");
        var depth = g.UV.Y - surface;
        var wave = Sin(depth * g.Float("Frequency", 9f) * Tau + g.Time * g.Float("Speed", 3f))
            * g.Float("Amplitude", 0.006f, 0f, 0.03f) * Saturate(depth * 8f);
        var mirrored = g.MainTexture.Sample(Float2(g.UV.X + wave, surface - depth));
        var tint = g.Color("Tint", new Vector4(0.16f, 0.30f, 0.62f, 0.45f), "The water's colour; its alpha is how much of it covers the reflection.");
        return Float4(Lerp(mirrored.RGB, tint.RGB, tint.A), 1f) * g.VertexColor;
    });
    #endregion

    #region dissolve
    // Compositing several inputs: the sprite, a second texture laid over it, procedural noise that burns it away and an
    // alpha clip that removes the burnt pixels.
    public static readonly ShaderGraph Dissolve = ShaderGraphBuilder.Fragment("graph-dissolve", g =>
    {
        var colour = g.MainTexture.Sample(g.UV) * g.VertexColor;
        var pattern = g.Texture("Pattern", "A texture laid over the sprite in overlay mode.").Sample(g.UV * 2f);
        var lit = Blend(colour, pattern * colour.A, 0.5f, "overlay");
        var amount = g.Float("Amount", 0.4f, 0f, 1f, "How much is burnt away.");
        var noise = FractalNoise(g.UV, 10f);
        // 0 at the burning edge, 1 a little inside it; the edge glows.
        var inside = Smoothstep(amount, amount + 0.08f, noise);
        var edge = g.Color("Edge", new Vector4(1f, 0.45f, 0.1f, 1f));
        var burnt = Lerp(Float4(edge.RGB * colour.A, colour.A), lit, inside) * Step(amount, noise);
        g.AlphaClip(0.01f);   // pixels with less alpha than this are not drawn at all
        return burnt;
    });
    #endregion
}

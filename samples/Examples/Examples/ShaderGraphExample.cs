using System.Numerics;
using MicroEngine;
using MicroEngine.Core;
using MicroEngine.Graphics;
using MicroEngine.Scenes;

namespace Examples;

/// <summary>
/// Shaders built as graphs in C# (ShaderGraphs.cs), with no HLSL: water that mirrors the picture above it, a sprite
/// that pulses and a sprite that burns away over a second texture. Each graph is a material by the graph itself,
/// with its parameters' defaults already set. The shaders run on a graphics device with custom shaders
/// (<c>--graphics sdl-gpu</c>); on any other the same code draws with each material's fallback, and the scene says so.
/// </summary>
public sealed class ShaderGraphExample : Scene
{
    private const float Surface = 118;   // the water line, in canvas pixels
    private static readonly RectF Whole = new(0, 0, 320, 180), Water = new(0, Surface, 320, 180 - Surface);
    private static readonly RectF Frame = new(0, 0, 16, 16);   // the first frame of hero.png

    private AssetCache? _assets;
    private Material2D _water = null!, _pulse = null!, _dissolve = null!;
    private RenderTarget2D _above = null!, _pattern = null!;
    private Texture _hero = null!;
    private float _amount = 0.3f;

    #region setup
    public override void Enter()
    {
        _assets = Assets.CreateScope("graphs");
        // Each graph's compiled file, Content/shaders/<name>.frag.shader, with the defaults the graph gives.
        _water = _assets.Material(GraphLooks.Water);
        _pulse = _assets.Material(GraphLooks.Pulse, new MaterialFallback(Tint: Color.Hex("ffcd75")));
        _dissolve = _assets.Material(GraphLooks.Dissolve);
        _above = _assets.RenderTarget("graphs/above", 320, 180, TextureFilter.Nearest);
        _hero = _assets.Texture("hero.png");
        // The dissolve's second input: a texture of the game's, given by the name the graph declares.
        _pattern = _assets.RenderTarget("graphs/pattern", 8, 8, TextureFilter.Nearest);
        _dissolve.SetTexture("Pattern", _pattern.Texture);
    }

    public override void Exit() => _assets?.Dispose();
    #endregion

    public override void Update(float dt)
    {
        if (Input.Pressed("pause")) { Game.Scenes.Pop(); return; }
        _amount = Math.Clamp(_amount + Input.Vector("left", "right", "up", "down").X * 0.4f * dt, 0, 1);
    }

    public override void Draw(IRenderer r)
    {
        // A checker for the dissolve's pattern, drawn into its target.
        r.PushTarget(_pattern);
        for (int i = 0; i < 64; i++) r.FillRect(new RectF(i % 8, i / 8, 1, 1), (i % 8 + i / 8) % 2 == 0 ? Color.Hex("ffffff") : Color.Hex("333c57"));
        r.PopTarget();

        r.PushTarget(_above);
        r.FillGradient(new RectF(0, 0, 320, Surface), Color.Hex("29366f"), Color.Hex("ef7d57"));
        r.FillCircle(new Vector2(250, 50), 18, Color.Hex("ffcd75"));
        r.FillEllipse(new Vector2(60, Surface + 6), 90, 40, Color.Hex("257179"));
        r.FillRect(Water, Color.Hex("3b5dc9"));
        r.PopTarget();
        r.Draw(_above.Texture, Whole, Vector2.Zero, Color.White);

        #region draw
        // Parameters by the names the graphs give; Time is the game's clock, set like any parameter.
        _water.Set("Time", Age);
        _water.Set("Surface", Surface / 180);
        r.PushState(DrawState.Opaque with { Material = _water });
        r.Draw(_above.Texture, Water, new Vector2(0, Surface), Color.White);
        r.PopState();

        _pulse.Set("Time", Age);
        r.PushState(new DrawState(Material: _pulse));
        r.DrawStretched(_hero, Frame, new RectF(96, 44, 48, 48), Color.White);
        r.PopState();

        _dissolve.Set("Amount", _amount);
        r.PushState(new DrawState(Material: _dissolve));
        r.DrawStretched(_hero, Frame, new RectF(176, 44, 48, 48), Color.White);
        r.PopState();
        #endregion

        if (!_water.IsSupported) Font.DrawCentered(r, "THE SHADERS NEED --GRAPHICS SDL-GPU", new Vector2(160, 150), Color.White);
        Heading.Draw(r, Font, "SHADER GRAPHS", "LEFT/RIGHT: BURN");
    }
}

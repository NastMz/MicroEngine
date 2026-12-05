using System.Numerics;
using MicroEngine;
using MicroEngine.Graphics;
using MicroEngine.Physics;
using MicroEngine.Scenes;
using MicroEngine.Tiled;
using MicroEngine.World;

namespace TiledLevel;

/// <summary>
/// The level of <see cref="TiledLevelGame.Map"/>, played: the hero runs and jumps over the objects whose
/// <c>bodyType</c> property the level designer set, and collects the objects of class <c>coin</c>.
/// </summary>
public sealed class LevelScene(TiledLevelGame game) : Scene
{
    public const float Gravity = 2600, RunSpeed = 420, JumpSpeed = 1250, MaxFall = 1600;
    // The hero's sprite is 128 × 160; it collides with a narrower box at its feet.
    public static readonly Vector2 HeroBox = new(64, 140);

    private readonly List<RectF> _solids = [];
    private readonly List<TiledObject> _coins = [];
    private TiledObject _heroSprite = null!;
    private CharacterController2D _hero = null!;
    private bool _facingLeft;

    /// <summary>The hero's collision box, in map pixels.</summary>
    public RectF Hero => new(_hero.Position.X, _hero.Position.Y, HeroBox.X, HeroBox.Y);
    /// <summary>The solid rectangles read from the map.</summary>
    public IReadOnlyList<RectF> Solids => _solids;
    /// <summary>How many coins the map holds and how many are left.</summary>
    public int CoinsTotal { get; private set; }
    public int CoinsLeft => _coins.Count;
    /// <summary>Whether the hero stood on something after the last step.</summary>
    public bool OnGround => _hero.IsGrounded;

    public override void Enter()
    {
        var map = game.Map;
        #region level
        // The map is data: this game decides what its classes and properties mean.
        foreach (var o in map.Objects)
        {
            if (o.Properties.String("bodyType") is "static" or "dynamic") _solids.Add(o.TurnedBounds);
            if (o.Class == "coin") _coins.Add(o);
            if (o.Class == "hero") _heroSprite = o;
        }
        #endregion

        #region physics
        // What the map calls solid is one static body of the scene's physics world, a box per object.
        var world = Physics.World;
        var ground = world.CreateBody(default, BodyDescription.Static());
        foreach (var solid in _solids) world.AddShape(ground, ShapeDescription.Box(solid.Size, solid.Center));
        // The hero is a character in that world. Its box stands where the sprite's feet are: a tile object's position
        // is its bottom-left corner. Every jump has the same height (JumpReleaseGravityScale 1).
        var corner = new Vector2(_heroSprite.Position.X + (_heroSprite.Size.X - HeroBox.X) / 2, _heroSprite.Position.Y - HeroBox.Y);
        _hero = Physics.Track(CharacterController2D.Create(world, default, corner, HeroBox,
            new CharacterMotion { Gravity = Gravity, MaxFallSpeed = MaxFall, MoveSpeed = RunSpeed, JumpSpeed = JumpSpeed, JumpReleaseGravityScale = 1 },
            offset: HeroBox / 2));
        #endregion
        CoinsTotal = _coins.Count;
        WorldCamera = Game.CreateCamera();
        WorldCamera.Bounds = new RectF(0, 0, map.PixelWidth, map.PixelHeight);
        WorldCamera.CenterOn(Hero.Center);
    }

    public override void Update(float dt)
    {
        float run = Input.Axis("left", "right");
        if (run != 0) _facingLeft = run < 0;
        // Gravity, the jump and what stops the hero are the controller's; the scene says what the player asks for.
        _hero.Step(dt, new CharacterInput(run, JumpPressed: Input.Pressed("confirm"), JumpHeld: Input.Down("confirm")));
        var hero = Hero;
        _coins.RemoveAll(c => c.TurnedBounds.Intersects(hero));
        WorldCamera!.CenterOn(hero.Center);
    }

    public override void Draw(IRenderer r)
    {
        #region draw
        // Layer by layer, as Tiled shows them, each shifted by its parallax. The "game" layer's objects move, so the
        // scene draws them where the game has them instead of where the map placed them.
        var map = game.Map;
        foreach (var layer in map.ObjectLayers)
        {
            var shift = map.ParallaxShift(layer, WorldCamera!.Center);
            if (layer.Name != "game") game.Sprites.Draw(r, layer, WorldCamera, Age, shift);
            else
            {
                foreach (var coin in _coins) game.Sprites.Draw(r, coin, Age);
                var feet = new Vector2(Hero.Center.X - _heroSprite.Size.X / 2, Hero.Bottom);
                game.Sprites.Draw(r, _heroSprite with { Position = feet, Orientation = _facingLeft ? TileOrientation.FlipX : TileOrientation.None });
            }
        }
        #endregion
    }

    public override void DrawUi(IRenderer ui) =>
        Font.Draw(ui, $"COINS {CoinsTotal - CoinsLeft}/{CoinsTotal}   MOVE: ARROWS   JUMP: Z", new Vector2(16, 16), Color.White, 2);
}

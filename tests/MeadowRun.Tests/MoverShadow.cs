using System.Globalization;
using System.Numerics;
using MeadowRun.Content;
using MeadowRun.Gameplay;
using MicroEngine;

namespace MeadowRun.Tests;

/// <summary>
/// Pip's step (the engine's character controller, <see cref="Player.Step"/>) compared with the mover the game had
/// before (<see cref="ReferenceMover"/>), on every step of a stage (see <see cref="MoverDifferentialTests"/>).
/// </summary>
/// <remarks>
/// The stage calls the shadow just before each step of Pip. The shadow builds the reference in the state Pip is in,
/// steps both with the same input over the same tiles and platforms, compares them exactly (position, velocity,
/// facing, ground, the platform ridden, the jump that can be cut, the skid, the coyote, buffer and drop timers, the
/// air time and landing impact, the events and the block bumped), and puts Pip back as he was: the stage then makes
/// the step itself. Every step starts from the same state in both, so no difference can hide behind an earlier one.
/// </remarks>
internal sealed class MoverShadow
{
    private readonly Stage _stage;
    private Vector2 _lastPosition, _lastVelocity;
    private bool _stepped;

    /// <summary>Steps in which both movers ran.</summary>
    public int Steps { get; private set; }
    /// <summary>Steps before which the stage had changed Pip since his last step (a stomp, a spring, a hit, the goal).</summary>
    public int Interventions { get; private set; }
    /// <summary>For each step compared, Pip before it and the input: his position, velocity, ground and jump state.</summary>
    public List<(Vector2 Position, Vector2 Velocity, bool Grounded, bool Jumping, PlayerInput Input)> Situations { get; } = [];
    /// <summary>Kinds of step compared: a name (landing, jump, drop, platform, head bump...) and how many.</summary>
    public Dictionary<string, int> Kinds { get; } = [];
    /// <summary>Steps that the two movers started in the same state and ended apart: the step, and both results.</summary>
    public List<string> Divergences { get; } = [];

    /// <summary>Shadows <paramref name="stage"/>'s Pip from now on.</summary>
    public MoverShadow(Stage stage)
    {
        _stage = stage;
        stage.PipSteppingForTesting = OnPipStep;
    }

    private void OnPipStep(float dt, PlayerInput input)
    {
        var pip = _stage.Player;
        if (_stepped && (pip.Position != _lastPosition || pip.Velocity != _lastVelocity)) Interventions++;

        // The platforms as the stage left them for this step, without their reaction to being stood on.
        var rides = new List<IRideable>();
        IRideable? riding = null;
        foreach (var platform in _stage.Platforms)
        {
            rides.Add(new Ride(platform.Bounds, platform.Delta));
            if (ReferenceEquals(platform, pip.Riding)) riding = rides[^1];
        }
        Assert.AreEqual(pip.Riding is null, riding is null, "the platform Pip rides is one of the stage's");

        var before = pip.Save();
        var reference = ReferenceMover.From(pip, riding);
        var was = (pip.Position, pip.Velocity, pip.Grounded, pip.Jumping, Riding: pip.Riding is not null, pip.BumpedTile);
        Situations.Add((was.Position, was.Velocity, was.Grounded, was.Jumping, pip.Controllable ? input : default));

        reference.Step(dt, input, _stage.Level, rides);
        pip.Step(dt, input, rides);
        Steps++;
        Count(was, reference, pip.Controllable ? input : default);

        var body = pip.Save().Body;
        var differs = new List<string>();
        void Check<T>(string name, T game, T expected) where T : IEquatable<T>
        {
            if (!game.Equals(expected)) differs.Add(string.Create(CultureInfo.InvariantCulture, $"{name}: {game} for {expected}"));
        }
        Check("x", pip.Position.X, reference.Position.X);
        Check("y", pip.Position.Y, reference.Position.Y);
        Check("vx", pip.Velocity.X + 0f, reference.Velocity.X + 0f);
        Check("vy", pip.Velocity.Y + 0f, reference.Velocity.Y + 0f);
        Check("facing", pip.Facing, reference.Facing);
        Check("grounded", pip.Grounded, reference.Grounded);
        Check("skidding", pip.Skidding, reference.Skidding);
        Check("jumping", pip.Jumping, reference.Jumping);
        Check("coyote", body.CoyoteTime, reference.CoyoteTimer);
        Check("buffer", body.JumpBuffer, reference.BufferTimer);
        Check("drop", body.DropThroughTime, reference.DropTimer);
        Check("land impact", pip.LandImpact, reference.LandImpact);
        Check("air time", pip.AirTime, reference.AirTime);
        Check("riding", rides.IndexOf(pip.Riding!), rides.IndexOf(reference.Riding!));
        Check("events", (int)pip.Events, (int)reference.Events);
        Check("bumped", pip.BumpedTile, reference.BumpedTile);
        Check("invulnerable", pip.Invulnerable, reference.Invulnerable);
        if (differs.Count > 0)
            Divergences.Add(string.Create(CultureInfo.InvariantCulture,
                $"step {Steps}: {string.Join("; ", differs)}; before pos=({was.Position.X:R}, {was.Position.Y:R}) vel=({was.Velocity.X:R}, {was.Velocity.Y:R}) grounded={was.Grounded} jumping={was.Jumping} riding={was.Riding}; input {input}; reference pos=({reference.Position.X:R}, {reference.Position.Y:R}) vel=({reference.Velocity.X:R}, {reference.Velocity.Y:R}) events={reference.Events}"));

        (_lastPosition, _lastVelocity, _stepped) = (pip.Position, pip.Velocity, true);
        pip.Restore(before);
    }

    private void Count((Vector2 Position, Vector2 Velocity, bool Grounded, bool Jumping, bool Riding, (int X, int Y) Bumped) before, ReferenceMover expected, PlayerInput input)
    {
        void Add(string kind) => Kinds[kind] = Kinds.GetValueOrDefault(kind) + 1;
        var e = expected.Events;
        if ((e & PlayerEvents.Jumped) != 0) Add(before.Grounded ? "jump" : "coyote jump");
        if ((e & PlayerEvents.Landed) != 0) Add(expected.Riding is not null ? "landing on a platform" : "landing");
        if ((e & PlayerEvents.Skid) != 0) Add("skid");
        if ((e & PlayerEvents.DroppedThrough) != 0) Add("drop through a plank");
        if ((e & PlayerEvents.HeadBump) != 0) Add(_stage.Level.Tiles[expected.BumpedTile.X, expected.BumpedTile.Y] == Tile.HiddenLife ? "hidden block" : "head bump");
        if (before.Velocity.X == 0 && input.Axis == 0 && !before.Riding && expected.Position.X != before.Position.X) Add("corner nudge");
        if (before.Riding && expected.Riding is not null) Add("riding a platform");
        if (before.Riding && (e & PlayerEvents.Jumped) != 0) Add("jump off a platform");
        if (before.Velocity.X != 0 && expected.Velocity.X == 0 && input.Axis != 0) Add("wall stop");
        if (before.Grounded && !expected.Grounded && e == PlayerEvents.None) Add("ledge");
        if (before.Jumping && !input.JumpHeld && before.Velocity.Y < 0) Add("jump cut");
        if (!before.Jumping && before.Velocity.Y < 0 && !before.Grounded) Add("rising after a launch");
        if (expected.DropTimer > 0) Add("inside the drop window");
        if (_stage.Phase != StagePhase.Playing) Add(_stage.Phase == StagePhase.WalkOff ? "walk off the goal" : "victory pose");
        if (_stage.Boss is { Active: true }) Add("boss fight");
    }

    /// <summary>A platform as the stage left it in this step, without the stage's own reaction to being stood on.</summary>
    private sealed class Ride(RectF bounds, Vector2 delta) : IRideable
    {
        public RectF Bounds => bounds;
        public Vector2 Delta => delta;
        public void StoodOn() { }
    }
}

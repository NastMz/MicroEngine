using System.Numerics;
using MeadowRun.Art;
using MeadowRun.Content;
using MicroEngine;
using MicroEngine.Kernel;
using MicroEngine.Physics;
using MicroEngine.Physics.Tiles;

namespace MeadowRun.Gameplay;

/// <summary>Something Pip can stand on that moves: it reports its bounds and its movement this step.</summary>
public interface IRideable
{
    RectF Bounds { get; }
    Vector2 Delta { get; }
    void StoodOn();
}

/// <summary>What happened to Pip during one step; the stage turns these into sound and particles.</summary>
[Flags]
public enum PlayerEvents
{
    None = 0,
    Jumped = 1,
    Landed = 2,
    HeadBump = 4,
    Skid = 8,
    DroppedThrough = 16,
}

/// <summary>
/// Pip: the engine's character controller over the level's tiles with the feel of <see cref="Motion"/>, and the two
/// rules that are this game's own, written after each step: a hidden block stops a head that comes up under it, and a
/// moving platform catches Pip a little before and after he touches it. Pure simulation (no drawing, no audio), so
/// the feel is unit-testable.
/// </summary>
public sealed class Player : IStateHashed
{
    public const int Width = 12, Height = 14;
    /// <summary>The layer of the platforms: Pip's body does not collide with it, the game's rule decides when he stands on one.</summary>
    private const ulong Rides = 1UL << 8;

    /// <summary>How Pip moves, from the numbers of <see cref="Tuning"/>.</summary>
    public static readonly CharacterMotion Motion = new()
    {
        // On the ground: two speeds, friction, a skid when turning at speed.
        MoveSpeed = Tuning.WalkSpeed, Acceleration = Tuning.GroundAccel,
        RunSpeed = Tuning.RunSpeed, RunAcceleration = Tuning.RunAccel,
        Deceleration = Tuning.GroundFriction, OverspeedDeceleration = Tuning.GroundFriction,
        SkidDeceleration = Tuning.SkidDecel, SkidSpeed = 30,
        // In the air: less steering, little drag, and a run's momentum is kept.
        AirAcceleration = Tuning.AirAccel, AirDeceleration = Tuning.AirDrag, AirOverspeedDeceleration = 0,
        // The jump: higher with a run-up, lighter while held, heavier on release, floaty at the top, a fall clamp.
        JumpSpeed = Tuning.JumpSpeed, RunJumpBonus = Tuning.RunJumpBonus,
        Gravity = Tuning.RiseGravity,
        JumpReleaseGravityScale = Tuning.ReleaseGravity / Tuning.RiseGravity,
        ApexGravityScale = Tuning.ApexGravity / Tuning.RiseGravity, ApexSpeed = Tuning.ApexThreshold,
        FallGravityScale = Tuning.FallGravity / Tuning.RiseGravity, MaxFallSpeed = Tuning.TerminalVelocity,
        // Forgiveness: coyote time, a buffered jump, a landing a pixel early, a nudge past a ceiling's corner.
        CoyoteTime = Tuning.CoyoteTime, JumpBuffer = Tuning.JumpBuffer, LandingReach = 1,
        CornerCorrection = Tuning.CornerCorrection, CeilingReboundSpeed = 20,
        // Down and jump drops through a plank; a jump leaves a platform before the platform moves Pip.
        DropThroughTime = Tuning.DropThroughTime, DropWithJump = true,
        Order = CharacterStepOrder.ActThenCarry,
    };

    private readonly Level _level;
    private readonly TilePhysicsWorld2D _world = new();
    private readonly CharacterController2D _body;
    /// <summary>A shape per platform of the stage, in the stage's order, moved to where the platform is before each step.</summary>
    private readonly List<ShapeId> _rides = [];

    public Vector2 Position { get => _body.Position; set => _body.Position = value; }
    public Vector2 Velocity { get => _body.Velocity; set => _body.Velocity = value; }
    public int Facing { get; private set; } = 1;
    public bool Grounded => _body.IsGrounded;
    public bool Skidding => _body.IsSkidding;
    /// <summary>Whether a jump is rising and releasing jump still cuts it short.</summary>
    public bool Jumping => _body.IsJumping;
    public float LandImpact { get; private set; }
    public float AirTime { get; private set; }
    public IRideable? Riding { get; private set; }
    public PlayerEvents Events { get; private set; }
    /// <summary>Tile hit by Pip's head this step (valid when <see cref="PlayerEvents.HeadBump"/> is set).</summary>
    public (int X, int Y) BumpedTile { get; private set; }

    public PipForm Form { get; set; } = PipForm.Sprout;
    public float Invulnerable { get; set; }
    /// <summary>When false (cutscenes, flag slide) input is ignored but physics still runs.</summary>
    public bool Controllable { get; set; } = true;

    public RectF Bounds => new(Position.X, Position.Y, Width, Height);
    public Vector2 Feet => new(Position.X + Width / 2f, Position.Y + Height);
    public Vector2 Center => Bounds.Center;

    /// <summary>Pip in <paramref name="level"/>, his top-left corner at <paramref name="position"/>.</summary>
    public Player(Level level, Vector2 position)
    {
        _level = level;
        // The grid is read at every move, so a broken brick or a sealed gate changes what Pip collides with at once.
        _world.AddTiles(_world.CreateBody(default, BodyDescription.Static()), level.Grid);
        var size = new Vector2(Width, Height);
        _body = CharacterController2D.Create(_world, default, position, size, Motion, mask: CollisionLayers.All & ~Rides, offset: size / 2);
    }

    /// <summary>Pip's whole movement state (<see cref="Save"/>).</summary>
    public readonly record struct Saved(CharacterState Body, int Facing, float LandImpact, float AirTime, IRideable? Riding, PlayerEvents Events, (int X, int Y) BumpedTile, float Invulnerable);

    /// <summary>Copies the movement state, to try a move and take it back with <see cref="Restore"/> (a planner trying jumps).</summary>
    public Saved Save() => new(_body.Snapshot(), Facing, LandImpact, AirTime, Riding, Events, BumpedTile, Invulnerable);

    /// <summary>Puts back a state taken with <see cref="Save"/>.</summary>
    public void Restore(in Saved saved)
    {
        _body.Restore(saved.Body);
        (Facing, LandImpact, AirTime, Riding, Events, BumpedTile, Invulnerable) = (saved.Facing, saved.LandImpact, saved.AirTime, saved.Riding, saved.Events, saved.BumpedTile, saved.Invulnerable);
    }

    /// <summary>
    /// Hashes the whole movement state: position, velocity, facing, ground and jump flags, the coyote, buffer, drop and
    /// invulnerability timers, landing impact, air time, this step's events and bumped tile, form and control, and
    /// whether Pip rides a platform (the platform itself is hashed with the stage).
    /// </summary>
    public void HashState(StateHasher hash)
    {
        var body = _body.Snapshot();
        hash.Add(body.Position);
        hash.Add(body.Velocity + Vector2.Zero);   // a zero is +0 whatever sign the controller's arithmetic left on it
        hash.Add(Facing);
        hash.Add(Grounded);
        hash.Add(Skidding);
        hash.Add(Jumping);
        hash.Add(body.CoyoteTime);
        hash.Add(body.JumpBuffer);
        hash.Add(body.DropThroughTime);
        hash.Add(LandImpact);
        hash.Add(AirTime);
        hash.Add(Riding is not null);
        hash.Add((int)Events);
        hash.Add(BumpedTile.X);
        hash.Add(BumpedTile.Y);
        hash.Add((int)Form);
        hash.Add(Invulnerable);
        hash.Add(Controllable);
    }

    /// <summary>Throws Pip upward (a stomp's bounce, a spring). When <paramref name="cuttable"/>, releasing jump shortens it (variable height).</summary>
    public void Launch(float speed, bool cuttable = true)
    {
        _body.Launch(Velocity with { Y = -speed }, cuttable);
        Riding = null;
    }

    /// <summary>One step of Pip with <paramref name="input"/>; <paramref name="rideables"/> are the stage's platforms, where they are now.</summary>
    public void Step(float dt, PlayerInput input, IReadOnlyList<IRideable>? rideables = null)
    {
        if (!Controllable) input = default;
        PlaceRides(rideables);
        float top = Position.Y, bottom = top + Height;
        // Down and jump drops through a plank, not through a platform Pip rides.
        _body.Step(dt, new CharacterInput(input.Axis, input.JumpPressed, input.JumpHeld, Drop: input.Down && Riding is null, Run: input.RunHeld));
        if (input.Axis != 0 && !Skidding) Facing = input.Axis;

        var e = _body.Events;
        Events = ((e & CharacterEvents.Jumped) != 0 ? PlayerEvents.Jumped : 0)
            | ((e & CharacterEvents.Skidded) != 0 ? PlayerEvents.Skid : 0)
            | ((e & CharacterEvents.DroppedThrough) != 0 ? PlayerEvents.DroppedThrough : 0);
        bool ceiling = (e & CharacterEvents.HitCeiling) != 0;
        if (ceiling) Bump(FindBumpedTile());

        // A hidden block is no tile of the grid until it is found: a head that comes up from under it, in its column,
        // finds it. Pip stops under it, where other ceilings send him down.
        var now = Position;
        if (ceiling || now.Y < top)
        {
            int row = (int)MathF.Floor((ceiling ? now.Y - 0.5f : now.Y) / Level.TileSize), column = (int)MathF.Floor(Center.X / Level.TileSize);
            float under = (row + 1) * Level.TileSize;
            if (row >= 0 && top >= under - 0.01f && _level.Tiles[column, row] == Tile.HiddenLife)
            {
                Position = new Vector2(now.X, under);
                _body.Launch(Velocity with { Y = 0 });
                Bump((column, row));
            }
        }

        // A moving platform is a one-way floor with some reach: it catches Pip when his feet were above it (or up to
        // 2.5 px inside it) and are now within half a pixel over its top or below it, a pixel in from its ends.
        Riding = null;
        if (Velocity.Y >= 0 && rideables is not null)
            for (int i = 0; i < rideables.Count; i++)
            {
                var ride = rideables[i];
                var b = ride.Bounds;
                if (Bounds.Right <= b.Left + 1 || Bounds.Left >= b.Right - 1) continue;
                if (bottom <= b.Top - Math.Min(0, ride.Delta.Y) + 2.5f && Bounds.Bottom >= b.Top - 0.5f)
                {
                    _body.StandOn(_rides[i], new Vector2(Position.X, b.Top - Height));
                    Riding = ride;
                    ride.StoodOn();
                    break;
                }
            }

        if (Grounded)
        {
            if ((_body.Events & CharacterEvents.Landed) != 0)
            {
                Events |= PlayerEvents.Landed;
                LandImpact = MathF.Min(1, AirTime / 0.6f);
            }
            AirTime = 0;
        }
        else AirTime += dt;
        Invulnerable = MathF.Max(0, Invulnerable - dt);
    }

    private void Bump((int X, int Y) tile)
    {
        BumpedTile = tile;
        Events |= PlayerEvents.HeadBump;
    }

    /// <summary>Puts each platform's shape where the platform is, so the one Pip stands on carries him by what it moved.</summary>
    private void PlaceRides(IReadOnlyList<IRideable>? rideables)
    {
        for (int i = 0; i < (rideables?.Count ?? 0); i++)
        {
            var bounds = rideables![i].Bounds;
            if (i == _rides.Count)
                _rides.Add(_world.AddShape(_world.CreateBody(default, BodyDescription.Kinematic(bounds.Position)), ShapeDescription.Box(bounds.Size, bounds.Size / 2).InLayers(Rides, CollisionLayers.All)));
            _world.SetPosition(_world.BodyOf(_rides[i]), bounds.Position);
        }
    }

    /// <summary>The block bumped is the one over the middle of Pip's head, else the one over a corner of it.</summary>
    private (int X, int Y) FindBumpedTile()
    {
        int row = (int)MathF.Floor((Bounds.Top - 1) / Level.TileSize);
        int center = (int)MathF.Floor(Center.X / Level.TileSize);
        if (_level.IsSolid(center, row)) return (center, row);
        int left = (int)MathF.Floor(Bounds.Left / Level.TileSize), right = (int)MathF.Floor((Bounds.Right - 0.01f) / Level.TileSize);
        return _level.IsSolid(left, row) ? (left, row) : (right, row);
    }
}

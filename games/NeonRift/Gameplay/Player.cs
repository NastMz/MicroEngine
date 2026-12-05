using System.Numerics;
using NeonRift.Art;
using MicroEngine;
using MicroEngine.Graphics;
using MicroEngine.Kernel;
using MicroEngine.Physics;
using MicroEngine.Scenes;
using Names = NeonRift.Art.GameContent.Sprites;

namespace NeonRift.Gameplay;

/// <summary>One update's worth of player intent, decoupled from devices so tests can drive it.</summary>
public readonly record struct PlayerInput(bool Left, bool Right, bool Up, bool Down, bool Jump, bool JumpHeld, bool Fire, bool Lock)
{
    public static readonly PlayerInput None = new();
}

public enum PlayerState { Alive, Dying, Waiting }

/// <summary>
/// Vela. Runs, somersault-jumps, drops through platforms and aims in eight directions: up and the
/// diagonals by holding a direction, prone by crouching on the ground, straight down while airborne.
/// Holding "lock" plants her feet so diagonals can be aimed without walking. Each life takes
/// <see cref="MaxHealth"/> hits, with a short flashing invulnerability after each one; pits and lava
/// are always fatal.
/// </summary>
public sealed class Player : Actor
{
    private static readonly Color BarrierRing = Color.Hex("7af0ff");
    public const float RunSpeed = 118, Gravity = 1000, JumpSpeed = 400, MaxFall = 430;
    public const float RespawnInvulnerability = 3f, HitInvulnerability = 1.2f, BarrierTime = 10f;
    public const int MaxHealth = 3;
    private static readonly RectF StandBox = new(-6, -40, 12, 40);
    /// <summary>Vela's feel: a run with no inertia, one gravity, a jump cut to 45 % when the button is let go, ground a pixel under her feet is ground.</summary>
    private static readonly CharacterMotion Feel = new()
    {
        MoveSpeed = RunSpeed, Gravity = Gravity, MaxFallSpeed = MaxFall,
        JumpSpeed = JumpSpeed, JumpReleaseSpeedScale = 0.45f, JumpReleaseGravityScale = 1,
        CoyoteTime = 0, JumpBuffer = 0, LandingReach = 1, DropThroughTime = 0.25f,
    };
    /// <summary>The fall of a death: nothing steers it, nothing slows it and no released jump cuts it.</summary>
    private static readonly CharacterMotion Dead = Feel with { AirDeceleration = 0, Deceleration = 0, JumpReleaseSpeedScale = 1 };

    private float _cooldown, _lastShot = 10, _runTime;
    private readonly StateMachine<PlayerState> _life = new(PlayerState.Alive);
    private bool _somersault;
    private Vector2 _aim = Vector2.UnitX;

    public PlayerState State => _life.Current;
    public int Facing { get; private set; } = 1;
    public bool Crouching { get; private set; }
    public bool Somersault => _somersault && !Grounded;
    public Vector2 Aim => _aim;
    public float Invulnerable { get; set; }
    public int Health { get; private set; } = MaxHealth;
    public float Barrier { get; set; }
    public WeaponSpec Weapon { get; private set; } = WeaponSpec.Of(WeaponKind.Pulse);
    /// <summary>Developer switch for capture runs: shots and contact never kill (pits and lava still do).</summary>
    public bool God { get; set; }
    public bool Vulnerable => State == PlayerState.Alive && Invulnerable <= 0 && Barrier <= 0 && !God;
    /// <summary>Seconds in the state: the sum of its updates' steps (the death's spin and the wait before a respawn are timed on it).</summary>
    public float StateTime => _life.SummedTime;
    private protected override void AttachTo(IWorld world, EntityId id) => world.Attach<Player>(id, this);

    /// <summary>The body that enemy shots and contact test against; it shrinks when kneeling or tucked.</summary>
    public RectF Hurtbox => (Crouching ? _kneeling : Somersault ? _tucked : _standing).Offset(Position);
    private RectF _standing, _kneeling, _tucked;

    protected override void Joined()
    {
        Walks(StandBox, Feel);
        _standing = Stage.Art[Names.SpriteNames.HeroIdle0].Box(Names.Boxes.Hurt);
        _kneeling = Stage.Art[Names.SpriteNames.HeroCrouch0].Box(Names.Boxes.Hurt);
        _tucked = Stage.Art[Names.SpriteNames.HeroBackJump2].Box(Names.Boxes.Hurt);
    }

    public Player(Vector2 feet, WeaponKind weapon)
    {
        Position = feet;
        Hitbox = StandBox;
        Weapon = WeaponSpec.Of(weapon);
    }

    private static readonly float[] FootProbes = [-5f, 0, 5f];

    public void Equip(WeaponKind kind) => Weapon = WeaponSpec.Of(kind);

    /// <summary>
    /// Adds the actor's state, then the life state, facing, pose (crouch, somersault, grounded), aim, health,
    /// invulnerability and barrier, weapon, god mode and the timers that gate firing, dropping and the run cycle (it
    /// places the muzzle). The time since the last shot is left out: it only picks the drawn pose.
    /// </summary>
    public override void HashState(StateHasher hash)
    {
        base.HashState(hash);
        hash.Add(_life);
        hash.Add(Facing);
        hash.Add(Crouching);
        hash.Add(_somersault);
        hash.Add(Grounded);
        hash.Add(_aim);
        hash.Add(Health);
        hash.Add(Invulnerable);
        hash.Add(Barrier);
        hash.Add((int)Weapon.Kind);
        hash.Add(God);
        hash.Add(_cooldown);
        hash.Add(Legs);   // what the walk keeps between steps: the time left of a drop through a platform
        hash.Add(_runTime);
    }

    public void Step(float dt, PlayerInput input)
    {
        Update(dt);
        _life.Update(dt);
        Invulnerable = MathF.Max(0, Invulnerable - dt);
        Barrier = MathF.Max(0, Barrier - dt);
        _lastShot += dt;
        switch (State)
        {
            case PlayerState.Alive: Live(dt, input); break;
            case PlayerState.Dying: Fall(dt); break;
        }
    }

    private void Live(float dt, PlayerInput input)
    {
        int move = (input.Right ? 1 : 0) - (input.Left ? 1 : 0);
        int vertical = (input.Down ? 1 : 0) - (input.Up ? 1 : 0);
        bool wasGrounded = Grounded, planted = input.Lock && wasGrounded;
        Crouching = wasGrounded && input.Down && move == 0;
        if (move != 0) Facing = move;

        // Down and jump on a platform drops through it, starting two pixels down; any other jump from the ground is a somersault.
        bool jump = input.Jump && wasGrounded, drop = jump && input.Down && StandingOnPlatform();
        if (drop) Position += new Vector2(0, 2);
        else if (jump)
        {
            _somersault = true;
            Crouching = false;
            Stage.Sound("jump", 0.5f);
        }
        Walk(dt, new CharacterInput(Crouching || planted ? 0 : move, jump && !drop, input.JumpHeld, Drop: drop));
        Position = Position with { X = Math.Clamp(Position.X, Stage.Camera.View.Left + 8, Stage.Camera.View.Right - 8) };
        if (Grounded)
        {
            if (!wasGrounded && _somersault) Stage.Sound("land", 0.35f);
            _somersault = false;
        }
        _runTime = Grounded && Velocity.X != 0 ? _runTime + dt : 0;

        // Aim: horizontal follows facing unless only up/down is held.
        int ax = move != 0 ? move : 0, ay = vertical;
        if (Grounded && ay > 0 && ax == 0) ay = 0; // kneeling shoots forward
        if (ax == 0 && ay == 0) ax = Facing;
        _aim = Vector2.Normalize(new Vector2(ax, ay));

        _cooldown -= dt;
        if (input.Fire && _cooldown <= 0 && Actor.Count(Stage.PlayerShots) < Weapon.MaxOnScreen)
        {
            _cooldown = Weapon.Cooldown;
            _lastShot = 0;
            var muzzle = Muzzle();
            foreach (var dir in Weapon.Directions(_aim, Stage.Random))
                Stage.Spawn(new PlayerShot(Weapon, muzzle, dir * Weapon.Speed));
            Stage.Sound(Weapon.Sound, Weapon.Kind == WeaponKind.Rapid ? 0.35f : 0.5f);
            Stage.Flash(muzzle);
        }
    }

    private bool StandingOnPlatform()
    {
        int ts = Stage.Grid.TileSize;
        var feet = Position + new Vector2(0, 1);
        int y = (int)MathF.Floor(feet.Y / ts);
        bool any = false;
        foreach (float dx in FootProbes)
        {
            var flags = Stage.Grid.FlagsAt((int)MathF.Floor((feet.X + dx) / ts), y);
            if ((flags & MicroEngine.World.TileFlags.Solid) != 0) return false;
            any |= (flags & MicroEngine.World.TileFlags.OneWay) != 0;
        }
        return any;
    }

    /// <summary>World position where bullets appear for the current pose and aim.</summary>
    public Vector2 Muzzle()
    {
        if (Somersault || !Grounded && _aim.Y > 0.5f) return Position + new Vector2(0, -26) + _aim * 16;
        if (Crouching) return Position + new Vector2(22 * Facing, -24);
        var pose = GunPose;
        return Position + pose.Point(Names.Points.Shoulder, flipX: Facing < 0) + _aim * (pose.Point(Names.Points.Tip).X - pose.Point(Names.Points.Shoulder).X);
    }

    /// <summary>The frame of the sheet Vela's gun pose is drawn from: the standing shot, or the frame of the run she is in. Its points place the muzzle.</summary>
    private Sprite GunPose => Grounded && Velocity.X != 0 ? Stage.Art.Clip(Names.Clips.HeroRunShoot).Frames[RunFrame] : Stage.Art[Names.SpriteNames.HeroShoot0];

    /// <summary>The frame of the run cycle (the sheet gives its length and rate).</summary>
    public int RunFrame => Stage.Art.Clip(Names.Clips.HeroRunShoot).FrameIndexAt(_runTime);

    /// <summary>Applies one hit from a shot or an enemy. Returns false if the player was protected.</summary>
    public bool Hurt()
    {
        if (!Vulnerable) return false;
        Health--;
        if (Health <= 0) return Kill(force: true);
        Invulnerable = HitInvulnerability;
        Velocity = new Vector2(-Facing * 60, Grounded ? -140 : Velocity.Y);
        Stage.Sound("hit", 0.9f, 0.8f);
        Stage.Camera.Shake(0.2f);
        return true;
    }

    /// <summary>Starts the death fall (or, after falling into a pit, skips straight to the respawn wait). Returns false if the player was protected.</summary>
    public bool Kill(bool force = false, bool fell = false)
    {
        if (State != PlayerState.Alive || !force && !Vulnerable) return false;
        _life.Go(fell ? PlayerState.Waiting : PlayerState.Dying);
        Crouching = false;
        _somersault = false;
        Velocity = new Vector2(-Facing * 70, -260);
        Legs.Motion = Dead;
        Stage.Sound("player-death", 0.7f);
        Stage.Camera.Shake(0.4f);
        return true;
    }

    private void Fall(float dt)
    {
        Walk(dt);
        if (Grounded) Velocity = Velocity with { X = 0 };
        // Off the bottom of the map there is nothing left to show.
        if (StateTime > 1.3f || Position.Y > Stage.Def.PixelHeight + 60) _life.Go(PlayerState.Waiting);
    }

    /// <summary>Drops back in from the top of the screen at <paramref name="x"/>, briefly invulnerable.</summary>
    public void Respawn(float x, WeaponKind weapon)
    {
        Position = new Vector2(x, Stage.Camera.View.Top + 40);
        Teleport();
        Velocity = Vector2.Zero;
        Legs.Motion = Feel;
        _life.Go(PlayerState.Alive);
        Health = MaxHealth;
        Invulnerable = RespawnInvulnerability;
        _somersault = true;
        Facing = 1;
        Equip(weapon);
    }

    internal override void Render(IRenderer r, Assets art)
    {
        if (State == PlayerState.Waiting) return;
        if (Invulnerable > 0 && State == PlayerState.Alive && (int)(Invulnerable * 20) % 2 == 0) return;
        var feet = Vector2.Round(DrawPosition);
        bool flip = Facing < 0;
        if (Barrier > 0 && (Barrier > 2 || (int)(Barrier * 10) % 2 == 0))
        {
            r.SetBlendMode(BlendMode.Additive);
            var ring = art.Clip(Names.Clips.Charged).FrameAt(Age);
            r.DrawPivoted(ring, feet + new Vector2(0, -24), Age * 2, new Vector2(0.8f, 1.1f), BarrierRing.WithAlpha(0.7f));
            r.SetBlendMode(BlendMode.Alpha);
        }
        if (State == PlayerState.Dying)
        {
            r.DrawPivoted(art["hero_hurt0"], feet, Grounded ? -MathF.PI / 2 * Facing * 0.9f : StateTime * -9 * Facing, flipX: flip);
            return;
        }
        if (Somersault)
        {
            r.Draw(art.Clip(Names.Clips.HeroSomersault).FrameAt(Age), feet, flipX: flip);
            return;
        }
        if (!Grounded)
        {
            var frames = art.Frames("hero_jump");
            r.Draw(frames[Velocity.Y < 0 ? 1 : 3], feet, flipX: flip);
            return;
        }
        if (Crouching) { r.Draw(art["hero_crouch0"], feet, flipX: flip); return; }
        bool running = Velocity.X != 0;
        bool straight = MathF.Abs(_aim.Y) < 0.01f;
        if (straight)
        {
            if (running) r.Draw(art.Frames("hero_run-shoot")[RunFrame], feet, flipX: flip);
            else if (_lastShot < 0.7f) r.Draw(art["hero_shoot0"], feet, flipX: flip);
            else r.Draw(art.Clip(Names.Clips.HeroIdle).FrameAt(Age), feet, flipX: flip);
            return;
        }
        var rig = art.Rig(running ? Names.Strips.HeroRunShoot + RunFrame : Names.SpriteNames.HeroShoot0);
        float angle = MathF.Atan2(_aim.Y, MathF.Abs(_aim.X) < 0.01f ? 0.0001f : MathF.Abs(_aim.X));
        var shoulder = feet + rig.Body.Point(Names.Points.Shoulder, flip);
        r.Draw(rig.Body, feet, flipX: flip);
        r.DrawPivoted(rig.Arm, shoulder, flip ? -angle : angle, flipX: flip);
    }
}

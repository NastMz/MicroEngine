using System.Numerics;
using MeadowRun.Art;
using MeadowRun.Content;
using MeadowRun.Gameplay.Actors;
using MicroEngine;
using MicroEngine.Graphics;
using MicroEngine.Kernel;
using MicroEngine.Scenes;

namespace MeadowRun.Gameplay;

internal enum StagePhase { Playing, Dying, FlagSlide, WalkOff, Tally, Victory, Done }
internal enum StageOutcome { None, Died, Cleared, Won }

/// <summary>
/// One attempt at a level. Pure simulation plus effect requests (sound, shake, hit-stop, particles),
/// so the whole level can be played headlessly in tests. The play scene draws it and plays sounds.
/// </summary>
/// <remarks>
/// The stage keeps its actors and Pip's and the camera's drawn positions in a world (<see cref="Objects"/>: the play
/// scene's), which interpolates them for frames drawn between updates and holds the hit-stop on its clock. Whoever owns
/// the world steps it around every <see cref="Update"/>: the play scene's engine does, tests do it themselves.
/// </remarks>
internal sealed partial class Stage : IStateHashed
{
    public const float TimeUnitSeconds = 0.4f;
    private const int MaxSeeds = 2;

    private readonly List<PlatformActor> _platforms = [];
    private readonly Dictionary<(int, int), float> _bumps = [];
    private readonly Dictionary<(int, int), int> _multiCoins = [];
    private readonly List<Checkpoint> _checkpoints = [];
    private readonly EntityId _pip, _camera;
    private readonly StateMachine<StagePhase> _phase = new(StagePhase.Playing);
    private PlayerInput _input;
    private float _throwPose;
    private int _stompChain;
    private bool _hurryPlayed;

    public Level Level { get; }
    public Session Session { get; }
    public Player Player { get; }
    /// <summary>The world the stage's objects live in (the play scene's <see cref="Scene.Objects"/>).</summary>
    public IWorld Objects { get; }
    /// <summary>The actors that are not platforms, in the order they were spawned; destroyed ones are skipped at once.</summary>
    public Attachments<Actor> Actors => Objects.All<Actor>();
    public IReadOnlyList<PlatformActor> Platforms => _platforms;
    public Camera2D Camera { get; }
    public StagePhase Phase => _phase.Current;
    public StageOutcome Outcome { get; private set; }
    /// <summary>Seconds of stage time; drives platforms, fire bars and animation.</summary>
    public float Clock { get; private set; }
    /// <summary>Remaining time units (one unit = <see cref="TimeUnitSeconds"/>).</summary>
    public float TimeLeft { get; private set; }
    public int CheckpointReached { get; private set; }
    public GoalPole? Goal { get; private set; }
    public Grumbold? Boss { get; private set; }
    public RectF? CameraLock { get; private set; }
    public float ThrowPose => _throwPose;
    /// <summary>Whether a hit-stop holds the rules (the world's clock is frozen).</summary>
    public bool Frozen => Objects.Clock.Frozen;
    /// <summary>Where frames draw Pip: between his last two positions. Never read by the rules.</summary>
    public Vector2 PipDrawPosition => Objects.DrawPosition2D(_pip);
    /// <summary>Where frames draw the camera: between its last two positions. Never read by the rules.</summary>
    public Vector2 CameraDrawPosition => Objects.DrawPosition2D(_camera);
    /// <summary>Score awarded by the goal pole grab, shown in the tally.</summary>
    public int FlagScore { get; private set; }
    public int TimeBonus { get; private set; }
    /// <summary>
    /// Coins picked up in this attempt: what a clear records as the level's coins. The session's own counter cannot tell
    /// it, because every hundredth coin of the run turns into a life and the counter starts again.
    /// </summary>
    public int CoinsCollected { get; private set; }

    /// <summary>Sound requests: name, volume, pitch, pan.</summary>
    public Action<string, float, float, float>? SoundSink { get; set; }
    /// <summary>Music requests raised by the stage (boss intro, victory).</summary>
    public Action<string>? MusicSink { get; set; }
    /// <summary>Called for every enemy stomped (achievement progress).</summary>
    public Action? StompSink { get; set; }

    public Stage(Level level, Session session, IWorld objects, int checkpoint = 0)
    {
        Level = level ?? throw new ArgumentNullException(nameof(level));
        Session = session ?? throw new ArgumentNullException(nameof(session));
        Objects = objects ?? throw new ArgumentNullException(nameof(objects));
        // Pip and the camera are not actors: an entity each follows them, so the world interpolates them too.
        _pip = Objects.Create();
        _camera = Objects.Create();
        TimeLeft = level.Def.Time;
        Camera = new Camera2D(320, 180) { Bounds = level.Bounds, MaxShake = 4 };
        Player = new Player(level, level.StartPosition(level.Start)) { Form = session.Form };
        SpawnFromLevel(checkpoint);
        CheckpointReached = checkpoint;
        if (checkpoint > 0 && checkpoint <= _checkpoints.Count)
        {
            var cp = _checkpoints[checkpoint - 1];
            Player.Position = new Vector2(cp.Center.X - Player.Width / 2f, cp.Bounds.Bottom - Player.Height);
        }
        SnapCamera();
        Follow();

        // The attempt's phases: what each does every update and what ends it. The hits that end play (Die, the goal
        // pole, the Sunstone) change the phase from the rules, in the middle of an update. Times are the seconds in
        // the phase, summed step by step.
        _phase.State(StagePhase.Playing).OnUpdate(dt => UpdatePlaying(dt, _input));
        _phase.State(StagePhase.Dying).OnUpdate(UpdateDying)
            .When(() => _phase.SummedTime > 2.4f, StagePhase.Done).OnExit(() => Outcome = StageOutcome.Died);
        _phase.State(StagePhase.FlagSlide).OnUpdate(UpdateFlagSlide)
            .When(() => Player.Position.Y >= Goal!.Bottom - Player.Height && _phase.SummedTime > 0.6f, StagePhase.WalkOff)
            .OnExit(() => MusicSink?.Invoke("clear"));
        _phase.State(StagePhase.WalkOff).OnUpdate(UpdateWalkOff)
            .When(() => _phase.SummedTime > 1.9f, StagePhase.Tally).OnExit(() => Player.Controllable = false);
        _phase.State(StagePhase.Tally).OnUpdate(UpdateTally)
            .When(() => TimeLeft <= 0 && _phase.SummedTime > 2.0f, StagePhase.Done).OnExit(() => Outcome = StageOutcome.Cleared);
        _phase.State(StagePhase.Victory).OnUpdate(dt => StepPip(dt, default))
            .When(() => _phase.SummedTime > 4.2f, StagePhase.Done).OnExit(() => Outcome = StageOutcome.Won);
    }

    /// <summary>Moves Pip's and the camera's entities to where the rules left them.</summary>
    private void Follow()
    {
        Objects.Local(_pip).Position2D = Player.Position;
        Objects.Local(_camera).Position2D = Camera.Position;
    }

    /// <summary>
    /// Hashes the attempt: phase and outcome, clocks and timers, stomp chain, scores of the tally, coins picked up, the camera (its
    /// position wakes actors) and its lock, the tiles (bumped and broken blocks change them), the multi-coin bricks and
    /// Pip. The actors, the platforms and the hit-stop belong to the world (<see cref="Objects"/>), which the scene
    /// hashes. Leaves out what only presentation uses: particles, popups, block bump offsets, the throw pose, ambient
    /// emission and camera shake (the camera's own generator only moves the drawn view).
    /// </summary>
    public void HashState(StateHasher hash)
    {
        hash.Add(_phase);
        hash.Add((int)Outcome);
        hash.Add(DeathCause);
        hash.Add(Clock);
        hash.Add(TimeLeft);
        hash.Add(_stompChain);
        hash.Add(_hurryPlayed);
        hash.Add(_lastInputJumpHeld);
        hash.Add(CheckpointReached);
        hash.Add(FlagScore);
        hash.Add(TimeBonus);
        hash.Add(CoinsCollected);
        hash.Add(_look);
        hash.Add(Camera.Position);
        hash.Add(CameraLock.HasValue);
        if (CameraLock is { } view)
        {
            hash.Add(view.X);
            hash.Add(view.Y);
            hash.Add(view.Width);
            hash.Add(view.Height);
        }
        var tiles = Level.Tiles;
        hash.Add(tiles.Width);
        hash.Add(tiles.Height);
        for (int y = 0; y < tiles.Height; y++)
        for (int x = 0; x < tiles.Width; x++)
            hash.Add(tiles[x, y]);
        hash.Add(_multiCoins.Count);
        foreach (var ((x, y), left) in _multiCoins.OrderBy(e => e.Key))
        {
            hash.Add(x);
            hash.Add(y);
            hash.Add(left);
        }
        hash.Add(Player);
    }

    /// <summary>Adds an actor to the stage: platforms to <see cref="Platforms"/>, the others to <see cref="Actors"/>.</summary>
    public void Spawn(Actor actor)
    {
        if (actor is PlatformActor p)
        {
            _platforms.Add(p);
            Objects.Attach(p.Id, p);
        }
        else Objects.Attach(actor.Id, actor);
    }

    /// <summary>Gives the session a coin and counts it for this attempt.</summary>
    private void CollectCoin()
    {
        CoinsCollected++;
        Session.AddCoin();
    }

    public bool IsNearView(RectF bounds, float margin) => Camera.View.Inflate(margin).Intersects(bounds);

    /// <summary>
    /// Advances the stage by one update. <paramref name="dt"/> is the engine's step: block bumps, effects and camera
    /// shake always advance by it; the rules advance by the step of the world's clock, which is 0 during a hit-stop.
    /// </summary>
    public void Update(float dt, PlayerInput input)
    {
        UpdateBumps(dt);
        UpdateEffects(dt);
        Camera.Update(dt);
        float step = Objects.Clock.Delta;
        if (step == 0) return;
        Simulate(step, input);
        Follow();
    }

    private void Simulate(float dt, PlayerInput input)
    {
        Clock += dt;
        _throwPose = MathF.Max(0, _throwPose - dt);
        _input = input;
        _phase.Update(dt);
        if (Phase != StagePhase.Dying) FollowCamera(dt);
        EmitAmbient(dt);
    }

    private void UpdatePlaying(float dt, PlayerInput input)
    {
        NoteInput(input);
        TimeLeft = MathF.Max(0, TimeLeft - dt / TimeUnitSeconds);
        if (!_hurryPlayed && TimeLeft <= 100 && Level.Def.Time > 100)
        {
            _hurryPlayed = true;
            Sfx("hurry", 1, 1);
            Popup("HURRY!", Player.Center + new Vector2(0, -24), Pal.Coral);
        }

        foreach (var p in _platforms) p.Update(dt);
        float previousBottom = Player.Bounds.Bottom;
        float fallSpeed = Player.Velocity.Y;
        StepPip(dt, input);
        if (Player.Grounded) _stompChain = 0;
        HandlePlayerEvents(fallSpeed);

        if (Player.Form == PipForm.Ember && input.RunPressed && SeedCount() < MaxSeeds)
        {
            Spawn(new SeedShot(this, Player.Center + new Vector2(Player.Facing * 8, -2), Player.Facing));
            _throwPose = 0.16f;
            Sfx("throw", 1, 0.7f, Player.Center);
        }

        foreach (var actor in Actors) actor.Update(dt);
        ResolveItems();
        ResolveEnemies(previousBottom);
        ResolveHazards();
        UpdateBossArena();
        if (TimeLeft <= 0 && Phase == StagePhase.Playing) Die("time");
    }

    /// <summary>Test hook: called with the step and the input just before Pip's mover runs.</summary>
    internal Action<float, PlayerInput>? PipSteppingForTesting { get; set; }

    private void StepPip(float dt, PlayerInput input)
    {
        PipSteppingForTesting?.Invoke(dt, input);
        Player.Step(dt, input, _platforms);
    }

    private void HandlePlayerEvents(float fallSpeed)
    {
        var e = Player.Events;
        if ((e & PlayerEvents.Jumped) != 0)
        {
            float speed01 = MathF.Abs(Player.Velocity.X) / Tuning.RunSpeed;
            Sfx("jump", 1 + speed01 * 0.12f, 0.7f, Player.Center);
            Dust(Player.Feet, 0, 5);
        }
        if ((e & PlayerEvents.Landed) != 0 && fallSpeed > 120)
        {
            LandPuff(Player.Feet, fallSpeed / Tuning.TerminalVelocity);
            Sfx("land", 0.9f + Player.LandImpact * 0.2f, 0.25f + Player.LandImpact * 0.35f, Player.Center);
        }
        if ((e & PlayerEvents.Skid) != 0 && (int)(Clock * 30) % 3 == 0)
        {
            Dust(Player.Feet, -MathF.Sign(Player.Velocity.X), 1);
            if ((int)(Clock * 30) % 9 == 0) Sfx("skid", 1, 0.25f, Player.Center);
        }
        else if (Player.Grounded && MathF.Abs(Player.Velocity.X) > Tuning.WalkSpeed + 10 && (int)(Clock * 60) % 9 == 0)
            Dust(Player.Feet, -MathF.Sign(Player.Velocity.X), 1);
        if ((e & PlayerEvents.DroppedThrough) != 0) Sfx("drop", 1, 0.4f, Player.Center);
        if ((e & PlayerEvents.HeadBump) != 0) BumpBlock(Player.BumpedTile.X, Player.BumpedTile.Y);
    }

    /// <summary>Called when Pip takes damage: powered forms shrink one step, Sprout dies.</summary>
    public void Hurt(string cause = "hit")
    {
        if (Phase != StagePhase.Playing || Player.Invulnerable > 0) return;
        if (Player.Form == PipForm.Sprout) { Die(cause); return; }
        Player.Form = Player.Form == PipForm.Ember ? PipForm.Bloom : PipForm.Sprout;
        Session.Form = Player.Form;
        Player.Invulnerable = Tuning.HurtInvulnerability;
        Sfx("powerdown", 1, 0.9f, Player.Center);
        Shake(0.35f);
        Freeze(0.12f);
        Burst(Player.Center, Pal.Blush, 10);
    }

    /// <summary>Why the last attempt ended (for debugging and tests).</summary>
    public string DeathCause { get; private set; } = "";

    public void Die(string cause = "hit")
    {
        if (Phase != StagePhase.Playing) return;
        DeathCause = cause;
        _phase.Go(StagePhase.Dying);
        Player.Velocity = Vector2.Zero;
        Player.Controllable = false;
        Freeze(0.35f);
        Shake(0.4f);
        MusicSink?.Invoke("");
        Sfx("death", 1, 1);
    }

    private void UpdateDying(float dt)
    {
        // Classic hop: pause, pop up, fall through everything off the bottom of the screen.
        if (_phase.SummedTime < 0.3f) return;
        float rise = Player.Velocity.Y == 0 && _phase.SummedTime < 0.4f ? -300 : Player.Velocity.Y;
        Player.Velocity = Player.Velocity with { Y = MathF.Min(rise + 800 * dt, 320) };
        Player.Position += Player.Velocity * dt;
    }

    private void StartFlag(GoalPole pole)
    {
        _phase.Go(StagePhase.FlagSlide);
        float height = Math.Clamp((pole.Bottom - Player.Feet.Y) / (pole.Bottom - pole.Top), 0, 1);
        FlagScore = Session.FlagPoints(height);
        Session.AddScore(FlagScore);
        Popup(FlagScore.ToString(System.Globalization.CultureInfo.InvariantCulture), new Vector2(pole.Center.X + 14, Player.Center.Y), Pal.Butter);
        Player.Controllable = false;
        Player.Velocity = Vector2.Zero;
        Player.Position = new Vector2(pole.Bounds.Center.X - Player.Width + 1, MathF.Max(Player.Position.Y, pole.Top));
        MusicSink?.Invoke("");
        Sfx("flag", 1, 1);
    }

    private void UpdateFlagSlide(float dt)
    {
        var pole = Goal!;
        float bottom = pole.Bottom - Player.Height;
        Player.Position = Player.Position with { Y = MathF.Min(bottom, Player.Position.Y + 130 * dt) };
        pole.PennantDrop = MathF.Min(pole.Bottom - pole.Top - 26, pole.PennantDrop + 130 * dt);
    }

    private void UpdateWalkOff(float dt)
    {
        Player.Controllable = true;
        var auto = _phase.SummedTime > 0.35f ? new PlayerInput(false, true, false, false, false, false, false) : default;
        StepPip(dt, auto);
    }

    private void UpdateTally(float dt)
    {
        // The time left is counted into the score after half a second, the phase held there until none is left.
        if (_phase.SummedTime < 0.5f || TimeLeft <= 0) return;
        int units = Math.Clamp((int)MathF.Ceiling(TimeLeft), 1, 3);
        TimeLeft = MathF.Max(0, MathF.Floor(TimeLeft) - units);
        int bonus = units * Session.TimeBonusPerUnit;
        TimeBonus += bonus;
        Session.AddScore(bonus);
        if ((int)(_phase.SummedTime * 60) % 3 == 0) Sfx("tick", 1, 0.35f);
        _phase.SetTime(0.5f);
    }

    public void BossDefeated(Grumbold boss)
    {
        Session.AddScore(boss.Points);
        Popup("5000", boss.Center + new Vector2(0, -30), Pal.Butter);
        MusicSink?.Invoke("");
        var arena = boss.Arena;
        Spawn(new Sunstone(this, new Vector2(arena.Center.X, arena.Top + 20), arena.Bottom - 56));
    }

    /// <summary>Hit-stop: the rules wait for at least <paramref name="seconds"/> (the longer freeze wins).</summary>
    public void Freeze(float seconds) => Objects.Clock.Freeze(seconds);
    public void Shake(float trauma) => Camera.Shake(trauma);

    public void Sfx(string name, float pitch = 1, float volume = 1, Vector2? at = null)
    {
        float pan = at is { } p ? Math.Clamp(0.5f + (p.X - Camera.Center.X) / 480f, 0.15f, 0.85f) : 0.5f;
        SoundSink?.Invoke(name, volume, pitch, pan);
    }

    /// <summary>Visual offset of a tile that was just bumped (for the renderer).</summary>
    public float BumpOffset(int x, int y) => _bumps.TryGetValue((x, y), out var t) ? -MathF.Sin(t / 0.2f * MathF.PI) * 5 : 0;

    private void UpdateBumps(float dt)
    {
        if (_bumps.Count == 0) return;
        foreach (var key in _bumps.Keys.ToList())
        {
            float t = _bumps[key] + dt;
            if (t >= 0.2f) _bumps.Remove(key); else _bumps[key] = t;
        }
    }

    private void SnapCamera()
    {
        Camera.CenterOn(new Vector2(Player.Center.X + 24, Player.Feet.Y - 180 * 0.12f));
    }

    private float _look;

    /// <summary>
    /// Platformer camera: look-ahead in the facing direction; vertically it hugs the ground and only
    /// rises when Pip's head gets close to the top edge, so the floor stays in view during normal jumps.
    /// </summary>
    private void FollowCamera(float dt)
    {
        _look = MathX.Damp(_look, Player.Facing * 26 + Player.Velocity.X * 0.18f, 2.5f, dt);
        float targetY = Player.Bounds.Top - 46;
        float targetX = Player.Center.X + _look - 160;
        var limits = CameraLock ?? Level.Bounds;
        targetX = Math.Clamp(targetX, limits.Left, MathF.Max(limits.Left, limits.Right - Camera.ViewWidth));
        targetY = Math.Clamp(targetY, limits.Top, MathF.Max(limits.Top, limits.Bottom - Camera.ViewHeight));
        Camera.Position = new Vector2(MathX.Damp(Camera.Position.X, targetX, 8, dt), MathX.Damp(Camera.Position.Y, targetY, 5, dt));
        Camera.Clamp();
    }

    /// <summary>Restricts the camera (boss arena); the lock eases in so the view never jumps.</summary>
    public void LockCamera(RectF arena) => CameraLock = arena;
}

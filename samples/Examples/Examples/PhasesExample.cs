using System.Numerics;
using MicroEngine;
using MicroEngine.Graphics;
using MicroEngine.Kernel;
using MicroEngine.Scenes;

namespace Examples;

/// <summary>
/// The rules of a duel as a plain class: a warden that aims, charges and rests, and a heartbeat that counts only while
/// the hero is nearly out of health. Whatever steps it calls Update (the scene below, or a test with no scene).
/// </summary>
public sealed class Duel : IStateHashed
{
    public enum Phase { Aim, Charge, Rest }

    public const float ChargeTime = 0.9f, RestTime = 1f, BeatTime = 0.5f, Reach = 26;

    private readonly StateMachine<Phase> _phase = new(Phase.Aim);
    private readonly Timers _timers = new();
    private readonly TimerHandle _beat;

    public Phase Current => _phase.Current;
    public float WardenX { get; private set; } = 250;
    public float HeroX { get; set; } = 70;
    public int Health { get; private set; } = 3;
    /// <summary>How far the charge has gone, 0 to 1.</summary>
    public float Lunge { get; private set; }
    /// <summary>Seconds the warden has spent aiming, over the whole duel.</summary>
    public float Aimed { get; private set; }
    public int Strikes { get; private set; }
    public int Beats { get; private set; }

    public Duel()
    {
        #region phases
        _phase.State(Phase.Aim).OnUpdate(dt =>
        {
            WardenX += MathF.Sign(HeroX - WardenX) * MathF.Min(50 * dt, MathF.Abs(HeroX - WardenX));
            if (MathF.Abs(HeroX - WardenX) < 60) Strike();      // may end the phase
            if (_phase.Current != Phase.Aim) return;            // it did: the rest of this update is not for it
            Aimed += dt;
        });
        #endregion

        #region kept
        // The charge was a timer kept by hand (t += dt; if (t > 0.9f)): SummedTime is that float, so the charge ends
        // on the update it always did (55 at 60 updates a second) and moves by the same values.
        _phase.State(Phase.Charge)
            .OnUpdate(_ => Lunge = _phase.SummedTime / ChargeTime)
            .When(() => _phase.SummedTime > ChargeTime, Phase.Rest);

        _phase.State(Phase.Rest)
            .OnEnter(Land)
            .After(RestTime, Phase.Aim);                        // the exact rule: 60 updates at 60 a second
        #endregion

        #region beat
        // At once, then every half second of the time the hero spends at one heart.
        _beat = _timers.Every(BeatTime, () => Beats++, first: 0);
        _timers.SetPaused(_beat, true);
        #endregion
    }

    #region go
    private void Strike()
    {
        Strikes++;
        _phase.Go(Phase.Charge);                                // entered when this line returns
    }
    #endregion

    private void Land()
    {
        Lunge = 0;
        float side = MathF.Sign(HeroX - WardenX);
        WardenX += side * 40;
        if (MathF.Abs(HeroX - WardenX) < Reach && Health > 0) Health--;
    }

    public void Heal() => Health = 3;

    #region step
    public void Update(float dt)
    {
        _timers.SetPaused(_beat, Health != 1);                  // the beat keeps what it counted while it is held
        _timers.Update(dt);
        _phase.Update(dt);
    }

    public void HashState(StateHasher hash)
    {
        hash.Add(_phase);
        hash.Add(_timers);
        hash.Add(WardenX);
        hash.Add(HeroX);
        hash.Add(Health);
        hash.Add(Aimed);
        hash.Add(Beats);
    }
    #endregion
}

/// <summary>
/// A duel: the warden aims, charges and rests; step out of its reach with the arrows, and ACTION heals. Phases that
/// change from the rules, a timer kept as a game kept it by hand, a timer and a tween that count only at times.
/// </summary>
public sealed class PhasesExample : Scene
{
    private readonly Duel _duel = new();
    private Tween? _round;
    private int _beatsHeard;

    public Duel Duel => _duel;
    /// <summary>How much of the screen the opening fade covers, 1 to 0.</summary>
    public float Fade { get; private set; } = 1;
    /// <summary>Seconds the round's banner has been up; it stops while the warden charges.</summary>
    public float BannerTime => _round?.Elapsed ?? 0;
    public bool BannerUp => _round is { IsFinished: false };

    #region scene
    public override void Enter()
    {
        // A tween added in Enter holds its starting value now and advances on the scene's first update.
        Tweens.Add(0.5f, t => Fade = 1 - t, Ease.Linear);
        // Nothing to apply: the drawing reads the seconds the banner has been up.
        _round = Tweens.Add(2f, _ => { }, delaySteps: 30);
    }

    public override void Update(float dt)
    {
        if (Input.Pressed("pause")) { Game.Scenes.Pop(); return; }
        _duel.HeroX = Math.Clamp(_duel.HeroX + Input.Axis("left", "right") * 110 * dt, 20, 300);
        if (Input.Pressed("action")) _duel.Heal();
        _round!.Paused = _duel.Current == Duel.Phase.Charge;    // the banner's time stops during a charge
        _duel.Update(dt);
        for (; _beatsHeard < _duel.Beats; _beatsHeard++) Audio.TryPlay("select", 0.3f);
    }
    #endregion

    public override void HashState(StateHasher hash)
    {
        hash.Add(_duel);
        hash.Add(Fade);
    }

    public override void Draw(IRenderer r)
    {
        r.FillRect(new RectF(0, 136, 320, 44), Color.Hex("333c57"));
        float lunge = _duel.Lunge * MathF.Sign(_duel.HeroX - _duel.WardenX) * 40;
        var warden = _duel.Current switch
        {
            Duel.Phase.Charge => Color.Hex("ef7d57"),
            Duel.Phase.Rest => Color.Hex("566c86"),
            _ => Color.Hex("b13e53"),
        };
        r.FillRect(new RectF(_duel.WardenX + lunge - 12, 104, 24, 32), warden);
        r.FillCircle(new Vector2(_duel.HeroX, 126), 10, Color.Hex("73eff7"));
        for (int i = 0; i < 3; i++)
            r.FillCircle(new Vector2(20 + i * 16, 30), 5, i < _duel.Health ? Color.Hex("ef7d57") : Color.Hex("333c57"));
        if (_duel.Health == 1 && _duel.Beats % 2 == 1) r.DrawRect(new RectF(11, 21, 18, 18), Color.White);

        if (BannerUp)
        {
            // From seconds, not from progress: it drops in over the first quarter second and blinks out at the end.
            float t = BannerTime;
            float y = 70 - 30 * MathF.Max(0, 1 - t * 4);
            if (t < 1.6f || (int)(t * 12) % 2 == 0) Font.DrawCentered(r, "ROUND ONE", new Vector2(160, y), Color.White);
        }
        Font.DrawCentered(r, _duel.Current.ToString().ToUpperInvariant(), new Vector2(160, 154), Color.White);
        Heading.Draw(r, Font, "A DUEL");
        if (Fade > 0) r.FillRect(new RectF(0, 0, 320, 180), Color.Black.WithAlpha(Fade));
    }
}

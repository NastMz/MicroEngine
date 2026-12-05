using System.Numerics;
using NeonRift.Art;
using MicroEngine;
using MicroEngine.Graphics;
using MicroEngine.Kernel;
using MicroEngine.Physics;
using MicroEngine.Scenes;

namespace NeonRift.Gameplay;

/// <summary>
/// A weapon capsule dropped by a carrier. Letters: S scatter, L lance, R rapid, B barrier, 1 extra life.
/// It pops up, falls onto the ground and blinks out after a while if ignored.
/// </summary>
public sealed class Capsule : Actor
{
    private static readonly Color ScatterGlow = Color.Hex("ff5a7a"), LanceGlow = Color.Hex("5af0ff"), RapidGlow = Color.Hex("ffd84a"),
        BarrierGlow = Color.Hex("9a7aff"), PulseGlow = Color.Hex("7aff9a"), PodRim = Color.Hex("10101c"), PodCore = Color.Hex("1a1830");
    public const float Lifetime = 12f;
    private static readonly RectF Box = new(-6, -6, 12, 12);
    /// <summary>A slow fall that nothing steers: it keeps its sideways drift until it lands.</summary>
    private static readonly CharacterMotion Drop = new() { Gravity = 600, MaxFallSpeed = 200, Deceleration = 0, AirDeceleration = 0, CoyoteTime = 0, JumpBuffer = 0, LandingReach = 1 };
    public char Letter { get; }
    private protected override void AttachTo(IWorld world, EntityId id) => world.Attach<Capsule>(id, this);
    protected override void Joined() => Walks(Box, Drop);

    public Capsule(Vector2 at, char letter)
    {
        Position = at;
        Letter = letter;
        Velocity = new Vector2(30, -170);
        Hitbox = new RectF(-9, -9, 18, 18);
    }

    /// <summary>Adds the actor's state, then the letter and whether it rests on the ground.</summary>
    public override void HashState(StateHasher hash)
    {
        base.HashState(hash);
        hash.Add((int)Letter);
        hash.Add(Grounded);
    }

    public override void Update(float dt)
    {
        base.Update(dt);
        Walk(dt);
        if (Grounded) Velocity = Velocity with { X = 0 };
        if (Age > Lifetime || Position.Y > Stage.Def.PixelHeight + 30 || Bounds.Right < Stage.Camera.View.Left) Destroy();
    }

    /// <summary>Applies the capsule to the player and the session.</summary>
    public void Collect(Player player, Session session)
    {
        switch (Letter)
        {
            case 'B': player.Barrier = Player.BarrierTime; break;
            case '1': session.Lives++; break;
            default:
                if (WeaponSpec.FromLetter(Letter) is { } kind)
                {
                    player.Equip(kind);
                    session.Weapon = kind;
                }
                break;
        }
        Destroy();
    }

    internal override void Render(IRenderer r, Assets art)
    {
        if (Age > Lifetime - 3 && (int)(Age * 8) % 2 == 0) return;
        DrawPod(r, art, Vector2.Round(DrawPosition), Letter, Age);
    }

    /// <summary>A glowing energy cell with the weapon letter, shared with the carrier that holds it.</summary>
    internal static void DrawPod(IRenderer r, Assets art, Vector2 at, char letter, float time)
    {
        var glow = letter switch { 'S' => ScatterGlow, 'L' => LanceGlow, 'R' => RapidGlow, 'B' => BarrierGlow, _ => PulseGlow };
        float pulse = 0.5f + 0.5f * MathF.Sin(time * 6);
        r.SetBlendMode(BlendMode.Additive);
        r.FillCircle(at, 10 + pulse * 2, glow.WithAlpha(0.18f));
        r.SetBlendMode(BlendMode.Alpha);
        r.FillCircle(at, 8.5f, PodRim);
        r.FillCircle(at, 7.5f, glow);
        r.FillCircle(at, 6f, PodCore);
        if (art.Font is { } font)
        {
            var text = letter.ToString();
            var size = font.Measure(text);
            font.Draw(r, text, Vector2.Round(at - size / 2) + new Vector2(0, 1), Color.White);
        }
    }
}

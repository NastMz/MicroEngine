using System.Numerics;
using System.Reflection;
using MicroEngine.Core;
using MicroEngine.Graphics;
using MicroEngine.Scenes;
using NeonRift.Content;
using NeonRift.Gameplay;

namespace NeonRift.Tests;

/// <summary>
/// Builds small stages with <see cref="StageBuilder"/> and steps them with synthetic input at 60 Hz, each in a world of
/// its own stepped the way the play scene's engine steps its objects (start the world's step, update, end it).
/// </summary>
internal static class Harness
{
    public const float Dt = 1f / 60f;

    /// <summary>
    /// The sprites of the game's <c>Content/sprites.sheet</c>, read once without a window: the rules read hit boxes, the
    /// gun poses' points and the clips' lengths from them, as they do in the game.
    /// </summary>
    public static SpriteAtlas Sprites { get; } = Load();

    private static SpriteAtlas Load()
    {
        var atlas = new SpriteAtlasBuilder()
            .AddSheet(SpriteSheet.Load(Path.Combine(AppContext.BaseDirectory, "Content", "sprites.sheet")))
            .Build(new HeadlessGraphicsDevice());
        // Tests run side by side on this one atlas, and an atlas builds a clip the first time it is asked for it:
        // every clip is built here, so the tests only read.
        foreach (string name in atlas.Animations)
        {
            atlas.Clip(name);
            atlas.Clip(name, loop: true);
            atlas.Clip(name, loop: false);
        }
        return atlas;
    }

    /// <summary>A flat stage of ground three tiles thick, long enough to scroll, with an arena at the end.</summary>
    public static StageDef Flat(int columns = 120, Action<StageBuilder>? extra = null)
    {
        var b = new StageBuilder();
        b.Floor(columns, 3);
        extra?.Invoke(b);
        return b.Build("TEST", "", "city", "city", BossKind.Gunship);
    }

    public static Stage Stage(StageDef? def = null, Session? session = null) => new(def ?? Flat(), session ?? new Session(), new SceneWorld(), Sprites);

    /// <summary>The stage's world, as the engine drives it.</summary>
    public static SceneWorld World(Stage stage) => (SceneWorld)stage.World;

    /// <summary>One update: starts the world's step, updates the stage, ends the step (releasing what was destroyed).</summary>
    public static void Step(Stage stage, PlayerInput input)
    {
        var world = World(stage);
        float dt = world.BeginStep(world.SteppedAt + 1, Dt);
        stage.Update(dt, input);
        world.EndStep();
    }

    /// <summary>Prepares drawing at <paramref name="blend"/> of the way from the previous update to the latest one.</summary>
    public static void Draw(Stage stage, float blend) => World(stage).BeginDraw(World(stage).SteppedAt, blend);

    public static PlayerInput In(bool left = false, bool right = false, bool up = false, bool down = false,
        bool jump = false, bool jumpHeld = false, bool fire = false, bool @lock = false) => new(left, right, up, down, jump, jumpHeld, fire, @lock);

    public static void Run(Stage stage, int steps, PlayerInput input)
    {
        for (int i = 0; i < steps; i++) Step(stage, input);
    }

    /// <summary>Lets the player settle on the ground after spawning.</summary>
    public static Stage Settled(StageDef? def = null, Session? session = null)
    {
        var stage = Stage(def, session);
        Run(stage, 30, PlayerInput.None);
        return stage;
    }

    public static Vector2 Feet(Stage stage) => stage.Player.Position;

    /// <summary>
    /// The effects <paramref name="stage"/> is playing, in the order they were played: the clip's name in the sheet,
    /// how large and for how many seconds. A <see cref="SpriteEffects"/> does not say what it plays (it counts and
    /// draws), and two clips of the sheet share their frames (the pulse's spark and the muzzle's), so a drawing would
    /// not tell them apart: this reads what it keeps.
    /// </summary>
    public static List<(string Clip, float Scale, float Time)> Playing(Stage stage)
    {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var kept = (Array)typeof(SpriteEffects).GetField("_playing", Any)!.GetValue(stage.Effects)!;
        var item = kept.GetType().GetElementType()!;
        FieldInfo clip = item.GetField("Clip", Any)!, scale = item.GetField("Scale", Any)!, time = item.GetField("Time", Any)!;
        var playing = new List<(string, float, float)>();
        for (int i = 0; i < stage.Effects.Count; i++)
        {
            object effect = kept.GetValue(i)!;
            // An atlas builds a clip once per name and shares it.
            string name = stage.Art.Animations.First(n => ReferenceEquals(stage.Art.Clip(n), clip.GetValue(effect)));
            playing.Add((name, (float)scale.GetValue(effect)!, (float)time.GetValue(effect)!));
        }
        return playing;
    }
}

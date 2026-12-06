using System.Numerics;
using MicroEngine;
using MicroEngine.Core;
using MicroEngine.Hosting;
using MicroEngine.Graphics;
using MicroEngine.Scenes;
using MicroEngine.UI;

namespace Examples;

/// <summary>
/// A list of small examples, one screen each. Every example is an ordinary scene pushed over the list; Esc, P or the
/// gamepad's Start (the "pause" action) pops it and returns here.
/// </summary>
public sealed class ExamplesGame : Game
{
    /// <summary>
    /// The game's composition for browser, Android and iOS builds; the desktop Program.cs runs the game with a platform
    /// catalog of its own.
    /// </summary>
    public static void Configure(HostBuilder host) => host.UseGame(() => new ExamplesGame());

    /// <summary>Name and factory of every example, in the order of the list.</summary>
    public static readonly (string Name, Func<ExamplesGame, Scene> Create)[] All =
    [
        ("Shapes and textures", g => new ShapesExample()),
        ("Sprites from files", g => new SpritesExample()),
        ("Animation", g => new AnimationExample()),
        ("Gamepad and analog input", g => new GamepadExample()),
        ("Touch controls", g => new TouchExample()),
        ("Sound and music", g => new SoundExample()),
        ("Text", g => new TextExample()),
        ("Saving", g => new SaveExample()),
        ("Camera", g => new CameraExample()),
        ("Platformer: tiles and collision", g => new PlatformerExample()),
        ("Diagnostics and debug drawing", g => new DiagnosticsExample()),
        ("Particles and light", g => new ParticlesExample()),
        ("Tweens and coroutines", g => new TweensExample()),
        ("Dialogue", g => new DialogueExample()),
        ("Custom input source", g => new CustomSourceExample()),
        ("Controls and rebinding", g => new RebindExample()),
        ("Settings screen (widgets)", g => new SettingsExample()),
        ("Long list (scrolling)", g => new LongListExample()),
        ("Inventory (grid)", g => new InventoryExample()),
        ("Bubbles and banners (layer)", g => new LayerExample()),
        ("Your own look (nine-slice)", g => new SkinExample()),
        ("Title menu (widgets)", g => new MenuExample()),
        ("Achievements (widgets)", g => new AchievementsExample()),
        ("Text entry and clipboard", g => new TextEntryExample()),
        ("Right-to-left text (shaping)", g => new ShapingExample()),
        ("Tracks and timelines", g => new TimelineExample()),
        ("A sound that follows (voices)", g => new VoicesExample()),
        ("Light behind walls (targets)", g => new OccludedLightExample()),
        ("Masks (render targets)", g => new MaskExample()),
        ("Water (a shader of your own)", g => new WaterExample()),
        ("Post-processing (a chain of effects)", g => new PostProcessExample()),
        ("Nearby objects (spatial index)", g => new NearbyExample()),
        ("Day and night (a scene system)", g => new SystemsExample()),
        ("A guard (state machine)", g => new StateMachineExample()),
        ("Mouse actions (click, wheel, drag)", g => new MouseActionsExample()),
        ("Effects on buses (reverb, ducking)", g => new MixExample()),
        ("Languages (localization)", g => new LocalizationExample()),
        ("Draw order (depth and layers)", g => new DepthExample()),
        ("Screen effects (the whole window)", g => new ScreenEffectsExample()),
        ("Small pictures (mip levels)", g => new MipLevelsExample()),
        ("Music time (intro, loop, position)", g => new MusicTimeExample()),
        ("Sounds with a place (listener, emitters)", g => new SpatialSoundExample()),
        ("Pixel menu and dialogue (widgets on the canvas)", g => new PixelMenuExample()),
        ("A cutscene (waiting for tweens)", g => new CutsceneExample()),
        ("Effects and HUD numbers (one-shot clips)", g => new EffectsExample()),
        ("A duel (phases, pauses and kept time)", g => new PhasesExample()),
        ("A level as data (definitions)", g => new DefinitionsExample()),
        ("Shader graphs (shaders in C#)", g => new ShaderGraphExample()),


    ];

    /// <summary>The id the examples' saves have always been kept under; without it, it would be the project's application id.</summary>
    protected override string SaveId => "MicroEngineExamples";

    // The widgets' UI view at three window pixels per unit, the scale of the 320×180 canvas in the default window, so
    // the widget examples read at the size of everything else.
    public override GameSettings Settings { get; } = new("MicroEngine Examples")
    {
        Background = Color.Hex("1a1c2c"),
        Presentation = MicroEngine.Graphics.Presentation.PixelArt with { UiScale = 3 },
    };

    protected override void Load()
    {
        // The shader examples' materials, loaded before play: reading a shader and creating it on the device takes
        // longer than a frame. The scenes ask for them again and get these.
        foreach (var shader in new[] { "water", "fringe" }) Assets.Material($"shaders/{shader}.frag.shader");
        Scenes.Push(new MenuScene());
    }
}

/// <summary>The list of examples: a button per example in a scrolling view, so the list may grow past the screen.</summary>
public sealed class MenuScene : Scene
{
    public override void Enter()
    {
        var list = new Stack { Spacing = 1 };
        foreach (var (name, create) in ExamplesGame.All)
            list.Add(new Button(name, () => Game.Scenes.Push(create((ExamplesGame)Game), new CurtainTransition())) { Width = 180 });
        Widgets.Anchor = Anchor.TopLeft;
        Widgets.Offset = new Vector2(8, 16);
        Widgets.Content = new ScrollView(list) { Height = 156 };
    }

    public override void Update(float dt) { }   // the widgets already took what they used

    public override void Draw(IRenderer r) =>
        Font.DrawShadowed(r, "MICROENGINE EXAMPLES", new Vector2(8, 4), UiTheme.Default.Accent, Color.Black);
}

/// <summary>The heading every example draws.</summary>
public static class Heading
{
    public static void Draw(IRenderer r, BitmapFont font, string title, string hint = "")
    {
        r.FillRect(new RectF(0, 0, r.Width, 12), Color.Black.WithAlpha(0.6f));
        font.Draw(r, title, new Vector2(4, 3), UiTheme.Default.Accent);
        // Written where it is drawn: the hint and the fixed text are joined in a buffer, not in a new string each frame.
        if (hint.Length > 0) font.DrawRight(r, $"{hint}   ESC: BACK", new Vector2(r.Width - 4, 3), UiTheme.Default.Muted);
        else font.DrawRight(r, "ESC: BACK", new Vector2(r.Width - 4, 3), UiTheme.Default.Muted);
    }
}

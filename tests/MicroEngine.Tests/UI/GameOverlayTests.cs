using System.Numerics;
using MicroEngine.Core;
using MicroEngine.Graphics;
using MicroEngine.Input;
using MicroEngine.Kernel;
using MicroEngine.Scenes;
using MicroEngine.UI;

namespace MicroEngine.Tests.Interface;

/// <summary>
/// The game's own widgets (<see cref="Game.Overlay"/>): a root no scene owns, drawn above every scene and its
/// transition, advanced once per update after the scenes, that stays while scenes change. And a root that leaves the
/// pointer alone (<see cref="UiRoot.PointerInput"/>).
/// </summary>
[TestClass]
public sealed class GameOverlayTests
{
    private static readonly DeviceId Keyboard = new(1), Mouse = new(2);
    private static readonly Color Red = new(200, 30, 30), Blue = new(30, 30, 200), Green = new(30, 200, 30);

    /// <summary>A widget that fills its box with one colour and counts its updates.</summary>
    private sealed class Block(Color color, float size = 10) : Widget
    {
        public int Updates;
        public float Seconds;
        public Func<int>? Read;
        public int LastRead;
        public override bool BlocksPointer => false;
        protected override Vector2 MeasureContent(UiContext context) => new(size, size);
        protected override void DrawContent(IRenderer renderer, UiContext context) => renderer.FillRect(Bounds, color);
        protected internal override void Update(float dt)
        {
            Updates++;
            Seconds += dt;
            if (Read is not null) LastRead = Read();
        }
        protected internal override void HashState(StateHasher hash) => hash.Add(Updates);
    }

    private sealed class Plain(Color color, Action<Scene>? enter = null) : Scene
    {
        public int Updates, Confirms, Presses;
        public override void Enter() => enter?.Invoke(this);
        public override void Update(float dt)
        {
            Updates++;
            if (Input.Pressed(Input.Names.Confirm)) Confirms++;
            if (Game.Views.WorldPointer().Primary) Presses++;
        }
        public override void Draw(IRenderer renderer) => renderer.Clear(color);
    }

    private sealed class OverlayGame(Scene scene, Action<OverlayGame>? load = null) : Game
    {
        public override GameSettings Settings { get; } = new("overlay", 320, 180, 1);
        protected override void Load()
        {
            load?.Invoke(this);
            Scenes.Push(scene);
        }
    }

    private static (OverlayGame Game, HeadlessPlatform Platform) Start(Scene scene, Action<OverlayGame>? load = null, bool rasterize = true)
    {
        var game = new OverlayGame(scene, load);
        var platform = HeadlessPlatform.For(game.Settings, rasterize);
        platform.Resize(320, 180);
        platform.PumpEvents(new IgnoredEvents());
        game.InitializeForTest(platform);
        Frame(game, platform);
        return (game, platform);
    }

    private static void Frame(Game game, HeadlessPlatform platform)
    {
        game.StepForTest();
        game.Render(platform.BeginFrame());
        platform.EndFrame();
    }

    private static Color At(HeadlessPlatform platform, int x, int y) => ((IViewCapture)platform).CaptureScreen()[x, y];

    [TestMethod]
    [DataRow(UiSpace.Canvas, DisplayName = "on the canvas")]
    [DataRow(UiSpace.UiView, DisplayName = "in the UI view")]
    public void The_overlay_is_drawn_above_every_scene_and_stays_while_scenes_change(UiSpace space)
    {
        var block = new Block(Red);
        var (game, platform) = Start(new Plain(Blue), g =>
        {
            g.Overlay.Space = space;
            g.Overlay.Content = new Layer().Add(block, Anchor.TopRight, new Vector2(-4, 4));
        });
        Assert.AreEqual(new RectF(306, 4, 10, 10), block.Bounds, "laid out against the view's top-right corner");
        Assert.AreEqual(Red, At(platform, 310, 8), "the block, over the scene");
        Assert.AreEqual(Blue, At(platform, 100, 100), "the scene, where the overlay has nothing");
        Assert.AreEqual(space == UiSpace.UiView, ((IViewCapture)platform).FrameHasUi, "a canvas overlay is part of the canvas");

        // An overlay scene with widgets of its own that cover the whole view: the game's overlay is still on top.
        game.Scenes.Push(new Plain(Green, s =>
        {
            s.Widgets.Space = space;
            s.Widgets.Content = new Block(Green, 400);
        }));
        Frame(game, platform);
        Assert.AreEqual(Red, At(platform, 310, 8), "over the top scene and its widgets");
        Assert.AreEqual(Green, At(platform, 100, 100));

        int before = block.Updates;
        game.Scenes.Reset(new Plain(Green));
        Frame(game, platform);
        Frame(game, platform);
        Assert.AreEqual(Red, At(platform, 310, 8), "the stack was replaced; the overlay was not");
        Assert.AreEqual(before + 2, block.Updates, "and it went on being updated");
    }

    [TestMethod]
    public void The_overlay_is_drawn_over_a_transition_between_scenes()
    {
        var block = new Block(Red);
        var (game, platform) = Start(new Plain(Blue), g =>
        {
            g.Overlay.Space = UiSpace.Canvas;
            g.Overlay.Content = new Layer().Add(block, Anchor.TopLeft);
        });
        game.Scenes.Replace(new Plain(Green), new FadeTransition(0.5f, Color.Black));
        for (int i = 0; i < 15; i++) Frame(game, platform);
        var scene = At(platform, 100, 100);
        Assert.AreNotEqual(Blue, scene, "the fade darkens the scene");
        Assert.AreNotEqual(Green, scene);
        Assert.AreEqual(Red, At(platform, 5, 5), "and not what the game shows above the scenes");
    }

    [TestMethod]
    public void The_overlay_is_updated_once_per_update_after_the_scenes_on_the_games_step()
    {
        var scene = new Plain(Blue);
        var block = new Block(Red) { Read = () => scene.Updates };
        var (game, platform) = Start(scene, g => g.Overlay.Content = new Layer().Add(block));
        Assert.AreEqual(1, block.Updates);
        Assert.AreEqual(1, block.LastRead, "it saw the scene's update of the same step: what happened in an update shows in its frame");
        for (int i = 0; i < 59; i++) game.StepForTest();
        Assert.AreEqual(60, block.Updates, "one per update, whatever is drawn");
        Assert.AreEqual(1f, block.Seconds, 1e-4f, "on the game's fixed step");
        Assert.AreEqual(60, block.LastRead);
    }

    [TestMethod]
    public void The_overlay_is_part_of_the_state_only_once_the_game_uses_it()
    {
        var (plain, _) = Start(new Plain(Blue), rasterize: false);
        CollectionAssert.DoesNotContain(plain.ComputeStateHash(sections: true).Sections.Select(s => s.Name).ToArray(), "engine.overlay",
            "a game that never reads Overlay hashes as it always did");

        var block = new Block(Red);
        var (game, platform) = Start(new Plain(Blue), g => g.Overlay.Content = new Layer().Add(block), rasterize: false);
        var first = game.ComputeStateHash(sections: true);
        var names = first.Sections.Select(s => s.Name).ToList();
        CollectionAssert.Contains(names, "engine.overlay");
        Assert.IsTrue(names.IndexOf("engine.overlay") < names.IndexOf("engine.scenes"), "with the engine's sections, before the scenes");
        game.StepForTest();
        Assert.AreNotEqual(first.Sections.Single(s => s.Name == "engine.overlay").Hash,
            game.ComputeStateHash(sections: true).Sections.Single(s => s.Name == "engine.overlay").Hash, "its widgets' state is in it");
    }

    [TestMethod]
    public void A_button_of_the_overlay_takes_the_pointer_before_the_scenes_and_the_rest_passes_through()
    {
        int clicks = 0, sceneClicks = 0;
        Button mute = null!;
        var scene = new Plain(Blue, s => s.Widgets.Content = new Layer().Add(new Button("UNDER", () => sceneClicks++) { Width = 320, Height = 180 }));
        var (game, platform) = Start(scene, g => g.Overlay.Content = new Layer().Add(mute = new Button("MUTE", () => clicks++), Anchor.TopRight));
        var at = new Vector2(mute.Bounds.X + 3, mute.Bounds.Y + 3);

        platform.Devices.Send(InputEvent.PointerMove(Mouse, 0, PointerKind.Mouse, at));
        Frame(game, platform);
        Assert.IsTrue(game.Views.PointerOnUi, "over the overlay's button");
        platform.Devices.Send(InputEvent.PointerDown(Mouse, 0, PointerKind.Mouse, at));
        platform.Devices.Send(InputEvent.PointerUp(Mouse, 0, PointerKind.Mouse, at));
        Frame(game, platform);
        Assert.AreEqual((1, 0), (clicks, sceneClicks), "the overlay's button, not the scene's under it");

        var elsewhere = new Vector2(20, 150);
        platform.Devices.Send(InputEvent.PointerDown(Mouse, 0, PointerKind.Mouse, elsewhere));
        platform.Devices.Send(InputEvent.PointerUp(Mouse, 0, PointerKind.Mouse, elsewhere));
        Frame(game, platform);
        Assert.AreEqual((1, 1), (clicks, sceneClicks), "where the overlay has nothing, the scene's widgets get the press");
    }

    [TestMethod]
    public void The_overlay_takes_no_focus_by_itself_so_the_keyboard_stays_with_the_scenes()
    {
        int clicks = 0;
        var scene = new Plain(Blue);
        var (game, platform) = Start(scene, g => g.Overlay.Content = new Layer().Add(new Button("MUTE", () => clicks++)), rasterize: false);
        Assert.IsFalse(game.Overlay.AutoFocus);
        Assert.IsNull(game.Overlay.Focused);
        platform.Devices.Send(InputEvent.KeyDown(Keyboard, Key.Enter));
        Frame(game, platform);
        platform.Devices.Send(InputEvent.KeyUp(Keyboard, Key.Enter));
        Frame(game, platform);
        Assert.AreEqual(0, clicks, "confirm does not press a button of the overlay");
        Assert.AreEqual(1, scene.Confirms, "it is the scene's");
    }

    [TestMethod]
    public void The_overlay_uses_the_games_font_and_can_be_read_from_load_on()
    {
        var (game, _) = Start(new Plain(Blue), g => Assert.IsNotNull(g.Overlay), rasterize: false);
        Assert.AreSame(game.Font, game.Overlay.Font);
        var again = game.Overlay;
        Assert.AreSame(game.Overlay, again, "one root for the game");
        Assert.AreEqual(new Vector2(320, 180), game.Overlay.Size);
    }

    // ---- a root without the pointer

    [TestMethod]
    public void A_root_without_pointer_input_leaves_presses_and_the_wheel_to_the_game()
    {
        int clicks = 0;
        Button play = null!;
        var scene = new Plain(Blue, s =>
        {
            s.Widgets.Space = UiSpace.Canvas;
            s.Widgets.PointerInput = false;
            s.Widgets.Content = new Stack().Add(play = new Button("PLAY", () => clicks++)).Add(new Button("QUIT"));
        });
        var (game, platform) = Start(scene, rasterize: false);
        var at = new Vector2(play.Bounds.X + 3, play.Bounds.Y + 3);
        var root = game.Scenes.Current!.Widgets;

        platform.Devices.Send(InputEvent.PointerMove(Mouse, 0, PointerKind.Mouse, at));
        Frame(game, platform);
        Assert.IsNull(root.Hovered, "no row lights up under the mouse");
        Assert.IsFalse(game.Views.PointerOnUi, "the pointer over the menu is the game's");
        Assert.IsFalse(root.Contains(at));

        platform.Devices.Send(InputEvent.PointerDown(Mouse, 0, PointerKind.Mouse, at));
        Frame(game, platform);
        platform.Devices.Send(InputEvent.PointerUp(Mouse, 0, PointerKind.Mouse, at));
        Frame(game, platform);
        Assert.AreEqual(0, clicks, "a click or a tap presses nothing");
        Assert.AreEqual(1, scene.Presses, "and reaches the game as a press on the canvas");
        Assert.IsNull(root.Pressed);

        platform.Devices.Send(InputEvent.KeyDown(Keyboard, Key.Enter));
        Frame(game, platform);
        platform.Devices.Send(InputEvent.KeyUp(Keyboard, Key.Enter));
        Frame(game, platform);
        Assert.AreEqual(1, clicks, "the keyboard and the gamepad drive it as always");
        Assert.AreEqual(0, scene.Confirms);
    }

    [TestMethod]
    public void Turning_pointer_input_off_lets_go_of_a_press_in_course()
    {
        int clicks = 0;
        Button play = null!;
        var scene = new Plain(Blue, s =>
        {
            s.Widgets.Space = UiSpace.Canvas;
            s.Widgets.Content = play = new Button("PLAY", () => clicks++);
        });
        var (game, platform) = Start(scene, rasterize: false);
        var at = new Vector2(play.Bounds.X + 3, play.Bounds.Y + 3);
        var root = game.Scenes.Current!.Widgets;
        Assert.IsTrue(root.PointerInput, "on by default");
        platform.Devices.Send(InputEvent.PointerDown(Mouse, 0, PointerKind.Mouse, at));
        Frame(game, platform);
        Assert.AreSame(play, root.Pressed);
        root.PointerInput = false;
        Assert.IsNull(root.Pressed);
        Assert.IsNull(root.Hovered);
        platform.Devices.Send(InputEvent.PointerUp(Mouse, 0, PointerKind.Mouse, at));
        Frame(game, platform);
        Assert.AreEqual(0, clicks);
    }
}

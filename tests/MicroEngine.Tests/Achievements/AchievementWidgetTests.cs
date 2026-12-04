using System.Numerics;
using MicroEngine.Core;
using MicroEngine.Graphics;
using MicroEngine.Input;
using MicroEngine.Kernel;
using MicroEngine.Scenes;
using MicroEngine.Testing;
using MicroEngine.UI;

namespace MicroEngine.Tests.Achievements;

/// <summary>
/// The SDK's achievements interface (<see cref="NoticeQueue{T}"/>, <see cref="AchievementBanner"/> in the game's own
/// widgets, <see cref="AchievementList"/>) beside the banners and the list screen the four demo games share
/// (<see cref="DemoBanners"/>, <see cref="DemoList"/>): the same unlocks and the same inputs give the same banner on
/// every update, the same cursor and the same window, and the same picture pixel for pixel. Then what the SDK adds:
/// skins, secrets, the pointer.
/// </summary>
[TestClass]
public sealed class AchievementWidgetTests
{
    private const float Step = 1f / 60f;
    private static readonly DeviceId Keyboard = new(1), Mouse = new(2);

    private static Achievement[] Catalog(Sprite? icon = null) =>
    [
        new("first", "FIRST GEM", "Collect a gem."),
        new("hoard", "GEM HOARDER", "Collect fifty gems in the old garden behind the well, by night, without leaving it once.", Goal: 50) { Icon = icon },
        new("reset", "FRESH START", ""),
        new("long", "THE LONGEST NAME AN ACHIEVEMENT OF THIS GAME WAS EVER GIVEN BY ANYONE", "Read it all.") { Icon = icon },
        new("walk", "WANDERER", "Walk a thousand steps.", Goal: 1000),
        new("six", "SIXTH", "The sixth one."),
        new("seven", "SEVENTH", "The seventh one.", Goal: 7),
        new("eight", "EIGHTH", "The eighth one.") { Icon = icon },
        new("nine", "NINTH", "The ninth and last one."),
    ];

    // ---- the queue beside the demos' banners

    [TestMethod]
    public void The_queue_shows_the_unlock_the_demos_banners_show_on_every_update()
    {
        var catalog = Catalog();
        var demo = new DemoBanners();
        var queue = new NoticeQueue<Achievement>();
        var started = new List<string>();
        queue.Started += a => started.Add(a.Id);
        Assert.AreEqual(DemoBanners.ShowTime, queue.ShowTime);
        Assert.AreEqual(DemoBanners.SlideTime, queue.SlideTime);
        // Unlocks alone, two on the same update, one while another shows, one on the update a banner leaves.
        var unlocks = new Dictionary<int, int[]> { [3] = [0], [40] = [1, 2], [300] = [3], [612] = [4], [1400] = [5] };
        for (int update = 0; update < 2000; update++)
        {
            if (unlocks.TryGetValue(update, out var which))
                foreach (int i in which)
                {
                    demo.Show(catalog[i]);
                    queue.Show(catalog[i]);
                }
            demo.Update(Step);
            queue.Update(Step);
            Assert.AreSame(demo.Current, queue.Current, $"update {update}: the unlock on screen");
            Assert.AreEqual(demo.Current is not null, queue.Showing, $"update {update}");
            Assert.AreEqual(demo.Pending, queue.Pending, $"update {update}: unlocks waiting");
            Assert.AreEqual(demo.Time, queue.Time, $"update {update}: seconds it has been up");
            if (queue.Showing) Assert.AreEqual(demo.Slide, Ease.OutCubic(queue.Shown), $"update {update}: how far in it is drawn");
            else Assert.AreEqual(0, queue.Shown);
        }
        CollectionAssert.AreEqual(new[] { "first", "hoard", "reset", "long", "walk", "six" }, started, "each one starts once, in order");
        Assert.IsFalse(queue.Showing, "all shown");
    }

    [TestMethod]
    public void The_queue_is_cleared_and_hashed_and_its_times_can_be_set()
    {
        static ulong Hash(NoticeQueue<string> q)
        {
            var hash = new StateHasher();
            hash.Add(q);
            return hash.Value;
        }
        var queue = new NoticeQueue<string> { ShowTime = 1f, SlideTime = 0 };
        ulong empty = Hash(queue);
        queue.Show("A");
        queue.Show("B");
        Assert.AreEqual("A", queue.Current);
        Assert.AreEqual(1f, queue.Shown, "no slide: in place at once");
        Assert.AreNotEqual(empty, Hash(queue));
        ulong before = Hash(queue);
        queue.Update(0.5f);
        Assert.AreNotEqual(before, Hash(queue), "the time it has been up is state");
        queue.Update(0.5f);
        Assert.AreEqual("B", queue.Current);
        Assert.AreEqual(0f, queue.Time);
        queue.Clear();
        Assert.IsFalse(queue.Showing);
        Assert.IsNull(queue.Current);
        Assert.AreEqual(0, queue.Pending);
        Assert.AreEqual(empty, Hash(queue));
    }

    [TestMethod]
    public void A_queue_with_a_limit_drops_what_does_not_fit_and_says_how_many()
    {
        var queue = new NoticeQueue<int> { MaxPending = 3 };
        for (int i = 0; i < 100; i++) queue.Show(i);
        Assert.AreEqual(0, queue.Current, "the first shows");
        Assert.AreEqual(3, queue.Pending, "three wait: the earliest ones");
        Assert.AreEqual(96, queue.Dropped);
        var shown = new List<int>();
        for (int i = 0; i < 4000 && queue.Showing; i++)
        {
            if (shown.Count == 0 || shown[^1] != queue.Current) shown.Add(queue.Current);
            queue.Update(Step);
        }
        CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, shown);
        queue.Show(7);
        Assert.AreEqual(7, queue.Current, "room again");
        queue.Clear();
        Assert.AreEqual(0, queue.Dropped, "cleared: counted from zero");

        var none = new NoticeQueue<int> { MaxPending = 0 };
        none.Show(1);
        none.Show(2);
        Assert.AreEqual((1, 0, 1), (none.Current, none.Pending, none.Dropped), "nothing waits behind the one that shows");
        var all = new NoticeQueue<int>();
        for (int i = 0; i < 100; i++) all.Show(i);
        Assert.AreEqual((99, 0), (all.Pending, all.Dropped), "no limit by default");
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => all.MaxPending = -1);
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static (WeakReference Banner, WeakReference Queue) BannerOfAScene(AchievementTracker tracker, string unlock)
    {
        // What a scene does in Enter: a banner of its own, in its own widgets.
        var banner = new AchievementBanner(tracker);
        tracker.Unlock(unlock);
        Assert.AreEqual(unlock, banner.Current!.Id);
        return (new WeakReference(banner), new WeakReference(banner.Queue));
    }

    [TestMethod]
    public void A_banner_nobody_holds_is_not_kept_by_the_tracker()
    {
        var tracker = new AchievementTracker(Catalog());
        var left = new List<(WeakReference Banner, WeakReference Queue)>();
        foreach (string id in new[] { "first", "reset", "long", "six", "eight" }) left.Add(BannerOfAScene(tracker, id));
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Assert.AreEqual(0, left.Count(w => w.Banner.IsAlive || w.Queue.IsAlive), "banners whose scenes left are gone, and their queues");
        tracker.Unlock("nine");            // the tracker lets go of what they left behind without failing
        GC.KeepAlive(tracker);
    }

    [TestMethod]
    public void A_detached_banner_hears_no_more_unlocks()
    {
        var tracker = new AchievementTracker(Catalog());
        var banner = new AchievementBanner(tracker);
        tracker.Unlock("first");
        Assert.AreEqual("first", banner.Current!.Id);
        banner.Detach();
        tracker.Unlock("six");
        Assert.AreEqual(0, banner.Queue.Pending, "detached: the tracker no longer feeds it");
        Assert.AreEqual("first", banner.Current!.Id, "what shows goes on to its end");
        banner.Detach();                    // twice is once
        new AchievementBanner().Detach();   // and a banner the game feeds has nothing to detach
    }

    // ---- two games, one with the demos' files and one with the SDK's widgets

    private sealed class Idle : Scene
    {
        public Action<Idle>? Each;
        public override void Update(float dt) => Each?.Invoke(this);
        public override void Draw(IRenderer renderer) => renderer.Clear(new Color(40, 90, 60));
    }

    private abstract class PairGame : Game
    {
        public AchievementTracker Tracker { get; private set; } = null!;
        public Idle Idle { get; } = new();
        public override GameSettings Settings { get; } = new("achievement-widgets", 320, 180, 1);
        protected sealed override void Load()
        {
            var image = new PixelImage(12, 10);
            for (int y = 0; y < 10; y++)
                for (int x = 0; x < 12; x++) image[x, y] = new Color((byte)(40 + x * 16), (byte)(200 - y * 12), 90);
            var icon = new Sprite(Graphics.CreateTexture(image), new RectF(0, 0, 12, 10), Vector2.Zero);
            Tracker = new AchievementTracker(Catalog(icon));
            Start();
            Scenes.Push(Idle);
        }
        protected abstract void Start();
    }

    private sealed class DemoGame(float? bottom) : PairGame
    {
        public DemoBanners Banners { get; } = new() { Top = 17, Bottom = bottom };
        public override void Configure(EngineBuilder builder) =>
            builder.Schedule.Add(FramePhase.PostFixed, "demo.banners", step => Banners.Update((float)step.FixedDelta));
        protected override void Start() => Tracker.Unlocked += Banners.Show;
        protected override void DrawAboveScenes(IRenderer canvas) => Banners.Draw(canvas, Font);
    }

    private sealed class SdkGame(float? bottom) : PairGame
    {
        public AchievementBanner Banner { get; private set; } = null!;
        protected override void Start()
        {
            Overlay.Space = UiSpace.Canvas;
            Overlay.Content = bottom is { } b
                ? new Layer().Add(Banner = new AchievementBanner(Tracker), Anchor.Bottom, new Vector2(0, -b))
                : new Layer().Add(Banner = new AchievementBanner(Tracker), Anchor.Top, new Vector2(0, 17));
        }
    }

    private static (T Game, HeadlessPlatform Platform) Start<T>(T game, bool rasterize = true) where T : Game
    {
        var platform = HeadlessPlatform.For(game.Settings, rasterize);
        platform.Resize(320, 180);
        platform.PumpEvents(new IgnoredEvents());
        game.InitializeForTest(platform);
        return (game, platform);
    }

    private static void Frame(Game game, HeadlessPlatform platform)
    {
        game.StepForTest();
        game.Render(platform.BeginFrame());
        platform.EndFrame();
    }

    private static void AssertSamePicture(HeadlessPlatform expected, HeadlessPlatform actual, string when)
    {
        var a = ((IViewCapture)expected).CaptureScreen();
        var b = ((IViewCapture)actual).CaptureScreen();
        Assert.AreEqual((a.Width, a.Height), (b.Width, b.Height), when);
        for (int y = 0; y < a.Height; y++)
            for (int x = 0; x < a.Width; x++)
                if (a[x, y] != b[x, y]) Assert.Fail($"{when}: pixel ({x}, {y}) is {b[x, y]} with the SDK's widgets and {a[x, y]} with the demos' file");
    }

    [TestMethod]
    [DataRow(null, DisplayName = "at the top, under a HUD row")]
    [DataRow(6f, DisplayName = "at the bottom")]
    public void The_banner_in_the_games_overlay_draws_the_demos_banner_pixel_for_pixel_on_every_update(float? bottom)
    {
        var (demo, demoPlatform) = Start(new DemoGame(bottom));
        var (sdk, sdkPlatform) = Start(new SdkGame(bottom));
        // Unlocked from a scene's update, as a game does: one with a short text, one with an icon and a description
        // that wraps past two lines, one with no description, one whose name is wider than the banner may be.
        var unlocks = new Dictionary<int, string[]> { [2] = ["first"], [30] = ["hoard", "reset"], [500] = ["long"] };
        int update = 0, banners = 0;
        foreach (var game in new PairGame[] { demo, sdk })
            game.Idle.Each = _ =>
            {
                if (unlocks.TryGetValue(update, out var ids))
                    foreach (string id in ids) game.Tracker.Unlock(id);
            };
        for (; update < 830; update++)
        {
            Frame(demo, demoPlatform);
            Frame(sdk, sdkPlatform);
            Assert.AreSame(demo.Banners.Current?.Id, sdk.Banner.Current?.Id, $"update {update}: the unlock on screen");
            if (demo.Banners.Current is not null) banners++;
            AssertSamePicture(demoPlatform, sdkPlatform, $"update {update}");
        }
        Assert.IsTrue(banners > 800, "four banners, one after another, were on screen most of the run");
        Assert.IsNull(sdk.Banner.Current, "and all of them left");
    }

    [TestMethod]
    public void The_banner_stays_up_while_scenes_change_and_is_part_of_the_state()
    {
        var (sdk, platform) = Start(new SdkGame(null), rasterize: false);
        Frame(sdk, platform);
        ulong Overlay() => sdk.ComputeStateHash(sections: true).Sections.Single(s => s.Name == "engine.overlay").Hash;
        ulong idle = Overlay();
        sdk.Tracker.Unlock("first");
        Frame(sdk, platform);
        Assert.AreEqual("first", sdk.Banner.Current!.Id);
        Assert.AreNotEqual(idle, Overlay(), "a banner on screen is state: a rule may wait for it");
        sdk.Scenes.Reset(new Idle());
        for (int i = 0; i < 60; i++) Frame(sdk, platform);
        Assert.AreEqual("first", sdk.Banner.Current!.Id, "the scenes were replaced; the banner goes on");
        Assert.AreEqual(61 * Step, sdk.Banner.Queue.Time, 1e-4f, "on the game's step");
        for (int i = 0; i < 150; i++) Frame(sdk, platform);
        Assert.IsNull(sdk.Banner.Current);
        Assert.AreEqual(idle, Overlay());
        Assert.AreEqual(Vector2.Zero, sdk.Banner.Bounds.Size, "with nothing to show it takes no room");
    }

    [TestMethod]
    public void A_banner_lets_the_pointer_through_and_a_skin_draws_it_from_its_state()
    {
        var (sdk, platform) = Start(new SdkGame(null));
        var states = new List<AchievementBannerState>();
        sdk.Banner.Skin = (IRenderer r, in UiContext ui, in AchievementBannerState s) =>
        {
            states.Add(s);
            r.FillRect(s.Bounds, new Color(255, 0, 255).WithAlpha(s.Shown));
        };
        sdk.Banner.Heading = "UNLOCKED!";
        sdk.Tracker.Unlock("hoard");
        Frame(sdk, platform);
        Frame(sdk, platform);
        var state = states[^1];
        Assert.AreEqual("hoard", state.Achievement.Id);
        Assert.AreEqual("UNLOCKED!", state.Heading);
        Assert.AreEqual(2, state.Description.Count, "the description wrapped, two lines kept");
        Assert.AreEqual(sdk.Banner.Bounds, state.Bounds);
        Assert.AreEqual(17, state.Bounds.Y, "where the layer rests it");
        Assert.AreEqual(new Vector2(320, 180), state.View);
        Assert.AreEqual(2 * Step, state.Time, 1e-5f);
        Assert.AreEqual(2 * Step / 0.25f, state.Shown, 1e-4f, "linear: the skin eases it or fades with it");
        for (int i = 0; i < 30; i++) Frame(sdk, platform);
        var middle = new Vector2(state.Bounds.X + state.Bounds.Width / 2, state.Bounds.Y + state.Bounds.Height / 2);
        Assert.AreEqual(new Color(255, 0, 255), ((IViewCapture)platform).CaptureScreen()[(int)middle.X, (int)middle.Y], "the skin drew the banner");
        Assert.IsFalse(sdk.Overlay.Contains(middle), "a press on the banner is the game's under it");
    }

    [TestMethod]
    public void A_banner_on_screen_allocates_nothing_per_frame()
    {
        var (sdk, platform) = Start(new SdkGame(null), rasterize: false);
        sdk.Banner.Queue.ShowTime = 1e9f;
        sdk.Tracker.Unlock("hoard");
        AllocationAssert.None(() => Frame(sdk, platform), warmup: 60, calls: 120, rounds: 4, because: "a banner is up for seconds while the game plays");
        Assert.AreEqual("hoard", sdk.Banner.Current!.Id);
    }

    // ---- the list beside the demos' screen

    private sealed class ListScene(AchievementTracker tracker, Action<AchievementList>? setup = null) : Scene
    {
        public AchievementList List { get; private set; } = null!;
        public override bool IsOverlay => true;
        public override void Enter()
        {
            Widgets.Space = UiSpace.Canvas;
            Widgets.Content = List = new AchievementList(tracker);
            setup?.Invoke(List);
        }
        public override void Update(float dt)
        {
            var names = Input.Names;
            if (Input.Pressed(names.Cancel) || Input.Pressed(names.Pause) || Input.Pressed(names.Confirm)) Game.Scenes.Pop();
        }
        public override void Draw(IRenderer r) => r.FillRect(new RectF(0, 0, r.Width, r.Height), Color.Black.WithAlpha(0.55f));
    }

    private sealed class ListGame(bool sdk, Action<AchievementList>? setup = null) : PairGame
    {
        public DemoList? Demo { get; private set; }
        public ListScene? Sdk { get; private set; }
        protected override void Start()
        {
            Tracker.Unlock("first");
            Tracker.AddProgress("hoard", 20);
            Tracker.Unlock("eight");
            Tracker.AddProgress("seven", 6);
        }
        public void Open()
        {
            if (sdk) Scenes.Push(Sdk = new ListScene(Tracker, setup));
            else Scenes.Push(Demo = new DemoList(Tracker, UiTheme.Default));
        }
    }

    [TestMethod]
    public void The_list_keeps_the_cursor_and_the_window_of_the_demos_screen_and_draws_it_pixel_for_pixel()
    {
        var (demo, demoPlatform) = Start(new ListGame(sdk: false));
        var (sdk, sdkPlatform) = Start(new ListGame(sdk: true));
        foreach (var (game, platform) in new[] { (demo, demoPlatform), (sdk, sdkPlatform) })
        {
            Frame(game, platform);
            game.Open();
            Frame(game, platform);
        }
        int moves = 0;
        sdk.Sdk!.List.Cursor.Moved += () => moves++;
        // Down past the end, up past the start, both at once, and progress made while the list is open.
        var keys = new List<Key[]>();
        for (int i = 0; i < 11; i++) keys.Add([Key.Down]);
        keys.Add([Key.Up, Key.Down]);
        for (int i = 0; i < 4; i++) keys.Add([Key.Up]);
        keys.Add([]);
        for (int i = 0; i < 3; i++) keys.Add([Key.Down]);
        for (int i = 0; i < 9; i++) keys.Add([Key.Up]);
        int update = 0, windows = 0;
        foreach (var held in keys)
        {
            foreach (bool down in new[] { true, false })
            {
                foreach (var (game, platform) in new[] { (demo, demoPlatform), (sdk, sdkPlatform) })
                {
                    foreach (var key in held) platform.Devices.Send(down ? InputEvent.KeyDown(Keyboard, key) : InputEvent.KeyUp(Keyboard, key));
                    if (update == 20) game.Tracker.AddProgress("hoard", 11);
                    if (update == 30) game.Tracker.Unlock("six");
                    Frame(game, platform);
                }
                var list = sdk.Sdk.List;
                Assert.AreEqual(demo.Demo!.Selected, list.Selected, $"update {update}: the highlighted achievement");
                Assert.AreEqual(demo.Demo.Scroll, list.FirstVisible, $"update {update}: the first row shown");
                if (list.FirstVisible > 0) windows++;
                AssertSamePicture(demoPlatform, sdkPlatform, $"update {update}");
                update++;
            }
        }
        Assert.AreEqual(demo.Demo!.MovedCount, moves, "the cursor's sound plays on the same moves");
        Assert.IsTrue(moves >= 20);
        Assert.IsTrue(windows > 10, "the list scrolled: nine achievements, fewer rows");
        Assert.AreEqual(0, sdk.Sdk.List.Selected);

        // Cancel closes both.
        foreach (var (game, platform) in new[] { (demo, demoPlatform), (sdk, sdkPlatform) })
        {
            platform.Devices.Send(InputEvent.KeyDown(Keyboard, Key.Escape));
            Frame(game, platform);
            Assert.AreSame(game.Idle, game.Scenes.Current);
        }
    }

    [TestMethod]
    public void The_list_takes_the_pointer_and_the_wheel_and_is_part_of_the_state()
    {
        var (game, platform) = Start(new ListGame(sdk: true), rasterize: false);
        Frame(game, platform);
        game.Open();
        Frame(game, platform);
        var list = game.Sdk!.List;
        Assert.AreEqual(new RectF(8, 8, 304, 164), list.Bounds, "the view less eight pixels on every side");
        Assert.IsTrue(list.IsFocused);
        Assert.AreEqual(4, list.VisibleRows);
        static ulong Hash(Game g)
        {
            var hash = new StateHasher();
            g.Scenes.Current!.Widgets.HashState(hash);
            return hash.Value;
        }
        ulong first = Hash(game);

        // A press on the third row shown.
        var third = new Vector2(100, 8 + 8 + 11 + 4 + 2 * 29 + 10);
        platform.Devices.Send(InputEvent.PointerDown(Mouse, 0, PointerKind.Mouse, third));
        platform.Devices.Send(InputEvent.PointerUp(Mouse, 0, PointerKind.Mouse, third));
        Frame(game, platform);
        Assert.AreEqual(2, list.Selected);
        Assert.AreNotEqual(first, Hash(game), "the cursor is state");

        for (int i = 0; i < 4; i++)
        {
            platform.Devices.Send(new InputEvent { Kind = InputEventKind.Wheel, Device = Mouse, Position = third, Wheel = new Vector2(0, -1) });
            Frame(game, platform);
        }
        Assert.AreEqual(6, list.Selected, "a notch towards the player moves the cursor down");
        Assert.AreEqual(3, list.FirstVisible, "and the rows follow: four fit");
    }

    [TestMethod]
    public void A_secret_shows_a_placeholder_until_it_is_unlocked_and_a_row_skin_draws_rows_from_their_state()
    {
        var tracker = new AchievementTracker(
        [
            new("open", "OPEN", "Anyone can read this."),
            new("secret", "THE TWIST", "The gardener was the thief.", Goal: 3) { Hidden = true },
        ]);
        var rows = new List<AchievementRowState>();
        var game = new SecretGame(tracker, list => list.RowSkin = (IRenderer r, in UiContext ui, in AchievementRowState s) => rows.Add(s));
        var (_, platform) = Start(game, rasterize: false);
        Frame(game, platform);
        Assert.AreEqual(2, rows.Count, "one call per row shown");
        Assert.IsFalse(rows[0].Secret);
        Assert.IsTrue(rows[0].Selected);
        Assert.IsTrue(rows[1].Secret, "hidden and locked: its name is not to be shown");
        Assert.AreEqual(1, rows[1].Index);
        Assert.AreEqual(29 - 2, rows[0].Bounds.Height);
        Assert.AreEqual(rows[0].Bounds.Y + 29, rows[1].Bounds.Y);

        tracker.AddProgress("secret", 3);
        rows.Clear();
        Frame(game, platform);
        Assert.IsFalse(rows[1].Secret, "unlocked: no longer a secret");
        Assert.IsTrue(rows[1].Status.Unlocked);

        // The built-in row never draws the hidden text: the same picture whatever the secret says.
        static PixelImage Picture(string name, string description)
        {
            var hidden = new AchievementTracker([new("open", "OPEN", "Anyone can read this."), new("secret", name, description, Goal: 3) { Hidden = true }]);
            var g = new SecretGame(hidden, null);
            var (_, p) = Start(g);
            Frame(g, p);
            return ((IViewCapture)p).CaptureScreen();
        }
        var one = Picture("THE TWIST", "The gardener was the thief.");
        var other = Picture("ANOTHER", "Something else entirely.");
        for (int y = 0; y < one.Height; y++)
            for (int x = 0; x < one.Width; x++)
                Assert.AreEqual(one[x, y], other[x, y], $"pixel ({x}, {y})");
    }

    private sealed class SecretGame(AchievementTracker tracker, Action<AchievementList>? setup) : Game
    {
        public override GameSettings Settings { get; } = new("secrets", 320, 180, 1);
        protected override void Load() => Scenes.Push(new ListScene(tracker, setup));
    }

    [TestMethod]
    public void The_list_allocates_nothing_per_frame()
    {
        var (game, platform) = Start(new ListGame(sdk: true), rasterize: false);
        Frame(game, platform);
        game.Open();
        AllocationAssert.None(() => Frame(game, platform), warmup: 60, calls: 120, rounds: 4, because: "the screen is drawn every frame it is open");
    }
}

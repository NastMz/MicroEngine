using Examples;
using MicroEngine.Core;
using MicroEngine.Scenes;

[assembly: Parallelize(Scope = ExecutionScope.MethodLevel)]

namespace Samples.Tests;

/// <summary>
/// The focused examples, played headlessly through their public API: what the documentation says they do is what they
/// do. The tutorial's game has its own file, GemGardenTests.cs, which the testing guide quotes whole.
/// </summary>
[TestClass]
public sealed class ExampleTests
{
    [TestMethod]
    public void EveryExampleOpensRunsAndReturnsToTheList()
    {
        var game = new ExamplesGame();
        game.InitializeForTest(new HeadlessPlatform());
        foreach (var (name, _) in ExamplesGame.All)
        {
            game.Input.SetForced("confirm", true);
            game.StepForTest();
            game.StepForTest();
            game.Input.SetForced("confirm", false);
            for (int i = 0; i < 90; i++) game.StepForTest();
            Assert.IsNotInstanceOfType<MenuScene>(game.Scenes.Current, name);
            game.Input.SetForced("pause", true);
            game.StepForTest();
            game.Input.SetForced("pause", false);
            game.StepForTest();
            Assert.IsInstanceOfType<MenuScene>(game.Scenes.Current, $"{name}: pause goes back to the list");
            game.Input.SetForced("down", true);
            game.StepForTest();
            game.Input.SetForced("down", false);
            game.StepForTest();
        }
    }

    [TestMethod]
    public void TheSavingExampleWritesAndReadsItsSlot()
    {
        var game = new ExamplesGame();
        game.InitializeForTest(new HeadlessPlatform());
        game.Scenes.Push(new SaveExample());
        game.StepForTest();
        foreach (var action in new[] { "right", "right", "confirm" })
        {
            game.Input.SetForced(action, true);
            game.StepForTest();
            game.Input.SetForced(action, false);
            game.StepForTest();
        }
        // The game's saves are in memory for a test; another store on the same medium reads what the example wrote.
        var saved = new SaveStore(game.Saves.Storage).Load<SaveExample.Progress>("example");
        Assert.IsNotNull(saved);
        Assert.AreEqual(2, saved.Coins);
        Assert.HasCount(1, saved.Visited);
    }

    [TestMethod]
    public void TheDeclaredSaveTypesReadAndWriteTheSameSlot()
    {
        var saves = Directory.CreateTempSubdirectory("examples-").FullName;
        var store = new SaveStore("MicroEngineExamples", saves);
        Assert.AreEqual(0, TypedSaves.Load(store).Coins, "no save yet: a new progress");
        // A slot the example wrote without the declared types loads with them.
        Assert.IsTrue(store.Save("example", new SaveExample.Progress { Coins = 2, Visited = ["room 1"] }));
        string written = File.ReadAllText(Path.Combine(saves, "example.json"));
        var loaded = TypedSaves.Load(store);
        Assert.AreEqual(2, loaded.Coins);
        Assert.HasCount(1, loaded.Visited);
        // And saving with them writes the same file, which the example reads back.
        Assert.IsTrue(TypedSaves.Save(store, loaded));
        Assert.AreEqual(written, File.ReadAllText(Path.Combine(saves, "example.json")));
        Assert.AreEqual(2, store.Load<SaveExample.Progress>("example")!.Coins);
        // The other declared type is versioned: its schema uses the same metadata.
        Assert.IsTrue(ProfileSaves.Save(store, new Profile { Gold = 5 }));
        Assert.AreEqual(5, ProfileSaves.Load(store, out string notice).Gold);
        Assert.AreEqual("", notice);
        Directory.Delete(saves, true);
    }
}

[TestClass]
public sealed class ExtendingTests
{
    [TestMethod]
    public void AFormatOfTheGamesOwnIsASoundAndStreamedMusic()
    {
        MicroEngine.Audio.AudioDecoders.Add("pcm16", bytes => new Pcm16Stream(bytes));
        try
        {
            // A second of a square wave, 16-bit little endian.
            var file = new byte[44100 * 2];
            for (int i = 0; i < 44100; i++) BitConverter.TryWriteBytes(file.AsSpan(i * 2), (short)(i % 200 < 100 ? 8192 : -8192));
            string path = Path.Combine(Directory.CreateTempSubdirectory("examples-pcm16-").FullName, "square.pcm16");
            File.WriteAllBytes(path, file);
            var device = new MicroEngine.Audio.CaptureAudioDevice(60);
            var audio = new MicroEngine.Audio.AudioMixer(device) { SfxVolume = 1 };
            audio.AddSoundFile("square", path);
            audio.AddMusicFile("square-music", path, loop: false);
            audio.Play("square", pan: 0);
            for (int i = 0; i < 6; i++) { audio.Pump(); audio.Update(1 / 60f); }
            Assert.AreEqual(0.25f, device.Output.Samples[2 * 50], 1e-4f, "the file as a sound effect");
            Assert.AreEqual(-0.25f, device.Output.Samples[2 * 150], 1e-4f);
            audio.PlayMusic("square-music", fadeSeconds: 0);
            Assert.AreEqual(1.0, audio.MusicDuration, 1e-9, "the stream tells its length");
            Assert.IsTrue(audio.SeekMusic(0.5), "and can be sought");
            for (int i = 0; i < 6; i++) { audio.Pump(); audio.Update(1 / 60f); }
            Assert.AreEqual(0.6, audio.MusicPosition, 1e-9);
            Assert.AreEqual(0.25f, device.Output.Samples[2 * (6 * 735 + 10) + 1], 1e-4f, "the file as streamed music from its middle, on the right too");
        }
        finally
        {
            MicroEngine.Audio.AudioDecoders.Remove("pcm16");
        }
    }


    [TestMethod]
    public void AGameSavesThroughACustomStorage()
    {
        string folder = Directory.CreateTempSubdirectory("examples-storage-").FullName;
        string path = Path.Combine(folder, "saves", "all.json");
        try
        {
            var storage = new SingleFileSaveStorage(path);
            Assert.AreEqual(0, storage.List().Count, "no file yet: no slot");
            Assert.IsFalse(File.Exists(path), "and reading creates nothing");
            var store = new SaveStore(storage);
            Assert.IsTrue(store.Save("slot", new SaveExample.Progress { Coins = 3 }));
            Assert.IsTrue(store.Save("other", new SaveExample.Progress { Coins = 5 }));
            Assert.AreEqual(3, store.Load<SaveExample.Progress>("slot")!.Coins);
            Assert.IsTrue(File.Exists(path), "every slot is in the one file");
            Assert.AreEqual(1, Directory.GetFiles(Path.GetDirectoryName(path)!).Length, "and nothing is left beside it");

            // The next launch reads the same file.
            var again = new SingleFileSaveStorage(path);
            Assert.AreEqual(path, again.Location);
            CollectionAssert.AreEquivalent(new[] { "slot", "other" }, again.List().Select(s => s.Name).ToArray());
            Assert.IsNull(again.List()[0].LastWrite, "one file has no time per slot");
            Assert.AreEqual(5, new SaveStore(again).Load<SaveExample.Progress>("other")!.Coins);

            again.Write("broken", "{ not json");
            Assert.IsNull(new SaveStore(again).Load<SaveExample.Progress>("broken"), "unreadable data loads as null");
            Assert.IsFalse(again.Exists("broken"));
            var third = new SingleFileSaveStorage(path);
            Assert.AreEqual("{ not json", third.Read("broken.corrupt"), "and is set aside in the file, not lost");
            Assert.AreEqual(2, third.List().Count, "a copy set aside is not a slot");
            third.Delete("other");
            Assert.IsFalse(new SingleFileSaveStorage(path).Exists("other"));

            // A file this storage did not write is a failure of the medium: the store loads nothing and replaces nothing.
            File.WriteAllText(path, "not a save file");
            var foreign = new SaveStore(new SingleFileSaveStorage(path));
            Assert.IsNull(foreign.Load<SaveExample.Progress>("slot"));
            Assert.IsFalse(foreign.Save("slot", new SaveExample.Progress()), "what could not be read is not written over");
            Assert.AreEqual("not a save file", File.ReadAllText(path));
        }
        finally { Directory.Delete(folder, true); }
    }

    [TestMethod]
    public void AGameWithControlsOfItsOwnHasNoDefaultActionAndItsMenusFollowItsNames()
    {
        var game = new OwnControlsGame();
        game.InitializeForTest(new HeadlessPlatform());
        CollectionAssert.AreEquivalent(new[] { "left", "right", "up", "down", "jump", "back", "pause", "fullscreen" }, game.Input.Actions.ToArray(),
            "only its own actions, and the engine's full-screen toggle");
        Assert.AreEqual("jump", game.Input.Names.Confirm);
        Assert.AreEqual("back", game.Input.Names.Cancel);

        var menu = new MenuProbe();
        game.Scenes.Push(menu);
        game.StepForTest();
        game.Input.SetForced("jump", true);
        game.StepForTest();
        Assert.AreEqual(0, menu.Chosen, "a menu confirms with the action named Confirm");
    }

    private sealed class MenuProbe : Scene
    {
        public int? Chosen { get; private set; }
        public override void Enter() => Widgets.Content = new MicroEngine.UI.Stack()
            .Add(new MicroEngine.UI.Button("one", () => Chosen ??= 0))
            .Add(new MicroEngine.UI.Button("two", () => Chosen ??= 1));
        public override void Update(float dt) { }
        public override void Draw(MicroEngine.Graphics.IRenderer r) { }
    }

    [TestMethod]
    [DoNotParallelize] // redirects the console
    public void AWrappedProfileJoinsTheCatalogAndRunsTheGame()
    {
        var profile = ReportingPlatform.Wrap(HeadlessPlatform.Profile);
        var catalog = new PlatformCatalog().Add(HeadlessPlatform.Profile).Add(profile);
        Assert.AreEqual("headless-reported", profile.Name);
        var output = new StringWriter();
        var previous = Console.Out;
        Console.SetOut(output);
        int exit;
        try { exit = GameLauncher.Run(new ExamplesGame(), ["--platform", "headless-reported", "--frames", "30"], catalog); }
        finally { Console.SetOut(previous); }
        Assert.AreEqual(0, exit);
        StringAssert.Contains(output.ToString(), "started MicroEngine.Core.HeadlessPlatform (without sound)");
        StringAssert.Contains(output.ToString(), "done: 30 updates, 30 frames", "the original platform, its preset included");
    }
}

/// <summary>The layer example (UI guide): a bubble following a character, a banner sliding in and fading out.</summary>
[TestClass]
public sealed class LayerExampleTests
{
    [TestMethod]
    public void TheBubbleStaysOverTheCharacterAsItWalks()
    {
        var (game, platform) = SettingsExampleTests.Start(new LayerExample());
        var scene = (LayerExample)game.Scenes.Current!;
        for (int i = 0; i < 60; i++)
        {
            SettingsExampleTests.Frame(game, platform);
            var head = game.Views.CanvasToUi(scene.Character);
            var b = scene.Bubble.Bounds;
            Assert.IsTrue(Math.Abs(b.Center.X - head.X) <= 2 && b.Bottom <= head.Y, $"step {i}: the bubble {b} sits over the head {head}");
        }
    }

    [TestMethod]
    public void ConfirmSlidesTheBannerInThenItFadesOut()
    {
        var (game, platform) = SettingsExampleTests.Start(new LayerExample());
        var scene = (LayerExample)game.Scenes.Current!;
        Assert.AreEqual(0, scene.Banner.Opacity, "hidden at first");
        SettingsExampleTests.Press(game, platform, "confirm");
        for (int i = 0; i < 30; i++) SettingsExampleTests.Frame(game, platform);
        Assert.AreEqual(1, scene.Banner.Opacity, 1e-3f);
        Assert.AreEqual(System.Numerics.Vector2.Zero, scene.Banner.Offset, "in place");
        var corner = game.Scenes.Current!.Widgets.Size;
        Assert.IsTrue(Math.Abs(scene.Banner.Bounds.Right - (corner.X - 4)) <= 1, "four units from the right edge");
        for (int i = 0; i < 240; i++) SettingsExampleTests.Frame(game, platform);
        Assert.AreEqual(0, scene.Banner.Opacity, 1e-3f, "faded out again");
    }
}

/// <summary>The dialogue example (focused examples): a box of labels revealing pages, then two buttons.</summary>
[TestClass]
public sealed class DialogueExampleTests
{
    [TestMethod]
    public void PagesRevealLetterByLetterContinueWhenLongAndEndInAnAnswer()
    {
        var (game, platform) = SettingsExampleTests.Start(new DialogueExample());
        var scene = (DialogueExample)game.Scenes.Current!;
        Assert.AreEqual("GARDENER", scene.Speaker.Text);
        SettingsExampleTests.Frame(game, platform);
        var reveal = scene.Text.Reveal!;
        Assert.IsTrue(reveal.Revealed is > 0 and < 10, $"the page reveals a little at a time ({reveal.Revealed})");
        var size = scene.Dialogue.Bounds;

        var seen = new List<string>();
        for (int boxes = 0; scene.Dialogue.Visible && boxes < 10; boxes++)
        {
            SettingsExampleTests.Press(game, platform, "confirm");             // the rest of the box at once
            Assert.IsTrue(reveal.Complete);
            Assert.AreEqual(scene.Text.Text, string.Join('\n', scene.Text.VisibleLines), "the whole box shows");
            Assert.IsTrue(scene.Text.Lines.Count <= 3, "a box holds three lines at most");
            for (int i = 0; i < 20; i++) SettingsExampleTests.Frame(game, platform);   // the arrow blinks
            Assert.AreEqual(size, scene.Dialogue.Bounds, "and keeps its size");
            seen.Add(scene.Text.Text.Replace('\n', ' '));
            SettingsExampleTests.Press(game, platform, "confirm");             // the next box
        }
        Assert.AreEqual(3, seen.Count, "the long first page takes two boxes, the question one");
        Assert.AreEqual("Welcome! The gems only grow at night, and only where the moonlight touches the soil of the old garden " +
            "behind the well. My lantern broke last winter, so I cannot find them on my own any more.", seen[0] + " " + seen[1],
            "the long page continues where the first box stopped, nothing cut");
        Assert.IsTrue(scene.Answers.Visible, "after the last page, the answer");

        SettingsExampleTests.Press(game, platform, "confirm");                 // YES has the focus
        Assert.AreEqual("THANK YOU!", scene.Result.Text);
        Assert.IsFalse(scene.Answers.Visible);
    }
}

/// <summary>The nine-slice example (UI guide): a menu drawn with images of the game's own.</summary>
[TestClass]
public sealed class SkinExampleTests
{
    [TestMethod]
    public void TheMenuDrawsWithItsImagesAndItsButtonsWork()
    {
        var (game, platform) = SettingsExampleTests.Start(new SkinExample());
        var scene = (SkinExample)game.Scenes.Current!;
        Assert.IsNotNull(scene.Widgets.Theme.Panel.Image, "buttons draw the wooden frame");
        Assert.IsNotNull(scene.Menu.Style?.Image, "the panel draws the parchment");
        Assert.AreNotEqual(scene.Widgets.Theme.Panel.Image!.Value.Source, scene.Menu.Style!.Value.Image!.Value.Source, "two parts of one image");
        SettingsExampleTests.Press(game, platform, "down");
        SettingsExampleTests.Press(game, platform, "confirm");
        Assert.AreEqual("OPTIONS", scene.Chosen);
    }
}

/// <summary>The title menu example (focused examples): a menu of the widget tree with a cursor sound.</summary>
[TestClass]
public sealed class MenuExampleTests
{
    private static readonly MicroEngine.Input.DeviceId Mouse = new(2);

    [TestMethod]
    public void TheCursorSkipsWhatCannotBeChosenCountsItsMovesAndFollowsTheMouse()
    {
        var (game, platform) = SettingsExampleTests.Start(new MenuExample());
        var scene = (MenuExample)game.Scenes.Current!;
        Assert.AreSame(scene.Items[0], scene.Widgets.Focused);
        Assert.AreEqual(0, scene.Moves, "the first focus is not a move");
        SettingsExampleTests.Press(game, platform, "down");
        Assert.AreSame(scene.Items[2], scene.Widgets.Focused, "CONTINUE cannot be chosen yet: the cursor skips it");
        Assert.AreEqual(1, scene.Moves);
        SettingsExampleTests.Press(game, platform, "confirm");
        Assert.AreEqual("OPTIONS WOULD OPEN HERE", scene.Result.Text);

        var first = scene.Items[0].Bounds;
        platform.Devices.Send(MicroEngine.Input.InputEvent.PointerMove(Mouse, 0, MicroEngine.Input.PointerKind.Mouse,
            game.Views.UiToCanvas(new System.Numerics.Vector2(first.X + first.Width / 2, first.Y + first.Height / 2))));
        SettingsExampleTests.Frame(game, platform);
        SettingsExampleTests.Frame(game, platform);
        Assert.AreSame(scene.Items[0], scene.Widgets.Focused, "the mouse over an item moves the cursor there");
        Assert.AreEqual(2, scene.Moves);
    }
}

/// <summary>The achievements example: the engine's list in the scene, its banner in the game's own widgets, and a look of the example's own.</summary>
[TestClass]
public sealed class AchievementsExampleTests
{
    [TestMethod]
    public void ProgressShowsInTheListAndEveryUnlockGetsItsOwnBanner()
    {
        var (game, platform) = SettingsExampleTests.Start(new AchievementsExample());
        var scene = (AchievementsExample)game.Scenes.Current!;
        Assert.IsNull(scene.Banner.Current, "no banner before an unlock");
        Assert.AreSame(scene.Banner, ((MicroEngine.UI.Layer)game.Overlay.Content!).Children.Single(), "the banner is the game's, above every scene");
        Assert.AreEqual("COLLECT A GEM", ((MicroEngine.UI.Button)scene.Widgets.Focused!).Text);

        SettingsExampleTests.Press(game, platform, "confirm");
        Assert.IsTrue(scene.Tracker.IsUnlocked("first"));
        Assert.AreEqual(1, scene.Tracker.Progress("five"));
        Assert.AreEqual("first", scene.Banner.Current!.Id);
        for (int i = 0; i < 30; i++) SettingsExampleTests.Frame(game, platform);
        Assert.AreEqual(1f, scene.Banner.Queue.Shown, "the banner slid in");

        SettingsExampleTests.Press(game, platform, "right");
        SettingsExampleTests.Press(game, platform, "confirm");   // a second unlock while the first banner shows
        Assert.IsTrue(scene.Tracker.IsUnlocked("reset"));
        Assert.AreEqual("first", scene.Banner.Current!.Id, "it waits for the first banner to leave");
        Assert.AreEqual(1, scene.Banner.Queue.Pending);
        for (int i = 0; i < 200; i++) SettingsExampleTests.Frame(game, platform);
        Assert.AreEqual("reset", scene.Banner.Current!.Id, "then shows in turn");

        // Down from the buttons is the list; its cursor walks the achievements and stops at the last one.
        SettingsExampleTests.Press(game, platform, "down");
        Assert.AreSame(scene.List, scene.Widgets.Focused);
        for (int i = 0; i < 5; i++) SettingsExampleTests.Press(game, platform, "down");
        Assert.AreEqual(3, scene.List.Selected);
        Assert.AreEqual((4, 0), (scene.List.VisibleRows, scene.List.FirstVisible), "the four achievements are in sight, the secret one among them");
    }

    [TestMethod]
    public void TheOwnLookDrawsTheSameBannerAndTheSameRows()
    {
        var (game, platform) = SettingsExampleTests.Start(new AchievementsExample());
        var scene = (AchievementsExample)game.Scenes.Current!;
        Assert.IsNull(scene.Banner.Skin);
        SettingsExampleTests.Press(game, platform, "right");
        SettingsExampleTests.Press(game, platform, "right");
        Assert.AreEqual("OWN LOOK", ((MicroEngine.UI.Button)scene.Widgets.Focused!).Text);
        SettingsExampleTests.Press(game, platform, "confirm");
        Assert.IsNotNull(scene.Banner.Skin);
        Assert.IsNotNull(scene.List.RowSkin);
        scene.Tracker.Unlock("first");
        SettingsExampleTests.Frame(game, platform);
        var frame = new MicroEngine.Kernel.FrameContext(1 / 60.0, 1 / 60.0, 1f, game.UpdateCount, 0);
        game.Schedule.Run(MicroEngine.Kernel.FramePhase.Render, frame);       // the skins draw without a fault
        game.Schedule.Run(MicroEngine.Kernel.FramePhase.Present, frame);
        Assert.AreEqual("first", scene.Banner.Current!.Id);

        game.Scenes.Pop();
        SettingsExampleTests.Frame(game, platform);
        Assert.IsNull(game.Overlay.Content, "the example takes its banner down when it leaves");
        scene.Tracker.Unlock("reset");
        Assert.AreEqual(0, scene.Banner.Queue.Pending, "and detaches it: a scene that left hears no more unlocks");
    }
}

/// <summary>The text entry example (UI guide): a text field, its Enter, and copy and paste buttons on the clipboard.</summary>
[TestClass]
public sealed class TextEntryExampleTests
{
    private static readonly MicroEngine.Input.DeviceId Keyboard = new(1);

    [TestMethod]
    public void TypingSubmitsAndTheButtonsCopyAndPasteTheWholeField()
    {
        var (game, platform) = SettingsExampleTests.Start(new TextEntryExample());
        var scene = (TextEntryExample)game.Scenes.Current!;
        Assert.AreSame(scene.Field, scene.Widgets.Focused, "the field starts with the focus");

        platform.Devices.Send(MicroEngine.Input.InputEvent.TextInput(Keyboard, "Ada"));
        SettingsExampleTests.Frame(game, platform);
        platform.Devices.Send(MicroEngine.Input.InputEvent.KeyDown(Keyboard, MicroEngine.Input.Key.Enter));
        SettingsExampleTests.Frame(game, platform);
        Assert.AreEqual("HELLO, ADA", scene.Status.Text);

        scene.Widgets.Focus(scene.CopyButton);
        SettingsExampleTests.Press(game, platform, "confirm");
        Assert.AreEqual("Ada", platform.Clipboard.Text);
        Assert.AreEqual("COPIED", scene.Status.Text);

        platform.Clipboard.Text = "Grace";
        scene.Widgets.Focus(scene.PasteButton);
        SettingsExampleTests.Press(game, platform, "confirm");
        Assert.AreEqual("Grace", scene.Field.Text, "paste replaces the whole field");

        platform.Clipboard.Text = null;
        SettingsExampleTests.Press(game, platform, "confirm");
        Assert.AreEqual(("Grace", "NOTHING TO PASTE"), (scene.Field.Text, scene.Status.Text));
    }
}

/// <summary>The shaping example (text guide): Arabic and Hebrew from fallbacks of one shaped font, served to widgets too.</summary>
[TestClass]
public sealed class ShapingExampleTests
{
    [TestMethod]
    public void ArabicAndHebrewComeFromTheFallbacksAndRunRightToLeft()
    {
        var (game, platform) = SettingsExampleTests.Start(new ShapingExample());
        var scene = (ShapingExample)game.Scenes.Current!;
        var arabic = scene.Text.Shape("مرحبا بالعالم");
        Assert.IsTrue(arabic.Where(g => g.Advance > 0 && g.Cluster != 5).All(g => g.Face == 1 && g.Glyph != 0), "Arabic letters from Noto Sans Arabic, none missing");
        Assert.IsTrue(arabic[0].Cluster > arabic[^1].Cluster, "the last letter is drawn first, at the left");
        Assert.IsTrue(scene.Text.Shape("שלום עולם").Where(g => g.Cluster != 4).All(g => g.Face == 2 && g.Glyph != 0), "Hebrew from Noto Sans Hebrew");
        Assert.IsTrue(scene.Text.Shape("Hello").All(g => g.Face == 0), "Latin from Inter");
        Assert.IsInstanceOfType<MicroEngine.Graphics.ShapedFontSize>(scene.Widgets.Font, "the widgets use the shaped font");
        CollectionAssert.AreEqual(new[] { false, true, true, true, false }, ShapingExample.Lines.Select(scene.Text.IsRightToLeft).ToArray(), "each line aligned to the side it starts from");
        var mixed = scene.Text.Shape(ShapingExample.Lines[3]).Select(g => g.Cluster).Distinct().ToList();
        Assert.IsTrue(mixed.IndexOf(6) < mixed.IndexOf(8), "Bob reads left to right inside the Arabic line");
        game.Scenes.Pop();
        SettingsExampleTests.Frame(game, platform);
        Assert.ThrowsExactly<ObjectDisposedException>(() => scene.Text.Shape("x"), "leaving the example releases its font");
    }
}

/// <summary>The inventory example (UI guide): slots in a grid, the description following the focus.</summary>
[TestClass]
public sealed class InventoryExampleTests
{
    private static readonly MicroEngine.Input.DeviceId Mouse = new(2);

    [TestMethod]
    public void TheArrowsMoveByRowsAndColumnsAndConfirmUsesTheItem()
    {
        var (game, platform) = SettingsExampleTests.Start(new InventoryExample());
        var scene = game.Scenes.Current!;
        var slots = scene.Widgets.AllWidgets.OfType<ItemSlot>().ToArray();
        Assert.AreSame(slots[0], scene.Widgets.Focused);
        SettingsExampleTests.Press(game, platform, "down");
        Assert.AreSame(slots[4], scene.Widgets.Focused, "down is the slot below: four columns");
        var about = scene.Widgets.AllWidgets.OfType<MicroEngine.UI.Label>().Single();
        Assert.AreEqual("BREAKS CRACKED WALLS", about.Text, "the description follows the focus");
        SettingsExampleTests.Press(game, platform, "confirm");
        Assert.AreEqual(4, slots[4].Count);
        Assert.AreEqual("USED BOMB, 4 LEFT", about.Text);
    }

    [TestMethod]
    public void AClickOnASlotUsesItsItem()
    {
        var (game, platform) = SettingsExampleTests.Start(new InventoryExample());
        var key = game.Scenes.Current!.Widgets.AllWidgets.OfType<ItemSlot>().Single(s => s.Name == "KEY");
        var at = game.Views.UiToCanvas(key.Bounds.Center);
        platform.Devices.Send(MicroEngine.Input.InputEvent.PointerDown(Mouse, 0, MicroEngine.Input.PointerKind.Mouse, at));
        platform.Devices.Send(MicroEngine.Input.InputEvent.PointerUp(Mouse, 0, MicroEngine.Input.PointerKind.Mouse, at));
        SettingsExampleTests.Frame(game, platform);
        Assert.AreEqual(0, key.Count);
    }
}

/// <summary>The long list example (UI guide): thirty buttons in a scrolling view.</summary>
[TestClass]
public sealed class LongListExampleTests
{
    private static readonly MicroEngine.Input.DeviceId Mouse = new(2);

    [TestMethod]
    public void TheFocusGoesToTheLastLevelAndTheViewFollowsIt()
    {
        var (game, platform) = SettingsExampleTests.Start(new LongListExample());
        var scene = (LongListExample)game.Scenes.Current!;
        Assert.IsGreaterThan(0, scene.List.MaxScroll, "thirty levels do not fit");
        SettingsExampleTests.Press(game, platform, "up");                 // wraps from the first level to the last
        SettingsExampleTests.Press(game, platform, "confirm");
        Assert.AreEqual("LEVEL 30", scene.Picked);
        Assert.AreEqual(scene.List.MaxScroll, scene.List.Scroll, "the view scrolled to the end to show it");
    }

    [TestMethod]
    public void TheWheelScrollsAndAClickPicksTheLevelUnderThePointer()
    {
        var (game, platform) = SettingsExampleTests.Start(new LongListExample());
        var scene = (LongListExample)game.Scenes.Current!;
        var inside = new System.Numerics.Vector2(scene.List.Bounds.X + 20, scene.List.Bounds.Y + 20);
        platform.Devices.Send(MicroEngine.Input.InputEvent.WheelMoved(Mouse, new System.Numerics.Vector2(0, -2), game.Views.UiToCanvas(inside)));
        SettingsExampleTests.Frame(game, platform);
        Assert.IsGreaterThan(0, scene.List.Scroll);

        SettingsExampleTests.Frame(game, platform);                         // laid out at the new offset
        var level = scene.Widgets.AllWidgets.OfType<MicroEngine.UI.Button>().First(b => scene.List.Bounds.Contains(b.Bounds.Center));
        Assert.AreNotEqual("LEVEL 01", level.Text, "the first level scrolled away");
        var at = game.Views.UiToCanvas(level.Bounds.Center);
        platform.Devices.Send(MicroEngine.Input.InputEvent.PointerDown(Mouse, 0, MicroEngine.Input.PointerKind.Mouse, at));
        platform.Devices.Send(MicroEngine.Input.InputEvent.PointerUp(Mouse, 0, MicroEngine.Input.PointerKind.Mouse, at));
        SettingsExampleTests.Frame(game, platform);
        Assert.AreEqual(level.Text, scene.Picked);
    }
}

/// <summary>The settings screen example (UI guide): a slider, a toggle and a value selector built on widget primitives.</summary>
[TestClass]
public sealed class SettingsExampleTests
{
    private static readonly MicroEngine.Input.DeviceId Mouse = new(2);

    private sealed class NoEvents : MicroEngine.Platform.IEngineEventSink
    {
        public void Resized(MicroEngine.Kernel.SurfaceResized size) { }
        public void FocusChanged(bool focused) { }
        public void Suspending() { }
        public void Resumed() { }
        public void QuitRequested() { }
    }

    private static (ExamplesGame Game, HeadlessPlatform Platform, SettingsExample Scene) Open()
    {
        var (game, platform) = Start(new SettingsExample());
        return (game, platform, (SettingsExample)game.Scenes.Current!);
    }

    /// <summary>The examples game on a 960×540 headless window with <paramref name="scene"/> on top, its UI laid out.</summary>
    /// <param name="scene">The example to open.</param>
    /// <param name="audio">The audio device to play through (a capture device, to check what is heard); null for the silent one.</param>
    internal static (ExamplesGame Game, HeadlessPlatform Platform) Start(Scene scene, Func<MicroEngine.Audio.IAudioDevice>? audio = null)
    {
        var game = new ExamplesGame();
        var platform = audio is null
            ? HeadlessPlatform.For(game.Settings, rasterize: false)
            : HeadlessPlatform.For(new PlatformRequest(game.Settings) { Audio = audio });
        platform.Resize(960, 540);
        platform.PumpEvents(new NoEvents());
        game.InitializeForTest(platform);
        game.Scenes.Push(scene);
        Frame(game, platform);            // the push applies at the step
        // Headless tests do not draw, and drawing is what gives the UI its size.
        scene.Widgets.Size = game.Views.CanvasToUi(new System.Numerics.Vector2(game.Settings.VirtualWidth, game.Settings.VirtualHeight));
        Frame(game, platform);
        return (game, platform);
    }

    internal static void Frame(ExamplesGame game, HeadlessPlatform platform)
    {
        game.StepForTest();
    }

    internal static void Press(ExamplesGame game, HeadlessPlatform platform, string action)
    {
        game.Input.SetForced(action, true);
        Frame(game, platform);
        game.Input.SetForced(action, false);
        Frame(game, platform);
    }

    private static T Find<T>(SettingsExample scene, int index = 0) where T : MicroEngine.UI.Widget =>
        scene.Widgets.AllWidgets.OfType<T>().ElementAt(index);

    [TestMethod]
    public void TheKeyboardMovesThroughTheRowsAndChangesEachControl()
    {
        var (game, platform, scene) = Open();
        float music = game.Audio.MusicVolume;
        Assert.AreSame(Find<Slider>(scene), scene.Widgets.Focused, "the first slider has the focus");
        Press(game, platform, "left");
        Assert.AreEqual(music - 0.1f, game.Audio.MusicVolume, 1e-4f, "left lowers the music, and does not move the focus");
        Assert.AreSame(Find<Slider>(scene), scene.Widgets.Focused);

        Press(game, platform, "down");
        Press(game, platform, "down");
        Assert.AreSame(Find<Toggle>(scene), scene.Widgets.Focused);
        Press(game, platform, "confirm");
        Assert.IsFalse(Find<Toggle>(scene).On);

        Press(game, platform, "down");
        Press(game, platform, "right");
        Assert.AreEqual("HARD", Find<Choice>(scene).Value);
        Press(game, platform, "right");
        Assert.AreEqual("EASY", Find<Choice>(scene).Value, "the selector wraps");
    }

    [TestMethod]
    public void DraggingTheSliderSetsItFromThePointerEvenPastItsEnd()
    {
        var (game, platform, scene) = Open();
        var effects = Find<Slider>(scene, 1);
        var b = effects.Bounds;
        var at = (float fraction) => game.Views.UiToCanvas(new System.Numerics.Vector2(b.X + b.Width * fraction, b.Y + b.Height / 2));
        platform.Devices.Send(MicroEngine.Input.InputEvent.PointerDown(Mouse, 0, MicroEngine.Input.PointerKind.Mouse, at(0.25f)));
        Frame(game, platform);
        Assert.AreEqual(0.25f, game.Audio.SfxVolume, 0.02f);
        Assert.AreSame(effects, scene.Widgets.Focused, "a press focuses the slider");

        platform.Devices.Send(MicroEngine.Input.InputEvent.PointerMove(Mouse, 0, MicroEngine.Input.PointerKind.Mouse, at(3f)));
        Frame(game, platform);
        Assert.AreEqual(1f, game.Audio.SfxVolume, "dragged past the end: full");
        platform.Devices.Send(MicroEngine.Input.InputEvent.PointerUp(Mouse, 0, MicroEngine.Input.PointerKind.Mouse, at(3f)));
        Frame(game, platform);
        platform.Devices.Send(MicroEngine.Input.InputEvent.PointerMove(Mouse, 0, MicroEngine.Input.PointerKind.Mouse, at(0f)));
        Frame(game, platform);
        Assert.AreEqual(1f, game.Audio.SfxVolume, "after the release, moves no longer drag");
    }

    [TestMethod]
    public void AClickSwitchesTheToggleAndCancelLeavesTheScreen()
    {
        var (game, platform, scene) = Open();
        var toggle = Find<Toggle>(scene);
        var c = game.Views.UiToCanvas(new System.Numerics.Vector2(toggle.Bounds.X + 2, toggle.Bounds.Y + 2));
        platform.Devices.Send(MicroEngine.Input.InputEvent.PointerDown(Mouse, 0, MicroEngine.Input.PointerKind.Mouse, c));
        platform.Devices.Send(MicroEngine.Input.InputEvent.PointerUp(Mouse, 0, MicroEngine.Input.PointerKind.Mouse, c));
        Frame(game, platform);
        Assert.IsFalse(toggle.On);

        Press(game, platform, "cancel");
        Assert.IsNotInstanceOfType<SettingsExample>(game.Scenes.Current);
    }
}

/// <summary>The controls screen example (input guide): rebinding, swapping a taken control, resetting and saving.</summary>
[TestClass]
public sealed class RebindExampleTests
{
    private static readonly MicroEngine.Input.DeviceId Keyboard = new(1), Pad = new(2);

    private static MicroEngine.Input.InputMap Defaults()
    {
        var map = MicroEngine.Input.InputMap.CreateDefault();
        RebindExample.BindDefaults(map);
        return map;
    }

    private static string[] Keys(MicroEngine.Input.InputMap map, string action) => [.. map.GetBindings(action)!.Keys.Select(k => k.ToString())];
    private static string[] Buttons(MicroEngine.Input.InputMap map, string action) => [.. map.GetBindings(action)!.Buttons.Select(b => b.ToString())];

    [TestMethod]
    public void AFreeKeyReplacesTheActionsKeysAndLeavesTheOthersAlone()
    {
        var map = Defaults();
        RebindExample.Assign(map, "jump", MicroEngine.Input.InputEvent.KeyDown(Keyboard, MicroEngine.Input.Key.Q));
        CollectionAssert.AreEqual(new[] { "Q" }, Keys(map, "jump"));
        CollectionAssert.AreEqual(new[] { "A" }, Buttons(map, "jump"), "a key replaces keys, not buttons");
        CollectionAssert.AreEqual(new[] { "X" }, Keys(map, "fire"));
    }

    [TestMethod]
    public void AKeyAnotherGameplayActionUsesIsSwapped()
    {
        var map = Defaults();
        RebindExample.Assign(map, "jump", MicroEngine.Input.InputEvent.KeyDown(Keyboard, MicroEngine.Input.Key.X));
        CollectionAssert.AreEqual(new[] { "X" }, Keys(map, "jump"));
        CollectionAssert.AreEqual(new[] { "Z", "Space" }, Keys(map, "fire"), "fire gets the keys jump gave up");
        CollectionAssert.Contains(Keys(map, "cancel"), "X", "menu actions keep their keys");
    }

    [TestMethod]
    public void AButtonAnotherGameplayActionUsesIsSwapped()
    {
        var map = Defaults();
        RebindExample.Assign(map, "fire", MicroEngine.Input.InputEvent.ButtonDown(Pad, MicroEngine.Input.PadButton.A));
        CollectionAssert.AreEqual(new[] { "A" }, Buttons(map, "fire"));
        CollectionAssert.AreEqual(new[] { "X" }, Buttons(map, "jump"));
        CollectionAssert.AreEqual(new[] { "X" }, Keys(map, "fire"), "a button replaces buttons, not keys");
    }

    [TestMethod]
    public void TheActionsOwnControlChangesNothing()
    {
        var map = Defaults();
        RebindExample.Assign(map, "jump", MicroEngine.Input.InputEvent.KeyDown(Keyboard, MicroEngine.Input.Key.Space));
        CollectionAssert.AreEqual(new[] { "Z", "Space" }, Keys(map, "jump"));
    }

    [TestMethod]
    public void TheScreenRebindsWithTheNextPressSavesItAndEscapeKeepsTheBinding()
    {
        var platform = new HeadlessPlatform();
        var game = new ExamplesGame();
        game.InitializeForTest(platform);
        game.Scenes.Push(new RebindExample());
        game.StepForTest();

        void Choose()
        {
            game.Input.SetForced("confirm", true);
            game.StepForTest();
            game.Input.SetForced("confirm", false);
            game.StepForTest();
        }
        void Press(MicroEngine.Input.Key key)
        {
            platform.Devices.Send(MicroEngine.Input.InputEvent.KeyDown(Keyboard, key));
            game.StepForTest();
            platform.Devices.Send(MicroEngine.Input.InputEvent.KeyUp(Keyboard, key));
            game.StepForTest();
        }

        Choose();                        // "jump", the first entry
        Press(MicroEngine.Input.Key.Q);
        CollectionAssert.AreEqual(new[] { "Q" }, Keys(game.Input, "jump"));
        Assert.IsFalse(game.Input.Down("jump"), "the press that chose the key is not also a jump");

        Choose();
        Press(MicroEngine.Input.Key.Escape);
        CollectionAssert.AreEqual(new[] { "Q" }, Keys(game.Input, "jump"), "escape keeps the binding");
        Assert.IsInstanceOfType<RebindExample>(game.Scenes.Current, "and does not leave the screen");

        var reloaded = Defaults();
        Assert.IsTrue(reloaded.LoadBindings(game.Saves.Storage));
        CollectionAssert.AreEqual(new[] { "Q" }, Keys(reloaded, "jump"), "the change was saved");
        var written = MicroEngine.Input.InputBindingSet.FromJson(game.Saves.Storage.Read(MicroEngine.Input.InputMap.BindingsSlot)!);
        CollectionAssert.AreEqual(new[] { "fire", "jump" }, written.Actions.Select(a => a.Action).ToArray(), "the actions the screen offers, and no menu action");
    }
}

/// <summary>The save-versioning example (persistence guide): old saves load through their steps, newer ones are never replaced.</summary>
[TestClass]
public sealed class SaveVersionTests
{
    private static (MemorySaveStorage Storage, SaveStore Store) With(string? profileJson)
    {
        var storage = new MemorySaveStorage();
        if (profileJson is not null) storage.Write(ProfileSaves.Slot, profileJson);
        return (storage, new SaveStore(storage));
    }

    [TestMethod]
    public void ASaveFromTheFirstReleaseLoadsThroughEveryStepAndTheOriginalIsKept()
    {
        const string original = """{ "Coins": 7 }""";   // version 1: written before the profile had a schema
        var (storage, store) = With(original);
        var profile = ProfileSaves.Load(store, out string notice);
        Assert.AreEqual(7, profile.Gold, "2 -> 3 renamed Coins to Gold");
        Assert.AreEqual(3, profile.Lives, "1 -> 2 added lives");
        StringAssert.Contains(notice, "version 1");
        Assert.AreEqual(original, storage.Read(ProfileSaves.Slot), "loading alone never rewrites the slot");

        Assert.IsTrue(ProfileSaves.Save(store, profile));
        Assert.AreEqual(original, storage.Read("profile.v1.backup"), "the first save keeps what the older version wrote");
        Assert.AreEqual(7, ProfileSaves.Load(store, out notice).Gold);
        Assert.AreEqual("", notice, "saved again, it is current");
    }

    [TestMethod]
    public void ASaveFromAnIntermediateVersionRunsOnlyTheRemainingSteps()
    {
        var (_, store) = With("""{ "@version": 2, "Coins": 5, "Lives": 1 }""");
        var profile = ProfileSaves.Load(store, out string notice);
        Assert.AreEqual(5, profile.Gold);
        Assert.AreEqual(1, profile.Lives, "the 1 -> 2 step did not run again");
        StringAssert.Contains(notice, "version 2");
    }

    [TestMethod]
    public void EachStepIsTestedByItself()
    {
        var save = System.Text.Json.Nodes.JsonNode.Parse("""{ "Coins": 5, "Lives": 1 }""")!.AsObject();
        ProfileSaves.RenameCoins(save);
        Assert.AreEqual("""{"Lives":1,"Gold":5}""", save.ToJsonString());

        var first = System.Text.Json.Nodes.JsonNode.Parse("""{ "Coins": 5 }""")!.AsObject();
        ProfileSaves.AddLives(first);
        Assert.AreEqual(3, first["Lives"]!.GetValue<int>());
    }

    [TestMethod]
    public void ACurrentSaveLoadsWithoutACopy()
    {
        var (storage, store) = With("""{ "@version": 3, "Gold": 9, "Lives": 2 }""");
        var profile = ProfileSaves.Load(store, out string notice);
        Assert.AreEqual(9, profile.Gold);
        Assert.AreEqual("", notice);
        Assert.IsTrue(ProfileSaves.Save(store, profile));
        Assert.HasCount(1, storage.List());
    }

    [TestMethod]
    public void NoSaveIsANewProfile()
    {
        var (_, store) = With(null);
        var profile = ProfileSaves.Load(store, out string notice);
        Assert.AreEqual(0, profile.Gold);
        Assert.AreEqual(3, profile.Lives);
        Assert.AreEqual("", notice);
    }

    [TestMethod]
    public void ASaveFromANewerBuildIsLeftAsItIsAndNotSavedOver()
    {
        const string newer = """{ "@version": 99, "Gold": 1 }""";
        var (storage, store) = With(newer);
        var profile = ProfileSaves.Load(store, out string notice);
        StringAssert.Contains(notice, "newer version");
        Assert.AreEqual(0, profile.Gold, "the game plays on with a new profile");
        Assert.IsFalse(ProfileSaves.Save(store, profile));
        Assert.AreEqual(newer, storage.Read(ProfileSaves.Slot));
    }

    [TestMethod]
    public void DamagedDataIsSetAsideAndANewProfileCanBeSaved()
    {
        var (storage, store) = With("""{ "@version": 3, "Gold": "lots" }""");
        ProfileSaves.Load(store, out string notice);
        StringAssert.Contains(notice, "set aside");
        Assert.IsNotNull(storage.ReadSetAside("profile"));
        Assert.IsTrue(ProfileSaves.Save(store, new Profile()));
    }

    [TestMethod]
    public void WithoutACopyOfTheOriginalAnOldSaveIsNotReplaced()
    {
        const string original = """{ "Coins": 4 }""";
        var storage = new BackupRefusingStorage();
        storage.Write(ProfileSaves.Slot, original);
        var store = new SaveStore(storage);
        var profile = ProfileSaves.Load(store, out _);
        Assert.AreEqual(4, profile.Gold);
        Assert.IsFalse(ProfileSaves.Save(store, profile));
        Assert.AreEqual(original, storage.Read(ProfileSaves.Slot));
    }

    /// <summary>Memory slots that refuse every write except the profile itself, as a full disk would refuse the copy.</summary>
    private sealed class BackupRefusingStorage : ISaveStorage
    {
        private readonly MemorySaveStorage _slots = new();
        public string Location => "memory";
        public string? Read(string slot) => _slots.Read(slot);
        public void Write(string slot, string text)
        {
            if (slot != ProfileSaves.Slot) throw new IOException("disk full");
            _slots.Write(slot, text);
        }
        public bool Exists(string slot) => _slots.Exists(slot);
        public void Delete(string slot) => _slots.Delete(slot);
        public void SetAside(string slot) => _slots.SetAside(slot);
        public IReadOnlyList<MicroEngine.Platform.SlotInfo> List() => _slots.List();
    }
}

/// <summary>The samples keep the save folders they have always had, and a test of one never uses them.</summary>
[TestClass]
public sealed class SampleSaveIdTests
{
    [TestMethod]
    public void AStartedExampleKeepsItsSavesInMemory()
    {
        var game = new ExamplesGame();
        game.InitializeForTest(new HeadlessPlatform());
        Assert.IsInstanceOfType<MicroEngine.Core.MemorySaveStorage>(game.Saves.Storage);
    }

    [TestMethod]
    public void TheExamplesKeepTheirSaveFolder() =>
        Assert.AreEqual(SaveStore.DefaultDirectory("MicroEngineExamples"), new ExamplesGame().Saves.Directory);

    [TestMethod]
    public void GemGardenKeepsItsSaveFolder() =>
        Assert.AreEqual(SaveStore.DefaultDirectory("GemGarden"), new GemGarden.MainGame().Saves.Directory);
}

/// <summary>The save games of a "load game" screen, and the settings as one more slot of the same store.</summary>
[TestClass]
public sealed class GameSavesTests
{
    [TestMethod]
    public void TheSaveGamesAreListedNewestFirstWithoutTheOtherSlots()
    {
        var saves = Directory.CreateTempSubdirectory("examples-").FullName;
        var store = new SaveStore("Examples", saves);
        Assert.IsTrue(ProfileSaves.Save(store, new Profile()));
        Assert.IsTrue(GameSaves.SaveSettings(store, new GameSaves.Settings { Fullscreen = true }));
        foreach (var (slot, hour) in new[] { ("save-1", 9), ("save-2", 11), ("save-3", 10) })
        {
            Assert.IsTrue(store.Save(slot, new Profile { Gold = hour }, ProfileSaves.Schema));
            File.SetLastWriteTimeUtc(Path.Combine(saves, slot + ".json"), new DateTime(2026, 11, 19, hour, 0, 0, DateTimeKind.Utc));
        }

        var games = GameSaves.SaveGames(store);
        CollectionAssert.AreEqual(new[] { "save-2", "save-3", "save-1" }, games.Select(s => s.Name).ToArray());
        StringAssert.StartsWith(GameSaves.Describe(games[0]), "save-2   ");
        Assert.AreEqual("save-9", GameSaves.Describe(new MicroEngine.Platform.SlotInfo("save-9", 2, null)), "a medium that keeps no times");
        Directory.Delete(saves, true);
    }

    [TestMethod]
    public void TheSettingsDefaultUntilSavedAndComeBack()
    {
        var store = new SaveStore(new MemorySaveStorage());
        var settings = GameSaves.LoadSettings(store);
        Assert.AreEqual(1f, settings.MusicVolume);
        Assert.IsFalse(settings.Fullscreen);

        settings.MusicVolume = 0.25f;
        settings.Fullscreen = true;
        Assert.IsTrue(GameSaves.SaveSettings(store, settings));
        var again = GameSaves.LoadSettings(store);
        Assert.AreEqual(0.25f, again.MusicVolume);
        Assert.IsTrue(again.Fullscreen);
    }
}

[TestClass]
public sealed class PlatformerExampleTests
{
    private static void Hold(Game game, string action, int steps)
    {
        game.Input.SetForced(action, true);
        for (int i = 0; i < steps; i++) game.StepForTest();
        game.Input.SetForced(action, false);
        game.StepForTest();
    }

    [TestMethod]
    public void TheLevelPlacesItsFourCoinsAndKeepsThoseThePlayerDoesNotTouch()
    {
        var game = new ExamplesGame();
        game.InitializeForTest(new HeadlessPlatform());
        var scene = new PlatformerExample();
        game.Scenes.Push(scene);
        for (int i = 0; i < 60; i++) game.StepForTest();

        Assert.AreEqual(4, scene.CoinsLeft);
        Assert.AreEqual(0, scene.Collected);
    }

    [TestMethod]
    public void JumpsUpThroughAOneWayPlatformLandsOnItAndDropsBack()
    {
        var game = new ExamplesGame();
        game.InitializeForTest(new HeadlessPlatform());
        var scene = new PlatformerExample();
        game.Scenes.Push(scene);
        for (int i = 0; i < 60; i++) game.StepForTest();
        Assert.AreEqual(160, scene.Player.Bottom, "lands on the solid floor");

        Hold(game, "right", 30);                     // under the one-way ledge (x 64..112, top 112)
        Hold(game, "confirm", 2);
        for (int i = 0; i < 60; i++) game.StepForTest();
        Assert.AreEqual(112, scene.Player.Bottom, "jumped up through the ledge and stands on it");

        game.Input.SetForced("down", true);
        Hold(game, "confirm", 2);
        game.Input.SetForced("down", false);
        for (int i = 0; i < 60; i++) game.StepForTest();
        Assert.AreEqual(160, scene.Player.Bottom, "down + jump drops through it to the floor");
    }
}

[TestClass]
public sealed class DiagnosticsExampleTests
{
    [TestMethod]
    public void TheToggleTurnsOnMeasuringAndDrawingAndLeavingTheExampleTurnsThemOff()
    {
        var game = new ExamplesGame();
        game.InitializeForTest(new HeadlessPlatform());
        var scene = new DiagnosticsExample();
        game.Scenes.Push(scene);
        for (int i = 0; i < 60; i++) game.StepForTest();
        Assert.AreEqual(153, scene.PlayerPosition.Y, 1e-3f, "the player's box rests on the floor (top 160)");
        Assert.IsFalse(scene.Showing);
        Assert.AreEqual(0, game.DebugDraw.Count, "nothing is queued while the debug drawing is off");

        game.Input.SetForced("diagnostics", true);
        game.StepForTest();
        game.Input.SetForced("diagnostics", false);
        Assert.IsTrue(game.Diagnostics.Enabled && game.DebugDraw.Enabled);
        Assert.IsTrue(game.DebugDraw.Count > 0, "the physics view and the velocity line are queued");

        game.Scenes.Pop();
        game.StepForTest();
        Assert.IsFalse(game.Diagnostics.Enabled || game.DebugDraw.Enabled, "leaving the example turns both off");
    }
}

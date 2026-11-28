using System.Numerics;
using MicroEngine.Core;
using MicroEngine.Graphics;
using MicroEngine.Scenes;
using MicroEngine.Testing;
using MicroEngine.UI;

namespace MicroEngine.Tests.Interface;

/// <summary>
/// A label's lines: how far apart they are (<see cref="Label.LinePitch"/>), walked with <c>foreach</c> for free
/// (<see cref="TextLines"/>), read as spans (<see cref="TextReveal.VisibleLine"/>), and a label that reveals its text
/// without making a string or any other garbage, per frame and per revealed character.
/// </summary>
[TestClass]
public sealed class LabelLinesTests
{
    private const float Step = 1f / 60f;

    private sealed class LabelScene(Func<Widget> build, UiSpace space) : Scene
    {
        public override void Enter()
        {
            Widgets.Space = space;
            Widgets.Anchor = Anchor.TopLeft;
            Widgets.Content = build();
        }
        public override void Update(float dt) { }
        public override void Draw(IRenderer renderer) => renderer.Clear(Color.Black);
    }

    private sealed class LabelGame(Scene scene) : Game
    {
        public override GameSettings Settings { get; } = new("label-lines", 320, 180, 1);
        protected override void Load() => Scenes.Push(scene);
    }

    private static (Game Game, HeadlessPlatform Platform) Start(Func<Widget> build, UiSpace space = UiSpace.Canvas, bool rasterize = false)
    {
        var game = new LabelGame(new LabelScene(build, space));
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

    private static PixelImage Picture(Func<Widget> build)
    {
        var (game, platform) = Start(build, rasterize: true);
        Frame(game, platform);
        return ((IViewCapture)platform).CaptureScreen();
    }

    private static void AssertSamePicture(PixelImage expected, PixelImage actual, string because)
    {
        Assert.AreEqual((expected.Width, expected.Height), (actual.Width, actual.Height));
        int ink = 0;
        for (int y = 0; y < expected.Height; y++)
            for (int x = 0; x < expected.Width; x++)
            {
                if (expected[x, y] != actual[x, y]) Assert.Fail($"{because}: pixel ({x}, {y}) is {actual[x, y]}, expected {expected[x, y]}");
                if (expected[x, y] != Color.Black) ink++;
            }
        Assert.IsTrue(ink > 50, "the pictures show text");
    }

    // ---- the pitch

    [TestMethod]
    public void Without_a_pitch_lines_are_a_line_and_a_unit_apart()
    {
        Label label = null!;
        var (game, _) = Start(() => label = new Label("ONE\nTWO\nTHREE"));
        Assert.AreEqual(3 * game.Font.LineHeight + 2, label.Bounds.Height, "11 pixels from line to line with the built-in font");
    }

    [TestMethod]
    public void A_pitch_sets_the_distance_from_one_line_to_the_next()
    {
        // Trail Duel's text box: lines 13 pixels apart.
        Label label = null!;
        var (game, _) = Start(() => label = new Label("ONE\nTWO\nTHREE") { LinePitch = 13 });
        Assert.AreEqual(2 * 13 + game.Font.LineHeight, label.Bounds.Height, "two pitches and the last line");

        var pitched = Picture(() => new Label("ONE\nTWO\nTHREE") { LinePitch = 13 });
        var placed = Picture(() => new Layer()
            .Add(new Label("ONE"), Anchor.TopLeft)
            .Add(new Label("TWO"), Anchor.TopLeft, new Vector2(0, 13))
            .Add(new Label("THREE"), Anchor.TopLeft, new Vector2(0, 26)));
        AssertSamePicture(placed, pitched, "each line is where a label of its own 13 pixels further down would be");
    }

    [TestMethod]
    public void The_pitch_holds_for_wrapped_and_revealed_text()
    {
        const string Text = "THE GEMS ONLY GROW AT NIGHT, WHERE THE MOONLIGHT TOUCHES THE SOIL";
        Label wrapped = null!;
        var (game, platform) = Start(() => wrapped = new Label(Text) { Width = 120, Wrap = true, LinePitch = 13, Reveal = new TextReveal { CharactersPerSecond = 600 } });
        int lines = wrapped.Lines.Count;
        Assert.IsTrue(lines >= 3, "the text wraps");
        Assert.AreEqual((lines - 1) * 13 + game.Font.LineHeight, wrapped.Bounds.Height);
        for (int i = 0; i < 20; i++) Frame(game, platform);
        Assert.IsTrue(wrapped.Reveal!.Complete);
        Assert.AreEqual((lines - 1) * 13 + game.Font.LineHeight, wrapped.Bounds.Height, "revealing never moves the lines");

        var whole = Picture(() => new Label(Text) { Width = 120, Wrap = true, LinePitch = 13 });
        var (g2, p2) = Start(() => new Label(Text) { Width = 120, Wrap = true, LinePitch = 13, Reveal = new TextReveal { CharactersPerSecond = 600 } }, rasterize: true);
        for (int i = 0; i < 20; i++) Frame(g2, p2);
        AssertSamePicture(whole, ((IViewCapture)p2).CaptureScreen(), "a text revealed to its end is the text");
    }

    [TestMethod]
    public void On_the_canvas_the_pitch_is_whole_pixels_and_in_the_ui_view_it_is_as_given()
    {
        Label label = null!;
        var (game, _) = Start(() => label = new Label("ONE\nTWO\nTHREE") { LinePitch = 12.6f });
        Assert.AreEqual(2 * 13 + game.Font.LineHeight, label.Bounds.Height, "a canvas pixel cannot be split");

        (game, _) = Start(() => label = new Label("ONE\nTWO\nTHREE") { LinePitch = 12.5f }, UiSpace.UiView);
        Assert.AreEqual(2 * 12.5f + game.Font.LineHeight, label.Bounds.Height);
    }

    // ---- lines walked for free

    [TestMethod]
    public void The_lines_of_a_reveal_are_walked_with_foreach_without_garbage()
    {
        var reveal = new TextReveal { CharactersPerSecond = 60 };
        reveal.Start("FIRST LINE\nSECOND LINE\nTHIRD");
        for (int i = 0; i < 14; i++) reveal.Update(Step);
        var seen = new List<string>();
        foreach (string line in reveal.VisibleLines) seen.Add(line);
        CollectionAssert.AreEqual(new[] { "FIRST LINE", "SEC", "" }, seen);
        CollectionAssert.AreEqual(new[] { "FIRST LINE", "SECOND LINE", "THIRD" }, reveal.Lines.ToArray());

        int length = 0;
        AllocationAssert.None(() =>
        {
            foreach (string line in reveal.VisibleLines) length += line.Length;
            foreach (string line in reveal.Lines) length += line.Length;
        }, calls: 200, rounds: 4, because: "a box that draws its lines walks them every frame");
        Assert.IsTrue(length > 0);
    }

    [TestMethod]
    public void The_lines_of_a_reveal_are_read_as_spans_without_a_string_per_character()
    {
        const string Page = "FIRST LINE\nSECOND LINE\nTHIRD";
        var reveal = new TextReveal { CharactersPerSecond = 60 };
        reveal.Start(Page);
        Assert.AreEqual(3, reveal.Lines.Count);
        for (int update = 1; update <= 40; update++)
        {
            reveal.Update(Step);
            var strings = reveal.VisibleLines;
            for (int i = 0; i < strings.Count; i++)
                Assert.AreEqual(strings[i], reveal.VisibleLine(i).ToString(), $"update {update}, line {i}");
        }
        Assert.IsTrue(reveal.VisibleLine(7).IsEmpty, "a line the text does not have shows nothing");
        Assert.IsTrue(reveal.VisibleLine(-1).IsEmpty);

        int length = 0;
        AllocationAssert.None(() =>
        {
            if (reveal.Complete) reveal.Start(Page);
            reveal.Update(Step);
            for (int i = 0; i < 3; i++) length += reveal.VisibleLine(i).Length;
        }, warmup: 100, calls: 200, rounds: 4, because: "a character shows on every one of these updates");
        Assert.IsTrue(length > 0);
    }

    [TestMethod]
    public void A_labels_lines_are_walked_with_foreach_without_garbage()
    {
        Label label = null!;
        var (game, platform) = Start(() => label = new Label("ONE LINE\nAND ANOTHER") { VisibleCharacters = 12 });
        var seen = new List<string>();
        foreach (string line in label.VisibleLines) seen.Add(line);
        CollectionAssert.AreEqual(new[] { "ONE LINE", "AND" }, seen);
        Assert.AreEqual("AND", label.VisibleLine(1).ToString());
        Assert.AreEqual("ONE LINE", label.VisibleLine(0).ToString());
        Assert.IsTrue(label.VisibleLine(2).IsEmpty);

        int length = 0;
        AllocationAssert.None(() =>
        {
            foreach (string line in label.VisibleLines) length += line.Length;
            foreach (string line in label.Lines) length += line.Length;
            length += label.VisibleLine(1).Length;
        }, calls: 200, rounds: 4, because: "a scene that reads a label's lines does it every frame");
    }

    // ---- a label that reveals makes no garbage

    [TestMethod]
    [DataRow(UiSpace.Canvas, false, DisplayName = "on the canvas")]
    [DataRow(UiSpace.UiView, false, DisplayName = "in the UI view")]
    [DataRow(UiSpace.Canvas, true, DisplayName = "wrapped, with a pitch")]
    public void A_revealing_label_allocates_nothing_per_frame_or_per_revealed_character(UiSpace space, bool wrapped)
    {
        const string Page = "WELCOME! THE GEMS ONLY GROW AT NIGHT,\nAND ONLY WHERE THE MOONLIGHT TOUCHES\nTHE SOIL OF THE OLD GARDEN.";
        Label label = null!;
        var (game, platform) = Start(() => label = wrapped
            ? new Label(Page) { Width = 150, Wrap = true, LinePitch = 13, Reveal = new TextReveal { CharactersPerSecond = 60 } }
            : new Label(Page) { Reveal = new TextReveal { CharactersPerSecond = 60 } }, space);
        int revealed = 0, starts = 0;
        label.Reveal!.CharacterRevealed += _ => revealed++;
        long Measure(int frames)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < frames; i++)
            {
                if (label.Reveal.Complete) { label.Reveal.Start(Page); starts++; }
                Frame(game, platform);
            }
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }
        Measure(400);                                                // every code path has run, pools are full
        int shownBefore = revealed;
        // One round can pick up the collector's bookkeeping of other threads (AllocationAssert): the least is the label's.
        long least = long.MaxValue;
        for (int round = 0; round < 4; round++) least = Math.Min(least, Measure(120));
        Assert.IsTrue(revealed - shownBefore > 300, "a character showed on nearly every one of those frames");
        Assert.IsTrue(starts > 0, "and the page started over");
        Assert.AreEqual(0, least, "bytes allocated in 120 frames of a revealing label, updated and drawn");
    }
}

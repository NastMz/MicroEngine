using System.Numerics;
using MicroEngine.Core;
using MicroEngine.Graphics;
using MicroEngine.Scenes;
using BlendState = MicroEngine.Graphics.Devices.BlendState;
using SamplerDescription = MicroEngine.Graphics.Devices.SamplerDescription;

namespace MicroEngine.Desktop.Tests;

/// <summary>
/// The written rendering rules (docs/evaluations/arch-1/rendering-contract.md) as a conformance suite: every renderer
/// runs the same tests by subclassing this class and saying how it renders one frame. Each assertion names the property
/// it checks; it is exact unless the contract names a source of variation, which is written next to the tolerance.
/// The suite only uses <see cref="IRenderer"/>, <see cref="IGraphicsDevice"/> and <see cref="IPlatform"/>, so it can
/// move to a testing assembly that third-party backends reference.
/// </summary>
public abstract class RendererConformance
{
    /// <summary>The canvas every rule is drawn on (the game clears it to this colour first).</summary>
    protected static readonly Color Background = new(10, 20, 30);
    private static readonly Color Red = new(255, 0, 0);
    private static readonly Color Green = new(0, 255, 0);

    /// <summary>
    /// Sources of variation the contract allows on this backend (each one documented in the contract). A backend that
    /// declares none is held to the exact reference.
    /// </summary>
    [Flags]
    protected enum Variation
    {
        None = 0,
        /// <summary>Blending rounds results down instead of to nearest: ±1/255 per channel (8-bit quantization).</summary>
        Quantization = 1,
        /// <summary>Circles, lines and triangles are rasterized by a different algorithm (the software renderer).</summary>
        ShapeCoverage = 2,
    }

    /// <summary>The sources of variation this backend uses; the default is none.</summary>
    protected virtual Variation Allowed => Variation.None;

    /// <summary>The graphics device the game asks its platform for (<see cref="GraphicsSettings.Device"/>); null is the platform's default.</summary>
    protected virtual string? GraphicsDevice => null;

    /// <summary>Whether this backend's graphics device runs shaders, so a material draws through its shader instead of its fallback; null does not check.</summary>
    protected virtual bool? RunsShaders => null;

    /// <summary>
    /// Opens the backend for <paramref name="game"/> (hidden window, no display wait, mute, captures at scale 1), or returns
    /// null after marking the test skipped when it cannot open here.
    /// </summary>
    protected abstract IPlatform? Open(Game game, PlatformRequest request);

    /// <summary>Draws one frame with <paramref name="draw"/> on a <paramref name="width"/> × <paramref name="height"/> canvas and returns its capture.</summary>
    protected PixelImage Render(int width, int height, Action<IRenderer, IGraphicsDevice> draw)
    {
        var game = new RuleGame(width, height, draw, GraphicsDevice);
        var request = new PlatformRequest(game.Settings) { Hidden = true, WaitForDisplay = false, Mute = true, CaptureScale = 1 };
        var platform = Open(game, request) ?? throw new AssertInconclusiveException("the backend cannot open here");
        string dir = Path.Combine(Path.GetTempPath(), "microengine-conformance-" + Guid.NewGuid().ToString("N"));
        try
        {
            using (platform)
            {
                var result = GameRunner.Run(game, platform, new RunOptions { TimeMode = MicroEngine.Kernel.TimeMode.Deterministic, Script = new InputScript().Capture(1, "rule.png").QuitAfter(2), CaptureDirectory = dir });
                Assert.IsNull(result.Error, result.Error?.ToString());
            }
            return PixelImage.Load(Path.Combine(dir, "rule.png"));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true); }
    }

    private sealed class RuleGame(int width, int height, Action<IRenderer, IGraphicsDevice> draw, string? device) : Game
    {
        public override GameSettings Settings { get; } = new("conformance", width, height, 1)
        {
            Background = Background,
            Graphics = device is null ? new GraphicsSettings() : new GraphicsSettings { Device = device },
        };
        protected override void Load() => Scenes.Push(new RuleScene(this, draw));
    }

    private sealed class RuleScene(Game game, Action<IRenderer, IGraphicsDevice> draw) : Scene
    {
        public override void Update(float dt) { }
        public override void Draw(IRenderer r) => draw(r, game.Graphics);
    }

    private static string Rgb(Color c) => $"{c.R},{c.G},{c.B}";

    /// <summary>Position/coverage, exact: the set of pixels that are not the background.</summary>
    private static List<(int X, int Y)> Lit(PixelImage frame, int x0 = 0, int y0 = 0, int x1 = int.MaxValue, int y1 = int.MaxValue)
    {
        var lit = new List<(int, int)>();
        for (int y = Math.Max(0, y0); y < Math.Min(frame.Height, y1); y++)
            for (int x = Math.Max(0, x0); x < Math.Min(frame.Width, x1); x++)
                if (frame[x, y].R != Background.R || frame[x, y].G != Background.G || frame[x, y].B != Background.B) lit.Add((x, y));
        return lit;
    }

    private static string Describe(IEnumerable<(int X, int Y)> pixels) => string.Join(" ", pixels.Select(p => $"({p.X},{p.Y})"));

    /// <summary>Colour, exact or within the 8-bit quantization allowance when the backend declares it.</summary>
    private void AssertColour(PixelImage frame, int x, int y, Color expected, string what)
    {
        var c = frame[x, y];
        int tolerance = Allowed.HasFlag(Variation.Quantization) ? 1 : 0; // ±1/255: rounding down instead of to nearest
        bool ok = Math.Abs(c.R - expected.R) <= tolerance && Math.Abs(c.G - expected.G) <= tolerance && Math.Abs(c.B - expected.B) <= tolerance;
        Assert.IsTrue(ok, $"{what}: pixel ({x},{y}) is {Rgb(c)}, expected {Rgb(expected)} (±{tolerance})");
    }

    // ---- Clear -------------------------------------------------------------------------------------------------------

    [TestMethod]
    public void ClearFillsTheWholeCanvasWhateverTheClipAndBlendMode()
    {
        var frame = Render(16, 16, (r, _) =>
        {
            r.SetClip(new RectF(0, 0, 8, 8));
            r.SetBlendMode(BlendMode.Additive);
            r.Clear(Red);
            r.SetBlendMode(BlendMode.Alpha);
            r.SetClip(null);
        });
        var notRed = new List<(int, int)>();
        for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) if (frame[x, y] != new Color(255, 0, 0)) notRed.Add((x, y));
        Assert.IsEmpty(notRed, $"Clear must replace every pixel: {notRed.Count} are not red, first {Describe(notRed.Take(6))}");
    }

    [TestMethod]
    public void ClearReplacesWhatWasDrawnBeforeItAndTheClipStillAppliesAfterIt()
    {
        var frame = Render(16, 16, (r, _) =>
        {
            r.FillRect(new RectF(0, 0, 16, 16), Green);
            r.SetClip(new RectF(4, 4, 2, 2));
            r.Clear(Red);
            r.FillRect(new RectF(0, 0, 16, 16), Green);
            r.SetClip(null);
        });
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                var expected = x is 4 or 5 && y is 4 or 5 ? new Color(0, 255, 0) : new Color(255, 0, 0);
                Assert.AreEqual(expected, frame[x, y], $"pixel ({x},{y})");
            }
    }

    // ---- Rasterization of axis-aligned rectangles and sprites --------------------------------------------------------

    [TestMethod]
    public void RectanglesCoverExactlyThePixelsWhoseCentresTheyContainTopLeftEdgesIncluded()
    {
        var frame = Render(32, 16, (r, _) =>
        {
            r.FillRect(new RectF(1, 1, 2, 2), Color.White);           // whole pixels: (1,1)..(2,2)
            r.FillRect(new RectF(6.5f, 2.5f, 1, 1), Color.White);     // centre (6.5,2.5) on the top-left corner: (6,2) only
            r.FillRect(new RectF(10.25f, 6.25f, 2, 1), Color.White);  // centres 10.5, 11.5 and 6.5 inside: (10,6), (11,6)
            r.FillRect(new RectF(16.6f, 2.1f, 0.3f, 0.3f), Color.White); // contains no centre: nothing
            r.FillRect(new RectF(20, 9.5f, 3, 2), Color.White);       // rows 9 and 10: centre 9.5 on the top edge is in, 11.5 on the bottom edge is out
        });
        (int, int)[] expected = [(1, 1), (2, 1), (1, 2), (2, 2), (6, 2), (10, 6), (11, 6), (20, 9), (21, 9), (22, 9), (20, 10), (21, 10), (22, 10)];
        var lit = Lit(frame);
        CollectionAssert.AreEquivalent(expected, lit, $"lit pixels: {Describe(lit)}");
    }

    [TestMethod]
    public void SpritesCoverExactlyThePixelsWhoseCentresTheyContainAndSampleTheTexelUnderEachCentre()
    {
        Texture? dot = null, pair = null;
        var frame = Render(32, 16, (r, g) =>
        {
            dot ??= g.CreateTexture(new PixelImage(1, 1).Clear(Color.White), TextureFilter.Nearest);
            if (pair is null)
            {
                var image = new PixelImage(2, 1);
                image[0, 0] = Red;
                image[1, 0] = Green;
                pair = g.CreateTexture(image, TextureFilter.Nearest);
            }
            r.Draw(dot, dot.Bounds, new Vector2(6.5f, 2.5f), Color.White);         // (6,2) only, as the rectangle
            r.DrawStretched(dot, dot.Bounds, new RectF(10.25f, 6.25f, 2, 1), Color.White); // (10,6), (11,6)
            r.Draw(pair, pair.Bounds, new Vector2(20.5f, 10), Color.White, new DrawOptions(Scale: new Vector2(2, 1))); // 20..23
        });
        var lit = Lit(frame);
        (int, int)[] expected = [(6, 2), (10, 6), (11, 6), (20, 10), (21, 10), (22, 10), (23, 10)];
        CollectionAssert.AreEquivalent(expected, lit, $"lit pixels: {Describe(lit)}");
        // Nearest sampling at the centres 20.5 and 21.5 (texel 0, from 20.5 to 22.5) and 22.5, 23.5 (texel 1).
        Assert.AreEqual(new Color(255, 0, 0), frame[20, 10]);
        Assert.AreEqual(new Color(255, 0, 0), frame[21, 10]);
        Assert.AreEqual(new Color(0, 255, 0), frame[22, 10]);
        Assert.AreEqual(new Color(0, 255, 0), frame[23, 10]);
    }

    [TestMethod]
    public void IntegerAlignedSpritesCopyTexelsExactlyWithFlipsAndWholeScales()
    {
        var texel = Texel();
        Texture? texture = null;
        var frame = Render(32, 16, (r, g) =>
        {
            texture ??= g.CreateTexture(texel, TextureFilter.Nearest);
            r.Draw(texture, texture.Bounds, new Vector2(1, 1), Color.White);
            r.Draw(texture, texture.Bounds, new Vector2(6, 1), Color.White, new DrawOptions(FlipX: true));
            r.Draw(texture, texture.Bounds, new Vector2(11, 1), Color.White, new DrawOptions(FlipY: true));
            r.Draw(texture, texture.Bounds, new Vector2(16, 1), Color.White, new DrawOptions(Scale: new Vector2(2)));
        });
        for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
            {
                Assert.AreEqual(texel[x, y], frame[1 + x, 1 + y], $"plain texel ({x},{y})");
                Assert.AreEqual(texel[3 - x, y], frame[6 + x, 1 + y], $"flipped X texel ({x},{y})");
                Assert.AreEqual(texel[x, 3 - y], frame[11 + x, 1 + y], $"flipped Y texel ({x},{y})");
                for (int dy = 0; dy < 2; dy++) for (int dx = 0; dx < 2; dx++)
                    Assert.AreEqual(texel[x, y], frame[16 + 2 * x + dx, 1 + 2 * y + dy], $"scaled texel ({x},{y})");
            }
    }

    /// <summary>4 × 4 texture whose every texel differs: (x·60, y·60, 200).</summary>
    private static PixelImage Texel()
    {
        var image = new PixelImage(4, 4);
        for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++) image[x, y] = new Color((byte)(x * 60), (byte)(y * 60), 200);
        return image;
    }

    // ---- Resources ---------------------------------------------------------------------------------------------------

    [TestMethod]
    public void DrawingADisposedTextureThrowsObjectDisposedExceptionAndDrawsNothing()
    {
        var errors = new List<Exception>();
        var frame = Render(8, 8, (r, g) =>
        {
            var texture = g.CreateTexture(new PixelImage(2, 2).Clear(Color.White));
            texture.Dispose();
            try { r.Draw(texture, texture.Bounds, new Vector2(1, 1), Color.White); } catch (Exception e) { errors.Add(e); }
            try { r.DrawStretched(texture, texture.Bounds, new RectF(4, 4, 2, 2), Color.White); } catch (Exception e) { errors.Add(e); }
        });
        Assert.IsNotEmpty(errors, "drawing a disposed texture must throw");
        foreach (var e in errors) Assert.IsInstanceOfType<ObjectDisposedException>(e, e.ToString());
        Assert.AreEqual(0, errors.Count % 2, "both Draw and DrawStretched must throw on every frame");
        Assert.IsEmpty(Lit(frame), "nothing may be drawn");
    }

    [TestMethod]
    public void DrawingATextureOfAnotherDeviceThrowsArgumentExceptionAndDrawsNothing()
    {
        var other = new HeadlessGraphicsDevice();
        var errors = new List<Exception>();
        var frame = Render(8, 8, (r, _) =>
        {
            var texture = other.CreateTexture(new PixelImage(2, 2).Clear(Color.White));
            try { r.Draw(texture, texture.Bounds, new Vector2(1, 1), Color.White); } catch (Exception e) { errors.Add(e); }
            try { r.DrawStretched(texture, texture.Bounds, new RectF(4, 4, 2, 2), Color.White); } catch (Exception e) { errors.Add(e); }
        });
        Assert.IsNotEmpty(errors, "drawing another device's texture must throw");
        foreach (var e in errors)
        {
            Assert.IsInstanceOfType<ArgumentException>(e, e.ToString());
            StringAssert.Contains(e.Message, "another graphics device");
        }
        Assert.IsEmpty(Lit(frame), "nothing may be drawn");
    }

    // ---- Canvas alpha and captures -----------------------------------------------------------------------------------

    [TestMethod]
    public void CapturesAreOpaqueWhateverWasDrawn()
    {
        var frame = Render(16, 8, (r, _) =>
        {
            r.Clear(new Color(200, 100, 50, 128));
            r.FillRect(new RectF(0, 0, 8, 8), new Color(0, 0, 255, 128));
            r.SetBlendMode(BlendMode.Additive);
            r.FillRect(new RectF(8, 0, 8, 8), new Color(0, 255, 0, 64));
            r.SetBlendMode(BlendMode.Alpha);
        });
        var translucent = new List<(int, int)>();
        for (int y = 0; y < 8; y++) for (int x = 0; x < 16; x++) if (frame[x, y].A != 255) translucent.Add((x, y));
        Assert.IsEmpty(translucent, $"captures must be opaque: {translucent.Count} pixels are not, first {Describe(translucent.Take(4))} alpha {frame[0, 0].A}");
        // The canvas is premultiplied: a translucent Clear stores its colour times its alpha, which is what the window shows
        // (the canvas over black) and what the capture records.
        AssertColour(frame, 15, 7, BlendReference.Additive(new Color(100, 50, 25), new Color(0, 255, 0, 64)), "additive over the translucent clear");
    }

    // ---- Blending ----------------------------------------------------------------------------------------------------

    [TestMethod]
    public void BlendModesFollowTheWrittenEquations()
    {
        Color grey = new(128, 128, 128);
        Color alpha = new(255, 0, 0, 128), add = new(100, 0, 0, 128), mul = new(255, 0, 0, 128), tint = new(255, 255, 255, 128);
        Texture? white = null;
        var frame = Render(40, 8, (r, g) =>
        {
            white ??= g.CreateTexture(new PixelImage(4, 4).Clear(new Color(0, 200, 100)));
            r.FillRect(new RectF(0, 0, 40, 8), grey);
            r.FillRect(new RectF(0, 0, 8, 8), alpha);
            r.SetBlendMode(BlendMode.Additive);
            r.FillRect(new RectF(8, 0, 8, 8), add);
            r.SetBlendMode(BlendMode.Multiply);
            r.FillRect(new RectF(16, 0, 8, 8), mul);
            r.SetBlendMode(BlendMode.Alpha);
            r.Draw(white, white.Bounds, new Vector2(24, 2), tint);
        });
        // Colour, exact up to the rounding of 8-bit results (see AssertColour).
        AssertColour(frame, 4, 4, BlendReference.Alpha(grey, alpha), "alpha");
        AssertColour(frame, 12, 4, BlendReference.Additive(grey, add), "additive");
        AssertColour(frame, 20, 4, BlendReference.Multiply(grey, mul), "multiply");
        AssertColour(frame, 25, 3, BlendReference.Alpha(grey, new Color(0, 200, 100, 128)), "tinted sprite");
    }

    /// <summary>
    /// Shapes drawn as triangles (circles, triangles, rotated sprites) blend as rectangles do: issue #247, where SDL's
    /// software renderer wrote such triangles without blending under premultiplied alpha and additive.
    /// </summary>
    [TestMethod]
    public void TriangleShapesBlendUnderAlphaAndAdditive()
    {
        Color grey = new(128, 128, 128);
        Color alpha = new(255, 0, 0, 128), add = new(100, 0, 0, 128), half = new(0, 200, 100, 128);
        Texture? sprite = null, clear = null;
        var frame = Render(64, 16, (r, g) =>
        {
            sprite ??= g.CreateTexture(new PixelImage(4, 4).Clear(half));
            clear ??= g.CreateTexture(new PixelImage(4, 4).Clear(new Color(0, 0, 0, 0)));
            r.FillRect(new RectF(0, 0, 64, 16), grey);
            r.FillCircle(new Vector2(8, 8), 7, alpha);
            r.SetBlendMode(BlendMode.Additive);
            r.FillTriangle(new Vector2(17, 1), new Vector2(31, 1), new Vector2(17, 15), add);
            r.SetBlendMode(BlendMode.Alpha);
            r.Draw(sprite, sprite.Bounds, new Vector2(38, 4), Color.White, new DrawOptions(Rotation: MathF.PI / 4, Scale: new Vector2(2)));
            r.Draw(clear, clear.Bounds, new Vector2(54, 4), Color.White, new DrawOptions(Rotation: MathF.PI / 4, Scale: new Vector2(2)));
        });
        AssertColour(frame, 8, 8, BlendReference.Alpha(grey, alpha), "premultiplied alpha circle");
        AssertColour(frame, 20, 4, BlendReference.Additive(grey, add), "additive triangle");
        // Rotated sprites: every pixel they cover is the blend (no opaque texels), and transparent texels leave the canvas.
        int tolerance = Allowed.HasFlag(Variation.Quantization) ? 1 : 0;
        Color blended = BlendReference.Alpha(grey, half);
        bool Near(Color c, Color e) => Math.Abs(c.R - e.R) <= tolerance && Math.Abs(c.G - e.G) <= tolerance && Math.Abs(c.B - e.B) <= tolerance;
        int covered = 0;
        for (int y = 0; y < 16; y++)
            for (int x = 34; x < 50; x++)
            {
                var c = frame[x, y];
                if (Near(c, grey)) continue;
                Assert.IsTrue(Near(c, blended), $"rotated half-transparent sprite: pixel ({x},{y}) is {Rgb(c)}, expected {Rgb(blended)} or the canvas");
                covered++;
            }
        Assert.IsGreaterThan(0, covered, "the rotated sprite covers no pixel");
        for (int y = 0; y < 16; y++)
            for (int x = 50; x < 64; x++)
                Assert.IsTrue(Near(frame[x, y], grey), $"rotated transparent sprite: pixel ({x},{y}) is {Rgb(frame[x, y])}, expected the canvas {Rgb(grey)}");
    }

    // ---- Clip and camera ---------------------------------------------------------------------------------------------

    [TestMethod]
    public void TheClipIsInScreenPixelsTruncatedAndIgnoresTheCamera()
    {
        var frame = Render(32, 16, (r, _) =>
        {
            r.PushCamera(new Camera2D(32, 16) { Position = new Vector2(10, 0) });
            r.SetClip(new RectF(2.9f, 3.9f, 2.9f, 1.9f)); // whole pixels: x 2..3, y 3
            r.FillRect(new RectF(0, 0, 32, 16), Color.White);
            r.SetClip(null);
            r.PopCamera();
        });
        var lit = Lit(frame);
        CollectionAssert.AreEquivalent(new[] { (2, 3), (3, 3) }, lit, $"lit pixels: {Describe(lit)}");
    }

    [TestMethod]
    public void TheCameraMovesDrawsByItsRenderOffset()
    {
        var camera = new Camera2D(32, 16) { Position = new Vector2(-5, -3) };
        var frame = Render(32, 16, (r, _) =>
        {
            r.PushCamera(camera);
            r.FillRect(new RectF(1, 1, 2, 1), Color.White);
            r.PopCamera();
            r.FillRect(new RectF(20, 10, 1, 1), Color.White);
        });
        var offset = camera.RenderOffset;
        var lit = Lit(frame);
        (int, int)[] expected = [((int)(1 + offset.X), (int)(1 + offset.Y)), ((int)(2 + offset.X), (int)(1 + offset.Y)), (20, 10)];
        CollectionAssert.AreEquivalent(expected, lit, $"offset {offset}, lit pixels: {Describe(lit)}");
    }

    // ---- Shapes: coverage within declared bounds ---------------------------------------------------------------------

    [TestMethod]
    public void CirclesCoverTheirDiscWithinTheDeclaredCoverageBand()
    {
        const float radius = 5;
        var frame = Render(32, 32, (r, _) => r.FillCircle(new Vector2(16, 16), radius, Color.White));
        var lit = Lit(frame);
        // Geometry, exact: the centre is covered and nothing lies beyond the radius plus the edge pixel.
        Assert.IsTrue(lit.Contains((15, 15)) && lit.Contains((16, 16)), "the centre must be covered");
        var outside = lit.Where(p => Vector2.Distance(new Vector2(p.X + 0.5f, p.Y + 0.5f), new Vector2(16, 16)) > radius + 1).ToList();
        Assert.IsEmpty(outside, $"pixels beyond the radius: {Describe(outside)}");
        // Coverage: the disc's area within ±15 % for the polygon approximation of GPU backends; the software renderer
        // (source of variation: its own rasterizer, measured up to +30 %) gets [0.85, 1.35].
        double area = Math.PI * radius * radius;
        (double low, double high) = Allowed.HasFlag(Variation.ShapeCoverage) ? (0.85, 1.35) : (0.85, 1.15);
        Assert.IsTrue(lit.Count >= area * low && lit.Count <= area * high, $"{lit.Count} pixels lit for a disc of {area:0.#} (band {low}..{high})");
    }

    [TestMethod]
    public void LinesCoverTheirQuadWithinTheDeclaredCoverageBand()
    {
        var from = new Vector2(4, 4);
        var to = new Vector2(28, 12);
        var frame = Render(32, 16, (r, _) => r.DrawLine(from, to, 2, Color.White));
        var lit = Lit(frame);
        // Geometry: both ends and the middle are covered, exactly; with the software renderer's own line algorithm (its
        // declared source of variation) within one pixel. Nothing lies farther than the half thickness plus one edge
        // pixel from the segment.
        int near = Allowed.HasFlag(Variation.ShapeCoverage) ? 1 : 0;
        foreach (var (px, py) in new[] { (5, 4), (16, 8), (27, 11) })
            Assert.IsTrue(lit.Any(q => Math.Abs(q.X - px) <= near && Math.Abs(q.Y - py) <= near), $"({px},{py}) must be covered (±{near}): {Describe(lit)}");
        var far = lit.Where(p => DistanceToSegment(new Vector2(p.X + 0.5f, p.Y + 0.5f), from, to) > 1 + 1).ToList();
        Assert.IsEmpty(far, $"pixels away from the line: {Describe(far)}");
        // Coverage: length × thickness within ±25 % (edge pixels of a slanted quad). The software renderer's own line
        // algorithm (its declared source of variation; measured 0.63× for this 2-px line, 2× for a 1-px diagonal) gets [0.5, 2].
        double area = Vector2.Distance(from, to) * 2;
        (double low, double high) = Allowed.HasFlag(Variation.ShapeCoverage) ? (0.5, 2.0) : (0.75, 1.25);
        Assert.IsTrue(lit.Count >= area * low && lit.Count <= area * high, $"{lit.Count} pixels lit for a line of {area:0.#} (band {low}..{high})");
    }

    [TestMethod]
    public void TrianglesCoverTheirInteriorWithEitherWinding()
    {
        var frame = Render(32, 16, (r, _) =>
        {
            r.FillTriangle(new Vector2(1, 1), new Vector2(11, 1), new Vector2(1, 11), Color.White);
            r.FillTriangle(new Vector2(16, 1), new Vector2(16, 11), new Vector2(26, 1), Color.White);
        });
        foreach (var (x0, label) in new[] { (1, "clockwise"), (16, "counter-clockwise") })
        {
            var lit = Lit(frame, x0 - 1, 0, x0 + 12, 16);
            Assert.IsTrue(lit.Contains((x0 + 2, 3)), $"{label}: an interior pixel must be covered");
            Assert.IsFalse(lit.Contains((x0 + 8, 8)), $"{label}: a pixel past the hypotenuse must not be covered");
            // Coverage: the triangle's 50 px² within ±1 edge pixel per pixel of perimeter (≈34 px), here ±20 %.
            Assert.IsTrue(lit.Count is >= 40 and <= 60, $"{label}: {lit.Count} pixels lit for a 50 px² triangle");
        }
    }

    private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        var ab = b - a;
        float t = Math.Clamp(Vector2.Dot(p - a, ab) / ab.LengthSquared(), 0, 1);
        return Vector2.Distance(p, a + ab * t);
    }

    // ---- Sampling ----------------------------------------------------------------------------------------------------

    [TestMethod]
    public void LinearSamplingBlendsNeighboursMonotonicallyWithinTheKernelAndNearestKeepsHardEdges()
    {
        Texture? nearest = null, linear = null;
        var frame = Render(64, 16, (r, g) =>
        {
            if (nearest is null)
            {
                var pair = new PixelImage(2, 1);
                pair[0, 0] = Color.Black;
                pair[1, 0] = Color.White;
                nearest = g.CreateTexture(pair, TextureFilter.Nearest);
                linear = g.CreateTexture(pair, TextureFilter.Linear);
            }
            var stretch = new DrawOptions(Scale: new Vector2(16, 8));
            r.Draw(nearest, nearest.Bounds, new Vector2(0, 0), Color.White, stretch);
            r.Draw(linear!, linear!.Bounds, new Vector2(0, 8), Color.White, stretch);
        });
        // Filtering, exact for nearest: the edge falls between pixels 15 and 16.
        for (int x = 0; x < 32; x++) Assert.AreEqual(x < 16 ? 0 : 255, frame[x, 4].R, $"nearest pixel {x}");
        // Filtering, bounded by the bilinear kernel: flat outside the middle texel span, a non-decreasing ramp across it,
        // and each value within ±2/255 of the kernel (source of variation: interpolation precision of the sampler).
        for (int x = 0; x < 32; x++)
        {
            double u = (x + 0.5) / 16 - 0.5; // texel space, centres at 0 and 1
            int expected = (int)Math.Round(Math.Clamp(u, 0, 1) * 255);
            Assert.IsTrue(Math.Abs(frame[x, 12].R - expected) <= 2, $"linear pixel {x} is {frame[x, 12].R}, kernel {expected}");
            if (x > 0) Assert.IsTrue(frame[x, 12].R >= frame[x - 1, 12].R, $"linear ramp must not decrease at {x}");
        }
    }

    // ---- Render targets ----------------------------------------------------------------------------------------------

    [TestMethod]
    public void ARenderTargetIsDrawnIntoAndThenDrawnLikeAnyTexture()
    {
        RenderTarget2D? target = null;
        (int Width, int Height) inside = default, after = default;
        var frame = Render(24, 16, (r, g) =>
        {
            target ??= g.CreateRenderTarget(8, 6);
            r.PushTarget(target);
            inside = (r.Width, r.Height);
            r.Clear(Green);
            r.FillRect(new RectF(0, 0, 4, 6), Red);
            r.PopTarget();
            after = (r.Width, r.Height);
            r.Draw(target.Texture, target.Bounds, new Vector2(4, 4), Color.White);
            r.Draw(new Sprite(target.Texture, new RectF(0, 0, 4, 6), Vector2.Zero), new Vector2(16, 4));   // a target is a sprite source too
        });
        Assert.AreEqual((8, 6), inside, "inside a target the renderer has the target's size");
        Assert.AreEqual((24, 16), after);
        AssertColour(frame, 4, 4, Red, "the target's left half");
        AssertColour(frame, 7, 9, Red, "the target's left half, last row");
        AssertColour(frame, 8, 4, Green, "the target's right half");
        AssertColour(frame, 11, 9, Green, "the target's last pixel");
        AssertColour(frame, 3, 4, Background, "left of the target");
        AssertColour(frame, 12, 4, Background, "right of the target");
        AssertColour(frame, 4, 10, Background, "under the target");
        AssertColour(frame, 16, 4, Red, "the sprite cut from the target");
        AssertColour(frame, 20, 4, Background, "right of the sprite");
    }

    [TestMethod]
    public void ATargetStartsLikeAFrameAndPoppingItRestoresTheCanvasItsCameraClipAndBlending()
    {
        RenderTarget2D? target = null;
        Color grey = new(100, 100, 100), add = new(50, 0, 0);
        var frame = Render(24, 16, (r, g) =>
        {
            target ??= g.CreateRenderTarget(8, 8);
            r.FillRect(new RectF(0, 0, 24, 16), grey);
            r.PushCamera(new Camera2D(24, 16) { Position = new Vector2(-12, 0) });   // draws move 12 pixels right
            r.SetClip(new RectF(12, 0, 4, 16));
            r.SetBlendMode(BlendMode.Additive);
            r.PushTarget(target);
            r.Clear(Color.Black);
            r.FillRect(new RectF(0, 0, 8, 8), Green);   // no camera, no clip, alpha blending: the whole target, green
            r.PopTarget();
            r.FillRect(new RectF(0, 0, 8, 8), add);     // camera, clip and additive blending are back
            r.SetBlendMode(BlendMode.Alpha);
            r.SetClip(null);
            r.PopCamera();
            r.Draw(target.Texture, target.Bounds, new Vector2(0, 8), Color.White);
        });
        var offset = new Camera2D(24, 16) { Position = new Vector2(-12, 0) }.RenderOffset;
        Assert.AreEqual(12, (int)offset.X);
        AssertColour(frame, 12, 2, BlendReference.Additive(grey, add with { A = 255 }), "after the pop: moved by the camera, additive");
        AssertColour(frame, 15, 2, BlendReference.Additive(grey, add with { A = 255 }), "inside the clip");
        AssertColour(frame, 16, 2, grey, "outside the clip");
        AssertColour(frame, 2, 2, grey, "where the rectangle would be without the camera");
        AssertColour(frame, 0, 8, Green, "the target's first pixel was drawn without the canvas's camera or clip");
        AssertColour(frame, 7, 15, Green, "the target's last pixel");
    }

    [TestMethod]
    public void ATargetCannotBeDrawnIntoItselfAndPopsNeedTheirPush()
    {
        RenderTarget2D? target = null;
        var errors = new List<string>();
        Render(8, 8, (r, g) =>
        {
            if (target is not null) return;
            target = g.CreateRenderTarget(4, 4);
            void Refused<T>(string what, Action act) where T : Exception
            {
                try { act(); errors.Add($"{what}: no exception"); }
                catch (T) { }
                catch (Exception e) { errors.Add($"{what}: {e.GetType().Name}"); }
            }
            Refused<InvalidOperationException>("PopTarget without PushTarget", r.PopTarget);
            Refused<InvalidOperationException>("PopState without PushState", r.PopState);
            r.PushTarget(target);
            Refused<InvalidOperationException>("a target drawn into itself", () => r.Draw(target.Texture, target.Bounds, Vector2.Zero, Color.White));
            Refused<InvalidOperationException>("a target pushed while it is the target", () => r.PushTarget(target));
            r.PushState(new DrawState(Blend: BlendState.Additive));
            Refused<InvalidOperationException>("PopTarget with a state pushed inside it", r.PopTarget);
            r.PopState();
            r.PopTarget();
            Refused<InvalidOperationException>("updating a target's pixels", () => target.Texture.Update(0, 0, 1, 1, [Color.White]));
            var gone = g.CreateRenderTarget(4, 4);
            gone.Dispose();
            Refused<ObjectDisposedException>("a disposed target", () => r.PushTarget(gone));
            Assert.IsTrue(gone.Texture.IsDisposed, "a target and its texture are one resource");
        });
        Assert.IsEmpty(errors, string.Join("; ", errors));
    }

    // ---- State -------------------------------------------------------------------------------------------------------

    [TestMethod]
    public void AStateSetsTheBlendStateAndTheSamplerUntilItIsPopped()
    {
        Color grey = new(128, 128, 128), half = new(255, 0, 0, 128);
        Texture? pair = null;
        var frame = Render(64, 16, (r, g) =>
        {
            if (pair is null)
            {
                var image = new PixelImage(2, 1);
                image[0, 0] = Color.Black;
                image[1, 0] = Color.White;
                pair = g.CreateTexture(image, TextureFilter.Nearest);
            }
            r.FillRect(new RectF(0, 0, 16, 8), grey);
            r.PushState(DrawState.Opaque);
            r.FillRect(new RectF(0, 0, 4, 8), half);    // replaces the canvas with the premultiplied colour
            r.PushState(new DrawState(Blend: BlendState.Additive));
            r.FillRect(new RectF(4, 0, 4, 8), half);    // states nest
            r.PopState();
            r.FillRect(new RectF(8, 0, 4, 8), half);    // opaque again
            r.PopState();
            r.FillRect(new RectF(12, 0, 4, 8), half);   // and the frame's alpha blending
            var stretch = new DrawOptions(Scale: new Vector2(16, 8));
            r.PushState(new DrawState(Sampler: SamplerDescription.LinearClamp));
            r.Draw(pair, pair.Bounds, new Vector2(32, 8), Color.White, stretch);   // a nearest texture, sampled linearly
            r.PopState();
            r.PushState(default(DrawState).Filtered(TextureFilter.Linear));
            r.Draw(pair, pair.Bounds, new Vector2(32, 0), Color.White, stretch);   // the same, said with a filter
            r.PopState();
            r.Draw(pair, pair.Bounds, new Vector2(0, 8), Color.White, stretch);
        });
        AssertColour(frame, 2, 4, new Color(128, 0, 0), "opaque: the premultiplied colour replaces the canvas");
        AssertColour(frame, 6, 4, BlendReference.Additive(grey, half), "the nested additive state");
        AssertColour(frame, 10, 4, new Color(128, 0, 0), "the outer state after the pop");
        AssertColour(frame, 14, 4, BlendReference.Alpha(grey, half), "alpha after the last pop");
        Assert.IsTrue(frame[47, 12].R is > 100 and < 156, $"the state's sampler blends the two texels: {frame[47, 12].R}");
        Assert.AreEqual(frame[47, 12], frame[47, 4], "a filter names the same sampler");
        Assert.AreEqual(0, frame[15, 12].R, "without the state the texture keeps its own nearest filter");
        Assert.AreEqual(255, frame[16, 12].R);
    }

    // ---- Materials ---------------------------------------------------------------------------------------------------

    [TestMethod]
    public void AMaterialDrawsThroughItsShaderWhereTheDeviceRunsShadersAndWithItsFallbackElsewhere()
    {
        Material2D? gray = null, hidden = null;
        Texture? red = null;
        var frame = Render(32, 8, (r, g) =>
        {
            if (gray is null)
            {
                var compiled = MicroEngine.Conformance.Graphics.ShaderFiles.Compiled("grayscale.frag");
                gray = g.CreateMaterial(compiled, new MaterialFallback(Tint: new Color(128, 255, 255)));
                hidden = g.CreateMaterial(compiled, MaterialFallback.Hide);
                red = g.CreateTexture(new PixelImage(4, 4).Clear(Red));
            }
            gray.Set("Amount", 1f);
            r.PushState(new DrawState(Material: gray));
            r.Draw(red!, red!.Bounds, new Vector2(2, 2), Color.White);
            r.FillRect(new RectF(8, 2, 4, 4), Red);   // shapes go through the material too
            gray.Set("Amount", 0f);                   // the draws already made keep the value they were made with
            r.Draw(red, red.Bounds, new Vector2(26, 2), Color.White);
            r.PopState();
            r.Draw(red, red.Bounds, new Vector2(14, 2), Color.White);   // after the pop: the usual drawing
            hidden!.Set("Amount", 1f);
            r.PushState(new DrawState(Material: hidden));
            r.FillRect(new RectF(19, 2, 4, 4), Red);
            r.PopState();
        });
        Assert.AreEqual(gray!.IsSupported, hidden!.IsSupported);
        if (RunsShaders is { } runs) Assert.AreEqual(runs, gray.IsSupported, "whether this backend's device runs the material's shader");
        // Rec. 601 luma of pure red: 0.299.
        var expected = gray.IsSupported ? new Color(76, 76, 76) : new Color(128, 0, 0);
        string what = gray.IsSupported ? "through the shader" : "with the fallback's tint";
        var c = frame[3, 3];
        Assert.IsTrue(Math.Abs(c.R - expected.R) <= 1 && Math.Abs(c.G - expected.G) <= 1 && Math.Abs(c.B - expected.B) <= 1, $"sprite {what}: {Rgb(c)}, expected {Rgb(expected)}");
        // A shape is the white texture times its colour: the shader desaturates white, which stays white, then the colour applies.
        AssertColour(frame, 9, 3, gray.IsSupported ? Red : new Color(128, 0, 0), $"rectangle {what}");
        AssertColour(frame, 15, 3, Red, "after the pop");
        AssertColour(frame, 27, 3, gray.IsSupported ? Red : new Color(128, 0, 0), "the same material with another value, later in the frame");
        AssertColour(frame, 20, 3, gray.IsSupported ? Red : Background, gray.IsSupported
            ? "a hidden fallback does not hide the shader" : "a hidden fallback draws nothing where the shader cannot run");
    }

    [TestMethod]
    public void AMaterialsParametersAreSetByNameAndCheckedOnEveryDevice()
    {
        var errors = new List<string>();
        bool ran = false;
        Render(8, 8, (r, g) =>
        {
            if (ran) return;
            ran = true;
            var compiled = MicroEngine.Conformance.Graphics.ShaderFiles.Compiled("palette.frag");
            // Kept until the platform closes: the frame that draws with them is submitted after this callback.
            var palette = g.CreateMaterial(compiled);
            var gray = g.CreateMaterial(MicroEngine.Conformance.Graphics.ShaderFiles.Compiled("grayscale.frag"));
            var texture = g.CreateTexture(new PixelImage(2, 2).Clear(Red));
            void Refused<T>(string what, string says, Action act) where T : Exception
            {
                try { act(); errors.Add($"{what}: no exception"); }
                catch (T e) { if (!e.Message.Contains(says, StringComparison.Ordinal)) errors.Add($"{what}: the message does not say '{says}': {e.Message}"); }
                catch (Exception e) { errors.Add($"{what}: {e.GetType().Name}"); }
            }
            Refused<ArgumentException>("a name the shader does not have", "Amount", () => gray.Set("Amout", 1f));
            Refused<ArgumentException>("a value of the wrong size", "4 bytes", () => gray.Set("Amount", new Vector2(1, 2)));
            Refused<ArgumentException>("a texture set as a value", "texture", () => gray.Set("Scene", 1f));
            Refused<ArgumentException>("a texture name the shader does not have", "Palette", () => palette.SetTexture("Palete", texture));
            Refused<ArgumentException>("the draw's own texture", "each draw", () => palette.SetTexture("Indexed", texture));
            // A texture the shader samples and that was never given is refused when the material is used.
            Refused<InvalidOperationException>("a material with a texture never set", "Palette", () =>
            {
                r.PushState(new DrawState(Material: palette));
                try { r.FillRect(new RectF(0, 0, 1, 1), Red); }
                finally { r.PopState(); }
            });
            palette.SetTexture("Palette", texture);
            gray.Set("Amount", 0.5f);
            r.PushState(new DrawState(Material: palette));
            r.FillRect(new RectF(0, 0, 1, 1), Red);
            r.PopState();
            var disposed = g.CreateMaterial(compiled);
            disposed.Dispose();
            Refused<ObjectDisposedException>("a disposed material", "", () => r.PushState(new DrawState(Material: disposed)));
        });
        Assert.IsEmpty(errors, string.Join("; ", errors));
    }

    // ---- Post-processing -----------------------------------------------------------------------------------------------

    /// <summary>A capture kept for a person to look at when MICROENGINE_KEEP_CAPTURES names a folder; nothing otherwise.</summary>
    private void Keep(PixelImage frame, string name)
    {
        if (Environment.GetEnvironmentVariable("MICROENGINE_KEEP_CAPTURES") is not { Length: > 0 } folder) return;
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(Path.Combine(folder, $"{GetType().Name}-{name}.png"), PngEncoder.Encode(frame.ToRgba(), frame.Width, frame.Height, 4));
    }

    [TestMethod]
    public void TheEffectsMadeOfBlendingDrawTheSameOnEveryRenderer()
    {
        // A white picture through a tint, a vignette and scanlines: none of them needs a shader.
        var tint = new Color(255, 200, 100);
        var chain = new PostProcess()
            .Add(new ColorGrade { Tint = tint })
            .Add(new Vignette { Strength = 1f, Radius = 0.3f, Softness = 0.5f })
            .Add(new Scanlines { Strength = 0.5f });
        var frame = Render(64, 64, (r, graphics) =>
        {
            foreach (var (effect, support) in chain.SupportOn(graphics))
                Assert.AreEqual(PostEffectSupport.Full, support, $"{effect.GetType().Name} is whole on every device");
            Assert.IsTrue(chain.Begin(r, graphics));
            r.FillRect(new RectF(8, 0, 48, 64), Color.White);        // the picture: a white band; the rest of it is transparent
            chain.End(r);
        });
        Keep(frame, "blending-effects");
        int tolerance = Allowed.HasFlag(Variation.Quantization) ? 2 : 1;   // two blends on top of each other
        void Near(Color expected, int x, int y, string what)
        {
            var c = frame[x, y];
            Assert.IsTrue(Math.Abs(c.R - expected.R) <= tolerance && Math.Abs(c.G - expected.G) <= tolerance && Math.Abs(c.B - expected.B) <= tolerance,
                $"{what}: pixel ({x},{y}) is {Rgb(c)}, expected {Rgb(expected)} (±{tolerance})");
        }
        Near(tint, 32, 32, "the centre, on a bright row: the tint alone");
        Near(new Color(128, 100, 50), 32, 33, "the centre, on a dark row: half of it");
        Near(Background, 2, 32, "where the picture is transparent the canvas under it shows");
        var corner = frame[9, 0];
        Assert.IsTrue(corner.R + corner.G + corner.B < 60, $"the vignette darkens the corner of the band: {Rgb(corner)}");
        Assert.IsTrue(frame[32, 8].R < frame[32, 20].R, "and darkens gradually towards it");
        var mirrored = frame[54, 0];
        Assert.IsTrue(Math.Abs(corner.R - mirrored.R) <= 2 * tolerance, $"the same on both sides: {Rgb(corner)} and {Rgb(mirrored)}");
    }

    [TestMethod]
    public void EffectsWithAShaderDrawItWhereShadersRunAndTheirStatedSimplerFormElsewhere()
    {
        var grade = new PostProcess().Add(new ColorGrade { Saturation = 0f });
        var blur = new PostProcess().Add(new Blur { Radius = 4 });
        var crt = new PostProcess().Add(new Crt { Curvature = 0.4f, Scanlines = 0f, Mask = 0f });
        var bloom = new PostProcess().Add(new Bloom { Threshold = 0.6f, Strength = 1f, Radius = 4 });
        bool shaders = false;
        var frame = Render(128, 32, (r, graphics) =>
        {
            shaders = graphics.SupportsShaders;
            if (RunsShaders is { } runs) Assert.AreEqual(runs, shaders, "whether this backend's device runs shaders");
            var whole = shaders ? PostEffectSupport.Full : PostEffectSupport.Reduced;
            Assert.AreEqual(whole, grade.Effects[0].SupportOn(graphics));
            Assert.AreEqual(whole, blur.Effects[0].SupportOn(graphics));
            Assert.AreEqual(whole, bloom.Effects[0].SupportOn(graphics));
            Assert.AreEqual(shaders ? PostEffectSupport.Full : PostEffectSupport.None, crt.Effects[0].SupportOn(graphics), "a tube without lines has nothing to draw without its shader");

            // Four pictures of 32 × 32, each through one chain, side by side.
            var red = graphics.CreateRenderTarget(32, 32, TextureFilter.Nearest);
            r.PushTarget(red);
            r.Clear(new Color(255, 0, 0));
            r.PopTarget();
            grade.Apply(r, graphics, red.Texture, new RectF(0, 0, 32, 32), opaque: true);

            var square = graphics.CreateRenderTarget(32, 32, TextureFilter.Nearest);
            r.PushTarget(square);
            r.Clear(Color.Black);
            r.FillRect(new RectF(12, 12, 8, 8), Color.White);
            r.PopTarget();
            blur.Apply(r, graphics, square.Texture, new RectF(32, 0, 32, 32), opaque: true);

            var white = graphics.CreateRenderTarget(32, 32, TextureFilter.Nearest);
            r.PushTarget(white);
            r.Clear(Color.White);
            r.PopTarget();
            crt.Apply(r, graphics, white.Texture, new RectF(64, 0, 32, 32), opaque: true);

            bloom.Apply(r, graphics, square.Texture, new RectF(96, 0, 32, 32), opaque: true);
        });
        Keep(frame, "shader-effects");

        // Saturation 0: grey where the shader runs (red's luminance, 0.2126), the picture as it was elsewhere.
        var graded = frame[16, 16];
        if (shaders) Assert.IsTrue(Math.Abs(graded.R - 54) <= 2 && graded.R == graded.G && graded.G == graded.B, $"grey of red's brightness: {Rgb(graded)}");
        else AssertColour(frame, 16, 16, new Color(255, 0, 0), "saturation is left out without a shader");

        // The blur, either form: the square's light reaches outside it, its middle stays bright, far away stays black.
        Assert.IsTrue(frame[32 + 16, 16].R > 120, $"the middle of the blurred square: {Rgb(frame[48, 16])}");
        Assert.IsTrue(frame[32 + 10, 16].R is > 4 and < 200, $"light outside the square's edge: {Rgb(frame[42, 16])}");
        Assert.IsTrue(frame[32 + 13, 16].R < 250, $"the edge is no longer white: {Rgb(frame[45, 16])}");
        Assert.IsTrue(frame[32 + 1, 1].R <= 2, $"nothing far from it: {Rgb(frame[33, 1])}");
        Assert.IsTrue(Math.Abs(frame[32 + 10, 16].R - frame[32 + 21, 16].R) <= 12, "the same on both sides of the square");

        // The tube: its corners are curved away to black where the shader runs; the picture is flat elsewhere.
        if (shaders) Assert.IsTrue(frame[64, 0].R < 8 && frame[64 + 31, 31].R < 8, $"the corners are outside the curved picture: {Rgb(frame[64, 0])}");
        else AssertColour(frame, 64, 0, Color.White, "flat without a shader");
        AssertColour(frame, 64 + 16, 16, Color.White, "the middle of the tube is the picture");

        // The bloom: the light stays white and glows around itself.
        AssertColour(frame, 96 + 16, 16, Color.White, "the light itself");
        Assert.IsTrue(frame[96 + 10, 16].R > 6, $"a glow around the light: {Rgb(frame[106, 16])}");
        Assert.IsTrue(frame[96 + 1, 1].R <= 2, "and none far from it");
    }

    [TestMethod]
    public void AGamesOwnShaderRunsAsAPassWhereShadersRunAndIsLeftOutElsewhere()
    {
        PostProcess? chain = null;
        bool shaders = false;
        var frame = Render(16, 16, (r, graphics) =>
        {
            shaders = graphics.SupportsShaders;
            if (chain is null)
            {
                var gray = graphics.CreateMaterial(MicroEngine.Conformance.Graphics.ShaderFiles.Compiled("grayscale.frag"), MaterialFallback.Hide);
                gray.Set("Amount", 1f);
                chain = new PostProcess().Add(new ShaderEffect(gray));
            }
            Assert.AreEqual(shaders ? PostEffectSupport.Full : PostEffectSupport.None, chain.Effects[0].SupportOn(graphics));
            chain.Begin(r, graphics, Red);
            chain.End(r, opaque: true);
        });
        var c = frame[8, 8];
        if (shaders) Assert.IsTrue(c.R == c.G && c.G == c.B && c.R is > 20 and < 240, $"the picture through the game's shader: {Rgb(c)}");
        else AssertColour(frame, 8, 8, Red, "the picture as it was, whatever the material's fallback");
    }

    // ---- Mip levels ----------------------------------------------------------------------------------------------------

    /// <summary>Whether this backend's device keeps mip levels for a texture created with <see cref="TextureFilter.LinearMipmap"/>; null does not check.</summary>
    protected virtual bool? HasMipLevels => null;

    [TestMethod]
    public void ATextureWithMipLevelsIsSmoothWhenItIsDrawnSmallWhereTheDeviceHasThemAndLinearElsewhere()
    {
        // A 64 × 64 checkerboard of single pixels drawn at an eighth of its size, placed so that every canvas pixel's
        // centre falls on the centre of a texel of the same colour: without levels the picture is that one colour.
        var board = new PixelImage(64, 64);
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++) board[x, y] = ((x + y) & 1) == 0 ? Color.White : Color.Black;
        Texture? levels = null, linear = null;
        var frame = Render(24, 8, (r, graphics) =>
        {
            levels ??= graphics.CreateTexture(board, TextureFilter.LinearMipmap);
            linear ??= graphics.CreateTexture(board, TextureFilter.Linear);
            r.DrawStretched(levels, levels.Bounds, new RectF(-5 / 16f, -5 / 16f, 8, 8), Color.White);
            r.DrawStretched(linear, linear.Bounds, new RectF(12 - 5 / 16f, -5 / 16f, 8, 8), Color.White);
        });
        Keep(frame, "mip-levels");
        Assert.AreEqual(1, linear!.MipLevels, "a linear texture has the picture alone");
        if (HasMipLevels is { } has) Assert.AreEqual(has, levels!.MipLevels > 1, $"whether this backend's device keeps mip levels ({levels.MipLevels})");
        Assert.IsTrue(levels!.MipLevels is 1 or 7, $"a 64-pixel texture has seven levels or one: {levels.MipLevels}");
        Assert.AreEqual(TextureFilter.LinearMipmap, levels.Filter);
        Assert.IsTrue(levels.SizeInBytes >= linear.SizeInBytes, "the levels are counted in the texture's memory");
        if (levels.MipLevels > 1)
        {
            Assert.IsTrue(levels.SizeInBytes > linear.SizeInBytes);
            for (int x = 1; x < 7; x++)
                Assert.IsTrue(Math.Abs(frame[x, 4].R - 128) <= 8, $"with levels: the average of black and white at x={x}, got {frame[x, 4].R}");
        }
        else if (!Allowed.HasFlag(Variation.ShapeCoverage))    // the software renderer shrinks with an averaging scaler
            for (int x = 1; x < 7; x++)
                Assert.AreEqual(frame[12 + x, 4], frame[x, 4], $"without levels: the same picture as a linear texture (x={x})");
    }
}

/// <summary>The blend equations of the contract on 8-bit colours (straight alpha, results rounded to nearest).</summary>
public static class BlendReference
{
    private static byte Q(double v) => (byte)Math.Round(Math.Clamp(v, 0, 1) * 255);

    /// <summary>rgb = src·a + dst·(1 − a).</summary>
    public static Color Alpha(Color dst, Color src)
    {
        double a = src.A / 255.0;
        return new Color(Q(src.R / 255.0 * a + dst.R / 255.0 * (1 - a)), Q(src.G / 255.0 * a + dst.G / 255.0 * (1 - a)), Q(src.B / 255.0 * a + dst.B / 255.0 * (1 - a)));
    }

    /// <summary>rgb = src·a + dst.</summary>
    public static Color Additive(Color dst, Color src)
    {
        double a = src.A / 255.0;
        return new Color(Q(src.R / 255.0 * a + dst.R / 255.0), Q(src.G / 255.0 * a + dst.G / 255.0), Q(src.B / 255.0 * a + dst.B / 255.0));
    }

    /// <summary>rgb = src·a·dst + dst·(1 − a): the source's colour multiplies the canvas in proportion to its opacity.</summary>
    public static Color Multiply(Color dst, Color src)
    {
        double a = src.A / 255.0;
        static double M(byte s, byte d, double a) => s / 255.0 * a * (d / 255.0) + d / 255.0 * (1 - a);
        return new Color(Q(M(src.R, dst.R, a)), Q(M(src.G, dst.G, a)), Q(M(src.B, dst.B, a)));
    }
}

# Text

MicroEngine draws text with a built-in pixel font, `BitmapFont`, made for small virtual screens: every game has it as
`Game.Font` (and `Font` inside a scene) without loading anything. Games can also load TrueType and OpenType fonts and draw them at any size
([Scalable fonts](#scalable-fonts-ttf-and-otf)). This page covers drawing, measuring and wrapping text, the characters
the built-in font has, and what text does not do.

## When to use it

The built-in font suits everything a pixel-art game writes on screen: titles, menus, HUDs, dialogue. Its glyphs are
about 5x7 pixels, so at the default 320x180 canvas a line holds around 50 characters. For larger text, draw it scaled by
whole pixels. For an HD game, another typeface, accented letters or other alphabets, use a
[scalable font](#scalable-fonts-ttf-and-otf).

## Drawing

<!-- code: samples/Examples/Examples/TextExample.cs#text -->
```csharp
Font.Draw(r, "Plain text, upper and lower case: 0123456789 !?.,:;()+-*/", new Vector2(8, 20), Color.White);
Font.DrawShadowed(r, "Shadowed text reads on any background", new Vector2(8, 32), Color.Hex("ffcd75"), Color.Black);
Font.DrawOutlined(r, "Outlined", new Vector2(8, 44), Color.White, Color.Hex("b13e53"));
Font.Draw(r, "x2", new Vector2(70, 40), Color.Hex("a7f070"), scale: 2);
Font.DrawCentered(r, "CENTRED ON A POINT", new Vector2(240, 48), Color.Hex("73eff7"), shadow: Color.Black);

// DrawRight ends the text at a point. The number is written where it is drawn: no string is made.
Font.DrawRight(r, $"SCORE {Game.UpdateCount}", new Vector2(312, 62), Color.White);

// Wrap: lines that fit a width; LineHeight spaces them.
var box = new RectF(8, 78, 180, 60);
r.Panel(box, MicroEngine.UI.UiTheme.Default.Panel);
var lines = Font.Wrap(Story, (int)box.Width - 12);
for (int i = 0; i < lines.Count; i++)
    Font.Draw(r, lines[i], new Vector2(box.X + 6, box.Y + 6 + i * (Font.LineHeight + 1)), Color.White);
```

| Method | Draws |
| --- | --- |
| `Draw(r, text, position, color, scale = 1)` | text whose top-left corner is at `position` |
| `DrawShadowed(r, text, position, color, shadow, scale = 1)` | the text over a copy offset by one (scaled) pixel down and right |
| `DrawOutlined(r, text, position, color, outline, scale = 1)` | the text over a one-pixel outline in eight directions |
| `DrawCentered(r, text, center, color, scale = 1, shadow = null)` | text centred on a point, optionally shadowed |

| `DrawRight(r, text, topRight, color, scale = 1, shadow = null)` | text that ends at a point: a score against the right edge, whatever its number of digits |

Positions are virtual pixels, like everything the renderer draws. Inside `PushCamera`/`PopCamera` text is in world
coordinates (a name over a character); outside, in screen coordinates (a HUD). `scale` multiplies the glyphs' size:
use whole numbers (2, 3) to keep pixels square. `\n` starts a new line, `LineHeight` pixels lower.

## Numbers and other text that changes every frame

A score, a clock, "12/20" or a price changes all the time, and a string built for it every frame is garbage the
collector must clear. Write the interpolated string where the text is drawn and no string is made: the values are
written into a buffer the engine reuses.

<!-- code: samples/Examples/Examples/EffectsExample.cs#draw -->
```csharp
public override void Draw(IRenderer r)
{
    // One clip, one clock: each torch starts as many frames in as its place in the row.
    var torch = _art.Clip("torch");
    for (int i = 0; i < 7; i++) r.Draw(torch.FrameAt(_time, frameOffset: i), new Vector2(40 + i * 40, 150));

    var frame = _caster.Clip("caster").FrameAt(_time);
    r.DrawPivoted(frame, Feet, scale: new Vector2(Scale), flipX: _facingLeft);
    Effects.Draw(r);

    // Numbers written where they are drawn: no string is made, whatever the values.
    Font.DrawRight(r, $"{Score}", new Vector2(312, 30), Color.White, shadow: Color.Black);
    Font.Draw(r, $"CASTS {Casts}   EFFECTS {Effects.Count}", new Vector2(8, 30), Color.White);
    Font.DrawCentered(r, $"{(int)_time / 60}:{(int)_time % 60:00}.{(int)(_time * 10) % 10}", new Vector2(160, 34), Gold);
    // A hint is built once and kept until the player changes device.
    Font.DrawCentered(r, Game.Prompts.Cached("{confirm}: CAST   {left} {right}: TURN"), new Vector2(160, 168), Color.White);
    Heading.Draw(r, Font, "EFFECTS", "CLIPS, OFFSETS, POINTS");
}
```

Every method that draws or measures text takes three forms of it, on the built-in font, on scalable and shaped fonts
and on `IFont`:

| Text | What it costs each call |
| --- | --- |
| A `string` (`"GAME OVER"`, a text kept in a field) | nothing: the string exists already |
| An interpolated string (`$"{hp}/{max}"`, `$"{time:0.0} s"`) | nothing: written into a reused buffer |
| A `ReadOnlySpan<char>` (a buffer of the game's own, a slice of a string) | nothing |

The text is exactly what the interpolated string gives as a `string`: the same formats (`{seconds:00}`), widths
(`{score,6}`) and number culture.

| A value in the text | Costs |
| --- | --- |
| Whole numbers and numbers with a fraction of every built-in size, `decimal`; `int?`, `long?`, `float?`, `double?` | nothing |
| Characters, `bool`, strings, spans of characters | nothing |
| An enum (`{suit}`) | nothing once each of its values was shown; its name is found the first time |
| `TimeSpan`, `DateTime`, `Guid` | nothing |
| An enum with a format (`{suit:D}`), another struct (one of the game's own, a nullable of another type) | a small box per value |
| A value held as `object`, a type that only has `ToString` | what its `ToString` allocates |

Keep the interpolated string inside the call: `var text = $"..."` makes a string as it always did. A text is used
once: one kept in a variable of type `InterpolatedText` and drawn twice is refused the second time. An interpolated
string that holds an `await` or a `dynamic` value does not compile where a font takes it; put the value in a local
first (`int n = await Count(); Font.Draw(r, $"{n}", ...)`).

A sprite named with numbers is found the same way: `atlas[$"water{mask}_{frame}"]` looks the name up without building
it (`atlas.TryGet(name, out sprite)` for a name that may be missing).

Text that cannot be written where it is drawn (a localized sentence with a number in it, a wrapped paragraph) is kept
in a `CachedText<TKey>`, which builds it again only when its key changes:

```csharp
private CachedText<(int Coins, int Language)> _coins;

string line = _coins.Get((coins, Text.Version), Text, static (text, key) => text.Format("hud.coins", ("count", key.Coins)));
Font.Draw(r, line, new Vector2(8, 8), Color.White);
```

A localized message costs one `Format` each time its number or the language changes and nothing while they stay. A
message whose number changes every frame costs one `Format` a frame; where the language allows it, draw the label and
the number as two texts (`Font.Draw(r, Text["hud.score"], ...)` and `Font.DrawRight(r, $"{score}", ...)`), which costs
nothing.

A prompt ("Z: jump") is kept by the engine: `Game.Prompts.Cached("{jump}: JUMP")` returns the same string until the
player changes device or rebinds the action, and the new one on the next frame
([Input](input.md#showing-controls-to-the-player)).

## Measuring and wrapping

| Member | Gives |
| --- | --- |
| `MeasureWidth(text)` | the width in pixels at scale 1 (the widest line) |
| `Measure(text, scale)` | width and height |
| `Wrap(text, maxWidth)` | the lines that fit `maxWidth` pixels, broken at spaces |
| `LineHeight`, `CapHeight`, `Spacing`, `Advance(c)` | the font's metrics |

A text that ends at a point needs no measuring: `Font.DrawRight(r, $"{score}", new Vector2(Game.Width - 6, 4), Color.White)`.
A word longer than `maxWidth` is broken between characters, so no line is wider than `maxWidth`. A `Label` with `Wrap` wraps to its width for you, and `VisibleCharacters` reveals it ([UI widgets](ui.md#text-that-wraps-and-reveals)).

## Characters

The font is proportional (narrow `i`, wide `m`) and covers:

- printable ASCII: `A-Z`, `a-z`, `0-9`, space and ``!"#$%&'()*+,-./:;<=>?@[\]^_`{|}~``;
- symbols games use: `♥ ▶ ▼ ★ ♪ → ← ↑ ↓ × © ·`, and `○ □ △` for gamepad prompts.

Any other character (accented letters, `ñ`, other alphabets, emoji) is drawn as `?`. Games written in languages that
need other letters must replace them (`é` with `e`) or use a [scalable font](#scalable-fonts-ttf-and-otf).
[Localization](localization.md#fonts) covers choosing fonts per language and finding the characters a font lacks.

## Scalable fonts (TTF and OTF)

`Game.Assets.Font(path)` loads a TrueType or
OpenType font (`.ttf`, or `.otf` with TrueType or CFF outlines) as a `ScalableFont`, which draws at any size in pixels
per em. Put the file under `Content/` with its licence ([Assets](assets.md#credits-convention)).

```csharp
protected override void Load()
{
    Ui = Assets.Font("fonts/Inter-Regular.ttf");
    Title = Assets.Font("fonts/Inter-Bold.otf");
    Ui.Prepare(ScalableFont.Ascii, 18, 28);       // rasterize now the sizes the game uses
    Title.Prepare(ScalableFont.Ascii, 64);
}

public override void Draw(IRenderer r)
{
    game.Title.Draw(r, "Paused", new Vector2(40, 28), 64, Color.White);
    var body = game.Ui.At(28);                   // the font at one size: an IFont
    body.DrawShadowed(r, "Resume", new Vector2(44, 120), Color.White, Color.Black, new Vector2(2));
    foreach (var line in body.Wrap(story, 600)) { /* ... */ }
}
```

| Member | Does |
| --- | --- |
| `Draw(r, text, position, size, color)` | draws text whose top-left is at `position` |
| `Measure(text, size)`, `LineHeight(size)` | the text's size and the distance between lines, in canvas pixels |
| `At(size)` | the font at one size as a `SizedFont`, an `IFont`; the same object for the same size |
| `Prepare(characters, sizes...)` | rasterizes those characters now, so drawing them later does no font work |
| `AddFallback(bytes)` | another face for characters this one lacks (another alphabet, symbols) |
| `Filter`, `Pages`, `TextureBytes`, `GlyphsRasterized`, `Reset()` | sampling, glyph-page memory and work, freeing the pages |

Glyphs are rasterized the first time they are drawn at a size and kept in shared glyph pages (512×512 textures, 1 MB
each, added as they fill up); every later draw is one quad per glyph, like a sprite. Rasterizing a glyph takes a
fraction of a millisecond, so call `Prepare` while loading for the characters and sizes a scene shows, and text costs no
font work during play. Kerning is applied and missing characters draw as `?`.

`FontOptions` chooses how outlines become pixels: the default is antialiased, with each glyph placed on whole canvas
pixels so unscaled text stays sharp, and samples glyph pages with the game's default filter (linear for high-resolution
games, nearest for pixel art). `FontOptions.Pixel` gives hard edges and nearest sampling, for pixel fonts distributed as
TTF and drawn at their design size or whole multiples of it, on a pixel-art canvas. Text drawn in a scene's `DrawUi`
has the window's resolution ([The world view and the UI view](rendering.md#the-world-view-and-the-ui-view)).

`BitmapFont` and a `ScalableFont` at a size both implement `IFont` (`LineHeight`, `Measure`, `Draw`), with `Wrap`,
`MeasureWidth`, `DrawCentered` and `DrawShadowed` for any `IFont`. The [UI widgets](ui.md) take any `IFont`
(`Widgets.Font`) and scale their margins with its line height, so the same widget serves both styles.

## Shaped text: Arabic, Hebrew and Indic scripts

Some scripts cannot be drawn one character at a time. Arabic letters take a different form depending on their
neighbours and join into words, Indic scripts merge consonants into conjuncts and place vowel signs around them, and
Arabic and Hebrew run right to left. The optional `MicroEngine.Text.Shaping` package draws them: `ShapedFont` is a
TTF/OTF font whose text is shaped by HarfBuzz, the shaping engine browsers and operating systems use. Add the package
next to the engine:

```xml
<PackageReference Include="MicroEngine.Text.Shaping" Version="0.6.0-alpha.1" />
```

It is a package of its own because HarfBuzz is a native library: games that only write Latin text do not carry it.
It runs on every platform the engine does, browsers included, and `microengine package` adds HarfBuzz's licence to the
packages of games that use it.

`ShapedFont` opens like a scalable font (`FromBytes`, `Load`) and gives an `IFont` at a size with `At`, so widgets,
`Wrap` and `Measure` work with it unchanged. Fallback faces fill in the letters the faces before them lack, a run of
text at a time, and fallback letters are sized to the main face's em. This example draws English, Arabic and Hebrew from
Inter with Noto Sans Arabic and Noto Sans Hebrew after it, lines that mix both directions, each line aligned to the side
it starts from, and the same font in a wrapping label:

<!-- code: samples/Examples/Examples/ShapingExample.cs#shaping -->
```csharp
public override void Enter()
{
    // Latin from Inter; the letters it lacks from Noto Sans Arabic, then Noto Sans Hebrew.
    _font = ShapedFont.FromBytes(Game.Graphics, Game.Assets.Bytes("fonts/Inter-Regular.ttf"), name: "Inter")
        .AddFallback(Game.Assets.Bytes("fonts/NotoSansArabic-Regular.ttf"), "Noto Sans Arabic")
        .AddFallback(Game.Assets.Bytes("fonts/NotoSansHebrew-Regular.ttf"), "Noto Sans Hebrew");
    Text = _font.At(14);
    // An IFont like any other: widgets measure, wrap and draw with it.
    Widgets.Font = _font.At(12);
    var label = new Label("مرحبا بك في المثال. هذه الجملة تلتف داخل اللوحة.") { Wrap = true, Width = 140 };
    Widgets.Content = new Layer().Add(new Panel(label), Anchor.Bottom, new Vector2(0, -12));
}

public override void DrawUi(IRenderer ui)
{
    // Inside the game's frame (the UI view also covers any letterbox around it).
    var frame = Game.Views.CanvasToUi(Vector2.Zero);
    var end = Game.Views.CanvasToUi(new Vector2(Game.Settings.VirtualWidth, Game.Settings.VirtualHeight));
    float left = frame.X + 16, right = end.X - 16, y = frame.Y + 20;
    foreach (var line in Lines)
    {
        // A line that starts with a right-to-left letter is aligned to the right edge.
        float x = Text.IsRightToLeft(line) ? right - Text.MeasureWidth(line) : left;
        Text.Draw(ui, line, new Vector2(x, y), Color.White);
        y += Text.LineHeight + 2;
    }
}
```

| Member | What it gives |
| --- | --- |
| `ShapedFont.FromBytes(device, bytes)`, `Load(device, path)` | a font from a TTF or OTF file, with optional `FontOptions` |
| `AddFallback(bytes)` | another face for the letters the faces before it lack |
| `At(size)` | a `ShapedFontSize`: `LineHeight`, `Baseline`, `Measure`, `Draw`, `Prepare`, and `IsRightToLeft(line)` for alignment |
| `ShapedFontSize.Shape(line)` | the glyphs of a line as drawn, left to right: face, glyph, the text index it shows (`Cluster`), position and advance, for effects of a game's own |
| `Faces`, `Filter`, `Pages`, `TextureBytes`, `GlyphsRasterized`, `Reset()` | as for scalable fonts |

Lines that mix directions are laid out by Unicode's bidirectional algorithm, as browsers lay them out: a line reads in
the direction of its first letter that has one, and the runs of the other direction inside it read in theirs. An
English name or a number inside an Arabic sentence reads left to right in its place, a Hebrew phrase inside an English
line right to left, and digits keep their order inside a right-to-left line. Text is stored in reading order (the order
it is typed and translated in); drawing turns it into the order on screen. Align right-to-left lines yourself:
`IsRightToLeft(line)` says which lines start from the right, as the example uses; labels and text fields align to the
left. Glyphs are cached per size as for scalable fonts, and shaped lines are kept, so drawing the same text every frame
costs no shaping work.

## Performance

The font is one small texture created at start-up; each visible glyph is one `IRenderer.Draw` call, like a sprite.
A few hundred characters per frame cost little. `DrawOutlined` draws the text nine times and `DrawShadowed`
twice; keep them for short strings. `Wrap` allocates: in a dialogue box, wrap a page once when it opens, not every
frame. Drawing and measuring allocate nothing, for a string, an interpolated string or a span
([Numbers and other text that changes every frame](#numbers-and-other-text-that-changes-every-frame)); a shaped font
shapes a line the first time it sees it and keeps the last 512 lines, so a number that never repeats is shaped
each time it changes.

## On every platform

Text is pixels drawn by the engine, not by the system: it looks the same on SDL, raylib, in browsers and in
screenshots, and needs no font installed. Touch controls are the exception: their labels are drawn by the backend's own
small font (SDL's 8x8 debug font, raylib's default font).

## Limits

- The built-in font has one typeface; other typefaces come from [TTF/OTF files](#scalable-fonts-ttf-and-otf) (next
  SDK version). Bitmap font files (AngelCode BMFont) are not read.
- An interpolated string is formatted with the thread's culture, like any interpolated string: a player whose system
  writes a decimal comma sees `3,5`. A run nobody plays (a script, a capture, a test) uses the invariant culture, so
  it shows `3.5` on every machine ([Persistence](persistence.md#scripted-runs-and-tests)). A game that shows decimals
  one way to every player names the culture where it formats (`value.ToString("0.0", CultureInfo.InvariantCulture)`)
  or sets it once at start-up.
- No rich text (colour or style changes inside a string) and no colour emoji. Right-to-left and complex scripts need
  the optional shaping package ([Shaped text](#shaped-text-arabic-hebrew-and-indic-scripts)). Its bidirectional layout
  ignores explicit direction marks (the embedding, override and isolate controls) and does not pair brackets across
  directions, and text fields move their caret left to right whatever the script.
- Scalable text is rasterized at each size it is drawn: text drawn at many sizes (a zooming title) fills glyph pages;
  draw it at one size and scale the drawing, or `Reset` the font when a scene ends.
- No signed-distance-field text: very large or freely zoomed text is rasterized per size, not scaled from one bitmap.
- Font files are trusted content shipped with the game: truncated or foreign files are refused, but fonts from players
  or the network should not be loaded.

## Common mistakes

- **Text that blurs or wobbles.** It is drawn at a fractional position with the camera; draw HUD text after
  `PopCamera`, and keep `scale` a whole number.
- **`?` instead of letters.** The character is not in the font (see [Characters](#characters)).
- **Text cut at the screen edge.** Measure it and wrap or move it; nothing clips text for you except
  `IRenderer.SetClip`.

## Related

- [Tutorial step 9: Text and HUD](../tutorial/09-hud.md)
- [UI widgets](ui.md): dialogue boxes, typewriter text, menus
- [Assets](assets.md): loading font files
- [Localization](localization.md): texts per language, fonts per language, right-to-left languages
- API: [`BitmapFont`](../api/MicroEngine.Graphics.BitmapFont.md)

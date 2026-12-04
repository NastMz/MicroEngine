# Class Label

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.UI](MicroEngine.UI.md)  
Assembly: MicroEngine.UI.dll  
Guide: [UI widgets](../manual/ui.md)  

Text that does nothing: a heading, a value, a hint, a line of dialogue. Lines are separated by <code>\n</code>; with
[Wrap](MicroEngine.UI.Label.md#MicroEngine_UI_Label_Wrap) and a fixed [Width](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Width) the text also breaks between words to fit, and
[LinePitch](MicroEngine.UI.Label.md#MicroEngine_UI_Label_LinePitch) sets how far apart the lines are. Set [VisibleCharacters](MicroEngine.UI.Label.md#MicroEngine_UI_Label_VisibleCharacters) to reveal it a little
at a time: the lines stay where the whole text puts them.

```csharp
public sealed class Label : Widget
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[Widget](MicroEngine.UI.Widget.md) ← 
[Label](MicroEngine.UI.Label.md)

#### Inherited Members

[Widget.Measure\(UiContext\)](MicroEngine.UI.Widget.md\#MicroEngine\_UI\_Widget\_Measure\_MicroEngine\_UI\_UiContext\_), 
[Widget.Arrange\(RectF, UiContext\)](MicroEngine.UI.Widget.md\#MicroEngine\_UI\_Widget\_Arrange\_MicroEngine\_RectF\_MicroEngine\_UI\_UiContext\_), 
[Widget.Draw\(IRenderer, UiContext\)](MicroEngine.UI.Widget.md\#MicroEngine\_UI\_Widget\_Draw\_MicroEngine\_Graphics\_IRenderer\_MicroEngine\_UI\_UiContext\_), 
[Widget.Bounds](MicroEngine.UI.Widget.md\#MicroEngine\_UI\_Widget\_Bounds), 
[Widget.Visible](MicroEngine.UI.Widget.md\#MicroEngine\_UI\_Widget\_Visible), 
[Widget.Enabled](MicroEngine.UI.Widget.md\#MicroEngine\_UI\_Widget\_Enabled), 
[Widget.Width](MicroEngine.UI.Widget.md\#MicroEngine\_UI\_Widget\_Width), 
[Widget.Height](MicroEngine.UI.Widget.md\#MicroEngine\_UI\_Widget\_Height), 
[Widget.Offset](MicroEngine.UI.Widget.md\#MicroEngine\_UI\_Widget\_Offset), 
[Widget.Opacity](MicroEngine.UI.Widget.md\#MicroEngine\_UI\_Widget\_Opacity), 
[Widget.BlocksPointer](MicroEngine.UI.Widget.md\#MicroEngine\_UI\_Widget\_BlocksPointer), 
[Widget.Parent](MicroEngine.UI.Widget.md\#MicroEngine\_UI\_Widget\_Parent), 
[Widget.Root](MicroEngine.UI.Widget.md\#MicroEngine\_UI\_Widget\_Root), 
[Widget.Children](MicroEngine.UI.Widget.md\#MicroEngine\_UI\_Widget\_Children), 
[Widget.Focusable](MicroEngine.UI.Widget.md\#MicroEngine\_UI\_Widget\_Focusable), 
[Widget.ClipsChildren](MicroEngine.UI.Widget.md\#MicroEngine\_UI\_Widget\_ClipsChildren), 
[Widget.IsFocused](MicroEngine.UI.Widget.md\#MicroEngine\_UI\_Widget\_IsFocused), 
[Widget.FocusTime](MicroEngine.UI.Widget.md\#MicroEngine\_UI\_Widget\_FocusTime), 
[Widget.IsHovered](MicroEngine.UI.Widget.md\#MicroEngine\_UI\_Widget\_IsHovered), 
[Widget.IsPressed](MicroEngine.UI.Widget.md\#MicroEngine\_UI\_Widget\_IsPressed), 
[Widget.IsEnabledInTree](MicroEngine.UI.Widget.md\#MicroEngine\_UI\_Widget\_IsEnabledInTree), 
[Widget.IsVisibleInTree](MicroEngine.UI.Widget.md\#MicroEngine\_UI\_Widget\_IsVisibleInTree), 
[object.GetType\(\)](https://learn.microsoft.com/dotnet/api/system.object.gettype), 
[object.ToString\(\)](https://learn.microsoft.com/dotnet/api/system.object.tostring), 
[object.Equals\(object?\)](https://learn.microsoft.com/dotnet/api/system.object.equals\#system\-object\-equals\(system\-object\)), 
[object.Equals\(object?, object?\)](https://learn.microsoft.com/dotnet/api/system.object.equals\#system\-object\-equals\(system\-object\-system\-object\)), 
[object.ReferenceEquals\(object?, object?\)](https://learn.microsoft.com/dotnet/api/system.object.referenceequals), 
[object.GetHashCode\(\)](https://learn.microsoft.com/dotnet/api/system.object.gethashcode)

## Constructors

### <a id="MicroEngine_UI_Label__ctor_System_String_"></a> Label\(string\)

A label showing <code class="paramref">text</code>.

```csharp
public Label(string text = "")
```

#### Parameters

`text` [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_UI_Label__ctor_MicroEngine_Localization_LocalizedText_"></a> Label\(LocalizedText\)

A label showing the text of a key of the game's string tables, in the language in use ([Localized](MicroEngine.UI.Label.md#MicroEngine_UI_Label_Localized)).

```csharp
public Label(LocalizedText text)
```

#### Parameters

`text` [LocalizedText](MicroEngine.Localization.LocalizedText.md)

## Properties

### <a id="MicroEngine_UI_Label_Color"></a> Color

The text's colour; null (the default) is the theme's text colour, or its muted colour while disabled.

```csharp
public Color? Color { get; set; }
```

#### Property Value

 [Color](MicroEngine.Color.md)?

### <a id="MicroEngine_UI_Label_LinePitch"></a> LinePitch

The distance from the top of one line to the top of the next, in UI units: the pitch of a text box whose lines
sit further apart (or closer) than the font's own. Null (the default) is the font's line height plus one layout
unit: 11 pixels with the built-in font. It holds for lines separated by <code>\n</code>, for wrapped text and for text
being revealed alike, and the label's height follows it. On the canvas ([Canvas](MicroEngine.UI.UiSpace.md)) it is
rounded to whole pixels, a half going up (12.5 is 13). A value that is not a number, or that is zero or less (on
the canvas, after rounding: every line would be drawn on one row), counts as null.

```csharp
public float? LinePitch { get; set; }
```

#### Property Value

 [float](https://learn.microsoft.com/dotnet/api/system.single)?

### <a id="MicroEngine_UI_Label_Lines"></a> Lines

The lines the text is drawn in, after wrapping, as of the last layout. <code>foreach</code> over them makes nothing.
The list is the same one while the text is laid out the same way, and a new one after: a list a program kept
goes on holding the lines of then.

```csharp
public TextLines Lines { get; }
```

#### Property Value

 [TextLines](MicroEngine.UI.TextLines.md)

### <a id="MicroEngine_UI_Label_Localized"></a> Localized

A key of the game's string tables and the values its message shows: the label shows that text in the language
in use and changes when the language does. Set it again when a value changes
(<code>label.Localized = new("hud.gems", ("count", gems))</code>); the same key and values cost nothing. Null (the
default) is plain [Text](MicroEngine.UI.Label.md#MicroEngine_UI_Label_Text).

```csharp
public LocalizedText? Localized { get; set; }
```

#### Property Value

 [LocalizedText](MicroEngine.Localization.LocalizedText.md)?

### <a id="MicroEngine_UI_Label_Reveal"></a> Reveal

Reveals the label's text a character at a time ([TextReveal](MicroEngine.UI.TextReveal.md)): the label starts it whenever its
text changes (a new page, another language) and advances it at every update of its root, on the scene's clock,
so a dialogue sets the text and reads [Complete](MicroEngine.UI.TextReveal.md#MicroEngine_UI_TextReveal_Complete). Characters are counted as a reader
counts them, so text in any script is never cut inside one. While it is set it decides what shows, and
[VisibleCharacters](MicroEngine.UI.Label.md#MicroEngine_UI_Label_VisibleCharacters) is not read. It is part of the scene's state hash. Null (the default) reveals
nothing by itself.

```csharp
public TextReveal? Reveal { get; set; }
```

#### Property Value

 [TextReveal](MicroEngine.UI.TextReveal.md)?

#### Examples

```csharp
var text = new Label { Width = 280, Wrap = true, Reveal = new TextReveal { CharactersPerSecond = 45 } };
text.Reveal.CharacterRevealed += _ => Audio.TryPlay("blip", 0.3f);
text.Text = "The gems only grow at night.";      // starts the reveal
// on confirm
if (!text.Reveal.Complete) text.Reveal.Finish(); else text.Text = NextPage();
```

### <a id="MicroEngine_UI_Label_Shadow"></a> Shadow

Whether the text has the theme's shadow under it (true by default).

```csharp
public bool Shadow { get; set; }
```

#### Property Value

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_UI_Label_Text"></a> Text

The text. With [Localized](MicroEngine.UI.Label.md#MicroEngine_UI_Label_Localized) set it is that key's text in the language in use, as of the last layout;
setting it makes the label plain text again. Null counts as empty.

```csharp
public string Text { get; set; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_UI_Label_VisibleCharacters"></a> VisibleCharacters

How many characters of [Text](MicroEngine.UI.Label.md#MicroEngine_UI_Label_Text) are drawn, counted in the text as written (spaces and <code>\n</code>
included); null (the default) draws all of it. The label keeps the size and the lines of its whole text, so a
text revealed a little at a time never moves. Raise it over time for a typewriter effect.

```csharp
public int? VisibleCharacters { get; set; }
```

#### Property Value

 [int](https://learn.microsoft.com/dotnet/api/system.int32)?

### <a id="MicroEngine_UI_Label_VisibleLines"></a> VisibleLines

The part of each of [Lines](MicroEngine.UI.Label.md#MicroEngine_UI_Label_Lines) that shows: all of it, or what [Reveal](MicroEngine.UI.Label.md#MicroEngine_UI_Label_Reveal) or
[VisibleCharacters](MicroEngine.UI.Label.md#MicroEngine_UI_Label_VisibleCharacters) lets through. While the label keeps its lines the list is the same one, brought
up to date in place: a line that shows whole is the line itself, a line not reached is empty, and the one line
being revealed is a new string each time another character of it shows ([VisibleLine](MicroEngine.UI.Label.md#MicroEngine_UI_Label_VisibleLine_System_Int32_) gives the
same without the string, and the label draws from it). Nothing else is allocated, nothing at all while what
shows does not change, and nothing by <code>foreach</code>.

```csharp
public TextLines VisibleLines { get; }
```

#### Property Value

 [TextLines](MicroEngine.UI.TextLines.md)

### <a id="MicroEngine_UI_Label_Wrap"></a> Wrap

Whether the text breaks between words so no line is wider than the label's fixed [Width](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Width)
(false by default); a word wider than that on its own is broken between characters. Without a fixed width the
text keeps its lines. The label grows in height to hold the lines.

```csharp
public bool Wrap { get; set; }
```

#### Property Value

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

## Methods

### <a id="MicroEngine_UI_Label_DrawContent_MicroEngine_Graphics_IRenderer_MicroEngine_UI_UiContext_"></a> DrawContent\(IRenderer, UiContext\)

Draws the widget in [Bounds](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Bounds), and its children.

```csharp
protected override void DrawContent(IRenderer renderer, UiContext context)
```

#### Parameters

`renderer` [IRenderer](MicroEngine.Graphics.IRenderer.md)

`context` [UiContext](MicroEngine.UI.UiContext.md)

### <a id="MicroEngine_UI_Label_HashState_MicroEngine_Kernel_StateHasher_"></a> HashState\(StateHasher\)

Adds the widget's state that decides what happens next (a text field's text) to the scene's state hash; nothing by default.

```csharp
protected override void HashState(StateHasher hash)
```

#### Parameters

`hash` [StateHasher](MicroEngine.Kernel.StateHasher.md)

### <a id="MicroEngine_UI_Label_LineStart_System_Int32_"></a> LineStart\(int\)

Where line <code class="paramref">line</code> of [Lines](MicroEngine.UI.Label.md#MicroEngine_UI_Label_Lines) starts horizontally, in UI units, as of the last
draw: the label's left edge, or in a right-to-left language the point that puts the line's end at the label's
right edge.

```csharp
public float LineStart(int line)
```

#### Parameters

`line` [int](https://learn.microsoft.com/dotnet/api/system.int32)

#### Returns

 [float](https://learn.microsoft.com/dotnet/api/system.single)

### <a id="MicroEngine_UI_Label_MeasureContent_MicroEngine_UI_UiContext_"></a> MeasureContent\(UiContext\)

The size the widget's content needs, in UI units.

```csharp
protected override Vector2 MeasureContent(UiContext context)
```

#### Parameters

`context` [UiContext](MicroEngine.UI.UiContext.md)

#### Returns

 [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

### <a id="MicroEngine_UI_Label_Update_System_Single_"></a> Update\(float\)

Called once per update of the root, before actions are read.

```csharp
protected override void Update(float dt)
```

#### Parameters

`dt` [float](https://learn.microsoft.com/dotnet/api/system.single)

### <a id="MicroEngine_UI_Label_VisibleLine_System_Int32_"></a> VisibleLine\(int\)

What shows of line <code class="paramref">line</code> of [Lines](MicroEngine.UI.Label.md#MicroEngine_UI_Label_Lines), without a copy: the whole line, the
beginning of the one being revealed, or nothing of a line not reached or that the label does not have.

```csharp
public ReadOnlySpan<char> VisibleLine(int line)
```

#### Parameters

`line` [int](https://learn.microsoft.com/dotnet/api/system.int32)

#### Returns

 [ReadOnlySpan](https://learn.microsoft.com/dotnet/api/system.readonlyspan\-1)<[char](https://learn.microsoft.com/dotnet/api/system.char)\>

</div>

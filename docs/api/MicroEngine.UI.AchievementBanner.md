# Class AchievementBanner

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.UI](MicroEngine.UI.md)  
Assembly: MicroEngine.dll  
Guide: [UI widgets](../manual/ui.md)  

"Achievement unlocked" banners, one at a time: every unlock of a tracker is queued and shown for a few seconds,
sliding in from the nearest edge and out again. It reads no input and lets the pointer through, so play goes on
under it. Put it in the game's own widgets (<code>Game.Overlay</code>) and it stays up while scenes change:
<code>Overlay.Content = new Layer().Add(new AchievementBanner(Achievements), Anchor.Top, new Vector2(0, 4));</code>
The queue and its timing are [Queue](MicroEngine.UI.AchievementBanner.md#MicroEngine_UI_AchievementBanner_Queue) (a [NoticeQueue`1](MicroEngine.UI.md), part of the state hash); the look
is the theme's, or the game's own with [Skin](MicroEngine.UI.AchievementBanner.md#MicroEngine_UI_AchievementBanner_Skin). While nothing shows it takes no room and draws nothing.

```csharp
public sealed class AchievementBanner : Widget
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[Widget](MicroEngine.UI.Widget.md) ← 
[AchievementBanner](MicroEngine.UI.AchievementBanner.md)

#### Inherited Members

[Widget.Measure\(UiContext\)](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Measure_MicroEngine_UI_UiContext_), 
[Widget.Arrange\(RectF, UiContext\)](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Arrange_MicroEngine_RectF_MicroEngine_UI_UiContext_), 
[Widget.Draw\(IRenderer, UiContext\)](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Draw_MicroEngine_Graphics_IRenderer_MicroEngine_UI_UiContext_), 
[Widget.Bounds](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Bounds), 
[Widget.Visible](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Visible), 
[Widget.Enabled](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Enabled), 
[Widget.Width](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Width), 
[Widget.Height](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Height), 
[Widget.Offset](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Offset), 
[Widget.Opacity](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Opacity), 
[Widget.BlocksPointer](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_BlocksPointer), 
[Widget.Parent](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Parent), 
[Widget.Root](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Root), 
[Widget.Children](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Children), 
[Widget.Focusable](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Focusable), 
[Widget.ClipsChildren](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_ClipsChildren), 
[Widget.IsFocused](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_IsFocused), 
[Widget.FocusTime](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_FocusTime), 
[Widget.IsHovered](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_IsHovered), 
[Widget.IsPressed](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_IsPressed), 
[Widget.IsEnabledInTree](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_IsEnabledInTree), 
[Widget.IsVisibleInTree](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_IsVisibleInTree), 
[object.GetType\(\)](https://learn.microsoft.com/dotnet/api/system.object.gettype), 
[object.ToString\(\)](https://learn.microsoft.com/dotnet/api/system.object.tostring), 
[object.Equals\(object?\)](https://learn.microsoft.com/dotnet/api/system.object.equals\#system\-object\-equals\(system\-object\)), 
[object.Equals\(object?, object?\)](https://learn.microsoft.com/dotnet/api/system.object.equals\#system\-object\-equals\(system\-object\-system\-object\)), 
[object.ReferenceEquals\(object?, object?\)](https://learn.microsoft.com/dotnet/api/system.object.referenceequals), 
[object.GetHashCode\(\)](https://learn.microsoft.com/dotnet/api/system.object.gethashcode)

## Examples

```csharp
protected override void Load()
{
    var banner = new AchievementBanner(Achievements);
    banner.Queue.Started += _ => Audio.TryPlay("unlock");
    Overlay.Space = UiSpace.Canvas;                       // a pixel-art game: canvas pixels
    Overlay.Content = new Layer().Add(banner, Anchor.Top, new Vector2(0, 4));
}
```

## Constructors

### <a id="MicroEngine_UI_AchievementBanner__ctor_MicroEngine_Core_AchievementTracker_"></a> AchievementBanner\(AchievementTracker\)

A banner for every unlock of <code class="paramref">tracker</code> from now on, until [Detach](MicroEngine.UI.AchievementBanner.md#MicroEngine_UI_AchievementBanner_Detach). The tracker
does not keep the banner alive: one made by a scene goes with the scene.

```csharp
public AchievementBanner(AchievementTracker tracker)
```

#### Parameters

`tracker` [AchievementTracker](MicroEngine.Core.AchievementTracker.md)

#### Exceptions

 [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)

<code class="paramref">tracker</code> is null.

### <a id="MicroEngine_UI_AchievementBanner__ctor"></a> AchievementBanner\(\)

A banner the game feeds itself (<code>banner.Queue.Show(achievement)</code>).

```csharp
public AchievementBanner()
```

## Properties

### <a id="MicroEngine_UI_AchievementBanner_BlocksPointer"></a> BlocksPointer

False: a banner never takes a press from what is under it.

```csharp
public override bool BlocksPointer { get; }
```

#### Property Value

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_UI_AchievementBanner_Current"></a> Current

The achievement on screen, or null.

```csharp
public Achievement? Current { get; }
```

#### Property Value

 [Achievement](MicroEngine.Core.Achievement.md)?

### <a id="MicroEngine_UI_AchievementBanner_Heading"></a> Heading

The first line of every banner ("ACHIEVEMENT UNLOCKED" by default). Null counts as empty.

```csharp
public string Heading { get; set; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_UI_AchievementBanner_MaxWidth"></a> MaxWidth

The widest a banner gets, in UI units (240 by default); it is never wider than the view less a margin.

```csharp
public float MaxWidth { get; set; }
```

#### Property Value

 [float](https://learn.microsoft.com/dotnet/api/system.single)

### <a id="MicroEngine_UI_AchievementBanner_Queue"></a> Queue

The unlocks: the one that shows, the ones waiting, how long each stays ([ShowTime](MicroEngine.UI.md))
and how long it takes to come in and go out ([SlideTime](MicroEngine.UI.md)). The banner advances it at
every update of its root.

```csharp
public NoticeQueue<Achievement> Queue { get; }
```

#### Property Value

 [NoticeQueue](MicroEngine.UI.NoticeQueue-1.md)<[Achievement](MicroEngine.Core.Achievement.md)\>

### <a id="MicroEngine_UI_AchievementBanner_Skin"></a> Skin

Draws the banner in the game's own look; null (the default) draws the theme's panel with the icon, the heading
in the accent colour, the name and the description, sliding in from the edge of the view it is nearest to.

```csharp
public AchievementBannerSkin? Skin { get; set; }
```

#### Property Value

 [AchievementBannerSkin](MicroEngine.UI.AchievementBannerSkin.md)?

## Methods

### <a id="MicroEngine_UI_AchievementBanner_Detach"></a> Detach\(\)

Stops hearing the tracker's unlocks: what shows and what waits go on to their end and nothing is added. A
scene that made the banner calls it when it leaves (<code>Exit</code>), so an unlock after that queues nothing; a
banner nobody holds any more stops by itself. Calling it again does nothing.

```csharp
public void Detach()
```

### <a id="MicroEngine_UI_AchievementBanner_DrawContent_MicroEngine_Graphics_IRenderer_MicroEngine_UI_UiContext_"></a> DrawContent\(IRenderer, UiContext\)

Draws the widget in [Bounds](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Bounds), and its children.

```csharp
protected override void DrawContent(IRenderer renderer, UiContext context)
```

#### Parameters

`renderer` [IRenderer](MicroEngine.Graphics.IRenderer.md)

`context` [UiContext](MicroEngine.UI.UiContext.md)

### <a id="MicroEngine_UI_AchievementBanner_HashState_MicroEngine_Kernel_StateHasher_"></a> HashState\(StateHasher\)

Adds the widget's state that decides what happens next (a text field's text) to the scene's state hash; nothing by default.

```csharp
protected override void HashState(StateHasher hash)
```

#### Parameters

`hash` [StateHasher](MicroEngine.Kernel.StateHasher.md)

### <a id="MicroEngine_UI_AchievementBanner_MeasureContent_MicroEngine_UI_UiContext_"></a> MeasureContent\(UiContext\)

The banner's size for the achievement that shows; nothing while none does.

```csharp
protected override Vector2 MeasureContent(UiContext context)
```

#### Parameters

`context` [UiContext](MicroEngine.UI.UiContext.md)

#### Returns

 [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

### <a id="MicroEngine_UI_AchievementBanner_Update_System_Single_"></a> Update\(float\)

Called once per update of the root, before actions are read.

```csharp
protected override void Update(float dt)
```

#### Parameters

`dt` [float](https://learn.microsoft.com/dotnet/api/system.single)

</div>

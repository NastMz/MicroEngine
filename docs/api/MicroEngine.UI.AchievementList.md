# Class AchievementList

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.UI](MicroEngine.UI.md)  
Assembly: MicroEngine.dll  
Guide: [UI widgets](../manual/ui.md)  

The list of a game's achievements: a box with a title, the count of unlocked ones, and a row per achievement with
its icon, name, description and state (unlocked ones lit, locked ones dimmed, a bar under the progressive ones,
secrets shown as a placeholder). The cursor moves with up and down and stops at the ends, and the rows scroll to
keep it in sight ([Cursor](MicroEngine.UI.AchievementList.md#MicroEngine_UI_AchievementList_Cursor), a [MenuCursor](MicroEngine.UI.MenuCursor.md)); a press on a row puts the cursor there and the
wheel moves it. By default it fills the view less a margin; give it a [Width](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Width) and a
[Height](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Height) for another size. It takes the focus. The look is the theme's, or the game's own row by
row with [RowSkin](MicroEngine.UI.AchievementList.md#MicroEngine_UI_AchievementList_RowSkin).

```csharp
public sealed class AchievementList : Widget
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[Widget](MicroEngine.UI.Widget.md) ← 
[AchievementList](MicroEngine.UI.AchievementList.md)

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

A screen over the title, closed with cancel or confirm:

```csharp
sealed class AchievementsScreen : Scene
{
    public override bool IsOverlay => true;
    public override void Enter() => Widgets.Content = new AchievementList(Game.Achievements);
    public override void Update(float dt)
    {
        if (Input.Pressed("cancel") || Input.Pressed("confirm")) Game.Scenes.Pop();
    }
    public override void Draw(IRenderer r) => r.FillRect(new RectF(0, 0, r.Width, r.Height), Color.Black.WithAlpha(0.55f));
}
```

## Constructors

### <a id="MicroEngine_UI_AchievementList__ctor_MicroEngine_Core_AchievementTracker_"></a> AchievementList\(AchievementTracker\)

A list of the achievements of <code class="paramref">tracker</code>, in catalog order.

```csharp
public AchievementList(AchievementTracker tracker)
```

#### Parameters

`tracker` [AchievementTracker](MicroEngine.Core.AchievementTracker.md)

#### Exceptions

 [ArgumentNullException](https://learn.microsoft.com/dotnet/api/system.argumentnullexception)

<code class="paramref">tracker</code> is null.

## Properties

### <a id="MicroEngine_UI_AchievementList_Cursor"></a> Cursor

The list's cursor: [Index](MicroEngine.UI.MenuCursor.md#MicroEngine_UI_MenuCursor_Index) is the highlighted achievement in catalog order and
[Moved](MicroEngine.UI.MenuCursor.md#MicroEngine_UI_MenuCursor_Moved) is raised when it moves (for a sound). It stops at the ends
([Wrap](MicroEngine.UI.MenuCursor.md#MicroEngine_UI_MenuCursor_Wrap) is off; turn it on to go round).

```csharp
public MenuCursor Cursor { get; }
```

#### Property Value

 [MenuCursor](MicroEngine.UI.MenuCursor.md)

### <a id="MicroEngine_UI_AchievementList_FirstVisible"></a> FirstVisible

The first achievement shown: the rows scroll just enough to keep the cursor in sight.

```csharp
public int FirstVisible { get; }
```

#### Property Value

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_UI_AchievementList_Focusable"></a> Focusable

Whether the widget can take the focus (false by default; buttons and text fields can).

```csharp
public override bool Focusable { get; }
```

#### Property Value

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_UI_AchievementList_LockedLabel"></a> LockedLabel

The state shown for a locked achievement without progress ("LOCKED" by default).

```csharp
public string LockedLabel { get; set; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_UI_AchievementList_RowSkin"></a> RowSkin

Draws each row in the game's own look; null (the default) draws the built-in row in the theme's colours.

```csharp
public AchievementRowSkin? RowSkin { get; set; }
```

#### Property Value

 [AchievementRowSkin](MicroEngine.UI.AchievementRowSkin.md)?

### <a id="MicroEngine_UI_AchievementList_SecretLabel"></a> SecretLabel

What stands for the name of a secret achievement ([Hidden](MicroEngine.Core.Achievement.md#MicroEngine_Core_Achievement_Hidden)) until it is unlocked ("???" by default); its description and progress are not shown.

```csharp
public string SecretLabel { get; set; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_UI_AchievementList_Selected"></a> Selected

The highlighted achievement, in catalog order.

```csharp
public int Selected { get; }
```

#### Property Value

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_UI_AchievementList_Title"></a> Title

The heading ("ACHIEVEMENTS" by default). Null counts as empty.

```csharp
public string Title { get; set; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_UI_AchievementList_UnlockedLabel"></a> UnlockedLabel

The state shown for an unlocked achievement ("UNLOCKED" by default).

```csharp
public string UnlockedLabel { get; set; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_UI_AchievementList_VisibleRows"></a> VisibleRows

How many rows fit in the list at its current size (at least one).

```csharp
public int VisibleRows { get; }
```

#### Property Value

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

## Methods

### <a id="MicroEngine_UI_AchievementList_ArrangeContent_MicroEngine_RectF_MicroEngine_UI_UiContext_"></a> ArrangeContent\(RectF, UiContext\)

Places the children within <code class="paramref">bounds</code>; nothing by default.

```csharp
protected override void ArrangeContent(RectF bounds, UiContext context)
```

#### Parameters

`bounds` [RectF](MicroEngine.RectF.md)

`context` [UiContext](MicroEngine.UI.UiContext.md)

### <a id="MicroEngine_UI_AchievementList_DrawContent_MicroEngine_Graphics_IRenderer_MicroEngine_UI_UiContext_"></a> DrawContent\(IRenderer, UiContext\)

Draws the widget in [Bounds](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Bounds), and its children.

```csharp
protected override void DrawContent(IRenderer renderer, UiContext context)
```

#### Parameters

`renderer` [IRenderer](MicroEngine.Graphics.IRenderer.md)

`context` [UiContext](MicroEngine.UI.UiContext.md)

### <a id="MicroEngine_UI_AchievementList_HashState_MicroEngine_Kernel_StateHasher_"></a> HashState\(StateHasher\)

Adds the widget's state that decides what happens next (a text field's text) to the scene's state hash; nothing by default.

```csharp
protected override void HashState(StateHasher hash)
```

#### Parameters

`hash` [StateHasher](MicroEngine.Kernel.StateHasher.md)

### <a id="MicroEngine_UI_AchievementList_MeasureContent_MicroEngine_UI_UiContext_"></a> MeasureContent\(UiContext\)

The view less a margin of 8 layout units on every side.

```csharp
protected override Vector2 MeasureContent(UiContext context)
```

#### Parameters

`context` [UiContext](MicroEngine.UI.UiContext.md)

#### Returns

 [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

### <a id="MicroEngine_UI_AchievementList_OnAction_MicroEngine_UI_UiAction_"></a> OnAction\(UiAction\)

Up and down belong to the list while its cursor can move.

```csharp
protected override bool OnAction(UiAction action)
```

#### Parameters

`action` [UiAction](MicroEngine.UI.UiAction.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_UI_AchievementList_OnPointerDown_System_Numerics_Vector2_"></a> OnPointerDown\(Vector2\)

Called when a pointer press starts on the widget (the focusable widget under the pointer, or its nearest focusable
container). <code class="paramref">position</code> is in UI units, like [Bounds](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Bounds). The widget then holds the press:
it receives the press's moves and its release wherever the pointer goes.

```csharp
protected override void OnPointerDown(Vector2 position)
```

#### Parameters

`position` [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

### <a id="MicroEngine_UI_AchievementList_OnWheel_System_Numerics_Vector2_"></a> OnWheel\(Vector2\)

A notch of the wheel moves the cursor one achievement.

```csharp
protected override bool OnWheel(Vector2 delta)
```

#### Parameters

`delta` [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_UI_AchievementList_Update_System_Single_"></a> Update\(float\)

Moves the cursor with the direction actions (opposite ones cancel out) and scrolls the rows to it.

```csharp
protected override void Update(float dt)
```

#### Parameters

`dt` [float](https://learn.microsoft.com/dotnet/api/system.single)

</div>

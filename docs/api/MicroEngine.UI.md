# Namespace MicroEngine.UI

<div data-pagefind-weight="0.3">

Widgets: labels, buttons, panels, stacks, text fields, dialogue boxes, menus, typewriter text, toasts, themes, focus and the UI input layer.

Guide: [UI widgets](../manual/ui.md)  

### Classes

 [AchievementBanner](MicroEngine.UI.AchievementBanner.md)

"Achievement unlocked" banners, one at a time: every unlock of a tracker is queued and shown for a few seconds,
sliding in from the nearest edge and out again. It reads no input and lets the pointer through, so play goes on
under it. Put it in the game's own widgets (<code>Game.Overlay</code>) and it stays up while scenes change:
<code>Overlay.Content = new Layer().Add(new AchievementBanner(Achievements), Anchor.Top, new Vector2(0, 4));</code>
The queue and its timing are [Queue](MicroEngine.UI.AchievementBanner.md#MicroEngine_UI_AchievementBanner_Queue) (a [NoticeQueue`1](MicroEngine.UI.md), part of the state hash); the look
is the theme's, or the game's own with [Skin](MicroEngine.UI.AchievementBanner.md#MicroEngine_UI_AchievementBanner_Skin). While nothing shows it takes no room and draws nothing.

 [AchievementList](MicroEngine.UI.AchievementList.md)

The list of a game's achievements: a box with a title, the count of unlocked ones, and a row per achievement with
its icon, name, description and state (unlocked ones lit, locked ones dimmed, a bar under the progressive ones,
secrets shown as a placeholder). The cursor moves with up and down and stops at the ends, and the rows scroll to
keep it in sight ([Cursor](MicroEngine.UI.AchievementList.md#MicroEngine_UI_AchievementList_Cursor), a [MenuCursor](MicroEngine.UI.MenuCursor.md)); a press on a row puts the cursor there and the
wheel moves it. By default it fills the view less a margin; give it a [Width](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Width) and a
[Height](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Height) for another size. It takes the focus. The look is the theme's, or the game's own row by
row with [RowSkin](MicroEngine.UI.AchievementList.md#MicroEngine_UI_AchievementList_RowSkin).

 [Button](MicroEngine.UI.Button.md)

A button: confirm while it has the focus, or a click (a press and release of the pointer on it), raises
[Clicked](MicroEngine.UI.Button.md#MicroEngine_UI_Button_Clicked). It takes the focus.

 [Grid](MicroEngine.UI.Grid.md)

Children in rows of [Columns](MicroEngine.UI.Grid.md#MicroEngine_UI_Grid_Columns) equal cells, left to right then top to bottom: an inventory, a level select,
a character roster, a keyboard on screen. Every cell is as large as the largest child; hidden children take no cell.
Focus moves between cells by direction, as it does anywhere in the tree.

 [Label](MicroEngine.UI.Label.md)

Text that does nothing: a heading, a value, a hint, a line of dialogue. Lines are separated by <code>\n</code>; with
[Wrap](MicroEngine.UI.Label.md#MicroEngine_UI_Label_Wrap) and a fixed [Width](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Width) the text also breaks between words to fit, and
[LinePitch](MicroEngine.UI.Label.md#MicroEngine_UI_Label_LinePitch) sets how far apart the lines are. Set [VisibleCharacters](MicroEngine.UI.Label.md#MicroEngine_UI_Label_VisibleCharacters) to reveal it a little
at a time: the lines stay where the whole text puts them.

 [Layer](MicroEngine.UI.Layer.md)

The whole UI view, with each child placed on its own: against an edge or a corner (a banner in a corner, a HUD
block), or at a point (a speech bubble over a character, a damage number, a marker that follows something in the
world). Children keep the size they measure; later children draw over earlier ones. Where no child is, the pointer
passes through to gameplay. Use it as a root's [Content](MicroEngine.UI.UiRoot.md#MicroEngine_UI_UiRoot_Content).

 [MenuCursor](MicroEngine.UI.MenuCursor.md)

The cursor of a list a scene draws itself: a title menu, a bag, a shop, a two-by-two battle menu. It keeps which
option is highlighted, moves it with the direction actions (wrapping or stopping at the ends, in one column or a
grid), chooses with confirm, lets the cursor rest on an option that cannot be chosen, and gives the first row to
show of a list longer than its box. It holds no labels and draws nothing: the scene draws its rows in its own look
and reads [Index](MicroEngine.UI.MenuCursor.md#MicroEngine_UI_MenuCursor_Index). For a menu with layout, the mouse and touch built in, use widgets instead
([Button](MicroEngine.UI.Button.md) in a [Stack](MicroEngine.UI.Stack.md), with a [ControlSkin](MicroEngine.UI.ControlSkin.md) for the look); with a cursor, the
scene maps its own pointer through [MoveTo](MicroEngine.UI.MenuCursor.md#MicroEngine_UI_MenuCursor_MoveTo_System_Int32_).

 [NoticeQueue<T\>](MicroEngine.UI.NoticeQueue\-1.md)

Notices shown one at a time: an unlock banner, a "saved" mark, a pickup line. It keeps which one shows, for how
long, how far in or out it is, and the ones waiting behind it; it holds no look and draws nothing. Advance it with
the clock of whatever shows it: a widget of the game's own widgets (<code>Game.Overlay</code>) stays up while scenes
change. <code>AchievementBanner</code> shows a game's unlocks with one.

 [Panel](MicroEngine.UI.Panel.md)

A box behind one child, with padding around it: the frame of a menu, a dialog or a HUD block.

 [PromptGlyphStyle](MicroEngine.UI.PromptGlyphStyle.md)

Colours of prompt glyphs ([PromptText](MicroEngine.UI.PromptText.md)): key caps, gamepad buttons and touch controls.

 [PromptText](MicroEngine.UI.PromptText.md)

Draws text with action prompts as glyphs: <code>"Press {attack} to swing"</code> shows a key cap with Z on a keyboard, a
green A on an Xbox pad, a × button on a PlayStation pad and the touch button's label in a ring on a phone. Text that
does not name an action is drawn as with [Draw](MicroEngine.Graphics.BitmapFont.md#MicroEngine_Graphics_BitmapFont_Draw_MicroEngine_Graphics_IRenderer_System_String_System_Numerics_Vector2_MicroEngine_Color_System_Single_). Glyphs are as tall as a line of the font.
The overloads taking a [BitmapFont](MicroEngine.Graphics.BitmapFont.md) draw the built-in font's nine-pixel glyphs; those taking any
[IFont](MicroEngine.Graphics.IFont.md) size the glyphs by the font's line height, for scalable and shaped fonts.

 [ScrollView](MicroEngine.UI.ScrollView.md)

A window onto content longer than the space it has: a long menu, a list of saves, an achievement list, the credits.
Give it a fixed [Height](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Height) (or [Width](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Width) when [Orientation](MicroEngine.UI.ScrollView.md#MicroEngine_UI_ScrollView_Orientation) is
horizontal); its content keeps the size it measures and is cut at the view's edges. It scrolls to show a widget
inside it when that widget takes the focus, with the wheel over it, and with a drag, also one that starts on a button
inside it (a finger on a phone). A thin bar on its edge shows where the window is.

 [Stack](MicroEngine.UI.Stack.md)

Children placed one after another, top to bottom or left to right, with a space between them: menus, rows of buttons, forms.

 [TextField](MicroEngine.UI.TextField.md)

One line of editable text: a name, a seed, a chat message. While it has the focus it turns the input system's text
channel on (the on-screen keyboard on a phone, the input method's candidates next to the caret), inserts what is
typed at the caret, shows what an input method is still composing, and takes the keyboard from gameplay: Backspace,
Delete, the arrows, Home and End edit, Enter submits, Escape leaves the field, Tab and the up and down keys move the
focus. Shift with the arrows, Home or End selects, as does dragging the pointer across the text; Ctrl (Command on
macOS) with A selects everything, and with C, X and V copies, cuts and pastes through the root's
[Clipboard](MicroEngine.UI.UiRoot.md#MicroEngine_UI_UiRoot_Clipboard). A gamepad edits nothing but moves the caret with left and right and submits with confirm.

 [TextLines](MicroEngine.UI.TextLines.md)

The lines of a text, as a [Label](MicroEngine.UI.Label.md) or a [TextReveal](MicroEngine.UI.TextReveal.md) gives them: a list of strings that
<code>foreach</code> walks without making anything (its enumerator is a value), so a box that draws its lines every frame
writes the obvious loop. Read through `IReadOnlyList`1` it is a list like any other.

 [TextReveal](MicroEngine.UI.TextReveal.md)

Text shown a character at a time: the typewriter of a dialogue box, a caption or a sign. It counts characters as a
reader does (a letter with its accents and marks, an emoji made of several code points or a line break is one), so
text in any script is never cut in the middle of one, and it reveals them in reading order, which a right-to-left
line shows growing from its right edge. It holds no look: a [Label](MicroEngine.UI.Label.md) reveals its text with one
([Reveal](MicroEngine.UI.Label.md#MicroEngine_UI_Label_Reveal)), and a box a game draws itself reads [Visible](MicroEngine.UI.TextReveal.md#MicroEngine_UI_TextReveal_Visible) or
[VisibleLines](MicroEngine.UI.TextReveal.md#MicroEngine_UI_TextReveal_VisibleLines). Advance it with the clock of whatever shows it (a scene's <code>dt</code>); it allocates
nothing while it runs.

 [UiActions](MicroEngine.UI.UiActions.md)

The actions engine widgets answer to. A member left null (the default) is the input map's own name for it
([Names](MicroEngine.Input.InputMap.md#MicroEngine_Input_InputMap_Names)), read at every update: a game that renames <code>confirm</code> with
[ActionNames](MicroEngine.Input.ActionNames.md) keeps working widgets, and a gameplay action that happens to be called <code>confirm</code>
never presses a button. Set a member to give the widgets an action of the game's own.

 [UiRoot](MicroEngine.UI.UiRoot.md)

Shows one widget tree in the UI view and drives it: lays [Content](MicroEngine.UI.UiRoot.md#MicroEngine_UI_UiRoot_Content) out in UI units at
[Anchor](MicroEngine.UI.UiRoot.md#MicroEngine_UI_UiRoot_Anchor), keeps the focus, moves it with the engine's direction actions, gives the focused widget confirm
and cancel, and, as the highest input layer ([UI](MicroEngine.Input.InputLayerOrder.md#MicroEngine_Input_InputLayerOrder_UI)), takes pointer presses that land on
the content and, while a text field has the focus, the keyboard. What it takes never reaches gameplay: a press on a
button is not a press in the world, and the actions it acts on are consumed ([Consume](MicroEngine.Input.InputMap.md#MicroEngine_Input_InputMap_Consume_System_String_)), so the
scene's update, which runs after the root's, does not see them. A scene has one in <code>Scene.Widgets</code>, which the engine
updates, draws and routes input to; a root can also be driven by hand ([Update](MicroEngine.UI.UiRoot.md#MicroEngine_UI_UiRoot_Update_System_Single_), [Draw](MicroEngine.UI.UiRoot.md#MicroEngine_UI_UiRoot_Draw_MicroEngine_Graphics_IRenderer_),
[Handle](MicroEngine.UI.UiRoot.md#MicroEngine_UI_UiRoot_Handle_MicroEngine_Input_InputEvent__)).

 [UiTheme](MicroEngine.UI.UiTheme.md)

Visual theme for the shared widgets so each game can keep its own identity.

 [Widget](MicroEngine.UI.Widget.md)

One element of a user interface, laid out in UI units in the UI view (window pixels divided by the presentation's UI
scale) by its [UiRoot](MicroEngine.UI.UiRoot.md): it says how large it wants to be ([Measure](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Measure_MicroEngine_UI_UiContext_)), is given its
[Bounds](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Bounds) ([Arrange](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Arrange_MicroEngine_RectF_MicroEngine_UI_UiContext_)) and draws itself there ([Draw](MicroEngine.UI.Widget.md#MicroEngine_UI_Widget_Draw_MicroEngine_Graphics_IRenderer_MicroEngine_UI_UiContext_)). Focusable widgets take the
focus, act on the engine's actions while they have it and on the pointer. Derive from it for a widget of a game's own.

### Structs

 [AchievementBannerState](MicroEngine.UI.AchievementBannerState.md)

What an unlock banner shows when it is drawn, as its skin receives it ([AchievementBannerSkin](MicroEngine.UI.AchievementBannerSkin.md)).

 [AchievementRowState](MicroEngine.UI.AchievementRowState.md)

A row of an achievement list when it is drawn, as its skin receives it ([AchievementRowSkin](MicroEngine.UI.AchievementRowSkin.md)).

 [ControlState](MicroEngine.UI.ControlState.md)

The state a control is in when it is drawn, as its skin receives it ([ControlSkin](MicroEngine.UI.ControlSkin.md)).

 [FocusChange](MicroEngine.UI.FocusChange.md)

A move of the focus, as [FocusChanged](MicroEngine.UI.UiRoot.md#MicroEngine_UI_UiRoot_FocusChanged) reports it.

 [TextLines.Enumerator](MicroEngine.UI.TextLines.Enumerator.md)

Walks the lines of a [TextLines](MicroEngine.UI.TextLines.md). A value: <code>foreach</code> makes nothing. It is also an
`IEnumerator`1` of strings, for code that keeps one in a variable of that type (which boxes it).

 [UiClip](MicroEngine.UI.UiClip.md)

A clip set by [ClipTo](MicroEngine.UI.UiContext.md#MicroEngine_UI_UiContext_ClipTo_MicroEngine_Graphics_IRenderer_MicroEngine_RectF_MicroEngine_UI_UiContext__); disposing it restores the clip that was set before.

 [UiContext](MicroEngine.UI.UiContext.md)

What widgets measure and draw with: the root's font and theme, the layout unit and the root's clock.

### Enums

 [Align](MicroEngine.UI.Align.md)

Where something is placed in the space it is given.

 [Anchor](MicroEngine.UI.Anchor.md)

A point of the UI view a [UiRoot](MicroEngine.UI.UiRoot.md) places its content at.

 [Orientation](MicroEngine.UI.Orientation.md)

The direction a [Stack](MicroEngine.UI.Stack.md) places its children in.

 [UiAction](MicroEngine.UI.UiAction.md)

What a widget is asked to do by the engine's actions ([UiActions](MicroEngine.UI.UiActions.md)): move, confirm or cancel.

 [UiSpace](MicroEngine.UI.UiSpace.md)

The view a [UiRoot](MicroEngine.UI.UiRoot.md) lives in: where its widgets are laid out and drawn, and in which units.

### Delegates

 [AchievementBannerSkin](MicroEngine.UI.AchievementBannerSkin.md)

Draws an unlock banner in the game's own look, from its <code class="paramref">state</code>: the box, the icon, the lines and
the way it comes in and goes out. Set on [Skin](MicroEngine.UI.AchievementBanner.md#MicroEngine_UI_AchievementBanner_Skin); the banner keeps its queue, its
timing and its size.

 [AchievementRowSkin](MicroEngine.UI.AchievementRowSkin.md)

Draws one row of an [AchievementList](MicroEngine.UI.AchievementList.md) in the game's own look, from its <code class="paramref">state</code>. Set on
[RowSkin](MicroEngine.UI.AchievementList.md#MicroEngine_UI_AchievementList_RowSkin); the list keeps its cursor, its window and the rows' places.

 [ControlSkin](MicroEngine.UI.ControlSkin.md)

Draws a control in the game's own look: everything the control would draw itself (a button's box and label, a
panel's box), from its <code class="paramref">state</code>. Set on one control ([Skin](MicroEngine.UI.Button.md#MicroEngine_UI_Button_Skin),
[Skin](MicroEngine.UI.Panel.md#MicroEngine_UI_Panel_Skin)) or on a theme for every control of a root ([ButtonSkin](MicroEngine.UI.UiTheme.md#MicroEngine_UI_UiTheme_ButtonSkin),
[PanelSkin](MicroEngine.UI.UiTheme.md#MicroEngine_UI_UiTheme_PanelSkin)). The control keeps its behaviour, its size and its place in the layout; the theme in
<code class="paramref">context</code> is already faded by the opacity around the control, and a colour of the skin's own goes
through [Fade](MicroEngine.UI.UiContext.md#MicroEngine_UI_UiContext_Fade_MicroEngine_Color_).

</div>

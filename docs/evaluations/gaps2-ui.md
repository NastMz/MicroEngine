# GAPS2-UI: achievements on screen, widgets above scenes, text boxes and whole-pixel effects

Second round of issue NastMz/MicroEngine#218 (DEMO-GAPS-1), on what the demos found when they adopted the pieces of
the first. Decision: [ADR 0080](../decisions/0080-achievements-on-screen-widgets-above-scenes-and-whole-pixel-effects.md).
Record: [`odd/tasks/gaps2-ui.md`](../../odd/tasks/gaps2-ui.md). Level: **Extend** the UI module, the achievements
module's presentation, `SpriteEffects` and the content tool.

## A. Need

- **Achievements.** Every game with achievements shows an unlock and lists them. The engine tracks them
  (`AchievementTracker`, `AchievementsModule`) and draws nothing. The four demos share
  `games/Shared/AchievementBanners.cs` (85 lines) and `AchievementList.cs` (112): each game constructs the banners
  with its theme, attaches them in `Configure` (a frame system at `FramePhase.PostFixed`), draws them from
  `DrawAboveScenes` and sets their top edge under its HUD (four call sites a game), and pushes the list from its
  title menu (one a game; Neon Rift adds a close action). A developer outside the repository writes the same 197
  lines.
- **A layer above scenes.** The banner must stay up while scenes change. Trail Duel's record: the engine "has no
  widget root above scenes". A "saved" mark, a network notice or a mute button have the same need.
- **Text boxes.** Trail Duel's text box puts lines 13 pixels apart; a `Label` puts them 11 (line height plus a
  unit) with no setting. `foreach (var line in reveal.VisibleLines)` allocated 32 bytes a draw (the list was an
  `IReadOnlyList<string>`, so its enumerator was boxed); a revealing label made a string per revealed character.
- **Effects.** A snapped effect whose frame is anchored on a fraction is drawn between two pixels. Trail Duel's
  `fx.sheet` has eight such strips (`flame`: (12.5, 22.5); `gale`: (31.5, 27.5); `thunder`: (10, 23.8)...). Neon
  Rift draws four of its seven effect kinds at 0.5 or 0.75 and kept its own effect actors.
- **Menus without the pointer.** Meadow Run and Trail Duel kept their menus because widget rows "would start taking
  mouse and touch".
- **Names.** Neon Rift types `"hit"`, `"hurt"`, `"shoulder"` and `"tip"` as strings; `content names` covers
  sprites, strips and clips only.

## B. Current experience

`Tracker.Unlocked += ...` and `Tracker.All` are all the engine gives. The Achievements example built a list from
labels in a scroll view (50 lines) and a banner from a panel and two tweens (20 lines) inside one scene, where it
dies with the scene; the manual told the reader to draw a banner from `DrawAboveScenes` and step it from a frame
system. `Effects.SnapToPixels` was documented as "draws them on whole pixels", which it did not for fractional
anchors.

## C. Alternatives

- **Platform overlays.** Steam, consoles and web portals draw their own toast for achievements registered with
  their services. The engine has no platform services (a stated limitation), a web or itch build has none, and the
  list screen is the game's on every platform. Not a replacement.
- **A UI library.** The engine's own widgets (ADR 0031, 0050, 0077) are the mature piece here: layout, themes,
  skins, `MenuCursor`, canvas space, state hash. An immediate-mode debug UI or a retained UI from another framework
  would bring a second look, a second input path and no determinism. Use the engine's.
- **For the layer:** `DrawAboveScenes` plus a frame system (what the demos do) gives drawing and a clock but no
  layout, no pointer, no theme, no state hash; a persistent scene does not exist in the stack model; a second
  `UiRoot` owned by the game is the smallest thing with all of them.
- **For snapping:** round at the sheet, round the corner in one step, or round position and anchor separately (see
  the ADR). Measured below.

## D. Target experience

```csharp
// Game.Load: unlock banners, for the whole game
Overlay.Space = UiSpace.Canvas;
Overlay.Theme = Ui.Theme;
Overlay.Content = new Layer().Add(new AchievementBanner(Achievements), Anchor.Top, new Vector2(0, 17));

// the screen
sealed class AchievementsScreen : Scene
{
    public override bool IsOverlay => true;
    public override void Enter() => Widgets.Content = new AchievementList(Game.Achievements);
    public override void Update(float dt) { if (Input.Pressed("cancel")) Game.Scenes.Pop(); }
    public override void Draw(IRenderer r) => r.FillRect(new RectF(0, 0, r.Width, r.Height), Color.Black.WithAlpha(0.55f));
}

// a text box as a label
new Label { Wrap = true, Width = 288, LinePitch = 13, Reveal = new TextReveal { CharactersPerSecond = 45 } };

// effects
Effects.Play(Fx("hit2"), at, scale: 0.5f);

// a menu nobody clicks
Widgets.PointerInput = false;
```

## E. Responsibility limit

The engine owns the queue and its timing, the list's cursor, window and pointer, the measuring and placing, and a
default drawing in the theme's colours. The game owns the catalog, the texts, the sound, where the banner rests,
what closes the list and what is behind it, and, when it wants, the whole drawing (skins). The engine ships no art.
`Hidden` is the one rule added to the catalog, because a list cannot hide what the catalog does not mark.

## F. Integration

- The overlay is created by `Game.CreateUi` like a scene's root (font, localization, input map, text channel), is
  an input layer ahead of the scenes' root, is drawn in the UI pass or in the canvas pass by its `Space`, is updated
  in the game's fixed step after the scenes, and is the section `engine.overlay` of the state hash once read.
- `NoticeQueue<T>`, the banner and the list are `IStateHashed` through their widgets: a rule may wait for a banner.
- A run nobody plays reads nothing from the machine for any of this.
- The banner and the list allocate nothing per frame (asserted), nor does a revealing label.
- `SpriteEffects` keeps its state hash; the scale is not part of what happens next.

## G. Trade-offs

- A default drawing is a designed component, which ADR 0050 removed. It returns under the rule of ADR 0077: the
  behaviour is the engine's and a function of the game's replaces the look. The default is the demos' own drawing,
  which already works on a 320x180 canvas and in the UI view.
- The widgets live in `MicroEngine` rather than in the achievements assembly, so a composition without the façade
  that wants them references the umbrella assembly.
- The overlay is updated after the scenes: an action it acted on was already read by them. It is for things that
  show and take the pointer, not for screens that take the keyboard.
- Corner snapping moves fractional-anchored effects by up to half a pixel for a game that had `SnapToPixels` on;
  the earlier rule stays available by name (`SpriteSnap.Position`), and the demo that depended on it asks for it.
- `Lines` as a `TextLines` breaks six shapes of earlier code (listed in the migration notes) so that the obvious
  `foreach` is free.
- `content check` gains a warning that smooth-art games do not need; it is one line per file and does not fail.

## H. Decision

**Extend.** `Game.Overlay`; `NoticeQueue<T>`, `AchievementBanner`, `AchievementList`, `Achievement.Hidden`;
`Label.LinePitch`, `TextLines`, `VisibleLine`; `UiRoot.PointerInput`; `SpriteSnap` (corner snapping by default, the
position rule by name) and a scale in `SpriteEffects`; a warning and two name groups in the content tool.

Declined: rounding anchors in the sheet (it would move every sprite and its points); a per-widget pointer switch
(`Enabled` and `BlocksPointer` exist); a rotation and a blend state per effect (no case measured); localized
catalog texts that follow a language change (the catalog is plain strings; not asked for in this round).

## I. Validation

- **The banner against the demos' file.** `tests/MicroEngine.Tests/Achievements` holds a copy of the two shared
  files, rule for rule. A queue and the copy are given the same unlocks over 2,000 updates (alone, two in one
  update, one while another shows, one on the update a banner leaves): the same unlock, the same count waiting, the
  same time and the same eased position on every update. Two games, one drawing the copy from `DrawAboveScenes` and
  one with an `AchievementBanner` in `Game.Overlay` on the canvas, are stepped 830 updates through four banners
  (short text, an icon with a description wrapping past two lines, no description, a name wider than the banner),
  at the top under a HUD row and at the bottom: every frame is the same picture, pixel for pixel.
- **The list against the demos' screen.** The copy of the screen and a scene with an `AchievementList` get the same
  keys (down past the end, up past the start, both at once, progress and an unlock while it is open): the same
  highlighted achievement and first row on every update, the same number of cursor sounds, the same picture pixel
  for pixel, with nine achievements in four rows.
- What the SDK adds is tested on its own: the banner survives `Scenes.Reset`, is hashed, lets the pointer through,
  hands its state to a skin; the list takes a press and the wheel, is hashed, hides a secret's text from the
  picture, hands rows to a skin.
- **Differences from the demos' files.** The banner's time is the same clock (one fixed step per update). The list
  is a widget, so the scene around it decides what closes it (the demos' screen consumed the closing press; a scene
  does that with `Input.Consume`). The demos' list has no pointer; the widget takes a press and the wheel unless
  the root's `PointerInput` is off.
- **Snapping, measured.** A first version rounded the position and the anchor separately. On Trail Duel it moved
  six captures of `master-battle` on `sdl` and `raylib` (`b_732` to `b_752`, the flame) and none on `sdl-software`,
  and an independent check found `catch/c_end2.png` moved on all three renderers (the aura, anchored at (12.5, 19.2)):
  nine strips of the game's `fx.sheet` are anchored on a fraction, so any battle script can move, and no rounding
  reproduces what the hardware renderers drew of a frame between two pixels. The demos' pictures are not this
  round's to change, so the earlier rule was given a name (`SpriteSnap.Position`), Trail Duel asks for it, and the
  corner rule became one rounding of the corner. Then every script of the four games was captured on the three
  renderers on `origin/main` and on the branch (table in the record): no capture differs.
- The engine test that compares `SpriteEffects` with Trail Duel's own player draw for draw asserts equality again,
  under the position rule; the corner rule is tested on its own (whole corners for fractional anchors, mirrored and
  scaled; even steps for something moving half a pixel a step, on both sides of zero).
- The four demos' test projects pass unchanged after every slice.

Not validated: the captures of CI's platforms (the stored references were not touched, and none should change); a
desktop window with a real mouse over the overlay; the banner with a shaped (right-to-left) font.

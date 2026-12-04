# 0080 — Achievements on screen, widgets above every scene, and effects on whole pixels

Status: Accepted (2026-12-04). The SDK is in Alpha: new public types and members carry no compatibility commitment.
Evidence: [GAPS2-UI](../evaluations/gaps2-ui.md). Issue NastMz/MicroEngine#218, second round. Record:
[`odd/tasks/gaps2-ui.md`](../../odd/tasks/gaps2-ui.md). Amends [ADR 0006](0006-achievements.md) (the engine now shows
achievements), [ADR 0050](0050-ui-primitives-not-components.md) and [ADR 0077](0077-interface-on-the-canvas-skins-reveal-and-cursor.md)
(two more behaviours return to the UI with a default drawing a skin replaces), and
[ADR 0076](0076-text-effects-and-frame-data-without-game-code.md) (what `SnapToPixels` means).

## Context

The demos took a second pass over the pieces of ADR 0076 and 0077 and reported what still stopped them.

- The engine tracks achievements and shows nothing. Every game with achievements writes a queue of unlock banners
  and a list screen: the four demos share 197 lines for them (`games/Shared/AchievementBanners.cs`,
  `AchievementList.cs`), the last two files of that folder. The banners must stay up while scenes change, so they
  cannot be widgets of a scene; the demos draw them from `Game.DrawAboveScenes` and step them from a frame system.
  The engine had no widget root above scenes.
- A `Label` put its lines 11 pixels apart and Trail Duel's text box 13, so the box could not be a label. `foreach`
  over `TextReveal.VisibleLines` boxed an enumerator on every draw, and a revealing label made one string per
  revealed character.
- `SpriteEffects.SnapToPixels` rounded the position and then subtracted the frame's anchor. A frame anchored on a
  half pixel (a pivot of (0.5, 0.75) on a 25x30 cell is (12.5, 22.5)) stayed between two pixels, and rasterizers
  disagree about which pixel each texel lands on: frames of a scripted battle differed between machines.
- Two games left their menus on their own drawing because rows made of widgets would start taking the mouse and
  touch. Neon Rift kept its own effect actors because four of its seven effect kinds are drawn at 0.5 or 0.75, and
  types the names of its sheet's points and boxes as strings.

## Decision

- **The game has a widget root of its own, above every scene.** `Game.Overlay` is a `UiRoot` created the first time
  it is read. It is drawn after every scene and their transition (in the UI view, or with `UiSpace.Canvas` in the
  canvas after `DrawAboveScenes`: inside `Game.PostProcess`, outside a scene's own chain, and in either space inside
  `ScreenPostProcess`), updated once per update with the step's length, after the scenes and the game's `FixedUpdate`
  systems and before the `PostFixed` systems the game added (it shares the engine's system that ends the update's
  input, which is registered before the game's; an unlock raised from a `PostFixed` system starts counting one
  update later, as it does in the demos' file when their banner system runs first), offered pointer events before any
  scene's root, counted by `GameViews.PointerOnUi`, and
  hashed as the section `engine.overlay` once the game uses it. It takes no focus by itself. It is a general layer,
  not an achievements mechanism: whatever belongs to the game rather than to a scene goes there.
- **Achievements have an interface in the SDK: behaviour, plus a default drawing a skin replaces.**
  `NoticeQueue<T>` is the banner queue without a look (which notice shows, its time, how far in it is, the ones
  waiting, a state hash). `AchievementBanner` is a widget that feeds one from a tracker's `Unlocked`, measures the
  demos' banner and draws it in the theme's colours, or hands its state to an `AchievementBannerSkin`.
  The banner listens to the tracker through a weak reference and has `Detach()`: the tracker lives as long as the
  game and must not keep a banner a scene made. `NoticeQueue<T>.MaxPending` bounds how many wait (a hundred unlocks
  in one update are 340 seconds of banners otherwise); notices beyond it are dropped and counted.
  `AchievementList` is a widget with a `MenuCursor`, a scrolling window, the pointer and the wheel, drawing the
  demos' rows or handing each row's state to an `AchievementRowSkin`. This is the rule of ADR 0077 for buttons
  applied to two more components: the behaviour is the engine's, the look is the theme's or the game's. The widgets
  live in the `MicroEngine` assembly, which already references both the UI and the achievements; neither of those
  references the other.
- **An achievement can be a secret.** `Achievement.Hidden` is tracked, saved and announced like any other; the list
  shows a placeholder for its name and nothing of its description or progress until it is unlocked, and tells a row
  skin so (`AchievementRowState.Secret`).
- **A label has a line pitch, and lines are walked and revealed without garbage.** `Label.LinePitch` is the distance
  between line tops, whole pixels on the canvas (a half up); zero or less is no pitch. `Lines` and `VisibleLines` are
  `TextLines`, an `IReadOnlyList<string>` whose enumerator is a value that is also an `IEnumerator<string>`.
  `VisibleLine(i)` is what shows of a line as a span; a label draws from it, so the string per revealed character is
  gone. The property keeps its name and changes its type, rather than staying an interface beside a second,
  allocation-free member: a new developer writes `foreach (var line in label.Lines)`, and that loop must be the free
  one; with two members the obvious one would stay the wrong one for ever. The price is paid once, by code that let
  the compiler infer a common type with another list (below).
- **A root can leave the pointer alone.** `UiRoot.PointerInput` (true by default) turns the mouse, touch and the
  wheel off for a whole root; `Contains` is then false, so `PointerOnUi` is too.
- **Snapping means the frame's corner is on a whole pixel, and the earlier rule keeps a name.**
  `SpriteEffects.Snap` is a `SpriteSnap`: `None`, `Corner` or `Position`. `Corner` rounds the corner of the frame as
  it is drawn (mirrored, scaled) once, a half up: `floor(position - anchor + 0.5)`. `Position` is the rule before this
  decision, bit for bit: the position rounded to the even pixel on a half, the anchor subtracted as it is.
  `SnapToPixels = true` asks for `Corner` (the right default for a new game) and stays as the short form. The sheet is
  not changed: an anchor on a fraction is right for smooth art and for the points and boxes measured from it.
  `microengine content check` warns about such anchors, once per file, and names the whole anchor that draws what
  `Corner` draws (`ceil(anchor - 0.5)`).
- **No demo picture changes.** Trail Duel, the one game that snaps its effects, asks for `SpriteSnap.Position` (nine
  strips of its `fx.sheet` are anchored on a fraction, and its pictures are recorded per platform). A later pass of
  that game moves it to `Corner` and records its references again.
- **Only `SpriteEffects` snaps.** `SortedRenderer`, `IRenderer.Draw` and tile layers have no snapping option
  (cameras have `PixelSnap`, fonts `FontOptions.SnapToPixels`, canvas widgets their own rounding); the manual and the
  limits page say so, and that effects round in the coordinates they are drawn in.
- **An effect has a scale**, one number for both axes, around its anchor.
- **`microengine content names` writes the names of a sheet's points and boxes.** Generated identifiers keep letters
  and digits of any alphabet, and a name every class has (`Equals`, `ToString`...) takes a number instead of hiding
  it.

## Alternatives

- **Achievements: keep them a few widgets of the game's own** (the state before, ADR 0050). The same 197 lines in
  every game, and no place above scenes to put them. Declined.
- **A banner scene or a special case in the scene manager.** A scene is replaced with the stack; a special case
  serves one component. The overlay root costs the same and serves every notice.
- **Only `NoticeQueue<T>` and no widgets.** The queue is 40 lines; the measuring, wrapping, sliding and the list's
  rows, window and pointer are the other 150, and every game would write them again. Declined.
- **A designed banner and list without skins.** That is what ADR 0050 removed. The default drawing is the demos',
  in the theme's colours, and one property replaces it.
- **Round the anchor when the sheet is read.** It would change where every sprite of that frame is drawn, snapped or
  not, and its points and boxes. Declined; the warning tells the author instead.
- **Round the position and the anchor separately, each half up** (the first version of this decision). It kept every
  whole-anchored frame where the earlier rule drew it, but it still moved pictures (a second Trail Duel script, on
  every renderer), mixed two roundings (the position to even, the anchor up), and something moving half a pixel a
  step advanced unevenly. Once the earlier rule has a name of its own there is nothing left to stay compatible with:
  one rounding of the corner is the simplest rule to state and to reproduce in a game's own draws.
- **Keep `Lines` an `IReadOnlyList<string>` and add a second member for the free walk.** Every earlier program
  compiles, and every new one that writes the obvious `foreach` allocates. Declined; the SDK is in Alpha, and the
  breaks are listed.
- **Pointer input per widget.** `Enabled` and `BlocksPointer` already say what one widget takes; what stopped two
  games was the whole menu. One switch on the root.

## Consequences

- A game gets unlock banners with one line of `Load` and a list screen with a scene of a few lines, and restyles
  both. `games/Shared` can be deleted by the demos' next pass.
- No picture of the four demos changes: every script of each, on `sdl`, `raylib` and `sdl-software`, gives the same
  captures as before this decision. A game outside the repository that set `SnapToPixels` sees the corner rule: the
  same picture for whole anchors (but for positions exactly on a half, which go up instead of to the even pixel), and
  a move of up to half a pixel for anchors on a fraction; `Effects.Snap = SpriteSnap.Position` keeps its earlier
  pictures.
- `content check` reports a warning for Trail Duel's `fx/fx.sheet` and Neon Rift's `sprites.sheet`; warnings do not
  fail the check.
- `content names --check` reports a game whose sheets carry points or boxes as out of date until it is run again.
- `Lines` and `VisibleLines` changed type. Indexing, counting, `foreach`, LINQ, assigning or passing as the
  interface, and `GetEnumerator()` kept in an `IEnumerator<string>` or a `using` compile as before. Six shapes do
  not: a conditional, `??`, an implicitly typed array or a switch expression that mixes them with another list and
  no declared type; `var lines = label.Lines; lines = otherList;`; and `(string[])reveal.Lines`. `is string[]` and
  `is IList<string>` are now always false. A label's `Lines` is a new list after each layout (a kept one holds the
  earlier lines, as the array did); `VisibleLines` is updated in place, as before.
- Generated names change for files with letters outside ASCII and for names equal to a member of `object`.

## Not decided here

- Localized achievement texts that follow a language changed at run time, and unlock timestamps.
- A rotation or a blend state per effect.
- Why additive shapes are drawn differently by the SDL software renderer (seen again in this round, reported).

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
  canvas after `DrawAboveScenes`, inside the canvas's post-processing), updated once per update after the scenes
  with the step's length, offered pointer events before any scene's root, counted by `GameViews.PointerOnUi`, and
  hashed as the section `engine.overlay` once the game uses it. It takes no focus by itself. It is a general layer,
  not an achievements mechanism: whatever belongs to the game rather than to a scene goes there.
- **Achievements have an interface in the SDK: behaviour, plus a default drawing a skin replaces.**
  `NoticeQueue<T>` is the banner queue without a look (which notice shows, its time, how far in it is, the ones
  waiting, a state hash). `AchievementBanner` is a widget that feeds one from a tracker's `Unlocked`, measures the
  demos' banner and draws it in the theme's colours, or hands its state to an `AchievementBannerSkin`.
  `AchievementList` is a widget with a `MenuCursor`, a scrolling window, the pointer and the wheel, drawing the
  demos' rows or handing each row's state to an `AchievementRowSkin`. This is the rule of ADR 0077 for buttons
  applied to two more components: the behaviour is the engine's, the look is the theme's or the game's. The widgets
  live in the `MicroEngine` assembly, which already references both the UI and the achievements; neither of those
  references the other.
- **An achievement can be a secret.** `Achievement.Hidden` is tracked, saved and announced like any other; the list
  shows a placeholder for its name and nothing of its description or progress until it is unlocked, and tells a row
  skin so (`AchievementRowState.Secret`).
- **A label has a line pitch, and lines are walked and revealed without garbage.** `Label.LinePitch` is the distance
  between line tops, whole pixels on the canvas. `Lines` and `VisibleLines` are `TextLines`, an
  `IReadOnlyList<string>` with a value enumerator. `VisibleLine(i)` is what shows of a line as a span; a label draws
  from it, so the string per revealed character is gone.
- **A root can leave the pointer alone.** `UiRoot.PointerInput` (true by default) turns the mouse, touch and the
  wheel off for a whole root; `Contains` is then false, so `PointerOnUi` is too.
- **Snapping means the frame's corner is on a whole pixel.** With `SnapToPixels`, `SpriteEffects` rounds the
  position (as before) and the distance from the frame's corner to its anchor, after mirroring and scaling, a half
  rounding up. Frames with a whole anchor are drawn exactly where they were; a frame with a fractional anchor moves
  by at most half a pixel. The sheet is not changed: an anchor on a fraction is right for smooth art and for the
  points and boxes measured from it. `microengine content check` warns about such anchors, once per file.
- **An effect has a scale**, one number for both axes, around its anchor.
- **`microengine content names` writes the names of a sheet's points and boxes.**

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
- **Round the corner (`position - anchor`) in one step.** With the rounding .NET uses (half to even) it moves frames
  with a whole anchor whose position is on a half, and makes a moving effect step two pixels and then none. Rounding
  the two terms separately keeps every whole-anchored frame where it was.
- **Pointer input per widget.** `Enabled` and `BlocksPointer` already say what one widget takes; what stopped two
  games was the whole menu. One switch on the root.

## Consequences

- A game gets unlock banners with one line of `Load` and a list screen with a scene of a few lines, and restyles
  both. `games/Shared` can be deleted by the demos' next pass.
- Pictures change only for snapped effects whose frames have a fractional anchor. On the machine that measured it,
  the hardware renderers moved in six captures of Trail Duel's `master-battle` script and the software renderer in
  none; stored references for those frames are recorded again where they differ.
- `content check` reports a warning for Trail Duel's `fx/fx.sheet` and Neon Rift's `sprites.sheet`; warnings do not
  fail the check.
- `content names --check` reports a game whose sheets carry points or boxes as out of date until it is run again.
- `Lines` and `VisibleLines` changed type (source compatible through `IReadOnlyList<string>`).

## Not decided here

- Localized achievement texts that follow a language changed at run time, and unlock timestamps.
- A rotation or a blend state per effect.
- Why additive shapes are drawn differently by the SDL software renderer (seen again in this round, reported).

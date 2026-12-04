# GAPS2-UI: achievements on screen, widgets above scenes, text boxes and whole-pixel effects

Objective: a developer outside the repository shows unlock banners with one line and an achievements screen with a
few, restyles both, writes a text box as a label, and gets one-shot effects on whole pixels at any scale. Second round
of issue NastMz/MicroEngine#218. Branch `feat/gaps2-ui` (based on `282a6f32`). Delivery: one pull request, six commits
(about 2,400 authored lines before the docs slice, generated API pages apart; `ask-on-risk`, the owner decides the
slices). Test runner: `dotnet test tests/MicroEngine.Tests -c Release`, `dotnet test tests/MicroEngine.Cli.Tests -c
Release`, `dotnet test tests/Samples.Tests -c Release`, and the four demos' projects.
Evaluation: [`docs/evaluations/gaps2-ui.md`](../../docs/evaluations/gaps2-ui.md).
Decision: [ADR 0080](../../docs/decisions/0080-achievements-on-screen-widgets-above-scenes-and-whole-pixel-effects.md).

## Specs

- S1 "The SDK has no achievements interface. The engine tracks achievements [...] and shows nothing. All four demos
  still share `games/Shared/AchievementList.cs` (a scrollable list screen) and `games/Shared/AchievementBanners.cs`
  (a queue of unlock banners shown one at a time over whatever scene is running) — 197 lines that every game with
  achievements must write". The behaviour without a look (the banner queue; the list model with unlocked, locked and
  hidden entries, progress, cursor and scroll window through `MenuCursor`) plus a default drawing a skin replaces.
  "A game should get unlock banners with one line and a list screen with a few, and restyle both."
- S2 "This needs something that draws and updates ABOVE scenes [...] add the smallest general mechanism (a game-level
  `UiRoot`/overlay list drawn after the scene stack, in the UI view or on the canvas), not an achievements special
  case."
- S3 Proof without editing the demos: "tests that drive the SDK's banner queue and list beside a compiled copy of the
  two shared files' logic with the same unlock sequences and inputs and get the same visible unlock on every update
  and the same cursor and scroll window", and `AchievementsExample` uses the new pieces.
- S4 "`Label` has no line pitch: Trail Duel's text box puts lines 13 px apart and a `Label`'s are 11 [...] Add line
  spacing (a pitch in pixels or a multiplier; whole pixels on a canvas root), for `Label`, `Label.Reveal` and wrapped
  text alike."
- S5 "`foreach` over `TextReveal.VisibleLines` allocates 32 bytes a draw (a boxed enumerator) [...] give it a struct
  enumerator or a span/indexable shape so the obvious loop is free; and [...] remove the one string per newly revealed
  character that `Label` still makes [...]: a revealing label must allocate 0 bytes per frame and per revealed
  character, asserted with `GC.GetAllocatedBytesForCurrentThread`."
- S6 "`SnapToPixels` rounds the position and then subtracts a fractional origin [...] make snapping mean "the
  sprite's top-left texel lands on a whole pixel" (snap position minus origin, not position), for flipped and scaled
  draws too." Compare Trail Duel's `master-battle` captures before and after on `sdl`, `raylib` and `sdl-software`,
  list the frames that change, look at one pair, say the CI references need recording again
  (`web/tests/reference/**` is not touched); weigh a fix at the sheet; "a warning in `content check` for a pivot that
  gives a fractional origin is cheap and useful either way."
- S7 "Decide whether a `UiRoot` needs a switch for pointer input (keyboard and pad only), so a game can use widgets
  for a menu that was never meant to be clicked".
- S8 "`SpriteEffects.Play` has no scale: four of the game's seven effect kinds are drawn at 0.5 or 0.75 [...] Add a
  scale to a played effect (it interacts with your item 4: snapping of a scaled draw)."
- S9 "`content names` writes no constants for a sheet's named points and boxes, so a game types their names as
  strings: generate them".
- S10 Report only: "with `Scene.PostProcess` scanlines at `Phase = 0.5`, captures are identical on `sdl` and `raylib`
  but 25 of 40 differ on `sdl-software` (additive glow shapes, up to 21/255) [...] if you pass near that code and see
  the cause, note it in your report."
- S11 `games/**` is read only; the four demos' test projects keep passing and their captures stay as on main except
  for what S6 declares.

## Tasks

| Task | Specs | Route | Status | Commit / evidence |
| --- | --- | --- | --- | --- |
| T1 `Label.LinePitch`, `TextLines`, `VisibleLine` | S4 S5 | inline | done | `f028a417` (first writer); suites green after it |
| T2 `Game.Overlay`, `UiRoot.PointerInput` | S2 S7 | inline | done | `3eebf86e` (first writer) |
| T3 `NoticeQueue<T>`, `AchievementBanner`, `AchievementList`, `Achievement.Hidden`, tests beside a copy of the shared files, `AchievementsExample`, manual | S1 S3 | inline | done | `b9e9090b`; first run 3 failed (the tests' own counts, L3), then green |
| T4 `SpriteEffects`: corner snapping and a scale | S6 S8 | inline | done | `bbc561a1`; RED 3 tests with the new lines taken out, GREEN after |
| T5 `content check` warning, `content names` points and boxes | S6 S9 | inline | done | `ac1b70e6`; RED 2 tests, GREEN 43 passed, 1 skipped |
| T6 Manual (`ui.md`), release notes, migrations, limits, API pages, evaluation, ADR 0080, this record | all | inline | done | this commit |

## Log

- L1 (2026-12-04) The request, verbatim: the brief of the unit, items 1 to 5 and the three later findings (a) to (c),
  quoted in the specs above from "The SDK has no achievements interface" to "`sdl-software` belongs in every capture
  comparison you make for item 4". The unit was taken over from a first writer that was interrupted after T1 and T2
  were committed and T3 was written and not committed.
- L2 Call sites read in the four games: each constructs the banners with its theme, attaches them in `Configure` (a
  frame system at `FramePhase.PostFixed`, once per fixed step), draws them from `DrawAboveScenes`, sets `Top` under
  its HUD, and pushes `DemoKit.AchievementList` from its title scene (Neon Rift passes close actions). The overlay is
  updated at the same cadence, which is why the pixel comparison holds.
- L3 The takeover found three failing tests in the uncommitted work, all in the tests' own numbers: four banners need
  about 818 updates and the loop ran 760 (now 830); four rows fit a 320x180 canvas and the test expected five.
- L4 Rounding of the anchor, measured (`master-battle`, `TRAIL_DEBUG=trainer`, 81 captures, baseline `origin/main`
  built from `git archive`):

  | Renderer | Half up | Half down |
  | --- | --- | --- |
  | `sdl` | 6 change: `b_732`, `b_736`, `b_740`, `b_744`, `b_748`, `b_752` | 2 change slightly (`b_736`, `b_740`) |
  | `raylib` | the same 6 | the same 2 |
  | `sdl-software` | 0 | the same 6 |

  All changes lie inside the `flame` effect (anchor (12.5, 22.5)). Half up was kept: the software picture is
  untouched and the hardware one agrees with it. The pair `b_740` was looked at: the flame moves one canvas pixel.
  The stored references of CI for those six frames need recording again wherever CI's renderer drew them as this
  machine's hardware did; that was not run here and `web/tests/reference/**` was not touched.
- L5 A fix at the sheet was weighed and declined: rounding an anchor when the sheet is read moves every sprite of the
  frame, snapped or not, and the points and boxes measured from it. `content check` warns instead: today for
  `games/TrailDuel/Content/fx/fx.sheet` (80 frames) and `games/NeonRift/Content/sprites.sheet` (3 frames).
- L6 The brief's surfaces `src/MicroEngine.Cli/Content/**` and `src/MicroEngine/Assets/**` do not exist; the content
  tool is `src/MicroEngine.Cli/Content.cs`, which was edited.
- L7 After the merge of Neon Rift's second pass (its sheet has points and boxes), `content names --check` and the test
  `The_repositorys_content_passes_the_check_and_its_generated_names_are_current` report
  `games/NeonRift/Art/GameContent.g.cs` out of date until `microengine content names` is run there (`games/**` is not
  this unit's).
- L8 S10, seen and not fixed: on `sdl-software` Trail Duel's additive glow circles are drawn as opaque discs with no
  post-process chain involved, and its baseline differs from `sdl` in all 81 captures. The cause is therefore in how
  the software renderer blends additive shapes (geometry), not in the scanlines; the code was not read further.
  `sdl` and `raylib` baselines also differ in 18 captures (`b_700` to `b_772`), before this work.
- L9 Not verified: CI's captures on its platforms; a real mouse over the overlay in a desktop window; the site's own
  checks beyond snippets and API generation. The branch is not rebased on `origin/main` (six commits ahead, Meadow
  Run only).
- L10 Final totals are in the closing report of the unit.

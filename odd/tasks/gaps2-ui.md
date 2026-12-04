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
  for what S6 declares. Rewritten by L11: no capture of any demo changes; two files under `games/` are edited (the
  line where Trail Duel turns snapping on, and Neon Rift's generated names file).
- S12 (L11, B1) "Keep corner snapping as the engine's rule (it is the right default for a new game), and give the old
  behaviour a name a game can ask for [...] one mechanism for every snapped draw." "Proof required: every Trail Duel
  script, each with the start variables it needs [...], on `sdl`, `raylib` and `sdl-software`, base 282a6f32 against
  the branch: 0 captures differ. Same for the other three games".
- S13 (L11, M1) "`TextLines` is not source compatible as ADR 0080 and the migration note say [...] Reduce the break
  where it is cheap [...] and whatever stays broken is listed exactly in the migration notes and the ADR, the
  live-object semantics included."
- S14 (L11, minors) m3 one rounding of the corner, `floor(x + 0.5)`, the position rule bit for bit as before; m4 the
  check suggests the anchor that draws what corner snapping draws; m5 state that only `SpriteEffects` snaps, in
  world units; m6 the overlay's place in the update and against the three post-processing chains, exact; m7 a banner
  a scene made is not kept by the tracker, the example fixed; m8 a pitch of zero is refused, a half rounds up; m9
  names equal to members of `object` and names outside ASCII; m10 the tour's capture shows the buttons, the secret
  row and the own look; m12 a cap on the queue if small.

## Tasks

| Task | Specs | Route | Status | Commit / evidence |
| --- | --- | --- | --- | --- |
| T1 `Label.LinePitch`, `TextLines`, `VisibleLine` | S4 S5 | inline | done | `f028a417` (first writer); suites green after it |
| T2 `Game.Overlay`, `UiRoot.PointerInput` | S2 S7 | inline | done | `3eebf86e` (first writer) |
| T3 `NoticeQueue<T>`, `AchievementBanner`, `AchievementList`, `Achievement.Hidden`, tests beside a copy of the shared files, `AchievementsExample`, manual | S1 S3 | inline | done | `b9e9090b`; first run 3 failed (the tests' own counts, L3), then green |
| T4 `SpriteEffects`: corner snapping and a scale | S6 S8 | inline | done | `bbc561a1`; RED 3 tests with the new lines taken out, GREEN after |
| T5 `content check` warning, `content names` points and boxes | S6 S9 | inline | done | `ac1b70e6`; RED 2 tests, GREEN 43 passed, 1 skipped |
| T6 Manual (`ui.md`), release notes, migrations, limits, API pages, evaluation, ADR 0080, this record | all | inline | done | `9d19f6e0` |
| T7 Correction batch: `SpriteSnap`, `TextLines` enumerator and snapshot lists, pitch, weak banner feed and `Detach`, `MaxPending`, identifiers, the check's suggestion, the example's layout and tour, docs; `origin/main` merged, Neon Rift's names regenerated | S12 S13 S14 | inline | done | this commit; failing-first evidence in L12 |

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
- L11 (2026-12-04) Correction batch from the integrator after an independent verification, quoted in S12 to S14:
  "B1 (blocker). The snapping change moves more demo pictures than declared: besides the six `master-battle` frames,
  `catch/c_end2.png` changes [...] on all THREE backends [...] Decision (mine, as integrator): the demos' pictures
  must not change in an engine unit." "M1 (major). `TextLines` is not source compatible [...]" and the minors m3 to
  m12. It supersedes L4's conclusion (half up on the anchor) and L7 (the names file is regenerated here).
- L12 What changed, with the failing run seen first:
  - B1/m3: `SpriteSnap { None, Corner, Position }` and `SpriteEffects.Snap`; `SnapToPixels` is `Snap != None` and
    setting it true asks for `Corner`. Corner is `floor(position - anchor + 0.5)`; Position is the code of the base
    commit. The name is `SpriteSnap` and not `PixelSnap` because `Camera2D.PixelSnap` and `UiContext.PixelSnap` are
    properties of that name. Tests rewritten first: 36 compile errors (no `SpriteSnap`), then 11 of 11 green; the
    comparison with Trail Duel's own player asserts equality again under `Position`.
    `games/TrailDuel/Scenes/BattleScene.cs`: `Effects.Snap = SpriteSnap.Position`, with the reason.
  - M1: kept `TextLines` as the type of `Lines` (the obvious `foreach` must be the free one; a second member would
    leave the obvious one allocating for good). Reduced: its enumerator is an `IEnumerator<string>` (the probe's cases
    A and B compile); a label's `Lines` is a new list per layout, so a kept one holds the earlier lines as the array
    did. The verifier's `Compat.cs` goes from 8 errors to 6 (C, D, E, F, J, L), listed in the migration notes with
    their one-line fixes; `is string[]` and `is IList<string>` are stated as always false. Red: 3 compile errors, then,
    with the old behaviour put back for a run, `Lines_held_from_before_a_text_change_are_the_lines_of_then` failed.
  - m8: red 2 tests (`A_pitch_that_would_put_every_line_on_one_row_is_no_pitch`, the half-up case), then green.
  - m7/m12: `AchievementBanner` listens through a weak reference and has `Detach()`; `NoticeQueue<T>.MaxPending`
    and `Dropped`. Red: 20 compile errors for the new members; the leak itself was the verifier's observation (5 of
    5 alive), and the test with weak references passes after. The example's test failed first on
    `Queue.Pending` after the scene left.
  - m4/m9: red 2 CLI tests (the suggestion for an anchor at 23.8; names `Equals`, `ToString`... and letters outside
    ASCII), then green.
  - m6: documentation only. The overlay is updated in the engine's `PostFixed` system that ends the update's input,
    which is registered before the game's `PostFixed` systems; moving it after them would put it after the input of
    the update is cleared. The demos' banners are stepped by a `PostFixed` system of their own, so an unlock raised
    by a later `PostFixed` system waits an update there too; unlocks from scenes and `FixedUpdate` systems behave the
    same in both. `Game.RenderViews` confirms the verifier's reading of the chains.
  - m5: stated in the manual and the limits page. Nothing else snaps sprites: `SortedRenderer` and `IRenderer.Draw`
    have no option.
  - m10: the banner rests over the heading bar, the list shows its four rows, and the tour takes two captures
    (`23-achievements.png`, `23-achievements-own.png`; later steps moved 80 updates). Both were looked at; the other
    50 captures of the tour are byte-identical to the verifier's run.
- L13 Captures, every script of the four games with the start its test or the scenario map gives, base `origin/main`
  (`a65046f4`, built from `git archive`; it differs from `282a6f32` only in Meadow Run, Neon Rift and their tests)
  against the branch:

  | Game | Scripts | `sdl` | `raylib` | `sdl-software` |
  | --- | --- | --- | --- | --- |
  | CourtyardKey | 12 | 43 compared, 0 differ | 43 compared, 0 differ | 43 compared, 0 differ |
  | MeadowRun | 9 | 44 compared, 0 differ | 44 compared, 0 differ | 44 compared, 0 differ |
  | NeonRift | 7 | 67 compared, 0 differ | 67 compared, 0 differ | 67 compared, 0 differ |
  | TrailDuel | 8 | 118 compared, 0 differ | 118 compared, 0 differ | 118 compared, 0 differ |

  816 captures compared byte for byte; 0 differ.

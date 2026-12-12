# exact-flow: one rule for seconds, and Trail Duel on corner snapping

Objective: `Wait.Seconds` and tweens in seconds count by the exact rule that timers and state machines follow; Trail
Duel's battle effects snap by corner; every recorded reference that changes is recorded again.
Branch `feat/exact-waits-and-tweens`; delivery `single-pr` unless the count passes the budget; runner `dotnet test`.

## Specs

- S1 "Si recompila y ejecutas las pruebas": the Box2D native library is rebuilt for this machine and the Box2D tests,
  the PhysicsPlayground tests and its tour are run.
- S2 "tienes permiso de regrabar el tema de Trail Duel": Trail Duel moves from `SpriteSnap.Position` to
  `SpriteSnap.Corner` and its references are recorded again.
- S3 "lo de Wait Seconds [...] al ser tan inexacto, el único motivo para mantenerlo finalmente es perder los guiones.
  Pues regrabémoslo [...] ¿para qué vamos a mantener algo que solo esté soportado por infraestructura vieja?":
  `Wait.Seconds` and the length and delay of a tween in seconds follow `StepCount.Exact` (1 s at 60 updates a second
  is 60 updates, a 0.9 s tween 54). The single-precision counting is not kept as an option of these pieces.
  Assumption: `StepCount.CountedDown`, `SummedTo` and `SummedPast` stay, as counts of loops a game writes by hand;
  `Timers(TimeCounting.Summed)` and `StateMachine.SummedTime` are not part of this request and stay.
- S4 (from S2 and S3) Every recorded thing that depends on the changed updates is recorded again and looked at: the
  demos' test pins, the input scripts where a press or a capture no longer lands where its comment says, and the
  visual references of each system (`web/tests/reference/*.json`).
- S5 Documentation states one rule: the manual, the limits page, the comments, the release notes and the migration
  notes; a decision record for the change of ADR 0074 and 0079.
- S6 (L9) "Si, pásalo": Neon Rift moves from `SpriteSnap.Position` to `SpriteSnap.Corner` too, and is recorded again
  where a capture changes.

## Tasks

| ID | Task | Specs | Route | Status | Evidence |
| --- | --- | --- | --- | --- | --- |
| T1 | Box2D native rebuilt and checked | S1 | inline | done | L2 |
| T2 | Waits and tweens on the exact clock, engine tests | S3 | inline | done | L3, L4; first commit of the branch |
| T3 | Trail Duel on corner snapping | S2 | inline | done | L5; second commit |
| T4 | Demo and sample tests, scripts looked at | S4 | inline | done | L5, L6; second commit |
| T5 | Documentation and ADR | S5 | inline | done | ADR 0081; first commit |
| T6 | References of Windows recorded here | S4 | inline | done | L7; second commit |
| T7 | References of Linux, macOS, iOS and Android from CI runs | S4 | inline | done | L8, L11; third and fourth commits, Android in fix/android-references |
| T8 | Neon Rift on corner snapping | S6 | inline | done | L9 |

## Log

- L1 (2026-12-05) The owner's request, verbatim: "Si recompila y ejecutas las pruebas, tienes permiso de regrabar el
  tema de Trail Duel. Y bueno, lo de Wait Seconds me tiene pensando, o sea, me genera duda, porque al ser tan inexacto,
  el único motivo para mantenerlo finalmente es perder los guiones. Pues regrabémoslo, marica, porque es que ¿para qué
  vamos a mantener algo que solo esté soportado por infraestructura vieja? Pues no le veo sentido."
- L2 (2026-12-05) T1. The native in `artifacts/box2d/win-x64` was of 11 November (layer api 1) and its key did not
  match the sources; `build.sh win-x64` rebuilt it (layer api 7, MSVC 18.12.1, self-test: all checks passed).
  `MicroEngine.Physics.Box2D.Tests` 336 pass; the six PhysicsPlayground tests of `Samples.Tests`, which were the six
  skipped ones of earlier runs, pass; the tour ran twice hidden, 13 captures, identical between runs, two looked at.
  The claim "the native is not built on this machine" of the samples pass came from a writer's worktree, where the
  ignored `artifacts/` folder does not exist.
- L3 (2026-12-05) T2, design. `CoroutineRunner` keeps one `StepClock` and a wait holds the clock's time when it was
  yielded and the seconds meant; a tween in seconds keeps a `StepClock` of its own (it has two clocks, a pause and a
  delay), counts its delay and its length with the comparison a timer makes, and `Elapsed` is the time played on that
  clock (updates times the step) instead of a single-precision sum. Tweens in updates are unchanged. The kernel's
  internals are visible to the `MicroEngine` assembly, which ships in the same package. The code was written before
  its tests were changed: the five tests that pinned the old counts failed first (the only failures of 1,758), were
  rewritten to pin the exact rule, and pass.
- L4 (2026-12-05) T2, evidence. `MicroEngine.Tests` 1,757 pass, 1 skipped, as before the change. Build of the
  solution: 0 warnings. `docs/api` regenerated (five pages change); the snippets check passes (276 blocks).
- L5 (2026-12-05) T3 and T4, tests. With both changes eight demo tests failed, none of the samples' (134 pass) and
  none of Meadow Run's (74) or Neon Rift's (86). Trail Duel: the five recorded timelines; the events are the same and
  in the same order, on earlier updates (the showcase's moves start 2 to 10 updates earlier and its window of 2,400
  updates now holds one more hit: 55 events for 54); counts, hashes and landmarks recorded again, 143 pass.
  Courtyard Key: the two fade pins (same updates, 1..30 and 2..37; the values are `played / seconds` on the exact
  clock, so their bits differ) recorded again; and `DungeonRunTests` threw on a destroyed entity: the boss's death is
  twelve waits of 0.15 s, 9 updates each where they were 10, so the heart container appeared while the hero stood on
  it and was taken before the test walked to it. The test now walks only when the container is still there; the game
  is unchanged. 80 pass.
- L6 (2026-12-05) T4, captures. Every script of the four games, plain and with its start variables, on `main`
  (worktree at 850f315a) and on the branch: Trail Duel 20 of 202 differ, all in `master-battle` with its variables;
  Courtyard Key 3 of 68 (`opening`); Meadow Run 0 of 78; Neon Rift 0 of 130. Three pairs were looked at side by side
  (a fainted creature one update further into its fade, a line of text one letter further, the village with the
  hero's swing one frame on): the same scenes, no press landing elsewhere. The other pairs were measured, not looked
  at: 36 to 15,993 pixels differ, inside the area of the effect or the text of each.
- L7 (2026-12-05) T6. The 15 scenarios on SDL, on `main` and on the branch, with the GPU and with
  `SDL_RENDER_DIRECT3D11_WARP=1`. Only the entries whose pixels differ between the two runs were written into the
  references: 23 in `sdl.json`, 24 in `sdl-windows-ci.json`; both then pass (138 of 138). Found and not changed: on
  `main`, 99 of the 138 captures already differ from each of those references in exact pixels while staying inside
  the tolerance (related to #246).
- L8 (2026-12-05) T7. From the captures of this branch's runs: `linux-x64.json` (ci 47525810694, where only the
  Native Linux job failed, on 19 captures), `sdl-macos-arm64.json` (platforms 47525825023, 19 failed) and
  `sdl-linux-x64.json` (ci 47527733455; the first run stops at the raylib comparison and never draws SDL, so it took
  a second one). In each, the 24 entries that change on Windows were replaced and nothing else; each reference then
  passes against those captures, 138 of 138. iOS and Android passed unchanged in the platforms run: they play
  Meadow Run and Neon Rift, which do not change.
- L9 (2026-12-05) The owner, asked whether Neon Rift should move to corner snapping as well: "Si, pásalo". PRs #249
  (T1 to T7) was merged first. One line in `Stage.cs`. Neon Rift's tests: 86 pass. Its 13 scripts, plain and with
  their start variables, on `main` (7aa7d733) and on the branch: 130 captures, none differs, so no reference
  changes. Not looked at: effects at positions no script captures.
- L10 (2026-12-05) T8 on the other systems. CI of #250 passes (Linux, both backends, against the references). A
  platforms run on the branch (47532604314): macOS passes, which is also the first run of the macOS reference
  recorded in L8; Android passes for both games; iOS passes for Meadow Run. iOS Neon Rift failed once: its `menus`
  script did not finish in the simulator and one run had no audio device, while the reference comparison of the
  runs that finished passed; the job passed when run again. Seen once, cause not established.
- L11 (2026-12-11) T7 reopened and closed for Android. L8's premise was wrong for Android: the platforms run plays
  Meadow Run and Neon Rift only, but the scheduled `validate` packages all four games for Android and compares them
  with `sdl-android-x86_64.json`, whose Trail Duel and Courtyard Key entries were never recorded again. Every
  scheduled `validate` from 2026-12-06 failed there (17 Trail Duel and 2 Courtyard Key captures; run 48859010617).
  From that run's `native-TrailDuel-android` and `native-CourtyardKey-android` captures, the 24 entries that change on
  the other systems (21 Trail Duel, 3 Courtyard Key) were replaced and nothing else; both games then pass against the
  reference (87 of 87 and 26 of 26). Not done: `sdl-ios-simulator-arm64.json` holds the same stale entries; no scheduled iOS run
  plays those two games by default, so they are left until one does.

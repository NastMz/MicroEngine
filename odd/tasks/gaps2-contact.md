# GAPS2-CONTACT: what a character and a move do with the surfaces they meet

Objective: close what the demos found when they tried to adopt the character and physics pieces of the first round:
make `CharacterController2D` on the tile world identical to a game's exact mover under random input, and let a move
take obstacles that are the game's own objects. Issue NastMz/MicroEngine#218, second round. Branch
`feat/gaps2-contact`, base `a89781eb`; nothing is pushed from this record's work. Test runner:
`dotnet test MicroEngine.slnx -c Release`. Evaluation:
[`docs/evaluations/gaps2-contact.md`](../../docs/evaluations/gaps2-contact.md). Decision:
[ADR 0078](../../docs/decisions/0078-a-character-acts-on-what-stopped-it.md).

## Specs

Quoted fragments are the task's text, verbatim (L1, L2).

- S1 "`CharacterController2D` on the tile world is not identical to a game's exact mover under random input."
  Acceptance: "Meadow Run's differential with 40 random seeds reports 0 steps apart" using the public API, without
  editing `games/MeadowRun`, "and the Box2D backend keeps passing its conformance suite with its own documented
  skin". The four causes: "(a) a wall within 0.01 px that the move did not reach counts as hit, and the controller
  zeroes sideways speed one step early"; "(b) the same for a ceiling"; "(c) a move ending under 0.001 px inside a
  surface is not stopped"; "(d) the last 0.01 px of a landing is never closed". "decide whether the exact rule
  becomes the default (preferred if it is simply more correct) or an option, and say why."
- S2 "A solid that depends on position and the controller's corner correction do not know each other." Acceptance:
  "Reproduce with a test, then fix or document precisely when a game must write the rule after the step."
- S3 "Per-move solids." "Decide what a developer should write: extra solids passed to a move (rectangles, or a
  predicate over cells), on both backends or tiles only behind a capability; or a cheap \"obstacle\" shape whose
  solidity is a flag. Write the game code first." Proof with Courtyard Key's real moves, in its movement
  differential test only.
- S4 "`AirTime` after `StandOn` counts one step more than a landing made by a step (132 of 12,659 landings in Meadow
  Run's measurement): make the two agree."
- S5 "Check `Shift` against a camera clamp at a wall on both backends (the earlier verification asked for it); no
  new work unless it fails."
- S6 (L2) Neon Rift's differential "is 113 of 25,849 steps apart, height only, under 0.0001 px". "Treat it as
  another case of the same tolerance; if your exact rule closes it, say so with that test's numbers (read it from
  that branch; do not edit it)."

## Tasks

| Task | Specs | Route | State | Commit |
| --- | --- | --- | --- | --- |
| T1 The controller acts on `Stopped`; the tile world's exact sweep and flush contacts; corner correction keeps `Solid`'s answers; `AirTime` after `StandOn`; Meadow Run's differential asserts identity | S1, S2, S4, S6 | inline | done | e5d371ad |
| T2 `QueryFilter.Solids`, `MoveContact.Solid`, the `MoveSolids` capability; Courtyard Key's differential with the game's list; the playground's room of doors and pots | S3 | inline | done | 2e55533d |
| T3 ADR 0078, evaluation, this record | S1-S6 | inline | done | the commit that adds this file |
| T4 `Shift` at a wall on both backends | S5 | inline | done: no change needed | none |
| T5 Correction after verification: a touch and a move agree edge by edge; other origins move as before; one-way slack; solids validated; Neon Rift's test pins identity | S1, S3, S6 | inline | done | the commits after d3cf9f1c |

Trigger evidence for the route: one writer, one worktree, units that share `CharacterController2D.cs` and
`TilePhysicsWorld2D.cs`; no writer reason.

## Log

- L1 (the task, verbatim): "the second round of the character and physics gaps of issue #218 [...],
  found when the demos tried to adopt the pieces of the first round." Its five findings are quoted in S1 to S5.
- L2 (a message to the writer, verbatim in part): "One more finding for your item 1, from Neon Rift's second pass
  (just finished): its differential [...] is 113 of 25,849 steps apart, height only, under 0.0001 px (first: stage
  1, step 1509, Vela at y = 224, controller at 223.99991). Cause as the writer states it: a character that lands a
  pixel early and falls the rest next step ends 0.00009 px off, because the tile world's zero-length `Move` reports
  ground within its contact distance."
- L3 (2026-12-04) The work was taken over from a writer whose process stopped with everything uncommitted: sources,
  tests, the playground's room and the manual were written; the ADR, the evaluation, this record, the API pages and
  the commits were not. The takeover read the whole diff, built it (0 warnings) and ran it before continuing.
- L4 Reproduced on `main` (a scratch copy of a89781eb): Meadow Run's differential with
  `MEADOW_DIFFERENTIAL_SEEDS=40` reports 27 of 841,346 steps apart and 132 landings with another `AirTime`; Neon
  Rift's (its branch, unchanged) 113 of 25,849. The eight new tile tests fail on `main`'s engine.
- L5 Decision (ADR 0078): the exact rule is the default. The controller had not shipped; the tile world had, so
  "touched means flush" is a break recorded in the migrations page.
- L6 Results with the change: Meadow Run 0 of 841,346 (autopilot 0 of 94,860, scripts 0 of 3,891), `AirTime` apart
  in 0 landings. Neon Rift 0 of 25,849; its test, merged into `main` since, asserted that the movers still differ
  and now pins the identity (L9). Courtyard Key: 13,513 moves, 10,069 with solids in the list, 367
  stopped by one, 0 apart.
- L7 S5: `Shift_places_a_character_with_collision_and_keeps_its_state` (shared conformance, from the first round)
  already holds a camera clamp that asks for a place inside a wall and inside the floor; it passes on both
  backends. No change.
- L8 Not verified: the new shared tests failing on Box2D before the change (the scratch copy of `main` had no
  native library and skipped them); the browser build of the Box2D tests; the site build (`check-dist`).
- L9 (2026-12-04, the coordinator, after an independent verification; verbatim in part) "B1 [...] turn the
  assertion around so it pins identity (0 apart)". "M1 [...] A corner-origin body flickers on the ground when its
  per-step fall is under 0.001 units [...] Fix the cause, not the symptom: the two rules must agree on every edge".
  "M2 [...] `docs/migrations.md` says bodies with any other origin move as before; they do not bit for bit".
  Minors: one-way tiles against `TileMotion`; `QueryFilter.Solids` "is not validated"; `Ground` is `ShapeId.None`
  on a solid of the move; the allowance above about 16,384 units; "an allocation test for raw moves that DO touch
  a per-move solid".
- L10 Correction (T5). `main` (a65046f4) merged. M1: a touch is decided with the mover's own comparisons, so a
  move that was let into a surface ends touching it; seen failing first: three tile tests at 60, 100, 120 and 240
  Hz, both origins. M2: bodies whose origin is not the box's corner keep the previous sweep and box arithmetic;
  the verifier's file of positions equals `main`'s byte for byte in all 16 sets. One-way tiles: the exact sweep
  uses the helper's slack; the verifier's 2,400,000 random moves against `TileMotion`: 0 apart. Solids with no
  area or a value that is not finite are no obstacle (seen failing first). `Ground` comments and manual; the
  controller never reads `Ground == None` as "in the air" (`Restore` keeps `IsGrounded`), pinned by a test. The
  far-coordinate limit stays and is in the limits page. Allocation test for moves that touch a solid: 0 bytes.
  The shared metre tests pass on both backends before and after (they use rectangles and a centre origin); the
  tile tests are the ones that failed.

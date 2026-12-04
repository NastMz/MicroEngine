# GAPS2-FLOW: the second round of the time and flow gaps

Objective: close what the demos' second pass still could not adopt of the engine's time and flow pieces
(NastMz/MicroEngine#218, second round): a change of state read back in the same update, float timers and schedulers
that keep their updates, pauses, a tween's time, the first update of a scene, the children of a group that is gone.
Branch `feat/gaps2-flow`; part of [CONSOLIDATION-1](consolidation-1.md); continues [GAPS-TIME](gaps-time.md).
Evaluation: [`docs/evaluations/gaps2-flow.md`](../../docs/evaluations/gaps2-flow.md); decision:
[ADR 0079](../../docs/decisions/0079-flow-a-game-keeps-when-it-moves.md). Test runner:
`dotnet test MicroEngine.slnx -c Release`.

## Specs

Quoted fragments are the request's text, verbatim (L1, L2).

- S1 "**`StateMachine.Go` called from one of the machine's own handlers is deferred until the handler returns**, so
  `Current` still reports the old state for the rest of that update." "Hash and snapshot must stay consistent
  mid-update."
- S2 "**A float timer compared with `>` leaves one update after the engine's exact rule** for many durations at 60 Hz
  (0.7, 0.9, 1.4, 1.6, 1.8, 2.4 s: 43/42, 55/54, 85/84, 97/96, 109/108, 145/144), and agrees for others (0.05, 0.45,
  0.5, 0.6)." "a developer should be able to read on one page which rule each of `Wait.Seconds`, tweens, timers and
  machines follows and how to get the other." "Do NOT unify them in this unit."
- S3 "a hand-kept float clock reaches a delay whose product with the rate is whole in N or N+1 updates DEPENDING ON
  WHEN IT STARTS (0.9 s: 54 updates from 50,724 starting updates, 55 from 57,276)".
- S4 "`Timers` calls actions due on the same update in the order added; Neon Rift's `Stage.Schedule` calls last-added
  first" "(decline with reasons if so; at least document the order and test it)".
- S5 "Drawing and motion read the time in a state as a float sum; `StateMachine.Time` differs from it on 64 of 79
  updates (death spin) and 225 of 240 (strafe)" "if a game needs both the exact count and the float sum, say how it
  gets each."
- S6 "**A tween added in `Scene.Enter` runs one update earlier than a coroutine started there**" "and a tween has no
  delay counted in updates."
- S7 "**Timers and tweens cannot pause on a condition.**" "Zero allocation, in the state hash."
- S8 "**A tween exposes progress, not elapsed time**".
- S9 "**`IWorld.Children<T>(parent)` throws for a parent that does not exist and has no count or first**".
- S10 "Prove each with the demo's own case without editing the demos: tests that reproduce Meadow Run's and Courtyard
  Key's set-and-read-back pattern through a machine; the Warden's phases on the same updates as its float timers;
  Courtyard Key's opening fade as a tween added in `Enter` matching its coroutine form frame for frame; the
  heartbeat pausing."

## Tasks

Route: inline, in this worktree (T1 to T3 by a first writer whose session was interrupted, T3 finished and T4 to T6
by a second one, who read and ran the first one's work before continuing). Status: `[x]` done with its evidence.

| ID | Task | Specs | Status |
| --- | --- | --- | --- |
| T1 | The walk of a parent that does not exist is empty; `Count`, `Any`, `TryFirst`, `FirstOrDefault` | S9 | [x] `3e9f72b9`, `WorldRulesTests` |
| T2 | `Go` and `Fire` from a state's update are made at once; `SummedTime`, `SummedTimeIn`, the summed time in the snapshot and the hash | S1, S5, S10 | [x] `07cab048`, `MachineFlowTests`, `MachineSummedTimeTests` |
| T3 | Timers: `SetPaused`, `IsPaused`, `first:`, `TimeCounting.Summed`, the order on one update; `StepCount`; "How seconds are counted" | S2, S3, S4, S7, S10 | [x] `430d85f8`, `FlowTimeTests`, `TimersTests` |
| T4 | Tweens: `Elapsed`, `Remaining`, `Paused`, `delaySteps`; the first update of a scene stated | S6, S7, S8, S10 | [x] `50049bdd`, `TweenFlowTests` |
| T5 | The example "A duel" and its tests; the tour | all | [x] `86eb4e93`, `PhasesExampleTests`, `ExamplesTourTests` |
| T6 | Evaluation, decision, release notes, migrations, limits, API pages | all | [x] the commit that adds this record |
| T7 | Corrections after the independent verification (L11): counts that end, a bound on changes, a guard that changes the state, the first call at once, an undefined counting refused; the caveats stated | S1, S2, S3, S7 | [x] the commit that adds this row, `FlowTimeTests`, `MachineFlowTests`, `PhasesExampleTests` |

## Log

- L1 (the request for this round, verbatim; the issue itself has no text for it): "1. **`StateMachine.Go` called
  from one of the machine's own handlers is deferred until the handler returns**, so `Current` still reports the
  old state for the rest of that update. Two games could not move onto machines because their rules end a phase
  mid-update and read it back in the same update (Meadow Run's stage phases and boss modes: "the stage reads the
  phase back in the same update"; Courtyard Key's `PlayMode`: "the play update sets and re-reads the mode in one
  update"). Find why `Go` is deferred (re-entrancy during `OnUpdate`/`OnEnter`? an exit running while a handler is
  on the stack?) and decide what a developer needs: an immediate transition that is safe from inside a handler
  (the rest of the old state's handler must be able to see it happened, and must not run old-state logic by
  accident), or a way to ask "what will the state be" (`Next`/`Pending`), or both. Read the two games' code (read
  only) for the exact pattern and make it expressible. Hash and snapshot must stay consistent mid-update. 2. **A
  float timer compared with `>` leaves one update after the engine's exact rule** for many durations at 60 Hz
  (0.7, 0.9, 1.4, 1.6, 1.8, 2.4 s: 43/42, 55/54, 85/84, 97/96, 109/108, 145/144), and agrees for others (0.05,
  0.45, 0.5, 0.6). Courtyard Key's Warden and Meadow Run's phases stayed hand-written because the only way to keep
  recorded runs is `AfterSteps(97)`, "which makes its phases update counts instead of seconds". A new game lacks
  nothing; a game that MIGRATES lacks a way to say "this many seconds, counted the way a float accumulation
  compared with `>` counts them". Decide whether that deserves an API (for example a named counting rule on the
  machine or the call: `After(seconds, Counting.FloatSum)`), or a documented conversion helper that gives the
  update count for a duration at a rate (`Steps.OfFloatSum(seconds, rate)`), or nothing but a paragraph in the
  migration guide with the table. Weigh it honestly: an option per quirk is what the brief warns against, but
  three of four demos hit this, and every existing game written with `t += dt; if (t > x)` will. If you add it,
  prove it with the Warden's six thresholds and Meadow Run's four (1.9, 2.0, 2.4, 4.2 s: 115/121/145/253) and Neon
  Rift's (its record lists 16 thresholds), at 60 Hz and at two other rates against a real float loop. Related and
  left undecided until now: `Wait.Seconds` and tween lengths still count in single precision like such a loop
  (`Wait.Seconds(1)` lasts 61 updates, a 0.9 s tween 55), where timers and machines follow the exact rule (60 and
  54). The owner was asked twice and did not choose; the standing recommendation is to keep both and state them.
  Do NOT unify them in this unit. But if you add a counting rule, make the vocabulary one: a developer should be
  able to read on one page which rule each of `Wait.Seconds`, tweens, timers and machines follows and how to get
  the other. 3. **A tween added in `Scene.Enter` runs one update earlier than a coroutine started there**
  (Courtyard Key: 65 of 1,730 captures differed, so its opening fade had to start from a one-line coroutine), and
  a tween has no delay counted in updates. Find the order in which a scene's first update runs `Enter`, tweens and
  coroutines; decide whether a tween and a coroutine started at the same moment should see the same first update
  (they should, unless there is a reason you can state), fix or document, and add the delay in steps if it is
  missing (`AddSteps` exists for the length). 4. **Timers and tweens cannot pause on a condition.** Courtyard
  Key's heartbeat and ambience timers and HUD envelopes count only while a condition holds (the game is not in a
  dialogue, the hero is alive), so they stayed hand-kept. Decide: a per-timer/per-tween pause (`handle.Paused =
  true`), a group/clock a set of timers and tweens runs on that the game can pause (`Timers` owned by a plain
  object already gives the "step it yourself" form: is that enough, and do the manual and an example show it?), or
  both. Zero allocation, in the state hash. 5. **A tween exposes progress, not elapsed time**: Trail Duel kept two
  hand-written loops (`ShowBubble`, the shrine glow) that draw from elapsed seconds. Add `Elapsed`/`Remaining` if
  that closes them. 6. **`IWorld.Children<T>(parent)` throws for a parent that does not exist and has no count or
  first** (Courtyard Key guards with `IsAlive` and counts with a loop): give the enumerable `Count`,
  `FirstOrDefault`/`TryFirst` without allocation, and a defined behaviour for a dead parent (empty, like its
  hand-written `RoomActors<T>` was: read it in the game's history, `git log -p --all -S"RoomActors" --
  games/CourtyardKey | head -200`)."
- L2 (a later message of the same request, verbatim): "Three more findings for your unit, from Neon Rift's second
  pass (just finished; record at `origin/feat/demo2-neon:odd/tasks/demo-modern-1/neon-rift.md`, read its
  second-pass section). (a) Item 2 is sharper than I wrote: a hand-kept float clock reaches a delay whose product
  with the rate is whole in N or N+1 updates DEPENDING ON WHEN IT STARTS (0.9 s: 54 updates from 50,724 starting
  updates, 55 from 57,276), so a fixed conversion table is not enough for a game that schedules against a running
  float clock; a counting rule would need the clock's current value (or the game counts on its own clock, which is
  what it does). Weigh that in your decision. (b) `Timers` calls actions due on the same update in the order
  added; Neon Rift's `Stage.Schedule` calls last-added first, and the Leviathan fight has such pairs, so it could
  not adopt `Timers`. Decide whether order among same-update actions deserves a setting or is one game's rule
  (decline with reasons if so; at least document the order and test it). (c) Drawing and motion read the time in a
  state as a float sum; `StateMachine.Time` differs from it on 64 of 79 updates (death spin) and 225 of 240
  (strafe), so the game keeps a float beside the machine. My brief said `StateMachine.Time` stays the plain sum of
  the steps (Trail Duel compares it with `>`): check which is true in the code and reconcile; if a game needs both
  the exact count and the float sum, say how it gets each. No change to your edit surfaces."
- L3 (2026-11-27) T1 and T2 committed. `Go` waited because one flag covered both "exits and entries are running"
  and "a handler is on the stack"; split into `_changing` (a change asked for now waits) and a count of handlers
  (`Update` and `Restore` are refused). Update handlers became a list so that the ones after a change can be skipped.
  `Time` was checked against L2 (c): it is the sum of the steps in double precision read as a `float`, which is what
  keeps Trail Duel's `_part.Time > 7f` on its update, and is not the single-precision sum; `SummedTime` is.
- L4 (2026-12-04) Taken over with T3 uncommitted. Read the two commits and the diff, built (0 warnings) and ran the
  engine's tests and the four demos': 1 failure of 1,670, in the heartbeat test's own count of beats at 120 updates a
  second (five beats in 800 updates, the assertion wanted more than five); the comparison with the hand-kept
  countdown passed at 30, 60 and 120. Assertion corrected to what the test means (the first beat on the first update
  of low health, none while healed). The tests of T3 were inherited passing: read and run, not seen failing first.
- L5 A tween of 1 s at 60 updates a second lasts 61 updates, not 60 (the sum of sixty steps is a hair under 1):
  measured before writing the table of "How seconds are counted", and pinned in `FlowTimeTests`.
- L6 S4 declined as a setting: the order added is the one a developer can predict, and a game whose loop walked its
  list from the end adds its same-update pairs in the other order. Stated in the manual and in `Timers`, tested for
  both ways of counting.
- L7 S6: the difference is the consequence of two rules, each right on its own (a tween advances on every update
  after it is added; a coroutine's first line runs on the update after `Start`). Not changed: running a coroutine's
  first line inside `Start` moves every coroutine of every game. `delaySteps: 1` on a tween added in `Enter` gives
  the coroutine form's values on every update (`TweenFlowTests`, 41 values compared by their bits).
- L8 T4 test-first: ten tests written against properties that returned nothing; nine failed on behaviour, the tenth
  states the existing order of a scene's first update. T5: the tour needs a block per example
  (`ExamplesTourTests` failed until it had one); captures `46-duel.png` and `46-duel-rest.png` looked at.
- L9 Neon Rift's sixteen thresholds added to `FlowTimeTests` at 60, 50 and 144 updates a second: the nine that differ
  from the rule give the record's numbers.
- L10 Not done here, by the request: no demo was edited; `Wait.Seconds` and tweens keep their arithmetic. Next step:
  the demos' third pass adopts these pieces (machines for Meadow Run's phases, Courtyard Key's `PlayMode` and Warden;
  summed timers for Neon Rift's schedule after swapping its same-update pairs; the paused heartbeat; `Elapsed` for
  Trail Duel's bubble).
- L11 (2026-12-04) Corrections after an independent verification, one batch, `origin/main` (`a65046f4`) merged
  first; the four demos' suites pass on the merged tree (Neon Rift 88, no pinned update moved).
  - `StepCount.Exact` never returned when `seconds / step` passed what a `long` holds (`Exact(1e19f, 1)`,
    `Exact(1, float.Epsilon)`): the quotient is now refused before anything is counted. The test ran every count over
    18 x 14 pairs of floats; before the fix the test host was stopped as blocked. `Timers` and a machine's `After` and
    `SetTime` have no such loop; a test steps them with the same numbers.
  - What the initial state's entry asks for is made as the machine starts (decided: kept, a caller never sees a
    state its entry already left). Pinned by a test; guide and migration table corrected.
  - A condition or a guard that calls `Go` ends the look at the state that was left (two tests failed first: the
    second way out was still evaluated and changed the state again).
  - `MaxChangesPerCall` (1000): a cycle of entries or a `Changed` handler that asks for the next change throws with
    the states of the round. Before: the test host was stopped as blocked.
  - `Every(first: 0)` beats on updates 1, 31, 61 (was 1, 30, 60): the countdown Courtyard Key keeps starts run out and
    is put back to the period at each beat. `EverySteps(first: 0)` is `first: 1`. A time above zero is unchanged.
  - `new Timers((TimeCounting)7)` is refused.
  - Declined as a fix, stated instead: a paused timer in seconds of a summed set may move by one update (its time is
    on a single-precision clock that went on; the remainder cannot be put back bit for bit), and `Remaining` of a
    tween is `Duration - Elapsed` rounded. A test bounds the first at one update.
  - Not taken up: the verifier's probe "repeating timers call on the hand scheduler's updates" fails at 60 and 50
    updates a second for a summed `Every` against the probe's own scheduler; it was not in the batch and its cause
    was not looked for.

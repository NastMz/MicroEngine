# 0081 — One rule for seconds: waits and tweens count as timers do

Status: Accepted (2026-12-05). The SDK is in Alpha: the change of behaviour is listed in the migration notes.
Record: [`odd/tasks/exact-flow.md`](../../odd/tasks/exact-flow.md). Amends
[ADR 0074](0074-time-a-game-can-adopt.md) (the alternative it declined, the exact rule for `Wait.Seconds` and tweens,
is taken) and [ADR 0079](0079-flow-a-game-keeps-when-it-moves.md) (waits and tweens no longer keep the arithmetic of
a hand-written loop).

## Context

ADR 0074 gave timers and state machines one rule for a time in seconds: `seconds x R` updates at R updates a second,
rounded up, wherever in a run the time starts. It left `Wait.Seconds` and tweens counting in single precision, as the
loops they replace in a cutscene: `Wait.Seconds(1)` lasted 61 updates at 60 a second and a tween of 0.9 s lasted 55,
where a timer takes 60 and 54. It named the exact rule as "the better design for an engine with no games on it" and
declined it because the four demos' recorded runs would move. ADR 0079 kept that, and the manual carried a table of
which piece counts which way.

The only reason to keep the second arithmetic was therefore the demos' recordings. A developer outside the
repository got two rules for the same word, a wait that is not the timer of the same length, and a table to learn;
the recordings are the repository's own and can be made again. The owner decided to record them again.

## Decision

- **`Wait.Seconds` follows the exact rule.** A coroutine runner keeps the clock timers keep and a wait is reached by
  the comparison a timer makes. Zero seconds is the next update, as before.
- **A tween in seconds follows the exact rule for its length and for its delay.** Each tween counts on a clock of its
  own, since it has two sources of time (the engine's step and the world's), a pause and a delay. On every update it
  applies `ease(played / seconds)` and on the last `ease(1)`.
- **`Tween.Elapsed` is the time played on that clock**: updates times the step while the step stays the same, not a
  running single-precision sum. `Remaining` stays the length minus `Elapsed`.
- **Nothing keeps the earlier counting as an option of these pieces.** A game that needs the length a loop had gives
  it in updates: `Wait.Steps(StepCount.CountedDown(seconds, step))`, `Tweens.AddSteps(StepCount.SummedTo(seconds,
  step), ...)`. `StepCount` keeps its three counts of hand-written loops for that.
- **Unchanged**: tweens and waits in updates; `Timers(TimeCounting.Summed)` and a machine's `SummedTime`, which are
  for timers and clocks a game kept by hand and were not counted by a second rule of the engine's own pieces.
- **The demos are recorded again**: their test pins, and the visual references of every system.

## Consequences

- One row repeated four times in the manual's table: every piece that takes seconds counts them the same way.
- A wait and a timer of the same length started on the same update end on the same update.
- A cutscene made of waits is shorter by the updates its waits lose (Courtyard Key's boss death, twelve waits of
  0.15 s, by twelve updates). A recorded input script keyed to update numbers may find the game further on.
- A tween no longer replaces `for (t = 0; t < seconds; t += step)` value for value: its values differ from that
  loop's in the last digits and it can end an update earlier. The tests that pinned that equality now pin the rule.
- The state hash of a runner and of a tweener changes: a wait hashes the seconds it has left on its clock, a tween
  also the time on its own.
- The kernel's internals are visible to the `MicroEngine` assembly, which ships in the same package, so the scene
  layer counts on the kernel's clock instead of a copy of it.

## Alternatives

- **Keep both and state them** (ADR 0074, ADR 0079). Rejected by the owner: the second rule was supported only by
  recordings that can be made again.
- **A switch on the runner and the tweener, as `Timers` has `TimeCounting`.** It would keep the old recordings and
  the second rule with them, for the engine's own pieces. Not taken: lengths in updates with `StepCount` already give
  a game the earlier length where it wants it.
- **Count a tween's time on the scene's clock instead of one per tween.** Not possible as one clock: a tween may be
  paused, delayed, and on either of two steps.

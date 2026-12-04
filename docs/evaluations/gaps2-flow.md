# GAPS2-FLOW: what the demos still could not adopt of the engine's time and flow

Evaluation of 2026-12-04 for NastMz/MicroEngine#218, second round. It follows the method of
[CONSOLIDATION-1](consolidation-1.md), section 1, and continues [GAPS-TIME](gaps-time.md). Decision record:
[ADR 0079](../decisions/0079-flow-a-game-keeps-when-it-moves.md). The cases are the demos' own code and the numbers
of the "Second pass" sections of `odd/tasks/demo-modern-1/*.md`; no demo was edited.

No time was measured as performance. Every number below is a count of updates or a comparison of bits, produced by
running the arithmetic.

## 1. The need (A) and what a developer writes today (B)

| Finding | Who | Written by hand because of it |
| --- | --- | --- |
| `Go` from a state's own update waits until the update returns | Meadow Run (stage phases, boss modes), Courtyard Key (`PlayMode`) | the phase as a field, a `switch`, a timer beside it |
| A float timer compared with `>` ends one update after the rule for many lengths, and a count in updates holds at one rate | Courtyard Key (the Warden: 6 of 10 thresholds), Meadow Run (4), Neon Rift (9 of 16) | every phase timer |
| A scheduler on a running float clock takes N or N + 1 updates for the same delay | Neon Rift (`Stage.Schedule`) | the scheduler, its loop and its hash |
| The time in a state read as a number is not the float sum | Neon Rift (death spin, strafe), Courtyard Key (the Warden's leap) | a `float` beside the machine |
| Timers due on one update are called in the order added | Neon Rift (pairs in the Leviathan fight, last added first) | see the decision: declined |
| A tween added in `Enter` is one update ahead of a coroutine started there; a tween in seconds has no delay in updates | Courtyard Key (opening fade) | a one-line coroutine around the tween |
| Timers and tweens cannot pause | Courtyard Key (heartbeat, ambience, toast, banner, room tag), Trail Duel (low-HP beep) | countdowns and envelopes |
| A tween tells progress, not time | Trail Duel (`ShowBubble`, the shrine's glow) | two ease loops |
| `Children<T>` of a parent that is gone throws, and has no count or first | Courtyard Key (the leaving room) | an `IsAlive` guard and a counting loop |

Each was reproduced before designing:

- **Why `Go` waited.** One flag (`_busy`) was set while exits and entries ran and also while the update handlers
  ran, and `Go` queued whenever it was set. The first case protects a machine that is half changed. The second
  protected nothing: during a state's update the machine is whole (read in `StateMachine.Update`, `Go` and `Run` at
  282a6f32: `UpdatePath` ran between `_busy = true` and `_busy = false`, and `Go` enqueued while it was set).
- **The float timers.** `StepCount.SummedPast` against a real loop gives the records' numbers at 60 updates a second:
  the Warden's 97, 85, 55, 43, 145, 109 (rule: one less) and 30, 27, 36, 3 (on the rule); Meadow Run's 115, 121, 145,
  253; Neon Rift's 157, 79, 145, 193, 61, 169, 241, 133 and 73 for `t >= 1.2`.
- **The running clock.** A schedule kept as `time += dt` and `at = time + delay` in single precision, started from 94
  positions of the clock up to update 57,276: 0.9 s takes 54 updates from some and 55 from others. `Timers` by the
  exact rule gives 54 from all of them.
- **`Time` against the sum.** `StateMachine.Time` is `(float)(sum - enteredSum)` with both sums in double precision:
  the plain sum of the steps as given (Trail Duel's credits compare it with `>` and keep their update), but not the
  single-precision sum, from which it differs in the last bits on most updates. Both statements made about it were
  true of different things; the page now says which number is which.
- **The first update.** In a scene's tick the tweens advance, then the coroutines run. A tween added in `Enter`
  advances on the first tick; a coroutine started in `Enter` runs its first line on the first tick, and the tween
  that line adds advances on the second.

## 2. Alternatives (C)

The engine's own pieces first: each finding is a property of a piece the engine already has, so what was compared
is the shape of the change, not a library. The libraries looked at for the shape of each answer:

- **State machines**: Stateless 5 (Apache-2.0) queues a `Fire` made from inside a transition by default
  (`FiringMode.Queued`) and offers `FiringMode.Immediate`; it has no per-state update, so the question "what of the
  old state still runs" does not arise there. Game code that keeps its phase in a field, which is what both demos
  have, behaves as an immediate change.
- **Tweens**: DOTween (its own licence, free version) and Godot 4's `Tween` (MIT) have a pause per tween and an
  elapsed time (`Elapsed()`, `get_total_elapsed_time()`), and a delay in seconds only.
- **Timers**: Godot 4's `Timer` node has `paused`, `time_left` and `one_shot`, and no first delay.

These are from the libraries' documentation as remembered, not run here: they informed the shape of the handles
(pause and elapsed time on the thing a game already holds) and nothing else.

What no library offers, and the reason for the summed forms: none has games with recorded runs on a different
arithmetic to bring over.

| Finding | Options weighed | Taken |
| --- | --- | --- |
| `Go` from an update | (a) immediate when the machine is whole; (b) `Next`/`Pending` with `Go` deferred; (c) both | (a). With (b) the rest of the old state's update still runs as the old state and every guard tests two properties |
| Float timers | (a) a number the game compares, `SummedTime`; (b) a rule per call, `After(s, Counting.FloatSum)`; (c) `StepCount` and `AfterSteps`; (d) a table in the guide | (a) and (c). (b) is an option on every method that takes seconds and fixes `>` against `>=` in the engine; (d) holds at one rate |
| The scheduler | (a) a `Timers` on a summed clock; (b) a rule per call given the clock's value; (c) nothing: the game counts on its own clock | (a): the clock is the set's, so the rule belongs to the set |
| Order on one update | (a) a setting; (b) state the order | (b): two calls that must be ordered are added in that order; one game's loop walked its list from the end |
| First update | (a) run a coroutine's first line in `Start`; (b) delay tweens added outside an update; (c) state both rules, give tweens a delay in updates | (c): (a) and (b) move every game |
| Pause | (a) per timer and per tween; (b) a set of one's own stepped on a condition; (c) a shared clock type | (a), and (b) shown in the manual, where it already existed |
| Tween time | `Elapsed`, `Remaining` | taken |
| Children of a parent that is gone | (a) empty; (b) throw | (a), as the game's hand-written `RoomActors<T>` was |

## 3. Target experience (D)

Written before the API, from the demos' code:

```csharp
// Meadow Run: a phase ends in the middle of the update and is read back.
stage.State(Phase.Playing).OnUpdate(dt =>
{
    StepPlayer(dt);
    ResolveHazards();                               // may call Die(), which calls stage.Go(Phase.Dying)
    if (stage.Current != Phase.Playing) return;
    StepEnemies(dt);
});

// Courtyard Key's Warden: the game's seconds and its own comparison, at 30, 60 and 120 updates a second.
warden.State(W.Charge)
    .OnUpdate(dt => Leap(warden.SummedTime / LeapTime))
    .When(() => warden.SummedTime > 1.6f, W.Rest);

// Neon Rift: the stage's scheduler.
private readonly Timers _schedule = new(TimeCounting.Summed);
_schedule.After(0.9f, () => Sound("alarm", 0.7f));

// Courtyard Key: the heartbeat, and the opening fade in Enter.
_beat = Timers.EverySteps(StepCount.CountedDown(0.9f, EngineStep), Beat, first: 1);
Timers.SetPaused(_beat, Hero.Health > 1);
Tweens.Add(0.5f, t => _fade = 1 - t, Ease.Linear, delaySteps: 1);

// Trail Duel: the bubble drawn from seconds.
yield return _bubble = Tweens.Add(0.7f, _ => { });      // Draw reads _bubble.Elapsed

// Courtyard Key: the actors of a room that may be gone.
foreach (var actor in Objects.Children<Actor>(_leaving)) actor.Draw(r);
int doors = Objects.Children<Door>(room).Count();
```

## 4. Responsibility (E) and integration (F)

The engine owns when a change of state is made, how each piece counts and the names of those ways. The game owns its
comparison (`>` or `>=`), its thresholds and what it does on the way out: `SummedTime` is a number, not a rule.

State hash: a machine adds its summed time per state; timers add the paused flag (and a summed set its two clocks);
tweens add the paused flag and the updates of delay left. A snapshot of a machine carries the summed time. Pausing,
counting children and reading a tween's time allocate nothing (`AllocationAssert`). Nothing reads the machine it runs
on: the summed forms are deterministic arithmetic on the steps given.

## 5. Trade-offs (G)

- Three numbers for the time in a state and two ways a `Timers` counts are more to learn. The page that introduces
  them says the exact rule is the one for new rules and gives the drift of the summed ones (a tenth of a second
  after ten minutes at 60 updates a second).
- An `OnUpdate` that calls `Go` must guard its remaining lines, as code with a field does. The engine stops the
  other handlers of the old state; it cannot stop the rest of a method.
- `Wait.Seconds` and tweens still count differently from timers and machines. Unifying them stays the open question
  of ADR 0074; this round names the ways and makes each convertible, and does not decide it.
- Neon Rift's scheduler moves onto summed timers only after its same-update pairs are added in the other order.
- A tween and a coroutine started in `Enter` differ by one update. It is stated; `delaySteps: 1` is the bridge.

## 6. Decision (H)

**Extend.** The machine, the timers, the tweens and the world's walks keep their shape; each gains what kept a game
off it. One behaviour is remodelled: `Go` and `Fire` from a state's update are made at once.

Declined, with reasons: an order setting for timers (one game's rule); a counting rule per call; running a
coroutine's first line inside `Start`; a clock type shared by timers and tweens; a pause for coroutines (no demo
asked for one; a coroutine waits on a condition with `Wait.Until`).

## 7. Validation (I)

- `MachineFlowTests`: the change is made inside the call; nothing else of the old state runs; hash and snapshot in
  the middle of the update; Meadow Run's stage on a machine against its field form, line for line, at 60, 50 and 144
  updates a second and four scripts of hits; Courtyard Key's play update the same way.
- `MachineSummedTimeTests`: `SummedTime` against a hand-kept `float`, bit for bit, at five rates, through a changing
  step, a snapshot and a restore.
- `FlowTimeTests`: `StepCount` against real loops at five rates; the demos' recorded numbers; Neon Rift's sixteen
  thresholds at three rates; `Wait.Seconds` lasts `CountedDown` and a tween `SummedTo`; pausing; the heartbeat at
  30, 60 and 120.
- `TimersTests`: summed timers against a hand-kept schedule from 94 clock positions; the order on one update.
- `TweenFlowTests`: `Elapsed` against Trail Duel's loops, bit for bit; a paused tween against an envelope kept by
  hand; `delaySteps`; the opening fade in `Enter` against its coroutine form on every update.
- `WorldRulesTests`: the walk of a parent that is gone; `Count`, `Any`, `TryFirst`, `FirstOrDefault` without
  allocation.
- `PhasesExampleTests` and the examples' tour (captures of the new example looked at).
- The four demos' test projects pass unchanged after every slice.

Not verified: no demo was moved onto these pieces (that is their next pass), so "the demo can adopt it" is shown by
reproducing each demo's pattern beside the engine's form, not by the demo itself. The uncommitted work of the slice
on timers was inherited from an interrupted session with its tests already passing; those tests were read and run,
not seen failing first.

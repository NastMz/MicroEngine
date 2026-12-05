# 0079 — Flow a game keeps when it moves onto the engine: a change of state made at once, time counted as it was kept, pauses

Status: Accepted (2026-12-04). The SDK is in Alpha: the changes of behaviour are listed in the migration notes.
Evidence: [GAPS2-FLOW](../evaluations/gaps2-flow.md). Issue NastMz/MicroEngine#218, second round. Amends
[ADR 0074](0074-time-a-game-can-adopt.md) (one alternative it declined is taken here, in another form) and
[ADR 0061](0061-state-machine-in-the-core.md) (when a change asked from a handler is made).
Amended by [ADR 0081](0081-one-rule-for-seconds.md) (2026-12-05): `Wait.Seconds` and tweens follow the exact rule.

## Context

After ADR 0074 the four demos took a second pass over the engine's time pieces and still kept most of their own:
two games could not put their phases on a machine, three kept float timers, one kept its scheduler, and timers and
envelopes that count only while a condition holds stayed hand-written. Each was reproduced here before designing:

- `StateMachine.Go` and `Fire` called from a state's `OnUpdate` waited until every update handler had returned, so
  `Current` still named the old state for the rest of the update. One flag (`_busy`) covered two different things:
  an exit or an entry in progress, during which the machine is half changed, and a state's update, during which it is
  whole. Meadow Run's stage and Courtyard Key's play update end a phase in the middle of an update and read it back.
- A float timer compared with `>` ends one update after the exact rule for many lengths; ADR 0074 answered with
  `AfterSteps` and a count measured once, which turns a game's seconds into updates at one rate. Courtyard Key's
  Warden and its tests run at 30, 60 and 120 updates a second.
- A scheduler on a float clock that keeps running reaches the same delay in N or N + 1 updates depending on where
  the clock stands (0.9 s at 60 updates a second: 54 from some starting updates, 55 from others), so no table of
  counts replaces it.
- `StateMachine.Time` is the sum of the steps in double precision, rounded to a `float` when read; a hand-kept
  timer is a single-precision sum. They differ in the last bits on most updates, so a game that moves or draws by the
  time in a state kept a `float` beside the machine.
- A coroutine started in `Enter` runs its first line on the scene's first update, on which a tween added in `Enter`
  already advances: the tween a coroutine's first line adds is one update behind.
- Timers and tweens had no pause; a tween told its progress and not its time; `Children<T>` of a parent that no
  longer exists threw.

## Decision

- **A change of state asked for while the machine is whole is made before the call returns.** `Go` and `Fire` wait
  only inside an exit or an entry. From a state's `OnUpdate`, from the action of a `Do`, from `Changed` and from the
  game's own code the exits and entries have run when the call returns and `Current` is the new state. Once an update
  handler has changed the state, nothing else of the state that was left runs in that step: no later `OnUpdate` (its
  own, its parts'), no way out. The state entered updates from the next step. The hash and a snapshot read in the
  middle of the update are those of the state entered. `Update` and `Restore` stay refused from the machine's own
  handlers.
- **A machine keeps the time in a state a third way: `SummedTime`**, the single-precision sum of the steps since the
  state was entered, bit for bit what `t = 0; t += dt` holds. A game keeps its own comparison and arithmetic on it
  (`When(() => m.SummedTime > 1.6f, next)`), at any rate and through slow motion. `After` stays the exact rule and
  `Time` stays the number to read and save. `SetTime` sets it, a snapshot carries it (optional fourth value), the
  hash includes it.
- **`Timers(TimeCounting.Summed)`** is a set of timers on a single-precision clock, each call due at
  `clock + delay` worked out in single precision when it is added: the scheduler a game writes by hand, reproduced
  wherever its clock stands. `TimeCounting.Exact` is the default and is unchanged. It is a property of the set, fixed
  when it is created, not an option per timer or per call.
- **`StepCount`** names the four ways a time in seconds becomes a number of updates at a fixed step (`Exact`,
  `SummedTo`, `SummedPast`, `CountedDown`) and says which piece counts which way. With the `*Steps` form every piece
  has, any piece can be given the count of any other. The manual has one section, "How seconds are counted", with
  every piece in one table.
- **`Wait.Seconds` and tweens keep their arithmetic** (ADR 0074's open question is not reopened): they are named
  (`CountedDown`, `SummedTo`) and the exact count is one call away (`Wait.Steps(StepCount.Exact(...))`).
- **Timers due on the same update are called in the order they were added.** Stated and tested; no setting.
- **A timer pauses** (`Timers.SetPaused(handle, paused)`, `IsPaused`): it keeps what it counted. **A repeating timer
  takes the time of its first call** (`first:`), for a beat that starts at once and for one put back by a save.
  **A tween pauses** (`Tween.Paused`), delay included. A set that stops together is a `Timers` or a `Tweener` of the
  game's own, stepped only then: the form that existed, now shown in the manual. All in the state hash.
- **A tween tells its time**: `Elapsed` and `Remaining`, in seconds or in updates as it was added; `Elapsed` in
  seconds is the loop's `t`, bit for bit.
- **A tween and a coroutine keep their own first update**, and the manual says which and why. `Tweens.Add` takes
  `delaySteps`; one update of delay gives a tween added in `Enter` the updates of the coroutine form.
- **A parent that does not exist has no children.** `Children(parent)` and `Children<T>(parent)` are empty for
  `EntityId.None` and for a destroyed entity; an id another world issued is still refused. Both walks have `Count()`,
  `Any()`, `TryFirst` and `FirstOrDefault()` that allocate nothing.

An independent check of the change added what follows. What the initial state's entry asks for is made as the
machine starts, so `Start()` returns in the state the entries settled on and that state gets the first update: the
machine a caller sees is never in a state its own entry already left. A condition or a guard that changes the state
ends the look at the state that was left. One call makes at most `MaxChangesPerCall` (1000) changes and throws past
that with the states of the round, because a change made at once turns a cycle of entries into a call that never
returns. `first: 0` counts its intervals from the first call (1, 31, 61 at half a second and 60 updates), as a
countdown that starts run out does; a time above zero keeps counting from when the timer was added, which is what
keeps a saved timer on its updates. Every `StepCount` ends with a number or a refusal on any pair of floats. A
paused timer of a summed set may move by one update: its time is on a clock that went on, and no arithmetic on that
clock keeps it; the manual says so and points to timers in updates.

## Alternatives

- **`Next`/`Pending` on the machine, with `Go` still deferred.** The game's rules would test two properties, and the
  rest of the old state's update would still run against the old state. The rules the two games wrote assume the
  phase is a field.
- **Abort the handler that called `Go`.** Not possible without an exception; the lines after `Go` in the same
  handler are the developer's, guarded with `Current`, as with a field.
- **A counting rule per call (`After(seconds, Counting.FloatSum)`).** An option on every method that takes seconds,
  and still wrong for a scheduler, whose result depends on the clock. The machine's case is a number the game
  compares itself; the scheduler's case is a property of the set.
- **Only a table in the migration guide.** It gives counts at one rate and cannot give them for a running clock.
- **Run a coroutine's first line inside `Start`**, so that a tween it adds and one added beside it advance together.
  It runs rules in the middle of whoever called `Start`, and moves every coroutine of every game by one update.
- **An order setting for timers due on one update** (last added first, as Neon Rift's loop). One game's loop walked
  its list from the end; two calls that must happen in an order are added in that order.
- **A clock object shared by timers and tweens** that the game pauses. `Timers` and `Tweener` already are that
  object, each stepped by whoever owns it; a third type would add a concept to say the same.
- **Throw for a destroyed parent** (the previous behaviour). A group that may be gone ("the room that is leaving") is
  the common case, and every caller guarded it the same way.

## Consequences

- Behaviour changes for existing games: a `Go` or `Fire` from an `OnUpdate` or a `Do` action is made at once, and the
  update handlers after it do not run in that step; state hashes of machines, timers and tweens change;
  `Children` of a destroyed parent is empty instead of throwing.
- Three numbers for the time in a state (`Steps`, `Time`, `SummedTime`) and two ways a `Timers` counts. The summed
  ones drift as any single-precision sum does and exist for games that already have timers; the manual says so.
- Two arithmetics still remain on `Wait.Seconds` and tweens; they are named and convertible, not unified.

## Verification

`MachineFlowTests`, `MachineSummedTimeTests`, `FlowTimeTests`, `TimersTests`, `TweenFlowTests`, `WorldRulesTests` in
`tests/MicroEngine.Tests`; `PhasesExampleTests` in `tests/Samples.Tests`. Without editing the demos: Meadow Run's
stage and Courtyard Key's play update written on a machine beside their field form, the same log line for line; the
Warden's ten thresholds, Meadow Run's four, Neon Rift's sixteen and the 25 recorded for ADR 0074 through `SummedTime`
and `StepCount` at 60 updates a second and against a real float loop at other rates; Neon Rift's delays on summed
timers from 94
positions of the clock; Courtyard Key's heartbeat on a paused timer at 30, 60 and 120 updates a second, its room tag
on a paused tween, its opening fade as a tween added in `Enter` against the coroutine form on every update; Trail
Duel's bubble and glow read through `Elapsed`, bit for bit, at 60, 50 and 144.

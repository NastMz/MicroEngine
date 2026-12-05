# State machines

A character that idles, runs, jumps and attacks, an enemy that patrols and chases, a boss with phases, a level that
goes from its intro to play to its ending: each is in one state at a time and changes for a reason. `StateMachine`
holds that shape, so the states, what they do and the ways out of them are declared in one place instead of spread
over flags, timers and a `switch`.

| To do this | Use |
| --- | --- |
| Say what a state does when it starts, every step and when it ends | `State(s).OnEnter`, `OnUpdate`, `OnExit` |
| Leave a state when something becomes true | `When(condition, next)` |
| Leave a state after a time | `After(seconds, next)` |
| Leave a state after a number of updates | `AfterSteps(steps, next)` |
| Leave a state when the game says so (a hit, a button, a message) | `On(event, next)` and `Fire(event)` |
| React to an event without leaving | `Do(event, action)` |
| Interrupt from any state | `Any.On(...)`, `Any.When(...)` |
| Share ways out among several states | `SubstateOf(parent)` |
| Change the state from the rules, and read it back | `Go(next)`, then `Current` |
| Know how long the state has lasted | `Time`, `TimeIn(state)`, `Steps`, `StepsIn(state)` |
| Keep a timer that was a `float` kept by hand | `SummedTime`, `SummedTimeIn(state)` |
| Start a state part of the way in, or hold it | `SetTime(seconds)`, `SetSteps(steps)` |
| Save and load it | `Snapshot()`, `Restore(snapshot)` |

It is part of the engine's core package and has no dependency. Stepping a machine and firing an event allocate
nothing, so a machine per enemy is fine. A machine needs no scene: whatever owns it calls `Update`, so the rules of a
level kept in a plain class that tests step by themselves use the same machine a scene does.

## Declaring a machine

The states and the events are usually enums. `StateMachine<TState>` is enough when nothing is fired from outside;
`StateMachine<TState, TEvent>` adds events.

<!-- code: samples/Examples/Examples/StateMachineExample.cs#states -->
```csharp
private enum Guard { Patrol, Chase, WindUp, Strike, Stunned, Awake }
private enum Blow { Stomp }

private readonly StateMachine<Guard, Blow> _guard = new(Guard.Patrol);
```

<!-- code: samples/Examples/Examples/StateMachineExample.cs#declare -->
```csharp
public override void Enter()
{
    // What every waking state shares: a stomp interrupts any of them.
    _guard.State(Guard.Awake)
        .On(Blow.Stomp, Guard.Stunned);

    _guard.State(Guard.Patrol).SubstateOf(Guard.Awake)
        .OnUpdate(dt => Walk(_patrolDirection, 30, dt))
        .When(() => Distance < 90, Guard.Chase);

    _guard.State(Guard.Chase).SubstateOf(Guard.Awake)
        .OnEnter(() => Audio.TryPlay("select", 0.4f))
        .OnUpdate(dt => Walk(MathF.Sign(_playerAt.X - _guardAt.X), 55, dt))
        .When(() => Distance < 22, Guard.WindUp)         // declared first: checked first
        .When(() => Distance > 130, Guard.Patrol);

    _guard.State(Guard.WindUp).SubstateOf(Guard.Awake)
        .After(0.35f, Guard.Strike);                      // the machine keeps the time in the state

    _guard.State(Guard.Strike).SubstateOf(Guard.Awake)
        .OnEnter(() => _flash = 1)
        .OnExit(() => _flash = 0)                         // runs however the state ends, a stomp included
        .After(0.2f, Guard.Chase);

    _guard.State(Guard.Stunned)                           // not a part of Awake: a second stomp is not taken
        .After(1.2f, Guard.Patrol);
}
```

A state that is only named as a target needs no declaration of its own.

## Stepping it

Call `Update` once per step with the step the scene received, and `Fire` when something happens.

<!-- code: samples/Examples/Examples/StateMachineExample.cs#step -->
```csharp
public override void Update(float dt)
{
    if (Input.Pressed("pause")) { Game.Scenes.Pop(); return; }
    _playerAt.X = Math.Clamp(_playerAt.X + Input.Axis("left", "right") * 90 * dt, 12, 308);
    if (Input.Pressed("action") && Distance < 40) _guard.Fire(Blow.Stomp);
    _guard.Update(dt);   // the state's update, then at most one way out
}

// One line puts the machine's state and its time in the scene's state hash.
public override void HashState(StateHasher hash)
{
    hash.Add(_guard);
    hash.Add(_guardAt);
    hash.Add(_playerAt);
    hash.Add(_patrolDirection);
}
```

One `Update` does three things, in this order:

1. adds the step to the time in the state;
2. runs the state's `OnUpdate` (a parent's first);
3. takes at most one way out: the state's own in the order they were declared, then its parents', then `Any`'s.

That order is how an interruption gets its priority: declare the urgent way out first, or put it on a parent or on
`Any` when several states share it. The initial state is entered at the first `Update` or `Fire` (or by `Start()`),
so a machine can be declared after it is created. What its `OnEnter` asks for with `Go` or `Fire` is made as the
machine starts: `Start()` returns in the state the entries settled on, and that state is the one the first step
updates, with its time counted from the start.

Because the machine runs on the step it is given, it follows the scene's clock: slow motion slows its timed states and
a hitstop holds them, with no code of yours.

### Changing the state from the rules

`Go(next)` changes the state whatever the declared ways out say, and the change is complete when the call returns:
the exits and the entries have run and `Current` is the new state on the next line. That holds inside a state's own
`OnUpdate` too, so rules that end a phase in the middle of an update and read the phase back are written as they
would be with a field:

```csharp
stage.State(Phase.Playing).OnUpdate(dt =>
{
    StepPlayer(dt);
    ResolveHazards();                               // may call Die()
    if (stage.Current != Phase.Playing) return;     // the phase ended: the rest of this update is not for it
    StepEnemies(dt);
});

void Die()
{
    if (stage.Current != Phase.Playing) return;
    stage.Go(Phase.Dying);                          // entered now; its update starts with the next step
}
```

Once an `OnUpdate` has changed the state, nothing else of the state that was left runs in that step: not the
`OnUpdate` handlers declared after it, not those of its parts, and no way out. The state entered runs its `OnUpdate`
from the next step, with a time of zero. The lines after `Go` in the same handler are yours: guard them with
`Current`, as above. `Fire` from an `OnUpdate`, and `Go` from the action of a `Do`, behave the same way.

A condition of `When` or the guard of an event may change the state itself. That ends the look at the state that was
left: none of its other ways out is checked, the state asked for stands, and the event counts as taken.

## Time in a state

`After(seconds, next)` leaves on the update on which the time in the state reaches `seconds`. The machine adds the
steps it is given in double precision, so the length of a state is the same wherever it starts in a run, and at a
fixed update rate it can be worked out before running anything:

> `seconds` at R updates a second is exactly `seconds x R` updates when that product is a whole number, and the next
> whole number when it is not.

| `After` | 30 updates a second | 50 | 60 | 120 | 144 |
| --- | --- | --- | --- | --- | --- |
| 0.1 s | 3 | 5 | 6 | 12 | 15 (14.4) |
| 0.5 s | 15 | 25 | 30 | 60 | 72 |
| 1.9 s | 57 | 95 | 114 | 228 | 274 (273.6) |
| 4.2 s | 126 | 210 | 252 | 504 | 605 (604.8) |
| 600 s | 18,000 | 30,000 | 36,000 | 72,000 | 86,400 |

The update a state is entered on is not one of them: a state entered on update 100 with `After(0.5f, next)` at 60
updates a second is left on update 130.

The rule holds because the machine does not add up the steps as they arrive: a step that is `1 / R` for a whole rate R
(what the engine gives, also at half or a quarter speed) is counted as exactly that, and the time is a number of
updates times it. It holds at any rate up to 1000 updates a second for times of a day (checked to 24 hours), and the
time is taken as it is written, to the seven digits a `float` holds. A time counts as reached within a
hundred-thousandth of a second of it, and never within more than a hundredth of an update, so no state is left an
update early. With steps that are not `1 / R` (a varying step, a scale such as 0.3) the steps are summed and the state
is left on the first update on which the sum reaches the time. An update of zero seconds takes no way out by time
([Zero, and steps that are no time](../manual/scenes.md#zero-and-steps-that-are-no-time)).

A timer kept by hand usually does not follow that rule. `t += dt` in a `float` does not add up to the exact product
(sixty steps of 1/60 are a little under or over 1), and a comparison with `>` instead of `>=` waits one update more
when the sum lands on the value: at 60 updates a second such a timer leaves a state of 1.9, 2.0, 2.4 or 4.2 seconds
after 115, 121, 145 and 253 updates, and one of 0.3, 0.5 or 0.6 seconds after 18, 30 and 36. The machine's 114, 120,
144, 252, 18, 30 and 36 are the regular ones. For the same reason, in a new game compare with `After` and not with
`machine.Time > seconds`: `Time` is a `float` to read and draw, and a test against it brings the last-digit question
back.

### A timer that was kept by hand

A game that already has such timers, and recorded runs or a feel tuned on them, moves onto a machine without changing
an update: `SummedTime` is the time in the state added one step at a time in single precision, bit for bit the number
`t = 0` on entry and `t += dt` every update hold. Keep the game's own comparison and its own arithmetic on it:

```csharp
// Before: _t += dt; if (_t > 1.6f) Next();        (97 updates at 60 a second, 81 at 50, 231 at 144)
boss.State(Warden.Charge)
    .OnUpdate(dt => _x += _dash * (boss.SummedTime / 1.6f) * dt)   // what was drawn or moved with _t
    .When(() => boss.SummedTime > 1.6f, Warden.Rest);              // the same update, at any rate
```

| At 60 updates a second | 0.7 s | 0.9 | 1.4 | 1.6 | 1.8 | 1.9 | 2.0 | 2.4 | 4.2 | 0.5 | 0.6 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `After(seconds, next)` | 42 | 54 | 84 | 96 | 108 | 114 | 120 | 144 | 252 | 30 | 36 |
| `When(() => SummedTime > seconds, next)` | 43 | 55 | 85 | 97 | 109 | 115 | 121 | 145 | 253 | 30 | 36 |

The three numbers a machine keeps for the time in a state, and what each is for:

| | What it is | Use it to |
| --- | --- | --- |
| `Steps` | updates in the state | count exactly; `AfterSteps` |
| `Time` | the seconds, as accurate as a `float` holds | read, draw, save; `After` leaves on the exact update |
| `SummedTime` | the seconds as a `float` sum, as a hand-kept timer | keep a timer that was kept by hand, value for value |

`SummedTime` drifts as any `float` sum does (a tenth of a second after ten minutes at 60 updates a second, three
seconds after an hour), which is why it is not `Time`. It follows the step it is given, so it slows with slow motion
and stands still through a hitstop, as the timer it replaces did. `SetTime` sets it, and a snapshot carries it.
[How seconds are counted](../manual/scenes.md#how-seconds-are-counted) puts the machine's rule beside those of
timers, waits and tweens.

### Counting updates

`AfterSteps(steps, next)` leaves after that many updates in the state, whatever the step: for a game that thinks in
frames (an attack with 4 frames of start-up and 12 of recovery), and for moving a hand-kept timer onto a machine
without changing the update anything happens on.

```csharp
attack.State(Move.Windup).AfterSteps(4, Move.Hit);
attack.State(Move.Hit).AfterSteps(3, Move.Recover);
attack.State(Move.Recover).AfterSteps(12, Move.Idle);
```

`Steps` is the number of updates spent in the state (`StepsIn(state)` for a parent). Steps count updates, not time: at
another update rate the state lasts another length in seconds, slow motion does not stretch it, and an update of zero
seconds (the world frozen by a hitstop) is not counted, so a freeze holds a state counted in steps as it holds one
counted in seconds.

A hand-kept timer in seconds moves onto a machine through [`SummedTime`](#a-timer-that-was-kept-by-hand), which
keeps its seconds at every update rate; `StepCount` gives the number of updates such a timer takes at one rate, for
the pieces that count in updates ([How seconds are counted](../manual/scenes.md#how-seconds-are-counted)).

### Setting the time

`SetTime(seconds)` and `SetSteps(steps)` set what the current state has already spent, as if it had been entered that
long ago; its ways out count from the new value and nothing runs. Use them for a state entered with a head start
(`Go(state)` then `SetTime`), and for a state held at a moment while something else finishes:

```csharp
// The score tally: the state waits at half a second while points are counted, then runs to its end.
flow.State(Phase.Tally)
    .OnUpdate(_ => { if (flow.Time >= 0.5f && CountSomePoints()) flow.SetTime(0.5f); })
    .After(2f, Phase.Done);
```

The state's parents keep their own time and steps.

## Events

`Fire(event)` asks the current state, then its parents, then `Any`, and the first that takes the event changes the
state or runs its action. It returns false when nothing took it; `Unhandled` reports those, and `ThrowOnUnhandled`
turns them into errors while you develop. `Do(event, () => { })` ignores an event on purpose. Fired from a state's
`OnUpdate` it is the same call: it returns false, `Unhandled` is raised and the error of `ThrowOnUnhandled` is thrown
inside `Fire`, so it comes out of that handler and of the `Update` that runs it.

An event fired, or a state asked for with `Go`, from inside an `OnEnter` or an `OnExit` waits until the change in
progress is complete, then applies, in the order asked: an entry never sees the machine half changed, and `Current`
there is the state being entered. Everywhere else (a state's `OnUpdate`, the action of a `Do`, the `Changed` event,
the game's own code) the change is made before the call returns
([Changing the state from the rules](#changing-the-state-from-the-rules)).

## States inside states

`SubstateOf` makes a state a part of another. The parent's ways out and events apply to all its parts, its `OnUpdate`
runs before theirs, and its `OnEnter` and `OnExit` run only when the machine crosses its border. `IsIn(parent)` is
true in any of its parts. In the example every waking state is a part of `Awake`, which holds the stomp once; the
stunned state is outside it, so a second stomp is not taken.

`After` on a parent counts the parent's time, which is how "at most ten seconds in this phase, whatever it was doing"
is written.

## Animation, sound and input

A state's entry is where its animation and sound start, and a way out can wait for them:

```csharp
machine.State(Hero.Attack)
    .OnEnter(() => { animator.Play("attack", restart: true); Audio.Play("swing"); })
    .When(() => animator.Finished, Hero.Idle);

machine.State(Hero.Idle)
    .When(() => Input.Pressed("action"), Hero.Attack)
    .When(() => Input.Axis("left", "right") != 0, Hero.Run);
```

The machine chooses the state; `Animator`, tracks and timelines play what the state shows
([Animation](animation.md)).

## The scene's own machines

A machine that belongs to the scene itself (the flow of a level, a cutscene) can be handed to the scene, which then
steps it before `Update` and adds it to its state hash:

```csharp
var flow = Machines.Add(new StateMachine<Phase>(Phase.Intro));
flow.State(Phase.Intro).After(2f, Phase.Playing);
flow.State(Phase.Playing).When(() => _player.Dead, Phase.GameOver);
```

A machine that belongs to an object is better stepped by that object, as in the example: its place among the object's
other rules stays explicit. The same goes for rules kept outside any scene, here with timers of their own
([Timers outside a scene](../manual/scenes.md#timers-outside-a-scene)):

<!-- code: samples/Examples/Examples/CutsceneExample.cs#rules -->
```csharp
/// <summary>
/// The rules of the show as a plain class: it owns its timers and its machine, and whatever steps it calls Update (the
/// scene below, or a test with no scene and no game).
/// </summary>
public sealed class Show : IStateHashed
{
    public enum Act { Waiting, Dance, Bow, Over }

    private readonly Timers _timers = new();
    private readonly StateMachine<Act> _act = new(Act.Waiting);

    public Show()
    {
        _act.State(Act.Dance)
            .OnEnter(() => _timers.EverySteps(20, () => Sparks++, times: 3))   // on the beat: every 20 updates
            .After(1.5f, Act.Bow);                                             // 90 updates at 60 a second, exactly
        _act.State(Act.Bow)
            .AfterSteps(45, Act.Over);                                         // a length in updates
    }

    public Act Current => _act.Current;
    public int Sparks { get; private set; }

    public void Begin() => _act.Go(Act.Dance);

    public void Update(float dt)
    {
        _timers.Update(dt);
        _act.Update(dt);
    }

    public void HashState(StateHasher hash)
    {
        hash.Add(_timers);
        hash.Add(_act);
        hash.Add(Sparks);
    }
}
```

## Determinism and saves

A machine is `IStateHashed`: `hash.Add(machine)` puts its state, its time, its steps and its summed time in the state
hash, whether a scene or a class of yours owns it, and the hash read in the middle of an update, after a `Go`, is
that of the state entered. `Snapshot()` returns the state, the seconds, the updates and the summed seconds in it,
four values to write in a save; `Restore` puts a machine back there without running any entry or exit, so loading a
game does not replay a sound or a spawn, and a machine restored in the middle of a state leaves it on the update the
saved one would have, by `After`, by `AfterSteps` and by a condition on `SummedTime`. A snapshot saved without the
summed seconds restores them from the seconds.

## Limits

- One way out per `Update`, and none in a step whose `OnUpdate` changed the state. A state entered in a step runs its
  `OnUpdate` from the next one.
- `Update` and `Restore` are refused from the machine's own handlers.
- One call (`Update`, `Go`, `Fire`, `Start`) makes at most `MaxChangesPerCall` (1000) changes, those its handlers ask
  for included. Entries, exits or handlers of `Changed` that keep asking for the next change never settle: the call
  throws `InvalidOperationException` with the last states they went through, nothing of the round is left waiting,
  and the machine stays in the state it reached.
- A machine is in one state at a time. Two things that vary independently (movement and weapon) are two machines.
- States are declared in code. There is no file format and no visual editor.
- `Restore` gives the state's parents the same time and steps as the state.
- A way out by seconds follows the rule above at a fixed update rate; with steps of varying length it is taken on the
  first update on which the time reaches it.
- A way out by steps does not follow slow motion, and its length in seconds changes with the update rate.
- The time in a state counts up from zero (`Time`, `SummedTime`, `Steps`); there is no remaining time counted down.
  A countdown shown on screen is the state's length minus its time, which in single precision is not always the
  number a hand-kept `timer -= dt` holds on the same update.

## Another library

`StateMachine` is built for what runs every step. A workflow driven only by events, with parameters on its triggers,
asynchronous actions or a diagram exported from the configuration, is what
[Stateless](https://github.com/dotnet-state-machine/stateless) does well, and it works in a MicroEngine game as it is:
reference the package, fire its triggers from your scene, and add `(int)machine.State` to the state hash. It
allocates on every trigger that changes its state, so keep it for a few long-lived machines (a quest, a dialogue, a
menu flow), not for one per enemy.

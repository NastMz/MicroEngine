# Scenes

Every screen of a MicroEngine game (title, level, battle, pause menu, dialogue) is a `Scene`. Scenes live on a
stack owned by the game's `SceneManager`: overlays draw on top of the scene below and can freeze it, scene
changes are applied between updates, and optional transitions swap scenes at their midpoint. Each scene also
owns a coroutine runner and a tweener that stop when it leaves the stack.

## The `Scene` class

| Member | Purpose |
| --- | --- |
| `Update(float dt)`, `Draw(IRenderer r)` (abstract) | Called each fixed step and each rendered frame |
| `Enter()`, `Exit()` | Called when the scene is pushed and when it is popped |
| `Resume()` | Called when a scene pushed above this one is popped |
| `IsOverlay` | `true`: the scene below is drawn first (default `false`) |
| `BlocksUpdateBelow` | `true` (default): scenes below an overlay are not updated |
| `Game`, `Input`, `Audio`, `Font` | Shortcuts to the owning game's services |
| `Coroutines`, `Tweens` | Per-scene `CoroutineRunner` and `Tweener` |
| `Age` | Seconds this scene has been updated |
| `DrawUi(IRenderer ui)`, `UiContains(Vector2)`, `WorldCamera` | The interface drawn at the window's resolution over the world, where it takes the pointer, and the camera pushed around `Draw` ([The world view and the UI view](rendering.md#the-world-view-and-the-ui-view)) |

```csharp
public abstract class Scene
{
    // ...
    /// <summary>When true, the scene below is drawn first.</summary>
    public virtual bool IsOverlay => false;
    /// <summary>When true (default), scenes below an overlay are not updated.</summary>
    public virtual bool BlocksUpdateBelow => true;

    public virtual void Enter() { }
    public virtual void Exit() { }
    /// <summary>Called when a scene pushed above this one is popped.</summary>
    public virtual void Resume() { }
    public abstract void Update(float dt);
    public abstract void Draw(IRenderer renderer);
    // ...
}
```

Source: [`src/MicroEngine/Scenes/Scene.cs`](../../src/MicroEngine/Scenes/Scene.cs)

Each update a scene first advances its coroutines, then its tweens, then calls your `Update`.

## The scene stack

`Game.Scenes` is a `SceneManager`:

| Method | Effect |
| --- | --- |
| `Push(scene, transition?)` | Adds a scene on top (overlays, sub-screens) |
| `Pop(transition?)` | Removes the top scene; the one below gets `Resume()` |
| `Replace(scene, transition?)` | Pops the top scene and pushes another |
| `Reset(scene, transition?)` | Pops every scene, then pushes one (back to the title) |
| `Push(scene, onResult, transition?)` | Pushes a `Scene<TResult>`; when it calls `Finish(value)` it is popped and `onResult` receives the value |
| `Current`, `Count`, `Stack`, `InTransition` | Read-only state |

Changes are **queued**, not applied immediately: they run before and after the scene updates of a step, so a
scene can call `Pop()` from inside its own `Update` safely. Every push and pop resets input edges
(`InputMap.Reset`), so the key that opened a menu does not also activate its first option.

Only the top scene, plus any scenes under non-blocking overlays, are updated. Drawing starts at the top-most
non-overlay scene and goes up, so a pause menu draws over a frozen level.

### Overlays

The tutorial's pause menu: an overlay that leaves the round frozen underneath.

<!-- code: samples/GemGarden/part4-complete/Scenes/PauseScene.cs -->
```csharp
using MicroEngine;
using MicroEngine.Graphics;
using MicroEngine.Scenes;
using MicroEngine.UI;

namespace GemGarden.Scenes;

/// <summary>An overlay over the frozen round: resume it or go back to the title.</summary>
public sealed class PauseScene(MainGame game) : Scene
{
    /// <summary>The play scene is drawn first, below this one, and stops updating while this one is on top.</summary>
    public override bool IsOverlay => true;

    public override void Enter()
    {
        Audio.PauseMusic(true);
        Widgets.Content = new Panel(new Stack { Spacing = 4 }
            .Add(new Label("PAUSED") { Color = UiTheme.Default.Accent })
            .Add(new Button("RESUME", () => Game.Scenes.Pop()) { Width = 100 })
            .Add(new Button("QUIT TO TITLE", () => Game.Scenes.Reset(new TitleScene(game), Transition.Fade())) { Width = 100 }))
        { Padding = 8 };
        Widgets.FocusChanged += change =>
        {
            if (change.From is not null) Audio.Play("select");
        };
    }

    public override void Exit() => Audio.PauseMusic(false);

    public override void Update(float dt)
    {
        if (Input.Pressed("pause") || Input.Pressed("cancel")) Game.Scenes.Pop();
    }

    public override void Draw(IRenderer r) => r.FillRect(new RectF(0, 0, Game.Width, Game.Height), Color.Black.WithAlpha(0.5f));
}
```

Override `BlocksUpdateBelow => false` for an overlay that should let the scene below keep running.

### Scenes that return a value

A dialogue, a shop or a yes/no question can
derive from `Scene<TResult>` and end with `Finish(value)`. Pushed with `Game.Scenes.Push(scene, onResult)`, it is
popped (deferred, like `Pop`) and `onResult` receives the value after the scene's `Exit` and before the scene below
receives `Resume`. Only the first `Finish` counts; a result scene removed any other way (popped, replaced, the stack
reset) returns nothing, and one pushed with plain `Push` simply pops when it finishes.

## Transitions

A `Transition` covers the old scene during the first half of its duration, performs the scene change at
progress 0.5, and reveals the new scene during the second half. While the screen is being covered the stack is
not updated; during the reveal the new scene already updates, so it is alive when it appears.

| Factory | Default duration | Look |
| --- | --- | --- |
| `Transition.Fade(duration, color?)` | 0.5 s | Full-screen fade |
| `Transition.Iris(center, duration, color?)` | 0.8 s | Closing circle around a screen point |
| `Transition.Diamonds(duration, color?)` | 0.7 s | Grid of growing diamonds sweeping diagonally |
| `Transition.Wipe(duration, color?)` | 0.6 s | Horizontal wipe |

<!-- sdk-version: history -->
The colour defaults to black. A custom effect subclasses `Transition` and draws using `Cover` (0 clear, 1 fully
covered). If a change with a transition is requested while another transition runs, its own transition is dropped
and it applies as a change without one. In 0.4.0-alpha.1 such a change could apply before the playing transition
swapped its scenes; from 0.4.0-alpha.2 every change waits for that swap and keeps its order.

```csharp
Game.Scenes.Replace(new PlayScene(_game, progress), Transition.Iris(new Vector2(160, 70), 1.0f));
```

Source: [`games/CourtyardKey/Scenes/TitleScene.cs`](../../games/CourtyardKey/Scenes/TitleScene.cs)

## Coroutines

`Coroutines.Start(IEnumerator)` runs an iterator one step per update and returns a `CoroutineHandle`
(`IsFinished`, `Cancel()`). A coroutine may yield:

| Yield | Meaning |
| --- | --- |
| `null` | Continue next update |
| `Wait.Seconds(s)` | Pause for simulated seconds |
| `Wait.Steps(n)` | Pause for `n` updates (`1` is the next update) |
| `Wait.Until(() => condition)` | Pause until the condition is true (checked every update) |
| a `Tween` (what `Tweens.Add` returns) | Pause until the tween ends, and go on in that same update |
| another `IEnumerator` | Run it as a sub-routine and continue when it finishes |

Any other value throws `InvalidOperationException`. When the scene is popped, its coroutines are stopped.

`Wait.Seconds` counts down in single precision, as a loop written by hand does: at R updates a second it lasts
`seconds x R` updates, or one more when the steps add up to a hair under the time (at 60 updates a second 0.5 s is 30
updates and 1 s is 61). A wait that must last an exact number of updates is `Wait.Steps`; a call that must happen on an
exact update of a time in seconds is a timer ([When a timer is called](#when-a-timer-is-called)).

Courtyard Key's item-get sequence shows a typical cutscene:

```csharp
private System.Collections.IEnumerator ItemGetRoutine(Item item, int amount, Action? done)
{
    Mode = PlayMode.Cutscene;
    // ...
    if (major) Audio.PauseMusic(true);
    Audio.Play(major ? "fanfare_big" : item == Item.Gems ? "gem" : "fanfare");
    Burst(Hero.Position + new Vector2(0, -24), World.Fx.Sparkle, 18, additive: true);
    yield return Wait.Seconds(major ? 1.3f : 0.6f);
    Apply(item, amount);
    bool closed = false;
    ShowText(null, ItemText(item, amount), () => closed = true);
    yield return Wait.Until(() => closed);
    // ...
}
```

Source: [`games/CourtyardKey/Scenes/PlayScene.Events.cs`](../../games/CourtyardKey/Scenes/PlayScene.Events.cs)

## Tweens

`Tweens.Add(duration, apply, ease?, done?, delay?, scaled?, delaySteps?)` calls `apply` with eased progress 0..1 every
update for `duration` seconds, then calls `done`, and returns the `Tween`. The default easing is `Ease.OutQuad`; other curves
live in the `Ease` class ([`src/MicroEngine.Kernel/Math/MathX.cs`](../../src/MicroEngine.Kernel/Math/MathX.cs)).

```csharp
Tweens.Add(1.2f, t => _revealed = t, Ease.Linear, () =>
{
    game.Sfx("unlock", 0.9f);
    _target = justUnlocked;
    _walk = 0;
}, delay: 0.6f);
```

Source: [`games/MeadowRun/Scenes/MapScene.cs`](../../games/MeadowRun/Scenes/MapScene.cs)

### Waiting for a tween

A coroutine yields a tween to wait for it, so a cutscene is a list of lines, each one a movement that ends before the
next begins:

<!-- code: samples/Examples/Examples/CutsceneExample.cs#cutscene -->
```csharp
private IEnumerator Play()
{
    // A tween is something a coroutine waits for: the next line runs in the update the curtain is fully open.
    yield return Tweens.Add(0.5f, t => Curtain = 1 - t, Ease.OutCubic);
    _show.Begin();
    foreach (var dancer in Dancers)                                         // one after another
        yield return Tweens.Add(0.25f, t => dancer.Hop = 4 * t * (1 - t), Ease.Linear);
    yield return Wait.Until(() => _show.Current == Show.Act.Over);
    yield return Wait.Steps(10);                                            // ten updates, whatever the rate
    yield return Tweens.Add(0.5f, t => Curtain = t, Ease.InQuad);
    Finished = true;
}
```

The `Tween` is also the way to end one early: `Cancel()` stops it where it is (no further value, `done` is not
called), `Complete()` jumps to its final value and calls `done` (skipping a cutscene, closing a menu in the middle of
its slide), `IsFinished` says whether it is over either way and `Progress` how far along it is. A coroutine that waits
for a tween goes on when the tween is cancelled or completed too. `Tweens.Clear()` cancels all of them, and popping
the scene does as well. A tween's `apply` or `done` may add tweens, cancel or complete any tween (its own included)
and clear them all; a tween added there advances from the next update.

### The time a tween has played

`Elapsed` and `Remaining` give what a tween has played and has left, in seconds (in updates for one added with
`AddSteps`). `Elapsed` is the exact one; `Remaining` is the length minus `Elapsed` rounded to single precision, so in
seconds the two may add up to the length's last digit more or less. `Elapsed` is the steps added one at a time in single precision, the number the loop
`for (t = 0; t < seconds; t += EngineStep)` holds on the same update, so a drawing that works from seconds (a bob, a
blink, a glow fed to a sine) reads the tween instead of keeping such a loop:

```csharp
private Tween? _bubble;

private IEnumerator ShowBubble(Actor actor)
{
    _bubbleOn = actor;
    yield return _bubble = Tweens.Add(0.7f, _ => { });      // nothing to apply: the drawing reads the time
    _bubbleOn = null;
}

// in Draw:   float t = _bubble?.Elapsed ?? 0;     the seconds the bubble has been up
```

### Holding a tween

`tween.Paused = true` holds a tween where it is: it applies no value, counts neither its delay nor its length, and a
coroutine that waits for it goes on waiting. Set it every update for a tween that runs only while a condition holds:

```csharp
_tag = Tweens.Add(2.2f, t => _tagShown = t, Ease.Linear);   // the room's name, in and out
// in Update:
_tag.Paused = _banner.Showing;                              // its time stops while a banner covers it
```

A paused tween is still completed or cancelled as any other, and whether it is paused is in the state hash. Tweens
that stop together are a `Tweener` of their own, which advances only when its `Update` is called
([Timers outside a scene](#timers-outside-a-scene)).

### When a tween applies its values

- **At once.** `Tweens.Add` applies the starting value (`ease(0)`) before it returns, so what the tween moves is in
  place in the frame it is added: something that slides in from outside the screen or fades in from nothing is never
  drawn for one frame where it was. With a `delay`, the tween leaves its target alone until the update the delay ends
  on, which applies the starting value.
- **Then once per update, first of all.** In each update the scene advances its tweens, then its coroutines, then its
  systems (timers, machines) and its `Update`. A tween added anywhere in an update (by a coroutine, a timer or
  `Update`) advances for the first time in the next one, so its values do not depend on where it was added, and the
  coroutine that waits for it goes on in the very update the final value is applied.
- **Like the loop it replaces.** A tween adds each update's step to its time in single precision and applies
  `ease(time / duration)`, exactly as this loop does, value for value on every update:

  ```csharp
  for (float t = 0; t < seconds; t += EngineStep) { apply(ease(t / seconds)); yield return null; }
  apply(1);
  ```

  so `yield return Tweens.Add(seconds, apply, ease)` replaces it without moving anything. At R updates a second a
  tween lasts `seconds x R` updates, or one more when the steps add up to a hair under the length (at 60 updates a
  second 0.5 s is 30 updates; 0.9 s is 55, the value on the 54th being a hair under 1).
- **In updates, when it must be exact.** `Tweens.AddSteps(steps, apply, ease?, done?, delaySteps?)` lasts exactly
  `steps` updates and applies `ease(1 / steps)`, `ease(2 / steps)`... It counts updates, not time: its length in
  seconds changes with the update rate. A tween in seconds takes a delay in updates too
  (`Tweens.Add(0.5f, apply, delaySteps: 2)`): the starting value is applied on that update.

### A tween and a coroutine started in `Enter`

Each follows its own rule from the moment it is created, and the two rules differ by one update:

- A **tween** holds its starting value when `Add` returns and advances on every update after it. Added in `Enter`,
  it advances on the scene's first update.
- A **coroutine** runs nothing when `Start` returns; its first line runs on the next update, wherever it was started
  (its body is the game's rules, and they run in the scene's update, never in the middle of whoever called `Start`).
  Started in `Enter`, its first line runs on the scene's first update, after the tweens advanced.

So a tween that the first line of a coroutine adds holds its starting value on the scene's first update and advances
on the second: one update behind the same tween added in `Enter`. Both are right; they are different moments. A fade
that opens a scene is one line in `Enter`:

```csharp
public override void Enter() => Tweens.Add(0.5f, t => _fade = 1 - t, Ease.Linear);
```

and a scene that used to start that fade from a coroutine, and keeps recorded runs of it, gives the tween the
coroutine's update with `delaySteps: 1`: the same value on every update.

### Which clock

Tweens keep the engine's time: a menu that slides or a cutscene that fades goes on while the world is slowed or
frozen by a hitstop. Pass `scaled: true` for a tween that belongs to the world (a squash on the object that was hit,
a door that opens): it advances by the step of the world's clock, so it slows down and stops with everything else.

### A tween on an object

A tween that writes to an entity outlives it unless it is told: `Tweens.Add(...).Bind(Objects, entity)` cancels the
tween once the entity is no longer alive, instead of applying another value through a dead id.

```csharp
Tweens.Add(0.3f, t => Objects.Local(coin).Scale2D = new Vector2(1 + t), scaled: true).Bind(Objects, coin);
```

A value that goes through more than two keys, several values moving together, or named moments along the way are a
`Track<T>` and a `Timeline`: [Animation](../guide/animation.md).

## Timers

`Timers.After(seconds, action)` calls an action once and `Timers.Every(seconds, action, times)` calls it at
intervals, until its count ends or `Timers.Cancel(handle)` stops it. Timers run before the scene's `Update` on the
step it receives, so a hitstop or slow motion on the world's clock holds them too; pass `unscaled: true` for one that
must keep running (a pause menu's blink). They end with the scene and are part of its state hash. Use a timer for a
single delayed or repeated call and a coroutine for a sequence of steps.

### When a timer is called

A timer in seconds is called on the update on which the time since it was added reaches its delay. Time is counted in
double precision, so at a fixed update rate the update can be worked out before running anything, and it is the same
wherever in a run the timer is added:

> `seconds` at R updates a second is exactly `seconds x R` updates when that product is a whole number (0.5 s at 60:
> 30; 1.9 s at 60: 114; 4 s at 144: 576), and the next whole number when it is not (0.1 s at 144: 15).

A repeating timer keeps what is left over, so its n-th call follows the same rule for `n x seconds`:
`Every(0.1f, ...)` at 60 updates a second is called every 6 updates for as long as it runs, and `Every(0.04f, ...)`
(2.4 updates) on updates 3, 5, 8, 10, 12, 15. A state machine's `After` follows the same rule
([Time in a state](../guide/state-machines.md#time-in-a-state)), so a timer and a state of the same length end on the
same update.

The rule holds because a step that is `1 / R` for a whole rate R (what the engine gives, also at half or a quarter
speed) is counted as exactly `1 / R`, and the time is a number of updates times it, never a running sum of `float`s.
It holds at any rate up to 1000 updates a second for delays of a day, and a timer every second is called on every
R-th update for a day (both checked to 24 hours). A delay is taken as it is written, to the seven digits a `float`
holds, and counts as reached within a hundred-thousandth of a second, never within more than a hundredth of an update:
enough for a delay worked out in single precision (`3 * 0.3f`), too little to call anything an update early. With
steps that are not `1 / R` (a varying step, a clock scale such as 0.3) the steps are summed, and the timer is called
on the first update on which the sum reaches the delay.

`Timers.AfterSteps(steps, action)` and `Timers.EverySteps(steps, action, times)` count updates instead of seconds, for
a game that thinks in frames and for a delay kept by hand (`t -= dt; if (t <= 0)`) that moves onto a timer without
changing the update it fires on. Steps count updates, not time: slow motion does not stretch them, their length in
seconds changes with the update rate, and an update of zero seconds (the world frozen) is not counted.
`Timers.Remaining(handle)` gives what is left of a timer, in the unit it was added with. A handle belongs to the
`Timers` that gave it: on another one it cancels nothing and names no timer.

Timers that are due on the same update are called in the order they were added, whatever their delays and whether
they count seconds or updates. Two calls that must happen in a given order on one update are added in that order.

A repeating timer whose interval is shorter than the step is called once for every interval that passed, up to
`Timers.MaxCallsPerUpdate` (1000) calls in one update; what was due beyond that is dropped, and its next call is one
interval later.

A repeating timer in seconds has no form that starts counting again from the whole interval at each call, as a
countdown kept by hand does when it drops what was left over (`t -= dt; if (t <= 0) t = period`). At one update
rate that count is `EverySteps(StepCount.CountedDown(period, step), ...)`.

`Every` and `EverySteps` take the time of the first call when it is not one interval. `first: 0` is a beat that
starts at once: it is called on the next update and then one interval after every call, so at 60 updates a second
`Every(0.5f, Beat, first: 0)` beats on updates 1, 31 and 61 (in updates, `first: 0` and `first: 1` are the same wait).
A time above zero is what was left of a repeating timer that a save puts back: the calls after it are whole intervals
after that time, counted from when the timer was added, which keeps it on the updates the saved timer would have had.

### A timer that counts only at times

`Timers.SetPaused(handle, paused)` holds one timer: it counts nothing and is not called, `Remaining` stands still, and
it goes on from where it was. The count kept is exact for a timer in updates and for one in seconds by the exact rule.
On a set created with `TimeCounting.Summed` a timer in seconds is a time on a single-precision clock that went on
while it was held, so after a pause its `Remaining` may differ in the last digit and its call may come one update
earlier or later; a timer of such a set that must keep its update through pauses counts in updates (`EverySteps`). A call that counts only while a condition holds sets it every update:

```csharp
// A heartbeat while the hero is nearly out of health: at once, then 0.9 s of that time after every beat.
_beat = Timers.Every(0.9f, () => Audio.Play("heartbeat"), first: 0);

public override void Update(float dt)
{
    Timers.SetPaused(_beat, Hero.Health > 1 || Mode != PlayMode.Play);   // takes effect from the next update
    // ...
}
```

`Timers.IsPaused(handle)` reads it back, a timer may pause itself from its action, and whether a timer is paused is in
the state hash. Several timers that stop together (everything that belongs to the play field while a dialogue is
open) are a `Timers` of their own, stepped only then: see [Timers outside a scene](#timers-outside-a-scene).

### Zero, and steps that are no time

One rule for timers, state machines and tweens:

- **An update of zero seconds advances nothing and makes nothing happen by time.** No timer is called, no way out by
  seconds or by steps is taken, no tween applies a value or ends; a machine still runs its state's `OnUpdate` and
  checks its `When` conditions. That is what a frozen world gives the timers and machines of its scene.
- **A step that is negative, infinite or not a number is taken as zero.** It cannot stop a timer for good, end a tween
  or run a repeating timer without end.
- **A length of zero happens on the next update that has time**: `After(0, ...)` and `AfterSteps(0, ...)` on a timer or
  a machine, and a tween of zero seconds or zero updates (it applies its starting value when it is added and its
  final value on that update). Zero and one update are the same length.
- **A negative, infinite or not-a-number length is refused** (`ArgumentOutOfRangeException`) by timers, machines and
  tweens.

### Timers outside a scene

`Scene.Timers` is a `Timers` the scene steps. The rules of a game kept in a plain class (a stage, a board, a match
that tests step without a scene) create their own and step it:

```csharp
public sealed class Stage
{
    private readonly Timers _timers = new();

    public void BossDefeated()
    {
        _timers.After(2.6f, BigExplosion);
        _timers.After(3.4f, Fanfare);
    }

    public void Update(float dt)
    {
        _timers.Update(dt);                 // the due ones are called here, in the order they were added
        // the rules
    }

    public void HashState(StateHasher hash) => hash.Add(_timers);
}
```

`Update(dt, unscaledDt)` steps two clocks, the second for timers added with `unscaled: true`. A
[state machine](../guide/state-machines.md) needs no scene either: its owner calls `Update`. A save cannot hold a
timer's action; an object that is saved with timers waiting writes `Remaining` for each and adds them again when it is
loaded (`After(remaining, ...)`, or `Every(seconds, ..., first: remaining)`).

A `Timers` counts only when it is stepped, so a set of its own is also a clock the game can stop: the timers of the
play field in a `Timers` that `Update` steps only while no dialogue is open all hold together and go on together,
with no call per timer. The same holds for tweens: a `Tweener` you create advances when you call its `Update`.

```csharp
private readonly Timers _field = new();      // ambience, spawns, the room's own clocks

public override void Update(float dt)
{
    if (Mode == PlayMode.Play) _field.Update(dt);
    // ...
}

public override void HashState(StateHasher hash) => hash.Add(_field);
```

## How seconds are counted

Every piece that takes a time in seconds counts it one of two ways, and every one of them also takes a time in
updates:

| Piece | Counts seconds | At 60 updates a second, 0.9 s and 1 s last | In updates |
| --- | --- | --- | --- |
| `Timers.After`, `Timers.Every` | the exact rule: `seconds x R` updates | 54 and 60 | `AfterSteps`, `EverySteps` |
| A state machine's `After` | the exact rule | 54 and 60 | `AfterSteps` |
| A tween's length (`Tweens.Add`) | a single-precision sum that reaches the length: `t += step` until `t >= seconds` | 55 and 61 | `AddSteps` |
| `Wait.Seconds` | a single-precision countdown: `t -= step` until `t <= 0` | 55 and 61 | `Wait.Steps` |

The exact rule is the one to write new rules on: its updates can be worked out before running anything
([When a timer is called](#when-a-timer-is-called)). Tweens and waits keep the arithmetic of the loops they replace
in a cutscene, so a sequence written as loops moves onto them without moving a frame; they can last one update more
than the rule when the steps add up to a hair under the time.

`StepCount` turns seconds into updates by each of those ways, at a step that stays the same, so any piece can be
given the count of any other and a length stays written in seconds:

| `StepCount` | The loop it counts | Who counts that way |
| --- | --- | --- |
| `Exact(seconds, step)` | none: `seconds / step`, rounded up | timers, a machine's `After` |
| `SummedTo(seconds, step)` | `t += step; if (t >= seconds)` from 0 | a tween's length |
| `SummedPast(seconds, step)` | `t += step; if (t > seconds)` from 0 | a timer kept by hand with `>` |
| `CountedDown(seconds, step)` | `t -= step; if (t <= 0)` from `seconds` | `Wait.Seconds`, a countdown kept by hand |

```csharp
yield return Wait.Steps(StepCount.Exact(1f, EngineStep));                     // 60 updates at 60 a second, not 61
Tweens.AddSteps(StepCount.Exact(0.9f, EngineStep), t => _fade = t);           // 54, where Tweens.Add(0.9f, ...) is 55
Timers.EverySteps(StepCount.CountedDown(0.9f, EngineStep), Beat);             // 55: the countdown this timer replaces
```

A count made this way is a number of updates at one rate: it does not follow slow motion, and it is worked out again
when the rate changes.

### A game that already has its timers

A game with recorded runs, or a feel tuned on timers kept by hand, moves them onto the engine without changing the
update anything happens on:

- **A timer that starts from zero** (`t = 0` when a phase begins, `t += dt`, `if (t > seconds)`) is a state of a
  machine with a condition on its `SummedTime`, which is that `float` bit for bit at any rate and through slow
  motion ([A timer that was kept by hand](../guide/state-machines.md#a-timer-that-was-kept-by-hand)); or, at one
  rate, `AfterSteps(StepCount.SummedPast(seconds, step), ...)`.
- **A countdown** (`t = seconds`, `t -= dt`, `if (t <= 0)`) is `AfterSteps` or `EverySteps` with
  `StepCount.CountedDown(seconds, step)`.
- **A scheduler on a clock that keeps running** (`time += dt`, a list of `time + delay`, called when
  `time >= at`) is `new Timers(TimeCounting.Summed)`. On such a clock a delay takes N or N + 1 updates depending on
  where the clock stands when it is asked for (0.9 s at 60 updates a second: 54 or 55), so no table gives its
  count; the summed `Timers` keeps the same single-precision clock (`Time`) and works out each call as the game did.
  `After`, `Every`, pausing, `Remaining` and the state hash work as on any `Timers`; timers in updates count the
  same either way. A scheduler that called the last added of two actions due on one update first adds those two in
  the other order.
  A repeating timer of such a set is the time of its next call moved on by the interval at every call
  (`at += interval`) and called while that time is not above the clock (`while (at <= time)`): one call for every
  interval that passed. A scheduler that looks once an update (`if (at <= time)`) calls on the same updates for any
  interval that is not shorter than the step; with a shorter one it falls behind and calls once on every update
  (`Every(0.016f, ...)` at 60 updates a second: 20,000 calls in 20,000 updates, where the timer makes 20,830), and
  that one is `EverySteps(1, ...)`. A scheduler that gathers time and takes intervals away from it
  (`t += dt; while (t >= interval) t -= interval`) rounds differently and is not this clock.

`TimeCounting.Summed` and `SummedTime` drift as any single-precision sum does (a tenth of a second after ten minutes
at 60 updates a second), which is why they are not the default.

## Scene systems

A scene system is a part of a scene that the engine runs for it. Derive from `SceneSystem`, add it with
`Systems.Add`, and the engine starts it, steps it before the scene's `Update` (and once more after it, in
`LateUpdate`), adds its `HashState` to the scene's state hash and stops it when the scene leaves the stack. The scene
writes none of those calls. `Timers` is one and so is `Machines`, which steps the scene's own
[state machines](../guide/state-machines.md); `Physics` is the scene's physics world and `Sounds` its listener and
sound emitters ([Sounds with a place](audio.md#sounds-with-a-place)); a component store is another.

<!-- code: samples/Examples/Examples/SystemsExample.cs#system -->
```csharp
/// <summary>The time of day, shared by whatever in the scene wants to read it.</summary>
public sealed class DayCycle : SceneSystem
{
    /// <summary>0 at dawn, 0.5 at dusk, back to 0 after a full day.</summary>
    public float Time { get; private set; }
    public float DayLength { get; init; } = 4f;
    public bool IsNight => Time >= 0.5f;

    // Called by the engine before the scene's Update, with the same step.
    protected override void Update(float dt) => Time = (Time + dt / DayLength) % 1f;

    // The engine adds it to the scene's state hash: a deterministic run covers the system with no code in the scene.
    public override void HashState(StateHasher hash) => hash.Add(Time);
}
```

<!-- code: samples/Examples/Examples/SystemsExample.cs#use -->
```csharp
public override void Enter()
{
    _day = Systems.Add(new DayCycle());          // started now, stepped every update, stopped when the scene leaves
    Timers.Every(0.5f, () =>                     // the scene's time: it slows and freezes with the world's clock
    {
        if (_day.IsNight) _stars.Add(new Vector2(Game.Random.Next(20, 300), Game.Random.Next(30, 110)));
        else _stars.Clear();
    });
}

public override void Update(float dt)
{
    if (Input.Pressed("pause")) Game.Scenes.Pop();
}
```

| Hook | Called |
| --- | --- |
| `Start()` | once, when the scene is on the stack: before `Enter` for a system added earlier, at once for one added later |
| `Update(dt)` | every step the scene is updated, after its coroutines, tweens and widgets and before `Scene.Update`, with the same step |
| `LateUpdate(dt)` | after `Scene.Update` in the same step, before the world releases what was destroyed |
| `BeginDraw(blend)` | once per drawn frame before `Scene.Draw`; it must not change simulation state |
| `HashState(hash)` | when the state hash is computed, after the scene's world and widgets and before `Scene.HashState` |
| `Stop()` | once, after `Exit`, or when the system is removed |

A scene has one system per type: `Systems.Get<T>()` finds it. Systems run by `Order` (lower first), then in the order
they were added, and stop in reverse. A scene under a blocking overlay is not updated and neither are its systems.

`Game.Scenes.AddSystem(scene => ...)` gives a system to every scene that is pushed (return null for a scene that gets
none), and `Game.Scenes.Entered` and `Exited` report scenes going onto and off the stack. A module uses them from its
`Configure` so that it lives in the game's scenes with no code in them
([Modules and the frame schedule](lifecycle.md#modules-and-the-frame-schedule)).

## The scene world

Every scene can hold its objects in a world,
`Objects` (an `IWorld`), created the first time the scene reads it; a scene that never reads it has none. Create it
outside drawing, from `Enter`, `Update` or the scene's constructor: the world is simulation state, so reading `Objects`
for the first time from `Draw` or `DrawUi` throws an `InvalidOperationException` (a scene whose drawing alone reads the
world, for its `Blend`, reads `Objects` once in `Enter`). The world
holds entities: each has an `EntityId` (a slot and a generation, so the id of a destroyed entity never reaches the entity
that reuses its slot), a `Transform` relative to an optional parent (stored in 3D; `Position2D`, `Rotation2D` and
`Scale2D` read and write the 2D part) and typed attachments, which are your own classes (`Attach`, `TryGet`, `Get`,
`Detach`; `All<T>()` walks every attachment of a type, `Children(parent)` the children of an entity and
`Children<T>(parent)` the attachments of a type among them). `SceneWorld` is the engine's implementation; game code
programs against `IWorld`. The rules a game can rely on:

- **Creating** an entity takes effect at once: its id is valid and its transform writable. A walk over `All<T>()` or
  `Children(parent)` that is already running does not visit it; every later one does. There is no spawn queue to flush.
- **Destroying** an entity takes effect at once for queries: `IsAlive` is false, `Count` drops and every walk skips it
  and its children. Its transform and attachments stay readable until the world ends the step; then attachments that
  implement `IDestroyedCallback` are told, in the order the entities were destroyed, and the slot is released.
- **Order**: `All<T>()` walks attachments in the order they were attached, and destroying entities never reorders the
  rest, so rules that take the first match or consume random numbers in update order behave the same every run.
  `Children(parent)` and `Children<T>(parent)` walk the children in the order they were given that parent.
  `foreach` over any of the three allocates nothing.
- **Groups**: an entity with children is a group (the actors of a room, the pieces on a board, the items in a chest).
  `Children<T>(group)` walks the attachments of type `T` of its direct live children and skips the children that have
  none; its enumerator also gives the child's id (`Entity`). Destroying the group destroys what is in it. Attachments
  are found by the type they were attached under: actors attached as `Actor` are walked with `Children<Actor>(room)`,
  and a kind among them is picked with `is`. `Count()`, `Any()`, `FirstOrDefault()` and `TryFirst(out first)` on either
  walk answer without allocating (`Count()` walks the children). A group that does not exist has no members: the walk
  of `EntityId.None` or of an entity that was destroyed is empty, so "the actors of the room that is leaving" needs no
  check for whether a room is leaving. An id that another world issued is still refused.
- **Drawing between steps**: `DrawPosition2D(id)` and `WorldMatrix(id)` blend each entity from where it was at the
  start of the step to where it is now, by the world's `Blend`; at blend 1, or for an entity that did not move, they
  return exactly the simulated transform. A new, `Teleport`ed or re-parented entity is drawn where it is until the
  next step. `Blend` is 1 when the world did not step in the engine's latest step (its scene was paused or under an
  overlay), so a frozen world is drawn as its last step instead of rocking between its last two. A `Camera2D` the
  rules move is drawn the same way by setting its `DrawPosition` to the `DrawPosition2D` of an entity that follows it
  ([Camera](rendering.md#camera)).
- **Clock**: each world has a `WorldClock` that advances with the world's step: `Scale` slows it down (0 pauses it),
  `Freeze(seconds)` stops whole steps for a hitstop (the longer freeze wins), and a world that does not step consumes
  no time. At scale 1 the step it reports is exactly the engine's.
- **State hash**: the world adds its ids, hierarchy, transforms, which attachments each entity has, the state of
  attachments that implement `IStateHashed`, and its clock; drawing never changes it.

The engine steps a scene's world with the scene. While the scene is updated, each step starts before its tweens,
coroutines and `Update`, and ends after them (releasing what was destroyed); `Update` then receives the step on the
world's clock: the same `dt` at scale 1, scaled in slow motion, 0 during a freeze. The scene's `Age`, coroutines and
tweens keep the engine's time (a tween added with `scaled: true` follows the world's), and `EngineStep` is the engine's step before the clock scales or freezes it (the same
value every update, `1 / UpdateRate`; it is what `Update` receives when the scene has no world). Advance what keeps
moving through a hitstop or slow motion, such as play time, camera shake or particles, by `EngineStep`:

```csharp
public override void Update(float dt)   // 0 while Objects.Clock is frozen
{
    camera.Update(EngineStep);          // the shake decays during a hitstop
    if (dt == 0) return;
    // the rules, by dt
}
```
 Before the scene is drawn, the engine sets the world's `Blend`: the frame's blend while
the scene plays, 1 while it is frozen under a blocking overlay or by a transition, so a paused level stays still
instead of rocking between its last two updates, with no code in the game. The world's state is part of the scene's
section of the state hash.

A world you create yourself (`new SceneWorld()`, for a tool or a test) is driven by its owner:
`BeginStep(Game.UpdateCount, dt)` before its step (it returns the step on its clock), `EndStep()` after it, and
`BeginDraw(Game.UpdateCount, Game.FrameBlend)` before drawing it.

## Related

- [Lifecycle](lifecycle.md): where scene updates sit in a frame
- [UI](ui.md): dialogue and menus used inside scenes

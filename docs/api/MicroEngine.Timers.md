# Class Timers

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine](MicroEngine.md)  
Assembly: MicroEngine.Kernel.dll  
Guide: [Graphics](../manual/rendering.md)  

Calls actions after a time or at intervals, counted in seconds or in updates. Whatever owns it calls
[Update](MicroEngine.Timers.md#MicroEngine_Timers_Update_System_Single_) once per step: a scene has one of its own (<code>Scene.Timers</code>), and the rules of a game
kept in a plain class (a stage, a board, a match that tests step without a scene) create theirs. Its state takes
part in the state hash.

```csharp
public sealed class Timers : IStateHashed
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[Timers](MicroEngine.Timers.md)

#### Implements

[IStateHashed](MicroEngine.Kernel.IStateHashed.md)

## Examples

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
        _timers.Update(dt);
        // the rules
    }

    public void HashState(StateHasher hash) => hash.Add(_timers);
}
```

## Remarks

<p>
A timer in seconds is called on the update on which the time since it was added reaches its delay. At a fixed rate
of R updates a second that is after exactly <code>seconds x R</code> updates when the product is a whole number
(0.5 seconds at 60: 30) and after the next whole number otherwise; a repeating timer keeps what is left over, so
its n-th call follows the same rule for <code>n x seconds</code>. The rule holds for a step that is <code>1 / R</code> for a
whole R, which is counted as exactly that; any other step is summed as given. A time counts as reached within a
hundred-thousandth of a second of it, and never within more than a hundredth of an update. A timer in updates counts the updates that have time.
</p>
<p>
An update whose step is zero, negative, infinite or not a number advances nothing and calls nothing, so a delay of
zero seconds or zero updates is called on the next update that has time. A repeating timer whose interval is
shorter than the step is called once per interval that passed, at most [MaxCallsPerUpdate](MicroEngine.Timers.md#MicroEngine_Timers_MaxCallsPerUpdate) times in
one update; what is left beyond that is dropped and its next call is one interval later.
</p>
<p>
Timers that are due on the same update are called in the order they were added, whatever their delays and
however they count. A timer added by an action waits for the next update; an action may cancel or pause any timer,
its own included. A [TimerHandle](MicroEngine.TimerHandle.md) belongs to the [Timers](MicroEngine.Timers.md) that gave it.
</p>
<p>
A timer can be paused ([SetPaused](MicroEngine.Timers.md#MicroEngine_Timers_SetPaused_MicroEngine_TimerHandle_System_Boolean_)): it keeps what it counted and goes on from there, for a call that
counts only while a condition holds. A whole set that counts only at times is a [Timers](MicroEngine.Timers.md) of its own,
stepped only then. By the exact rule and in updates the count kept is exact. On a set that counts
[Summed](MicroEngine.TimeCounting.md) a timer is a time on a single-precision clock that went on while it was
paused, so it is worked out again where the clock then stands: [Remaining](MicroEngine.Timers.md#MicroEngine_Timers_Remaining_MicroEngine_TimerHandle_) may differ in its last
digit after the pause, and the call may come one update earlier or later than the count kept; a timer that
must keep its update through pauses counts in updates.
</p>
<p>
[Summed](MicroEngine.TimeCounting.md), given when the [Timers](MicroEngine.Timers.md) is created, counts seconds as a scheduler
written by hand does, for a game that moves one here and keeps the update of every call; see
[TimeCounting](MicroEngine.TimeCounting.md). Timers in updates count the same either way.
</p>

## Constructors

### <a id="MicroEngine_Timers__ctor"></a> Timers\(\)

Creates a set of timers that counts seconds by the exact rule.

```csharp
public Timers()
```

### <a id="MicroEngine_Timers__ctor_MicroEngine_TimeCounting_"></a> Timers\(TimeCounting\)

Creates a set of timers that counts seconds as <code class="paramref">counting</code> says.

```csharp
public Timers(TimeCounting counting)
```

#### Parameters

`counting` [TimeCounting](MicroEngine.TimeCounting.md)

#### Exceptions

 [ArgumentOutOfRangeException](https://learn.microsoft.com/dotnet/api/system.argumentoutofrangeexception)

<code class="paramref">counting</code> is not one of the values of [TimeCounting](MicroEngine.TimeCounting.md).

## Fields

### <a id="MicroEngine_Timers_MaxCallsPerUpdate"></a> MaxCallsPerUpdate

The most calls one repeating timer gets in one update; what is due beyond them is dropped.

```csharp
public const int MaxCallsPerUpdate = 1000
```

#### Field Value

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

## Properties

### <a id="MicroEngine_Timers_Count"></a> Count

How many timers are waiting.

```csharp
public int Count { get; }
```

#### Property Value

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_Timers_Counting"></a> Counting

How the timers in seconds are counted; set when the [Timers](MicroEngine.Timers.md) is created.

```csharp
public TimeCounting Counting { get; }
```

#### Property Value

 [TimeCounting](MicroEngine.TimeCounting.md)

### <a id="MicroEngine_Timers_Time"></a> Time

The seconds this [Timers](MicroEngine.Timers.md) has been stepped: with [Summed](MicroEngine.TimeCounting.md), the
single-precision sum of the steps, bit for bit the clock a game keeps with <code>time += dt</code>; otherwise the time
as accurate as a <code>float</code> holds.

```csharp
public float Time { get; }
```

#### Property Value

 [float](https://learn.microsoft.com/dotnet/api/system.single)

## Methods

### <a id="MicroEngine_Timers_After_System_Single_System_Action_System_Boolean_"></a> After\(float, Action, bool\)

Calls <code class="paramref">action</code> once, <code class="paramref">seconds</code> from now.

```csharp
public TimerHandle After(float seconds, Action action, bool unscaled = false)
```

#### Parameters

`seconds` [float](https://learn.microsoft.com/dotnet/api/system.single)

The delay; 0 calls it in the next update that has time.

`action` [Action](https://learn.microsoft.com/dotnet/api/system.action)

What to call.

`unscaled` [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

True to count the second clock of [Update](MicroEngine.Timers.md#MicroEngine_Timers_Update_System_Single_) (a scene's engine step), so the timer runs through slow motion and a frozen world.

#### Returns

 [TimerHandle](MicroEngine.TimerHandle.md)

#### Exceptions

 [ArgumentOutOfRangeException](https://learn.microsoft.com/dotnet/api/system.argumentoutofrangeexception)

<code class="paramref">seconds</code> is negative or not a number.

### <a id="MicroEngine_Timers_AfterSteps_System_Int32_System_Action_System_Boolean_"></a> AfterSteps\(int, Action, bool\)

Calls <code class="paramref">action</code> once, on the <code class="paramref">steps</code>-th update from now: for a game that thinks in
frames, and for a hand-kept timer moved here without changing the update it fires on. It counts updates, not time:
slow motion does not stretch it, and an update of zero seconds (a frozen world) is not counted.

```csharp
public TimerHandle AfterSteps(int steps, Action action, bool unscaled = false)
```

#### Parameters

`steps` [int](https://learn.microsoft.com/dotnet/api/system.int32)

The delay in updates; 0 and 1 both call it in the next update that has time.

`action` [Action](https://learn.microsoft.com/dotnet/api/system.action)

What to call.

`unscaled` [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

True to count the updates of the second clock of [Update](MicroEngine.Timers.md#MicroEngine_Timers_Update_System_Single_).

#### Returns

 [TimerHandle](MicroEngine.TimerHandle.md)

#### Exceptions

 [ArgumentOutOfRangeException](https://learn.microsoft.com/dotnet/api/system.argumentoutofrangeexception)

<code class="paramref">steps</code> is negative.

### <a id="MicroEngine_Timers_Cancel_MicroEngine_TimerHandle_"></a> Cancel\(TimerHandle\)

Cancels a timer; false when it already ended or was cancelled. A timer may cancel itself from its action.

```csharp
public bool Cancel(TimerHandle handle)
```

#### Parameters

`handle` [TimerHandle](MicroEngine.TimerHandle.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Timers_Clear"></a> Clear\(\)

Cancels every timer.

```csharp
public void Clear()
```

### <a id="MicroEngine_Timers_Every_System_Single_System_Action_System_Int32_System_Boolean_System_Nullable_System_Single__"></a> Every\(float, Action, int, bool, float?\)

Calls <code class="paramref">action</code> every <code class="paramref">seconds</code>, the first time one interval from now.

```csharp
public TimerHandle Every(float seconds, Action action, int times = 0, bool unscaled = false, float? first = null)
```

#### Parameters

`seconds` [float](https://learn.microsoft.com/dotnet/api/system.single)

The interval, above zero. A step longer than the interval calls the action once per interval that passed, up to [MaxCallsPerUpdate](MicroEngine.Timers.md#MicroEngine_Timers_MaxCallsPerUpdate).

`action` [Action](https://learn.microsoft.com/dotnet/api/system.action)

What to call.

`times` [int](https://learn.microsoft.com/dotnet/api/system.int32)

How many calls before the timer ends; 0 (the default) repeats until it is cancelled.

`unscaled` [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

True to count the second clock of [Update](MicroEngine.Timers.md#MicroEngine_Timers_Update_System_Single_).

`first` [float](https://learn.microsoft.com/dotnet/api/system.single)?

Seconds before the first call, when it is not one interval. 0 is a beat that starts at once: it is called on
the next update, and then one interval after every call (at 60 updates a second, <code>Every(0.5f, beat, first: 0)</code>
beats on updates 1, 31, 61). A time above zero is what was left of a repeating timer that a save puts back: the
calls after it are whole intervals after <code class="paramref">first</code>, counted from when the timer was added, which
keeps the restored timer on the updates the saved one would have had.

#### Returns

 [TimerHandle](MicroEngine.TimerHandle.md)

#### Exceptions

 [ArgumentOutOfRangeException](https://learn.microsoft.com/dotnet/api/system.argumentoutofrangeexception)

<code class="paramref">seconds</code> is not above zero, or <code class="paramref">times</code> or <code class="paramref">first</code> is negative.

### <a id="MicroEngine_Timers_EverySteps_System_Int32_System_Action_System_Int32_System_Boolean_System_Nullable_System_Int32__"></a> EverySteps\(int, Action, int, bool, int?\)

Calls <code class="paramref">action</code> every <code class="paramref">steps</code> updates, the first time that many updates from now.

```csharp
public TimerHandle EverySteps(int steps, Action action, int times = 0, bool unscaled = false, int? first = null)
```

#### Parameters

`steps` [int](https://learn.microsoft.com/dotnet/api/system.int32)

The interval in updates, above zero.

`action` [Action](https://learn.microsoft.com/dotnet/api/system.action)

What to call.

`times` [int](https://learn.microsoft.com/dotnet/api/system.int32)

How many calls before the timer ends; 0 (the default) repeats until it is cancelled.

`unscaled` [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

True to count the updates of the second clock of [Update](MicroEngine.Timers.md#MicroEngine_Timers_Update_System_Single_).

`first` [int](https://learn.microsoft.com/dotnet/api/system.int32)?

Updates before the first call, when it is not one interval; the calls after it are <code class="paramref">steps</code>
updates apart. 0 and 1 are the same wait, as in [AfterSteps](MicroEngine.Timers.md#MicroEngine_Timers_AfterSteps_System_Int32_System_Action_System_Boolean_): a beat on the next update and then
every <code class="paramref">steps</code> updates after it.

#### Returns

 [TimerHandle](MicroEngine.TimerHandle.md)

#### Exceptions

 [ArgumentOutOfRangeException](https://learn.microsoft.com/dotnet/api/system.argumentoutofrangeexception)

<code class="paramref">steps</code> is not above zero, or <code class="paramref">times</code> or <code class="paramref">first</code> is negative.

### <a id="MicroEngine_Timers_HashState_MicroEngine_Kernel_StateHasher_"></a> HashState\(StateHasher\)

Adds the waiting timers to the state hash: the clock, and for each timer its number, what is left, its interval, its calls left, how it counts and whether it is paused.

```csharp
public void HashState(StateHasher hash)
```

#### Parameters

`hash` [StateHasher](MicroEngine.Kernel.StateHasher.md)

### <a id="MicroEngine_Timers_IsActive_MicroEngine_TimerHandle_"></a> IsActive\(TimerHandle\)

Whether <code class="paramref">handle</code> names a timer that is still waiting.

```csharp
public bool IsActive(TimerHandle handle)
```

#### Parameters

`handle` [TimerHandle](MicroEngine.TimerHandle.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Timers_IsPaused_MicroEngine_TimerHandle_"></a> IsPaused\(TimerHandle\)

Whether <code class="paramref">handle</code> names a timer that is paused.

```csharp
public bool IsPaused(TimerHandle handle)
```

#### Parameters

`handle` [TimerHandle](MicroEngine.TimerHandle.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Timers_Remaining_MicroEngine_TimerHandle_"></a> Remaining\(TimerHandle\)

What is left before the next call of a timer: seconds for one added with [After](MicroEngine.Timers.md#MicroEngine_Timers_After_System_Single_System_Action_System_Boolean_) or [Every](MicroEngine.Timers.md#MicroEngine_Timers_Every_System_Single_System_Action_System_Int32_System_Boolean_System_Nullable_System_Single__),
updates for one added with [AfterSteps](MicroEngine.Timers.md#MicroEngine_Timers_AfterSteps_System_Int32_System_Action_System_Boolean_) or [EverySteps](MicroEngine.Timers.md#MicroEngine_Timers_EverySteps_System_Int32_System_Action_System_Int32_System_Boolean_System_Nullable_System_Int32__); 0 when it ended or was cancelled.
With it the owner of a save writes what it needs to add the timer again when the save is loaded.

```csharp
public float Remaining(TimerHandle handle)
```

#### Parameters

`handle` [TimerHandle](MicroEngine.TimerHandle.md)

#### Returns

 [float](https://learn.microsoft.com/dotnet/api/system.single)

### <a id="MicroEngine_Timers_SetPaused_MicroEngine_TimerHandle_System_Boolean_"></a> SetPaused\(TimerHandle, bool\)

Pauses a timer or lets it go on: a paused timer counts nothing and is not called, keeps what it had counted
([Remaining](MicroEngine.Timers.md#MicroEngine_Timers_Remaining_MicroEngine_TimerHandle_) stands still) and goes on from there. For a call that counts only while a condition
holds, set it every update: <code>timers.SetPaused(beat, !lowHealth)</code>. A timer may pause itself from its action.
A timer in seconds of a set that counts [Summed](MicroEngine.TimeCounting.md) may go on one update away from where
it was: see the remarks of [Timers](MicroEngine.Timers.md).

```csharp
public bool SetPaused(TimerHandle handle, bool paused)
```

#### Parameters

`handle` [TimerHandle](MicroEngine.TimerHandle.md)

`paused` [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

False when the timer already ended or was cancelled.

### <a id="MicroEngine_Timers_Update_System_Single_"></a> Update\(float\)

Advances every timer by one update of <code class="paramref">dt</code> seconds and calls those that are due, in the order they were added.

```csharp
public void Update(float dt)
```

#### Parameters

`dt` [float](https://learn.microsoft.com/dotnet/api/system.single)

The step in seconds. Zero, a negative number, infinity and not-a-number are no time: nothing advances and nothing is called.

### <a id="MicroEngine_Timers_Update_System_Single_System_Single_"></a> Update\(float, float\)

Advances the timers on two clocks: <code class="paramref">dt</code> for the ordinary ones and <code class="paramref">unscaledDt</code>
for those added with <code>unscaled: true</code>. A scene gives its world's step and the engine's, so an unscaled timer
runs while the world is slowed or frozen. A clock whose step is no time (zero, negative, infinite, not a number)
stands still, and its timers are not called.

```csharp
public void Update(float dt, float unscaledDt)
```

#### Parameters

`dt` [float](https://learn.microsoft.com/dotnet/api/system.single)

`unscaledDt` [float](https://learn.microsoft.com/dotnet/api/system.single)

</div>

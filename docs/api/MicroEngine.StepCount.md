# Class StepCount

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine](MicroEngine.md)  
Assembly: MicroEngine.Kernel.dll  
Guide: [Graphics](../manual/rendering.md)  

How many updates a time in seconds takes at a fixed step, by each of the ways seconds are counted: the engine's exact
rule, and the three loops a game writes by hand. It turns a time written in seconds into the count for a piece that
takes updates (<code>AfterSteps</code>, <code>EverySteps</code>, <code>Wait.Steps</code>, <code>AddSteps</code>), so a length keeps being
written in seconds and a hand-kept timer moves onto the engine without changing the update it ends on.

```csharp
public static class StepCount
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[StepCount](MicroEngine.StepCount.md)

## Examples

```csharp
// The heartbeat was: if ((_beat -= dt) <= 0) { _beat = 0.9f; Beat(); }      55 updates at 60 a second
Timers.EverySteps(StepCount.CountedDown(0.9f, EngineStep), Beat);
// A wait that follows the exact rule instead of counting down:              60 updates, not 61
yield return Wait.Steps(StepCount.Exact(1f, EngineStep));
```

## Remarks

<p>
The counts hold for a step that stays the same (a fixed update rate, no slow motion while the time runs), and for a
hand-kept timer that starts from zero; a clock that keeps running between timers is [Summed](MicroEngine.TimeCounting.md)
on a [Timers](MicroEngine.Timers.md), and a time in a state is <code>StateMachine.SummedTime</code>.
</p>
<p>
Every count returns or throws for any pair of numbers: a time or a step that is not one (negative, infinite, not
a number, a step of zero) and a count that an <code>int</code> does not hold or that single precision never reaches
are `ArgumentOutOfRangeException`, so a step read from a corrupt file cannot stall a game here.
</p>
<p>
Which piece counts how: timers and a machine's <code>After</code> follow [Exact](MicroEngine.StepCount.md#MicroEngine_StepCount_Exact_System_Single_System_Single_); a tween's length follows
[SummedTo](MicroEngine.StepCount.md#MicroEngine_StepCount_SummedTo_System_Single_System_Single_); <code>Wait.Seconds</code> follows [CountedDown](MicroEngine.StepCount.md#MicroEngine_StepCount_CountedDown_System_Single_System_Single_).
</p>

## Methods

### <a id="MicroEngine_StepCount_CountedDown_System_Single_System_Single_"></a> CountedDown\(float, float\)

The loop <code>t -= step; if (t &lt;= 0)</code> from <code>t = seconds</code>, in single precision: the update on which a
countdown runs out. It is how long <code>Wait.Seconds(seconds)</code> lasts.

```csharp
public static int CountedDown(float seconds, float step)
```

#### Parameters

`seconds` [float](https://learn.microsoft.com/dotnet/api/system.single)

The time, zero or more.

`step` [float](https://learn.microsoft.com/dotnet/api/system.single)

The step of every update, in seconds.

#### Returns

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

#### Exceptions

 [ArgumentOutOfRangeException](https://learn.microsoft.com/dotnet/api/system.argumentoutofrangeexception)

An argument is not a finite number in its range, or the countdown never runs out in single precision.

### <a id="MicroEngine_StepCount_Exact_System_Single_System_Single_"></a> Exact\(float, float\)

The engine's rule, which timers and a state machine's <code>After</code> follow: <code>seconds / step</code> updates when that
is a whole number, the next whole number when it is not; zero seconds is one update.

```csharp
public static int Exact(float seconds, float step)
```

#### Parameters

`seconds` [float](https://learn.microsoft.com/dotnet/api/system.single)

The time, zero or more.

`step` [float](https://learn.microsoft.com/dotnet/api/system.single)

The step of every update, in seconds (<code>Scene.EngineStep</code>, or what <code>Update</code> receives).

#### Returns

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

#### Exceptions

 [ArgumentOutOfRangeException](https://learn.microsoft.com/dotnet/api/system.argumentoutofrangeexception)

An argument is not a finite number in its range, or the count does not fit an <code>int</code>.

### <a id="MicroEngine_StepCount_SummedPast_System_Single_System_Single_"></a> SummedPast\(float, float\)

The loop <code>t += step; if (t &gt; seconds)</code> from <code>t = 0</code>, in single precision: the update on which the sum is
first above the time.

```csharp
public static int SummedPast(float seconds, float step)
```

#### Parameters

`seconds` [float](https://learn.microsoft.com/dotnet/api/system.single)

The time, zero or more.

`step` [float](https://learn.microsoft.com/dotnet/api/system.single)

The step of every update, in seconds.

#### Returns

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

#### Exceptions

 [ArgumentOutOfRangeException](https://learn.microsoft.com/dotnet/api/system.argumentoutofrangeexception)

An argument is not a finite number in its range, or the sum never gets there in single precision.

### <a id="MicroEngine_StepCount_SummedTo_System_Single_System_Single_"></a> SummedTo\(float, float\)

The loop <code>t += step; if (t &gt;= seconds)</code> from <code>t = 0</code>, in single precision: the update on which the sum
first reaches the time. It is how long a tween of <code class="paramref">seconds</code> lasts after it is added.

```csharp
public static int SummedTo(float seconds, float step)
```

#### Parameters

`seconds` [float](https://learn.microsoft.com/dotnet/api/system.single)

The time, zero or more.

`step` [float](https://learn.microsoft.com/dotnet/api/system.single)

The step of every update, in seconds.

#### Returns

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

#### Exceptions

 [ArgumentOutOfRangeException](https://learn.microsoft.com/dotnet/api/system.argumentoutofrangeexception)

An argument is not a finite number in its range, or the sum never gets there in single precision.

</div>

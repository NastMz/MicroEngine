# Enum TimeCounting

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine](MicroEngine.md)  
Assembly: MicroEngine.Kernel.dll  
Guide: [Graphics](../manual/rendering.md)  

How a [Timers](MicroEngine.Timers.md) counts seconds.

```csharp
public enum TimeCounting
```

## Fields

`Exact = 0` 

The exact rule: <code>seconds x R</code> updates at R updates a second, wherever in a run the timer is added. What a
new game wants.



`Summed = 1` 

A clock kept as a single-precision sum of the steps, and a timer due at <code>clock + seconds</code> worked out in
single precision when it is added: the scheduler a game writes by hand (<code>time += dt</code>, a list of times,
<code>if (at &gt; time) continue</code>). A delay whose product with the rate is whole then takes N or N + 1 updates
depending on where the clock stands. A repeating timer moves its time on by the interval at every call and is
called while that time is not above the clock, once for every interval that passed: a scheduler that looks
once an update calls on the same updates for any interval that is not shorter than the step. For a game that
moves such a scheduler here and keeps every update.

</div>

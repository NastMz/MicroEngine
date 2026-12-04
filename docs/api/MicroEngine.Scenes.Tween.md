# Class Tween

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Scenes](MicroEngine.Scenes.md)  
Assembly: MicroEngine.dll  
Guide: [Scenes](../manual/scenes.md)  

A tween added to a [Tweener](MicroEngine.Scenes.Tweener.md): what a coroutine yields to wait for it, and the way to end it early.

```csharp
public sealed class Tween
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[Tween](MicroEngine.Scenes.Tween.md)

## Examples

```csharp
IEnumerator Intro()
{
    yield return Tweens.Add(0.9f, t => _curtain = 1 - t, Ease.OutCubic);   // goes on when the curtain is open
    var bob = Tweens.Add(0.3f, t => _hero.Offset = new Vector2(0, -6 * t));
    yield return Wait.Until(() => Input.Pressed("action") || bob.IsFinished);
    bob.Complete();                                                         // skipped: jump to the end
}
```

## Properties

### <a id="MicroEngine_Scenes_Tween_Elapsed"></a> Elapsed

What the tween has played, in the unit of its length: seconds for one added with [Add](MicroEngine.Scenes.Tweener.md#MicroEngine_Scenes_Tweener_Add_System_Single_System_Action_System_Single__System_Func_System_Single_System_Single__System_Action_System_Single_System_Boolean_System_Int32_),
updates for one added with [AddSteps](MicroEngine.Scenes.Tweener.md#MicroEngine_Scenes_Tweener_AddSteps_System_Int32_System_Action_System_Single__System_Func_System_Single_System_Single__System_Action_System_Int32_System_Boolean_); 0 while it waits for its delay, its length once it
reached its end. In seconds it is the steps added one at a time in single precision, the number a loop
<code>for (t = 0; t &lt; seconds; t += step)</code> holds on the same update: what a drawing that works from seconds
(a bob, a blink, a sine) reads instead of keeping such a loop. Of this and [Remaining](MicroEngine.Scenes.Tween.md#MicroEngine_Scenes_Tween_Remaining) it is the
exact one: bit for bit that loop's number.

```csharp
public float Elapsed { get; }
```

#### Property Value

 [float](https://learn.microsoft.com/dotnet/api/system.single)

### <a id="MicroEngine_Scenes_Tween_IsFinished"></a> IsFinished

Whether the tween reached its end, was completed or was cancelled. A coroutine waiting for it goes on.

```csharp
public bool IsFinished { get; }
```

#### Property Value

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Scenes_Tween_Paused"></a> Paused

Holds the tween: while it is paused it applies no value, counts neither its delay nor its length and does not
end, and it goes on from where it was. For a tween that runs only while a condition holds, set it every update
(<code>tag.Paused = bannerShowing</code>). A coroutine that waits for the tween goes on waiting;
[Complete](MicroEngine.Scenes.Tween.md#MicroEngine_Scenes_Tween_Complete) and [Cancel](MicroEngine.Scenes.Tween.md#MicroEngine_Scenes_Tween_Cancel) end a paused tween as any other. A tween that ended is not
paused.

```csharp
public bool Paused { get; set; }
```

#### Property Value

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Scenes_Tween_Progress"></a> Progress

How far along the tween is, from 0 to 1, before easing; 0 while it waits for its delay.

```csharp
public float Progress { get; }
```

#### Property Value

 [float](https://learn.microsoft.com/dotnet/api/system.single)

### <a id="MicroEngine_Scenes_Tween_Remaining"></a> Remaining

What is left of the tween's length, in the same unit as [Elapsed](MicroEngine.Scenes.Tween.md#MicroEngine_Scenes_Tween_Elapsed); its whole length while it waits
for its delay, 0 once it reached its end. It is the length minus [Elapsed](MicroEngine.Scenes.Tween.md#MicroEngine_Scenes_Tween_Elapsed), rounded to single
precision: in seconds the two may add up to the length's last digit more or less.

```csharp
public float Remaining { get; }
```

#### Property Value

 [float](https://learn.microsoft.com/dotnet/api/system.single)

## Methods

### <a id="MicroEngine_Scenes_Tween_Bind_MicroEngine_Scenes_IWorld_MicroEngine_Scenes_EntityId_"></a> Bind\(IWorld, EntityId\)

Ties the tween to an entity: once <code class="paramref">entity</code> is no longer alive in <code class="paramref">world</code> the
tween is cancelled instead of applying another value, so a tween that moves an object may outlive it.

```csharp
public Tween Bind(IWorld world, EntityId entity)
```

#### Parameters

`world` [IWorld](MicroEngine.Scenes.IWorld.md)

`entity` [EntityId](MicroEngine.Scenes.EntityId.md)

#### Returns

 [Tween](MicroEngine.Scenes.Tween.md)

The tween, to chain or yield.

### <a id="MicroEngine_Scenes_Tween_Cancel"></a> Cancel\(\)

Stops the tween where it is: no further value is applied and <code>done</code> is not called. Safe to call more than once.

```csharp
public void Cancel()
```

### <a id="MicroEngine_Scenes_Tween_Complete"></a> Complete\(\)

Ends the tween now: applies its final value and calls <code>done</code>, as reaching the end does (skipping a cutscene,
closing a menu mid-slide). Nothing happens when it already ended or was cancelled.

```csharp
public void Complete()
```

</div>

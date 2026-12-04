# Class NoticeQueue<T\>

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.UI](MicroEngine.UI.md)  
Assembly: MicroEngine.UI.dll  
Guide: [UI widgets](../manual/ui.md)  

Notices shown one at a time: an unlock banner, a "saved" mark, a pickup line. It keeps which one shows, for how
long, how far in or out it is, and the ones waiting behind it; it holds no look and draws nothing. Advance it with
the clock of whatever shows it: a widget of the game's own widgets (<code>Game.Overlay</code>) stays up while scenes
change. <code>AchievementBanner</code> shows a game's unlocks with one.

```csharp
public sealed class NoticeQueue<T> : IStateHashed
```

#### Type Parameters

`T` 

What a notice is: a text, an achievement, a record of the game's own.

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[NoticeQueue<T\>](MicroEngine.UI.NoticeQueue\-1.md)

#### Implements

[IStateHashed](MicroEngine.Kernel.IStateHashed.md)

## Examples

```csharp
var notices = new NoticeQueue<string> { ShowTime = 2f };
notices.Show("SAVED");
// every update
notices.Update(dt);
// drawing
if (notices.Showing) Font.Draw(r, notices.Current!, new Vector2(4, -10 + 14 * Ease.OutCubic(notices.Shown)), Gold);
```

## Constructors

### <a id="MicroEngine_UI_NoticeQueue_1__ctor"></a> NoticeQueue\(\)

```csharp
public NoticeQueue()
```

## Properties

### <a id="MicroEngine_UI_NoticeQueue_1_Current"></a> Current

The notice that shows; the default of <code class="typeparamref">T</code> (null for a class) while none does.

```csharp
public T? Current { get; }
```

#### Property Value

 T?

### <a id="MicroEngine_UI_NoticeQueue_1_Dropped"></a> Dropped

How many notices were dropped because [MaxPending](MicroEngine.UI.md) were waiting, since the queue was made or cleared.

```csharp
public int Dropped { get; }
```

#### Property Value

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_UI_NoticeQueue_1_MaxPending"></a> MaxPending

The most notices that wait behind the one that shows; null (the default) is no limit. A notice shown while that
many wait is dropped and counted in [Dropped](MicroEngine.UI.md): a hundred unlocks in one update would otherwise
queue minutes of banners.

```csharp
public int? MaxPending { get; set; }
```

#### Property Value

 [int](https://learn.microsoft.com/dotnet/api/system.int32)?

#### Exceptions

 [ArgumentOutOfRangeException](https://learn.microsoft.com/dotnet/api/system.argumentoutofrangeexception)

The value is negative.

### <a id="MicroEngine_UI_NoticeQueue_1_Pending"></a> Pending

How many notices wait behind the one that shows.

```csharp
public int Pending { get; }
```

#### Property Value

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_UI_NoticeQueue_1_ShowTime"></a> ShowTime

Seconds each notice stays, its way in and its way out included (3.4 by default).

```csharp
public float ShowTime { get; set; }
```

#### Property Value

 [float](https://learn.microsoft.com/dotnet/api/system.single)

### <a id="MicroEngine_UI_NoticeQueue_1_Showing"></a> Showing

Whether a notice is showing.

```csharp
public bool Showing { get; }
```

#### Property Value

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_UI_NoticeQueue_1_Shown"></a> Shown

How far in the notice is, from 0 (out of sight) to 1 (in place): it rises over the first
[SlideTime](MicroEngine.UI.md) seconds, stays at 1 and falls over the last [SlideTime](MicroEngine.UI.md). Linear: give it to
an easing function for the motion (<code>Ease.OutCubic(queue.Shown)</code>), or use it as an opacity. Zero while
nothing shows.

```csharp
public float Shown { get; }
```

#### Property Value

 [float](https://learn.microsoft.com/dotnet/api/system.single)

### <a id="MicroEngine_UI_NoticeQueue_1_SlideTime"></a> SlideTime

Seconds a notice takes to come in, and to go out (0.25 by default); zero or less shows it at once.

```csharp
public float SlideTime { get; set; }
```

#### Property Value

 [float](https://learn.microsoft.com/dotnet/api/system.single)

### <a id="MicroEngine_UI_NoticeQueue_1_Time"></a> Time

Seconds the notice that shows has been up; zero while none shows.

```csharp
public float Time { get; }
```

#### Property Value

 [float](https://learn.microsoft.com/dotnet/api/system.single)

## Methods

### <a id="MicroEngine_UI_NoticeQueue_1_Clear"></a> Clear\(\)

Drops the notice that shows and the ones waiting.

```csharp
public void Clear()
```

### <a id="MicroEngine_UI_NoticeQueue_1_HashState_MicroEngine_Kernel_StateHasher_"></a> HashState\(StateHasher\)

Adds whether a notice shows, how long it has been up and how many wait to a state hash: a rule may wait for a notice to leave.

```csharp
public void HashState(StateHasher hash)
```

#### Parameters

`hash` [StateHasher](MicroEngine.Kernel.StateHasher.md)

### <a id="MicroEngine_UI_NoticeQueue_1_Show__0_"></a> Show\(T\)

Queues <code class="paramref">notice</code>; it shows at once when no other does. While [MaxPending](MicroEngine.UI.md) notices
wait it is dropped instead.

```csharp
public void Show(T notice)
```

#### Parameters

`notice` T

### <a id="MicroEngine_UI_NoticeQueue_1_Update_System_Single_"></a> Update\(float\)

Advances the notice that shows by <code class="paramref">dt</code> seconds; when it has been up [ShowTime](MicroEngine.UI.md) the
next one takes its place, starting from zero. Nothing happens while none shows.

```csharp
public void Update(float dt)
```

#### Parameters

`dt` [float](https://learn.microsoft.com/dotnet/api/system.single)

### <a id="MicroEngine_UI_NoticeQueue_1_Started"></a> Started

Raised when a notice starts showing, at once or when its turn comes (for a sound).

```csharp
public event Action<T>? Started
```

#### Event Type

 [Action](https://learn.microsoft.com/dotnet/api/system.action\-1)<T\>?

</div>

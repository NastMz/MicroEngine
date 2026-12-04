# Struct AchievementRowState

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.UI](MicroEngine.UI.md)  
Assembly: MicroEngine.dll  
Guide: [UI widgets](../manual/ui.md)  

A row of an achievement list when it is drawn, as its skin receives it ([AchievementRowSkin](MicroEngine.UI.AchievementRowSkin.md)).

```csharp
public readonly struct AchievementRowState : IEquatable<AchievementRowState>
```

#### Implements

[IEquatable<AchievementRowState\>](https://learn.microsoft.com/dotnet/api/system.iequatable\-1)

## Constructors

### <a id="MicroEngine_UI_AchievementRowState__ctor_MicroEngine_RectF_MicroEngine_Core_AchievementStatus_System_Int32_System_Boolean_System_Boolean_System_Boolean_"></a> AchievementRowState\(RectF, AchievementStatus, int, bool, bool, bool\)

A row of an achievement list when it is drawn, as its skin receives it ([AchievementRowSkin](MicroEngine.UI.AchievementRowSkin.md)).

```csharp
public AchievementRowState(RectF Bounds, AchievementStatus Status, int Index, bool Selected, bool Secret, bool Focused)
```

#### Parameters

`Bounds` [RectF](MicroEngine.RectF.md)

Where the row is, in the root's units.

`Status` [AchievementStatus](MicroEngine.Core.AchievementStatus.md)

The achievement, its progress and whether it is unlocked.

`Index` [int](https://learn.microsoft.com/dotnet/api/system.int32)

The achievement's place in the catalog.

`Selected` [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

Whether the cursor is on the row.

`Secret` [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

Whether the achievement is hidden and still locked: its name and description are not to be shown.

`Focused` [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

Whether the list has the focus.

## Properties

### <a id="MicroEngine_UI_AchievementRowState_Bounds"></a> Bounds

Where the row is, in the root's units.

```csharp
public RectF Bounds { get; init; }
```

#### Property Value

 [RectF](MicroEngine.RectF.md)

### <a id="MicroEngine_UI_AchievementRowState_Focused"></a> Focused

Whether the list has the focus.

```csharp
public bool Focused { get; init; }
```

#### Property Value

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_UI_AchievementRowState_Index"></a> Index

The achievement's place in the catalog.

```csharp
public int Index { get; init; }
```

#### Property Value

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_UI_AchievementRowState_Secret"></a> Secret

Whether the achievement is hidden and still locked: its name and description are not to be shown.

```csharp
public bool Secret { get; init; }
```

#### Property Value

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_UI_AchievementRowState_Selected"></a> Selected

Whether the cursor is on the row.

```csharp
public bool Selected { get; init; }
```

#### Property Value

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_UI_AchievementRowState_Status"></a> Status

The achievement, its progress and whether it is unlocked.

```csharp
public AchievementStatus Status { get; init; }
```

#### Property Value

 [AchievementStatus](MicroEngine.Core.AchievementStatus.md)

## Methods

### <a id="MicroEngine_UI_AchievementRowState_Deconstruct_MicroEngine_RectF__MicroEngine_Core_AchievementStatus__System_Int32__System_Boolean__System_Boolean__System_Boolean__"></a> Deconstruct\(out RectF, out AchievementStatus, out int, out bool, out bool, out bool\)

```csharp
public void Deconstruct(out RectF Bounds, out AchievementStatus Status, out int Index, out bool Selected, out bool Secret, out bool Focused)
```

#### Parameters

`Bounds` [RectF](MicroEngine.RectF.md)

`Status` [AchievementStatus](MicroEngine.Core.AchievementStatus.md)

`Index` [int](https://learn.microsoft.com/dotnet/api/system.int32)

`Selected` [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

`Secret` [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

`Focused` [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_UI_AchievementRowState_Equals_System_Object_"></a> Equals\(object\)

```csharp
public override bool Equals(object obj)
```

#### Parameters

`obj` [object](https://learn.microsoft.com/dotnet/api/system.object)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_UI_AchievementRowState_Equals_MicroEngine_UI_AchievementRowState_"></a> Equals\(AchievementRowState\)

```csharp
public bool Equals(AchievementRowState other)
```

#### Parameters

`other` [AchievementRowState](MicroEngine.UI.AchievementRowState.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_UI_AchievementRowState_GetHashCode"></a> GetHashCode\(\)

```csharp
public override int GetHashCode()
```

#### Returns

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_UI_AchievementRowState_ToString"></a> ToString\(\)

```csharp
public override string ToString()
```

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)

## Operators

### <a id="MicroEngine_UI_AchievementRowState_op_Equality_MicroEngine_UI_AchievementRowState_MicroEngine_UI_AchievementRowState_"></a> operator ==\(AchievementRowState, AchievementRowState\)

```csharp
public static bool operator ==(AchievementRowState left, AchievementRowState right)
```

#### Parameters

`left` [AchievementRowState](MicroEngine.UI.AchievementRowState.md)

`right` [AchievementRowState](MicroEngine.UI.AchievementRowState.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_UI_AchievementRowState_op_Inequality_MicroEngine_UI_AchievementRowState_MicroEngine_UI_AchievementRowState_"></a> operator \!=\(AchievementRowState, AchievementRowState\)

```csharp
public static bool operator !=(AchievementRowState left, AchievementRowState right)
```

#### Parameters

`left` [AchievementRowState](MicroEngine.UI.AchievementRowState.md)

`right` [AchievementRowState](MicroEngine.UI.AchievementRowState.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

</div>

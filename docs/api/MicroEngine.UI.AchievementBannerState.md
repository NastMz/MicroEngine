# Struct AchievementBannerState

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.UI](MicroEngine.UI.md)  
Assembly: MicroEngine.dll  
Guide: [UI widgets](../manual/ui.md)  

What an unlock banner shows when it is drawn, as its skin receives it ([AchievementBannerSkin](MicroEngine.UI.AchievementBannerSkin.md)).

```csharp
public readonly struct AchievementBannerState : IEquatable<AchievementBannerState>
```

#### Implements

[IEquatable<AchievementBannerState\>](https://learn.microsoft.com/dotnet/api/system.iequatable\-1)

## Constructors

### <a id="MicroEngine_UI_AchievementBannerState__ctor_MicroEngine_RectF_MicroEngine_Core_Achievement_System_String_System_Collections_Generic_IReadOnlyList_System_String__System_Single_System_Single_System_Numerics_Vector2_"></a> AchievementBannerState\(RectF, Achievement, string, IReadOnlyList<string\>, float, float, Vector2\)

What an unlock banner shows when it is drawn, as its skin receives it ([AchievementBannerSkin](MicroEngine.UI.AchievementBannerSkin.md)).

```csharp
public AchievementBannerState(RectF Bounds, Achievement Achievement, string Heading, IReadOnlyList<string> Description, float Shown, float Time, Vector2 View)
```

#### Parameters

`Bounds` [RectF](MicroEngine.RectF.md)

Where the banner rests when it is fully in, in the root's units.

`Achievement` [Achievement](MicroEngine.Core.Achievement.md)

The achievement that was unlocked.

`Heading` [string](https://learn.microsoft.com/dotnet/api/system.string)

The banner's first line ([Heading](MicroEngine.UI.AchievementBanner.md#MicroEngine_UI_AchievementBanner_Heading)).

`Description` [IReadOnlyList](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist\-1)<[string](https://learn.microsoft.com/dotnet/api/system.string)\>

The achievement's description, wrapped to the banner's width: at most two lines, none when it has no description.

`Shown` [float](https://learn.microsoft.com/dotnet/api/system.single)

How far in the banner is, 0..1, linear ([Shown](MicroEngine.UI.md)): ease it for a slide, or use it as an opacity.

`Time` [float](https://learn.microsoft.com/dotnet/api/system.single)

Seconds the banner has been up.

`View` [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

The size of the view the banner is in, to slide it in from an edge.

## Properties

### <a id="MicroEngine_UI_AchievementBannerState_Achievement"></a> Achievement

The achievement that was unlocked.

```csharp
public Achievement Achievement { get; init; }
```

#### Property Value

 [Achievement](MicroEngine.Core.Achievement.md)

### <a id="MicroEngine_UI_AchievementBannerState_Bounds"></a> Bounds

Where the banner rests when it is fully in, in the root's units.

```csharp
public RectF Bounds { get; init; }
```

#### Property Value

 [RectF](MicroEngine.RectF.md)

### <a id="MicroEngine_UI_AchievementBannerState_Description"></a> Description

The achievement's description, wrapped to the banner's width: at most two lines, none when it has no description.

```csharp
public IReadOnlyList<string> Description { get; init; }
```

#### Property Value

 [IReadOnlyList](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist\-1)<[string](https://learn.microsoft.com/dotnet/api/system.string)\>

### <a id="MicroEngine_UI_AchievementBannerState_Heading"></a> Heading

The banner's first line ([Heading](MicroEngine.UI.AchievementBanner.md#MicroEngine_UI_AchievementBanner_Heading)).

```csharp
public string Heading { get; init; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_UI_AchievementBannerState_Shown"></a> Shown

How far in the banner is, 0..1, linear ([Shown](MicroEngine.UI.md)): ease it for a slide, or use it as an opacity.

```csharp
public float Shown { get; init; }
```

#### Property Value

 [float](https://learn.microsoft.com/dotnet/api/system.single)

### <a id="MicroEngine_UI_AchievementBannerState_Time"></a> Time

Seconds the banner has been up.

```csharp
public float Time { get; init; }
```

#### Property Value

 [float](https://learn.microsoft.com/dotnet/api/system.single)

### <a id="MicroEngine_UI_AchievementBannerState_View"></a> View

The size of the view the banner is in, to slide it in from an edge.

```csharp
public Vector2 View { get; init; }
```

#### Property Value

 [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

## Methods

### <a id="MicroEngine_UI_AchievementBannerState_Deconstruct_MicroEngine_RectF__MicroEngine_Core_Achievement__System_String__System_Collections_Generic_IReadOnlyList_System_String___System_Single__System_Single__System_Numerics_Vector2__"></a> Deconstruct\(out RectF, out Achievement, out string, out IReadOnlyList<string\>, out float, out float, out Vector2\)

```csharp
public void Deconstruct(out RectF Bounds, out Achievement Achievement, out string Heading, out IReadOnlyList<string> Description, out float Shown, out float Time, out Vector2 View)
```

#### Parameters

`Bounds` [RectF](MicroEngine.RectF.md)

`Achievement` [Achievement](MicroEngine.Core.Achievement.md)

`Heading` [string](https://learn.microsoft.com/dotnet/api/system.string)

`Description` [IReadOnlyList](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist\-1)<[string](https://learn.microsoft.com/dotnet/api/system.string)\>

`Shown` [float](https://learn.microsoft.com/dotnet/api/system.single)

`Time` [float](https://learn.microsoft.com/dotnet/api/system.single)

`View` [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

### <a id="MicroEngine_UI_AchievementBannerState_Equals_System_Object_"></a> Equals\(object\)

```csharp
public override bool Equals(object obj)
```

#### Parameters

`obj` [object](https://learn.microsoft.com/dotnet/api/system.object)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_UI_AchievementBannerState_Equals_MicroEngine_UI_AchievementBannerState_"></a> Equals\(AchievementBannerState\)

```csharp
public bool Equals(AchievementBannerState other)
```

#### Parameters

`other` [AchievementBannerState](MicroEngine.UI.AchievementBannerState.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_UI_AchievementBannerState_GetHashCode"></a> GetHashCode\(\)

```csharp
public override int GetHashCode()
```

#### Returns

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_UI_AchievementBannerState_ToString"></a> ToString\(\)

```csharp
public override string ToString()
```

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)

## Operators

### <a id="MicroEngine_UI_AchievementBannerState_op_Equality_MicroEngine_UI_AchievementBannerState_MicroEngine_UI_AchievementBannerState_"></a> operator ==\(AchievementBannerState, AchievementBannerState\)

```csharp
public static bool operator ==(AchievementBannerState left, AchievementBannerState right)
```

#### Parameters

`left` [AchievementBannerState](MicroEngine.UI.AchievementBannerState.md)

`right` [AchievementBannerState](MicroEngine.UI.AchievementBannerState.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_UI_AchievementBannerState_op_Inequality_MicroEngine_UI_AchievementBannerState_MicroEngine_UI_AchievementBannerState_"></a> operator \!=\(AchievementBannerState, AchievementBannerState\)

```csharp
public static bool operator !=(AchievementBannerState left, AchievementBannerState right)
```

#### Parameters

`left` [AchievementBannerState](MicroEngine.UI.AchievementBannerState.md)

`right` [AchievementBannerState](MicroEngine.UI.AchievementBannerState.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

</div>

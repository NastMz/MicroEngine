# Class DefinitionReadResult

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Definitions](MicroEngine.Definitions.md)  
Assembly: MicroEngine.Definitions.dll  
Guide: [Levels as data](../guide/levels-as-data.md)  

The outcome of [Read](MicroEngine.Definitions.SceneDefinitionFormat.md#MicroEngine_Definitions_SceneDefinitionFormat_Read_System_String_): the definition when it could be read, and why not otherwise.

```csharp
public sealed record DefinitionReadResult : IEquatable<DefinitionReadResult>
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[DefinitionReadResult](MicroEngine.Definitions.DefinitionReadResult.md)

#### Implements

[IEquatable<DefinitionReadResult\>](https://learn.microsoft.com/dotnet/api/system.iequatable\-1)

## Constructors

### <a id="MicroEngine_Definitions_DefinitionReadResult__ctor_MicroEngine_Definitions_DefinitionReadStatus_MicroEngine_Definitions_SceneDefinition_System_Int32_System_String_"></a> DefinitionReadResult\(DefinitionReadStatus, SceneDefinition?, int, string?\)

The outcome of [Read](MicroEngine.Definitions.SceneDefinitionFormat.md#MicroEngine_Definitions_SceneDefinitionFormat_Read_System_String_): the definition when it could be read, and why not otherwise.

```csharp
public DefinitionReadResult(DefinitionReadStatus Status, SceneDefinition? Definition, int Version, string? Error)
```

#### Parameters

`Status` [DefinitionReadStatus](MicroEngine.Definitions.DefinitionReadStatus.md)

What was found.

`Definition` [SceneDefinition](MicroEngine.Definitions.SceneDefinition.md)?

The definition, for [Loaded](MicroEngine.Definitions.DefinitionReadStatus.md) and [Migrated](MicroEngine.Definitions.DefinitionReadStatus.md).

`Version` [int](https://learn.microsoft.com/dotnet/api/system.int32)

The game version the text was written at (1 when it names none), or 0 when it could not be read.

`Error` [string](https://learn.microsoft.com/dotnet/api/system.string)?

What went wrong, for the other statuses.

## Properties

### <a id="MicroEngine_Definitions_DefinitionReadResult_Definition"></a> Definition

The definition, for [Loaded](MicroEngine.Definitions.DefinitionReadStatus.md) and [Migrated](MicroEngine.Definitions.DefinitionReadStatus.md).

```csharp
public SceneDefinition? Definition { get; init; }
```

#### Property Value

 [SceneDefinition](MicroEngine.Definitions.SceneDefinition.md)?

### <a id="MicroEngine_Definitions_DefinitionReadResult_Error"></a> Error

What went wrong, for the other statuses.

```csharp
public string? Error { get; init; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)?

### <a id="MicroEngine_Definitions_DefinitionReadResult_Status"></a> Status

What was found.

```csharp
public DefinitionReadStatus Status { get; init; }
```

#### Property Value

 [DefinitionReadStatus](MicroEngine.Definitions.DefinitionReadStatus.md)

### <a id="MicroEngine_Definitions_DefinitionReadResult_Succeeded"></a> Succeeded

True when [Definition](MicroEngine.Definitions.DefinitionReadResult.md#MicroEngine_Definitions_DefinitionReadResult_Definition) holds the definition.

```csharp
public bool Succeeded { get; }
```

#### Property Value

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Definitions_DefinitionReadResult_Version"></a> Version

The game version the text was written at (1 when it names none), or 0 when it could not be read.

```csharp
public int Version { get; init; }
```

#### Property Value

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

## Methods

### <a id="MicroEngine_Definitions_DefinitionReadResult__Clone__"></a> <Clone\>$\(\)

```csharp
public DefinitionReadResult <Clone>$()
```

#### Returns

 [DefinitionReadResult](MicroEngine.Definitions.DefinitionReadResult.md)

### <a id="MicroEngine_Definitions_DefinitionReadResult_Deconstruct_MicroEngine_Definitions_DefinitionReadStatus__MicroEngine_Definitions_SceneDefinition__System_Int32__System_String__"></a> Deconstruct\(out DefinitionReadStatus, out SceneDefinition?, out int, out string?\)

```csharp
public void Deconstruct(out DefinitionReadStatus Status, out SceneDefinition? Definition, out int Version, out string? Error)
```

#### Parameters

`Status` [DefinitionReadStatus](MicroEngine.Definitions.DefinitionReadStatus.md)

`Definition` [SceneDefinition](MicroEngine.Definitions.SceneDefinition.md)?

`Version` [int](https://learn.microsoft.com/dotnet/api/system.int32)

`Error` [string](https://learn.microsoft.com/dotnet/api/system.string)?

### <a id="MicroEngine_Definitions_DefinitionReadResult_Equals_System_Object_"></a> Equals\(object?\)

```csharp
public override bool Equals(object? obj)
```

#### Parameters

`obj` [object](https://learn.microsoft.com/dotnet/api/system.object)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Definitions_DefinitionReadResult_Equals_MicroEngine_Definitions_DefinitionReadResult_"></a> Equals\(DefinitionReadResult?\)

```csharp
public bool Equals(DefinitionReadResult? other)
```

#### Parameters

`other` [DefinitionReadResult](MicroEngine.Definitions.DefinitionReadResult.md)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Definitions_DefinitionReadResult_GetHashCode"></a> GetHashCode\(\)

```csharp
public override int GetHashCode()
```

#### Returns

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_Definitions_DefinitionReadResult_ToString"></a> ToString\(\)

```csharp
public override string ToString()
```

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)

## Operators

### <a id="MicroEngine_Definitions_DefinitionReadResult_op_Equality_MicroEngine_Definitions_DefinitionReadResult_MicroEngine_Definitions_DefinitionReadResult_"></a> operator ==\(DefinitionReadResult?, DefinitionReadResult?\)

```csharp
public static bool operator ==(DefinitionReadResult? left, DefinitionReadResult? right)
```

#### Parameters

`left` [DefinitionReadResult](MicroEngine.Definitions.DefinitionReadResult.md)?

`right` [DefinitionReadResult](MicroEngine.Definitions.DefinitionReadResult.md)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Definitions_DefinitionReadResult_op_Inequality_MicroEngine_Definitions_DefinitionReadResult_MicroEngine_Definitions_DefinitionReadResult_"></a> operator \!=\(DefinitionReadResult?, DefinitionReadResult?\)

```csharp
public static bool operator !=(DefinitionReadResult? left, DefinitionReadResult? right)
```

#### Parameters

`left` [DefinitionReadResult](MicroEngine.Definitions.DefinitionReadResult.md)?

`right` [DefinitionReadResult](MicroEngine.Definitions.DefinitionReadResult.md)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

</div>

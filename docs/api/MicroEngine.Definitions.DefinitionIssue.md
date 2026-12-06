# Class DefinitionIssue

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Definitions](MicroEngine.Definitions.md)  
Assembly: MicroEngine.Definitions.dll  
Guide: [Levels as data](../guide/levels-as-data.md)  

A problem [Validate](MicroEngine.Definitions.DefinitionTypes.md#MicroEngine_Definitions_DefinitionTypes_Validate_MicroEngine_Definitions_SceneDefinition_System_Func_MicroEngine_Definitions_AssetReference_System_Boolean__) found: the entity and component it is about, and what it is.

```csharp
public sealed record DefinitionIssue : IEquatable<DefinitionIssue>
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[DefinitionIssue](MicroEngine.Definitions.DefinitionIssue.md)

#### Implements

[IEquatable<DefinitionIssue\>](https://learn.microsoft.com/dotnet/api/system.iequatable\-1)

## Constructors

### <a id="MicroEngine_Definitions_DefinitionIssue__ctor_System_String_System_String_System_String_"></a> DefinitionIssue\(string?, string?, string\)

A problem [Validate](MicroEngine.Definitions.DefinitionTypes.md#MicroEngine_Definitions_DefinitionTypes_Validate_MicroEngine_Definitions_SceneDefinition_System_Func_MicroEngine_Definitions_AssetReference_System_Boolean__) found: the entity and component it is about, and what it is.

```csharp
public DefinitionIssue(string? Entity, string? Component, string Message)
```

#### Parameters

`Entity` [string](https://learn.microsoft.com/dotnet/api/system.string)?

The entity's id, or null when the problem is not about one entity.

`Component` [string](https://learn.microsoft.com/dotnet/api/system.string)?

The component's type name, or null when the problem is about the entity.

`Message` [string](https://learn.microsoft.com/dotnet/api/system.string)

What is wrong.

## Properties

### <a id="MicroEngine_Definitions_DefinitionIssue_Component"></a> Component

The component's type name, or null when the problem is about the entity.

```csharp
public string? Component { get; init; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)?

### <a id="MicroEngine_Definitions_DefinitionIssue_Entity"></a> Entity

The entity's id, or null when the problem is not about one entity.

```csharp
public string? Entity { get; init; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)?

### <a id="MicroEngine_Definitions_DefinitionIssue_Message"></a> Message

What is wrong.

```csharp
public string Message { get; init; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

## Methods

### <a id="MicroEngine_Definitions_DefinitionIssue__Clone__"></a> <Clone\>$\(\)

```csharp
public DefinitionIssue <Clone>$()
```

#### Returns

 [DefinitionIssue](MicroEngine.Definitions.DefinitionIssue.md)

### <a id="MicroEngine_Definitions_DefinitionIssue_Deconstruct_System_String__System_String__System_String__"></a> Deconstruct\(out string?, out string?, out string\)

```csharp
public void Deconstruct(out string? Entity, out string? Component, out string Message)
```

#### Parameters

`Entity` [string](https://learn.microsoft.com/dotnet/api/system.string)?

`Component` [string](https://learn.microsoft.com/dotnet/api/system.string)?

`Message` [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Definitions_DefinitionIssue_Equals_System_Object_"></a> Equals\(object?\)

```csharp
public override bool Equals(object? obj)
```

#### Parameters

`obj` [object](https://learn.microsoft.com/dotnet/api/system.object)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Definitions_DefinitionIssue_Equals_MicroEngine_Definitions_DefinitionIssue_"></a> Equals\(DefinitionIssue?\)

```csharp
public bool Equals(DefinitionIssue? other)
```

#### Parameters

`other` [DefinitionIssue](MicroEngine.Definitions.DefinitionIssue.md)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Definitions_DefinitionIssue_GetHashCode"></a> GetHashCode\(\)

```csharp
public override int GetHashCode()
```

#### Returns

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_Definitions_DefinitionIssue_ToString"></a> ToString\(\)

```csharp
public override string ToString()
```

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)

## Operators

### <a id="MicroEngine_Definitions_DefinitionIssue_op_Equality_MicroEngine_Definitions_DefinitionIssue_MicroEngine_Definitions_DefinitionIssue_"></a> operator ==\(DefinitionIssue?, DefinitionIssue?\)

```csharp
public static bool operator ==(DefinitionIssue? left, DefinitionIssue? right)
```

#### Parameters

`left` [DefinitionIssue](MicroEngine.Definitions.DefinitionIssue.md)?

`right` [DefinitionIssue](MicroEngine.Definitions.DefinitionIssue.md)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Definitions_DefinitionIssue_op_Inequality_MicroEngine_Definitions_DefinitionIssue_MicroEngine_Definitions_DefinitionIssue_"></a> operator \!=\(DefinitionIssue?, DefinitionIssue?\)

```csharp
public static bool operator !=(DefinitionIssue? left, DefinitionIssue? right)
```

#### Parameters

`left` [DefinitionIssue](MicroEngine.Definitions.DefinitionIssue.md)?

`right` [DefinitionIssue](MicroEngine.Definitions.DefinitionIssue.md)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

</div>

# Class UnknownComponent

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Definitions](MicroEngine.Definitions.md)  
Assembly: MicroEngine.Definitions.dll  
Guide: [Levels as data](../guide/levels-as-data.md)  

A component a file names with a type no registered type matches (a plugin the tool did not load, a type the game
renamed). It keeps the data as it was read, is written back unchanged, and is reported by validation, so loading
and saving a file never loses what it does not understand.

```csharp
public sealed record UnknownComponent : IEquatable<UnknownComponent>
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[UnknownComponent](MicroEngine.Definitions.UnknownComponent.md)

#### Implements

[IEquatable<UnknownComponent\>](https://learn.microsoft.com/dotnet/api/system.iequatable\-1)

## Constructors

### <a id="MicroEngine_Definitions_UnknownComponent__ctor_System_String_System_Text_Json_Nodes_JsonObject_"></a> UnknownComponent\(string, JsonObject\)

A component a file names with a type no registered type matches (a plugin the tool did not load, a type the game
renamed). It keeps the data as it was read, is written back unchanged, and is reported by validation, so loading
and saving a file never loses what it does not understand.

```csharp
public UnknownComponent(string Type, JsonObject Data)
```

#### Parameters

`Type` [string](https://learn.microsoft.com/dotnet/api/system.string)

The type name the file gave.

`Data` [JsonObject](https://learn.microsoft.com/dotnet/api/system.text.json.nodes.jsonobject)

The component's data, as read.

## Properties

### <a id="MicroEngine_Definitions_UnknownComponent_Data"></a> Data

The component's data, as read.

```csharp
public JsonObject Data { get; init; }
```

#### Property Value

 [JsonObject](https://learn.microsoft.com/dotnet/api/system.text.json.nodes.jsonobject)

### <a id="MicroEngine_Definitions_UnknownComponent_Type"></a> Type

The type name the file gave.

```csharp
public string Type { get; init; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

## Methods

### <a id="MicroEngine_Definitions_UnknownComponent__Clone__"></a> <Clone\>$\(\)

```csharp
public UnknownComponent <Clone>$()
```

#### Returns

 [UnknownComponent](MicroEngine.Definitions.UnknownComponent.md)

### <a id="MicroEngine_Definitions_UnknownComponent_Deconstruct_System_String__System_Text_Json_Nodes_JsonObject__"></a> Deconstruct\(out string, out JsonObject\)

```csharp
public void Deconstruct(out string Type, out JsonObject Data)
```

#### Parameters

`Type` [string](https://learn.microsoft.com/dotnet/api/system.string)

`Data` [JsonObject](https://learn.microsoft.com/dotnet/api/system.text.json.nodes.jsonobject)

### <a id="MicroEngine_Definitions_UnknownComponent_Equals_System_Object_"></a> Equals\(object?\)

```csharp
public override bool Equals(object? obj)
```

#### Parameters

`obj` [object](https://learn.microsoft.com/dotnet/api/system.object)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Definitions_UnknownComponent_Equals_MicroEngine_Definitions_UnknownComponent_"></a> Equals\(UnknownComponent?\)

```csharp
public bool Equals(UnknownComponent? other)
```

#### Parameters

`other` [UnknownComponent](MicroEngine.Definitions.UnknownComponent.md)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Definitions_UnknownComponent_GetHashCode"></a> GetHashCode\(\)

```csharp
public override int GetHashCode()
```

#### Returns

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_Definitions_UnknownComponent_ToString"></a> ToString\(\)

```csharp
public override string ToString()
```

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)

## Operators

### <a id="MicroEngine_Definitions_UnknownComponent_op_Equality_MicroEngine_Definitions_UnknownComponent_MicroEngine_Definitions_UnknownComponent_"></a> operator ==\(UnknownComponent?, UnknownComponent?\)

```csharp
public static bool operator ==(UnknownComponent? left, UnknownComponent? right)
```

#### Parameters

`left` [UnknownComponent](MicroEngine.Definitions.UnknownComponent.md)?

`right` [UnknownComponent](MicroEngine.Definitions.UnknownComponent.md)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Definitions_UnknownComponent_op_Inequality_MicroEngine_Definitions_UnknownComponent_MicroEngine_Definitions_UnknownComponent_"></a> operator \!=\(UnknownComponent?, UnknownComponent?\)

```csharp
public static bool operator !=(UnknownComponent? left, UnknownComponent? right)
```

#### Parameters

`left` [UnknownComponent](MicroEngine.Definitions.UnknownComponent.md)?

`right` [UnknownComponent](MicroEngine.Definitions.UnknownComponent.md)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

</div>

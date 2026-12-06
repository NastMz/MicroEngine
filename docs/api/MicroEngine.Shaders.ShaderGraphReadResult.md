# Class ShaderGraphReadResult

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

The outcome of [Read](MicroEngine.Shaders.ShaderGraphFormat.md#MicroEngine_Shaders_ShaderGraphFormat_Read_System_String_): the graph when it could be read, and why not otherwise.

```csharp
public sealed record ShaderGraphReadResult : IEquatable<ShaderGraphReadResult>
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[ShaderGraphReadResult](MicroEngine.Shaders.ShaderGraphReadResult.md)

#### Implements

[IEquatable<ShaderGraphReadResult\>](https://learn.microsoft.com/dotnet/api/system.iequatable\-1)

## Constructors

### <a id="MicroEngine_Shaders_ShaderGraphReadResult__ctor_MicroEngine_Shaders_ShaderGraphReadStatus_MicroEngine_Shaders_ShaderGraph_System_String_"></a> ShaderGraphReadResult\(ShaderGraphReadStatus, ShaderGraph?, string?\)

The outcome of [Read](MicroEngine.Shaders.ShaderGraphFormat.md#MicroEngine_Shaders_ShaderGraphFormat_Read_System_String_): the graph when it could be read, and why not otherwise.

```csharp
public ShaderGraphReadResult(ShaderGraphReadStatus Status, ShaderGraph? Graph, string? Error)
```

#### Parameters

`Status` [ShaderGraphReadStatus](MicroEngine.Shaders.ShaderGraphReadStatus.md)

What was found.

`Graph` [ShaderGraph](MicroEngine.Shaders.ShaderGraph.md)?

The graph, for [Loaded](MicroEngine.Shaders.ShaderGraphReadStatus.md).

`Error` [string](https://learn.microsoft.com/dotnet/api/system.string)?

What went wrong, for the other statuses: the field's path and the problem.

## Properties

### <a id="MicroEngine_Shaders_ShaderGraphReadResult_Error"></a> Error

What went wrong, for the other statuses: the field's path and the problem.

```csharp
public string? Error { get; init; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)?

### <a id="MicroEngine_Shaders_ShaderGraphReadResult_Graph"></a> Graph

The graph, for [Loaded](MicroEngine.Shaders.ShaderGraphReadStatus.md).

```csharp
public ShaderGraph? Graph { get; init; }
```

#### Property Value

 [ShaderGraph](MicroEngine.Shaders.ShaderGraph.md)?

### <a id="MicroEngine_Shaders_ShaderGraphReadResult_Status"></a> Status

What was found.

```csharp
public ShaderGraphReadStatus Status { get; init; }
```

#### Property Value

 [ShaderGraphReadStatus](MicroEngine.Shaders.ShaderGraphReadStatus.md)

### <a id="MicroEngine_Shaders_ShaderGraphReadResult_Succeeded"></a> Succeeded

True when [Graph](MicroEngine.Shaders.ShaderGraphReadResult.md#MicroEngine_Shaders_ShaderGraphReadResult_Graph) holds the graph.

```csharp
public bool Succeeded { get; }
```

#### Property Value

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

## Methods

### <a id="MicroEngine_Shaders_ShaderGraphReadResult__Clone__"></a> <Clone\>$\(\)

```csharp
public ShaderGraphReadResult <Clone>$()
```

#### Returns

 [ShaderGraphReadResult](MicroEngine.Shaders.ShaderGraphReadResult.md)

### <a id="MicroEngine_Shaders_ShaderGraphReadResult_Deconstruct_MicroEngine_Shaders_ShaderGraphReadStatus__MicroEngine_Shaders_ShaderGraph__System_String__"></a> Deconstruct\(out ShaderGraphReadStatus, out ShaderGraph?, out string?\)

```csharp
public void Deconstruct(out ShaderGraphReadStatus Status, out ShaderGraph? Graph, out string? Error)
```

#### Parameters

`Status` [ShaderGraphReadStatus](MicroEngine.Shaders.ShaderGraphReadStatus.md)

`Graph` [ShaderGraph](MicroEngine.Shaders.ShaderGraph.md)?

`Error` [string](https://learn.microsoft.com/dotnet/api/system.string)?

### <a id="MicroEngine_Shaders_ShaderGraphReadResult_Equals_System_Object_"></a> Equals\(object?\)

```csharp
public override bool Equals(object? obj)
```

#### Parameters

`obj` [object](https://learn.microsoft.com/dotnet/api/system.object)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Shaders_ShaderGraphReadResult_Equals_MicroEngine_Shaders_ShaderGraphReadResult_"></a> Equals\(ShaderGraphReadResult?\)

```csharp
public bool Equals(ShaderGraphReadResult? other)
```

#### Parameters

`other` [ShaderGraphReadResult](MicroEngine.Shaders.ShaderGraphReadResult.md)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Shaders_ShaderGraphReadResult_GetHashCode"></a> GetHashCode\(\)

```csharp
public override int GetHashCode()
```

#### Returns

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_Shaders_ShaderGraphReadResult_ToString"></a> ToString\(\)

```csharp
public override string ToString()
```

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)

## Operators

### <a id="MicroEngine_Shaders_ShaderGraphReadResult_op_Equality_MicroEngine_Shaders_ShaderGraphReadResult_MicroEngine_Shaders_ShaderGraphReadResult_"></a> operator ==\(ShaderGraphReadResult?, ShaderGraphReadResult?\)

```csharp
public static bool operator ==(ShaderGraphReadResult? left, ShaderGraphReadResult? right)
```

#### Parameters

`left` [ShaderGraphReadResult](MicroEngine.Shaders.ShaderGraphReadResult.md)?

`right` [ShaderGraphReadResult](MicroEngine.Shaders.ShaderGraphReadResult.md)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Shaders_ShaderGraphReadResult_op_Inequality_MicroEngine_Shaders_ShaderGraphReadResult_MicroEngine_Shaders_ShaderGraphReadResult_"></a> operator \!=\(ShaderGraphReadResult?, ShaderGraphReadResult?\)

```csharp
public static bool operator !=(ShaderGraphReadResult? left, ShaderGraphReadResult? right)
```

#### Parameters

`left` [ShaderGraphReadResult](MicroEngine.Shaders.ShaderGraphReadResult.md)?

`right` [ShaderGraphReadResult](MicroEngine.Shaders.ShaderGraphReadResult.md)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

</div>

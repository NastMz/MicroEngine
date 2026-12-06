# Class ShaderGraphDiagnostic

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

One problem of a graph, as [Validate](MicroEngine.Shaders.ShaderGraph.md#MicroEngine_Shaders_ShaderGraph_Validate) lists it: a stable code (<code>SG0001</code>...), where it
is (a function, a node, a port) and what to do about it. An editor marks the node and port; a build prints
[ToString](MicroEngine.Shaders.ShaderGraphDiagnostic.md#MicroEngine_Shaders_ShaderGraphDiagnostic_ToString).

```csharp
public sealed record ShaderGraphDiagnostic : IEquatable<ShaderGraphDiagnostic>
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[ShaderGraphDiagnostic](MicroEngine.Shaders.ShaderGraphDiagnostic.md)

#### Implements

[IEquatable<ShaderGraphDiagnostic\>](https://learn.microsoft.com/dotnet/api/system.iequatable\-1)

## Constructors

### <a id="MicroEngine_Shaders_ShaderGraphDiagnostic__ctor_MicroEngine_Shaders_ShaderGraphSeverity_System_String_System_String_System_String_System_String_System_String_"></a> ShaderGraphDiagnostic\(ShaderGraphSeverity, string, string, string?, string?, string?\)

One problem of a graph, as [Validate](MicroEngine.Shaders.ShaderGraph.md#MicroEngine_Shaders_ShaderGraph_Validate) lists it: a stable code (<code>SG0001</code>...), where it
is (a function, a node, a port) and what to do about it. An editor marks the node and port; a build prints
[ToString](MicroEngine.Shaders.ShaderGraphDiagnostic.md#MicroEngine_Shaders_ShaderGraphDiagnostic_ToString).

```csharp
public ShaderGraphDiagnostic(ShaderGraphSeverity Severity, string Code, string Message, string? Node = null, string? Port = null, string? Function = null)
```

#### Parameters

`Severity` [ShaderGraphSeverity](MicroEngine.Shaders.ShaderGraphSeverity.md)

Whether the graph still generates a shader.

`Code` [string](https://learn.microsoft.com/dotnet/api/system.string)

The stable code: [ShaderGraphCodes](MicroEngine.Shaders.ShaderGraphCodes.md) lists them.

`Message` [string](https://learn.microsoft.com/dotnet/api/system.string)

What is wrong and what to do, in a sentence or two.

`Node` [string](https://learn.microsoft.com/dotnet/api/system.string)?

The node's id, or null when the problem is the graph's (a parameter, an output).

`Port` [string](https://learn.microsoft.com/dotnet/api/system.string)?

The input, output or property concerned, or null.

`Function` [string](https://learn.microsoft.com/dotnet/api/system.string)?

The function the node is in, or null for the graph's own nodes.

## Properties

### <a id="MicroEngine_Shaders_ShaderGraphDiagnostic_Code"></a> Code

The stable code: [ShaderGraphCodes](MicroEngine.Shaders.ShaderGraphCodes.md) lists them.

```csharp
public string Code { get; init; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraphDiagnostic_Function"></a> Function

The function the node is in, or null for the graph's own nodes.

```csharp
public string? Function { get; init; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)?

### <a id="MicroEngine_Shaders_ShaderGraphDiagnostic_IsError"></a> IsError

Whether the graph cannot generate a shader because of it.

```csharp
public bool IsError { get; }
```

#### Property Value

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Shaders_ShaderGraphDiagnostic_Message"></a> Message

What is wrong and what to do, in a sentence or two.

```csharp
public string Message { get; init; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraphDiagnostic_Node"></a> Node

The node's id, or null when the problem is the graph's (a parameter, an output).

```csharp
public string? Node { get; init; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)?

### <a id="MicroEngine_Shaders_ShaderGraphDiagnostic_Port"></a> Port

The input, output or property concerned, or null.

```csharp
public string? Port { get; init; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)?

### <a id="MicroEngine_Shaders_ShaderGraphDiagnostic_Severity"></a> Severity

Whether the graph still generates a shader.

```csharp
public ShaderGraphSeverity Severity { get; init; }
```

#### Property Value

 [ShaderGraphSeverity](MicroEngine.Shaders.ShaderGraphSeverity.md)

## Methods

### <a id="MicroEngine_Shaders_ShaderGraphDiagnostic__Clone__"></a> <Clone\>$\(\)

```csharp
public ShaderGraphDiagnostic <Clone>$()
```

#### Returns

 [ShaderGraphDiagnostic](MicroEngine.Shaders.ShaderGraphDiagnostic.md)

### <a id="MicroEngine_Shaders_ShaderGraphDiagnostic_Deconstruct_MicroEngine_Shaders_ShaderGraphSeverity__System_String__System_String__System_String__System_String__System_String__"></a> Deconstruct\(out ShaderGraphSeverity, out string, out string, out string?, out string?, out string?\)

```csharp
public void Deconstruct(out ShaderGraphSeverity Severity, out string Code, out string Message, out string? Node, out string? Port, out string? Function)
```

#### Parameters

`Severity` [ShaderGraphSeverity](MicroEngine.Shaders.ShaderGraphSeverity.md)

`Code` [string](https://learn.microsoft.com/dotnet/api/system.string)

`Message` [string](https://learn.microsoft.com/dotnet/api/system.string)

`Node` [string](https://learn.microsoft.com/dotnet/api/system.string)?

`Port` [string](https://learn.microsoft.com/dotnet/api/system.string)?

`Function` [string](https://learn.microsoft.com/dotnet/api/system.string)?

### <a id="MicroEngine_Shaders_ShaderGraphDiagnostic_Equals_System_Object_"></a> Equals\(object?\)

```csharp
public override bool Equals(object? obj)
```

#### Parameters

`obj` [object](https://learn.microsoft.com/dotnet/api/system.object)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Shaders_ShaderGraphDiagnostic_Equals_MicroEngine_Shaders_ShaderGraphDiagnostic_"></a> Equals\(ShaderGraphDiagnostic?\)

```csharp
public bool Equals(ShaderGraphDiagnostic? other)
```

#### Parameters

`other` [ShaderGraphDiagnostic](MicroEngine.Shaders.ShaderGraphDiagnostic.md)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Shaders_ShaderGraphDiagnostic_GetHashCode"></a> GetHashCode\(\)

```csharp
public override int GetHashCode()
```

#### Returns

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_Shaders_ShaderGraphDiagnostic_ToString"></a> ToString\(\)

"error SG0006 at node 'mix' port 'b' (in function 'ripple'): ...".

```csharp
public override string ToString()
```

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)

## Operators

### <a id="MicroEngine_Shaders_ShaderGraphDiagnostic_op_Equality_MicroEngine_Shaders_ShaderGraphDiagnostic_MicroEngine_Shaders_ShaderGraphDiagnostic_"></a> operator ==\(ShaderGraphDiagnostic?, ShaderGraphDiagnostic?\)

```csharp
public static bool operator ==(ShaderGraphDiagnostic? left, ShaderGraphDiagnostic? right)
```

#### Parameters

`left` [ShaderGraphDiagnostic](MicroEngine.Shaders.ShaderGraphDiagnostic.md)?

`right` [ShaderGraphDiagnostic](MicroEngine.Shaders.ShaderGraphDiagnostic.md)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Shaders_ShaderGraphDiagnostic_op_Inequality_MicroEngine_Shaders_ShaderGraphDiagnostic_MicroEngine_Shaders_ShaderGraphDiagnostic_"></a> operator \!=\(ShaderGraphDiagnostic?, ShaderGraphDiagnostic?\)

```csharp
public static bool operator !=(ShaderGraphDiagnostic? left, ShaderGraphDiagnostic? right)
```

#### Parameters

`left` [ShaderGraphDiagnostic](MicroEngine.Shaders.ShaderGraphDiagnostic.md)?

`right` [ShaderGraphDiagnostic](MicroEngine.Shaders.ShaderGraphDiagnostic.md)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

</div>

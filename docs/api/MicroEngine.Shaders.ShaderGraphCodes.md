# Class ShaderGraphCodes

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Shader graphs](../guide/shader-graphs.md)  

The codes of [ShaderGraphDiagnostic](MicroEngine.Shaders.ShaderGraphDiagnostic.md)s. They never change meaning; new problems get new codes.

```csharp
public static class ShaderGraphCodes
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[ShaderGraphCodes](MicroEngine.Shaders.ShaderGraphCodes.md)

## Fields

### <a id="MicroEngine_Shaders_ShaderGraphCodes_BackendLimit"></a> BackendLimit

More textures or parameter data than every shader-capable device accepts.

```csharp
public const string BackendLimit = "SG0014"
```

#### Field Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraphCodes_Cycle"></a> Cycle

Nodes feed each other in a loop, or functions call each other in one.

```csharp
public const string Cycle = "SG0007"
```

#### Field Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraphCodes_DuplicateId"></a> DuplicateId

Two nodes of one graph (or function) share an id, or an id is empty.

```csharp
public const string DuplicateId = "SG0002"
```

#### Field Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraphCodes_InvalidName"></a> InvalidName

A name that is not a valid, unreserved identifier, or a parameter declared twice.

```csharp
public const string InvalidName = "SG0013"
```

#### Field Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraphCodes_InvalidProperty"></a> InvalidProperty

A property the node type does not have, or a value it does not accept.

```csharp
public const string InvalidProperty = "SG0012"
```

#### Field Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraphCodes_InvalidValue"></a> InvalidValue

A value with a number of components its port cannot take, or a number that is not finite.

```csharp
public const string InvalidValue = "SG0017"
```

#### Field Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraphCodes_MissingFunction"></a> MissingFunction

A <code>function.call</code> names no function, or a function's declaration is not valid.

```csharp
public const string MissingFunction = "SG0016"
```

#### Field Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraphCodes_MissingNode"></a> MissingNode

A link names a node that does not exist.

```csharp
public const string MissingNode = "SG0003"
```

#### Field Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraphCodes_MissingOutput"></a> MissingOutput

A link names an output the node does not have.

```csharp
public const string MissingOutput = "SG0004"
```

#### Field Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraphCodes_MissingOutputLink"></a> MissingOutputLink

A required stage output (a fragment graph's <code>color</code>) or function result is not connected.

```csharp
public const string MissingOutputLink = "SG0008"
```

#### Field Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraphCodes_MissingParameter"></a> MissingParameter

A <code>parameter</code> node names no declared parameter, or a parameter's declaration is not valid.

```csharp
public const string MissingParameter = "SG0009"
```

#### Field Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraphCodes_TypeMismatch"></a> TypeMismatch

A value of one type reaches a port of another it cannot become.

```csharp
public const string TypeMismatch = "SG0006"
```

#### Field Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraphCodes_UnknownNodeType"></a> UnknownNodeType

A node's type is not in [ShaderNodes](MicroEngine.Shaders.ShaderNodes.md).

```csharp
public const string UnknownNodeType = "SG0001"
```

#### Field Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraphCodes_UnknownPort"></a> UnknownPort

An input, output or stage output that the node type or stage does not have.

```csharp
public const string UnknownPort = "SG0005"
```

#### Field Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraphCodes_UnsupportedNode"></a> UnsupportedNode

A node the stage or the place cannot run (a derivative outside a fragment graph, a built-in input in a function).

```csharp
public const string UnsupportedNode = "SG0011"
```

#### Field Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraphCodes_UnsupportedStage"></a> UnsupportedStage

The graph's stage is not one the engine generates (vertex graphs, today).

```csharp
public const string UnsupportedStage = "SG0010"
```

#### Field Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraphCodes_UnsupportedTarget"></a> UnsupportedTarget

A node one of the targets cannot run ([UnsupportedTargets](MicroEngine.Shaders.ShaderNodeType.md#MicroEngine_Shaders_ShaderNodeType_UnsupportedTargets)): coarse and fine derivatives, texel loads and texture sizes in web browsers.

```csharp
public const string UnsupportedTarget = "SG0018"
```

#### Field Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraphCodes_UnusedNode"></a> UnusedNode

A node no output depends on (a warning: editors keep unfinished work).

```csharp
public const string UnusedNode = "SG0015"
```

#### Field Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

</div>

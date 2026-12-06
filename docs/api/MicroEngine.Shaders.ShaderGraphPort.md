# Struct ShaderGraphPort

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

An output of a node: the node's id and the output port's name.

```csharp
public readonly struct ShaderGraphPort : IEquatable<ShaderGraphPort>
```

#### Implements

[IEquatable<ShaderGraphPort\>](https://learn.microsoft.com/dotnet/api/system.iequatable\-1)

## Constructors

### <a id="MicroEngine_Shaders_ShaderGraphPort__ctor_System_String_System_String_"></a> ShaderGraphPort\(string, string\)

An output of a node: the node's id and the output port's name.

```csharp
public ShaderGraphPort(string Node, string Output = "out")
```

#### Parameters

`Node` [string](https://learn.microsoft.com/dotnet/api/system.string)

The node's id.

`Output` [string](https://learn.microsoft.com/dotnet/api/system.string)

The output port's name (<code>out</code> for a node with one output).

## Fields

### <a id="MicroEngine_Shaders_ShaderGraphPort_DefaultOutput"></a> DefaultOutput

The name of a node's only output (and its first one): <code>out</code>.

```csharp
public const string DefaultOutput = "out"
```

#### Field Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

## Properties

### <a id="MicroEngine_Shaders_ShaderGraphPort_Node"></a> Node

The node's id.

```csharp
public string Node { get; init; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraphPort_Output"></a> Output

The output port's name (<code>out</code> for a node with one output).

```csharp
public string Output { get; init; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

## Methods

### <a id="MicroEngine_Shaders_ShaderGraphPort_Deconstruct_System_String__System_String__"></a> Deconstruct\(out string, out string\)

```csharp
public void Deconstruct(out string Node, out string Output)
```

#### Parameters

`Node` [string](https://learn.microsoft.com/dotnet/api/system.string)

`Output` [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraphPort_Equals_System_Object_"></a> Equals\(object\)

```csharp
public override bool Equals(object obj)
```

#### Parameters

`obj` [object](https://learn.microsoft.com/dotnet/api/system.object)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Shaders_ShaderGraphPort_Equals_MicroEngine_Shaders_ShaderGraphPort_"></a> Equals\(ShaderGraphPort\)

```csharp
public bool Equals(ShaderGraphPort other)
```

#### Parameters

`other` [ShaderGraphPort](MicroEngine.Shaders.ShaderGraphPort.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Shaders_ShaderGraphPort_GetHashCode"></a> GetHashCode\(\)

```csharp
public override int GetHashCode()
```

#### Returns

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_Shaders_ShaderGraphPort_ToString"></a> ToString\(\)

```csharp
public override string ToString()
```

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)

## Operators

### <a id="MicroEngine_Shaders_ShaderGraphPort_op_Equality_MicroEngine_Shaders_ShaderGraphPort_MicroEngine_Shaders_ShaderGraphPort_"></a> operator ==\(ShaderGraphPort, ShaderGraphPort\)

```csharp
public static bool operator ==(ShaderGraphPort left, ShaderGraphPort right)
```

#### Parameters

`left` [ShaderGraphPort](MicroEngine.Shaders.ShaderGraphPort.md)

`right` [ShaderGraphPort](MicroEngine.Shaders.ShaderGraphPort.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Shaders_ShaderGraphPort_op_Inequality_MicroEngine_Shaders_ShaderGraphPort_MicroEngine_Shaders_ShaderGraphPort_"></a> operator \!=\(ShaderGraphPort, ShaderGraphPort\)

```csharp
public static bool operator !=(ShaderGraphPort left, ShaderGraphPort right)
```

#### Parameters

`left` [ShaderGraphPort](MicroEngine.Shaders.ShaderGraphPort.md)

`right` [ShaderGraphPort](MicroEngine.Shaders.ShaderGraphPort.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

</div>

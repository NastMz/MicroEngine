# Class ShaderNodePort

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

An input or output of a node type.

```csharp
public sealed record ShaderNodePort : IEquatable<ShaderNodePort>
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[ShaderNodePort](MicroEngine.Shaders.ShaderNodePort.md)

#### Implements

[IEquatable<ShaderNodePort\>](https://learn.microsoft.com/dotnet/api/system.iequatable\-1)

## Constructors

### <a id="MicroEngine_Shaders_ShaderNodePort__ctor_System_String_MicroEngine_Shaders_ShaderPortType_System_Single___System_String_"></a> ShaderNodePort\(string, ShaderPortType, float\[\]?, string\)

An input or output of a node type.

```csharp
public ShaderNodePort(string Name, ShaderPortType Type, float[]? Default = null, string Description = "")
```

#### Parameters

`Name` [string](https://learn.microsoft.com/dotnet/api/system.string)

The port's name, what links and files use (<code>a</code>, <code>uv</code>, <code>out</code>).

`Type` [ShaderPortType](MicroEngine.Shaders.ShaderPortType.md)

What it carries.

`Default` [float](https://learn.microsoft.com/dotnet/api/system.single)\[\]?

For an input, its value when nothing is connected (one number, or one per component); null for zero, or for an input that must be connected (a texture).

`Description` [string](https://learn.microsoft.com/dotnet/api/system.string)

What it is, for an editor's tooltip.

## Properties

### <a id="MicroEngine_Shaders_ShaderNodePort_Default"></a> Default

For an input, its value when nothing is connected (one number, or one per component); null for zero, or for an input that must be connected (a texture).

```csharp
public float[]? Default { get; init; }
```

#### Property Value

 [float](https://learn.microsoft.com/dotnet/api/system.single)\[\]?

### <a id="MicroEngine_Shaders_ShaderNodePort_Description"></a> Description

What it is, for an editor's tooltip.

```csharp
public string Description { get; init; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderNodePort_Name"></a> Name

The port's name, what links and files use (<code>a</code>, <code>uv</code>, <code>out</code>).

```csharp
public string Name { get; init; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderNodePort_Type"></a> Type

What it carries.

```csharp
public ShaderPortType Type { get; init; }
```

#### Property Value

 [ShaderPortType](MicroEngine.Shaders.ShaderPortType.md)

## Methods

### <a id="MicroEngine_Shaders_ShaderNodePort__Clone__"></a> <Clone\>$\(\)

```csharp
public ShaderNodePort <Clone>$()
```

#### Returns

 [ShaderNodePort](MicroEngine.Shaders.ShaderNodePort.md)

### <a id="MicroEngine_Shaders_ShaderNodePort_Deconstruct_System_String__MicroEngine_Shaders_ShaderPortType__System_Single____System_String__"></a> Deconstruct\(out string, out ShaderPortType, out float\[\]?, out string\)

```csharp
public void Deconstruct(out string Name, out ShaderPortType Type, out float[]? Default, out string Description)
```

#### Parameters

`Name` [string](https://learn.microsoft.com/dotnet/api/system.string)

`Type` [ShaderPortType](MicroEngine.Shaders.ShaderPortType.md)

`Default` [float](https://learn.microsoft.com/dotnet/api/system.single)\[\]?

`Description` [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderNodePort_Equals_System_Object_"></a> Equals\(object?\)

```csharp
public override bool Equals(object? obj)
```

#### Parameters

`obj` [object](https://learn.microsoft.com/dotnet/api/system.object)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Shaders_ShaderNodePort_Equals_MicroEngine_Shaders_ShaderNodePort_"></a> Equals\(ShaderNodePort?\)

```csharp
public bool Equals(ShaderNodePort? other)
```

#### Parameters

`other` [ShaderNodePort](MicroEngine.Shaders.ShaderNodePort.md)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Shaders_ShaderNodePort_GetHashCode"></a> GetHashCode\(\)

```csharp
public override int GetHashCode()
```

#### Returns

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_Shaders_ShaderNodePort_ToString"></a> ToString\(\)

```csharp
public override string ToString()
```

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)

## Operators

### <a id="MicroEngine_Shaders_ShaderNodePort_op_Equality_MicroEngine_Shaders_ShaderNodePort_MicroEngine_Shaders_ShaderNodePort_"></a> operator ==\(ShaderNodePort?, ShaderNodePort?\)

```csharp
public static bool operator ==(ShaderNodePort? left, ShaderNodePort? right)
```

#### Parameters

`left` [ShaderNodePort](MicroEngine.Shaders.ShaderNodePort.md)?

`right` [ShaderNodePort](MicroEngine.Shaders.ShaderNodePort.md)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Shaders_ShaderNodePort_op_Inequality_MicroEngine_Shaders_ShaderNodePort_MicroEngine_Shaders_ShaderNodePort_"></a> operator \!=\(ShaderNodePort?, ShaderNodePort?\)

```csharp
public static bool operator !=(ShaderNodePort? left, ShaderNodePort? right)
```

#### Parameters

`left` [ShaderNodePort](MicroEngine.Shaders.ShaderNodePort.md)?

`right` [ShaderNodePort](MicroEngine.Shaders.ShaderNodePort.md)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

</div>

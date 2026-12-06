# Class ShaderGraphFunctionPort

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

A port of a [ShaderGraphFunction](MicroEngine.Shaders.ShaderGraphFunction.md): a name and a type.

```csharp
public sealed record ShaderGraphFunctionPort : IEquatable<ShaderGraphFunctionPort>
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[ShaderGraphFunctionPort](MicroEngine.Shaders.ShaderGraphFunctionPort.md)

#### Implements

[IEquatable<ShaderGraphFunctionPort\>](https://learn.microsoft.com/dotnet/api/system.iequatable\-1)

## Constructors

### <a id="MicroEngine_Shaders_ShaderGraphFunctionPort__ctor_System_String_MicroEngine_Shaders_ShaderType_"></a> ShaderGraphFunctionPort\(string, ShaderType\)

A port of a [ShaderGraphFunction](MicroEngine.Shaders.ShaderGraphFunction.md): a name and a type.

```csharp
public ShaderGraphFunctionPort(string Name, ShaderType Type)
```

#### Parameters

`Name` [string](https://learn.microsoft.com/dotnet/api/system.string)

`Type` [ShaderType](MicroEngine.Shaders.ShaderType.md)

## Properties

### <a id="MicroEngine_Shaders_ShaderGraphFunctionPort_Name"></a> Name

```csharp
public string Name { get; init; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraphFunctionPort_Type"></a> Type

```csharp
public ShaderType Type { get; init; }
```

#### Property Value

 [ShaderType](MicroEngine.Shaders.ShaderType.md)

## Methods

### <a id="MicroEngine_Shaders_ShaderGraphFunctionPort__Clone__"></a> <Clone\>$\(\)

```csharp
public ShaderGraphFunctionPort <Clone>$()
```

#### Returns

 [ShaderGraphFunctionPort](MicroEngine.Shaders.ShaderGraphFunctionPort.md)

### <a id="MicroEngine_Shaders_ShaderGraphFunctionPort_Deconstruct_System_String__MicroEngine_Shaders_ShaderType__"></a> Deconstruct\(out string, out ShaderType\)

```csharp
public void Deconstruct(out string Name, out ShaderType Type)
```

#### Parameters

`Name` [string](https://learn.microsoft.com/dotnet/api/system.string)

`Type` [ShaderType](MicroEngine.Shaders.ShaderType.md)

### <a id="MicroEngine_Shaders_ShaderGraphFunctionPort_Equals_System_Object_"></a> Equals\(object?\)

```csharp
public override bool Equals(object? obj)
```

#### Parameters

`obj` [object](https://learn.microsoft.com/dotnet/api/system.object)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Shaders_ShaderGraphFunctionPort_Equals_MicroEngine_Shaders_ShaderGraphFunctionPort_"></a> Equals\(ShaderGraphFunctionPort?\)

```csharp
public bool Equals(ShaderGraphFunctionPort? other)
```

#### Parameters

`other` [ShaderGraphFunctionPort](MicroEngine.Shaders.ShaderGraphFunctionPort.md)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Shaders_ShaderGraphFunctionPort_GetHashCode"></a> GetHashCode\(\)

```csharp
public override int GetHashCode()
```

#### Returns

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_Shaders_ShaderGraphFunctionPort_ToString"></a> ToString\(\)

```csharp
public override string ToString()
```

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)

## Operators

### <a id="MicroEngine_Shaders_ShaderGraphFunctionPort_op_Equality_MicroEngine_Shaders_ShaderGraphFunctionPort_MicroEngine_Shaders_ShaderGraphFunctionPort_"></a> operator ==\(ShaderGraphFunctionPort?, ShaderGraphFunctionPort?\)

```csharp
public static bool operator ==(ShaderGraphFunctionPort? left, ShaderGraphFunctionPort? right)
```

#### Parameters

`left` [ShaderGraphFunctionPort](MicroEngine.Shaders.ShaderGraphFunctionPort.md)?

`right` [ShaderGraphFunctionPort](MicroEngine.Shaders.ShaderGraphFunctionPort.md)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Shaders_ShaderGraphFunctionPort_op_Inequality_MicroEngine_Shaders_ShaderGraphFunctionPort_MicroEngine_Shaders_ShaderGraphFunctionPort_"></a> operator \!=\(ShaderGraphFunctionPort?, ShaderGraphFunctionPort?\)

```csharp
public static bool operator !=(ShaderGraphFunctionPort? left, ShaderGraphFunctionPort? right)
```

#### Parameters

`left` [ShaderGraphFunctionPort](MicroEngine.Shaders.ShaderGraphFunctionPort.md)?

`right` [ShaderGraphFunctionPort](MicroEngine.Shaders.ShaderGraphFunctionPort.md)?

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

</div>

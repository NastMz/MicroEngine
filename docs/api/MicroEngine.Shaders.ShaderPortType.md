# Struct ShaderPortType

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

The type of a node's port: one [ShaderType](MicroEngine.Shaders.ShaderType.md), or [Dynamic](MicroEngine.Shaders.ShaderPortType.md#MicroEngine_Shaders_ShaderPortType_Dynamic) (a float or float vector that
takes the widest float vector connected to the node's dynamic inputs, as Unity's "dynamic vector"; a float
connected to it is repeated over the components, any other width is an error).

```csharp
public readonly struct ShaderPortType : IEquatable<ShaderPortType>
```

#### Implements

[IEquatable<ShaderPortType\>](https://learn.microsoft.com/dotnet/api/system.iequatable\-1)

## Properties

### <a id="MicroEngine_Shaders_ShaderPortType_Dynamic"></a> Dynamic

A dynamic float or float vector.

```csharp
public static ShaderPortType Dynamic { get; }
```

#### Property Value

 [ShaderPortType](MicroEngine.Shaders.ShaderPortType.md)

### <a id="MicroEngine_Shaders_ShaderPortType_Fixed"></a> Fixed

The port's one type, or null for a dynamic port.

```csharp
public ShaderType? Fixed { get; }
```

#### Property Value

 [ShaderType](MicroEngine.Shaders.ShaderType.md)?

### <a id="MicroEngine_Shaders_ShaderPortType_IsDynamic"></a> IsDynamic

Whether the port is dynamic.

```csharp
public bool IsDynamic { get; }
```

#### Property Value

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

## Methods

### <a id="MicroEngine_Shaders_ShaderPortType_Equals_System_Object_"></a> Equals\(object\)

```csharp
public override bool Equals(object obj)
```

#### Parameters

`obj` [object](https://learn.microsoft.com/dotnet/api/system.object)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Shaders_ShaderPortType_Equals_MicroEngine_Shaders_ShaderPortType_"></a> Equals\(ShaderPortType\)

```csharp
public bool Equals(ShaderPortType other)
```

#### Parameters

`other` [ShaderPortType](MicroEngine.Shaders.ShaderPortType.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Shaders_ShaderPortType_GetHashCode"></a> GetHashCode\(\)

```csharp
public override int GetHashCode()
```

#### Returns

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_Shaders_ShaderPortType_Of_MicroEngine_Shaders_ShaderType_"></a> Of\(ShaderType\)

A port of exactly <code class="paramref">type</code>.

```csharp
public static ShaderPortType Of(ShaderType type)
```

#### Parameters

`type` [ShaderType](MicroEngine.Shaders.ShaderType.md)

#### Returns

 [ShaderPortType](MicroEngine.Shaders.ShaderPortType.md)

### <a id="MicroEngine_Shaders_ShaderPortType_ToString"></a> ToString\(\)

The type, or "dynamic".

```csharp
public override string ToString()
```

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)

## Operators

### <a id="MicroEngine_Shaders_ShaderPortType_op_Equality_MicroEngine_Shaders_ShaderPortType_MicroEngine_Shaders_ShaderPortType_"></a> operator ==\(ShaderPortType, ShaderPortType\)

```csharp
public static bool operator ==(ShaderPortType left, ShaderPortType right)
```

#### Parameters

`left` [ShaderPortType](MicroEngine.Shaders.ShaderPortType.md)

`right` [ShaderPortType](MicroEngine.Shaders.ShaderPortType.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Shaders_ShaderPortType_op_Implicit_MicroEngine_Shaders_ShaderType__MicroEngine_Shaders_ShaderPortType"></a> implicit operator ShaderPortType\(ShaderType\)

A port of exactly <code class="paramref">type</code>.

```csharp
public static implicit operator ShaderPortType(ShaderType type)
```

#### Parameters

`type` [ShaderType](MicroEngine.Shaders.ShaderType.md)

#### Returns

 [ShaderPortType](MicroEngine.Shaders.ShaderPortType.md)

### <a id="MicroEngine_Shaders_ShaderPortType_op_Inequality_MicroEngine_Shaders_ShaderPortType_MicroEngine_Shaders_ShaderPortType_"></a> operator \!=\(ShaderPortType, ShaderPortType\)

```csharp
public static bool operator !=(ShaderPortType left, ShaderPortType right)
```

#### Parameters

`left` [ShaderPortType](MicroEngine.Shaders.ShaderPortType.md)

`right` [ShaderPortType](MicroEngine.Shaders.ShaderPortType.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

</div>

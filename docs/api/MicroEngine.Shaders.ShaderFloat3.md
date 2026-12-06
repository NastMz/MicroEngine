# Struct ShaderFloat3

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

A float3 in a graph being built: a colour without alpha, a direction.

```csharp
public readonly struct ShaderFloat3 : IShaderVector<ShaderFloat3>, IShaderValue<ShaderFloat3>, IShaderValue
```

#### Implements

[IShaderVector<ShaderFloat3\>](MicroEngine.Shaders.IShaderVector\-1.md), 
[IShaderValue<ShaderFloat3\>](MicroEngine.Shaders.IShaderValue\-1.md), 
[IShaderValue](MicroEngine.Shaders.IShaderValue.md)

## Properties

### <a id="MicroEngine_Shaders_ShaderFloat3_Builder"></a> Builder

The builder whose graph holds the value's node, or null for a constant.

```csharp
public ShaderGraphBuilder? Builder { get; }
```

#### Property Value

 [ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md)?

### <a id="MicroEngine_Shaders_ShaderFloat3_Input"></a> Input

What an input connected to the value gets: a link to the node's output, or the constant.

```csharp
public ShaderGraphInput Input { get; }
```

#### Property Value

 [ShaderGraphInput](MicroEngine.Shaders.ShaderGraphInput.md)

### <a id="MicroEngine_Shaders_ShaderFloat3_Type"></a> Type

What the value is.

```csharp
public ShaderType Type { get; }
```

#### Property Value

 [ShaderType](MicroEngine.Shaders.ShaderType.md)

### <a id="MicroEngine_Shaders_ShaderFloat3_ValueType"></a> ValueType

The type every value of [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md) has.

```csharp
static ShaderType ValueType { get; }
```

#### Property Value

 [ShaderType](MicroEngine.Shaders.ShaderType.md)

### <a id="MicroEngine_Shaders_ShaderFloat3_X"></a> X

The x (red) component.

```csharp
public ShaderFloat X { get; }
```

#### Property Value

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderFloat3_XY"></a> XY

(x, y).

```csharp
public ShaderFloat2 XY { get; }
```

#### Property Value

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderFloat3_Y"></a> Y

The y (green) component.

```csharp
public ShaderFloat Y { get; }
```

#### Property Value

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderFloat3_Z"></a> Z

The z (blue) component.

```csharp
public ShaderFloat Z { get; }
```

#### Property Value

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

## Methods

### <a id="MicroEngine_Shaders_ShaderFloat3_From_MicroEngine_Shaders_ShaderGraphBuilder_MicroEngine_Shaders_ShaderGraphPort_"></a> From\(ShaderGraphBuilder, ShaderGraphPort\)

The value of output <code class="paramref">port</code> in <code class="paramref">builder</code>'s graph.

```csharp
static ShaderFloat3 From(ShaderGraphBuilder builder, ShaderGraphPort port)
```

#### Parameters

`builder` [ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md)

`port` [ShaderGraphPort](MicroEngine.Shaders.ShaderGraphPort.md)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderFloat3_Splat_System_Single_"></a> Splat\(float\)

A constant with every component <code class="paramref">value</code>.

```csharp
static ShaderFloat3 Splat(float value)
```

#### Parameters

`value` [float](https://learn.microsoft.com/dotnet/api/system.single)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

## Operators

### <a id="MicroEngine_Shaders_ShaderFloat3_op_Addition_MicroEngine_Shaders_ShaderFloat3_MicroEngine_Shaders_ShaderFloat3_"></a> operator \+\(ShaderFloat3, ShaderFloat3\)

```csharp
public static ShaderFloat3 operator +(ShaderFloat3 a, ShaderFloat3 b)
```

#### Parameters

`a` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

`b` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderFloat3_op_Division_MicroEngine_Shaders_ShaderFloat3_MicroEngine_Shaders_ShaderFloat3_"></a> operator /\(ShaderFloat3, ShaderFloat3\)

```csharp
public static ShaderFloat3 operator /(ShaderFloat3 a, ShaderFloat3 b)
```

#### Parameters

`a` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

`b` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderFloat3_op_Division_MicroEngine_Shaders_ShaderFloat3_MicroEngine_Shaders_ShaderFloat_"></a> operator /\(ShaderFloat3, ShaderFloat\)

```csharp
public static ShaderFloat3 operator /(ShaderFloat3 a, ShaderFloat b)
```

#### Parameters

`a` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

`b` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderFloat3_op_Implicit_System_Numerics_Vector3__MicroEngine_Shaders_ShaderFloat3"></a> implicit operator ShaderFloat3\(Vector3\)

A constant.

```csharp
public static implicit operator ShaderFloat3(Vector3 value)
```

#### Parameters

`value` [Vector3](https://learn.microsoft.com/dotnet/api/system.numerics.vector3)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderFloat3_op_Implicit_System_Single__MicroEngine_Shaders_ShaderFloat3"></a> implicit operator ShaderFloat3\(float\)

A constant with every component <code class="paramref">value</code>.

```csharp
public static implicit operator ShaderFloat3(float value)
```

#### Parameters

`value` [float](https://learn.microsoft.com/dotnet/api/system.single)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderFloat3_op_Implicit_MicroEngine_Shaders_ShaderFloat__MicroEngine_Shaders_ShaderFloat3"></a> implicit operator ShaderFloat3\(ShaderFloat\)

A float repeated in every component.

```csharp
public static implicit operator ShaderFloat3(ShaderFloat value)
```

#### Parameters

`value` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderFloat3_op_Multiply_MicroEngine_Shaders_ShaderFloat3_MicroEngine_Shaders_ShaderFloat3_"></a> operator \*\(ShaderFloat3, ShaderFloat3\)

```csharp
public static ShaderFloat3 operator *(ShaderFloat3 a, ShaderFloat3 b)
```

#### Parameters

`a` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

`b` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderFloat3_op_Multiply_MicroEngine_Shaders_ShaderFloat3_MicroEngine_Shaders_ShaderFloat_"></a> operator \*\(ShaderFloat3, ShaderFloat\)

```csharp
public static ShaderFloat3 operator *(ShaderFloat3 a, ShaderFloat b)
```

#### Parameters

`a` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

`b` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderFloat3_op_Multiply_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat3_"></a> operator \*\(ShaderFloat, ShaderFloat3\)

```csharp
public static ShaderFloat3 operator *(ShaderFloat a, ShaderFloat3 b)
```

#### Parameters

`a` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`b` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderFloat3_op_Subtraction_MicroEngine_Shaders_ShaderFloat3_MicroEngine_Shaders_ShaderFloat3_"></a> operator \-\(ShaderFloat3, ShaderFloat3\)

```csharp
public static ShaderFloat3 operator -(ShaderFloat3 a, ShaderFloat3 b)
```

#### Parameters

`a` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

`b` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderFloat3_op_UnaryNegation_MicroEngine_Shaders_ShaderFloat3_"></a> operator \-\(ShaderFloat3\)

```csharp
public static ShaderFloat3 operator -(ShaderFloat3 a)
```

#### Parameters

`a` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

</div>

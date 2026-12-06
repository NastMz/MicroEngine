# Struct ShaderFloat4

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

A float4 in a graph being built: a colour with alpha.

```csharp
public readonly struct ShaderFloat4 : IShaderVector<ShaderFloat4>, IShaderValue<ShaderFloat4>, IShaderValue
```

#### Implements

[IShaderVector<ShaderFloat4\>](MicroEngine.Shaders.IShaderVector\-1.md), 
[IShaderValue<ShaderFloat4\>](MicroEngine.Shaders.IShaderValue\-1.md), 
[IShaderValue](MicroEngine.Shaders.IShaderValue.md)

## Properties

### <a id="MicroEngine_Shaders_ShaderFloat4_A"></a> A

The alpha (w) component.

```csharp
public ShaderFloat A { get; }
```

#### Property Value

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderFloat4_Builder"></a> Builder

The builder whose graph holds the value's node, or null for a constant.

```csharp
public ShaderGraphBuilder? Builder { get; }
```

#### Property Value

 [ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md)?

### <a id="MicroEngine_Shaders_ShaderFloat4_Input"></a> Input

What an input connected to the value gets: a link to the node's output, or the constant.

```csharp
public ShaderGraphInput Input { get; }
```

#### Property Value

 [ShaderGraphInput](MicroEngine.Shaders.ShaderGraphInput.md)

### <a id="MicroEngine_Shaders_ShaderFloat4_RGB"></a> RGB

The colour without alpha (x, y, z).

```csharp
public ShaderFloat3 RGB { get; }
```

#### Property Value

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderFloat4_Type"></a> Type

What the value is.

```csharp
public ShaderType Type { get; }
```

#### Property Value

 [ShaderType](MicroEngine.Shaders.ShaderType.md)

### <a id="MicroEngine_Shaders_ShaderFloat4_ValueType"></a> ValueType

The type every value of [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md) has.

```csharp
static ShaderType ValueType { get; }
```

#### Property Value

 [ShaderType](MicroEngine.Shaders.ShaderType.md)

### <a id="MicroEngine_Shaders_ShaderFloat4_W"></a> W

The w (alpha) component.

```csharp
public ShaderFloat W { get; }
```

#### Property Value

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderFloat4_X"></a> X

The x (red) component.

```csharp
public ShaderFloat X { get; }
```

#### Property Value

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderFloat4_XY"></a> XY

(x, y).

```csharp
public ShaderFloat2 XY { get; }
```

#### Property Value

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderFloat4_Y"></a> Y

The y (green) component.

```csharp
public ShaderFloat Y { get; }
```

#### Property Value

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderFloat4_Z"></a> Z

The z (blue) component.

```csharp
public ShaderFloat Z { get; }
```

#### Property Value

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

## Methods

### <a id="MicroEngine_Shaders_ShaderFloat4_From_MicroEngine_Shaders_ShaderGraphBuilder_MicroEngine_Shaders_ShaderGraphPort_"></a> From\(ShaderGraphBuilder, ShaderGraphPort\)

The value of output <code class="paramref">port</code> in <code class="paramref">builder</code>'s graph.

```csharp
static ShaderFloat4 From(ShaderGraphBuilder builder, ShaderGraphPort port)
```

#### Parameters

`builder` [ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md)

`port` [ShaderGraphPort](MicroEngine.Shaders.ShaderGraphPort.md)

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

### <a id="MicroEngine_Shaders_ShaderFloat4_Splat_System_Single_"></a> Splat\(float\)

A constant with every component <code class="paramref">value</code>.

```csharp
static ShaderFloat4 Splat(float value)
```

#### Parameters

`value` [float](https://learn.microsoft.com/dotnet/api/system.single)

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

## Operators

### <a id="MicroEngine_Shaders_ShaderFloat4_op_Addition_MicroEngine_Shaders_ShaderFloat4_MicroEngine_Shaders_ShaderFloat4_"></a> operator \+\(ShaderFloat4, ShaderFloat4\)

```csharp
public static ShaderFloat4 operator +(ShaderFloat4 a, ShaderFloat4 b)
```

#### Parameters

`a` [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

`b` [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

### <a id="MicroEngine_Shaders_ShaderFloat4_op_Division_MicroEngine_Shaders_ShaderFloat4_MicroEngine_Shaders_ShaderFloat4_"></a> operator /\(ShaderFloat4, ShaderFloat4\)

```csharp
public static ShaderFloat4 operator /(ShaderFloat4 a, ShaderFloat4 b)
```

#### Parameters

`a` [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

`b` [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

### <a id="MicroEngine_Shaders_ShaderFloat4_op_Division_MicroEngine_Shaders_ShaderFloat4_MicroEngine_Shaders_ShaderFloat_"></a> operator /\(ShaderFloat4, ShaderFloat\)

```csharp
public static ShaderFloat4 operator /(ShaderFloat4 a, ShaderFloat b)
```

#### Parameters

`a` [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

`b` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

### <a id="MicroEngine_Shaders_ShaderFloat4_op_Implicit_System_Numerics_Vector4__MicroEngine_Shaders_ShaderFloat4"></a> implicit operator ShaderFloat4\(Vector4\)

A constant.

```csharp
public static implicit operator ShaderFloat4(Vector4 value)
```

#### Parameters

`value` [Vector4](https://learn.microsoft.com/dotnet/api/system.numerics.vector4)

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

### <a id="MicroEngine_Shaders_ShaderFloat4_op_Implicit_System_Single__MicroEngine_Shaders_ShaderFloat4"></a> implicit operator ShaderFloat4\(float\)

A constant with every component <code class="paramref">value</code>.

```csharp
public static implicit operator ShaderFloat4(float value)
```

#### Parameters

`value` [float](https://learn.microsoft.com/dotnet/api/system.single)

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

### <a id="MicroEngine_Shaders_ShaderFloat4_op_Implicit_MicroEngine_Shaders_ShaderFloat__MicroEngine_Shaders_ShaderFloat4"></a> implicit operator ShaderFloat4\(ShaderFloat\)

A float repeated in every component.

```csharp
public static implicit operator ShaderFloat4(ShaderFloat value)
```

#### Parameters

`value` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

### <a id="MicroEngine_Shaders_ShaderFloat4_op_Multiply_MicroEngine_Shaders_ShaderFloat4_MicroEngine_Shaders_ShaderFloat4_"></a> operator \*\(ShaderFloat4, ShaderFloat4\)

```csharp
public static ShaderFloat4 operator *(ShaderFloat4 a, ShaderFloat4 b)
```

#### Parameters

`a` [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

`b` [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

### <a id="MicroEngine_Shaders_ShaderFloat4_op_Multiply_MicroEngine_Shaders_ShaderFloat4_MicroEngine_Shaders_ShaderFloat_"></a> operator \*\(ShaderFloat4, ShaderFloat\)

```csharp
public static ShaderFloat4 operator *(ShaderFloat4 a, ShaderFloat b)
```

#### Parameters

`a` [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

`b` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

### <a id="MicroEngine_Shaders_ShaderFloat4_op_Multiply_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat4_"></a> operator \*\(ShaderFloat, ShaderFloat4\)

```csharp
public static ShaderFloat4 operator *(ShaderFloat a, ShaderFloat4 b)
```

#### Parameters

`a` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`b` [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

### <a id="MicroEngine_Shaders_ShaderFloat4_op_Subtraction_MicroEngine_Shaders_ShaderFloat4_MicroEngine_Shaders_ShaderFloat4_"></a> operator \-\(ShaderFloat4, ShaderFloat4\)

```csharp
public static ShaderFloat4 operator -(ShaderFloat4 a, ShaderFloat4 b)
```

#### Parameters

`a` [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

`b` [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

### <a id="MicroEngine_Shaders_ShaderFloat4_op_UnaryNegation_MicroEngine_Shaders_ShaderFloat4_"></a> operator \-\(ShaderFloat4\)

```csharp
public static ShaderFloat4 operator -(ShaderFloat4 a)
```

#### Parameters

`a` [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

</div>

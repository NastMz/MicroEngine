# Struct ShaderFloat2

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

A float2 in a graph being built: a texture coordinate, a position, a size.

```csharp
public readonly struct ShaderFloat2 : IShaderVector<ShaderFloat2>, IShaderValue<ShaderFloat2>, IShaderValue
```

#### Implements

[IShaderVector<ShaderFloat2\>](MicroEngine.Shaders.IShaderVector\-1.md), 
[IShaderValue<ShaderFloat2\>](MicroEngine.Shaders.IShaderValue\-1.md), 
[IShaderValue](MicroEngine.Shaders.IShaderValue.md)

## Properties

### <a id="MicroEngine_Shaders_ShaderFloat2_Builder"></a> Builder

The builder whose graph holds the value's node, or null for a constant.

```csharp
public ShaderGraphBuilder? Builder { get; }
```

#### Property Value

 [ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md)?

### <a id="MicroEngine_Shaders_ShaderFloat2_Input"></a> Input

What an input connected to the value gets: a link to the node's output, or the constant.

```csharp
public ShaderGraphInput Input { get; }
```

#### Property Value

 [ShaderGraphInput](MicroEngine.Shaders.ShaderGraphInput.md)

### <a id="MicroEngine_Shaders_ShaderFloat2_Type"></a> Type

What the value is.

```csharp
public ShaderType Type { get; }
```

#### Property Value

 [ShaderType](MicroEngine.Shaders.ShaderType.md)

### <a id="MicroEngine_Shaders_ShaderFloat2_ValueType"></a> ValueType

The type every value of [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md) has.

```csharp
static ShaderType ValueType { get; }
```

#### Property Value

 [ShaderType](MicroEngine.Shaders.ShaderType.md)

### <a id="MicroEngine_Shaders_ShaderFloat2_X"></a> X

The x component.

```csharp
public ShaderFloat X { get; }
```

#### Property Value

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderFloat2_Y"></a> Y

The y component.

```csharp
public ShaderFloat Y { get; }
```

#### Property Value

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderFloat2_YX"></a> YX

(y, x).

```csharp
public ShaderFloat2 YX { get; }
```

#### Property Value

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

## Methods

### <a id="MicroEngine_Shaders_ShaderFloat2_From_MicroEngine_Shaders_ShaderGraphBuilder_MicroEngine_Shaders_ShaderGraphPort_"></a> From\(ShaderGraphBuilder, ShaderGraphPort\)

The value of output <code class="paramref">port</code> in <code class="paramref">builder</code>'s graph.

```csharp
static ShaderFloat2 From(ShaderGraphBuilder builder, ShaderGraphPort port)
```

#### Parameters

`builder` [ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md)

`port` [ShaderGraphPort](MicroEngine.Shaders.ShaderGraphPort.md)

#### Returns

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderFloat2_Splat_System_Single_"></a> Splat\(float\)

A constant with every component <code class="paramref">value</code>.

```csharp
static ShaderFloat2 Splat(float value)
```

#### Parameters

`value` [float](https://learn.microsoft.com/dotnet/api/system.single)

#### Returns

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

## Operators

### <a id="MicroEngine_Shaders_ShaderFloat2_op_Addition_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat2_"></a> operator \+\(ShaderFloat2, ShaderFloat2\)

```csharp
public static ShaderFloat2 operator +(ShaderFloat2 a, ShaderFloat2 b)
```

#### Parameters

`a` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`b` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

#### Returns

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderFloat2_op_Division_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat2_"></a> operator /\(ShaderFloat2, ShaderFloat2\)

```csharp
public static ShaderFloat2 operator /(ShaderFloat2 a, ShaderFloat2 b)
```

#### Parameters

`a` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`b` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

#### Returns

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderFloat2_op_Division_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat_"></a> operator /\(ShaderFloat2, ShaderFloat\)

```csharp
public static ShaderFloat2 operator /(ShaderFloat2 a, ShaderFloat b)
```

#### Parameters

`a` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`b` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderFloat2_op_Implicit_System_Numerics_Vector2__MicroEngine_Shaders_ShaderFloat2"></a> implicit operator ShaderFloat2\(Vector2\)

A constant.

```csharp
public static implicit operator ShaderFloat2(Vector2 value)
```

#### Parameters

`value` [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

#### Returns

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderFloat2_op_Implicit_System_Single__MicroEngine_Shaders_ShaderFloat2"></a> implicit operator ShaderFloat2\(float\)

A constant with both components <code class="paramref">value</code>.

```csharp
public static implicit operator ShaderFloat2(float value)
```

#### Parameters

`value` [float](https://learn.microsoft.com/dotnet/api/system.single)

#### Returns

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderFloat2_op_Implicit_MicroEngine_Shaders_ShaderFloat__MicroEngine_Shaders_ShaderFloat2"></a> implicit operator ShaderFloat2\(ShaderFloat\)

A float repeated in both components.

```csharp
public static implicit operator ShaderFloat2(ShaderFloat value)
```

#### Parameters

`value` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderFloat2_op_Multiply_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat2_"></a> operator \*\(ShaderFloat2, ShaderFloat2\)

```csharp
public static ShaderFloat2 operator *(ShaderFloat2 a, ShaderFloat2 b)
```

#### Parameters

`a` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`b` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

#### Returns

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderFloat2_op_Multiply_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat_"></a> operator \*\(ShaderFloat2, ShaderFloat\)

```csharp
public static ShaderFloat2 operator *(ShaderFloat2 a, ShaderFloat b)
```

#### Parameters

`a` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`b` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderFloat2_op_Multiply_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat2_"></a> operator \*\(ShaderFloat, ShaderFloat2\)

```csharp
public static ShaderFloat2 operator *(ShaderFloat a, ShaderFloat2 b)
```

#### Parameters

`a` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`b` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

#### Returns

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderFloat2_op_Subtraction_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat2_"></a> operator \-\(ShaderFloat2, ShaderFloat2\)

```csharp
public static ShaderFloat2 operator -(ShaderFloat2 a, ShaderFloat2 b)
```

#### Parameters

`a` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`b` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

#### Returns

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderFloat2_op_UnaryNegation_MicroEngine_Shaders_ShaderFloat2_"></a> operator \-\(ShaderFloat2\)

```csharp
public static ShaderFloat2 operator -(ShaderFloat2 a)
```

#### Parameters

`a` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

#### Returns

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

</div>

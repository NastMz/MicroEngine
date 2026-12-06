# Struct ShaderFloat

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

A float in a graph being built.

```csharp
public readonly struct ShaderFloat : IShaderVector<ShaderFloat>, IShaderValue<ShaderFloat>, IShaderValue
```

#### Implements

[IShaderVector<ShaderFloat\>](MicroEngine.Shaders.IShaderVector\-1.md), 
[IShaderValue<ShaderFloat\>](MicroEngine.Shaders.IShaderValue\-1.md), 
[IShaderValue](MicroEngine.Shaders.IShaderValue.md)

## Properties

### <a id="MicroEngine_Shaders_ShaderFloat_Builder"></a> Builder

The builder whose graph holds the value's node, or null for a constant.

```csharp
public ShaderGraphBuilder? Builder { get; }
```

#### Property Value

 [ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md)?

### <a id="MicroEngine_Shaders_ShaderFloat_Input"></a> Input

What an input connected to the value gets: a link to the node's output, or the constant.

```csharp
public ShaderGraphInput Input { get; }
```

#### Property Value

 [ShaderGraphInput](MicroEngine.Shaders.ShaderGraphInput.md)

### <a id="MicroEngine_Shaders_ShaderFloat_Type"></a> Type

What the value is.

```csharp
public ShaderType Type { get; }
```

#### Property Value

 [ShaderType](MicroEngine.Shaders.ShaderType.md)

### <a id="MicroEngine_Shaders_ShaderFloat_ValueType"></a> ValueType

The type every value of [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md) has.

```csharp
static ShaderType ValueType { get; }
```

#### Property Value

 [ShaderType](MicroEngine.Shaders.ShaderType.md)

### <a id="MicroEngine_Shaders_ShaderFloat_XX"></a> XX

This float in every component of a float2.

```csharp
public ShaderFloat2 XX { get; }
```

#### Property Value

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderFloat_XXX"></a> XXX

This float in every component of a float3.

```csharp
public ShaderFloat3 XXX { get; }
```

#### Property Value

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderFloat_XXXX"></a> XXXX

This float in every component of a float4.

```csharp
public ShaderFloat4 XXXX { get; }
```

#### Property Value

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

## Methods

### <a id="MicroEngine_Shaders_ShaderFloat_EqualTo_MicroEngine_Shaders_ShaderFloat_"></a> EqualTo\(ShaderFloat\)

Whether this equals <code class="paramref">other</code> on the GPU (a node; not C# equality).

```csharp
public ShaderBool EqualTo(ShaderFloat other)
```

#### Parameters

`other` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderBool](MicroEngine.Shaders.ShaderBool.md)

### <a id="MicroEngine_Shaders_ShaderFloat_From_MicroEngine_Shaders_ShaderGraphBuilder_MicroEngine_Shaders_ShaderGraphPort_"></a> From\(ShaderGraphBuilder, ShaderGraphPort\)

The value of output <code class="paramref">port</code> in <code class="paramref">builder</code>'s graph.

```csharp
static ShaderFloat From(ShaderGraphBuilder builder, ShaderGraphPort port)
```

#### Parameters

`builder` [ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md)

`port` [ShaderGraphPort](MicroEngine.Shaders.ShaderGraphPort.md)

#### Returns

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderFloat_NotEqualTo_MicroEngine_Shaders_ShaderFloat_"></a> NotEqualTo\(ShaderFloat\)

Whether this differs from <code class="paramref">other</code> on the GPU.

```csharp
public ShaderBool NotEqualTo(ShaderFloat other)
```

#### Parameters

`other` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderBool](MicroEngine.Shaders.ShaderBool.md)

### <a id="MicroEngine_Shaders_ShaderFloat_Splat_System_Single_"></a> Splat\(float\)

A constant with every component <code class="paramref">value</code>.

```csharp
static ShaderFloat Splat(float value)
```

#### Parameters

`value` [float](https://learn.microsoft.com/dotnet/api/system.single)

#### Returns

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

## Operators

### <a id="MicroEngine_Shaders_ShaderFloat_op_Addition_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_"></a> operator \+\(ShaderFloat, ShaderFloat\)

```csharp
public static ShaderFloat operator +(ShaderFloat a, ShaderFloat b)
```

#### Parameters

`a` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`b` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderFloat_op_Division_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_"></a> operator /\(ShaderFloat, ShaderFloat\)

```csharp
public static ShaderFloat operator /(ShaderFloat a, ShaderFloat b)
```

#### Parameters

`a` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`b` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderFloat_op_GreaterThan_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_"></a> operator \>\(ShaderFloat, ShaderFloat\)

```csharp
public static ShaderBool operator >(ShaderFloat a, ShaderFloat b)
```

#### Parameters

`a` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`b` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderBool](MicroEngine.Shaders.ShaderBool.md)

### <a id="MicroEngine_Shaders_ShaderFloat_op_GreaterThanOrEqual_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_"></a> operator \>=\(ShaderFloat, ShaderFloat\)

```csharp
public static ShaderBool operator >=(ShaderFloat a, ShaderFloat b)
```

#### Parameters

`a` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`b` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderBool](MicroEngine.Shaders.ShaderBool.md)

### <a id="MicroEngine_Shaders_ShaderFloat_op_Implicit_System_Single__MicroEngine_Shaders_ShaderFloat"></a> implicit operator ShaderFloat\(float\)

A constant.

```csharp
public static implicit operator ShaderFloat(float value)
```

#### Parameters

`value` [float](https://learn.microsoft.com/dotnet/api/system.single)

#### Returns

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderFloat_op_LessThan_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_"></a> operator <\(ShaderFloat, ShaderFloat\)

```csharp
public static ShaderBool operator <(ShaderFloat a, ShaderFloat b)
```

#### Parameters

`a` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`b` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderBool](MicroEngine.Shaders.ShaderBool.md)

### <a id="MicroEngine_Shaders_ShaderFloat_op_LessThanOrEqual_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_"></a> operator <=\(ShaderFloat, ShaderFloat\)

```csharp
public static ShaderBool operator <=(ShaderFloat a, ShaderFloat b)
```

#### Parameters

`a` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`b` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderBool](MicroEngine.Shaders.ShaderBool.md)

### <a id="MicroEngine_Shaders_ShaderFloat_op_Modulus_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_"></a> operator %\(ShaderFloat, ShaderFloat\)

```csharp
public static ShaderFloat operator %(ShaderFloat a, ShaderFloat b)
```

#### Parameters

`a` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`b` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderFloat_op_Multiply_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_"></a> operator \*\(ShaderFloat, ShaderFloat\)

```csharp
public static ShaderFloat operator *(ShaderFloat a, ShaderFloat b)
```

#### Parameters

`a` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`b` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderFloat_op_Subtraction_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_"></a> operator \-\(ShaderFloat, ShaderFloat\)

```csharp
public static ShaderFloat operator -(ShaderFloat a, ShaderFloat b)
```

#### Parameters

`a` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`b` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderFloat_op_UnaryNegation_MicroEngine_Shaders_ShaderFloat_"></a> operator \-\(ShaderFloat\)

```csharp
public static ShaderFloat operator -(ShaderFloat a)
```

#### Parameters

`a` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

</div>

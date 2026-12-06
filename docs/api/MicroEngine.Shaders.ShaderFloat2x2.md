# Struct ShaderFloat2x2

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

A 2 x 2 matrix in a graph being built.

```csharp
public readonly struct ShaderFloat2x2 : IShaderValue<ShaderFloat2x2>, IShaderValue
```

#### Implements

[IShaderValue<ShaderFloat2x2\>](MicroEngine.Shaders.IShaderValue\-1.md), 
[IShaderValue](MicroEngine.Shaders.IShaderValue.md)

## Properties

### <a id="MicroEngine_Shaders_ShaderFloat2x2_Builder"></a> Builder

The builder whose graph holds the value's node, or null for a constant.

```csharp
public ShaderGraphBuilder? Builder { get; }
```

#### Property Value

 [ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md)?

### <a id="MicroEngine_Shaders_ShaderFloat2x2_Input"></a> Input

What an input connected to the value gets: a link to the node's output, or the constant.

```csharp
public ShaderGraphInput Input { get; }
```

#### Property Value

 [ShaderGraphInput](MicroEngine.Shaders.ShaderGraphInput.md)

### <a id="MicroEngine_Shaders_ShaderFloat2x2_Type"></a> Type

What the value is.

```csharp
public ShaderType Type { get; }
```

#### Property Value

 [ShaderType](MicroEngine.Shaders.ShaderType.md)

### <a id="MicroEngine_Shaders_ShaderFloat2x2_ValueType"></a> ValueType

The type every value of [ShaderFloat2x2](MicroEngine.Shaders.ShaderFloat2x2.md) has.

```csharp
static ShaderType ValueType { get; }
```

#### Property Value

 [ShaderType](MicroEngine.Shaders.ShaderType.md)

## Methods

### <a id="MicroEngine_Shaders_ShaderFloat2x2_From_MicroEngine_Shaders_ShaderGraphBuilder_MicroEngine_Shaders_ShaderGraphPort_"></a> From\(ShaderGraphBuilder, ShaderGraphPort\)

The value of output <code class="paramref">port</code> in <code class="paramref">builder</code>'s graph.

```csharp
static ShaderFloat2x2 From(ShaderGraphBuilder builder, ShaderGraphPort port)
```

#### Parameters

`builder` [ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md)

`port` [ShaderGraphPort](MicroEngine.Shaders.ShaderGraphPort.md)

#### Returns

 [ShaderFloat2x2](MicroEngine.Shaders.ShaderFloat2x2.md)

## Operators

### <a id="MicroEngine_Shaders_ShaderFloat2x2_op_Multiply_MicroEngine_Shaders_ShaderFloat2x2_MicroEngine_Shaders_ShaderFloat2_"></a> operator \*\(ShaderFloat2x2, ShaderFloat2\)

The matrix times a vector.

```csharp
public static ShaderFloat2 operator *(ShaderFloat2x2 m, ShaderFloat2 v)
```

#### Parameters

`m` [ShaderFloat2x2](MicroEngine.Shaders.ShaderFloat2x2.md)

`v` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

#### Returns

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderFloat2x2_op_Multiply_MicroEngine_Shaders_ShaderFloat2x2_MicroEngine_Shaders_ShaderFloat2x2_"></a> operator \*\(ShaderFloat2x2, ShaderFloat2x2\)

The product of two matrices.

```csharp
public static ShaderFloat2x2 operator *(ShaderFloat2x2 a, ShaderFloat2x2 b)
```

#### Parameters

`a` [ShaderFloat2x2](MicroEngine.Shaders.ShaderFloat2x2.md)

`b` [ShaderFloat2x2](MicroEngine.Shaders.ShaderFloat2x2.md)

#### Returns

 [ShaderFloat2x2](MicroEngine.Shaders.ShaderFloat2x2.md)

</div>

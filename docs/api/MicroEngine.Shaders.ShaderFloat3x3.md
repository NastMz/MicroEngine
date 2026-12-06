# Struct ShaderFloat3x3

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

A 3 x 3 matrix in a graph being built.

```csharp
public readonly struct ShaderFloat3x3 : IShaderValue<ShaderFloat3x3>, IShaderValue
```

#### Implements

[IShaderValue<ShaderFloat3x3\>](MicroEngine.Shaders.IShaderValue\-1.md), 
[IShaderValue](MicroEngine.Shaders.IShaderValue.md)

## Properties

### <a id="MicroEngine_Shaders_ShaderFloat3x3_Builder"></a> Builder

The builder whose graph holds the value's node, or null for a constant.

```csharp
public ShaderGraphBuilder? Builder { get; }
```

#### Property Value

 [ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md)?

### <a id="MicroEngine_Shaders_ShaderFloat3x3_Input"></a> Input

What an input connected to the value gets: a link to the node's output, or the constant.

```csharp
public ShaderGraphInput Input { get; }
```

#### Property Value

 [ShaderGraphInput](MicroEngine.Shaders.ShaderGraphInput.md)

### <a id="MicroEngine_Shaders_ShaderFloat3x3_Type"></a> Type

What the value is.

```csharp
public ShaderType Type { get; }
```

#### Property Value

 [ShaderType](MicroEngine.Shaders.ShaderType.md)

### <a id="MicroEngine_Shaders_ShaderFloat3x3_ValueType"></a> ValueType

The type every value of [ShaderFloat3x3](MicroEngine.Shaders.ShaderFloat3x3.md) has.

```csharp
static ShaderType ValueType { get; }
```

#### Property Value

 [ShaderType](MicroEngine.Shaders.ShaderType.md)

## Methods

### <a id="MicroEngine_Shaders_ShaderFloat3x3_From_MicroEngine_Shaders_ShaderGraphBuilder_MicroEngine_Shaders_ShaderGraphPort_"></a> From\(ShaderGraphBuilder, ShaderGraphPort\)

The value of output <code class="paramref">port</code> in <code class="paramref">builder</code>'s graph.

```csharp
static ShaderFloat3x3 From(ShaderGraphBuilder builder, ShaderGraphPort port)
```

#### Parameters

`builder` [ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md)

`port` [ShaderGraphPort](MicroEngine.Shaders.ShaderGraphPort.md)

#### Returns

 [ShaderFloat3x3](MicroEngine.Shaders.ShaderFloat3x3.md)

## Operators

### <a id="MicroEngine_Shaders_ShaderFloat3x3_op_Multiply_MicroEngine_Shaders_ShaderFloat3x3_MicroEngine_Shaders_ShaderFloat3_"></a> operator \*\(ShaderFloat3x3, ShaderFloat3\)

The matrix times a vector (a colour through a colour matrix).

```csharp
public static ShaderFloat3 operator *(ShaderFloat3x3 m, ShaderFloat3 v)
```

#### Parameters

`m` [ShaderFloat3x3](MicroEngine.Shaders.ShaderFloat3x3.md)

`v` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderFloat3x3_op_Multiply_MicroEngine_Shaders_ShaderFloat3x3_MicroEngine_Shaders_ShaderFloat3x3_"></a> operator \*\(ShaderFloat3x3, ShaderFloat3x3\)

The product of two matrices.

```csharp
public static ShaderFloat3x3 operator *(ShaderFloat3x3 a, ShaderFloat3x3 b)
```

#### Parameters

`a` [ShaderFloat3x3](MicroEngine.Shaders.ShaderFloat3x3.md)

`b` [ShaderFloat3x3](MicroEngine.Shaders.ShaderFloat3x3.md)

#### Returns

 [ShaderFloat3x3](MicroEngine.Shaders.ShaderFloat3x3.md)

</div>

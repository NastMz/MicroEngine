# Struct ShaderFloat4x4

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

A 4 x 4 matrix in a graph being built.

```csharp
public readonly struct ShaderFloat4x4 : IShaderValue<ShaderFloat4x4>, IShaderValue
```

#### Implements

[IShaderValue<ShaderFloat4x4\>](MicroEngine.Shaders.IShaderValue\-1.md), 
[IShaderValue](MicroEngine.Shaders.IShaderValue.md)

## Properties

### <a id="MicroEngine_Shaders_ShaderFloat4x4_Builder"></a> Builder

The builder whose graph holds the value's node, or null for a constant.

```csharp
public ShaderGraphBuilder? Builder { get; }
```

#### Property Value

 [ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md)?

### <a id="MicroEngine_Shaders_ShaderFloat4x4_Input"></a> Input

What an input connected to the value gets: a link to the node's output, or the constant.

```csharp
public ShaderGraphInput Input { get; }
```

#### Property Value

 [ShaderGraphInput](MicroEngine.Shaders.ShaderGraphInput.md)

### <a id="MicroEngine_Shaders_ShaderFloat4x4_Type"></a> Type

What the value is.

```csharp
public ShaderType Type { get; }
```

#### Property Value

 [ShaderType](MicroEngine.Shaders.ShaderType.md)

### <a id="MicroEngine_Shaders_ShaderFloat4x4_ValueType"></a> ValueType

The type every value of [ShaderFloat4x4](MicroEngine.Shaders.ShaderFloat4x4.md) has.

```csharp
static ShaderType ValueType { get; }
```

#### Property Value

 [ShaderType](MicroEngine.Shaders.ShaderType.md)

## Methods

### <a id="MicroEngine_Shaders_ShaderFloat4x4_From_MicroEngine_Shaders_ShaderGraphBuilder_MicroEngine_Shaders_ShaderGraphPort_"></a> From\(ShaderGraphBuilder, ShaderGraphPort\)

The value of output <code class="paramref">port</code> in <code class="paramref">builder</code>'s graph.

```csharp
static ShaderFloat4x4 From(ShaderGraphBuilder builder, ShaderGraphPort port)
```

#### Parameters

`builder` [ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md)

`port` [ShaderGraphPort](MicroEngine.Shaders.ShaderGraphPort.md)

#### Returns

 [ShaderFloat4x4](MicroEngine.Shaders.ShaderFloat4x4.md)

## Operators

### <a id="MicroEngine_Shaders_ShaderFloat4x4_op_Multiply_MicroEngine_Shaders_ShaderFloat4x4_MicroEngine_Shaders_ShaderFloat4_"></a> operator \*\(ShaderFloat4x4, ShaderFloat4\)

The matrix times a vector (a colour matrix on rgba).

```csharp
public static ShaderFloat4 operator *(ShaderFloat4x4 m, ShaderFloat4 v)
```

#### Parameters

`m` [ShaderFloat4x4](MicroEngine.Shaders.ShaderFloat4x4.md)

`v` [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

### <a id="MicroEngine_Shaders_ShaderFloat4x4_op_Multiply_MicroEngine_Shaders_ShaderFloat4x4_MicroEngine_Shaders_ShaderFloat4x4_"></a> operator \*\(ShaderFloat4x4, ShaderFloat4x4\)

The product of two matrices.

```csharp
public static ShaderFloat4x4 operator *(ShaderFloat4x4 a, ShaderFloat4x4 b)
```

#### Parameters

`a` [ShaderFloat4x4](MicroEngine.Shaders.ShaderFloat4x4.md)

`b` [ShaderFloat4x4](MicroEngine.Shaders.ShaderFloat4x4.md)

#### Returns

 [ShaderFloat4x4](MicroEngine.Shaders.ShaderFloat4x4.md)

</div>

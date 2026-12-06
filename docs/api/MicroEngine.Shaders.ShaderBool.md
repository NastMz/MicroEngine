# Struct ShaderBool

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

True or false in a graph being built: what comparisons give and [Select``1](MicroEngine.Shaders.ShaderMath.md#MicroEngine_Shaders_ShaderMath_Select__1_MicroEngine_Shaders_ShaderBool___0___0_) takes.

```csharp
public readonly struct ShaderBool : IShaderValue<ShaderBool>, IShaderValue
```

#### Implements

[IShaderValue<ShaderBool\>](MicroEngine.Shaders.IShaderValue\-1.md), 
[IShaderValue](MicroEngine.Shaders.IShaderValue.md)

## Properties

### <a id="MicroEngine_Shaders_ShaderBool_Builder"></a> Builder

The builder whose graph holds the value's node, or null for a constant.

```csharp
public ShaderGraphBuilder? Builder { get; }
```

#### Property Value

 [ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md)?

### <a id="MicroEngine_Shaders_ShaderBool_Input"></a> Input

What an input connected to the value gets: a link to the node's output, or the constant.

```csharp
public ShaderGraphInput Input { get; }
```

#### Property Value

 [ShaderGraphInput](MicroEngine.Shaders.ShaderGraphInput.md)

### <a id="MicroEngine_Shaders_ShaderBool_Type"></a> Type

What the value is.

```csharp
public ShaderType Type { get; }
```

#### Property Value

 [ShaderType](MicroEngine.Shaders.ShaderType.md)

### <a id="MicroEngine_Shaders_ShaderBool_ValueType"></a> ValueType

The type every value of [ShaderBool](MicroEngine.Shaders.ShaderBool.md) has.

```csharp
static ShaderType ValueType { get; }
```

#### Property Value

 [ShaderType](MicroEngine.Shaders.ShaderType.md)

## Methods

### <a id="MicroEngine_Shaders_ShaderBool_From_MicroEngine_Shaders_ShaderGraphBuilder_MicroEngine_Shaders_ShaderGraphPort_"></a> From\(ShaderGraphBuilder, ShaderGraphPort\)

The value of output <code class="paramref">port</code> in <code class="paramref">builder</code>'s graph.

```csharp
static ShaderBool From(ShaderGraphBuilder builder, ShaderGraphPort port)
```

#### Parameters

`builder` [ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md)

`port` [ShaderGraphPort](MicroEngine.Shaders.ShaderGraphPort.md)

#### Returns

 [ShaderBool](MicroEngine.Shaders.ShaderBool.md)

### <a id="MicroEngine_Shaders_ShaderBool_ToFloat"></a> ToFloat\(\)

1 when true, 0 when false.

```csharp
public ShaderFloat ToFloat()
```

#### Returns

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

## Operators

### <a id="MicroEngine_Shaders_ShaderBool_op_BitwiseAnd_MicroEngine_Shaders_ShaderBool_MicroEngine_Shaders_ShaderBool_"></a> operator &\(ShaderBool, ShaderBool\)

```csharp
public static ShaderBool operator &(ShaderBool a, ShaderBool b)
```

#### Parameters

`a` [ShaderBool](MicroEngine.Shaders.ShaderBool.md)

`b` [ShaderBool](MicroEngine.Shaders.ShaderBool.md)

#### Returns

 [ShaderBool](MicroEngine.Shaders.ShaderBool.md)

### <a id="MicroEngine_Shaders_ShaderBool_op_BitwiseOr_MicroEngine_Shaders_ShaderBool_MicroEngine_Shaders_ShaderBool_"></a> operator |\(ShaderBool, ShaderBool\)

```csharp
public static ShaderBool operator |(ShaderBool a, ShaderBool b)
```

#### Parameters

`a` [ShaderBool](MicroEngine.Shaders.ShaderBool.md)

`b` [ShaderBool](MicroEngine.Shaders.ShaderBool.md)

#### Returns

 [ShaderBool](MicroEngine.Shaders.ShaderBool.md)

### <a id="MicroEngine_Shaders_ShaderBool_op_Implicit_System_Boolean__MicroEngine_Shaders_ShaderBool"></a> implicit operator ShaderBool\(bool\)

A constant.

```csharp
public static implicit operator ShaderBool(bool value)
```

#### Parameters

`value` [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

#### Returns

 [ShaderBool](MicroEngine.Shaders.ShaderBool.md)

### <a id="MicroEngine_Shaders_ShaderBool_op_LogicalNot_MicroEngine_Shaders_ShaderBool_"></a> operator \!\(ShaderBool\)

```csharp
public static ShaderBool operator !(ShaderBool a)
```

#### Parameters

`a` [ShaderBool](MicroEngine.Shaders.ShaderBool.md)

#### Returns

 [ShaderBool](MicroEngine.Shaders.ShaderBool.md)

</div>

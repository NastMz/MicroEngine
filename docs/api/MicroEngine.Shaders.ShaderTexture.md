# Struct ShaderTexture

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Shader graphs](../guide/shader-graphs.md)  

A texture (with its sampler) in a graph being built: the draw's ([MainTexture](MicroEngine.Shaders.ShaderGraphBuilder.md#MicroEngine_Shaders_ShaderGraphBuilder_MainTexture)) or a parameter.

```csharp
public readonly struct ShaderTexture : IShaderValue<ShaderTexture>, IShaderValue
```

#### Implements

[IShaderValue<ShaderTexture\>](MicroEngine.Shaders.IShaderValue\-1.md), 
[IShaderValue](MicroEngine.Shaders.IShaderValue.md)

## Properties

### <a id="MicroEngine_Shaders_ShaderTexture_Builder"></a> Builder

The builder whose graph holds the value's node, or null for a constant.

```csharp
public ShaderGraphBuilder? Builder { get; }
```

#### Property Value

 [ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md)?

### <a id="MicroEngine_Shaders_ShaderTexture_Input"></a> Input

What an input connected to the value gets: a link to the node's output, or the constant.

```csharp
public ShaderGraphInput Input { get; }
```

#### Property Value

 [ShaderGraphInput](MicroEngine.Shaders.ShaderGraphInput.md)

### <a id="MicroEngine_Shaders_ShaderTexture_Port"></a> Port

The node output it is.

```csharp
public ShaderGraphPort Port { get; }
```

#### Property Value

 [ShaderGraphPort](MicroEngine.Shaders.ShaderGraphPort.md)

### <a id="MicroEngine_Shaders_ShaderTexture_Type"></a> Type

What the value is.

```csharp
public ShaderType Type { get; }
```

#### Property Value

 [ShaderType](MicroEngine.Shaders.ShaderType.md)

### <a id="MicroEngine_Shaders_ShaderTexture_ValueType"></a> ValueType

The type every value of [ShaderTexture](MicroEngine.Shaders.ShaderTexture.md) has.

```csharp
static ShaderType ValueType { get; }
```

#### Property Value

 [ShaderType](MicroEngine.Shaders.ShaderType.md)

## Methods

### <a id="MicroEngine_Shaders_ShaderTexture_From_MicroEngine_Shaders_ShaderGraphBuilder_MicroEngine_Shaders_ShaderGraphPort_"></a> From\(ShaderGraphBuilder, ShaderGraphPort\)

The value of output <code class="paramref">port</code> in <code class="paramref">builder</code>'s graph.

```csharp
static ShaderTexture From(ShaderGraphBuilder builder, ShaderGraphPort port)
```

#### Parameters

`builder` [ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md)

`port` [ShaderGraphPort](MicroEngine.Shaders.ShaderGraphPort.md)

#### Returns

 [ShaderTexture](MicroEngine.Shaders.ShaderTexture.md)

### <a id="MicroEngine_Shaders_ShaderTexture_Load_MicroEngine_Shaders_ShaderFloat2_"></a> Load\(ShaderFloat2\)

The texel at <code class="paramref">pixel</code> (whole pixels from the top-left), unfiltered. Not in web browsers ([Browser](MicroEngine.Shaders.ShaderTargets.md)).

```csharp
public ShaderFloat4 Load(ShaderFloat2 pixel)
```

#### Parameters

`pixel` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

### <a id="MicroEngine_Shaders_ShaderTexture_Load_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat_"></a> Load\(ShaderFloat2, ShaderFloat\)

The texel at <code class="paramref">pixel</code> of mip level <code class="paramref">lod</code>, unfiltered. Not in web browsers ([Browser](MicroEngine.Shaders.ShaderTargets.md)).

```csharp
public ShaderFloat4 Load(ShaderFloat2 pixel, ShaderFloat lod)
```

#### Parameters

`pixel` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`lod` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

### <a id="MicroEngine_Shaders_ShaderTexture_Sample_MicroEngine_Shaders_ShaderFloat2_"></a> Sample\(ShaderFloat2\)

The colour at <code class="paramref">uv</code> (premultiplied, for the engine's textures), its mip level chosen from neighbouring pixels.

```csharp
public ShaderFloat4 Sample(ShaderFloat2 uv)
```

#### Parameters

`uv` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

### <a id="MicroEngine_Shaders_ShaderTexture_SampleBias_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat_"></a> SampleBias\(ShaderFloat2, ShaderFloat\)

The colour at <code class="paramref">uv</code>, its chosen mip level moved by <code class="paramref">bias</code>.

```csharp
public ShaderFloat4 SampleBias(ShaderFloat2 uv, ShaderFloat bias)
```

#### Parameters

`uv` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`bias` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

### <a id="MicroEngine_Shaders_ShaderTexture_SampleGradient_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat2_"></a> SampleGradient\(ShaderFloat2, ShaderFloat2, ShaderFloat2\)

The colour at <code class="paramref">uv</code>, the mip level chosen from the given derivatives of uv.

```csharp
public ShaderFloat4 SampleGradient(ShaderFloat2 uv, ShaderFloat2 ddx, ShaderFloat2 ddy)
```

#### Parameters

`uv` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`ddx` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`ddy` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

### <a id="MicroEngine_Shaders_ShaderTexture_SampleLevel_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat_"></a> SampleLevel\(ShaderFloat2, ShaderFloat\)

The colour at <code class="paramref">uv</code> from mip level <code class="paramref">lod</code>.

```csharp
public ShaderFloat4 SampleLevel(ShaderFloat2 uv, ShaderFloat lod)
```

#### Parameters

`uv` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`lod` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

### <a id="MicroEngine_Shaders_ShaderTexture_Size"></a> Size\(\)

The width and height in pixels. Not in web browsers ([Browser](MicroEngine.Shaders.ShaderTargets.md)).

```csharp
public ShaderFloat2 Size()
```

#### Returns

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderTexture_Size_MicroEngine_Shaders_ShaderFloat_"></a> Size\(ShaderFloat\)

The width and height in pixels of mip level <code class="paramref">lod</code>. Not in web browsers ([Browser](MicroEngine.Shaders.ShaderTargets.md)).

```csharp
public ShaderFloat2 Size(ShaderFloat lod)
```

#### Parameters

`lod` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

</div>

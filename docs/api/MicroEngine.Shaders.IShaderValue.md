# Interface IShaderValue

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

A value in a graph a [ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md) is building: a node's output, or a constant that becomes an
input's value. Operators and [ShaderMath](MicroEngine.Shaders.ShaderMath.md) add nodes; nothing runs in C#.

```csharp
public interface IShaderValue
```

## Properties

### <a id="MicroEngine_Shaders_IShaderValue_Builder"></a> Builder

The builder whose graph holds the value's node, or null for a constant.

```csharp
ShaderGraphBuilder? Builder { get; }
```

#### Property Value

 [ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md)?

### <a id="MicroEngine_Shaders_IShaderValue_Input"></a> Input

What an input connected to the value gets: a link to the node's output, or the constant.

```csharp
ShaderGraphInput Input { get; }
```

#### Property Value

 [ShaderGraphInput](MicroEngine.Shaders.ShaderGraphInput.md)

### <a id="MicroEngine_Shaders_IShaderValue_Type"></a> Type

What the value is.

```csharp
ShaderType Type { get; }
```

#### Property Value

 [ShaderType](MicroEngine.Shaders.ShaderType.md)

</div>

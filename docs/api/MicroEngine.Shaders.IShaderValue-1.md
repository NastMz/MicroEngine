# Interface IShaderValue<TSelf\>

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

A value type of the builder, with its [ShaderType](MicroEngine.Shaders.ShaderType.md) and how a node output becomes one.

```csharp
public interface IShaderValue<TSelf> : IShaderValue where TSelf : struct, IShaderValue<TSelf>
```

#### Type Parameters

`TSelf` 

#### Implements

[IShaderValue](MicroEngine.Shaders.IShaderValue.md)

## Properties

### <a id="MicroEngine_Shaders_IShaderValue_1_ValueType"></a> ValueType

The type every value of <code class="typeparamref">TSelf</code> has.

```csharp
public static abstract ShaderType ValueType { get; }
```

#### Property Value

 [ShaderType](MicroEngine.Shaders.ShaderType.md)

## Methods

### <a id="MicroEngine_Shaders_IShaderValue_1_From_MicroEngine_Shaders_ShaderGraphBuilder_MicroEngine_Shaders_ShaderGraphPort_"></a> From\(ShaderGraphBuilder, ShaderGraphPort\)

The value of output <code class="paramref">port</code> in <code class="paramref">builder</code>'s graph.

```csharp
public static abstract TSelf From(ShaderGraphBuilder builder, ShaderGraphPort port)
```

#### Parameters

`builder` [ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md)

`port` [ShaderGraphPort](MicroEngine.Shaders.ShaderGraphPort.md)

#### Returns

 TSelf

</div>

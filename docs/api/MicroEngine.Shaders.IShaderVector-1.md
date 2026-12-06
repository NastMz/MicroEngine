# Interface IShaderVector<TSelf\>

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

A float or float vector: what arithmetic and most of [ShaderMath](MicroEngine.Shaders.ShaderMath.md) take.

```csharp
public interface IShaderVector<TSelf> : IShaderValue<TSelf>, IShaderValue where TSelf : struct, IShaderVector<TSelf>
```

#### Type Parameters

`TSelf` 

#### Implements

[IShaderValue<TSelf\>](MicroEngine.Shaders.IShaderValue\-1.md), 
[IShaderValue](MicroEngine.Shaders.IShaderValue.md)

## Methods

### <a id="MicroEngine_Shaders_IShaderVector_1_Splat_System_Single_"></a> Splat\(float\)

A constant with every component <code class="paramref">value</code>.

```csharp
public static abstract TSelf Splat(float value)
```

#### Parameters

`value` [float](https://learn.microsoft.com/dotnet/api/system.single)

#### Returns

 TSelf

</div>

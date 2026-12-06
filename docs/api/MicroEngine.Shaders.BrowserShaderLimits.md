# Class BrowserShaderLimits

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Shader graphs](../guide/shader-graphs.md)  

What WebGL 2 guarantees a shader, which web browsers ([Browser](MicroEngine.Shaders.ShaderTargets.md)) are held to: every other
target accepts more. The shader tool checks graphs and hand-written HLSL against them when browsers are a target.

```csharp
public static class BrowserShaderLimits
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[BrowserShaderLimits](MicroEngine.Shaders.BrowserShaderLimits.md)

## Fields

### <a id="MicroEngine_Shaders_BrowserShaderLimits_FragmentVectors"></a> FragmentVectors

The most 16-byte vectors a fragment shader's parameters take (MAX_FRAGMENT_UNIFORM_VECTORS).

```csharp
public const int FragmentVectors = 224
```

#### Field Value

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_Shaders_BrowserShaderLimits_Textures"></a> Textures

The most textures a shader samples, a material's draw texture included (MAX_TEXTURE_IMAGE_UNITS).

```csharp
public const int Textures = 16
```

#### Field Value

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_Shaders_BrowserShaderLimits_VertexVectors"></a> VertexVectors

The most 16-byte vectors a vertex shader's parameters take (MAX_VERTEX_UNIFORM_VECTORS).

```csharp
public const int VertexVectors = 256
```

#### Field Value

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

</div>

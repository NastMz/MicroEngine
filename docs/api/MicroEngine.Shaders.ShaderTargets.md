# Enum ShaderTargets

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Shader graphs](../guide/shader-graphs.md)  

The platforms a game's shaders are compiled for. A limit of one platform's graphics API is checked only when that
platform is a target ([Validate](MicroEngine.Shaders.ShaderGraph.md#MicroEngine_Shaders_ShaderGraph_Validate)), and the shader tool writes only the code
formats the targets run (<code>microengine shaders --targets</code>, <code>MicroEngineShaderTargets</code> in the project).

```csharp
[Flags]
public enum ShaderTargets
```

## Fields

`All = 63` 

Every platform.



`Android = 8` 

Android (Vulkan).



`Browser = 32` 

Web browsers (WebGL 2), whose limits are the strictest: at most 16 textures per material and 224 parameter vectors.



`IOS = 16` 

iPhone and iPad (Metal).



`Linux = 2` 

Linux (Vulkan).



`MacOS = 4` 

macOS (Metal).



`None = 0` 

No platform: only what every platform needs is checked.



`Windows = 1` 

Windows (Direct3D 12 or Vulkan).

</div>

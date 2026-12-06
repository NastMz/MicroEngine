# Class ShaderGraphHlsl

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

Turns a graph into the HLSL source of a 2D material's fragment shader, which <code>microengine shaders</code> compiles
like any hand-written <code>*.frag.hlsl</code> (into DXIL, SPIR-V, MSL and GLSL ES, with the parameters' names reflected).
The generator, not the graph, decides the binding registers (SDL_GPU's fragment spaces: textures and samplers in
space2, the parameters' block in space3), the draw's texture in slot 0 and texture parameters from slot 1, as
<code>Material2D</code> expects. The same graph always gives the same text, so the text (with [Version](MicroEngine.Shaders.ShaderGraphHlsl.md#MicroEngine_Shaders_ShaderGraphHlsl_Version)) is
the compilation's cache key.

```csharp
public static class ShaderGraphHlsl
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[ShaderGraphHlsl](MicroEngine.Shaders.ShaderGraphHlsl.md)

## Fields

### <a id="MicroEngine_Shaders_ShaderGraphHlsl_Version"></a> Version

The generator's version: it changes when the same graph would give different HLSL, so compiled files are made again.

```csharp
public const int Version = 1
```

#### Field Value

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

## Methods

### <a id="MicroEngine_Shaders_ShaderGraphHlsl_FileName_MicroEngine_Shaders_ShaderGraph_"></a> FileName\(ShaderGraph\)

The name of the generated source: <code>Name.frag.hlsl</code>.

```csharp
public static string FileName(ShaderGraph graph)
```

#### Parameters

`graph` [ShaderGraph](MicroEngine.Shaders.ShaderGraph.md)

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraphHlsl_Generate_MicroEngine_Shaders_ShaderGraph_"></a> Generate\(ShaderGraph\)

The HLSL of <code class="paramref">graph</code>.

```csharp
public static string Generate(ShaderGraph graph)
```

#### Parameters

`graph` [ShaderGraph](MicroEngine.Shaders.ShaderGraph.md)

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Exceptions

 [ShaderGraphException](MicroEngine.Shaders.ShaderGraphException.md)

The graph has errors ([Validate](MicroEngine.Shaders.ShaderGraph.md#MicroEngine_Shaders_ShaderGraph_Validate) lists them).

</div>

# Enum ShaderGraphStage

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

The stage of the pipeline a graph is a program of.

```csharp
public enum ShaderGraphStage
```

## Fields

`Fragment = 0` 

The colour of each pixel a draw covers: a 2D material (the engine supplies the vertex stage).



`Vertex = 1` 

Where each vertex goes. Part of the model so a file and an editor can name it, refused by validation today:
2D materials take the engine's vertex stage, and the 3D path has no material yet (ADR 0088).

</div>

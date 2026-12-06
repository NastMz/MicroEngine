# Enum ShaderGraphSeverity

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Shader graphs](../guide/shader-graphs.md)  

How serious a [ShaderGraphDiagnostic](MicroEngine.Shaders.ShaderGraphDiagnostic.md) is.

```csharp
public enum ShaderGraphSeverity
```

## Fields

`Error = 1` 

The graph cannot generate a shader until it is fixed.



`Warning = 0` 

Something to look at; the graph still generates a shader (a node nothing uses, for instance).

</div>

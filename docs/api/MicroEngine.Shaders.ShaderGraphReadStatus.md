# Enum ShaderGraphReadStatus

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

What [Read](MicroEngine.Shaders.ShaderGraphFormat.md#MicroEngine_Shaders_ShaderGraphFormat_Read_System_String_) found.

```csharp
public enum ShaderGraphReadStatus
```

## Fields

`Corrupt = 2` 

Not a shader graph: not JSON, or a field that is missing, unknown or of the wrong kind.



`Loaded = 0` 

Read.



`UnsupportedFormat = 1` 

Written in a later format of the engine: not read (update the SDK).

</div>

# Class ShaderGraphFormat

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

The shader graph file (<code>*.shadergraph.json</code>): what a node editor, a build or a review tool reads and writes,
without the game's code or a C# runtime (it is plain JSON). Writing is deterministic: the same graph gives the same
bytes (fields in a fixed order, maps sorted by key, floats in their shortest exact form, '\n' line endings), so
files diff cleanly and a hash of the file is a cache key. A file looks like this:

```csharp
{
  "format": 1,
  "name": "tint",
  "stage": "fragment",
  "parameters": [
    { "name": "Tint", "type": "float4", "default": [1, 1, 1, 1], "color": true }
  ],
  "nodes": [
    { "id": "main", "type": "input.main-texture" },
    { "id": "uv", "type": "input.uv" },
    { "id": "sprite", "type": "texture.sample", "inputs": { "texture": { "node": "main" }, "uv": { "node": "uv" } } },
    { "id": "tint", "type": "parameter", "properties": { "name": "Tint" } },
    { "id": "tinted", "type": "math.multiply", "inputs": { "a": { "node": "sprite", "output": "rgba" }, "b": { "node": "tint" } },
      "position": [320, 80] }
  ],
  "outputs": { "color": { "node": "tinted" } }
}
```

An input is a link (<code>{ "node": id, "output": name }</code>, the output omitted when it is <code>out</code>) or a value
(a number, or an array of one number per component). <code>"format"</code> is the engine's ([CurrentFormat](MicroEngine.Shaders.ShaderGraphFormat.md#MicroEngine_Shaders_ShaderGraphFormat_CurrentFormat)):
a later engine reads earlier formats; this one refuses later ones. Tools keep their own data in <code>"metadata"</code>
(of the graph) and in a node's <code>"position"</code> and <code>"comment"</code>; the engine never reads them. Comments and
trailing commas are accepted when reading.

```csharp
public static class ShaderGraphFormat
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[ShaderGraphFormat](MicroEngine.Shaders.ShaderGraphFormat.md)

## Fields

### <a id="MicroEngine_Shaders_ShaderGraphFormat_CurrentFormat"></a> CurrentFormat

The engine's format number this version writes and reads.

```csharp
public const int CurrentFormat = 1
```

#### Field Value

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_Shaders_ShaderGraphFormat_FileExtension"></a> FileExtension

The file name ending.

```csharp
public const string FileExtension = ".shadergraph.json"
```

#### Field Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

## Methods

### <a id="MicroEngine_Shaders_ShaderGraphFormat_Read_System_String_"></a> Read\(string\)

Reads a graph from a file's text.

```csharp
public static ShaderGraphReadResult Read(string json)
```

#### Parameters

`json` [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Returns

 [ShaderGraphReadResult](MicroEngine.Shaders.ShaderGraphReadResult.md)

### <a id="MicroEngine_Shaders_ShaderGraphFormat_Write_MicroEngine_Shaders_ShaderGraph_"></a> Write\(ShaderGraph\)

The file's text for <code class="paramref">graph</code> (UTF-8 when saved, without a byte order mark).

```csharp
public static string Write(ShaderGraph graph)
```

#### Parameters

`graph` [ShaderGraph](MicroEngine.Shaders.ShaderGraph.md)

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)

</div>

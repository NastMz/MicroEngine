# Class ShaderGraphNode

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

One node of a graph: a stable id, a node type from [ShaderNodes](MicroEngine.Shaders.ShaderNodes.md), what feeds its inputs (links to
other nodes' outputs, or values), its properties (a swizzle's mask, a parameter's name, a blend mode) and where an
editor shows it. The fluent methods return the node, so one statement configures it.

```csharp
public sealed class ShaderGraphNode
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[ShaderGraphNode](MicroEngine.Shaders.ShaderGraphNode.md)

## Constructors

### <a id="MicroEngine_Shaders_ShaderGraphNode__ctor_System_String_System_String_"></a> ShaderGraphNode\(string, string\)

A node with <code class="paramref">id</code> of node type <code class="paramref">type</code>, with nothing connected.

```csharp
public ShaderGraphNode(string id, string type)
```

#### Parameters

`id` [string](https://learn.microsoft.com/dotnet/api/system.string)

`type` [string](https://learn.microsoft.com/dotnet/api/system.string)

## Properties

### <a id="MicroEngine_Shaders_ShaderGraphNode_Comment"></a> Comment

A note for people; null for none.

```csharp
public string? Comment { get; set; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)?

### <a id="MicroEngine_Shaders_ShaderGraphNode_Id"></a> Id

The stable id: unique in its graph (or function), kept by files, what links name.

```csharp
public string Id { get; set; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraphNode_Inputs"></a> Inputs

What feeds each input, by port name; an input not listed takes its port's default.

```csharp
public SortedDictionary<string, ShaderGraphInput> Inputs { get; }
```

#### Property Value

 [SortedDictionary](https://learn.microsoft.com/dotnet/api/system.collections.generic.sorteddictionary\-2)<[string](https://learn.microsoft.com/dotnet/api/system.string), [ShaderGraphInput](MicroEngine.Shaders.ShaderGraphInput.md)\>

### <a id="MicroEngine_Shaders_ShaderGraphNode_Position"></a> Position

Where an editor draws the node, in its canvas units; null when no tool placed it.

```csharp
public Vector2? Position { get; set; }
```

#### Property Value

 [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)?

### <a id="MicroEngine_Shaders_ShaderGraphNode_Properties"></a> Properties

The node's settings, by name ([Properties](MicroEngine.Shaders.ShaderNodeType.md#MicroEngine_Shaders_ShaderNodeType_Properties)); one not listed takes its default.

```csharp
public SortedDictionary<string, string> Properties { get; }
```

#### Property Value

 [SortedDictionary](https://learn.microsoft.com/dotnet/api/system.collections.generic.sorteddictionary\-2)<[string](https://learn.microsoft.com/dotnet/api/system.string), [string](https://learn.microsoft.com/dotnet/api/system.string)\>

### <a id="MicroEngine_Shaders_ShaderGraphNode_Type"></a> Type

The node type's id ([Id](MicroEngine.Shaders.ShaderNodeType.md#MicroEngine_Shaders_ShaderNodeType_Id)), such as <code>math.add</code>.

```csharp
public string Type { get; set; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

## Methods

### <a id="MicroEngine_Shaders_ShaderGraphNode_Link_System_String_System_String_System_String_"></a> Link\(string, string, string\)

Connects input <code class="paramref">input</code> to output <code class="paramref">port</code> of node <code class="paramref">node</code>.

```csharp
public ShaderGraphNode Link(string input, string node, string port = "out")
```

#### Parameters

`input` [string](https://learn.microsoft.com/dotnet/api/system.string)

`node` [string](https://learn.microsoft.com/dotnet/api/system.string)

`port` [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Returns

 [ShaderGraphNode](MicroEngine.Shaders.ShaderGraphNode.md)

### <a id="MicroEngine_Shaders_ShaderGraphNode_Set_System_String_System_String_"></a> Set\(string, string\)

Sets property <code class="paramref">property</code>.

```csharp
public ShaderGraphNode Set(string property, string value)
```

#### Parameters

`property` [string](https://learn.microsoft.com/dotnet/api/system.string)

`value` [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Returns

 [ShaderGraphNode](MicroEngine.Shaders.ShaderGraphNode.md)

### <a id="MicroEngine_Shaders_ShaderGraphNode_ToString"></a> ToString\(\)

```csharp
public override string ToString()
```

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraphNode_Value_System_String_System_Single___"></a> Value\(string, params float\[\]\)

Gives input <code class="paramref">input</code> a value: one number for a float (or every component of a vector), or one per component.

```csharp
public ShaderGraphNode Value(string input, params float[] values)
```

#### Parameters

`input` [string](https://learn.microsoft.com/dotnet/api/system.string)

`values` [float](https://learn.microsoft.com/dotnet/api/system.single)\[\]

#### Returns

 [ShaderGraphNode](MicroEngine.Shaders.ShaderGraphNode.md)

</div>

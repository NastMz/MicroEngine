# Class ShaderNodeType

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Shader graphs](../guide/shader-graphs.md)  

A kind of node: its id, category, ports and properties, as an editor's palette lists it ([ShaderNodes](MicroEngine.Shaders.ShaderNodes.md)).
A few node types have ports that depend on the node (<code>parameter</code> has the parameter's type, <code>function.call</code>
the function's ports, <code>vector.swizzle</code> as many components as its mask): their [Inputs](MicroEngine.Shaders.ShaderNodeType.md#MicroEngine_Shaders_ShaderNodeType_Inputs) and
[Outputs](MicroEngine.Shaders.ShaderNodeType.md#MicroEngine_Shaders_ShaderNodeType_Outputs) show the general shape, and [PortsOf](MicroEngine.Shaders.ShaderNodes.md#MicroEngine_Shaders_ShaderNodes_PortsOf_MicroEngine_Shaders_ShaderGraphNode_MicroEngine_Shaders_ShaderGraph_MicroEngine_Shaders_ShaderGraphFunction_) gives a node's actual ports.

```csharp
public sealed class ShaderNodeType
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[ShaderNodeType](MicroEngine.Shaders.ShaderNodeType.md)

## Properties

### <a id="MicroEngine_Shaders_ShaderNodeType_AllowedInFunctions"></a> AllowedInFunctions

Whether it may be used inside a [ShaderGraphFunction](MicroEngine.Shaders.ShaderGraphFunction.md) (built-in inputs and parameters may not).

```csharp
public bool AllowedInFunctions { get; }
```

#### Property Value

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Shaders_ShaderNodeType_Category"></a> Category

The part of [Id](MicroEngine.Shaders.ShaderNodeType.md#MicroEngine_Shaders_ShaderNodeType_Id) before the dot: <code>input</code>, <code>math</code>, <code>vector</code>, <code>texture</code>...

```csharp
public string Category { get; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderNodeType_Description"></a> Description

What it computes, in a sentence.

```csharp
public string Description { get; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderNodeType_FragmentOnly"></a> FragmentOnly

Whether it runs in fragment graphs only (derivatives, and sampling with automatic mip selection, need neighbouring pixels).

```csharp
public bool FragmentOnly { get; }
```

#### Property Value

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Shaders_ShaderNodeType_Id"></a> Id

The stable id graphs and files use: <code>category.name</code> (<code>math.add</code>, <code>uv.twirl</code>).

```csharp
public string Id { get; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderNodeType_Inputs"></a> Inputs

Its inputs, in order.

```csharp
public IReadOnlyList<ShaderNodePort> Inputs { get; }
```

#### Property Value

 [IReadOnlyList](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist\-1)<[ShaderNodePort](MicroEngine.Shaders.ShaderNodePort.md)\>

### <a id="MicroEngine_Shaders_ShaderNodeType_Outputs"></a> Outputs

Its outputs, in order; a node with one output calls it <code>out</code>.

```csharp
public IReadOnlyList<ShaderNodePort> Outputs { get; }
```

#### Property Value

 [IReadOnlyList](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist\-1)<[ShaderNodePort](MicroEngine.Shaders.ShaderNodePort.md)\>

### <a id="MicroEngine_Shaders_ShaderNodeType_Properties"></a> Properties

Its settings.

```csharp
public IReadOnlyList<ShaderNodeProperty> Properties { get; }
```

#### Property Value

 [IReadOnlyList](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist\-1)<[ShaderNodeProperty](MicroEngine.Shaders.ShaderNodeProperty.md)\>

### <a id="MicroEngine_Shaders_ShaderNodeType_Title"></a> Title

A short name for an editor's palette ("Add", "Twirl").

```csharp
public string Title { get; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderNodeType_UnsupportedTargets"></a> UnsupportedTargets

The platforms whose graphics API cannot run it (WebGL 2 for coarse and fine derivatives, reading a texture by
pixel and asking its size): a graph that uses it is refused for those targets only ([UnsupportedTarget](MicroEngine.Shaders.ShaderGraphCodes.md#MicroEngine_Shaders_ShaderGraphCodes_UnsupportedTarget)).

```csharp
public ShaderTargets UnsupportedTargets { get; }
```

#### Property Value

 [ShaderTargets](MicroEngine.Shaders.ShaderTargets.md)

## Methods

### <a id="MicroEngine_Shaders_ShaderNodeType_ToString"></a> ToString\(\)

```csharp
public override string ToString()
```

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)

</div>

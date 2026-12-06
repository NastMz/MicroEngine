# Class ShaderNodes

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

The node catalog: every node type a graph may use, by category. It is the industry baseline of Unity's Shader
Graph, Unreal's Material Editor and Godot's VisualShader for 2D materials (the coverage matrix is in
<code>docs/evaluations/shader-graph-1.md</code>): built-in inputs, constants and parameters, arithmetic and functions on
floats and vectors, vector construction and swizzles, comparisons and branches, UV transforms, texture sampling,
derivatives, colour conversions, adjustments and blend modes, gradients, noise and procedural shapes, matrices, and
functions (subgraphs). An editor lists [All](MicroEngine.Shaders.ShaderNodes.md#MicroEngine_Shaders_ShaderNodes_All); a graph names a type by its [Id](MicroEngine.Shaders.ShaderNodeType.md#MicroEngine_Shaders_ShaderNodeType_Id).

```csharp
public static class ShaderNodes
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[ShaderNodes](MicroEngine.Shaders.ShaderNodes.md)

## Properties

### <a id="MicroEngine_Shaders_ShaderNodes_All"></a> All

Every node type, grouped by category.

```csharp
public static IReadOnlyList<ShaderNodeType> All { get; }
```

#### Property Value

 [IReadOnlyList](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist\-1)<[ShaderNodeType](MicroEngine.Shaders.ShaderNodeType.md)\>

## Methods

### <a id="MicroEngine_Shaders_ShaderNodes_Find_System_String_"></a> Find\(string\)

The node type with <code class="paramref">id</code>, or null.

```csharp
public static ShaderNodeType? Find(string id)
```

#### Parameters

`id` [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Returns

 [ShaderNodeType](MicroEngine.Shaders.ShaderNodeType.md)?

### <a id="MicroEngine_Shaders_ShaderNodes_PortsOf_MicroEngine_Shaders_ShaderGraphNode_MicroEngine_Shaders_ShaderGraph_MicroEngine_Shaders_ShaderGraphFunction_"></a> PortsOf\(ShaderGraphNode, ShaderGraph, ShaderGraphFunction?\)

The actual ports of <code class="paramref">node</code> in <code class="paramref">graph</code> (inside <code class="paramref">function</code> when
it is one of its nodes): the node type's ports, or for a <code>parameter</code>, <code>function.call</code>,
<code>function.input</code> or <code>vector.swizzle</code> node, the ports its properties give. Null when the node type is
unknown or its properties name nothing (validation says why).

```csharp
public static (IReadOnlyList<ShaderNodePort> Inputs, IReadOnlyList<ShaderNodePort> Outputs)? PortsOf(ShaderGraphNode node, ShaderGraph graph, ShaderGraphFunction? function = null)
```

#### Parameters

`node` [ShaderGraphNode](MicroEngine.Shaders.ShaderGraphNode.md)

`graph` [ShaderGraph](MicroEngine.Shaders.ShaderGraph.md)

`function` [ShaderGraphFunction](MicroEngine.Shaders.ShaderGraphFunction.md)?

#### Returns

 \([IReadOnlyList](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist\-1)<[ShaderNodePort](MicroEngine.Shaders.ShaderNodePort.md)\> [Inputs](https://learn.microsoft.com/dotnet/api/system.valuetuple\-system.collections.generic.ireadonlylist\-microengine.shaders.shadernodeport\-,system.collections.generic.ireadonlylist\-microengine.shaders.shadernodeport\-\-.inputs), [IReadOnlyList](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist\-1)<[ShaderNodePort](MicroEngine.Shaders.ShaderNodePort.md)\> [Outputs](https://learn.microsoft.com/dotnet/api/system.valuetuple\-system.collections.generic.ireadonlylist\-microengine.shaders.shadernodeport\-,system.collections.generic.ireadonlylist\-microengine.shaders.shadernodeport\-\-.outputs)\)?

</div>

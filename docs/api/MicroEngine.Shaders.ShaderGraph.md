# Class ShaderGraph

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Shader graphs](../guide/shader-graphs.md)  

A shader as a graph: typed nodes from [ShaderNodes](MicroEngine.Shaders.ShaderNodes.md) joined by links, named parameters a game sets, the
stage's outputs and reusable functions. It is the canonical model of a material: the fluent C# builder
(<code>ShaderGraphBuilder</code>) makes one, <code>ShaderGraphFormat</code> writes and reads it as
<code>*.shadergraph.json</code>, a node editor edits the same object, and <code>ShaderGraphHlsl</code> turns it into the
HLSL that <code>microengine shaders</code> compiles. It holds no code and no backend detail (no register, no binding
slot), so a tool reads and writes it without the game or a compiler.

```csharp
var graph = new ShaderGraph("tint");
graph.Parameters.Add(new ShaderGraphParameter("Tint", ShaderType.Float4) { IsColor = true, Default = [1, 1, 1, 1] });
graph.Node("sprite", "texture.sample").Link("texture", "main").Link("uv", "uv");
graph.Node("main", "input.main-texture");
graph.Node("uv", "input.uv");
graph.Node("tint", "parameter").Set("name", "Tint");
graph.Node("tinted", "math.multiply").Link("a", "sprite").Link("b", "tint");
graph.Output("color", "tinted");
```

```csharp
public sealed class ShaderGraph
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[ShaderGraph](MicroEngine.Shaders.ShaderGraph.md)

## Constructors

### <a id="MicroEngine_Shaders_ShaderGraph__ctor_System_String_MicroEngine_Shaders_ShaderGraphStage_"></a> ShaderGraph\(string, ShaderGraphStage\)

An empty graph of <code class="paramref">stage</code> named <code class="paramref">name</code>.

```csharp
public ShaderGraph(string name, ShaderGraphStage stage = ShaderGraphStage.Fragment)
```

#### Parameters

`name` [string](https://learn.microsoft.com/dotnet/api/system.string)

What the compiled file is called (<code>name.frag.shader</code>): letters, digits, '-' and '_'.

`stage` [ShaderGraphStage](MicroEngine.Shaders.ShaderGraphStage.md)

The stage it is a program of.

## Properties

### <a id="MicroEngine_Shaders_ShaderGraph_Description"></a> Description

What it does, for people and an editor's list; null for nothing.

```csharp
public string? Description { get; set; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)?

### <a id="MicroEngine_Shaders_ShaderGraph_Functions"></a> Functions

Reusable functions (subgraphs) the graph's <code>function.call</code> nodes run.

```csharp
public List<ShaderGraphFunction> Functions { get; }
```

#### Property Value

 [List](https://learn.microsoft.com/dotnet/api/system.collections.generic.list\-1)<[ShaderGraphFunction](MicroEngine.Shaders.ShaderGraphFunction.md)\>

### <a id="MicroEngine_Shaders_ShaderGraph_Metadata"></a> Metadata

Data of tools (an editor's view, the outputs' place on its canvas...), kept by files and ignored by the engine.

```csharp
public SortedDictionary<string, string> Metadata { get; }
```

#### Property Value

 [SortedDictionary](https://learn.microsoft.com/dotnet/api/system.collections.generic.sorteddictionary\-2)<[string](https://learn.microsoft.com/dotnet/api/system.string), [string](https://learn.microsoft.com/dotnet/api/system.string)\>

### <a id="MicroEngine_Shaders_ShaderGraph_Name"></a> Name

The graph's name: its file is <code>Name.shadergraph.json</code> and its compiled shader <code>Name.frag.shader</code>.

```csharp
public string Name { get; set; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraph_Nodes"></a> Nodes

The nodes, in order. Order is kept by files; it does not change what the graph computes.

```csharp
public List<ShaderGraphNode> Nodes { get; }
```

#### Property Value

 [List](https://learn.microsoft.com/dotnet/api/system.collections.generic.list\-1)<[ShaderGraphNode](MicroEngine.Shaders.ShaderGraphNode.md)\>

### <a id="MicroEngine_Shaders_ShaderGraph_Outputs"></a> Outputs

The stage's outputs and what gives them, by name. A fragment graph has <code>color</code> (float4, premultiplied by
alpha like every colour the 2D renderer draws; required) and <code>alpha-clip</code> (float; optional: a pixel whose
colour alpha is below it is not drawn at all).

```csharp
public SortedDictionary<string, ShaderGraphInput> Outputs { get; }
```

#### Property Value

 [SortedDictionary](https://learn.microsoft.com/dotnet/api/system.collections.generic.sorteddictionary\-2)<[string](https://learn.microsoft.com/dotnet/api/system.string), [ShaderGraphInput](MicroEngine.Shaders.ShaderGraphInput.md)\>

### <a id="MicroEngine_Shaders_ShaderGraph_Parameters"></a> Parameters

The values and textures a game sets on the material, in order (their order is the uniform block's).

```csharp
public List<ShaderGraphParameter> Parameters { get; }
```

#### Property Value

 [List](https://learn.microsoft.com/dotnet/api/system.collections.generic.list\-1)<[ShaderGraphParameter](MicroEngine.Shaders.ShaderGraphParameter.md)\>

### <a id="MicroEngine_Shaders_ShaderGraph_Stage"></a> Stage

The stage it is a program of.

```csharp
public ShaderGraphStage Stage { get; set; }
```

#### Property Value

 [ShaderGraphStage](MicroEngine.Shaders.ShaderGraphStage.md)

## Methods

### <a id="MicroEngine_Shaders_ShaderGraph_Find_System_String_"></a> Find\(string\)

The first node whose id is <code class="paramref">id</code>, or null.

```csharp
public ShaderGraphNode? Find(string id)
```

#### Parameters

`id` [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Returns

 [ShaderGraphNode](MicroEngine.Shaders.ShaderGraphNode.md)?

### <a id="MicroEngine_Shaders_ShaderGraph_MaterialParameters"></a> MaterialParameters\(\)

The parameters the material takes, in order: those declared in [Parameters](MicroEngine.Shaders.ShaderGraph.md#MicroEngine_Shaders_ShaderGraph_Parameters), then <code>Time</code> and
<code>ScreenSize</code> when <code>input.time</code> and <code>input.screen-size</code> read them and the graph does not declare them.

```csharp
public IReadOnlyList<ShaderGraphParameter> MaterialParameters()
```

#### Returns

 [IReadOnlyList](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist\-1)<[ShaderGraphParameter](MicroEngine.Shaders.ShaderGraphParameter.md)\>

### <a id="MicroEngine_Shaders_ShaderGraph_Node_System_String_System_String_"></a> Node\(string, string\)

Adds a node with <code class="paramref">id</code> and node type <code class="paramref">type</code> at the end, and returns it to configure it.

```csharp
public ShaderGraphNode Node(string id, string type)
```

#### Parameters

`id` [string](https://learn.microsoft.com/dotnet/api/system.string)

`type` [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Returns

 [ShaderGraphNode](MicroEngine.Shaders.ShaderGraphNode.md)

### <a id="MicroEngine_Shaders_ShaderGraph_Output_System_String_System_String_System_String_"></a> Output\(string, string, string\)

Connects the stage's output <code class="paramref">output</code> to <code class="paramref">node</code>'s output <code class="paramref">port</code>.

```csharp
public ShaderGraph Output(string output, string node, string port = "out")
```

#### Parameters

`output` [string](https://learn.microsoft.com/dotnet/api/system.string)

`node` [string](https://learn.microsoft.com/dotnet/api/system.string)

`port` [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Returns

 [ShaderGraph](MicroEngine.Shaders.ShaderGraph.md)

This graph, for chaining.

### <a id="MicroEngine_Shaders_ShaderGraph_ToString"></a> ToString\(\)

```csharp
public override string ToString()
```

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraph_TypeOf_System_String_System_String_System_String_"></a> TypeOf\(string, string, string?\)

The type of output <code class="paramref">output</code> of node <code class="paramref">node</code> (in <code class="paramref">function</code>, for
one of its nodes) as resolved from what feeds it: what an editor colours a wire with. Null when it cannot be
known (the node or one it reads has errors).

```csharp
public ShaderType? TypeOf(string node, string output = "out", string? function = null)
```

#### Parameters

`node` [string](https://learn.microsoft.com/dotnet/api/system.string)

`output` [string](https://learn.microsoft.com/dotnet/api/system.string)

`function` [string](https://learn.microsoft.com/dotnet/api/system.string)?

#### Returns

 [ShaderType](MicroEngine.Shaders.ShaderType.md)?

### <a id="MicroEngine_Shaders_ShaderGraph_Validate"></a> Validate\(\)

Every problem the graph has on every platform ([All](MicroEngine.Shaders.ShaderTargets.md)), errors and warnings, each with
its code, node and port: unknown node types and ports, links to nothing, types that do not fit, cycles, a missing
output, undeclared parameters, operations the stage cannot run and the limits of every platform's graphics API.
An empty list, or warnings only, means the graph generates a shader that runs everywhere.

```csharp
public IReadOnlyList<ShaderGraphDiagnostic> Validate()
```

#### Returns

 [IReadOnlyList](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist\-1)<[ShaderGraphDiagnostic](MicroEngine.Shaders.ShaderGraphDiagnostic.md)\>

### <a id="MicroEngine_Shaders_ShaderGraph_Validate_MicroEngine_Shaders_ShaderTargets_"></a> Validate\(ShaderTargets\)

Every problem the graph has on <code class="paramref">targets</code>: what [Validate](MicroEngine.Shaders.ShaderGraph.md#MicroEngine_Shaders_ShaderGraph_Validate) reports, with the limits
of a platform's graphics API ([BackendLimit](MicroEngine.Shaders.ShaderGraphCodes.md#MicroEngine_Shaders_ShaderGraphCodes_BackendLimit)) only for the platforms in
<code class="paramref">targets</code>. [None](MicroEngine.Shaders.ShaderTargets.md) checks only what every platform needs.

```csharp
public IReadOnlyList<ShaderGraphDiagnostic> Validate(ShaderTargets targets)
```

#### Parameters

`targets` [ShaderTargets](MicroEngine.Shaders.ShaderTargets.md)

The platforms the game ships on.

#### Returns

 [IReadOnlyList](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist\-1)<[ShaderGraphDiagnostic](MicroEngine.Shaders.ShaderGraphDiagnostic.md)\>

</div>

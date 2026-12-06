# Namespace MicroEngine.Shaders

<div data-pagefind-weight="0.3">

Shader graphs: materials as typed graphs of nodes (a catalog of math, vector, matrix, logic, texture coordinate, texture, derivative, colour, noise and shape nodes), parameters a game sets by name, reusable functions, validation with a code, node and port for each problem, and the HLSL `microengine shaders` compiles into the formats every device runs.

Guide: [Shader graphs](../guide/shader-graphs.md)  

### Classes

 [BrowserShaderLimits](MicroEngine.Shaders.BrowserShaderLimits.md)

What WebGL 2 guarantees a shader, which web browsers ([Browser](MicroEngine.Shaders.ShaderTargets.md)) are held to: every other
target accepts more. The shader tool checks graphs and hand-written HLSL against them when browsers are a target.

 [ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md)

Builds a [ShaderGraph](MicroEngine.Shaders.ShaderGraph.md) from C#: the draw's inputs and the material's parameters are typed values, and
operators and [ShaderMath](MicroEngine.Shaders.ShaderMath.md) add the nodes that combine them. The graph it makes is the same model a
<code>*.shadergraph.json</code> file holds, so it validates, saves and generates exactly as one.

```csharp
ShaderGraph tint = ShaderGraphBuilder.Fragment("tint", g =>
    g.MainTexture.Sample(g.UV) * g.Color("Tint", Vector4.One));
```

 [ShaderGraphCodes](MicroEngine.Shaders.ShaderGraphCodes.md)

The codes of [ShaderGraphDiagnostic](MicroEngine.Shaders.ShaderGraphDiagnostic.md)s. They never change meaning; new problems get new codes.

 [ShaderGraphDiagnostic](MicroEngine.Shaders.ShaderGraphDiagnostic.md)

One problem of a graph, as [Validate](MicroEngine.Shaders.ShaderGraph.md#MicroEngine_Shaders_ShaderGraph_Validate) lists it: a stable code (<code>SG0001</code>...), where it
is (a function, a node, a port) and what to do about it. An editor marks the node and port; a build prints
[ToString](MicroEngine.Shaders.ShaderGraphDiagnostic.md#MicroEngine_Shaders_ShaderGraphDiagnostic_ToString).

 [ShaderGraphException](MicroEngine.Shaders.ShaderGraphException.md)

A graph that cannot generate a shader: its errors, in [Diagnostics](MicroEngine.Shaders.ShaderGraphException.md#MicroEngine_Shaders_ShaderGraphException_Diagnostics).

 [ShaderGraphFormat](MicroEngine.Shaders.ShaderGraphFormat.md)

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

 [ShaderGraphFunctionPort](MicroEngine.Shaders.ShaderGraphFunctionPort.md)

A port of a [ShaderGraphFunction](MicroEngine.Shaders.ShaderGraphFunction.md): a name and a type.

 [ShaderGraphFunction](MicroEngine.Shaders.ShaderGraphFunction.md)

A reusable function (a subgraph): typed inputs, its own nodes and typed outputs. A <code>function.call</code> node runs it
with the function's inputs as its input ports and outputs as its output ports; inside, <code>function.input</code> nodes
read the inputs. A function reads no parameter and no built-in input (UV, vertex colour): what it needs comes in
through its inputs, so it means the same wherever it is called.

 [ShaderGraphHlsl](MicroEngine.Shaders.ShaderGraphHlsl.md)

Turns a graph into the HLSL source of a 2D material's fragment shader, which <code>microengine shaders</code> compiles
like any hand-written <code>*.frag.hlsl</code> (into DXIL, SPIR-V, MSL and GLSL ES, with the parameters' names reflected).
The generator, not the graph, decides the binding registers (SDL_GPU's fragment spaces: textures and samplers in
space2, the parameters' block in space3), the draw's texture in slot 0 and texture parameters from slot 1, as
<code>Material2D</code> expects. The same graph always gives the same text, so the text (with [Version](MicroEngine.Shaders.ShaderGraphHlsl.md#MicroEngine_Shaders_ShaderGraphHlsl_Version)) is
the compilation's cache key.

 [ShaderGraphInput](MicroEngine.Shaders.ShaderGraphInput.md)

What feeds an input: a link to an output ([Link](MicroEngine.Shaders.ShaderGraphInput.md#MicroEngine_Shaders_ShaderGraphInput_Link)) or a value ([Values](MicroEngine.Shaders.ShaderGraphInput.md#MicroEngine_Shaders_ShaderGraphInput_Values)).

 [ShaderGraphNode](MicroEngine.Shaders.ShaderGraphNode.md)

One node of a graph: a stable id, a node type from [ShaderNodes](MicroEngine.Shaders.ShaderNodes.md), what feeds its inputs (links to
other nodes' outputs, or values), its properties (a swizzle's mask, a parameter's name, a blend mode) and where an
editor shows it. The fluent methods return the node, so one statement configures it.

 [ShaderGraphParameter](MicroEngine.Shaders.ShaderGraphParameter.md)

A value or texture a game sets on the material by name (<code>Material2D.Set</code>, <code>Material2D.SetTexture</code>): the
graph's <code>parameter</code> nodes read it. Its name is the one reflection finds in the compiled shader.

 [ShaderGraphReadResult](MicroEngine.Shaders.ShaderGraphReadResult.md)

The outcome of [Read](MicroEngine.Shaders.ShaderGraphFormat.md#MicroEngine_Shaders_ShaderGraphFormat_Read_System_String_): the graph when it could be read, and why not otherwise.

 [ShaderGraph](MicroEngine.Shaders.ShaderGraph.md)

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

 [ShaderMath](MicroEngine.Shaders.ShaderMath.md)

The node catalog as C# methods over the builder's values ([ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md)): each call adds one node
of [ShaderNodes](MicroEngine.Shaders.ShaderNodes.md) and returns its output. Methods over vectors take a float, float2, float3 or float4;
where a parameter is a [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md), it applies to every component.

 [ShaderNodePort](MicroEngine.Shaders.ShaderNodePort.md)

An input or output of a node type.

 [ShaderNodeProperty](MicroEngine.Shaders.ShaderNodeProperty.md)

A setting of a node type: a value that is not a connection (a blend mode, a swizzle's mask).

 [ShaderNodeType](MicroEngine.Shaders.ShaderNodeType.md)

A kind of node: its id, category, ports and properties, as an editor's palette lists it ([ShaderNodes](MicroEngine.Shaders.ShaderNodes.md)).
A few node types have ports that depend on the node (<code>parameter</code> has the parameter's type, <code>function.call</code>
the function's ports, <code>vector.swizzle</code> as many components as its mask): their [Inputs](MicroEngine.Shaders.ShaderNodeType.md#MicroEngine_Shaders_ShaderNodeType_Inputs) and
[Outputs](MicroEngine.Shaders.ShaderNodeType.md#MicroEngine_Shaders_ShaderNodeType_Outputs) show the general shape, and [PortsOf](MicroEngine.Shaders.ShaderNodes.md#MicroEngine_Shaders_ShaderNodes_PortsOf_MicroEngine_Shaders_ShaderGraphNode_MicroEngine_Shaders_ShaderGraph_MicroEngine_Shaders_ShaderGraphFunction_) gives a node's actual ports.

 [ShaderNodes](MicroEngine.Shaders.ShaderNodes.md)

The node catalog: every node type a graph may use, by category. It is the industry baseline of Unity's Shader
Graph, Unreal's Material Editor and Godot's VisualShader for 2D materials: built-in inputs, constants and parameters, arithmetic and functions on
floats and vectors, vector construction and swizzles, comparisons and branches, UV transforms, texture sampling,
derivatives, colour conversions, adjustments and blend modes, gradients, noise and procedural shapes, matrices, and
functions (subgraphs). An editor lists [All](MicroEngine.Shaders.ShaderNodes.md#MicroEngine_Shaders_ShaderNodes_All); a graph names a type by its [Id](MicroEngine.Shaders.ShaderNodeType.md#MicroEngine_Shaders_ShaderNodeType_Id).

 [ShaderTypes](MicroEngine.Shaders.ShaderTypes.md)

What a [ShaderType](MicroEngine.Shaders.ShaderType.md) is made of, and its name in graph files.

### Structs

 [ShaderBool](MicroEngine.Shaders.ShaderBool.md)

True or false in a graph being built: what comparisons give and [Select``1](MicroEngine.Shaders.ShaderMath.md#MicroEngine_Shaders_ShaderMath_Select__1_MicroEngine_Shaders_ShaderBool___0___0_) takes.

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

A float2 in a graph being built: a texture coordinate, a position, a size.

 [ShaderFloat2x2](MicroEngine.Shaders.ShaderFloat2x2.md)

A 2 x 2 matrix in a graph being built.

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

A float3 in a graph being built: a colour without alpha, a direction.

 [ShaderFloat3x3](MicroEngine.Shaders.ShaderFloat3x3.md)

A 3 x 3 matrix in a graph being built.

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

A float4 in a graph being built: a colour with alpha.

 [ShaderFloat4x4](MicroEngine.Shaders.ShaderFloat4x4.md)

A 4 x 4 matrix in a graph being built.

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

A float in a graph being built.

 [ShaderGraphPort](MicroEngine.Shaders.ShaderGraphPort.md)

An output of a node: the node's id and the output port's name.

 [ShaderPortType](MicroEngine.Shaders.ShaderPortType.md)

The type of a node's port: one [ShaderType](MicroEngine.Shaders.ShaderType.md), or [Dynamic](MicroEngine.Shaders.ShaderPortType.md#MicroEngine_Shaders_ShaderPortType_Dynamic) (a float or float vector that
takes the widest float vector connected to the node's dynamic inputs, as Unity's "dynamic vector"; a float
connected to it is repeated over the components, any other width is an error).

 [ShaderTexture](MicroEngine.Shaders.ShaderTexture.md)

A texture (with its sampler) in a graph being built: the draw's ([MainTexture](MicroEngine.Shaders.ShaderGraphBuilder.md#MicroEngine_Shaders_ShaderGraphBuilder_MainTexture)) or a parameter.

### Interfaces

 [IShaderValue<TSelf\>](MicroEngine.Shaders.IShaderValue\-1.md)

A value type of the builder, with its [ShaderType](MicroEngine.Shaders.ShaderType.md) and how a node output becomes one.

 [IShaderValue](MicroEngine.Shaders.IShaderValue.md)

A value in a graph a [ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md) is building: a node's output, or a constant that becomes an
input's value. Operators and [ShaderMath](MicroEngine.Shaders.ShaderMath.md) add nodes; nothing runs in C#.

 [IShaderVector<TSelf\>](MicroEngine.Shaders.IShaderVector\-1.md)

A float or float vector: what arithmetic and most of [ShaderMath](MicroEngine.Shaders.ShaderMath.md) take.

### Enums

 [ShaderGraphReadStatus](MicroEngine.Shaders.ShaderGraphReadStatus.md)

What [Read](MicroEngine.Shaders.ShaderGraphFormat.md#MicroEngine_Shaders_ShaderGraphFormat_Read_System_String_) found.

 [ShaderGraphSeverity](MicroEngine.Shaders.ShaderGraphSeverity.md)

How serious a [ShaderGraphDiagnostic](MicroEngine.Shaders.ShaderGraphDiagnostic.md) is.

 [ShaderGraphStage](MicroEngine.Shaders.ShaderGraphStage.md)

The stage of the pipeline a graph is a program of.

 [ShaderTargets](MicroEngine.Shaders.ShaderTargets.md)

The platforms a game's shaders are compiled for. A limit of one platform's graphics API is checked only when that
platform is a target ([Validate](MicroEngine.Shaders.ShaderGraph.md#MicroEngine_Shaders_ShaderGraph_Validate)), and the shader tool writes only the code
formats the targets run (<code>microengine shaders --targets</code>, <code>MicroEngineShaderTargets</code> in the project).

 [ShaderType](MicroEngine.Shaders.ShaderType.md)

The type of a value in a shader graph: what a port carries and a parameter holds. Numbers are 32-bit floats, as in
Unity's Shader Graph and Unreal's materials; a whole number is a float (<code>math.floor</code>, <code>math.modulo</code>).

</div>

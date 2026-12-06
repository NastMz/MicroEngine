# Class ShaderGraphBuilder

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Shader graphs](../guide/shader-graphs.md)  

Builds a [ShaderGraph](MicroEngine.Shaders.ShaderGraph.md) from C#: the draw's inputs and the material's parameters are typed values, and
operators and [ShaderMath](MicroEngine.Shaders.ShaderMath.md) add the nodes that combine them. The graph it makes is the same model a
<code>*.shadergraph.json</code> file holds, so it validates, saves and generates exactly as one.

```csharp
ShaderGraph tint = ShaderGraphBuilder.Fragment("tint", g =>
    g.MainTexture.Sample(g.UV) * g.Color("Tint", Vector4.One));
```

```csharp
public sealed class ShaderGraphBuilder
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md)

## Constructors

### <a id="MicroEngine_Shaders_ShaderGraphBuilder__ctor_System_String_"></a> ShaderGraphBuilder\(string\)

A builder of a new fragment graph named <code class="paramref">name</code>.

```csharp
public ShaderGraphBuilder(string name)
```

#### Parameters

`name` [string](https://learn.microsoft.com/dotnet/api/system.string)

What the compiled file is called (<code>name.frag.shader</code>): letters, digits, '-' and '_'.

## Properties

### <a id="MicroEngine_Shaders_ShaderGraphBuilder_Graph"></a> Graph

The graph being built.

```csharp
public ShaderGraph Graph { get; }
```

#### Property Value

 [ShaderGraph](MicroEngine.Shaders.ShaderGraph.md)

### <a id="MicroEngine_Shaders_ShaderGraphBuilder_MainTexture"></a> MainTexture

The texture the draw call passes (a sprite's image, a render target), with the draw's sampler.

```csharp
public ShaderTexture MainTexture { get; }
```

#### Property Value

 [ShaderTexture](MicroEngine.Shaders.ShaderTexture.md)

### <a id="MicroEngine_Shaders_ShaderGraphBuilder_ScreenPosition"></a> ScreenPosition

The pixel's position in the target being drawn, in pixels from its top-left corner (pixel centres at .5).

```csharp
public ShaderFloat2 ScreenPosition { get; }
```

#### Property Value

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderGraphBuilder_ScreenSize"></a> ScreenSize

The size of the target being drawn, in pixels: the float2 parameter <code>ScreenSize</code>, which the game sets.

```csharp
public ShaderFloat2 ScreenSize { get; }
```

#### Property Value

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderGraphBuilder_Time"></a> Time

Seconds of the game's clock: the float parameter <code>Time</code>, which the game sets on the material.

```csharp
public ShaderFloat Time { get; }
```

#### Property Value

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderGraphBuilder_UV"></a> UV

The texture coordinate of the pixel in the draw's texture: (0, 0) top-left, (1, 1) bottom-right.

```csharp
public ShaderFloat2 UV { get; }
```

#### Property Value

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderGraphBuilder_VertexColor"></a> VertexColor

The draw's colour at the pixel (the tint a draw call passes), premultiplied by its alpha.

```csharp
public ShaderFloat4 VertexColor { get; }
```

#### Property Value

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

## Methods

### <a id="MicroEngine_Shaders_ShaderGraphBuilder_AlphaClip_MicroEngine_Shaders_ShaderFloat_"></a> AlphaClip\(ShaderFloat\)

Pixels whose colour alpha is below <code class="paramref">threshold</code> are not drawn at all (cut-outs, dissolves).

```csharp
public ShaderGraphBuilder AlphaClip(ShaderFloat threshold)
```

#### Parameters

`threshold` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md)

### <a id="MicroEngine_Shaders_ShaderGraphBuilder_Build"></a> Build\(\)

The graph, checked for what every platform needs ([Validate](MicroEngine.Shaders.ShaderGraph.md#MicroEngine_Shaders_ShaderGraph_Validate) with
[None](MicroEngine.Shaders.ShaderTargets.md)): it throws a [ShaderGraphException](MicroEngine.Shaders.ShaderGraphException.md) when it has errors.

```csharp
public ShaderGraph Build()
```

#### Returns

 [ShaderGraph](MicroEngine.Shaders.ShaderGraph.md)

#### Exceptions

 [ShaderGraphException](MicroEngine.Shaders.ShaderGraphException.md)

The graph has errors.

### <a id="MicroEngine_Shaders_ShaderGraphBuilder_Color_System_String_System_Numerics_Vector4_System_String_"></a> Color\(string, Vector4, string?\)

A colour parameter (r, g, b, a, straight) the game sets by <code class="paramref">name</code>, starting at
<code class="paramref">value</code>; an editor shows a colour picker. Premultiply it before using it as a drawn colour.

```csharp
public ShaderFloat4 Color(string name, Vector4 value, string? description = null)
```

#### Parameters

`name` [string](https://learn.microsoft.com/dotnet/api/system.string)

`value` [Vector4](https://learn.microsoft.com/dotnet/api/system.numerics.vector4)

`description` [string](https://learn.microsoft.com/dotnet/api/system.string)?

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

### <a id="MicroEngine_Shaders_ShaderGraphBuilder_Color_MicroEngine_Shaders_ShaderFloat4_"></a> Color\(ShaderFloat4\)

Connects the pixel's colour, premultiplied by its alpha.

```csharp
public ShaderGraphBuilder Color(ShaderFloat4 color)
```

#### Parameters

`color` [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

#### Returns

 [ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md)

### <a id="MicroEngine_Shaders_ShaderGraphBuilder_Constant_System_Single_"></a> Constant\(float\)

A float constant as a node of the graph: where a computation starts from numbers alone.

```csharp
public ShaderFloat Constant(float value)
```

#### Parameters

`value` [float](https://learn.microsoft.com/dotnet/api/system.single)

#### Returns

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderGraphBuilder_Constant_System_Numerics_Vector2_"></a> Constant\(Vector2\)

A float2 constant as a node of the graph.

```csharp
public ShaderFloat2 Constant(Vector2 value)
```

#### Parameters

`value` [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

#### Returns

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderGraphBuilder_Constant_System_Numerics_Vector3_"></a> Constant\(Vector3\)

A float3 constant as a node of the graph.

```csharp
public ShaderFloat3 Constant(Vector3 value)
```

#### Parameters

`value` [Vector3](https://learn.microsoft.com/dotnet/api/system.numerics.vector3)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderGraphBuilder_Constant_System_Numerics_Vector4_"></a> Constant\(Vector4\)

A float4 constant as a node of the graph.

```csharp
public ShaderFloat4 Constant(Vector4 value)
```

#### Parameters

`value` [Vector4](https://learn.microsoft.com/dotnet/api/system.numerics.vector4)

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

### <a id="MicroEngine_Shaders_ShaderGraphBuilder_Float_System_String_System_Single_System_Nullable_System_Single__System_Nullable_System_Single__System_String_"></a> Float\(string, float, float?, float?, string?\)

A float parameter the game sets by <code class="paramref">name</code>, starting at <code class="paramref">value</code>.

```csharp
public ShaderFloat Float(string name, float value = 0, float? minimum = null, float? maximum = null, string? description = null)
```

#### Parameters

`name` [string](https://learn.microsoft.com/dotnet/api/system.string)

The name: a letter, then letters, digits and '_'.

`value` [float](https://learn.microsoft.com/dotnet/api/system.single)

The value a material starts with.

`minimum` [float](https://learn.microsoft.com/dotnet/api/system.single)?

The smallest value an editor offers; null for no limit.

`maximum` [float](https://learn.microsoft.com/dotnet/api/system.single)?

The largest value an editor offers; null for no limit.

`description` [string](https://learn.microsoft.com/dotnet/api/system.string)?

What it does, for people.

#### Returns

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderGraphBuilder_Float2_System_String_System_Numerics_Vector2_System_String_"></a> Float2\(string, Vector2, string?\)

A float2 parameter the game sets by <code class="paramref">name</code>, starting at <code class="paramref">value</code>.

```csharp
public ShaderFloat2 Float2(string name, Vector2 value = default, string? description = null)
```

#### Parameters

`name` [string](https://learn.microsoft.com/dotnet/api/system.string)

`value` [Vector2](https://learn.microsoft.com/dotnet/api/system.numerics.vector2)

`description` [string](https://learn.microsoft.com/dotnet/api/system.string)?

#### Returns

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderGraphBuilder_Float3_System_String_System_Numerics_Vector3_System_String_"></a> Float3\(string, Vector3, string?\)

A float3 parameter the game sets by <code class="paramref">name</code>, starting at <code class="paramref">value</code>.

```csharp
public ShaderFloat3 Float3(string name, Vector3 value = default, string? description = null)
```

#### Parameters

`name` [string](https://learn.microsoft.com/dotnet/api/system.string)

`value` [Vector3](https://learn.microsoft.com/dotnet/api/system.numerics.vector3)

`description` [string](https://learn.microsoft.com/dotnet/api/system.string)?

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderGraphBuilder_Float4_System_String_System_Numerics_Vector4_System_String_"></a> Float4\(string, Vector4, string?\)

A float4 parameter the game sets by <code class="paramref">name</code>, starting at <code class="paramref">value</code>.

```csharp
public ShaderFloat4 Float4(string name, Vector4 value = default, string? description = null)
```

#### Parameters

`name` [string](https://learn.microsoft.com/dotnet/api/system.string)

`value` [Vector4](https://learn.microsoft.com/dotnet/api/system.numerics.vector4)

`description` [string](https://learn.microsoft.com/dotnet/api/system.string)?

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

### <a id="MicroEngine_Shaders_ShaderGraphBuilder_Fragment_System_String_System_Func_MicroEngine_Shaders_ShaderGraphBuilder_MicroEngine_Shaders_ShaderFloat4__"></a> Fragment\(string, Func<ShaderGraphBuilder, ShaderFloat4\>\)

The fragment graph named <code class="paramref">name</code> whose colour <code class="paramref">color</code> gives, checked: a graph
with errors throws a [ShaderGraphException](MicroEngine.Shaders.ShaderGraphException.md) listing each one with its node and port. A platform's
limits are not checked here, where the game's platforms are not known: the shader tool checks them for the
targets the project declares.

```csharp
public static ShaderGraph Fragment(string name, Func<ShaderGraphBuilder, ShaderFloat4> color)
```

#### Parameters

`name` [string](https://learn.microsoft.com/dotnet/api/system.string)

What the compiled file is called (<code>name.frag.shader</code>): letters, digits, '-' and '_'.

`color` [Func](https://learn.microsoft.com/dotnet/api/system.func\-2)<[ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md), [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)\>

Gives the pixel's colour, premultiplied by its alpha like every colour the 2D renderer draws.

#### Returns

 [ShaderGraph](MicroEngine.Shaders.ShaderGraph.md)

#### Exceptions

 [ShaderGraphException](MicroEngine.Shaders.ShaderGraphException.md)

The graph has errors.

### <a id="MicroEngine_Shaders_ShaderGraphBuilder_Matrix_System_String_System_String_"></a> Matrix\(string, string?\)

A 4 x 4 matrix parameter the game sets by <code class="paramref">name</code> (the identity at first).

```csharp
public ShaderFloat4x4 Matrix(string name, string? description = null)
```

#### Parameters

`name` [string](https://learn.microsoft.com/dotnet/api/system.string)

`description` [string](https://learn.microsoft.com/dotnet/api/system.string)?

#### Returns

 [ShaderFloat4x4](MicroEngine.Shaders.ShaderFloat4x4.md)

### <a id="MicroEngine_Shaders_ShaderGraphBuilder_Node_System_String_"></a> Node\(string\)

Adds a node of any catalog type ([ShaderNodes](MicroEngine.Shaders.ShaderNodes.md)) and returns it to connect and configure, for a node
[ShaderMath](MicroEngine.Shaders.ShaderMath.md) has no method for; [Output``1](MicroEngine.Shaders.ShaderGraphBuilder.md#MicroEngine_Shaders_ShaderGraphBuilder_Output__1_MicroEngine_Shaders_ShaderGraphNode_System_String_) reads its outputs.

```csharp
public ShaderGraphNode Node(string type)
```

#### Parameters

`type` [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Returns

 [ShaderGraphNode](MicroEngine.Shaders.ShaderGraphNode.md)

### <a id="MicroEngine_Shaders_ShaderGraphBuilder_Output__1_MicroEngine_Shaders_ShaderGraphNode_System_String_"></a> Output<T\>\(ShaderGraphNode, string\)

Output <code class="paramref">output</code> of <code class="paramref">node</code> as a value of type <code class="typeparamref">T</code>.

```csharp
public T Output<T>(ShaderGraphNode node, string output = "out") where T : struct, IShaderValue<T>
```

#### Parameters

`node` [ShaderGraphNode](MicroEngine.Shaders.ShaderGraphNode.md)

`output` [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderGraphBuilder_Texture_System_String_System_String_"></a> Texture\(string, string?\)

A texture parameter the game sets by <code class="paramref">name</code>, with its sampler.

```csharp
public ShaderTexture Texture(string name, string? description = null)
```

#### Parameters

`name` [string](https://learn.microsoft.com/dotnet/api/system.string)

`description` [string](https://learn.microsoft.com/dotnet/api/system.string)?

#### Returns

 [ShaderTexture](MicroEngine.Shaders.ShaderTexture.md)

</div>

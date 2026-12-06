# Class ShaderGraphFunction

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

A reusable function (a subgraph): typed inputs, its own nodes and typed outputs. A <code>function.call</code> node runs it
with the function's inputs as its input ports and outputs as its output ports; inside, <code>function.input</code> nodes
read the inputs. A function reads no parameter and no built-in input (UV, vertex colour): what it needs comes in
through its inputs, so it means the same wherever it is called.

```csharp
public sealed class ShaderGraphFunction
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[ShaderGraphFunction](MicroEngine.Shaders.ShaderGraphFunction.md)

## Constructors

### <a id="MicroEngine_Shaders_ShaderGraphFunction__ctor_System_String_"></a> ShaderGraphFunction\(string\)

An empty function named <code class="paramref">name</code>.

```csharp
public ShaderGraphFunction(string name)
```

#### Parameters

`name` [string](https://learn.microsoft.com/dotnet/api/system.string)

## Properties

### <a id="MicroEngine_Shaders_ShaderGraphFunction_Description"></a> Description

What it does, for people; null for nothing.

```csharp
public string? Description { get; set; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)?

### <a id="MicroEngine_Shaders_ShaderGraphFunction_Inputs"></a> Inputs

Its inputs, in order.

```csharp
public List<ShaderGraphFunctionPort> Inputs { get; }
```

#### Property Value

 [List](https://learn.microsoft.com/dotnet/api/system.collections.generic.list\-1)<[ShaderGraphFunctionPort](MicroEngine.Shaders.ShaderGraphFunctionPort.md)\>

### <a id="MicroEngine_Shaders_ShaderGraphFunction_Name"></a> Name

The name <code>function.call</code> nodes give in their <code>function</code> property.

```csharp
public string Name { get; set; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraphFunction_Nodes"></a> Nodes

Its nodes.

```csharp
public List<ShaderGraphNode> Nodes { get; }
```

#### Property Value

 [List](https://learn.microsoft.com/dotnet/api/system.collections.generic.list\-1)<[ShaderGraphNode](MicroEngine.Shaders.ShaderGraphNode.md)\>

### <a id="MicroEngine_Shaders_ShaderGraphFunction_Outputs"></a> Outputs

Its outputs, in order.

```csharp
public List<ShaderGraphFunctionPort> Outputs { get; }
```

#### Property Value

 [List](https://learn.microsoft.com/dotnet/api/system.collections.generic.list\-1)<[ShaderGraphFunctionPort](MicroEngine.Shaders.ShaderGraphFunctionPort.md)\>

### <a id="MicroEngine_Shaders_ShaderGraphFunction_Results"></a> Results

What gives each output, by output name.

```csharp
public SortedDictionary<string, ShaderGraphInput> Results { get; }
```

#### Property Value

 [SortedDictionary](https://learn.microsoft.com/dotnet/api/system.collections.generic.sorteddictionary\-2)<[string](https://learn.microsoft.com/dotnet/api/system.string), [ShaderGraphInput](MicroEngine.Shaders.ShaderGraphInput.md)\>

## Methods

### <a id="MicroEngine_Shaders_ShaderGraphFunction_Node_System_String_System_String_"></a> Node\(string, string\)

Adds a node to the function and returns it.

```csharp
public ShaderGraphNode Node(string id, string type)
```

#### Parameters

`id` [string](https://learn.microsoft.com/dotnet/api/system.string)

`type` [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Returns

 [ShaderGraphNode](MicroEngine.Shaders.ShaderGraphNode.md)

### <a id="MicroEngine_Shaders_ShaderGraphFunction_ToString"></a> ToString\(\)

```csharp
public override string ToString()
```

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)

</div>

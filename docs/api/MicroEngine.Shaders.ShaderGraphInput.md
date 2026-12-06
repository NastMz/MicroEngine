# Class ShaderGraphInput

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

What feeds an input: a link to an output ([Link](MicroEngine.Shaders.ShaderGraphInput.md#MicroEngine_Shaders_ShaderGraphInput_Link)) or a value ([Values](MicroEngine.Shaders.ShaderGraphInput.md#MicroEngine_Shaders_ShaderGraphInput_Values)).

```csharp
public sealed class ShaderGraphInput
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[ShaderGraphInput](MicroEngine.Shaders.ShaderGraphInput.md)

## Properties

### <a id="MicroEngine_Shaders_ShaderGraphInput_Link"></a> Link

The output it is connected to, or null for a value.

```csharp
public ShaderGraphPort? Link { get; }
```

#### Property Value

 [ShaderGraphPort](MicroEngine.Shaders.ShaderGraphPort.md)?

### <a id="MicroEngine_Shaders_ShaderGraphInput_Values"></a> Values

The value's numbers (one, or one per component; a bool is 0 or 1), or null for a link.

```csharp
public IReadOnlyList<float>? Values { get; }
```

#### Property Value

 [IReadOnlyList](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist\-1)<[float](https://learn.microsoft.com/dotnet/api/system.single)\>?

## Methods

### <a id="MicroEngine_Shaders_ShaderGraphInput_Constant_System_Single___"></a> Constant\(params float\[\]\)

A value: one number (repeated over a vector's components), or one per component.

```csharp
public static ShaderGraphInput Constant(params float[] values)
```

#### Parameters

`values` [float](https://learn.microsoft.com/dotnet/api/system.single)\[\]

#### Returns

 [ShaderGraphInput](MicroEngine.Shaders.ShaderGraphInput.md)

#### Exceptions

 [ArgumentException](https://learn.microsoft.com/dotnet/api/system.argumentexception)

No number, or more than 16.

### <a id="MicroEngine_Shaders_ShaderGraphInput_Constant_System_Boolean_"></a> Constant\(bool\)

A bool value.

```csharp
public static ShaderGraphInput Constant(bool value)
```

#### Parameters

`value` [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

#### Returns

 [ShaderGraphInput](MicroEngine.Shaders.ShaderGraphInput.md)

### <a id="MicroEngine_Shaders_ShaderGraphInput_From_System_String_System_String_"></a> From\(string, string\)

A link to output <code class="paramref">port</code> of node <code class="paramref">node</code>.

```csharp
public static ShaderGraphInput From(string node, string port = "out")
```

#### Parameters

`node` [string](https://learn.microsoft.com/dotnet/api/system.string)

`port` [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Returns

 [ShaderGraphInput](MicroEngine.Shaders.ShaderGraphInput.md)

### <a id="MicroEngine_Shaders_ShaderGraphInput_From_MicroEngine_Shaders_ShaderGraphPort_"></a> From\(ShaderGraphPort\)

A link to <code class="paramref">port</code>.

```csharp
public static ShaderGraphInput From(ShaderGraphPort port)
```

#### Parameters

`port` [ShaderGraphPort](MicroEngine.Shaders.ShaderGraphPort.md)

#### Returns

 [ShaderGraphInput](MicroEngine.Shaders.ShaderGraphInput.md)

### <a id="MicroEngine_Shaders_ShaderGraphInput_ToString"></a> ToString\(\)

```csharp
public override string ToString()
```

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)

</div>

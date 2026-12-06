# Class ShaderGraphParameter

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

A value or texture a game sets on the material by name (<code>Material2D.Set</code>, <code>Material2D.SetTexture</code>): the
graph's <code>parameter</code> nodes read it. Its name is the one reflection finds in the compiled shader.

```csharp
public sealed class ShaderGraphParameter
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[ShaderGraphParameter](MicroEngine.Shaders.ShaderGraphParameter.md)

## Constructors

### <a id="MicroEngine_Shaders_ShaderGraphParameter__ctor_System_String_MicroEngine_Shaders_ShaderType_"></a> ShaderGraphParameter\(string, ShaderType\)

A parameter named <code class="paramref">name</code> of <code class="paramref">type</code>.

```csharp
public ShaderGraphParameter(string name, ShaderType type)
```

#### Parameters

`name` [string](https://learn.microsoft.com/dotnet/api/system.string)

An identifier: a letter, then letters, digits and '_'.

`type` [ShaderType](MicroEngine.Shaders.ShaderType.md)

A float, a float vector, a 4 x 4 matrix or a texture.

## Properties

### <a id="MicroEngine_Shaders_ShaderGraphParameter_Default"></a> Default

The value a material starts with (one number per component, or one for all); null for zeros. Ignored for textures.

```csharp
public float[]? Default { get; set; }
```

#### Property Value

 [float](https://learn.microsoft.com/dotnet/api/system.single)\[\]?

### <a id="MicroEngine_Shaders_ShaderGraphParameter_Description"></a> Description

What it does, for people; null for nothing.

```csharp
public string? Description { get; set; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)?

### <a id="MicroEngine_Shaders_ShaderGraphParameter_IsColor"></a> IsColor

Whether it is a colour (an editor shows a colour picker); for float3 and float4.

```csharp
public bool IsColor { get; set; }
```

#### Property Value

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Shaders_ShaderGraphParameter_Maximum"></a> Maximum

The largest value an editor offers, for a float; null for no limit.

```csharp
public float? Maximum { get; set; }
```

#### Property Value

 [float](https://learn.microsoft.com/dotnet/api/system.single)?

### <a id="MicroEngine_Shaders_ShaderGraphParameter_Minimum"></a> Minimum

The smallest value an editor offers, for a float; null for no limit.

```csharp
public float? Minimum { get; set; }
```

#### Property Value

 [float](https://learn.microsoft.com/dotnet/api/system.single)?

### <a id="MicroEngine_Shaders_ShaderGraphParameter_Name"></a> Name

The name a game sets it by.

```csharp
public string Name { get; set; }
```

#### Property Value

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderGraphParameter_Type"></a> Type

What it holds.

```csharp
public ShaderType Type { get; set; }
```

#### Property Value

 [ShaderType](MicroEngine.Shaders.ShaderType.md)

## Methods

### <a id="MicroEngine_Shaders_ShaderGraphParameter_ToString"></a> ToString\(\)

```csharp
public override string ToString()
```

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)

</div>

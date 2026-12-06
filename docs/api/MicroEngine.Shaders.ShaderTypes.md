# Class ShaderTypes

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

What a [ShaderType](MicroEngine.Shaders.ShaderType.md) is made of, and its name in graph files.

```csharp
public static class ShaderTypes
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[ShaderTypes](MicroEngine.Shaders.ShaderTypes.md)

## Methods

### <a id="MicroEngine_Shaders_ShaderTypes_Components_MicroEngine_Shaders_ShaderType_"></a> Components\(ShaderType\)

How many numbers a value of <code class="paramref">type</code> holds (a bool 1, a texture 0).

```csharp
public static int Components(this ShaderType type)
```

#### Parameters

`type` [ShaderType](MicroEngine.Shaders.ShaderType.md)

#### Returns

 [int](https://learn.microsoft.com/dotnet/api/system.int32)

### <a id="MicroEngine_Shaders_ShaderTypes_IsMatrix_MicroEngine_Shaders_ShaderType_"></a> IsMatrix\(ShaderType\)

Whether <code class="paramref">type</code> is a matrix.

```csharp
public static bool IsMatrix(this ShaderType type)
```

#### Parameters

`type` [ShaderType](MicroEngine.Shaders.ShaderType.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Shaders_ShaderTypes_IsNumeric_MicroEngine_Shaders_ShaderType_"></a> IsNumeric\(ShaderType\)

Whether <code class="paramref">type</code> is a float or a vector of floats (what arithmetic nodes take).

```csharp
public static bool IsNumeric(this ShaderType type)
```

#### Parameters

`type` [ShaderType](MicroEngine.Shaders.ShaderType.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Shaders_ShaderTypes_Name_MicroEngine_Shaders_ShaderType_"></a> Name\(ShaderType\)

The name graph files and diagnostics use: "bool", "float", "float2"..., "float4x4", "texture2d".

```csharp
public static string Name(this ShaderType type)
```

#### Parameters

`type` [ShaderType](MicroEngine.Shaders.ShaderType.md)

#### Returns

 [string](https://learn.microsoft.com/dotnet/api/system.string)

### <a id="MicroEngine_Shaders_ShaderTypes_TryParse_System_String_MicroEngine_Shaders_ShaderType__"></a> TryParse\(string?, out ShaderType\)

The type named <code class="paramref">name</code> (see [Name](MicroEngine.Shaders.ShaderTypes.md#MicroEngine_Shaders_ShaderTypes_Name_MicroEngine_Shaders_ShaderType_)).

```csharp
public static bool TryParse(string? name, out ShaderType type)
```

#### Parameters

`name` [string](https://learn.microsoft.com/dotnet/api/system.string)?

`type` [ShaderType](MicroEngine.Shaders.ShaderType.md)

#### Returns

 [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

### <a id="MicroEngine_Shaders_ShaderTypes_Vector_System_Int32_"></a> Vector\(int\)

The float or float vector with <code class="paramref">components</code> numbers (1 to 4).

```csharp
public static ShaderType Vector(int components)
```

#### Parameters

`components` [int](https://learn.microsoft.com/dotnet/api/system.int32)

#### Returns

 [ShaderType](MicroEngine.Shaders.ShaderType.md)

#### Exceptions

 [ArgumentOutOfRangeException](https://learn.microsoft.com/dotnet/api/system.argumentoutofrangeexception)

Not 1 to 4.

</div>

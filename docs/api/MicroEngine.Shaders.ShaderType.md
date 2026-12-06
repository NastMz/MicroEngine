# Enum ShaderType

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Render targets and shaders](../guide/render-targets-and-shaders.md#a-shader-of-your-own-water)  

The type of a value in a shader graph: what a port carries and a parameter holds. Numbers are 32-bit floats, as in
Unity's Shader Graph and Unreal's materials; a whole number is a float (<code>math.floor</code>, <code>math.modulo</code>).

```csharp
public enum ShaderType
```

#### Extension Methods

[ShaderTypes.Components\(ShaderType\)](MicroEngine.Shaders.ShaderTypes.md\#MicroEngine\_Shaders\_ShaderTypes\_Components\_MicroEngine\_Shaders\_ShaderType\_), 
[ShaderTypes.IsMatrix\(ShaderType\)](MicroEngine.Shaders.ShaderTypes.md\#MicroEngine\_Shaders\_ShaderTypes\_IsMatrix\_MicroEngine\_Shaders\_ShaderType\_), 
[ShaderTypes.IsNumeric\(ShaderType\)](MicroEngine.Shaders.ShaderTypes.md\#MicroEngine\_Shaders\_ShaderTypes\_IsNumeric\_MicroEngine\_Shaders\_ShaderType\_), 
[ShaderTypes.Name\(ShaderType\)](MicroEngine.Shaders.ShaderTypes.md\#MicroEngine\_Shaders\_ShaderTypes\_Name\_MicroEngine\_Shaders\_ShaderType\_)

## Fields

`Bool = 0` 

True or false: what comparisons give and branches take.



`Float = 1` 

One number.



`Float2 = 2` 

Two numbers (x, y): a texture coordinate, a position, a size.



`Float2x2 = 5` 

A 2 x 2 matrix, row by row.



`Float3 = 3` 

Three numbers (x, y, z or r, g, b): a colour without alpha, a direction.



`Float3x3 = 6` 

A 3 x 3 matrix, row by row.



`Float4 = 4` 

Four numbers (x, y, z, w or r, g, b, a): a colour with alpha.



`Float4x4 = 7` 

A 4 x 4 matrix, row by row.



`Texture2D = 8` 

A texture with the sampler it is read through (the sampler is the draw's or the material's, set in C#).

</div>

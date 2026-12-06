# Class ShaderMath

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Shaders](MicroEngine.Shaders.md)  
Assembly: MicroEngine.Shaders.dll  
Guide: [Shader graphs](../guide/shader-graphs.md)  

The node catalog as C# methods over the builder's values ([ShaderGraphBuilder](MicroEngine.Shaders.ShaderGraphBuilder.md)): each call adds one node
of [ShaderNodes](MicroEngine.Shaders.ShaderNodes.md) and returns its output. Methods over vectors take a float, float2, float3 or float4;
where a parameter is a [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md), it applies to every component.

```csharp
public static class ShaderMath
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[ShaderMath](MicroEngine.Shaders.ShaderMath.md)

## Fields

### <a id="MicroEngine_Shaders_ShaderMath_Pi"></a> Pi

pi.

```csharp
public const float Pi = 3.1415927
```

#### Field Value

 [float](https://learn.microsoft.com/dotnet/api/system.single)

### <a id="MicroEngine_Shaders_ShaderMath_Tau"></a> Tau

tau (2 pi): a full turn in radians.

```csharp
public const float Tau = 6.2831855
```

#### Field Value

 [float](https://learn.microsoft.com/dotnet/api/system.single)

## Methods

### <a id="MicroEngine_Shaders_ShaderMath_Abs__1___0_"></a> Abs<T\>\(T\)

The value without its sign.

```csharp
public static T Abs<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Acos__1___0_"></a> Acos<T\>\(T\)

The angle whose cosine is x.

```csharp
public static T Acos<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_All__1___0_"></a> All<T\>\(T\)

Whether every component of v is not zero.

```csharp
public static ShaderBool All<T>(T v) where T : struct, IShaderVector<T>
```

#### Parameters

`v` T

#### Returns

 [ShaderBool](MicroEngine.Shaders.ShaderBool.md)

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Any__1___0_"></a> Any<T\>\(T\)

Whether a component of v is not zero.

```csharp
public static ShaderBool Any<T>(T v) where T : struct, IShaderVector<T>
```

#### Parameters

`v` T

#### Returns

 [ShaderBool](MicroEngine.Shaders.ShaderBool.md)

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Asin__1___0_"></a> Asin<T\>\(T\)

The angle whose sine is x.

```csharp
public static T Asin<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Atan__1___0_"></a> Atan<T\>\(T\)

The angle whose tangent is x.

```csharp
public static T Atan<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Atan2__1___0___0_"></a> Atan2<T\>\(T, T\)

The angle of the point (x, y) in radians, from -pi to pi.

```csharp
public static T Atan2<T>(T y, T x) where T : struct, IShaderVector<T>
```

#### Parameters

`y` T

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Blend__1___0___0_MicroEngine_Shaders_ShaderFloat_System_String_"></a> Blend<T\>\(T, T, ShaderFloat, string\)

blend over base with <code class="paramref">mode</code> (one of <code>color.blend</code>'s modes), mixed in by opacity (straight colours).

```csharp
public static T Blend<T>(T @base, T blend, ShaderFloat opacity, string mode = "normal") where T : struct, IShaderVector<T>
```

#### Parameters

`base` T

`blend` T

`opacity` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`mode` [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Ceiling__1___0_"></a> Ceiling<T\>\(T\)

The smallest whole number not below x.

```csharp
public static T Ceiling<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_ChannelMixer_MicroEngine_Shaders_ShaderFloat3_MicroEngine_Shaders_ShaderFloat3_MicroEngine_Shaders_ShaderFloat3_MicroEngine_Shaders_ShaderFloat3_"></a> ChannelMixer\(ShaderFloat3, ShaderFloat3, ShaderFloat3, ShaderFloat3\)

Each output channel as a weighted sum of the input's red, green and blue.

```csharp
public static ShaderFloat3 ChannelMixer(ShaderFloat3 rgb, ShaderFloat3 red, ShaderFloat3 green, ShaderFloat3 blue)
```

#### Parameters

`rgb` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

`red` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

`green` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

`blue` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderMath_Checkerboard_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat3_MicroEngine_Shaders_ShaderFloat3_MicroEngine_Shaders_ShaderFloat2_"></a> Checkerboard\(ShaderFloat2, ShaderFloat3, ShaderFloat3, ShaderFloat2\)

Squares of colorA and colorB, frequency squares across and down.

```csharp
public static ShaderFloat3 Checkerboard(ShaderFloat2 uv, ShaderFloat3 colorA, ShaderFloat3 colorB, ShaderFloat2 frequency)
```

#### Parameters

`uv` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`colorA` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

`colorB` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

`frequency` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderMath_Clamp__1___0___0___0_"></a> Clamp<T\>\(T, T, T\)

x kept between min and max.

```csharp
public static T Clamp<T>(T x, T min, T max) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

`min` T

`max` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Clamp__1___0_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_"></a> Clamp<T\>\(T, ShaderFloat, ShaderFloat\)

x kept between min and max in every component.

```csharp
public static T Clamp<T>(T x, ShaderFloat min, ShaderFloat max) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

`min` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`max` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Contrast_MicroEngine_Shaders_ShaderFloat3_MicroEngine_Shaders_ShaderFloat_"></a> Contrast\(ShaderFloat3, ShaderFloat\)

The colour's contrast around mid grey scaled (1 unchanged).

```csharp
public static ShaderFloat3 Contrast(ShaderFloat3 rgb, ShaderFloat contrast)
```

#### Parameters

`rgb` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

`contrast` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderMath_Cos__1___0_"></a> Cos<T\>\(T\)

The cosine of an angle in radians.

```csharp
public static T Cos<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Cosh__1___0_"></a> Cosh<T\>\(T\)

cosh(x).

```csharp
public static T Cosh<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Cross_MicroEngine_Shaders_ShaderFloat3_MicroEngine_Shaders_ShaderFloat3_"></a> Cross\(ShaderFloat3, ShaderFloat3\)

a x b.

```csharp
public static ShaderFloat3 Cross(ShaderFloat3 a, ShaderFloat3 b)
```

#### Parameters

`a` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

`b` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderMath_Ddx__1___0_"></a> Ddx<T\>\(T\)

How x changes from this pixel to the next one across.

```csharp
public static T Ddx<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_DdxCoarse__1___0_"></a> DdxCoarse<T\>\(T\)

How x changes across, one value per 2×2 block of pixels. Not in web browsers ([Browser](MicroEngine.Shaders.ShaderTargets.md)).

```csharp
public static T DdxCoarse<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_DdxFine__1___0_"></a> DdxFine<T\>\(T\)

How x changes across, from this pixel's own neighbour. Not in web browsers ([Browser](MicroEngine.Shaders.ShaderTargets.md)).

```csharp
public static T DdxFine<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Ddy__1___0_"></a> Ddy<T\>\(T\)

How x changes from this pixel to the next one down.

```csharp
public static T Ddy<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_DdyCoarse__1___0_"></a> DdyCoarse<T\>\(T\)

How x changes down, one value per 2×2 block of pixels. Not in web browsers ([Browser](MicroEngine.Shaders.ShaderTargets.md)).

```csharp
public static T DdyCoarse<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_DdyFine__1___0_"></a> DdyFine<T\>\(T\)

How x changes down, from this pixel's own neighbour. Not in web browsers ([Browser](MicroEngine.Shaders.ShaderTargets.md)).

```csharp
public static T DdyFine<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Degrees__1___0_"></a> Degrees<T\>\(T\)

Radians to degrees.

```csharp
public static T Degrees<T>(T radians) where T : struct, IShaderVector<T>
```

#### Parameters

`radians` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Determinant_MicroEngine_Shaders_IShaderValue_"></a> Determinant\(IShaderValue\)

The matrix's determinant.

```csharp
public static ShaderFloat Determinant(IShaderValue m)
```

#### Parameters

`m` [IShaderValue](MicroEngine.Shaders.IShaderValue.md)

#### Returns

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderMath_Distance__1___0___0_"></a> Distance<T\>\(T, T\)

The distance between two points.

```csharp
public static ShaderFloat Distance<T>(T a, T b) where T : struct, IShaderVector<T>
```

#### Parameters

`a` T

`b` T

#### Returns

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Dither_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat2_"></a> Dither\(ShaderFloat, ShaderFloat2\)

value minus a 4 x 4 ordered-dither threshold at pixel: compare with 0 for dithered transparency.

```csharp
public static ShaderFloat Dither(ShaderFloat value, ShaderFloat2 pixel)
```

#### Parameters

`value` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`pixel` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

#### Returns

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderMath_Dot__1___0___0_"></a> Dot<T\>\(T, T\)

a . b.

```csharp
public static ShaderFloat Dot<T>(T a, T b) where T : struct, IShaderVector<T>
```

#### Parameters

`a` T

`b` T

#### Returns

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Ellipse_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_"></a> Ellipse\(ShaderFloat2, ShaderFloat, ShaderFloat\)

1 inside an ellipse centred at (0.5, 0.5) of width and height, 0 outside, antialiased.

```csharp
public static ShaderFloat Ellipse(ShaderFloat2 uv, ShaderFloat width, ShaderFloat height)
```

#### Parameters

`uv` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`width` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`height` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderMath_Exp__1___0_"></a> Exp<T\>\(T\)

e raised to x.

```csharp
public static T Exp<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Exp2__1___0_"></a> Exp2<T\>\(T\)

2 raised to x.

```csharp
public static T Exp2<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Flipbook_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_"></a> Flipbook\(ShaderFloat2, ShaderFloat, ShaderFloat, ShaderFloat\)

uv inside cell tile of a sheet of columns x rows cells, left to right and top to bottom.

```csharp
public static ShaderFloat2 Flipbook(ShaderFloat2 uv, ShaderFloat columns, ShaderFloat rows, ShaderFloat tile)
```

#### Parameters

`uv` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`columns` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`rows` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`tile` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderMath_Float2_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_"></a> Float2\(ShaderFloat, ShaderFloat\)

A float2 from two floats.

```csharp
public static ShaderFloat2 Float2(ShaderFloat x, ShaderFloat y)
```

#### Parameters

`x` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`y` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderMath_Float2x2_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat2_"></a> Float2x2\(ShaderFloat2, ShaderFloat2\)

A 2 x 2 matrix from its rows.

```csharp
public static ShaderFloat2x2 Float2x2(ShaderFloat2 row0, ShaderFloat2 row1)
```

#### Parameters

`row0` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`row1` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

#### Returns

 [ShaderFloat2x2](MicroEngine.Shaders.ShaderFloat2x2.md)

### <a id="MicroEngine_Shaders_ShaderMath_Float3_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_"></a> Float3\(ShaderFloat, ShaderFloat, ShaderFloat\)

A float3 from three floats.

```csharp
public static ShaderFloat3 Float3(ShaderFloat x, ShaderFloat y, ShaderFloat z)
```

#### Parameters

`x` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`y` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`z` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderMath_Float3_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat_"></a> Float3\(ShaderFloat2, ShaderFloat\)

A float3 from a float2 and a float.

```csharp
public static ShaderFloat3 Float3(ShaderFloat2 xy, ShaderFloat z)
```

#### Parameters

`xy` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`z` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderMath_Float3x3_MicroEngine_Shaders_ShaderFloat3_MicroEngine_Shaders_ShaderFloat3_MicroEngine_Shaders_ShaderFloat3_"></a> Float3x3\(ShaderFloat3, ShaderFloat3, ShaderFloat3\)

A 3 x 3 matrix from its rows (a colour matrix).

```csharp
public static ShaderFloat3x3 Float3x3(ShaderFloat3 row0, ShaderFloat3 row1, ShaderFloat3 row2)
```

#### Parameters

`row0` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

`row1` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

`row2` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

#### Returns

 [ShaderFloat3x3](MicroEngine.Shaders.ShaderFloat3x3.md)

### <a id="MicroEngine_Shaders_ShaderMath_Float4_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_"></a> Float4\(ShaderFloat, ShaderFloat, ShaderFloat, ShaderFloat\)

A float4 from four floats.

```csharp
public static ShaderFloat4 Float4(ShaderFloat x, ShaderFloat y, ShaderFloat z, ShaderFloat w)
```

#### Parameters

`x` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`y` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`z` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`w` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

### <a id="MicroEngine_Shaders_ShaderMath_Float4_MicroEngine_Shaders_ShaderFloat3_MicroEngine_Shaders_ShaderFloat_"></a> Float4\(ShaderFloat3, ShaderFloat\)

A float4 from a float3 and a float: a colour and its alpha.

```csharp
public static ShaderFloat4 Float4(ShaderFloat3 xyz, ShaderFloat w)
```

#### Parameters

`xyz` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

`w` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

### <a id="MicroEngine_Shaders_ShaderMath_Float4_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat2_"></a> Float4\(ShaderFloat2, ShaderFloat2\)

A float4 from two float2.

```csharp
public static ShaderFloat4 Float4(ShaderFloat2 xy, ShaderFloat2 zw)
```

#### Parameters

`xy` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`zw` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

### <a id="MicroEngine_Shaders_ShaderMath_Float4x4_MicroEngine_Shaders_ShaderFloat4_MicroEngine_Shaders_ShaderFloat4_MicroEngine_Shaders_ShaderFloat4_MicroEngine_Shaders_ShaderFloat4_"></a> Float4x4\(ShaderFloat4, ShaderFloat4, ShaderFloat4, ShaderFloat4\)

A 4 x 4 matrix from its rows.

```csharp
public static ShaderFloat4x4 Float4x4(ShaderFloat4 row0, ShaderFloat4 row1, ShaderFloat4 row2, ShaderFloat4 row3)
```

#### Parameters

`row0` [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

`row1` [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

`row2` [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

`row3` [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

#### Returns

 [ShaderFloat4x4](MicroEngine.Shaders.ShaderFloat4x4.md)

### <a id="MicroEngine_Shaders_ShaderMath_Floor__1___0_"></a> Floor<T\>\(T\)

The largest whole number not above x.

```csharp
public static T Floor<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_FractalNoise_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat_System_Int32_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_"></a> FractalNoise\(ShaderFloat2, ShaderFloat, int, ShaderFloat, ShaderFloat\)

<code class="paramref">octaves</code> (1 to 8) octaves of gradient noise added, in [0, 1].

```csharp
public static ShaderFloat FractalNoise(ShaderFloat2 uv, ShaderFloat scale, int octaves = 4, ShaderFloat lacunarity = default, ShaderFloat gain = default)
```

#### Parameters

`uv` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`scale` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`octaves` [int](https://learn.microsoft.com/dotnet/api/system.int32)

`lacunarity` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`gain` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderMath_Fraction__1___0_"></a> Fraction<T\>\(T\)

x - floor(x).

```csharp
public static T Fraction<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Fwidth__1___0_"></a> Fwidth<T\>\(T\)

abs(ddx(x)) + abs(ddy(x)): how fast x changes around the pixel.

```csharp
public static T Fwidth<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Gradient_MicroEngine_Shaders_ShaderFloat_System_String_System_Boolean_"></a> Gradient\(ShaderFloat, string, bool\)

The colour of a gradient at t (0 to 1), from 2 to 8 keys <code>"position:#rrggbbaa"</code> separated by spaces
(straight colours, positions ascending); <code class="paramref">smooth</code> false holds each key until the next.

```csharp
public static ShaderFloat4 Gradient(ShaderFloat t, string keys, bool smooth = true)
```

#### Parameters

`t` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`keys` [string](https://learn.microsoft.com/dotnet/api/system.string)

`smooth` [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

### <a id="MicroEngine_Shaders_ShaderMath_GradientNoise_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat_"></a> GradientNoise\(ShaderFloat2, ShaderFloat\)

Gradient (Perlin) noise in [0, 1] of uv * scale.

```csharp
public static ShaderFloat GradientNoise(ShaderFloat2 uv, ShaderFloat scale)
```

#### Parameters

`uv` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`scale` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderMath_HsvToRgb_MicroEngine_Shaders_ShaderFloat3_"></a> HsvToRgb\(ShaderFloat3\)

The colour of a hue (in turns), saturation and value.

```csharp
public static ShaderFloat3 HsvToRgb(ShaderFloat3 hsv)
```

#### Parameters

`hsv` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderMath_Hue_MicroEngine_Shaders_ShaderFloat3_MicroEngine_Shaders_ShaderFloat_"></a> Hue\(ShaderFloat3, ShaderFloat\)

The colour with its hue turned by offset, in turns.

```csharp
public static ShaderFloat3 Hue(ShaderFloat3 rgb, ShaderFloat offset)
```

#### Parameters

`rgb` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

`offset` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderMath_InverseLerp__1___0___0___0_"></a> InverseLerp<T\>\(T, T, T\)

Where value lies between a and b: 0 at a, 1 at b.

```csharp
public static T InverseLerp<T>(T a, T b, T value) where T : struct, IShaderVector<T>
```

#### Parameters

`a` T

`b` T

`value` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Invert_MicroEngine_Shaders_ShaderFloat4_"></a> Invert\(ShaderFloat4\)

A premultiplied colour's inverse with its alpha kept.

```csharp
public static ShaderFloat4 Invert(ShaderFloat4 color)
```

#### Parameters

`color` [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

### <a id="MicroEngine_Shaders_ShaderMath_IsInfinite_MicroEngine_Shaders_ShaderFloat_"></a> IsInfinite\(ShaderFloat\)

Whether x is infinite.

```csharp
public static ShaderBool IsInfinite(ShaderFloat x)
```

#### Parameters

`x` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderBool](MicroEngine.Shaders.ShaderBool.md)

### <a id="MicroEngine_Shaders_ShaderMath_IsNaN_MicroEngine_Shaders_ShaderFloat_"></a> IsNaN\(ShaderFloat\)

Whether x is not a number.

```csharp
public static ShaderBool IsNaN(ShaderFloat x)
```

#### Parameters

`x` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderBool](MicroEngine.Shaders.ShaderBool.md)

### <a id="MicroEngine_Shaders_ShaderMath_Length__1___0_"></a> Length<T\>\(T\)

The vector's length.

```csharp
public static ShaderFloat Length<T>(T v) where T : struct, IShaderVector<T>
```

#### Parameters

`v` T

#### Returns

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Lerp__1___0___0___0_"></a> Lerp<T\>\(T, T, T\)

a + (b - a) * t: a at t = 0, b at t = 1.

```csharp
public static T Lerp<T>(T a, T b, T t) where T : struct, IShaderVector<T>
```

#### Parameters

`a` T

`b` T

`t` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Lerp__1___0___0_MicroEngine_Shaders_ShaderFloat_"></a> Lerp<T\>\(T, T, ShaderFloat\)

a + (b - a) * t with one t for every component.

```csharp
public static T Lerp<T>(T a, T b, ShaderFloat t) where T : struct, IShaderVector<T>
```

#### Parameters

`a` T

`b` T

`t` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_LinearToSrgb_MicroEngine_Shaders_ShaderFloat3_"></a> LinearToSrgb\(ShaderFloat3\)

A colour in linear light, as sRGB images store it.

```csharp
public static ShaderFloat3 LinearToSrgb(ShaderFloat3 rgb)
```

#### Parameters

`rgb` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderMath_Log__1___0_"></a> Log<T\>\(T\)

The natural logarithm.

```csharp
public static T Log<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Log10__1___0_"></a> Log10<T\>\(T\)

The base-10 logarithm.

```csharp
public static T Log10<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Log2__1___0_"></a> Log2<T\>\(T\)

The base-2 logarithm.

```csharp
public static T Log2<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Luminance_MicroEngine_Shaders_ShaderFloat3_"></a> Luminance\(ShaderFloat3\)

How bright a colour looks (Rec. 709 weights).

```csharp
public static ShaderFloat Luminance(ShaderFloat3 rgb)
```

#### Parameters

`rgb` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

#### Returns

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderMath_Max__1___0___0_"></a> Max<T\>\(T, T\)

The larger of a and b.

```csharp
public static T Max<T>(T a, T b) where T : struct, IShaderVector<T>
```

#### Parameters

`a` T

`b` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Min__1___0___0_"></a> Min<T\>\(T, T\)

The smaller of a and b.

```csharp
public static T Min<T>(T a, T b) where T : struct, IShaderVector<T>
```

#### Parameters

`a` T

`b` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_MultiplyAdd__1___0___0___0_"></a> MultiplyAdd<T\>\(T, T, T\)

a * b + c.

```csharp
public static T MultiplyAdd<T>(T a, T b, T c) where T : struct, IShaderVector<T>
```

#### Parameters

`a` T

`b` T

`c` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Nand_MicroEngine_Shaders_ShaderBool_MicroEngine_Shaders_ShaderBool_"></a> Nand\(ShaderBool, ShaderBool\)

Not both a and b.

```csharp
public static ShaderBool Nand(ShaderBool a, ShaderBool b)
```

#### Parameters

`a` [ShaderBool](MicroEngine.Shaders.ShaderBool.md)

`b` [ShaderBool](MicroEngine.Shaders.ShaderBool.md)

#### Returns

 [ShaderBool](MicroEngine.Shaders.ShaderBool.md)

### <a id="MicroEngine_Shaders_ShaderMath_Normalize__1___0_"></a> Normalize<T\>\(T\)

The vector scaled to length 1.

```csharp
public static T Normalize<T>(T v) where T : struct, IShaderVector<T>
```

#### Parameters

`v` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_OneMinus__1___0_"></a> OneMinus<T\>\(T\)

1 - x.

```csharp
public static T OneMinus<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Pixelate_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat2_"></a> Pixelate\(ShaderFloat2, ShaderFloat2\)

uv snapped to the centres of a grid of resolution cells.

```csharp
public static ShaderFloat2 Pixelate(ShaderFloat2 uv, ShaderFloat2 resolution)
```

#### Parameters

`uv` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`resolution` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

#### Returns

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderMath_Polar_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_"></a> Polar\(ShaderFloat2, ShaderFloat2, ShaderFloat, ShaderFloat\)

(distance from center x 2 x radialScale, angle in turns x lengthScale).

```csharp
public static ShaderFloat2 Polar(ShaderFloat2 uv, ShaderFloat2 center, ShaderFloat radialScale, ShaderFloat lengthScale)
```

#### Parameters

`uv` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`center` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`radialScale` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`lengthScale` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderMath_Polygon_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_"></a> Polygon\(ShaderFloat2, ShaderFloat, ShaderFloat, ShaderFloat\)

1 inside a centred regular polygon of sides sides, 0 outside, antialiased.

```csharp
public static ShaderFloat Polygon(ShaderFloat2 uv, ShaderFloat sides, ShaderFloat width, ShaderFloat height)
```

#### Parameters

`uv` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`sides` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`width` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`height` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderMath_Posterize__1___0_MicroEngine_Shaders_ShaderFloat_"></a> Posterize<T\>\(T, ShaderFloat\)

x rounded down to steps levels per unit.

```csharp
public static T Posterize<T>(T x, ShaderFloat steps) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

`steps` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Pow__1___0___0_"></a> Pow<T\>\(T, T\)

x raised to y (x must not be negative).

```csharp
public static T Pow<T>(T x, T y) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

`y` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Pow__1___0_MicroEngine_Shaders_ShaderFloat_"></a> Pow<T\>\(T, ShaderFloat\)

x raised to y in every component.

```csharp
public static T Pow<T>(T x, ShaderFloat y) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

`y` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Premultiply_MicroEngine_Shaders_ShaderFloat4_"></a> Premultiply\(ShaderFloat4\)

A straight colour premultiplied by its alpha, as the renderer draws colours.

```csharp
public static ShaderFloat4 Premultiply(ShaderFloat4 color)
```

#### Parameters

`color` [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

### <a id="MicroEngine_Shaders_ShaderMath_Project__1___0___0_"></a> Project<T\>\(T, T\)

The part of a along b.

```csharp
public static T Project<T>(T a, T b) where T : struct, IShaderVector<T>
```

#### Parameters

`a` T

`b` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_RadialShear_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat2_"></a> RadialShear\(ShaderFloat2, ShaderFloat2, ShaderFloat2, ShaderFloat2\)

A swirl that grows with the square of the distance from center.

```csharp
public static ShaderFloat2 RadialShear(ShaderFloat2 uv, ShaderFloat2 center, ShaderFloat2 strength, ShaderFloat2 offset = default)
```

#### Parameters

`uv` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`center` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`strength` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`offset` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

#### Returns

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderMath_Radians__1___0_"></a> Radians<T\>\(T\)

Degrees to radians.

```csharp
public static T Radians<T>(T degrees) where T : struct, IShaderVector<T>
```

#### Parameters

`degrees` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Random_MicroEngine_Shaders_ShaderFloat2_"></a> Random\(ShaderFloat2\)

A pseudo-random number in [0, 1) for each seed.

```csharp
public static ShaderFloat Random(ShaderFloat2 seed)
```

#### Parameters

`seed` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

#### Returns

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderMath_Random_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_"></a> Random\(ShaderFloat2, ShaderFloat, ShaderFloat\)

A pseudo-random number between min and max for each seed.

```csharp
public static ShaderFloat Random(ShaderFloat2 seed, ShaderFloat min, ShaderFloat max)
```

#### Parameters

`seed` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`min` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`max` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderMath_Reciprocal__1___0_"></a> Reciprocal<T\>\(T\)

1 / x.

```csharp
public static T Reciprocal<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_ReciprocalSqrt__1___0_"></a> ReciprocalSqrt<T\>\(T\)

1 / sqrt(x).

```csharp
public static T ReciprocalSqrt<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Rectangle_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_"></a> Rectangle\(ShaderFloat2, ShaderFloat, ShaderFloat\)

1 inside a centred rectangle of width and height, 0 outside, antialiased.

```csharp
public static ShaderFloat Rectangle(ShaderFloat2 uv, ShaderFloat width, ShaderFloat height)
```

#### Parameters

`uv` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`width` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`height` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderMath_Reflect__1___0___0_"></a> Reflect<T\>\(T, T\)

v reflected about a surface whose normal is normal (of length 1).

```csharp
public static T Reflect<T>(T v, T normal) where T : struct, IShaderVector<T>
```

#### Parameters

`v` T

`normal` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Refract__1___0___0_MicroEngine_Shaders_ShaderFloat_"></a> Refract<T\>\(T, T, ShaderFloat\)

v bent through a surface whose normal is normal, by the ratio of refraction indices eta.

```csharp
public static T Refract<T>(T v, T normal, ShaderFloat eta) where T : struct, IShaderVector<T>
```

#### Parameters

`v` T

`normal` T

`eta` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Reject__1___0___0_"></a> Reject<T\>\(T, T\)

The part of a across b.

```csharp
public static T Reject<T>(T a, T b) where T : struct, IShaderVector<T>
```

#### Parameters

`a` T

`b` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Remap__1___0___0___0___0___0_"></a> Remap<T\>\(T, T, T, T, T\)

x moved from the range [inMin, inMax] to [outMin, outMax].

```csharp
public static T Remap<T>(T x, T inMin, T inMax, T outMin, T outMax) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

`inMin` T

`inMax` T

`outMin` T

`outMax` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_ReplaceColor_MicroEngine_Shaders_ShaderFloat3_MicroEngine_Shaders_ShaderFloat3_MicroEngine_Shaders_ShaderFloat3_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_"></a> ReplaceColor\(ShaderFloat3, ShaderFloat3, ShaderFloat3, ShaderFloat, ShaderFloat\)

Colours within range of from become to, blending over fuzziness.

```csharp
public static ShaderFloat3 ReplaceColor(ShaderFloat3 rgb, ShaderFloat3 from, ShaderFloat3 to, ShaderFloat range, ShaderFloat fuzziness)
```

#### Parameters

`rgb` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

`from` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

`to` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

`range` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`fuzziness` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderMath_RgbToHsv_MicroEngine_Shaders_ShaderFloat3_"></a> RgbToHsv\(ShaderFloat3\)

Hue (in turns), saturation and value of a straight colour.

```csharp
public static ShaderFloat3 RgbToHsv(ShaderFloat3 rgb)
```

#### Parameters

`rgb` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderMath_Rotate_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat_"></a> Rotate\(ShaderFloat2, ShaderFloat2, ShaderFloat\)

uv turned about center by angle, in radians.

```csharp
public static ShaderFloat2 Rotate(ShaderFloat2 uv, ShaderFloat2 center, ShaderFloat angle)
```

#### Parameters

`uv` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`center` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`angle` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderMath_Round__1___0_"></a> Round<T\>\(T\)

The nearest whole number.

```csharp
public static T Round<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_RoundedRectangle_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_"></a> RoundedRectangle\(ShaderFloat2, ShaderFloat, ShaderFloat, ShaderFloat\)

1 inside a centred rectangle with corners of radius, 0 outside, antialiased.

```csharp
public static ShaderFloat RoundedRectangle(ShaderFloat2 uv, ShaderFloat width, ShaderFloat height, ShaderFloat radius)
```

#### Parameters

`uv` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`width` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`height` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`radius` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderMath_Saturate__1___0_"></a> Saturate<T\>\(T\)

x clamped to [0, 1].

```csharp
public static T Saturate<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Saturation_MicroEngine_Shaders_ShaderFloat3_MicroEngine_Shaders_ShaderFloat_"></a> Saturation\(ShaderFloat3, ShaderFloat\)

The colour with its saturation scaled (0 grey, 1 unchanged).

```csharp
public static ShaderFloat3 Saturation(ShaderFloat3 rgb, ShaderFloat saturation)
```

#### Parameters

`rgb` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

`saturation` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderMath_Select__1_MicroEngine_Shaders_ShaderBool___0___0_"></a> Select<T\>\(ShaderBool, T, T\)

<code class="paramref">whenTrue</code> where <code class="paramref">predicate</code> holds, else <code class="paramref">whenFalse</code>.

```csharp
public static T Select<T>(ShaderBool predicate, T whenTrue, T whenFalse) where T : struct, IShaderValue<T>
```

#### Parameters

`predicate` [ShaderBool](MicroEngine.Shaders.ShaderBool.md)

`whenTrue` T

`whenFalse` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Sign__1___0_"></a> Sign<T\>\(T\)

-1, 0 or 1.

```csharp
public static T Sign<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Sin__1___0_"></a> Sin<T\>\(T\)

The sine of an angle in radians.

```csharp
public static T Sin<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Sinh__1___0_"></a> Sinh<T\>\(T\)

sinh(x).

```csharp
public static T Sinh<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Smoothstep__1___0___0___0_"></a> Smoothstep<T\>\(T, T, T\)

0 below edge0, 1 above edge1, a smooth curve between.

```csharp
public static T Smoothstep<T>(T edge0, T edge1, T x) where T : struct, IShaderVector<T>
```

#### Parameters

`edge0` T

`edge1` T

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Smoothstep__1_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat___0_"></a> Smoothstep<T\>\(ShaderFloat, ShaderFloat, T\)

0 below edge0, 1 above edge1, a smooth curve between, in every component.

```csharp
public static T Smoothstep<T>(ShaderFloat edge0, ShaderFloat edge1, T x) where T : struct, IShaderVector<T>
```

#### Parameters

`edge0` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`edge1` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Spherize_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat2_"></a> Spherize\(ShaderFloat2, ShaderFloat2, ShaderFloat2, ShaderFloat2\)

A fisheye bulge around center.

```csharp
public static ShaderFloat2 Spherize(ShaderFloat2 uv, ShaderFloat2 center, ShaderFloat2 strength, ShaderFloat2 offset = default)
```

#### Parameters

`uv` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`center` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`strength` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`offset` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

#### Returns

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderMath_Sqrt__1___0_"></a> Sqrt<T\>\(T\)

The square root.

```csharp
public static T Sqrt<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Square__1___0_"></a> Square<T\>\(T\)

x * x.

```csharp
public static T Square<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_SrgbToLinear_MicroEngine_Shaders_ShaderFloat3_"></a> SrgbToLinear\(ShaderFloat3\)

A colour as stored in sRGB images, in linear light.

```csharp
public static ShaderFloat3 SrgbToLinear(ShaderFloat3 rgb)
```

#### Parameters

`rgb` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

### <a id="MicroEngine_Shaders_ShaderMath_Step__1___0___0_"></a> Step<T\>\(T, T\)

1 where x is at least edge, else 0.

```csharp
public static T Step<T>(T edge, T x) where T : struct, IShaderVector<T>
```

#### Parameters

`edge` T

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Step__1_MicroEngine_Shaders_ShaderFloat___0_"></a> Step<T\>\(ShaderFloat, T\)

1 where x is at least edge, else 0, in every component.

```csharp
public static T Step<T>(ShaderFloat edge, T x) where T : struct, IShaderVector<T>
```

#### Parameters

`edge` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Swizzle__1_MicroEngine_Shaders_IShaderValue_System_String_"></a> Swizzle<T\>\(IShaderValue, string\)

Components of <code class="paramref">v</code> picked and reordered by <code class="paramref">mask</code> (1 to 4 of x, y, z, w or r, g, b, a).

```csharp
public static T Swizzle<T>(IShaderValue v, string mask) where T : struct, IShaderValue<T>
```

#### Parameters

`v` [IShaderValue](MicroEngine.Shaders.IShaderValue.md)

`mask` [string](https://learn.microsoft.com/dotnet/api/system.string)

#### Returns

 T

#### Type Parameters

`T` 

The result: its size is the mask's length.

### <a id="MicroEngine_Shaders_ShaderMath_Tan__1___0_"></a> Tan<T\>\(T\)

The tangent of an angle in radians.

```csharp
public static T Tan<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Tanh__1___0_"></a> Tanh<T\>\(T\)

tanh(x).

```csharp
public static T Tanh<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_TilingOffset_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat2_"></a> TilingOffset\(ShaderFloat2, ShaderFloat2, ShaderFloat2\)

uv * tiling + offset: repeats and moves a texture.

```csharp
public static ShaderFloat2 TilingOffset(ShaderFloat2 uv, ShaderFloat2 tiling, ShaderFloat2 offset)
```

#### Parameters

`uv` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`tiling` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`offset` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

#### Returns

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderMath_Transpose__1___0_"></a> Transpose<T\>\(T\)

The matrix with rows and columns swapped.

```csharp
public static T Transpose<T>(T m) where T : struct, IShaderValue<T>
```

#### Parameters

`m` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Truncate__1___0_"></a> Truncate<T\>\(T\)

The whole part, towards zero.

```csharp
public static T Truncate<T>(T x) where T : struct, IShaderVector<T>
```

#### Parameters

`x` T

#### Returns

 T

#### Type Parameters

`T` 

### <a id="MicroEngine_Shaders_ShaderMath_Twirl_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat2_"></a> Twirl\(ShaderFloat2, ShaderFloat2, ShaderFloat, ShaderFloat2\)

A whirl around center, stronger with distance.

```csharp
public static ShaderFloat2 Twirl(ShaderFloat2 uv, ShaderFloat2 center, ShaderFloat strength, ShaderFloat2 offset = default)
```

#### Parameters

`uv` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`center` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`strength` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`offset` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

#### Returns

 [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

### <a id="MicroEngine_Shaders_ShaderMath_Unpremultiply_MicroEngine_Shaders_ShaderFloat4_"></a> Unpremultiply\(ShaderFloat4\)

A premultiplied colour as a straight one (black where alpha is 0).

```csharp
public static ShaderFloat4 Unpremultiply(ShaderFloat4 color)
```

#### Parameters

`color` [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

#### Returns

 [ShaderFloat4](MicroEngine.Shaders.ShaderFloat4.md)

### <a id="MicroEngine_Shaders_ShaderMath_ValueNoise_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat_"></a> ValueNoise\(ShaderFloat2, ShaderFloat\)

Value noise in [0, 1] of uv * scale.

```csharp
public static ShaderFloat ValueNoise(ShaderFloat2 uv, ShaderFloat scale)
```

#### Parameters

`uv` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`scale` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

### <a id="MicroEngine_Shaders_ShaderMath_Voronoi_MicroEngine_Shaders_ShaderFloat2_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_"></a> Voronoi\(ShaderFloat2, ShaderFloat, ShaderFloat\)

Voronoi cells around random points: the distance to the nearest point, and a random value per cell.

```csharp
public static (ShaderFloat Distance, ShaderFloat Cells) Voronoi(ShaderFloat2 uv, ShaderFloat angleOffset, ShaderFloat density)
```

#### Parameters

`uv` [ShaderFloat2](MicroEngine.Shaders.ShaderFloat2.md)

`angleOffset` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`density` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 \([ShaderFloat](MicroEngine.Shaders.ShaderFloat.md) [Distance](https://learn.microsoft.com/dotnet/api/system.valuetuple\-microengine.shaders.shaderfloat,microengine.shaders.shaderfloat\-.distance), [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md) [Cells](https://learn.microsoft.com/dotnet/api/system.valuetuple\-microengine.shaders.shaderfloat,microengine.shaders.shaderfloat\-.cells)\)

### <a id="MicroEngine_Shaders_ShaderMath_WhiteBalance_MicroEngine_Shaders_ShaderFloat3_MicroEngine_Shaders_ShaderFloat_MicroEngine_Shaders_ShaderFloat_"></a> WhiteBalance\(ShaderFloat3, ShaderFloat, ShaderFloat\)

The colour as if lit warmer or cooler (temperature) and greener or more magenta (tint), each from -1 to 1.

```csharp
public static ShaderFloat3 WhiteBalance(ShaderFloat3 rgb, ShaderFloat temperature, ShaderFloat tint)
```

#### Parameters

`rgb` [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

`temperature` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

`tint` [ShaderFloat](MicroEngine.Shaders.ShaderFloat.md)

#### Returns

 [ShaderFloat3](MicroEngine.Shaders.ShaderFloat3.md)

</div>

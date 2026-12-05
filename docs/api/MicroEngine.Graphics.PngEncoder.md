# Class PngEncoder

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Graphics](MicroEngine.Graphics.md)  
Assembly: MicroEngine.Graphics2D.dll  
Guide: [Graphics](../manual/rendering.md)  

Writes 8-bit RGBA PNG files (no filtering), for backends that read frames back as raw pixels.

```csharp
public static class PngEncoder
```

#### Inheritance

[object](https://learn.microsoft.com/dotnet/api/system.object) ← 
[PngEncoder](MicroEngine.Graphics.PngEncoder.md)

## Remarks

The file depends only on the pixels: the encoder compresses with code of its own (one block of the fixed codes of
the deflate format, repeats of the pixel to the left, the row above and earlier bytes of the same hash), never with
the runtime's compression library, whose output can change with its version, the processor and, in browsers,
from one run to the next. So the same frame is the same file on every run and platform, and scripted captures can
be compared byte for byte.

## Methods

### <a id="MicroEngine_Graphics_PngEncoder_Encode_System_ReadOnlySpan_System_Byte__System_Int32_System_Int32_System_Int32_"></a> Encode\(ReadOnlySpan<byte\>, int, int, int\)

Encodes <code class="paramref">rgba</code> (width × height × 4 bytes, rows top to bottom), each pixel repeated <code class="paramref">scale</code> times in both directions.

```csharp
public static byte[] Encode(ReadOnlySpan<byte> rgba, int width, int height, int scale = 1)
```

#### Parameters

`rgba` [ReadOnlySpan](https://learn.microsoft.com/dotnet/api/system.readonlyspan\-1)<[byte](https://learn.microsoft.com/dotnet/api/system.byte)\>

`width` [int](https://learn.microsoft.com/dotnet/api/system.int32)

`height` [int](https://learn.microsoft.com/dotnet/api/system.int32)

`scale` [int](https://learn.microsoft.com/dotnet/api/system.int32)

#### Returns

 [byte](https://learn.microsoft.com/dotnet/api/system.byte)\[\]

</div>

// SDL's macros and inline functions that compute values, written in C# by hand. The generator cannot bind them: a
// macro has no symbol, and an inline function is compiled into its caller. Each one is checked against what a C
// program built from the same headers computes (natives/sdl/native.json, bindings.checks; `natives values sdl`).

using System;
using System.Buffers.Binary;
using System.Numerics;

namespace MicroEngine.Native.SDL3;

public static unsafe partial class SDL
{
    // SDL_stdinc.h

    public const long SDL_MAX_SINT64 = long.MaxValue;
    public const long SDL_MIN_SINT64 = long.MinValue;
    public const ulong SDL_MAX_UINT64 = ulong.MaxValue;
    public const long SDL_MAX_TIME = long.MaxValue;
    public const long SDL_MIN_TIME = long.MinValue;

    public static uint SDL_FOURCC(byte a, byte b, byte c, byte d) => (uint)a | (uint)b << 8 | (uint)c << 16 | (uint)d << 24;

    public static bool SDL_size_mul_check_overflow(nuint a, nuint b, nuint* ret)
    {
        if (a != 0 && b > nuint.MaxValue / a) return false;
        *ret = a * b;
        return true;
    }

    public static bool SDL_size_mul_check_overflow_builtin(nuint a, nuint b, nuint* ret) => SDL_size_mul_check_overflow(a, b, ret);

    public static bool SDL_size_add_check_overflow(nuint a, nuint b, nuint* ret)
    {
        if (b > nuint.MaxValue - a) return false;
        *ret = a + b;
        return true;
    }

    public static bool SDL_size_add_check_overflow_builtin(nuint a, nuint b, nuint* ret) => SDL_size_add_check_overflow(a, b, ret);

    // SDL_bits.h

    public static int SDL_MostSignificantBitIndex32(uint x) => x == 0 ? -1 : BitOperations.Log2(x);

    public static bool SDL_HasExactlyOneBitSet32(uint x) => x != 0 && (x & (x - 1)) == 0;

    // SDL_endian.h

    public static ushort SDL_Swap16(ushort x) => BinaryPrimitives.ReverseEndianness(x);
    public static uint SDL_Swap32(uint x) => BinaryPrimitives.ReverseEndianness(x);
    public static ulong SDL_Swap64(ulong x) => BinaryPrimitives.ReverseEndianness(x);
    public static float SDL_SwapFloat(float x) => BitConverter.UInt32BitsToSingle(SDL_Swap32(BitConverter.SingleToUInt32Bits(x)));

    public static ushort SDL_Swap16LE(ushort x) => BitConverter.IsLittleEndian ? x : SDL_Swap16(x);
    public static uint SDL_Swap32LE(uint x) => BitConverter.IsLittleEndian ? x : SDL_Swap32(x);
    public static ulong SDL_Swap64LE(ulong x) => BitConverter.IsLittleEndian ? x : SDL_Swap64(x);
    public static float SDL_SwapFloatLE(float x) => BitConverter.IsLittleEndian ? x : SDL_SwapFloat(x);
    public static ushort SDL_Swap16BE(ushort x) => BitConverter.IsLittleEndian ? SDL_Swap16(x) : x;
    public static uint SDL_Swap32BE(uint x) => BitConverter.IsLittleEndian ? SDL_Swap32(x) : x;
    public static ulong SDL_Swap64BE(ulong x) => BitConverter.IsLittleEndian ? SDL_Swap64(x) : x;
    public static float SDL_SwapFloatBE(float x) => BitConverter.IsLittleEndian ? SDL_SwapFloat(x) : x;

    // SDL_audio.h

    public static SDL_AudioFormat SDL_DEFINE_AUDIO_FORMAT(uint signed, uint bigEndian, uint flt, uint size) =>
        (SDL_AudioFormat)((signed & 0xFFFF) << 15 | (bigEndian & 0xFFFF) << 12 | (flt & 0xFFFF) << 8 | (size & SDL_AUDIO_MASK_BITSIZE));

    public static uint SDL_AUDIO_BITSIZE(SDL_AudioFormat x) => (uint)x & SDL_AUDIO_MASK_BITSIZE;
    public static uint SDL_AUDIO_BYTESIZE(SDL_AudioFormat x) => SDL_AUDIO_BITSIZE(x) / 8;
    public static bool SDL_AUDIO_ISFLOAT(SDL_AudioFormat x) => ((uint)x & SDL_AUDIO_MASK_FLOAT) != 0;
    public static bool SDL_AUDIO_ISBIGENDIAN(SDL_AudioFormat x) => ((uint)x & SDL_AUDIO_MASK_BIG_ENDIAN) != 0;
    public static bool SDL_AUDIO_ISLITTLEENDIAN(SDL_AudioFormat x) => !SDL_AUDIO_ISBIGENDIAN(x);
    public static bool SDL_AUDIO_ISSIGNED(SDL_AudioFormat x) => ((uint)x & SDL_AUDIO_MASK_SIGNED) != 0;
    public static bool SDL_AUDIO_ISINT(SDL_AudioFormat x) => !SDL_AUDIO_ISFLOAT(x);
    public static bool SDL_AUDIO_ISUNSIGNED(SDL_AudioFormat x) => !SDL_AUDIO_ISSIGNED(x);
    public static uint SDL_AUDIO_FRAMESIZE(SDL_AudioSpec x) => SDL_AUDIO_BYTESIZE(x.format) * (uint)x.channels;

    // SDL_pixels.h

    public static SDL_PixelFormat SDL_DEFINE_PIXELFOURCC(byte a, byte b, byte c, byte d) => (SDL_PixelFormat)SDL_FOURCC(a, b, c, d);

    public static SDL_PixelFormat SDL_DEFINE_PIXELFORMAT(uint type, uint order, uint layout, uint bits, uint bytes) =>
        (SDL_PixelFormat)(1u << 28 | type << 24 | order << 20 | layout << 16 | bits << 8 | bytes);

    public static uint SDL_PIXELFLAG(SDL_PixelFormat format) => (uint)format >> 28 & 0x0F;
    public static SDL_PixelType SDL_PIXELTYPE(SDL_PixelFormat format) => (SDL_PixelType)((uint)format >> 24 & 0x0F);
    public static uint SDL_PIXELORDER(SDL_PixelFormat format) => (uint)format >> 20 & 0x0F;
    public static SDL_PackedLayout SDL_PIXELLAYOUT(SDL_PixelFormat format) => (SDL_PackedLayout)((uint)format >> 16 & 0x0F);

    public static bool SDL_ISPIXELFORMAT_FOURCC(SDL_PixelFormat format) => format != 0 && SDL_PIXELFLAG(format) != 1;

    public static int SDL_BITSPERPIXEL(SDL_PixelFormat format) => SDL_ISPIXELFORMAT_FOURCC(format) ? 0 : (int)((uint)format >> 8 & 0xFF);

    public static int SDL_BYTESPERPIXEL(SDL_PixelFormat format) => SDL_ISPIXELFORMAT_FOURCC(format)
        ? format is SDL_PixelFormat.SDL_PIXELFORMAT_YUY2 or SDL_PixelFormat.SDL_PIXELFORMAT_UYVY or SDL_PixelFormat.SDL_PIXELFORMAT_YVYU or SDL_PixelFormat.SDL_PIXELFORMAT_P010 ? 2 : 1
        : (int)((uint)format & 0xFF);

    public static bool SDL_ISPIXELFORMAT_INDEXED(SDL_PixelFormat format) => !SDL_ISPIXELFORMAT_FOURCC(format) && SDL_PIXELTYPE(format)
        is SDL_PixelType.SDL_PIXELTYPE_INDEX1 or SDL_PixelType.SDL_PIXELTYPE_INDEX2 or SDL_PixelType.SDL_PIXELTYPE_INDEX4 or SDL_PixelType.SDL_PIXELTYPE_INDEX8;

    public static bool SDL_ISPIXELFORMAT_PACKED(SDL_PixelFormat format) => !SDL_ISPIXELFORMAT_FOURCC(format) && SDL_PIXELTYPE(format)
        is SDL_PixelType.SDL_PIXELTYPE_PACKED8 or SDL_PixelType.SDL_PIXELTYPE_PACKED16 or SDL_PixelType.SDL_PIXELTYPE_PACKED32;

    public static bool SDL_ISPIXELFORMAT_ARRAY(SDL_PixelFormat format) => !SDL_ISPIXELFORMAT_FOURCC(format) && SDL_PIXELTYPE(format)
        is SDL_PixelType.SDL_PIXELTYPE_ARRAYU8 or SDL_PixelType.SDL_PIXELTYPE_ARRAYU16 or SDL_PixelType.SDL_PIXELTYPE_ARRAYU32
        or SDL_PixelType.SDL_PIXELTYPE_ARRAYF16 or SDL_PixelType.SDL_PIXELTYPE_ARRAYF32;

    public static bool SDL_ISPIXELFORMAT_10BIT(SDL_PixelFormat format) => !SDL_ISPIXELFORMAT_FOURCC(format)
        && SDL_PIXELTYPE(format) == SDL_PixelType.SDL_PIXELTYPE_PACKED32 && SDL_PIXELLAYOUT(format) == SDL_PackedLayout.SDL_PACKEDLAYOUT_2101010;

    public static bool SDL_ISPIXELFORMAT_FLOAT(SDL_PixelFormat format) => !SDL_ISPIXELFORMAT_FOURCC(format)
        && SDL_PIXELTYPE(format) is SDL_PixelType.SDL_PIXELTYPE_ARRAYF16 or SDL_PixelType.SDL_PIXELTYPE_ARRAYF32;

    public static bool SDL_ISPIXELFORMAT_ALPHA(SDL_PixelFormat format) =>
        SDL_ISPIXELFORMAT_PACKED(format) && (SDL_PackedOrder)SDL_PIXELORDER(format)
            is SDL_PackedOrder.SDL_PACKEDORDER_ARGB or SDL_PackedOrder.SDL_PACKEDORDER_RGBA or SDL_PackedOrder.SDL_PACKEDORDER_ABGR or SDL_PackedOrder.SDL_PACKEDORDER_BGRA
        || SDL_ISPIXELFORMAT_ARRAY(format) && (SDL_ArrayOrder)SDL_PIXELORDER(format)
            is SDL_ArrayOrder.SDL_ARRAYORDER_ARGB or SDL_ArrayOrder.SDL_ARRAYORDER_RGBA or SDL_ArrayOrder.SDL_ARRAYORDER_ABGR or SDL_ArrayOrder.SDL_ARRAYORDER_BGRA;

    public static SDL_Colorspace SDL_DEFINE_COLORSPACE(uint type, uint range, uint primaries, uint transfer, uint matrix, uint chroma) =>
        (SDL_Colorspace)(type << 28 | range << 24 | chroma << 20 | primaries << 10 | transfer << 5 | matrix);

    public static SDL_ColorType SDL_COLORSPACETYPE(SDL_Colorspace cspace) => (SDL_ColorType)((uint)cspace >> 28 & 0x0F);
    public static SDL_ColorRange SDL_COLORSPACERANGE(SDL_Colorspace cspace) => (SDL_ColorRange)((uint)cspace >> 24 & 0x0F);
    public static SDL_ChromaLocation SDL_COLORSPACECHROMA(SDL_Colorspace cspace) => (SDL_ChromaLocation)((uint)cspace >> 20 & 0x0F);
    public static SDL_ColorPrimaries SDL_COLORSPACEPRIMARIES(SDL_Colorspace cspace) => (SDL_ColorPrimaries)((uint)cspace >> 10 & 0x1F);
    public static SDL_TransferCharacteristics SDL_COLORSPACETRANSFER(SDL_Colorspace cspace) => (SDL_TransferCharacteristics)((uint)cspace >> 5 & 0x1F);
    public static SDL_MatrixCoefficients SDL_COLORSPACEMATRIX(SDL_Colorspace cspace) => (SDL_MatrixCoefficients)((uint)cspace & 0x1F);

    public static bool SDL_ISCOLORSPACE_MATRIX_BT601(SDL_Colorspace cspace) => SDL_COLORSPACEMATRIX(cspace)
        is SDL_MatrixCoefficients.SDL_MATRIX_COEFFICIENTS_BT601 or SDL_MatrixCoefficients.SDL_MATRIX_COEFFICIENTS_BT470BG;
    public static bool SDL_ISCOLORSPACE_MATRIX_BT709(SDL_Colorspace cspace) => SDL_COLORSPACEMATRIX(cspace) == SDL_MatrixCoefficients.SDL_MATRIX_COEFFICIENTS_BT709;
    public static bool SDL_ISCOLORSPACE_MATRIX_BT2020_NCL(SDL_Colorspace cspace) => SDL_COLORSPACEMATRIX(cspace) == SDL_MatrixCoefficients.SDL_MATRIX_COEFFICIENTS_BT2020_NCL;
    public static bool SDL_ISCOLORSPACE_LIMITED_RANGE(SDL_Colorspace cspace) => SDL_COLORSPACERANGE(cspace) != SDL_ColorRange.SDL_COLOR_RANGE_FULL;
    public static bool SDL_ISCOLORSPACE_FULL_RANGE(SDL_Colorspace cspace) => SDL_COLORSPACERANGE(cspace) == SDL_ColorRange.SDL_COLOR_RANGE_FULL;

    // SDL_rect.h

    public static void SDL_RectToFRect(SDL_Rect* rect, SDL_FRect* frect)
    {
        frect->x = rect->x;
        frect->y = rect->y;
        frect->w = rect->w;
        frect->h = rect->h;
    }

    public static bool SDL_PointInRect(SDL_Point* p, SDL_Rect* r) =>
        p != null && r != null && p->x >= r->x && p->x < r->x + r->w && p->y >= r->y && p->y < r->y + r->h;

    public static bool SDL_RectEmpty(SDL_Rect* r) => r == null || r->w <= 0 || r->h <= 0;

    public static bool SDL_RectsEqual(SDL_Rect* a, SDL_Rect* b) =>
        a != null && b != null && a->x == b->x && a->y == b->y && a->w == b->w && a->h == b->h;

    public static bool SDL_PointInRectFloat(SDL_FPoint* p, SDL_FRect* r) =>
        p != null && r != null && p->x >= r->x && p->x <= r->x + r->w && p->y >= r->y && p->y <= r->y + r->h;

    public static bool SDL_RectEmptyFloat(SDL_FRect* r) => r == null || r->w < 0.0f || r->h < 0.0f;

    public static bool SDL_RectsEqualEpsilon(SDL_FRect* a, SDL_FRect* b, float epsilon) =>
        a != null && b != null && (a == b || MathF.Abs(a->x - b->x) <= epsilon && MathF.Abs(a->y - b->y) <= epsilon
            && MathF.Abs(a->w - b->w) <= epsilon && MathF.Abs(a->h - b->h) <= epsilon);

    public static bool SDL_RectsEqualFloat(SDL_FRect* a, SDL_FRect* b) => SDL_RectsEqualEpsilon(a, b, SDL_FLT_EPSILON);

    // SDL_keycode.h, SDL_mouse.h, SDL_surface.h

    public static uint SDL_SCANCODE_TO_KEYCODE(SDL_Scancode x) => (uint)x | SDLK_SCANCODE_MASK;

    public static uint SDL_BUTTON_MASK(int x) => 1u << (x - 1);

    public static bool SDL_MUSTLOCK(SDL_Surface* s) => (s->flags & SDL_SURFACE_LOCK_NEEDED) == SDL_SURFACE_LOCK_NEEDED;

    // SDL_timer.h

    public static ulong SDL_SECONDS_TO_NS(ulong s) => s * SDL_NS_PER_SECOND;
    public static ulong SDL_NS_TO_SECONDS(ulong ns) => ns / SDL_NS_PER_SECOND;
    public static ulong SDL_MS_TO_NS(ulong ms) => ms * SDL_NS_PER_MS;
    public static ulong SDL_NS_TO_MS(ulong ns) => ns / SDL_NS_PER_MS;
    public static ulong SDL_US_TO_NS(ulong us) => us * SDL_NS_PER_US;
    public static ulong SDL_NS_TO_US(ulong ns) => ns / SDL_NS_PER_US;

    // SDL_version.h

    public static int SDL_VERSIONNUM(int major, int minor, int patch) => major * 1000000 + minor * 1000 + patch;
    public static int SDL_VERSIONNUM_MAJOR(int version) => version / 1000000;
    public static int SDL_VERSIONNUM_MINOR(int version) => version / 1000 % 1000;
    public static int SDL_VERSIONNUM_MICRO(int version) => version % 1000;
    public static bool SDL_VERSION_ATLEAST(int x, int y, int z) => SDL_VERSION >= SDL_VERSIONNUM(x, y, z);

    // SDL_video.h

    public static int SDL_WINDOWPOS_UNDEFINED_DISPLAY(int x) => unchecked((int)(SDL_WINDOWPOS_UNDEFINED_MASK | (uint)x));
    public static int SDL_WINDOWPOS_CENTERED_DISPLAY(int x) => unchecked((int)(SDL_WINDOWPOS_CENTERED_MASK | (uint)x));
    public static bool SDL_WINDOWPOS_ISUNDEFINED(int x) => ((uint)x & 0xFFFF0000) == SDL_WINDOWPOS_UNDEFINED_MASK;
    public static bool SDL_WINDOWPOS_ISCENTERED(int x) => ((uint)x & 0xFFFF0000) == SDL_WINDOWPOS_CENTERED_MASK;
}

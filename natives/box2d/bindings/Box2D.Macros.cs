// Box2D's macros that compute values and that the generator cannot bind once for every runtime, written in C# by
// hand. Each one is checked against what a C program built from the same headers computes (natives/box2d/native.json,
// bindings.checks; `natives values box2d`).

namespace MicroEngine.Native.Box2D;

public static unsafe partial class Box2D
{
    // types.h: UINT64_MAX, whose C type is unsigned long on LP64 runtimes and unsigned long long elsewhere.
    public const ulong B2_DEFAULT_MASK_BITS = ulong.MaxValue;
}

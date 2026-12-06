# MicroEngine.Native.SDL3

C# bindings of [SDL 3](https://github.com/libsdl-org/SDL), generated from its headers for
[MicroEngine](https://github.com/NastMz/MicroEngine): every declaration of SDL's API that .NET can call, in the
namespace `MicroEngine.Native.SDL3` (class `SDL`), with the C macros ported by hand. Strings are UTF-8 pointers
(`"text\0"u8` under `fixed`, `Marshal.PtrToStringUTF8`), and strings SDL hands over are freed with `SDL_free`.

The package depends on `MicroEngine.Native.SDL3.Desktop` (SDL for Windows, Linux and macOS) and
`MicroEngine.Native.SDL3.Browser` (SDL compiled to WebAssembly, linked into browser builds). Android and iOS apps
reference `MicroEngine.Native.SDL3.Android` or `MicroEngine.Native.SDL3.iOS` themselves; `microengine package` does it
for games. Those packages carry SDL's official release binaries where SDL publishes them, under SDL's zlib licence.

Games normally use SDL through `MicroEngine.Sdl` and never reference this package directly. MIT licensed.

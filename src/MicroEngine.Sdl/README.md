# MicroEngine.Sdl

The SDL 3 platform of [MicroEngine](https://github.com/NastMz/MicroEngine): window, 2D renderer, keyboard, gamepads,
touch and audio on Windows, Linux, macOS, Android, iOS and in browsers. SDL 3 comes with the
`MicroEngine.Native.SDL3` package: C# bindings generated from SDL's headers, with SDL for Windows, Linux and macOS and,
for browsers, SDL compiled to WebAssembly with the emscripten of .NET's `wasm-tools` workload, which `microengine
package web` links (`BrowserLauncher`, `BrowserPage`, `SdlPlatform.BrowserProfile`). Android and iOS packages made by
`microengine package` add SDL for those systems.

Reference it alone to ship SDL only (no raylib), with your own platform catalog:

```csharp
return GameLauncher.Run(new MainGame(), args, new PlatformCatalog().Add(SdlPlatform.Profile).Add(HeadlessPlatform.Profile));
```

MicroEngine is in **Alpha** (0.x): public APIs may change incompatibly between versions; each change is listed in the
[migration notes](https://github.com/NastMz/MicroEngine/blob/main/docs/migrations.md). MIT licensed.

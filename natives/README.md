# Native dependencies

Native libraries that MicroEngine consumes from their upstream projects, described as data and made by one driver
([ADR 0084](../docs/decisions/0084-common-native-pipeline.md), [NATIVES-1](../docs/evaluations/natives-1.md)). The
pipeline acquires, builds, verifies and packs natives; it adds nothing at run time. A game receives the library's own
binary, unmodified.

| Path | What it is |
| --- | --- |
| `<library>/native.json` | one library: the pinned upstream revision, each runtime's official artifact or build recipe |
| `toolchains.json` | the platforms' toolchains and the bindings generator's targets, pinned where the platform allows it |
| `MicroEngine.Natives/` | the driver (`natives`), a .NET program; it names no library |
| `<library>/bindings/` | the library's C# bindings: `Generated/` and `coverage.md` are generated, the other `.cs` files port macros and inline functions by hand |
| `<library>/companion/` | C sources a library's companion is built from (see [Bindings](#bindings)) |
| `bindings-headers/` | the C library headers the generator parses with instead of a platform SDK's |

Libraries: [`sdl`](sdl/native.json) (SDL 3, ADR 0083). No engine package consumes these natives yet: SDL moves onto
them in the SDL migration (#261).

## Running the driver

```powershell
dotnet run --project natives/MicroEngine.Natives -- check
```

| Command | Does |
| --- | --- |
| `check [library...]` | validates manifests and `toolchains.json` |
| `list [library...] [--json]` | runtimes with their family, kind (`official` or `build`) and toolchain |
| `fetch <library>` | downloads the pinned sources and official artifacts, each checked against its SHA-256 |
| `build <library> [rid...] [--force]` | makes `artifacts/natives/<library>/<rid>`: official files extracted, other runtimes built |
| `key <library> <rid>` | the cache key: a hash of every input of the runtime's bytes (the driver's own sources included) |
| `verify <library> [rid...]` | the made runtimes still match their `SHA256SUMS` and current key |
| `pack <library> [--family F] [--version V] [--out DIR]` | one NuGet package per platform family into `artifacts/natives/packages` |
| `outdated [library...]` | upstream tags newer than the pin that the manifest's update policy accepts (`git ls-remote`) |
| `generate <library> [--check]` | writes `<library>/bindings/` from the pinned headers; `--check` writes nothing and fails when the committed files differ. Both fail when the coverage gate does |
| `values <library>` | runs the manifest's `bindings.checks` in C and in C# and fails on any difference |

Downloads, extracted archives and build trees live in `$MICROENGINE_NATIVES_WORK` (default
`~/.microengine/natives-work`); downloads are kept by SHA-256 and never trusted without it.

Each made runtime holds its files, the library's `LICENSE.txt`, `SHA256SUMS` (the format `sha256sum -c` reads) and
`build.json`: the key, the revision, the artifact or toolchain, and for container builds every installed package with
its version.

What each toolchain needs on the machine that builds:

| Toolchain | Needs |
| --- | --- |
| official artifacts | nothing; disk images (`.dmg`) need macOS or 7-Zip |
| `linux-container` | Docker; the build runs in the pinned image, whose glibc is the oldest MicroEngine supports, and a library that needs a newer one fails |
| `emscripten` | the .NET browser workload's Emscripten (`web/setup.sh` installs it), CMake and Ninja |

Android NDK, Apple (Xcode) and MSVC builds are not in the driver yet; they arrive with the first library that needs
them (Box2D, #264).

## A manifest

```jsonc
{
  "name": "demo",                       // folder name, lower case
  "upstream": {
    "repository": "https://github.com/owner/demo",
    "version": "1.4.2",
    "tag": "v1.4.2",                    // a label: the commit is the identity
    "commit": "<40 hex digits>",
    "source": { "url": "…/demo-1.4.2.tar.gz", "sha256": "…", "root": "demo-1.4.2", "commitFile": ".git-hash" },
    "license": "LICENSE.txt",           // inside the sources; copied next to every runtime
    "updates": { "tagPattern": "^v(\\d+)\\.(\\d+)\\.(\\d+)$" }   // numeric groups compared in order
  },
  "package": { "id": "MicroEngine.Native.Demo", "description": "…", "license": "MIT" },
  "runtimes": {
    "win-x64": { "official": { "url": "…", "sha256": "…", "files": { "demo.dll": "bin/demo.dll" }, "license": "LICENSE.txt" } },
    "android-arm64": { "official": { "url": "…", "sha256": "…", "files": { "libdemo.so": "demo.aar!/jni/arm64-v8a/libdemo.so" } } },
    "linux-x64": {
      "build": {
        "toolchain": "linux-container",
        "options": { "DEMO_TESTS": "OFF" },                               // settings that are not capabilities
        "disabled": [ { "option": "DEMO_X", "reason": "…technical reason…" } ],  // -DDEMO_X=OFF
        "packages": [ "libX11-devel" ],
        "outputs": { "libdemo.so": "libdemo.so.1" }
      }
    }
  }
}
```

- Unknown properties are errors. Runtimes are the ones MicroEngine ships: `win-x64`, `linux-x64`, `osx-arm64`,
  `browser-wasm`, `android-arm64`, `android-x64`, `ios-arm64`, `iossimulator-arm64`.
- A capability is disabled only with a technical reason (ADR 0083); a capability the engine does not use yet stays on.
- `"a.aar!/b"` reaches into an archive inside the downloaded archive; a folder (an Apple framework) can be an output.
- A new library or version changes a manifest only. Checking a new pin: `natives fetch`, `natives build`,
  `natives pack`.

## Packages

`pack` makes `<package.id>.Desktop`, `.Browser`, `.Android` and `.iOS`. Shared libraries go to
`runtimes/<rid>/native/`, where .NET finds them; a generated `buildTransitive` targets file adds what .NET does not
find by itself: static archives for the browser (`NativeFileReference`), Apple frameworks (`NativeReference`) and
Android archives (`AndroidLibrary`, packed once). Each package carries the licence and the manifest it was made from.
A companion's static archive (see [Bindings](#bindings)) is packed next to the library's. How engine packages depend
on these packages and on the bindings is decided in the SDL migration (#261); none of this is verified on Android, iOS
or in a browser build until then.

## Bindings

`natives generate <library>` turns the library's headers into C# that calls it, with no layer between them: one
`partial` static class of blittable `[DllImport]` functions and constants, with the structs, unions, enums and
function pointers they use, under `[assembly: DisableRuntimeMarshalling]` (trimming- and NativeAOT-safe). The
generator is [ClangSharpPInvokeGenerator](https://github.com/dotnet/ClangSharp), pinned in `toolchains.json` and
installed by the driver into its work tree (`tools/`) the first time. It stays out of the repository's tool manifest:
its per-platform packages make `dotnet tool restore` fail for the manifest's other tools on Linux.

- **One pass per runtime.** Each runtime's headers are parsed for its own target (`bindings.targets` in
  `toolchains.json`: a clang triple and the generator's `types` setting), so what differs between platforms (C
  `long`, enum signedness, platform-only declarations) is seen. The passes are merged: declarations that agree once
  annotations, integer casts, literal suffixes and same-sized integer types are set aside become one binding; C `long`
  becomes `CLong`/`CULong`; a declaration only some runtimes have gets `[SupportedOSPlatform]`; one whose layout or
  signature really differs (a `va_list`, `wchar_t`, a handle that is a pointer on one platform and an integer on
  another) is not bound, and neither is what uses it. Last, the result is compiled, and what the C# compiler rejects (a
  macro whose value C accepts and C# does not) is dropped with the compiler's message.
- **No platform SDK.** Headers are parsed freestanding (`-ffreestanding`) with the builtin headers of the .NET
  browser workload's clang; the few C library headers an API includes come from `bindings-headers/`, which declare
  only what the compiler itself defines. Generation is the same on every machine.
- **Coverage gate.** `coverage.md` lists every declaration of the API headers (functions, types, constants, macros,
  read by clang apart from the generator) and how it reaches C#: bound, ported by hand, or not bound with a reason.
  Reasons come from the manifest (`exclude`, `notBound`), from the merge, or from the driver (typedefs, empty macros,
  variadic functions). `generate` fails when a declaration has none, when a manifest entry or a ported name no longer
  matches the headers, and when a ported name is in no value check.
- **Ported macros and inline functions.** The `.cs` files next to `Generated/` add to the same class what the generator
  cannot bind: macros that compute values, inline functions. `bindings.checks` lists expressions that use them;
  `natives values` evaluates each in a C program built from the same headers with Emscripten and linked with the
  library's browser runtime (run with Node), and in a C# program using the bindings, and compares the results as
  64-bit integers.
- **Companion.** Where .NET cannot call a function directly (a variadic function, a struct passed by value on every
  ABI), `companion` names C sources and a header: the driver builds them against the library into a static archive
  of their own, named after the companion (its imports' library name), next to the library's runtime files, and the
  generator binds the header like the library's. Companions are built with Emscripten only for now: a companion that
  ships as a shared library next to the library needs that library's link name on each platform.

```jsonc
"companion": {
  "library": "DemoCompanion",                  // the archive's and the imports' name
  "sources": [ "companion/DemoCompanion.c" ],  // relative to the manifest's folder
  "header": "companion/DemoCompanion.h",
  "runtimes": [ "browser-wasm" ]               // built runtimes only
},
"bindings": {
  "namespace": "MicroEngine.Native.Demo", "class": "Demo", "library": "demo",
  "include": "include",                        // inside the sources
  "headers": [ "demo/demo.h" ],                // what a program includes
  "api": "include/demo",                       // the folder whose headers declare the API
  "skipHeaders": [ { "name": "demo_test*.h", "reason": "…" } ],
  "defines": [ { "name": "DEMO_NO_INLINE", "reason": "…" } ],
  "exclude": [ { "name": "demo_main", "reason": "…" } ],
  "notBound": [ { "name": "DEMO_ASSERT", "reason": "…" } ],
  "checks": [ { "expression": "DEMO_VERSION_NUM(1, 4, 2)" }, { "c": "DEMO_FLAG(DEMO_A)", "cSharp": "DEMO_FLAG(Demo_Kind.DEMO_A)" } ]
}
```

What generation needs: the .NET browser workload (`web/setup.sh`) for the clang builtin headers; `values` also needs
CMake, Ninja and Node from the workload, and builds the browser runtime when it is not made yet.

## CI

[`natives.yml`](../.github/workflows/natives.yml) runs the same commands for every runtime of every manifest
([docs/ci.md](../docs/ci.md#native-dependencies)).

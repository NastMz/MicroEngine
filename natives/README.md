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
| `<library>/companion/` | C sources a library's companion is built from (see [Bindings](#bindings)), or the CMake project a recipe builds (see [A manifest](#a-manifest)) |
| `bindings-headers/` | the C library headers the generator parses with instead of a platform SDK's |

Libraries: [`box2d`](box2d/native.json) (Box2D v3 with MicroEngine's me_box2d layer, ADR 0051: the natives of the
`MicroEngine.Physics.Box2D` package), [`dxc`](dxc/native.json) (DXC, the HLSL compiler of `microengine shaders`, ADR
0087: source builds of the `dxc` program and its `dxcompiler` library, no bindings, the package
`MicroEngine.Native.Dxc.Desktop` that the tool restores and carries), [`sdl`](sdl/native.json) (SDL 3.4.22, ADR 0083)
and [`spirv-cross`](spirv-cross/native.json) (SPIRV-Cross, the SPIR-V to MSL and GLSL ES compiler of `microengine
shaders`: source builds of its C API, bindings in `spirv-cross/bindings`, the package
`MicroEngine.Native.SpirvCross.Desktop` that the tool restores and carries). DXC and SPIRV-Cross are built for every
desktop runtime `microengine shaders` runs on: `win-x64`, `linux-x64`, `osx-arm64` and `osx-x64`. SDL's manifest is the one pin of its revision: the engine (`MicroEngine.Sdl`, `MicroEngine.Graphics.SdlGpu`),
the `microengine package` hosts and the experiments consume SDL through the packages and bindings made from it (see
[Packages](#packages)).

## Running the driver

```powershell
dotnet run --project natives/MicroEngine.Natives -- check
```

| Command | Does |
| --- | --- |
| `check [library...]` | validates manifests and `toolchains.json` |
| `list [library...] [--json]` | runtimes with their family, kind (`official` or `build`), toolchain and the CI runner that makes them (`toolchains.json` `runners`) |
| `fetch <library>` | downloads the pinned sources and official artifacts, each checked against its SHA-256; checks the source archive's signature and recorded commit |
| `build <library> [rid...] [--force]` | makes `artifacts/natives/<library>/<rid>`: official files extracted, other runtimes built |
| `key <library> <rid>` | the cache key: a hash of every input of the runtime's bytes (the driver's own sources included) |
| `verify <library> [rid...] [--gates G,...]` | runs the [validation gates](#validation) on made runtimes; by default `files` and `exports` |
| `pack <library> [--family F] [--version V] [--out DIR] [--partial]` | one NuGet package per platform family into `artifacts/natives/packages`, from runtimes whose `files` and `exports` gates pass; `--partial` packs only the runtimes made on this machine (local work; a family with none is skipped), releases never pass it |
| `outdated [library...] [--json]` | upstream tags newer than the pin that the manifest's update policy accepts (`git ls-remote`) |
| `update <library> [tag] [--pending]` | moves the pin to a tag the policy accepts, the newest when none is named ([Updates and provenance](#updates-and-provenance)) |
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
| `msvc` | Windows with Visual Studio's C++ tools (found with `vswhere`) and CMake |
| `android-ndk` | the NDK version `toolchains.json` pins (`$ANDROID_NDK`, or `<sdk>/ndk/<version>` of `$ANDROID_HOME`), CMake and Ninja; libraries are built for Android 15's 16 KB pages |
| `apple` | macOS with Xcode (the pinned version when installed as `/Applications/Xcode_<version>.app`, otherwise the selected one) and CMake; macOS and iOS deployment targets from `toolchains.json` |

A toolchain builds only on its own system: CI runs each runtime on the runner `toolchains.json` names for its
toolchain.

## A manifest

```jsonc
{
  "name": "demo",                       // folder name, lower case
  "upstream": {
    "repository": "https://github.com/owner/demo",
    "version": "1.4.2",
    "tag": "v1.4.2",                    // a label: the commit is the identity
    "commit": "<40 hex digits>",
    "source": {
      "url": "…/demo-1.4.2.tar.gz", "sha256": "…", "root": "demo-1.4.2", "commitFile": ".git-hash",
      // a detached OpenPGP signature: every signature in it must verify with these keys and come from these fingerprints
      "signature": { "url": "…/demo-1.4.2.tar.gz.sig", "keys": "signing-keys.asc", "fingerprints": [ "<40 hex digits>" ] }
    },
    // sources the build needs that the archive lacks (git submodules): each extracted into a relative folder
    "modules": [ { "path": "external/dep", "repository": "https://github.com/owner/dep", "commit": "<40 hex digits>",
                   "url": "…/dep-<commit>.tar.gz", "sha256": "…", "root": "dep-<commit>" } ],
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
        "targets": [ "demo" ],                                            // CMake targets; all when absent
        "outputs": { "libdemo.so": "libdemo.so.1" }
      }
    }
  }
}
```

A recipe with `"project": "<folder>"` builds that CMake project of the library's folder instead of the upstream
sources, and passes them to it as `NATIVES_SOURCE_DIR`: a library whose shipped binary is the upstream library linked
with a layer of MicroEngine's (Box2D: `box2d/companion/`, one shared library `me_box2d` exporting the layer and Box2D's
API, or two static archives where an app links them). The project's files are part of the runtime's key. Outputs are
paths inside the build tree.

- Unknown properties are errors. Runtimes are the ones MicroEngine ships: `win-x64`, `win-arm64`, `linux-x64`,
  `osx-arm64`, `osx-x64`, `browser-wasm`, `android-arm64`, `android-x64`, `ios-arm64`, `iossimulator-arm64`.
  `win-x86` and `linux-arm64` are not shipped: on 32-bit Windows MSVC lays out SDL's event structs differently, so
  bindings generated for the other runtimes would lose 67 declarations, and no `linux-arm64` build exists yet.
- `package.androidBind` names binding metadata next to the manifest (SDL's is `android/Metadata.xml`): the Android
  archive is then bound to C# (`AndroidLibrary Bind="true"`, so an app's activity can derive from the library's Java
  classes) and the metadata is packed as a `TransformFile`. Without it the archive is packed with `Bind="false"`.
- `package.bindingsPackage: true` makes the generated bindings project the package `<package.id>`, depending on the
  library's Desktop and Browser packages, for engine packages to consume (SDL). Without it the bindings project is not
  packable (Box2D, whose natives `MicroEngine.Physics.Box2D` ships).
- `upstream.modules` are the sources a build needs that the source archive does not hold (git submodules, DXC's
  SPIRV-Tools for one): each archive is pinned by its commit, which its URL names, and its SHA-256, and is extracted
  into its `path` of the source tree; their hashes are part of the key of every built runtime. `natives update` moves
  each module to the commit the new tag's tree records for that path (`git ls-tree` of a blob-less fetch).
- `targets` builds only those CMake targets (`cmake --build --target`), for a source tree that defines far more than
  the library ships (DXC builds its `dxc` program and the library it loads, not LLVM's other tools).
- A capability is disabled only with a technical reason (ADR 0083); a capability the engine does not use yet stays on.
- `"a.aar!/b"` reaches into an archive inside the downloaded archive; a folder (an Apple framework) can be an output.
- A new library or version changes a manifest only. Checking a new pin: `natives fetch`, `natives build`,
  `natives pack`.

## Updates and provenance

`natives update <library> [tag]` moves a manifest to another upstream release: the newest tag its update policy
accepts when none is named, or any tag the policy accepts (an older one too, which is how an update is rehearsed).

- The tag's version is the policy pattern's group named `version` when it has one, otherwise its numeric groups
  joined with dots (`^release-(3)\.(\d*[02468])\.(\d+)$` reads `release-3.4.22` as 3.4.22).
- The manifest's text is edited, so comments and layout stay: the commit (read with `git ls-remote`, an annotated
  tag's target), then the tag and the version wherever they stand alone (in URLs, folder and file names, comments;
  `3.4.2` is not replaced inside `3.4.22`).
- Every download is fetched from its new URL and its SHA-256 recorded; files the old pin shared (one disk image for
  three runtimes) must still be one file.
- The source archive's signature is checked (every signature in the file must verify with the manifest's keys; a new
  upstream key is a reviewed change to `keys` and `fingerprints`, never taken on its own), and so is the commit the
  archive records. Nothing is written when any check fails.
- A manifest whose tag was moved without the rest (Renovate edits only the tag) is completed for that tag;
  `--pending` does only that.

What an update does not do: values that belong to a release in the manifest's tests (prefer an expression against
the bindings, such as SDL's `SDL_GetVersion() == SDL_VERSION`), the bindings (`natives generate` regenerates them,
and its coverage gate reports what the new headers add), and any review: the result is a pull request.

Provenance, per runtime: `build.json` records the key, the upstream tag and commit, the artifact URL or the toolchain
and, for container builds, every installed package. In CI, Renovate proposes each upstream release by moving a manifest's tag, and
[`natives-watch.yml`](../.github/workflows/natives-watch.yml) completes the pin on that branch and validates it (by
hand it also proposes a release itself); every week it remakes every runtime from nothing, compares it with the
cached one and attests its files with `actions/attest-build-provenance`
([docs/ci.md](../docs/ci.md#native-updates-and-provenance)); `gh attestation verify <file> --repo NastMz/MicroEngine`
checks a downloaded runtime file against those attestations.

## Packages

`pack` makes `<package.id>.Desktop`, `.Browser`, `.Android` and `.iOS`. Shared libraries go to
`runtimes/<rid>/native/`, where .NET finds them; a generated `buildTransitive` targets file adds what .NET does not
find by itself: static archives for the browser (`NativeFileReference`), Apple frameworks (`NativeReference`), iOS
static archives (`NativeReference`, linked whole: `Kind="Static" ForceLoad="true"`, since only P/Invoke reaches them)
and Android archives (`AndroidLibrary`, packed once). Each package carries the licence and the manifest it was made from.
A companion's static archive (see [Bindings](#bindings)) is packed next to the library's. `pack` removes the package's
copy from NuGet's global packages folder (`NUGET_PACKAGES`, else `~/.nuget/packages`): NuGet never reads a package
again once it holds that id and version, so a package packed again would otherwise not reach the next restore.

How engine packages consume them (SDL is the first):

- With `package.bindingsPackage`, the bindings project is the package `<package.id>` (`MicroEngine.Native.SDL3`, at the SDK's version). It depends on
  `.Desktop` and `.Browser`, so a desktop or browser game gets SDL's binary through `MicroEngine.Sdl` alone.
- `.Android` and `.iOS` are referenced only by the Android and iOS hosts of `microengine package`
  (`src/MicroEngine.Cli/Hosts/{android,ios}/Host.csproj`), at the game's engine version: the hosts are the only
  Android and iOS projects, and a desktop game restores no mobile payload.
- Inside the repository the packages come from the local feed `artifacts/natives/packages`: the root
  `Directory.Build.props` adds it to `RestoreAdditionalProjectSources` when the folder exists, and without it projects
  that use SDL fail to restore with the package's name. `natives build` and `natives pack` make it; for one machine's
  work, `natives build sdl` (the runtimes it can make) and `natives pack sdl --partial`. CI makes the packages in
  `natives.yml` and hands them to every .NET job ([docs/ci.md](../docs/ci.md#native-dependencies)).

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
  generator binds the header like the library's. Companions are built by the driver with Emscripten only; a companion
  that ships as a shared library is built by a recipe's own `project` (Box2D's `me_box2d`), and `companion` then only
  tells the generator and the gates which header and library it is.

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
  "privateExports": [ { "name": "JNI_OnLoad", "reason": "…" } ],   // exported, called by the platform, not an API
  "checks": [ { "expression": "DEMO_VERSION_NUM(1, 4, 2)" }, { "c": "DEMO_FLAG(DEMO_A)", "cSharp": "DEMO_FLAG(Demo_Kind.DEMO_A)" } ]
}
```

What generation needs: the .NET browser workload (`web/setup.sh`) for the clang builtin headers; `values` also needs
CMake, Ninja and Node from the workload, and builds the browser runtime when it is not made yet.

## Validation

`natives verify <library> [rid...] --gates <gate,...>` runs these gates on made runtimes. Each prints one line,
`<library> <rid> <gate>: ok|FAILED (summary)`, followed by its problems; a gate that cannot run on this machine (no
emulator, not macOS) fails with the reason, so nothing named passes unrun.

| Gate | Checks | Runs where |
| --- | --- | --- |
| `files` | the runtime's `SHA256SUMS` hold and its key is current | anywhere |
| `exports` | every `[DllImport]` the bindings declare for the runtime's platform is exported by its binary (the companion's by the companion's archive; a runtime of static archives by all of them together), and every export of a shared library is bound, listed in `coverage.md` or in `bindings.privateExports`. The driver reads PE, ELF, Mach-O (universal files too) and static archives itself | anywhere |
| `layout` | every C struct the bindings declare has, in C#, the size and field offsets C gives it for that runtime: a program prints the C# layouts on the runtime itself, and `_Static_assert`s of `sizeof`/`offsetof` compile with the bindings' clang for the runtime's target | where `smoke` runs |
| `smoke` | the manifest's `tests.smoke` calls return their values on the runtime: desktop natively (the machine's own runtime), `browser-wasm` under Node, `android-*` on an emulator or device (`adb`), `iossimulator-arm64` in a booted simulator | see the left |
| `browser-page` | the same program as `smoke`, in a page in headless Chrome (`CHROME_PATH`; `npm ci --prefix web/tests` for puppeteer-core) | `browser-wasm` |
| `tests` | the library's own test suite (`tests.suite`): the runtime's recipe built again with the suite's options in the Linux container, then its command; a runtime the suite does not run reports its reason | `linux-container` runtimes |

```jsonc
"tests": {
  "smoke": [
    { "cSharp": "demo_version()", "value": 10402 },   // a C# expression in the bindings' class, compared as a 64-bit integer
    { "cSharp": "demo_format_check()", "value": 1, "runtimes": [ "browser-wasm" ], "note": "…" }
  ],
  "suite": {
    "runtimes": [ "linux-x64" ],
    "notRun": { "win-x64": "…reason…" },                                  // every other runtime, with its reason
    "options": { "DEMO_TESTS": "ON" },
    "command": [ "ctest", "--output-on-failure" ],                        // run in the build tree
    "environment": { "DEMO_VIDEO_DRIVER": "dummy" }
  }
}
```

A library with no runtime built in the Linux container declares a suite with only `notRun`, one reason per runtime,
and no `runtimes` or `command`; the `tests` gate then reports each reason.

Pull requests and releases run the same gates: `natives.yml` runs `files` and `exports` on every runtime and the
others where its runner runs the runtime (`linux-x64`, `browser-wasm`, and `win-x64` on a Windows runner);
`platforms.yml` runs them on Android, iOS and macOS; and `pack` runs `files` and `exports` itself, so a package exists
only for runtimes that pass them.

## CI

[`natives.yml`](../.github/workflows/natives.yml) runs the same commands for every runtime of every manifest, each on
its toolchain's runner ([docs/ci.md](../docs/ci.md#native-dependencies)); [`box2d.yml`](../.github/workflows/box2d.yml)
runs it for Box2D alone before the backend's tests and package check, in pull requests and in the release path;
[`natives-watch.yml`](../.github/workflows/natives-watch.yml) runs `update` and `generate` on Renovate's update
branches, and `outdated` too when started by hand ([Updates and provenance](#updates-and-provenance)).

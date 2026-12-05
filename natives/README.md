# Native dependencies

Native libraries that MicroEngine consumes from their upstream projects, described as data and made by one driver
([ADR 0084](../docs/decisions/0084-common-native-pipeline.md), [NATIVES-1](../docs/evaluations/natives-1.md)). The
pipeline acquires, builds, verifies and packs natives; it adds nothing at run time. A game receives the library's own
binary, unmodified.

| Path | What it is |
| --- | --- |
| `<library>/native.json` | one library: the pinned upstream revision, each runtime's official artifact or build recipe |
| `toolchains.json` | the platforms' toolchains, pinned where the platform allows it |
| `MicroEngine.Natives/` | the driver (`natives`), a .NET program; it names no library |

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
How engine packages depend on them is decided with the bindings (#259) and the SDL migration (#261); none of this is
verified on Android, iOS or in a browser build until then.

## CI

[`natives.yml`](../.github/workflows/natives.yml) runs the same commands for every runtime of every manifest
([docs/ci.md](../docs/ci.md#native-dependencies)).

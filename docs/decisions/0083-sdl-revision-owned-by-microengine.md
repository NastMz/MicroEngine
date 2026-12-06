# 0083 — MicroEngine owns the SDL revision, its bindings and its natives

Status: Accepted (2026-12-05) by the owner, on [SDL-1](../evaluations/sdl-1.md) and
[NATIVES-1](../evaluations/natives-1.md) (issue #254). SDL is the first library of the shared native pipeline that
NATIVES-1 designs; the pipeline itself is [ADR 0084](0084-common-native-pipeline.md). Not yet implemented: what this decides is verified only
when it runs on the real engine on each platform (the proof of concept of SDL-1 §6 ran its own program on Windows).
Amends [ADR 0017](0017-sdl3-native-platform.md) (SDL comes from `ppy.SDL3-CS`) and
[ADR 0047](0047-sdl-browser-platform.md) (the browser build follows the commit of the binding package); keeps 0047's
rule that every platform uses the same SDL revision.

## Context

SDL reaches MicroEngine through `ppy.SDL3-CS`, which bundles managed bindings and the desktop, Android and iOS natives,
and packages SDL `main` snapshots only, when its maintainers tag a release. The browser build follows that snapshot by
hand. #247 showed the consequence: a fix released by SDL in 3.4.22 and on `main` could not be taken, because no package
contains it. The engine also ships SDL 3.5, a development series that SDL calls unsuitable for distribution, without
anyone having chosen it.

SDL-1 compared keeping ppy, contributing to it, forking it, pairing other bindings with other natives, and owning
the bindings and natives while reusing official artifacts. It found that official SDL releases provide the Windows,
macOS, iOS and Android natives; that Linux and the browser need a CMake build from untouched sources (the browser one
exists); that ppy's generator binds the whole public API from the headers; and that the current implementation needs
nothing from 3.5.

MicroEngine is a general-purpose engine. What it calls from SDL today measures the cost of a migration, never the
scope of what it may use.

## Decision

- **One pin.** `src/MicroEngine.Sdl/native/sdl.env` names the SDL revision for every platform. Changing SDL means
  changing that file; nothing else names a version.
- **Version policy.** The pin is the latest patch of the current stable line by default (3.4.22 first, 3.6.x once
  released): a choice of stability, not a functional limit. A development commit may be pinned by a recorded
  exception when a capability the engine is implementing exists only in the development series (WebGPU for SDL_GPU,
  OpenXR), with the date or release at which the pin returns to a stable line.
- **Bindings cover the whole public API** of the pinned revision and are nothing but generated declarations:
  ClangSharpPInvokeGenerator over the official headers, blittable `DllImport` under `DisableRuntimeMarshalling`, never
  limited to the functions the engine uses, checked in CI against the headers' declarations and the binary's exports,
  so a new SDL function arrives with the revision. No convenience layer (no string, bool, array or enum wrappers):
  the engine uses .NET's own forms (`u8` literals, `Marshal.PtrToStringUTF8`, `SDL_free`). Hand-written code is
  limited to the C constructs a generator cannot bind (value macros, inline functions; variadic functions are not
  bound until a strategy for them is taken, without changing the pipeline; platform-dependent types handled per
  platform family), each listed in SDL-1 §6.3 and in the binding package's documentation. Published as a public
  package versioned with the SDL revision, so engine modules, optional packages and games can call SDL capabilities
  the engine has not wrapped.
- **Natives keep every capability the platform supports.** Official release artifacts where SDL publishes them
  (Windows, macOS, iOS, Android), hash-pinned; SDL's own `build-release.py` on the pinned commit when there is no
  release; Linux and the browser built in CI from the same commit with SDL's defaults. An option is disabled only for
  a technical reason (the platform cannot have it, or it conflicts with the .NET runtime there), recorded next to it.
- **Size is the linkers' job.** Unused bindings and native code are removed by trimming, NativeAOT and `wasm-ld`
  where that is technically possible, not by narrowing what is shipped.
- **Updates are automated.** A workflow turns a new release of the selected line, or a commit given as input, into a
  pull request with regenerated bindings, fetched and built natives and the conformance and browser suites run.

## Consequences

- MicroEngine decides when an SDL fix or capability ships, without an intermediary, and without maintaining SDL: it
  builds two platforms from upstream sources and repackages official artifacts for the rest.
- Adding an SDL capability to the engine needs no change to the pipeline: the binding already exists for the pinned
  revision, or a pin change brings it.
- New work: the generator step and binding package, native packaging for six targets with .NET's own items
  (`runtimes/`, `NativeReference`, `AndroidLibrary` binding of SDL's `SDLActivity` from the official AAR,
  `NativeFileReference`), a Linux native build, the update workflow. The proof of concept (SDL-1 §6) generated the
  whole 3.4.22 API with no hand edits and ran it against the official library under JIT, trimming and NativeAOT. The engine's ppy-specific call sites (about 50–80) move to
  the generated binding; `SdlRendererDevice.Renderer` changes type (a breaking change in the migration notes).
- `ppy.SDL3-CS` leaves the SDK's dependencies and its notice leaves the third-party notices; ClangSharp is a build
  tool and ships nothing.
- The browser build's options are reviewed under the capability rule (SDL-1 §2.8 found the camera disabled without a
  technical reason).
- Until the migration lands, #247 can be unblocked by a ppy release of current `main` (SDL-1, stage 1).

## Amendment (2026-12-05, the SDL migration)

- **The pin is `natives/sdl/native.json`.** ADR 0084 made a library's manifest the one file that names its revision,
  which superseded `src/MicroEngine.Sdl/native/sdl.env` as "the one pin" above. The engine now consumes SDL 3.4.22
  from that manifest alone: `sdl.env`, `src/MicroEngine.Sdl/native/build.sh` (the browser build, now made by the
  natives driver) and `build/MicroEngine.Sdl.props` are removed, and `ppy.SDL3-CS` leaves the dependencies.
- **Packages.** The generated bindings are the package `MicroEngine.Native.SDL3`, versioned with the SDK (the SDL
  revision is in its description and manifest). It depends on `MicroEngine.Native.SDL3.Desktop` (`win-x64`,
  `win-arm64`, `linux-x64`, `osx-arm64`, `osx-x64`) and `MicroEngine.Native.SDL3.Browser` (`SDL3.a`, built with the
  .NET `wasm-tools` workload's Emscripten and linked through a `buildTransitive` `NativeFileReference`), so a desktop
  or browser game gets SDL through `MicroEngine.Sdl` alone. `MicroEngine.Native.SDL3.Android` (the official AAR:
  `libSDL3.so` for `android-arm64` and `android-x64` and the `SDLActivity` Java classes, bound in the app with
  `natives/sdl/android/Metadata.xml`) and `MicroEngine.Native.SDL3.iOS` (the official `SDL3.xcframework` through
  `NativeReference`) are referenced only by the Android and iOS hosts of `microengine package`, at the game's engine
  version: the hosts are the only Android and iOS projects, and a desktop game restores no mobile payload.
- **Runtimes not shipped.** `win-x86`: SDL publishes a 32-bit Windows binary, but MSVC lays out SDL's event structs
  differently there, so bindings generated once for every runtime would lose 67 declarations; no supported target
  needs it. `linux-arm64`: SDL publishes no Linux binary and the driver does not build that runtime at this stage. Each
  is added by a manifest and driver change when a target needs it.

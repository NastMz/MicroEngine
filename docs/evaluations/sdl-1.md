# SDL-1: how MicroEngine consumes, updates and distributes SDL

Date: 2026-12-05. Branch `docs/sdl-1` (from `main` 3b3ab73). Issue #254, opened because #247 could not be closed by a
package bump. No engine code, package reference or build changed; this is an evaluation, the decision comes after.

Evidence words are used strictly. **Run**: executed here and its output read. **Read**: taken from a file, a
repository or an official page (cited). **Not run**: an inference that no command here proved. The scratch outputs of
the runs (function lists, header declarations, export tables) are not committed; how to reproduce each is stated.

ADR 0047 is not in question: every platform uses the same SDL revision. What is in question is who chooses that
revision and how it reaches each platform.

## 1. What happened

- #247 needs SDL commit `c6e0d72` (2026-11-28, libsdl-org/SDL#16844): the premultiplied alpha and premultiplied
  additive cases of the software triangle rasterizer (`SDL_BlitTriangle_Slow`). It is on SDL `main` and in the stable
  release **3.4.22** (2026-12-01). Read: the commit diff and `src/render/software/SDL_triangle.c` at both refs.
- MicroEngine pins `ppy.SDL3-CS` 2026.1002.1, the newest version on nuget.org, built from SDL `ea7a2da`
  (2026-10-01, 3.5.0 development series), which predates the fix. ppy's `master` has not moved since 2026-10-02.
  Read: nuget.org flat container, `ppy/SDL3-CS` commits and `External/SDL` submodule.
- So a fix that exists in two official SDL lines reaches MicroEngine only when an intermediary publishes. Nothing about
  this is specific to the rasterizer: any SDL subsystem, including a security fix, would wait the same way.

## 2. Answers to the issue's questions

### 2.1 Why the SDL 3.5 development series

It was never chosen. `ppy.SDL3-CS` always packages SDL `main`: none of its last 12 releases (2025-11-15 to
2026-10-02) matches a `release-*` tag, and its update pull requests are titled "Update SDL to latest main" (#284,
#286, #288). Read. The repository records the consequence as an open risk, not a decision:
[ARCH-1 §10](arch-1.md) ("the binding ... bundles SDL 3.5.0, a development series that tracks SDL `main`", still
"open" in its risk table), [ADR 0041](../decisions/0041-tier1-device-on-sdl-gpu.md) ("SDL 3.5.0 is a development
series"). No record evaluates 3.2 or 3.4.

SDL's own policy ([README-versions](https://github.com/libsdl-org/SDL/blob/main/docs/README-versions.md)): an odd
minor version is a "development prerelease of SDL that is not suitable for stable software distributions";
prereleases "are not guaranteed to be backwards-compatible with each other"; "only use a prerelease if you can
guarantee that you will promptly upgrade". Even versions are stable; patch releases may add to the ABI (backwards,
not forwards, compatible). MicroEngine ships a prerelease and cannot upgrade promptly. No 3.6.0 date is announced
(milestone 32 has no due date); 3.4.x patches ship monthly (3.4.8 on 2026-05-02 to 3.4.22 on 2026-12-01; 3.4.24 is
due 2027-01-01). Read.

### 2.2 Which SDL 3.5 APIs MicroEngine uses that 3.4 lacks

**None.** Run:

- The engine calls 175 distinct SDL functions from 11 files under `src/` (54 SDL_GPU, 36 renderer, 30 video/window,
  22 misc, 13 events/keyboard/text/mouse/clipboard, 12 gamepad/haptics, 9 audio streams). Method: grep of `SDL_*(`
  in `src/**/*.cs`, without `experiments/`, minus comment text and the `SDL_WINDOWPOS_CENTERED_DISPLAY` macro.
- All 175 are declared in the public headers of both `release-3.4.22` (86 headers) and `ea7a2da` (88; 3.5 adds
  `SDL_notification.h` and `SDL_openxr.h`), with identical prototype text. 3.5 adds 45 functions (XR, notifications,
  float viewport and clip rectangles, joystick sensors, CapSense, `SDL_LoadJPG`, form factor); MicroEngine calls none.
- The recent APIs the ARCH-1 spike worried about (`SDL_SetRenderTextureAddressMode`, `SDL_CreateGPURenderState`,
  `SDL_GenerateMipmapsForGPUTexture`, `SDL_GetWindowSafeArea`) are all in 3.4.22.

### 2.3 ABI compatibility between 3.4.22 and the shipped 3.5

**No difference in anything MicroEngine uses.** Run: every struct, union, enum body and `#define` of both header sets
compared.

- `SDL_Event` gains two members (`gcapsense`, `notification`) but stays padded to 128 bytes. New event types are
  appended at the end of their ranges; the next range starts at an explicit value, so no existing value moves.
- `SDL_PixelFormat`, `SDL_SystemCursor` and `SDL_Sandbox` only gain values. `SDL_PinchFingerEvent` gains fields at its
  end (unused). Every `SDL_GPU*` create-info struct, `SDL_AudioSpec`, the keyboard, mouse and gamepad event structs,
  `SDL_Scancode`, `SDL_GamepadType` and the blend enums are identical. All 353 `SDLK_*`/`SDL_KMOD_*` defines and the
  49 `SDL_*` defines the engine uses (window flags, ten hints, properties) are identical.
- Proof of concept against the real binaries: the official `SDL3-3.4.22-win32-x64.zip` `SDL3.dll` (revision
  `release-3.4.22-0-g4efb4a0d9`) exports 1271 functions, including all 175. ppy's `SDL3.dll` (`SDL-3.5.0-ea7a2da`)
  exports 1316: exactly the 3.4.22 set plus the 45 new ones. Run: PE export tables parsed from both files.

Consequence: moving MicroEngine to stable SDL 3.4 costs no engine change. SDL does not promise that 3.5-generated
bindings run on a 3.4 native, so whichever binding is used should be generated from (or written for) the headers of
the revision that ships.

### 2.4 How coupled MicroEngine is to ppy's bindings

Read (`SdlPlatform.cs`, `SdlInput.cs`, `SdlTouchScreen.cs`, `SdlWeb.cs`, `SdlGpuDevice.cs`, the Android and iOS hosts in `MicroEngine.Cli/Hosts`):

- **Projects:** only `MicroEngine.Sdl` and `MicroEngine.Graphics.SdlGpu` reference the package; outside `src/`,
  `samples/Slice3D` and five files of `tests/MicroEngine.Desktop.Tests`. No game or template touches SDL.
- **Mechanical (C names):** the 175 functions and about 80 types keep SDL's C names in ppy, as in any generated
  binding. The GPU device (`SdlGpuDevice.cs`, 65 functions, about 50 struct types) maps field for field.
- **ppy-specific conventions, about 50–80 sites:** functions returning `string` (`SDL_GetError` 30 calls,
  clipboard, key, display, renderer names), `string` arguments through ppy's UTF-8 conversion (`SDL_SetHint` ten
  calls, `SDL_SetAppMetadata`, `SDL_CreateWindow`), `SDLBool`, the event helpers `e.text.GetText()`,
  `e.gbutton.Button`, `e.gaxis.Axis`, the disposable `SDL_GetHaptics()` array, two `[UnmanagedCallersOnly]` callbacks
  (`SDL_AddEventWatch`, `SDL_RunApp` on iOS), `SDL_free` of returned arrays.
- **Typed 64-bit `SDL_WindowFlags`:** the .NET WebAssembly interpreter mispasses it (K-P4-1); `SdlWeb.cs` declares
  its own `ulong` imports of `SDL_CreateWindow` and `SDL_GetWindowFlags` for browsers. A binding with plain integer
  flags would make the shim unnecessary.
- **Platform plumbing from the package:** the Android `SDLActivity` Java classes and their C# binding
  (`Org.Libsdl.App`, from ppy's `SDL3-CS.aar`, which `GameActivity : SDLActivity` derives from), the iOS
  `SDL3.xcframework`, and every desktop and Android native. The library name "SDL3" is assumed by the iOS resolver,
  the Android library list and the browser link.
- **SDK surface:** one public member exposes a ppy type: `SdlRendererDevice.Renderer` (`SDL_Renderer*`,
  `src/MicroEngine.Sdl/Graphics/SdlRendererDevice.cs:109`). Everything else is internal. Changing binding breaks SDK
  consumers only through that member (made internal or typed `nint`, it stops). `MicroEngine.Sdl` does carry
  `ppy.SDL3-CS` as a transitive package dependency of every game.

### 2.5 Can official SDL binaries be consumed directly

**For four of the six platforms, yes.** Read: release assets of
[`release-3.4.22`](https://github.com/libsdl-org/SDL/releases/tag/release-3.4.22) and `build-scripts/build-release.py`.

| Platform (packager target) | Official artifact | Gap |
| --- | --- | --- |
| Windows (`win-x64`; SDK users also x86, arm64) | `SDL3-3.4.22-win32-{x64,x86,arm64}.zip` | none |
| macOS (`osx-arm64`; SDK users also x64) | `SDL3-3.4.22.dmg` with `SDL3.xcframework` | dmg to unpack on a macOS runner or with a dmg reader |
| iOS (`ios-arm64`, `iossimulator-arm64`) | the same xcframework (macOS, iOS, tvOS slices per `Xcode/SDL/pkg-support/resources/INSTALL.md`) | iOS slices not opened here (not run) |
| Android (`android-arm64`, `android-x64`) | `SDL3-devel-3.4.22-android.zip`: AAR with `libSDL3.so` for four ABIs and `classes.jar` with `SDLActivity` | a C# binding of `SDLActivity` is still needed (ppy ships one today) |
| Linux (`linux-x64`, glibc 2.34+) | none | build from source (CMake), as ppy and edwardgushchin do |
| Browser (`browser-wasm`) | none | already built by MicroEngine (`native/build.sh`, about 2 minutes, cached) |

Releases carry `.sig` files for the source archives; binary archives are verified by hash pinned in the repository.
Licence: SDL is zlib; binary redistribution has no hard obligation; the packages already ship `SDL-LICENSE.txt`.

### 2.6 Reusable infrastructure for platform-specific builds

- **SDL's own release workflow** (`.github/workflows/release.yml`) is `workflow_dispatch` with one input, `commit`,
  and drives `build-release.py --actions source|dmg|msvc|mingw|android --commit <sha>`. The same script can build the
  official artifact set for any commit, which covers a fix taken before SDL tags it. Read; not run here.
- **ppy's native workflow** (`build.yml`, manual, 10–17 minutes) builds every desktop RID including Linux
  x64/x86/arm64/arm in ubuntu-22.04 containers, the four Android ABIs, and the iOS xcframework. MIT; reusable as the
  Linux recipe. Read.
- **edwardgushchin's release CI** packs per-platform native NuGet packages (iOS as `NativeReference Kind=Static
  ForceLoad=true` through `buildTransitive`, Android with the AAR and 16 KB page checks). Zlib; a working reference
  for the NuGet layout. Read.
- **MicroEngine's own:** `native/build.sh` and `sdl-web.yml` (browser, keyed on `sdl.env`), the packager's licence
  collection (`EngineNotices.cs`), and `platforms.yml` (monthly macOS, Android, iOS runs).
- **Emscripten's SDL3 port** pins `release-3.4.2` in Emscripten 7.0.1; another revision is possible through an external
  port file, whose API the docs call "not 100% stable". MicroEngine's own `build.sh` stays the better path.
- **NuGet mechanics** are documented and already used: `runtimes/<rid>/native` for desktops and Android `.so`
  ([native files in .NET packages](https://learn.microsoft.com/nuget/create-packages/native-files-in-net-packages)),
  `NativeFileReference` from a `.props` for `browser-wasm` (already done in `MicroEngine.Sdl.csproj`),
  `AndroidLibrary` for the AAR (ppy still uses the retired `EmbeddedJar`), `NativeReference` for iOS.

### 2.7 Can bindings and binaries be generated automatically from an official revision

Yes, with existing tools, and the parts are small:

- **Bindings:** ppy generates with ClangSharpPInvokeGenerator 17.0.1 from the SDL headers in a Docker image
  (`generate_bindings.py`); about 710 KB of generated code plus 58 KB written by hand (macros, `Utf8String`, array
  helpers) and a Roslyn generator for friendly overloads. Pointing that pipeline at a tag is a parameter change. Not
  run here (needs Docker).
- **Natives:** download the official assets of a tag (or run SDL's `build-release.py` on a commit), build Linux and
  the browser in CI, check hashes, pack.
- **The update itself:** a scheduled workflow that sees a new `release-3.4.*` tag, regenerates, rebuilds, runs the
  conformance and browser suites and opens a pull request. The owner then reviews one pull request per SDL patch.

## 3. Alternatives

### A1. Keep `ppy.SDL3-CS`

- **Platforms:** every desktop RID, Android, iOS; no browser (MicroEngine builds it). **AOT/trim/wasm:** works today
  (NativeAOT checked in AOT-1; browser trimming through `TrimmableAssembly`); Mono wasm AOT crashes on `SDL3-CS.dll`
  (PERF-2); K-P4-1 shim needed. **API/ABI:** whatever `main` commit ppy picks; a development series by SDL's policy.
- **Cost:** none now. **Control:** none: revision and timing belong to ppy, releases happen when someone asks
  (issues #270, #291). The browser must follow ppy's commit by hand (`sdl.env`).
- **Verdict:** this is the problem the issue describes; it fails the criterion of taking fixes without an
  intermediary, and keeps MicroEngine on a prerelease.

### A2. Contribute to ppy

- ppy merges external pull requests in 0–2 days (#278, #263, #260) and answered release requests the same day.
  Asking for a release now would very likely unblock #247 within days.
- But it does not change who controls the revision: ppy tracks `main` for its own product (osu!), and a stable
  channel, a browser build (#292 open since 2026-07-29, unreviewed) or local native builds (#191, open since 2024) are
  their roadmap, not ours. Contribution is a courtesy that helps, not a strategy.
- **Verdict:** worth doing as a short-term unblock (it needs the owner's approval to post), not as the answer.

### A3. Fork ppy (generator and native CI)

- **Gains:** full control of the revision (a stable tag), the same API the engine already calls (no code change),
  reuse of a proven generator and native workflow. Precedent: `Ryujinx.SDL3-CS` is such a fork.
- **Costs:** a new public package on nuget.org that every game depends on; the fork's CI and native builds for every
  RID (10–17 minutes per run), committed native binaries as in ppy, periodic merges from upstream, and ppy's own
  limits kept (`DllImport`, retired `EmbeddedJar`, no `IsTrimmable`, the K-P4-1 enum typing).
- **Verdict:** controls the revision but takes over more than needed: ppy's native CI rebuilds platforms SDL already
  publishes official binaries for.

### A4. Separate bindings from natives, with existing bindings

- **A4a, ppy bindings + other natives** (`ExcludeAssets="native"` and official artifacts): bindings generated from
  3.5 headers running on a 3.4 native. Works for the 175 functions today (proved above), but SDL promises nothing for
  that pairing, and ppy still decides when the managed side changes. Fragile.
- **A4b, `edwardgushchin/SDL3-CS`:** tracks stable tags (3.4.20 today), hand-written `LibraryImport`, per-platform
  native packages (Windows, Linux x64/arm64, macOS, Android, iOS, tvOS), zlib, active (release every ~14 days, last
  push 2026-12-01). But it is another intermediary (3.4.22 not packaged yet; built from his SDL fork), hand-written
  bindings must be checked against our 175 functions, there is no browser build, and the migration touches the 50–80
  ppy-specific sites plus the Android `SDLActivity` binding.
- **Verdict:** A4b is the best "someone else maintains it" option and fixes the prerelease problem, but not the
  dependence the issue is about.

### A5. Own bindings and own native distribution, reusing official artifacts

- **Revision:** one pin (a stable tag, or a commit when a fix cannot wait) in `sdl.env`, the file the browser build
  already reads, becomes the single source of truth for every platform (ADR 0047 kept, now enforced by one file).
- **Natives:** official release assets for Windows, macOS, iOS and Android (hash-pinned; or SDL's `build-release.py`
  on a commit); Linux built in CI with SDL's CMake (ppy's container recipe); browser as today. Packed into
  `MicroEngine.Sdl` (which already ships `SDL3.a`) or a `MicroEngine.Sdl.Native` package, with the NuGet layouts of
  §2.6. MicroEngine does not maintain SDL: it builds two platforms from untouched upstream sources, as it already
  does for one.
- **Bindings:** generated from the pinned headers with ppy's ClangSharp pipeline (MIT, attribution kept) or a smaller
  generator limited to the functions used; compiled into `MicroEngine.Sdl` as internal code, so no binding type
  reaches SDK consumers and no binding package is added. Flags as plain integers remove K-P4-1's shim.
- **AOT/trim/wasm:** internal `LibraryImport` code is trimmed with the assembly; the Mono wasm AOT crash is in
  `SDL3-CS.dll` and must be re-checked on the new assembly (not run).
- **Costs:** initial: generator setup, native packaging for six targets, the Android `SDLActivity` binding, migration
  of the 50–80 ppy-specific sites, CI for Linux natives. Recurring, once automated: one pull request per SDL patch to
  review, plus generator upkeep when SDL headers grow (handled by the generator, not by hand).
- **Risks:** a game that also references another SDL binding package would load two SDL natives of the same file
  name (one wins); dmg handling needs a macOS runner; owning the Android binding of `SDLActivity`; every update is now
  MicroEngine's to run (the automation makes that a review, not a task).

## 4. Comparison

| Criterion | A1 keep ppy | A2 contribute | A3 fork ppy | A4b edwardgushchin | A5 own, official artifacts |
| --- | --- | --- | --- | --- | --- |
| Platforms | all but browser | same | all but browser | all but browser, linux x64/arm64 only | all, browser included |
| SDL line | dev (`main`) | dev | stable possible | stable | stable or any commit |
| Who picks the revision | ppy | ppy | MicroEngine | maintainer | MicroEngine |
| Fix latency | until ppy publishes | days if asked | our CI run | ~2 weeks after tag | our CI run |
| Engine change | none | none | none | 50–80 sites + Android binding | 50–80 sites + Android binding |
| SDK consumers | `ppy.SDL3-CS` transitive | same | new package transitive | new packages transitive | no binding package; one public member changes |
| Native builds owned | browser | browser | all | browser | Linux + browser |
| CI added | none | none | fork CI, all RIDs | none | Linux build, artifact fetch, update workflow |
| Licences | zlib + MIT | same | zlib + MIT | zlib | zlib (+ MIT if ppy's generator reused) |

## 5. Recommendation

**A5, staged, with A2 as the immediate unblock.** It is the only option that removes the intermediary without making
MicroEngine maintain SDL: official artifacts cover four platforms, MicroEngine already builds the browser, and Linux is
one CMake build. The evidence that makes it affordable is §2.2–2.3: the engine needs nothing from 3.5, so it can move
to the stable 3.4 line SDL recommends, whose monthly patches are exactly the cadence an automated update absorbs.

Migration strategy, each stage shippable alone and reversible:

1. **Unblock #247 now (A2):** with the owner's approval, ask ppy for a release from current `main`, then bump the
   package and `sdl.env` together as ADR 0047 says. Independent of the rest.
2. **ADR:** record the decision (who controls the revision, stable line, `sdl.env` as the single pin).
3. **Natives first:** package the official 3.4.x artifacts and a CI-built Linux library; consume them with
   `ExcludeAssets="native"` on ppy. Prove the platform suites (desktop conformance with `MICROENGINE_NATIVE_TESTS=1`,
   browser suites, `platforms.yml` Android and iOS runs) on the stable native. This is A4a, accepted only as a
   transition.
4. **Bindings:** generate from the same tag into `MicroEngine.Sdl` as internal code; migrate the 50–80 ppy-specific
   sites; bind `SDLActivity` from the official AAR; make `SdlRendererDevice.Renderer` internal or `nint` (a breaking
   change listed in the migration notes); drop the K-P4-1 shim; remove the `ppy.SDL3-CS` reference.
5. **Automation:** a scheduled workflow that turns a new `release-3.4.*` tag into a pull request with regenerated
   bindings, fetched and built natives, and the suites run.

If A5's initial cost is judged too high, A4b is the fallback: stable SDL with a maintained binding, at the price of
keeping an intermediary.

## What was not run

- ppy's binding generator on the 3.4.22 headers (needs Docker); SDL's `build-release.py`; any build of the engine
  against a 3.4 native beyond the export and header comparison.
- The iOS slices of the official dmg were not opened; edwardgushchin's bindings were not checked function by function
  against the engine's 175; the Mono wasm AOT crash was not re-tested on any other binding assembly.
- No security advisory policy was found for SDL (no `SECURITY.md`); "security fixes" above means fixes released in
  patch versions.

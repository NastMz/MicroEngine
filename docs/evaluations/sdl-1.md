# SDL-1: how MicroEngine consumes, updates and distributes SDL

Date: 2026-12-05. Branch `docs/sdl-1` (from `main` 3b3ab73). Issue #254, opened because #247 could not be closed by a
package bump. No engine code, package reference or build changed; this is an evaluation, the decision comes after.

Evidence words are used strictly. **Run**: executed here and its output read. **Read**: taken from a file, a
repository or an official page (cited). **Not run**: an inference that no command here proved. The scratch outputs of
the runs (function lists, header declarations, export tables) are not committed; how to reproduce each is stated.

ADR 0047 is not in question: every platform uses the same SDL revision. What is in question is who chooses that
revision and how it reaches each platform.

Scope principle (set by the owner on 2026-12-05, after a first draft): MicroEngine is a general-purpose engine and its
current implementation does not bound what it may need from SDL. What the engine calls today measures the cost and
risk of a migration, never the scope of the bindings, the natives or the update pipeline. Concretely:

- Bindings cover the whole public API of the selected SDL revision. Bindings limited to the functions used today are
  not an option.
- Native builds keep every SDL capability the target platform supports. A capability is disabled only for a technical
  reason (the platform cannot have it, or it conflicts with the .NET runtime there), and the reason is recorded.
- The pipeline is not designed around today's functions, files or subsystems: adding an SDL capability to the engine
  takes changing the revision (when needed) and regenerating, never extending an allow-list.
- Unused code is removed by trimming, NativeAOT and the linkers, where that is technically possible, not by narrowing
  what is shipped.
- A stable SDL release is a choice of stability, not a permanent functional limit (§2.2).

## 1. What happened

- #247 needs SDL commit `c6e0d72` (2026-11-28, libsdl-org/SDL#16844): the premultiplied alpha and premultiplied
  additive cases of the software triangle rasterizer (`SDL_BlitTriangle_Slow`). It is on SDL `main` and in the stable
  release **3.4.22** (2026-12-01). Read: the commit diff and `src/render/software/SDL_triangle.c` at both refs.
- MicroEngine pins `ppy.SDL3-CS` 2026.1002.1, the newest version on nuget.org, built from SDL `ea7a2da`
  (2026-10-01, 3.5.0 development series), which predates the fix. ppy's `master` has not moved since 2026-10-02.
  Read: nuget.org flat container, `ppy/SDL3-CS` commits and `External/SDL` submodule.
- So a fix that exists in two official SDL lines reaches MicroEngine only when an intermediary publishes. Nothing about
  this is specific to the rasterizer: any SDL subsystem, including a security fix, would wait the same way.

The cross-cutting question (every native library, not only SDL) is in [NATIVES-1](natives-1.md); SDL is its
first case.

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

### 2.2 Which SDL 3.5 APIs MicroEngine uses that 3.4 lacks, and what 3.5 adds beyond them

What the current implementation calls: **none of the 3.5 additions.** This proves that moving to 3.4.22 is viable for
the engine as it is; it says nothing about what the engine will need. Run:

- The engine calls 175 distinct SDL functions from 11 files under `src/` (54 SDL_GPU, 36 renderer, 30 video/window,
  22 misc, 13 events/keyboard/text/mouse/clipboard, 12 gamepad/haptics, 9 audio streams). Method: grep of `SDL_*(`
  in `src/**/*.cs`, without `experiments/`, minus comment text and the `SDL_WINDOWPOS_CENTERED_DISPLAY` macro.
- All 175 are declared in the public headers of both `release-3.4.22` (86 headers) and `ea7a2da` (88; 3.5 adds
  `SDL_notification.h` and `SDL_openxr.h`), with identical prototype text. 3.5 adds 45 functions (XR, notifications,
  float viewport and clip rectangles, joystick sensors, CapSense, `SDL_LoadJPG`, form factor); MicroEngine calls none.
- The recent APIs the ARCH-1 spike worried about (`SDL_SetRenderTextureAddressMode`, `SDL_CreateGPURenderState`,
  `SDL_GenerateMipmapsForGPUTexture`, `SDL_GetWindowSafeArea`) are all in 3.4.22.

What the 3.5 series adds that a general-purpose engine may want, by area (Read: the 3.5 headers at `ea7a2da` and
`CMakeLists.txt` on `main`):

| Area | In 3.5, not in 3.4.22 | Engine direction it touches |
| --- | --- | --- |
| GPU in browsers | an experimental WebGPU backend for SDL_GPU, including Emscripten (`SDL_WEBGPU`, `SDL_WEBGPU_EMSCRIPTEN`, `src/gpu/webgpu`) | tier-1 graphics and 3D on the web, today impossible (SDL_GPU has no browser backend in 3.4) |
| XR | `SDL_openxr.h`, `SDL_GPU_OPENXR` | 3D, VR/AR |
| Input | joystick sensors, gamepad CapSense events, form factor | motion controls, new controllers, platform-adaptive UI |
| Rendering | float viewport and clip rectangles | sub-pixel 2D presentation |
| Platform | `SDL_notification.h` | system notifications on desktops and phones |
| Content | `SDL_LoadJPG` | image loading without a separate decoder |

So the version choice is a trade, not a free move: **3.4.x gives stability and monthly fixes; 3.5 gives WebGPU and
OpenXR now, as a prerelease without compatibility guarantees.** Both are legitimate, and the infrastructure must make
either one, and the later move to 3.6.0 (where these 3.5 features land as stable), the same operation: change the pin,
regenerate the bindings, rebuild the natives, run the suites. Under that infrastructure the recommended policy is:

- **Default: the latest stable patch** (3.4.22 today, 3.6.x once released), for the guarantees of §2.1.
- **Exception, deliberate and recorded: a development commit** when a capability the engine is implementing exists
  only in the development series (WebGPU for the browser is the likely first). SDL's condition for prereleases ("only
  use a prerelease if you can guarantee that you will promptly upgrade") is then met by the same update automation,
  and the ADR that takes the exception says when it returns to a stable line.

Neither case touches a list of functions: the bindings already expose the whole API of whatever revision is pinned.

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

Consequence: moving the current implementation to stable SDL 3.4 costs no engine change. SDL does not promise that
3.5-generated bindings run on a 3.4 native, so the bindings must be generated from the headers of the revision that
ships, every time it changes.

### 2.4 How coupled MicroEngine is to ppy's bindings

Read (`SdlPlatform.cs`, `SdlInput.cs`, `SdlTouchScreen.cs`, `SdlWeb.cs`, `SdlGpuDevice.cs`, the Android and iOS
hosts in `MicroEngine.Cli/Hosts`). These counts measure what a change of binding costs the code that exists; they do
not size the bindings or the pipeline (scope principle).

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

Yes, with existing tools. The design rule is that the input is an SDL revision and nothing else: no list of
functions, headers or subsystems that the engine uses.

- **Bindings for the whole public API:** ClangSharpPInvokeGenerator, run directly on the official headers with one
  response file, generates every callable SDL function, type and constant; Run in §6 (1,231 functions on a Windows
  pass, 1,253 with the other platforms' declarations, no hand edits). ppy uses the same tool through its own script,
  plus about 2,600 hand-written lines that §6.3 classifies. What a generator cannot produce from headers is a short,
  fixed list of C constructs (value macros, inline functions, varargs, platform-dependent types), handled once per
  construct, not per engine subsystem.
- **A coverage check instead of an allow-list:** after generation, CI compares the generated imports with the
  functions the revision's headers declare (and with the exports of the official desktop library, as the export
  comparison of §2.3 did); a header function without a binding fails the update. New SDL functions then arrive with
  the revision; no one adds them by hand.
- **Natives:** download the official assets of a tag (or run SDL's `build-release.py` on a commit), build Linux and
  the browser in CI with every capability the platform supports (§2.8), check hashes, pack.
- **Size is the linkers' job:** full bindings cost nothing at run time (an unused `DllImport`/`LibraryImport` is never
  bound). NativeAOT compiles only reachable methods, so unused imports leave no stub (Read:
  [NativeAOT](https://learn.microsoft.com/dotnet/core/deploying/native-aot/)); browser builds already trim the binding
  assembly (`TrimmableAssembly`, ppy declares about 1300 functions today) and `wasm-ld` links only the objects of the
  static `SDL3.a` that the remaining imports reach. Desktop and mobile natives are shared libraries and ship whole,
  which is the point: an engine or game extension can call any SDL function without a new native build. Not run here:
  a size measurement of a full-API binding assembly before and after trimming.
- **The update itself:** a scheduled workflow that sees a new release tag in the selected line, regenerates, rebuilds,
  runs the conformance and browser suites and opens a pull request. The owner then reviews one pull request per SDL
  patch; a move to another line or to a development commit is the same workflow given a different input.

### 2.8 What the native builds disable today

Under the scope principle, each disabled capability needs a technical reason. The desktop and mobile natives come
from ppy with SDL's defaults. The browser build (`src/MicroEngine.Sdl/native/build.sh`) does not meet the principle:
its comment reads "Only what the engine uses on the web is kept". Its options, classified (Read: the script and SDL's
`CMakeLists.txt`):

| Option | Technical reason | Under the principle |
| --- | --- | --- |
| `SDL_THREADS=OFF`, `SDL_PTHREADS=OFF` | the .NET browser runtime is single-threaded; SDL's Emscripten audio then runs in Web Audio's callback | keep, reason recorded |
| `SDL_VULKAN=OFF`, `SDL_RENDER_VULKAN=OFF` | no Vulkan in browsers | keep |
| `SDL_GPU=OFF`, `SDL_RENDER_GPU=OFF` | in 3.4 SDL_GPU has no browser backend; in 3.5 the WebGPU backend exists (experimental) | technical on 3.4; to revisit with WebGPU on a 3.5/3.6 pin |
| `SDL_CAMERA=OFF` | none: SDL has an Emscripten camera backend (`src/camera/emscripten` in 3.4.22) | remove when the build is next changed |
| `SDL_TESTS`, `SDL_EXAMPLES`, `SDL_TEST_LIBRARY`, `SDL_INSTALL=OFF` | build products, not capabilities | keep |

Whether the archive's size grows when camera is kept is for `wasm-ld` to settle: only objects reached from the
bound imports are linked. Not changed under this evaluation.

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
  3.5 headers running on a 3.4 native. Works for the current implementation (proved above), but SDL promises nothing
  for that pairing, the bindings would declare functions the native lacks, and ppy still decides when the managed side
  changes. Fragile.
- **A4b, `edwardgushchin/SDL3-CS`:** tracks stable tags (3.4.20 today), hand-written `LibraryImport`, per-platform
  native packages (Windows, Linux x64/arm64, macOS, Android, iOS, tvOS), zlib, active (release every ~14 days, last
  push 2026-12-01). But it is another intermediary (3.4.22 not packaged yet; built from his SDL fork), and its
  bindings are written by hand: whether each new SDL function is bound depends on its maintainer writing it, which is
  the opposite of taking new capabilities by regenerating. There is no browser build, and the migration touches the
  50–80 ppy-specific sites plus the Android `SDLActivity` binding.
- **Verdict:** A4b is the best "someone else maintains it" option and fixes the prerelease problem, but neither the
  dependence the issue is about nor the full-API requirement of the scope principle.

### A5. Own bindings and own native distribution, reusing official artifacts

- **Revision:** one pin (a stable tag, or a commit when a fix or a capability cannot wait) in `sdl.env`, the file the browser build
  already reads, becomes the single source of truth for every platform (ADR 0047 kept, now enforced by one file).
- **Natives:** official release assets for Windows, macOS, iOS and Android (hash-pinned; or SDL's `build-release.py`
  on a commit), built by SDL with its defaults; Linux built in CI with SDL's CMake and its defaults (ppy's container
  recipe); browser as today minus the capabilities disabled without a technical reason (§2.8). Packed into
  `MicroEngine.Sdl` (which already ships `SDL3.a`) or a `MicroEngine.Sdl.Native` package, with the NuGet layouts of
  §2.6. MicroEngine does not maintain SDL: it builds two platforms from untouched upstream sources, as it already
  does for one.
- **Bindings:** the whole public API of the pinned headers, generated by ClangSharpPInvokeGenerator directly (§6: no
  fork of ppy's script, none of its conveniences), with the coverage check of §2.7 in place of any list. Published as a public assembly in its own
  package, versioned with the SDL revision, so that engine modules, optional packages and games can call an SDL
  capability the engine has not wrapped yet (a generalist engine's extension point), and so that adding one to the
  engine never needs a new binding. Compiling the generated code into `MicroEngine.Sdl` as internal code was
  considered and set aside for that reason: it hides SDL from extensions. Flags as plain integers remove K-P4-1's
  shim.
- **AOT/trim/wasm:** blittable `DllImport` declarations, trimmed when unreached: Run in §6, 0 warnings under NativeAOT
  and trimming, the full-API assembly reduced from 297 KB to 31 KB. The Mono wasm AOT crash is in `SDL3-CS.dll` and
  must be re-checked on the new assembly (not run).
- **Costs:** initial: generator setup, native packaging for six targets, the Android `SDLActivity` binding, migration
  of the 50–80 ppy-specific sites, CI for Linux natives, one more package to publish. Recurring, once automated: one
  pull request per SDL patch to review; the generator's hand-written layer grows only when SDL adds a new kind of
  construct (a new macro pattern, a new ownership rule), not when it adds functions.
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
| New SDL APIs reach the engine | when ppy regenerates | same | by regenerating | when the maintainer writes them | by regenerating |
| Full public API bound | yes (generated) | yes | yes | depends on hand-written coverage | yes (generated, checked) |
| Engine change | none | none | none | 50–80 sites + Android binding | 50–80 sites + Android binding |
| SDK consumers | `ppy.SDL3-CS` transitive | same | new package transitive | new packages transitive | the generated binding package transitive (replaces ppy's) |
| Native builds owned | browser | browser | all | browser | Linux + browser |
| CI added | none | none | fork CI, all RIDs | none | Linux build, artifact fetch, update workflow |
| Licences | zlib + MIT | same | zlib + MIT | zlib | zlib (ClangSharp is a build tool, MIT, not shipped) |

## 5. Recommendation

**A5, staged, with A2 as the immediate unblock.** It is the only option that removes the intermediary without making
MicroEngine maintain SDL: official artifacts cover four platforms, MicroEngine already builds the browser, and Linux is
one CMake build. It is also the only option where a new SDL capability reaches the engine, its packages and its games
by regenerating, with the whole public API bound and no list to extend.

On the version: the current implementation can move to stable 3.4 at no engine cost (§2.2–2.3), so the first pin is
**3.4.22, chosen for stability**. It is not a ceiling: the 3.5 series already carries WebGPU for SDL_GPU and OpenXR
(§2.2), and when the engine takes one of them, the pin moves to a development commit by a recorded exception, or to
3.6.x once released, through the same pipeline.

Migration strategy, each stage shippable alone and reversible:

1. **Unblock #247 now (A2):** with the owner's approval, ask ppy for a release from current `main`, then bump the
   package and `sdl.env` together as ADR 0047 says. Independent of the rest.
2. **ADR:** record the decision: who controls the revision, the version policy, `sdl.env` as the single pin, the
   scope principle (proposed as [ADR 0083](../decisions/0083-sdl-revision-owned-by-microengine.md)).
3. **Natives first:** package the official 3.4.x artifacts and a CI-built Linux library; consume them with
   `ExcludeAssets="native"` on ppy. Prove the platform suites (desktop conformance with `MICROENGINE_NATIVE_TESTS=1`,
   browser suites, `platforms.yml` Android and iOS runs) on the stable native. This is A4a, accepted only as a
   transition.
4. **Bindings:** generate the whole public API of the same tag with ClangSharp into the binding package, with its
   coverage check and the hand-ported macros and inline functions of §6.3; migrate the 50–80 ppy-specific sites to
   .NET's own forms; bind `SDLActivity` from the official AAR; retype
   `SdlRendererDevice.Renderer` to the new binding (a breaking change listed in the migration notes); drop the K-P4-1
   shim; remove the `ppy.SDL3-CS` reference.
5. **Natives without unfounded exclusions:** keep in the browser build every capability §2.8 found disabled without a
   technical reason, and record the reason of each option that stays off.
6. **Automation:** a scheduled workflow that turns a new release of the selected line into a pull request with
   regenerated bindings, fetched and built natives, and the suites run; the same workflow takes a development commit or
   a new line as input.

If A5's initial cost is judged too high, A4b is the fallback: stable SDL with a maintained binding, at the price of
keeping an intermediary.

## 6. Minimal direct consumption: proof of concept

The owner asked why a binding layer is needed at all when .NET has `DllImport`/`LibraryImport`, `NativeLibrary` and
function pointers, and ClangSharp generates declarations from C headers. The answer, Run on Windows x64: **no layer is
needed.** Generated declarations plus .NET's interop consume the official SDL binary directly; what generation cannot
produce is a short list of C constructs, each justified below.

Setup (scratch, outside the repository): official `SDL3-devel-3.4.22-VC.zip` (headers and `SDL3.dll`);
ClangSharpPInvokeGenerator 23.1.5 as a local dotnet tool; one response file (`-x c -std c17`, a three-line wrapper
header including `SDL.h`, `SDL_main.h` and `SDL_vulkan.h`, `--generate macro-bindings disable-runtime-marshalling
file-scoped-namespaces`, `funcs-with-body=false`, four `-D` switches that select SDL's plain declarations over its
analyzer and inline-memcpy macros). The output was compiled as a `net10.0` library with
`[assembly: DisableRuntimeMarshalling]`, `IsTrimmable` and `IsAotCompatible`, with **no hand edits**: 0 errors,
0 warnings.

### 6.1 What is generated

| Item | Count |
| --- | --- |
| Functions declared in the 3.4.22 public headers | 1,272 |
| Generated as blittable `DllImport` (Windows pass) | 1,231; 1,253 with the Android, Linux, iOS and GDK declarations enabled |
| Not generated | 16 variadic, 18 `static inline`, `SDL_main` (the application's entry point), two thread functions that are macros on Windows (their real export is generated) |
| Object-like `#define`s generated | 1,071 of 1,201: 494 constants, 573 UTF-8 string constants (every `SDL_HINT_*` and `SDL_PROP_*`), all `SDL_WINDOW_*` flags as `ulong` |
| Function-like macros generated | 0 of 160; about 74 compute values (versions, pixel formats, audio formats, colour spaces, button masks, time conversions, byte swaps) |

Signatures are blittable throughout: pointers for strings, C `bool` as C# `bool` (one byte under
`DisableRuntimeMarshalling`), 77 callback parameters as `delegate* unmanaged[Cdecl]`, `SDL_Event` as an explicit
128-byte union, no `MarshalAs`. ClangSharp emits `DllImport`, not `LibraryImport`; for blittable signatures the two
compile to the same direct call (`LibraryImport` only adds generated marshalling code, and there is none to add), so
nothing is lost.

### 6.2 Test against the real binaries

A console program called the generated declarations against the official 3.4.22 `SDL3.dll` and against ppy's 3.5.0
`SDL3.dll`: version and revision, a hint set through the generated constant and read back, `SDL_Init`, a software
renderer drawing coloured and textured triangles with each blend mode and reading the pixels back, a user event pushed
and polled through the union, an `SDL_AddEventWatch` callback written as `[UnmanagedCallersOnly]`, and a returned
array freed with `SDL_free`. Run (the NativeAOT executable and the JIT build were both re-run while writing this):

```text
SDL_GetRevision: SDL-release-3.4.22-0-g4efb4a0d9 (libsdl.org)
textured BLEND_PREMULTIPLIED  renderer=software geometry=True pixel=(128,0,127,255) expected~(128,0,127) -> MATCH
textured ADD_PREMULTIPLIED    renderer=software geometry=True pixel=(128,0,255,255) expected~(128,0,255) -> MATCH

SDL_GetRevision: SDL-3.5.0-ea7a2da
textured BLEND_PREMULTIPLIED  renderer=software geometry=True pixel=(128,0,0,128) expected~(128,0,127) -> MISMATCH
textured ADD_PREMULTIPLIED    renderer=software geometry=True pixel=(128,0,0,128) expected~(128,0,255) -> MISMATCH
```

All other cases match on both versions; on 3.5.0 untextured triangles blend correctly, so #247 is the textured
path only. The same generated assembly drove both binaries.

- **NativeAOT** (win-x64): 0 trimming or AOT warnings; a 1.0 MB executable that runs. **Trimmed** self-contained
  build: 0 warnings; the full-API bindings assembly goes from 297,472 to 30,720 bytes. Full coverage costs the
  shipped game nothing.
- Requirement found: an assembly that defines an `[UnmanagedCallersOnly]` callback with `bool` in its signature needs
  `[assembly: DisableRuntimeMarshalling]` itself, or the runtime rejects the callback. One attribute in
  `MicroEngine.Sdl`.

### 6.3 The four kinds of code, separated

**1. Generated automatically** (no human input but the response file): every exported function except the C
constructs below, every struct, union and enum, every object-like constant, every callback type.

**2. SDL particulars that need hand-written code**, each justified:

| Item | Why it cannot be generated | Treatment |
| --- | --- | --- |
| ~74 value macros (`SDL_VERSIONNUM`, `SDL_DEFINE_PIXELFORMAT` family, `SDL_AUDIO_*`, `SDL_WINDOWPOS_CENTERED_DISPLAY`, ...) | preprocessor functions: they exist only in the header, not in the binary | one C# file ported for the whole set (not the used ones), checked in CI against values printed by a C program compiled from the same headers |
| 18 `static inline` functions | compiled into the caller, not exported | same file; ClangSharp's translation of their bodies does not compile (compiler builtins) |
| 16 variadic functions (`SDL_Log*`, `SDL_SetError`, `SDL_snprintf`, ...) | .NET has no portable call to C varargs; the `...V` forms take a `va_list` whose ABI differs on Apple and Linux arm64 | not bound; C# formats the text and hands it to a non-variadic entry point (for logging, the function `SDL_GetDefaultLogOutputFunction` returns) |
| ~30 functions and one struct whose ABI differs between Windows and Unix (`long`, `wchar_t`, `va_list`) | one blittable signature cannot fit both | remap `long` to .NET's `CLong`; generate once per platform family (Windows, Unix) and keep the differing declarations per family, or exclude them (C library helpers such as `SDL_wcs*`, HID strings); a CI comparison of the per-platform outputs catches new ones |
| platform-only declarations (Android 13, iOS 3, Linux 2, GDK 4) | `#ifdef`'d: one host pass sees one platform | one pass with the platform macros defined (1,253 functions, Run) or one pass per platform, marked `[SupportedOSPlatform]` |

**3. ppy's conveniences, not reproduced** (about 1,700 of its 2,600 hand-written lines, Read): `Utf8String`,
`SDLBool`, disposable array wrappers, 42 hand-written enums over `#define` flag groups, `GetText()` and typed event
helpers, a source generator of friendly overloads. .NET covers what the engine needs from them: `u8` literals and the
generated UTF-8 constants for strings in (with `--remap char=byte`, tested, no casts are needed),
`Marshal.PtrToStringUTF8` for strings out, plain `bool` under `DisableRuntimeMarshalling`, `SDL_free` for returned
arrays and strings. Flags become the generated `ulong`/`uint` constants, which also removes the K-P4-1 shim (the
browser interpreter fault was in ppy's 64-bit enum type). The engine's 50–80 ppy-specific call sites change to these
forms; nothing new is layered on top.

**4. Packaging and platform integration**, all with .NET's own items, no code:

| Platform | What it takes |
| --- | --- |
| Windows, Linux, macOS | `runtimes/<rid>/native/` in the package (the official Windows zips, the dmg's macOS slice, a CI Linux build) |
| iOS | the official xcframework as `NativeReference`; the existing `NativeLibrary.SetDllImportResolver` in the iOS host stays |
| Android | the official AAR with `AndroidLibrary Bind="true"` (generates the C# binding of `SDLActivity` from its `classes.jar`, with the seven member removals ppy also needs) and its `libSDL3.so` per ABI as `AndroidNativeLibrary` (the AAR keeps them under `prefab/`). SDL refuses to start when its Java and native versions differ, so both come from the same AAR |
| Browser | unchanged: `build.sh`, `NativeFileReference`, `TrimmableAssembly` |

### 6.4 What this changes in A5

A5 does not rebuild ppy: no fork of its generator script, no conveniences, no source generator. It is the generated
file, a hand-ported file of macros and inline functions, the per-platform-family split of §6.3, and .NET's packaging
items. Two choices remain open for the design, neither blocking: committing the generated code (reviewable diffs) or
generating at build time (no generated code in the repository); and one bindings package for all platforms (with
per-family declarations selected at run time) or per-family assemblies under `runtimes/`.

## What was not run

- ppy's own generator script; SDL's `build-release.py`; the engine itself against a 3.4 native (the proof of concept
  of §6 ran its own program on Windows x64 only; Android and the per-family split were generated, not run).
- The iOS slices of the official dmg were not opened; edwardgushchin's hand-written bindings were not measured for
  coverage of the 3.4.22 headers; the Mono wasm AOT crash was not re-tested on any other binding assembly.
- SDL 3.5's WebGPU backend was read in `CMakeLists.txt` and `src/gpu/webgpu`, not built or run.
- No security advisory policy was found for SDL (no `SECURITY.md`); "security fixes" above means fixes released in
  patch versions.

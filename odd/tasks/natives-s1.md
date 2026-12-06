# NATIVES-S1: SDL on MicroEngine-owned bindings and natives

Objective: the engine calls SDL 3.4.22 through the generated bindings (`natives/sdl/bindings`) and runs on the natives the
pipeline makes (`natives/sdl/native.json`), with `ppy.SDL3-CS` gone (ADR 0083, issue #261, closes #247). Stage T4 of
[NATIVES-1](natives-1.md). Branch `feat/natives-s1`; one pull request, not merged by this session. Test runner:
`dotnet test MicroEngine.slnx -c Release`, the N3 gates (`natives verify`), the browser suites and `platforms.yml`.

## Specs

Quoted from #261 and the owner's request (L1), verbatim.

- S1 Bindings: "The generated SDL bindings package replaces `ppy.SDL3-CS` in `MicroEngine.Sdl`,
  `MicroEngine.Graphics.SdlGpu` and the experiments; call sites move to .NET's own forms (`u8` literals,
  `Marshal.PtrToStringUTF8`, `SDL_free`); `SdlRendererDevice.Renderer` changes type (migration notes)."
- S2 Pin: "Pin SDL 3.4.22 in `sdl.env`; natives from official artifacts where they exist."
- S3 Mobile and browser: "Android: `SDLActivity` from the official AAR; iOS: `NativeReference`; browser build options
  reviewed per SDL-1 §2.8 (only technically justified exclusions)."
- S4 Dependencies: "`ppy.SDL3-CS` leaves the dependencies and the third-party notices; release notes and migration notes
  updated."
- S5 Evidence: "Desktop conformance with `MICROENGINE_NATIVE_TESTS=1`, unit and desktop suites, browser suites and
  packages, Android and iOS runs of `platforms.yml`, a NativeAOT publish of a sample, all on the real engine. Existing
  functional coverage preserved."
- S6 #247: "a test that draws additive and premultiplied shapes on `sdl-software` passes."
- S7 Pipeline changes: "If you need to change the common pipeline mechanism, keep those changes small and name them in
  your PR so the other sessions can merge them."

## Tasks

| ID | Specs | Route | Status | Evidence |
| --- | --- | --- | --- | --- |
| T1 natives consumed as packages | S2, S3, S4 | inline | done | local feed `artifacts/natives/packages`; L3 |
| T2 call sites: MicroEngine.Sdl, tests, samples, CLI hosts | S1 | inline | done | solution builds, 0 warnings; L3 |
| T3 call sites: MicroEngine.Graphics.SdlGpu | S1 | delegated (parallel unit, disjoint project) | done | writer report in L2 |
| T4 call sites: experiments | S1 | delegated (parallel unit, disjoint folder) | done | P5 Android builds on the AAR; L3 |
| T5 Android and iOS hosts | S3 | inline | done (Android local, iOS in CI) | L3 |
| T6 browser: driver-built archive replaces build.sh | S2, S3 | inline | done | L3 |
| T7 #247 test on sdl-software | S6 | inline | done | RED on main, GREEN here; L3 |
| T8 CI and SDK packages | S4, S5 | inline | done (runs on the PR) | L3 |
| T9 docs, notices, release and migration notes | S4 | delegated (parallel with T8) | done | writer report in L3 |
## Log

- L1 (2026-12-05, from the triage session, relaying the owner's "Sí, arráncalas"): "Start S1 on a new branch from
  origin/main. Use the N3 gates for verification, and confirm the #247 blending fix on `sdl-software`. Two other
  sessions are starting U1 (#263, update automation and provenance) and B1 (#264, Box2D onto the pipeline) at the same
  time. If you need to change the common pipeline mechanism, keep those changes small and name them in your PR so the
  other sessions can merge them. Same rules as before: Conventional Commits, no AI attribution, no force-push. Push
  and open the PR when its checks pass locally; do not merge it."
- L2 Design (decided here; NATIVES-1 §6.6 left "how engine packages depend on these packages" to this stage):
  - The bindings project becomes the package `MicroEngine.Native.SDL3` (SDK version). It depends on
    `MicroEngine.Native.SDL3.Desktop` and `.Browser` (the natives `pack` makes), so a desktop or browser game gets
    SDL through `MicroEngine.Sdl` alone. The Android and iOS hosts of `microengine package` reference `.Android` and
    `.iOS` themselves: the hosts are the only net10.0-android/ios projects, and a desktop game restores no mobile
    payload (§6.6's intent; its per-TFM dependency groups would need the bindings to target the mobile frameworks).
  - Inside the repository the native packages come from the local feed `artifacts/natives/packages`
    (`natives build` + `natives pack`), the same packages a game restores; CI makes them in `natives.yml`.
  - `natives/sdl/native.json` is the pin (ADR 0084 superseded `sdl.env` as "the one file"); `sdl.env` and
    `build.sh` go, and ADR 0083 records it.
  - T3 writer: 0 errors, 0 warnings; non-mechanical: hand-encoded `options.Api`, `void*` instead of `nint` for
    uniform data and mapped buffers, property strings copied (owned by SDL, not freed).
- L3 Evidence (2026-12-05):
  - Natives: `natives build sdl` made every runtime here (win-x64, win-arm64, linux-x64, osx-arm64, osx-x64,
    android-arm64, android-x64, ios-arm64, iossimulator-arm64, browser-wasm); `natives pack sdl` packed Desktop,
    Browser, Android and iOS. win-x86 was tried and dropped: its 32-bit MSVC layout changes every `SDL_Event` struct,
    and the merged bindings lost 67 declarations. linux-arm64 is not shipped by this stage.
  - `natives generate sdl`: 2950 declarations, 2536 bound, 87 ported, 327 not bound with a reason; only the runtime
    lists of coverage.md and the packable csproj changed. Driver tests: 38 passed.
  - `MICROENGINE_NATIVE_TESTS=1 dotnet test tests/MicroEngine.Desktop.Tests -c Release`: 796 passed, 0 failed, 83
    skipped (conditions of other systems, Vulkan not available here); SDL3.dll in the output is 3.4.22.
  - #247: `TriangleShapesBlendUnderAlphaAndAdditive` (RendererConformance, every backend) passes on sdl-software
    and on every other backend that ran. On origin/main (ppy, SDL 3.5.0) the same test fails: "premultiplied alpha
    circle: pixel (8,8) is 128,0,0, expected 192,64,64 (±1)".
  - Android: `microengine package android` of Meadow Run builds an APK with SDLActivity bound from the official AAR
    after four package-private fields were removed (`natives/sdl/android/Metadata.xml`). Not run on an emulator here:
    platforms.yml on the pull request does that. iOS is not buildable on this machine; platforms.yml runs it.
  - T9 writer: 18 documentation files; `node site/scripts/snippets.mjs` and `node sdk/version.mjs check` pass.
  - Common pipeline changes (S7), for U1 and B1 to merge: runtimes win-arm64 and osx-x64 (Environment.cs,
    toolchains.json); `natives pack --partial`; `natives pack` evicts the global NuGet cache copy; manifest field
    `package.androidBind` (AAR bound, TransformFile packed); the generated bindings project is a package depending on
    the Desktop and Browser families; `natives/Directory.Build.props`; root Directory.Build.props adds the local feed;
    natives.yml input `gates`; `web/setup.sh` ignores `--no-sdl`.
  - `node sdk/tests/trimmed.mjs --aot` on the local feed: the plain, typed and windowed games compile under NativeAOT
    with no trim or AOT warnings and link native executables; the windowed game plays its script to the end on SDL
    (70 updates, 70 frames) and its captures show the scripted move.
  - `docs/api` regenerated: only the SdlPlatform and SdlRendererDevice pages change.
  - Browser: `web/build.sh --dev` of Meadow Run with SDL from `MicroEngine.Native.SDL3.Browser`, then
    `node web/tests/run.mjs platform scripts repeat keyboard framerate audio gamepad --browsers chrome --games MeadowRun`:
    43 passed, 0 failed (Chrome 158, Windows). Firefox and the other games run in CI on the pull request.
- L4 (2026-12-06, CI of PR #273 at 20a486d9): the per-runtime gates could not restore the bindings, which now depend on
  the native packages made after them; the architecture table did not know `MicroEngine.Native.SDL3`; on the iOS
  simulator codesign refused `SDL3.framework` ("unsealed contents present in the bundle root": CMake, Headers,
  documents and the upstream signature); platforms.yml's N3 runtime jobs failed on macOS (`hdiutil` copied the image
  without its volume folder, unlike 7-Zip) and on Android (the probe, outside the repository, built with the runner's
  SDK 11 instead of global.json's). Fixes: the probes build with `-p:MicroEngineNativesProbe=true`, which drops the
  bindings' native references; the table allows the bindings; shallow frameworks keep only binary, Info.plist and
  resources (`Builder.TrimFramework`, driver test); the disk image is mounted under a root of its own; each probe gets
  the repository's global.json. Local: unit suite 1766 passed, driver tests 39 passed, `generate sdl --check` passes,
  win-x64 layout and smoke pass with no native packages in any feed, the iossimulator framework holds SDL3,
  Info.plist and default.metallib. `The_list_allocates_nothing_per_frame` failed once on Linux and passes here.
- L5 (2026-12-06, CI at 1aa907ba): the bindings job's value check (`dotnet run` of a program on the bindings) also
  restored the native packages; it now passes `MicroEngineNativesProbe` as the probes do. In the iOS simulator the
  probe finished ("probe done") but no line parsed: the console writes through NSLog, which prefixes each line; lines
  are now read from their `layout` or `smoke` word. Local: `generate sdl --check` with no native packages in any feed,
  win-x64 layout and smoke, driver tests 39 pass. iOS is checked only by platforms.yml.
- L6 (2026-12-06, CI after merging main with B1 #275): `generate --check` failed for Box2D, whose committed bindings
  project is not packable, because the generator made every bindings project a package. The package is now opt-in
  (`package.bindingsPackage`, true for SDL); Box2D's project is generated as before. Local: `generate sdl --check` and
  `generate box2d --check` pass, driver tests 43 pass. The Box2D determinism jobs failed only because its natives did.
- L7 (2026-12-06, evidence on GitHub): PR #273 CI at 96ff2171: 79 checks pass, 5 skipped. `platforms.yml` on the
  branch: run 47608862092 at 1aa907ba, iOS Meadow Run and Neon Rift (SDL with Metal; simulator), Android Meadow Run
  (emulator) and web demos on mobile pass (Android Neon Rift passed in run 47607457286); run 47610657617 at 3724e789, the
  native runtime gates (android-x64 on the emulator, osx-arm64, iossimulator-arm64 in the simulator) pass.

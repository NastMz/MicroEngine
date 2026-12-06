# NATIVES-1: one pipeline for native dependencies, SDL first

Objective: acquire, build, generate bindings for, validate and distribute native libraries through one
library-agnostic pipeline with no runtime layer (ADR 0084), and move SDL onto it (ADR 0083, closing #247). Issue
NastMz/MicroEngine#254; stages #258–#264. Branch `docs/sdl-1` for the evaluation and decisions; each stage gets its own
`feat/` branch. Delivery: one pull request per stage, opened only when the owner asks. Test runner:
`dotnet test MicroEngine.slnx -c Release`, plus the per-stage checks of NATIVES-1 §8. Evaluations:
[SDL-1](../../docs/evaluations/sdl-1.md), [NATIVES-1](../../docs/evaluations/natives-1.md).

## Specs

Quoted fragments are the owner's words, verbatim (L1).

- S1 No runtime layer: "La infraestructura común debe ser de generación, compilación, adquisición, validación y
  distribución de dependencias nativas. No debe introducir una nueva capa de abstracción en tiempo de ejecución."
- S2 Full API: "Los bindings deben cubrir toda la API técnicamente representable".
- S3 Limits documented: "Documenta las funciones variádicas y cualquier otra limitación de interoperabilidad. Debe
  existir una estrategia para incorporarlas cuando sean necesarias, sin rediseñar la infraestructura." (NATIVES-1
  §6.4: coverage report and companions.)
- S4 Evidence: "No confundas las capacidades demostradas por la prueba de concepto con las capacidades verificadas del
  motor completo."
- S5 Extensible: "La automatización debe ser extensible … sin incorporar supuestos específicos de SDL en el mecanismo
  común."
- S6 Libraries: "SDL será el primer caso de implementación. SPIRV-Cross será el segundo caso … Conservamos
  HarfBuzzSharp y el paquete oficial de DXC. Box2D deberá aprovechar progresivamente la infraestructura común. La
  continuidad de raylib como backend será una decisión arquitectónica independiente. No la resuelvas dentro de esta
  iniciativa."
- S7 Stages: "Organiza el trabajo en issues independientes y etapas verificables. Puedes proceder inicialmente con la
  infraestructura común y la migración de SDL."
- S8 Platforms: "No declares resueltos los problemas de WebAssembly, Android, iOS o NativeAOT hasta haber ejecutado
  las pruebas correspondientes sobre el motor real. Conserva la cobertura funcional existente y verifica
  específicamente el issue #247."
- S9 Box2D: "Considera Box2D como un precedente y una fuente de evidencia, no como una arquitectura de referencia
  aprobada." Audit it, research alternatives, decide what to reuse, evolve or replace (NATIVES-1 §4–§5).

## Tasks

| ID | Specs | Route | Status | Evidence |
| --- | --- | --- | --- | --- |
| T0 | S9, S3, S6, S7 | inline | done | NATIVES-1 §4–§9, ADR 0084, ADR 0083 accepted; commit 4945e072 and the issue-number follow-up on `docs/sdl-1` |
| T1 N1 #258 | S1, S5, S7 | inline | done | merged with #266 (main 8cac941f); see L3 |
| T2 N2 #259 | S2, S3, S5 | inline | done | merged with #268; see L4, L4b |
| T3 N3 #260 | S4, S5, S8 | inline | done locally; CI and platforms.yml run on its pull request | branch `feat/natives-n3`; see L5 |
| T4 S1 #261 | S2, S4, S8 | inline | done, record `odd/tasks/natives-s1.md` | `feat/natives-s1` |
| T5 P1 #262 | S5, S6 | inline | done locally; CI runs on its pull request | branch `feat/natives-p1`; see L8 |
| T6 U1 #263 | S5 | inline | done locally; the watcher runs on GitHub only once merged (schedule and dispatch need the default branch) | branch `feat/natives-u1`; see L7 |
| T7 B1 #264 | S6, S9 | inline | done locally; CI (Apple rows, Linux and macOS tests) runs on its pull request | branch `feat/natives-b1`; see L6 |

## Log

- L1 (2026-12-05, owner): "Los resultados de la prueba de concepto son suficientes para aprobar la dirección
  arquitectónica. Apruebo el ADR 0082 [now ADR 0083] y la estrategia transversal planteada en NATIVES-1, con las siguientes
  consideraciones: La infraestructura común debe ser de generación, compilación, adquisición, validación y
  distribución de dependencias nativas. No debe introducir una nueva capa de abstracción en tiempo de ejecución. Los
  bindings deben cubrir toda la API técnicamente representable… Documenta las funciones variádicas y cualquier otra
  limitación de interoperabilidad. Debe existir una estrategia para incorporarlas cuando sean necesarias, sin
  rediseñar la infraestructura. No confundas las capacidades demostradas por la prueba de concepto con las
  capacidades verificadas del motor completo. La automatización debe ser extensible… sin incorporar supuestos
  específicos de SDL en el mecanismo común. Respecto al inventario: SDL será el primer caso de implementación.
  SPIRV-Cross será el segundo caso… Conservamos HarfBuzzSharp y el paquete oficial de DXC. Box2D deberá aprovechar
  progresivamente la infraestructura común. La continuidad de raylib como backend será una decisión arquitectónica
  independiente. No la resuelvas dentro de esta iniciativa. Organiza el trabajo en issues independientes y etapas
  verificables. Puedes proceder inicialmente con la infraestructura común y la migración de SDL. No declares
  resueltos los problemas de WebAssembly, Android, iOS o NativeAOT hasta haber ejecutado las pruebas correspondientes
  sobre el motor real. Conserva la cobertura funcional existente y verifica específicamente el issue #247." Plus:
  "Considera Box2D como un precedente y una fuente de evidencia, no como una arquitectura de referencia aprobada.
  Antes de diseñar la infraestructura común: Audita la implementación existente de Box2D… Investiga las alternativas
  disponibles… Determina qué elementos existentes merece la pena reutilizar, cuáles deben evolucionar y cuáles
  conviene reemplazar… Diseña la solución pensando en las necesidades generales de MicroEngine… Actualiza NATIVES-1
  y la estrategia de implementación para reflejar esta consideración."
- L2 (2026-12-05): Box2D audited (read-only, with run history); verified that `validate.yml` never runs `box2d.yml`
  and that ADR 0051 says layer version 3 while `ME_API_VERSION` is 7. NATIVES-1 rewritten from §4; ADR 0084 added;
  ADR 0083 accepted. Issues #258–#264 opened and added to Project 3 (N1 Ready, the rest Backlog); #247 now points at
  #261. Nothing implemented; no engine code changed.
- L2b (2026-12-05): the SDL and pipeline ADRs were renumbered 0083 and 0084: 0082 belongs to the browser audio
  change (PR #257). Quotes of the owner keep the number they used.
- L3 (2026-12-05, owner): "Start N1 stacked". T1 on `feat/natives-n1`, stacked on `docs/sdl-1`.
  Built: `natives/` with the driver `natives/MicroEngine.Natives` (check, list, fetch, build, key, verify, pack,
  outdated), `toolchains.json` (AlmaLinux 9 image pinned by digest, glibc 2.34; the .NET workload's Emscripten) and
  `sdl/native.json` (SDL 3.4.22, commit 4efb4a0d, every hash from the GitHub release's asset digests);
  `tests/MicroEngine.Natives.Tests` (15 tests, one seen failing when the reason check was removed);
  `.github/workflows/natives.yml`, called by `ci.yml` through a new planner check `natives` and by `validate.yml`.
  Run on this Windows machine: every SDL runtime made — win-x64, osx-arm64, ios-arm64, iossimulator-arm64,
  android-arm64, android-x64 from the official artifacts (the dmg read with 7-Zip; the source tarball's `.git-hash`
  matches the pin); browser-wasm built with Emscripten 3.1.56 from the workload (camera on, symbols present, no build
  path in the archive); linux-x64 built in Docker (every video and audio backend on, newest glibc symbol 2.34, no build
  path); `natives verify sdl` ok on all eight; `natives pack sdl` made the Desktop, Browser, Android and iOS packages,
  contents read. Planner tests (`node --test .github/scripts/*.test.mjs`) pass; `actionlint` clean;
  `dotnet build MicroEngine.slnx -c Release` 0 warnings. No engine code changed and nothing uses these natives yet.
  Not run: `natives.yml` on GitHub (needs a push or a pull request, the owner's call); the dmg read with the
  runner's 7-Zip; loading any of these binaries in the engine on any platform (S1, #261); the packages consumed by
  a .NET Android, iOS or browser build (S1).
  Open for later stages: Android `libSDL3.so` from the AAR is unstripped (about 12 MB); the iOS framework carries
  headers and CMake files; actions are still pinned by tag (U1, #263); dnf packages are recorded, not pinned.
- Next: T2 (#259), bindings generation.
- L4 (2026-12-05, owner via the triage session): "Close #258 if it is not closed, then start NATIVES-N2 (#259) on a
  new branch from origin/main … push and open the PR when its checks pass locally, and do not merge it." T2 on
  `feat/natives-n2`.
  Done: `natives generate <library> [--check]` and `natives values <library>`; ClangSharpPInvokeGenerator 23.1.5
  pinned in `toolchains.json` and installed by the driver into its work tree; one pass per runtime (8 clang triples in `toolchains.json`), parsed freestanding with the
  workload clang's builtin headers and `natives/bindings-headers/` (no platform SDK, the same on every host); passes
  merged with Roslyn (annotations, integer casts, literal suffixes and same-sized integers set aside; C `long` as
  `CLong`; platform-only declarations marked `[SupportedOSPlatform]`; real differences dropped with what uses them),
  then compiled, and what C# rejects dropped with the compiler's message. SDL 3.4.22: 2950 declarations in the API
  headers, 2536 bound, 87 macros and inline functions ported by hand (`natives/sdl/bindings/SDL.Macros.cs`), 327 not
  bound, each with its reason in `coverage.md` (typedefs, empty macros, variadic functions, `va_list` and `wchar_t`
  declarations, Vulkan surface functions whose handle is a pointer on one platform and an integer on wasm32,
  SDL_SIZE_MAX, thread-safety and analysis annotations, assertion and generic C macros). The gate fails on a
  declaration with no reason, a stale manifest entry or port, and a port no value check uses. 230 value checks: C
  (Emscripten, linked with the SDL browser runtime, run with Node) and C# agree on all. Companion `SDL3Companion`
  (fixed-format SDL_SetError, SDL_Log, SDL_LogMessage) built into the browser runtime as `SDL3Companion.a` and bound
  (`SDL.Companion.g.cs`, `[SupportedOSPlatform("browser")]`); a companion is built with Emscripten only, because a
  shared-library companion needs the library's link name per platform (`libSDL3.so.0`), which the driver does not
  produce yet. CI: a `bindings` job in `natives.yml` (generate --check and values per library), the planner and
  the evidence key count a library's generated `bindings/` folder (its coverage report included). The bindings
  project is in `MicroEngine.slnx` and builds with 0 warnings; 11 new driver tests (26 in all) pass; `--check` seen
  failing on an edited coverage report and passing once restored.
  Not run: `natives.yml` on GitHub (on the pull request); generation on Linux or macOS (CI runs it on Linux); any
  binding called against a loaded SDL on any runtime, the companion included (S1, #261); the bindings packed or
  consumed by an engine package (S1).
- L4b (2026-12-06): the first CI run of #268 failed in `.NET tests (Linux)` and `Native bindings`: with
  ClangSharpPInvokeGenerator in `.config/dotnet-tools.json`, `dotnet tool restore` on Linux (SDK 10.0.403/404) reports
  the docfx package as holding only `ClangSharpPInvokeGenerator` and fails ("Restore partially failed"); reproduced in
  the `mcr.microsoft.com/dotnet/sdk:10.0` container, not on Windows. Listing docfx first avoids it, but the manifest's
  order is not stable, so the generator left the manifest: `toolchains.json` pins its version and the driver installs
  it with `--tool-path` into its work tree (on Windows the launcher is a `.cmd`). Seen working: install and a
  generation in the Linux container; `generate sdl --check` from a clean tool folder on Windows; driver and planner
  tests.
- L5 (2026-12-05, from the triage session): NATIVES-N3 (#260), "native validation gates on every path": verify
  exports against imports, struct sizes and offsets against the C# layouts, a smoke load on each runtime (desktop,
  browser under Node and in a browser, Android and iOS through platforms.yml), the library's own tests, the release
  path running the same validation as pull requests; "Done when each gate fails on a seeded defect and passes on SDL".
  T3 on `feat/natives-n3`, from `feat/natives-n2`, then `main` once #268 merged.
  Done: `natives verify <library> [rid...] --gates files,exports,layout,smoke,browser-page,tests` (default `files`
  and `exports`); a gate named that cannot run on the machine fails with its reason. The driver reads PE, ELF, Mach-O
  (universal files too) and static archives itself; imports are read from the generated bindings with Roslyn
  (`[DllImport]`, `EntryPoint`, `[SupportedOSPlatform]`). A shared library's exports must each be bound, listed in
  `coverage.md` or in the new `bindings.privateExports` (SDL: `JNI_OnLoad`, `SDL_DYNAPI_entry`, the GDK functions of
  Xbox builds). One probe program per runtime prints the C# layouts and runs `tests.smoke`; the C side is
  `_Static_assert`s of `sizeof`/`offsetof` compiled with the bindings' clang for the runtime's target, so no C program
  has to run on the device. Hosts: desktop natively, browser under Node and in headless Chrome
  (`natives/probe-page.mjs`), an Android APK on a device or emulator (adb, logcat), an iOS simulator app (`simctl
  launch --console-pty`). `tests.suite`: the Linux recipe rebuilt with the suite's options in the container and its
  command run; every runtime is either run or given a reason. `pack` runs the files and exports gates itself.
  CI: the `runtime` job of `natives.yml` runs files and exports on every runtime, and layout, smoke and tests on
  `linux-x64` and `browser-wasm` (browser-page too); `platforms.yml` gains `natives-android` (android-x64 on the
  emulator) and `natives-apple` (osx-arm64 natively, iossimulator-arm64 in the simulator), through
  `natives/verify-runtime.sh`. There is no native release workflow yet; a future one packs through `natives pack`,
  which refuses a runtime whose files or exports fail. 11 new driver tests (37 in all) pass; the solution builds with
  0 warnings.
  Results on SDL 3.4.22, each gate with its seeded defect (run on Windows; Android on a local API 36 x86_64 emulator; the suite in Docker):

  | Gate | Seeded defect: result | SDL: result |
  | --- | --- | --- |
  | exports | an import SDL does not export: FAILED on win-x64 and linux-x64 (1 missing); `JNI_OnLoad` removed from `privateExports`: FAILED (1 export unaccounted for) | ok on all 8 runtimes (win-x64: 1271 symbols, 1202 imports; browser archive and companion archive read) |
  | layout | `SDL_Rect.w` as `long`: FAILED (C asserts `sizeof == 24` and `offsetof(h) == 16` fail) | ok: 120 structs, 828 field offsets on win-x64 (natively), browser-wasm (Node) and android-x64 (emulator, API 36) |
  | smoke | `SDL_GetVersion()` expected 3004023: FAILED on win-x64 and browser-wasm | ok: 4 calls on win-x64 and android-x64, 5 (with the companion) on browser-wasm |
  | browser-page | the same: FAILED in headless Chrome | ok: 5 calls in a page |
  | tests | a suite command that runs no test (`-R ^no_such_test$ --no-tests=error`): FAILED (ctest exit code 8). Two weaker seeds passed and were set aside: `--timeout 0.01` and invalid `SDL_VIDEO_DRIVER`/`SDL_AUDIO_DRIVER` (SDL's tests set their own drivers) | ok: 25 of 25 of SDL's tests in the linux-x64 container |
  | files | a changed `LICENSE.txt`: FAILED (SHA256SUMS) | ok after `natives build` (the key includes the driver's sources) |
  | pack | an import SDL does not export: refused (exit 2) | packs |

  Found by the gates: before `privateExports`, 5 to 7 exports per runtime were in no list; the Android probe first
  aborted in SDL's `JNI_OnLoad`, which needs SDL's Java classes, so the probe now adds the runtime's `.aar` as the
  package does (`AndroidLibrary`).
  Not run: `natives.yml` and `platforms.yml` on GitHub (on the pull request, and platforms.yml by hand); the
  iossimulator-arm64 and osx-arm64 hosts (no Mac here; they fail with their reason on Windows); android-arm64 and
  ios-arm64 on a device (no device; their exports gate runs); the suite on any runtime but linux-x64 (each has its
  reason in the manifest); an engine package calling these natives (#261).
- L6 (2026-12-05, from the triage session): NATIVES-B1 (#264), "move Box2D onto the common native pipeline … and pay
  the audit debts"; "Done when Box2D's suites and determinism comparison are green on every built runtime, in the
  release path too." T7 on `feat/natives-b1`, from `main` 148b935f.
  Done: `natives/box2d/native.json` (Box2D v3.2.0, commit 178495ba, 9 runtimes) replaces `box2d.env` and `build.sh`;
  the layer moved to `natives/box2d/companion/` with a CMake project the recipe names (`"project": "companion"`): one
  shared `me_box2d` exporting the layer and Box2D's API on desktop and Android, two static archives on browser and
  iOS. The C self-test is gone: its determinism hash was already the backend's test
  `The_benchmark_scene_hashes_to_the_bits_every_runtime_computes` (pinned `93f3a79ebf294b23`), which every runtime
  that runs the tests compares itself with. Bindings generated for Box2D (763 declarations, 629 bound, 1 ported
  `B2_DEFAULT_MASK_BITS`, 133 not bound with a reason: inline math, id helpers, macros), checked by the gates only;
  the backend keeps its own P/Invoke.
  Audit debts: `iossimulator-arm64` built and packed, iOS `NativeReference` (`Kind="Static" ForceLoad="true"`) in the
  package targets; Linux built in the AlmaLinux 9 container (glibc 2.34, was ubuntu-22.04's 2.35); `sdk.yml` calls
  `box2d.yml` (natives, gates, tests on Windows/Linux/macOS and Chrome, package check) before it packs;
  `validate.yml` runs it through its SDK check and passes the macOS switch to its natives job; `_Static_assert`s
  that each Box2D id fits `me_native_id`'s 8 bytes; ADR 0051 says layer version 7 (`ME_API_VERSION`) and has an
  amendment for this move; the package lists every file it carries (`NativeFile`), and a test compares that list
  with the manifest's outputs and checks every static archive is linked by the targets.
  Shared driver changes (kept small, no library named): toolchains `msvc`, `android-ndk` (pinned 27.3.13750724,
  API 24, 16 KB pages), `apple` (Xcode 16.4, deployment targets); `runners` per toolchain and `list` printing them;
  `osx-x64` a known runtime; a recipe's `project` (validated, hashed into the key with normalized line endings,
  built with `NATIVES_SOURCE_DIR`); the exports gate reads a runtime of static archives as all its archives; the iOS
  probe links static archives; `pack` emits iOS static archives as `NativeReference Kind="Static" ForceLoad="true"`;
  `bindings-headers/math.h` and `assert.h`. `natives.yml` gained `library`, `apple` and `prefix` inputs and runs each
  row on its toolchain's runner (win-x64 runs layout, smoke and tests natively on Windows); `box2d-natives.yml` is
  gone. 3 driver tests added (40 in all).
  Results (Windows machine; Android NDK 27.3; Docker for Linux):

  | Gate | Seeded defect: result | Box2D: result |
  | --- | --- | --- |
  | exports | an import the layer does not export (`me_no_such_function`): FAILED on win-x64, android-x64, browser-wasm; `me_api_version` removed from the bindings: FAILED (1 export unaccounted for) | ok on win-x64, android-x64, android-arm64 (556 symbols, 555 imports), browser-wasm (box2d.a + me_box2d.a, 1210 symbols), linux-x64 (built in the AlmaLinux 9 container against glibc 2.34; 556 symbols) |
  | layout | `b2Vec2.x` as `double`: FAILED on win-x64 and browser-wasm (`sizeof == 16`, `offsetof(y) == 8`) | ok: 83 structs, 464 field offsets on win-x64 (natively) and browser-wasm (Node) |
  | smoke | `me_api_version()` expected 6: FAILED on win-x64, browser-wasm (Node) and in Chrome | ok: 3 calls on win-x64, browser-wasm, browser page |
  | tests | the suite built with `BOX2D_UNIT_TESTS=OFF`: FAILED (`./bin/test`: no such file, exit code 127) | ok: `./bin/test`, "All Box2D tests passed!", in the linux-x64 container |
  | files | a changed `LICENSE.txt`: FAILED (SHA256SUMS) | ok on every built runtime |
  | pack | the extra import: refused (`natives pack box2d --family Browser`) | |
  | id size asserts | `sizeof( b2BodyId ) < 8`: the win-x64 build fails (C2338), the made runtime untouched | builds everywhere |
  | package list | `iossimulator-arm64/libbox2d.a` dropped from `NativeFile`: FAILED; `libbox2d.a` dropped from the targets: FAILED | 2 tests pass |
  | determinism | pinned hash changed by one digit: FAILED | passes on win-x64 (338 of 338 tests) and in Chrome (334 passed, 2 skipped by design) |

  win-x64's `me_box2d.dll` from MSVC is byte-identical to the old `build.sh` artifact (sha256 ac5b8d2e…), so the
  move changed no bit there. `natives values box2d`: 1 value, 0 differ. Local pack of `MicroEngine.Physics.Box2D`
  holds exactly the made runtimes' files, `LICENSE-box2d.txt` and the targets; with
  `MicroEngineBox2DRequireNatives` it names every missing file. 62 planner tests pass; `actionlint` clean.
  Not run here: the Apple rows (osx-arm64, osx-x64, ios-arm64, iossimulator-arm64: no Mac; built and gated in CI
  and `platforms.yml`), so the iOS package link (`NativeReference`) is unverified until an iOS build references the
  package; Android on a device (exports only; the emulator job of `platforms.yml` builds Box2D with the pinned NDK);
  the C# tests on Linux and macOS (CI); `natives generate --check` on Windows reports every file of every library
  as different while regeneration changes nothing (line endings; the generator is untouched here, CI runs on Linux).
- Next: T4 (#261), the SDL migration.
- L7 (2026-12-05, from the triage session): NATIVES-U1 (#263), "native update automation and provenance": "Implement
  the path that works without the owner's action, and leave the Renovate config ready with a note on what the owner
  must do. Nothing in the common mechanism may name a library." Done when "a simulated upstream release opens a pull
  request that validates". T6 on `feat/natives-u1`, from main 148b935f.
  Done: `natives update <library> [tag] [--pending]` moves a pin to a tag the update policy accepts (the newest by
  default): the commit from `git ls-remote` (an annotated tag's target), tag and version wherever they stand alone in
  the manifest's text (comments and layout kept), every download fetched again and its SHA-256 recorded (one old file
  must stay one file), the source archive's OpenPGP signature checked (optional `upstream.source.signature`: every
  signature must verify with the manifest's keys and come from its fingerprints) and its recorded commit checked;
  nothing written when any fails. A manifest whose tag was moved alone (Renovate) is completed for that tag.
  `outdated --json`; `fetch` checks the signature and commit too. SDL: `signing-keys.asc` holds Sam Lantinga's DSA and
  RSA keys (SDL's `.sig` files carry both signatures; the RSA one is from 2026), and the first smoke call is
  `SDL_GetVersion() == SDL_VERSION` (1) instead of 3004022, so it holds across releases. Workflows:
  `natives-watch.yml` (weekly, by hand, and on `renovate/natives-*` pushes): plan (`outdated --json`, a release whose
  branch exists is not proposed again), update (on `natives/update-<library>-<tag>`: `update`, `generate`, commit,
  push), validate (`natives.yml` on the branch), propose (a pull request; the repository does not let workflows
  create pull requests — `can_approve_pull_request_reviews: false` — so an issue with the compare link instead), and
  a weekly cold rebuild (`natives.yml` with the new `cold` input: no cache, `SHA256SUMS` compared with the cached
  runtime of the same key, `actions/attest-build-provenance` on the files). `natives.yml` and `natives-watch.yml`
  pin actions by commit (latest release of the major already used); `natives.yml` lost its `permissions` block so
  the cold caller can grant `id-token`/`attestations`. `.github/renovate.json` (regex manager on the manifests,
  `helpers:pinGitHubActionDigests`) validated with `renovate-config-validator --strict`; its match tested on SDL's
  manifest with Node. Owner decisions, none needed to run: allow workflows to create pull requests, or a secret
  `NATIVES_UPDATE_TOKEN` (also makes CI run on update branches); installing Renovate plus `NATIVES_WATCHER=renovate`.
  Evidence (Windows): `natives update sdl release-3.4.20` repinned SDL (hashes equal GitHub's asset digests, both
  signatures verified), then `natives update sdl` moved it back to release-3.4.22 and the manifest was byte-for-byte
  the committed one. On 3.4.20: `natives generate` passed the coverage gate (bindings differ only in the version);
  win-x64 built from the official zip passed files, exports, layout (120 structs) and smoke. Seeded: the 3.4.20
  binary against the 3.4.22 bindings fails smoke. 9 new driver tests (46 in all) against a simulated upstream (a
  local Git repository, file:// archives, keys made by gpg): repin with hashes and an annotated tag's commit, a
  tag-only move completed, a source archive recording another commit refused with nothing written, a tag the policy
  refuses, one file becoming two, signatures (a second signature by an unknown key, a signer not listed, a changed
  file); two seeded defects in `Updater.cs` each fail a test. Planner tests 62 pass; actionlint clean.
  Reproducibility, as the cold rebuild checks it: SDL linux-x64 (Docker, about 23 minutes) and browser-wasm
  (Emscripten), each made twice from nothing with `build --force`: the same `SHA256SUMS` both times.
  Not run: `natives-watch.yml` on GitHub (schedule and dispatch exist only once it is on main); the cold rebuild and
  attestations on GitHub; Renovate (not installed); actions outside the two natives workflows are still pinned by tag
  (Renovate's pinning, or a separate change); the Box2D workflows (B1).
- L7b (2026-12-05, owner via the triage session): the owner installed the Renovate app, which opened its onboarding
  pull request #271 (`renovate.json` with `config:recommended`); "Sí, que lo haga U1": the U1 pull request carries the
  final configuration, #271 is neither merged, closed nor pushed to (Renovate closes it once a configuration lands on
  main). Done: `renovate.json` at the root (`.github/renovate.json` removed), validated with
  `renovate-config-validator --strict` as repository configuration. Enabled: the natives regex manager (per library
  and release, Mondays; depName from the repository URL; tags compared with their prefix kept, so SDL's `prerelease-`
  and `preview-` tags are never proposed, checked against SDL's tags), GitHub Actions (pinned by commit, as ADR 0084
  and NATIVES-1 §6.7 decided; one grouped pull request a month), npm and NuGet (minor and patch grouped monthly);
  majors and the .NET SDK only on dependency-dashboard approval; `MicroEngine.*` disabled (sdk/version.mjs owns them);
  `experiments/` ignored; test folders not ignored (the preset's default would skip `tests/` projects); at most 5 open
  and 2 per hour; labels `dependencies`, `natives`, `ci`. The weekly `natives-watch.yml` run now only rebuilds unless
  `NATIVES_WATCHER=schedule`; the driver's watcher stays for rehearsals by hand and as the fallback without Renovate.
  The planner gives a root `renovate.json` no checks (test added).
- 2026-12-05: T4 (#261) implemented on `feat/natives-s1`: the engine calls SDL through `MicroEngine.Native.SDL3` and its
  four native packages; the record and its evidence are `odd/tasks/natives-s1.md`.
- L8 (2026-12-06, from the triage session): NATIVES-P1 (#262), SPIRV-Cross as the pipeline's second library case,
  replacing `Silk.NET.SPIRV.Cross` in `microengine shaders`; done when the command's output is byte-identical before
  and after. Owner's decision, via the triage session: "Owner's decision for NATIVES-P1: option (A). Build
  spirv-cross for win-x64 only, and add one natives.yml call with `library: spirv-cross` to checks.yml and sdk.yml.
  The owner calls this a TEMPORARY patch to unblock P1, not the target. Shader compiling has to become
  cross-platform. That is tracked in NastMz/MicroEngine#279 (SHADERS-XPLAT-1)." The blocker it settles: the
  workflows pack with `apple: false`, which skips a family with Apple-built rows, and the driver and workflows were
  to change only in data. Done on `feat/natives-p1`:
  - `natives/spirv-cross/native.json`: upstream tag `vulkan-sdk-1.3.296.0`, commit `65d73934` (the commit Silk.NET
    2.22's submodule pins, so the output matches), `win-x64` only (MSVC, static CRT, no msvcp/vcruntime imports);
    the linux-x64 and osx recipes stay commented in the manifest under a TEMPORARY #279 note, not yet run through the
    gates. Bindings: 367 declarations, 294 bound, 73 not bound with a reason (`SPVC_MAKE_MSL_VERSION` among them:
    `values` needs an Emscripten runtime this library has none of; the caller writes `2 * 10000 + 1 * 100`).
  - `Shaders.cs` on the generated API; the tool references the bindings project and
    `MicroEngine.Native.SpirvCross.Desktop`. Windows on Arm had Silk's win-arm64 native and now stops with exit code
    3 (the command already needed Windows for DXC); `cli.md`, `render-targets-and-shaders.md` and the release notes
    say so. Part of #279.
  - CI: `checks.yml`, `sdk.yml` and `platforms.yml` each gain a **SPIRV-Cross package** job (`library: spirv-cross`,
    `gates: false`, `apple: false`), each with a TEMPORARY #279 comment; .NET jobs download `<prefix>-*-packages`;
    `sdk.yml` copies only SDL's packages into `sdk-feed`. `changes.mjs` plans dotnet, windows, sdk and natives for the
    manifest and its bindings.
  Evidence: the Silk build and the new build compiled the 14 HLSL files of five folders (SdlGpu, Graphics2D,
  Graphics3D, tests/Shared, samples/Examples): identical SHA-256 for every `.shader`, and `--check` against the
  committed files exits 0 in all five. Gates on win-x64: files, exports (169 imports, 0 missing), layout (17 structs,
  85 offsets), smoke (`spvc_get_version` equals the header's 0.64.0). `natives check` ok; driver tests 52 pass; CLI
  tests pass; `node --test .github/scripts/` 62 pass; actionlint clean; the packed tool holds the SpirvCross
  assembly and `runtimes/win-x64/native/spirv-cross-c-shared.dll` and no Silk. Not run: `generate --check` on
  Windows (line-ending false positive); the CI jobs (they run on the pull request).
- L8b (2026-12-06): the first CI run of #280 failed in `spirv-cross win-x64`: `natives.yml` runs the `tests` gate on
  win-x64, and the driver accepted no `tests.suite` without a Linux-container runtime. The user chose a small driver
  change: a suite may list no `runtimes` and no `command` when every runtime is in `notRun` with its reason
  (`TestsSpec`, test `A_suite_may_run_nowhere_when_every_runtime_says_why`, RED then GREEN; driver tests 53 pass).
  The manifest declares win-x64 as not run, with #279; locally the `tests` gate reports that reason.
- Next: once #279 (SHADERS-XPLAT-1) lands, SPIRV-Cross goes back to every desktop runtime (see L8).

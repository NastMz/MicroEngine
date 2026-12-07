# CI, validation and releases

How MicroEngine is checked and published, and what it costs. Internal document: it is not published on the site.
Decision: [ADR 0013](decisions/0013-ci-cost-and-manual-releases.md). Audit, costs and risks:
[INFRA-1 evaluation](evaluations/infra-1.md). Site build and Vercel settings: [publishing the site](deployment.md).

**In one sentence:** pull requests and `main` run the checks a change needs, once per content; a full validation of
`main` runs every night; everything else (manual validation, experimental platforms, releases) runs only when someone
starts it (the experimental platforms also monthly).

| Flow | Workflow | Starts | Publishes |
| --- | --- | --- | --- |
| Daily CI | [`ci.yml`](../.github/workflows/ci.yml) | every pull request, every push to `main` | site previews; production only when `main` changes the published site, always with the released demos |
| Full validation | [`validate.yml`](../.github/workflows/validate.yml) | every night on `main` (every supported check); Actions → validate → Run workflow (any ref) | nothing |
| Experimental platforms | [`platforms.yml`](../.github/workflows/platforms.yml) | manually, from validate, and on the 1st of each month | nothing |
| Native updates | [`natives-watch.yml`](../.github/workflows/natives-watch.yml) | pushes to Renovate's `renovate/natives-*` branches; by hand; every Monday on `main` (rebuild) | an update branch and its pull request (or an issue), build attestations ([Native updates and provenance](#native-updates-and-provenance)) |
| Release | [`release.yml`](../.github/workflows/release.yml) | Actions → release → Run workflow (ref; version optional) | a demo release and the site that serves it |
| SDK release | [`sdk-release.yml`](../.github/workflows/sdk-release.yml) | after ci passes on `main` (ends at once unless `main` documents an unpublished version), or by hand to resume | the SDK on nuget.org after the `nuget` environment's approval, then the site |
| Rollback | [`rollback.yml`](../.github/workflows/rollback.yml) | manually | an earlier production deployment |

The jobs themselves live in six reusable workflows: [`checks.yml`](../.github/workflows/checks.yml) (.NET, native
Linux, release package builds, site and browsers, browser engine suites), [`natives.yml`](../.github/workflows/natives.yml)
(the native libraries' packages, which `checks.yml`, `sdk.yml` and `platforms.yml` call before every job that builds
.NET, [SDL packages](#sdl-packages)), [`sdk.yml`](../.github/workflows/sdk.yml)
(the SDK packages from outside the repository), [`box2d.yml`](../.github/workflows/box2d.yml) (the Box2D natives,
[Box2D natives](#box2d-natives)) and [`deploy-site.yml`](../.github/workflows/deploy-site.yml) (Vercel). How the three publications relate
and how to run each: [Releasing](releasing.md); decision: [ADR 0022](decisions/0022-release-coordination.md).

**While [`.github/phase-freeze`](../.github/phase-freeze) exists, nothing in this table publishes**, except Rollback:
see [Publication freeze](#publication-freeze).

## Daily CI

```mermaid
flowchart LR
  accTitle: Daily CI
  accDescr: Plan decides the checks, the checks run, the site deploys if needed, and CI result gates everything.
  plan[Plan<br/>paths, evidence,<br/>demo keys] --> linux[.NET Linux]
  linux --> windows[.NET Windows]
  linux --> macos[.NET macOS<br/>informative]
  linux --> native[Native Linux]
  plan --> natives[Natives<br/>changed libraries]
  natives --> sdlpkg[Native packages<br/>made once, cached]
  plan --> sdlpkg
  sdlpkg --> linux
  sdlpkg --> engine[Browser engine<br/>one job per game and browser]
  sdlpkg --> sdk[SDK<br/>Windows, Linux, macOS]
  plan --> box2d[Box2D natives<br/>every runtime]
  plan --> site[Site and browsers]
  windows --> deploy[Deploy]
  native --> deploy
  site --> deploy
  engine --> deploy
  deploy --> result[CI result]
  sdk --> result
  box2d --> result
  natives --> result
```

1. **Plan** runs the planner and release tool tests, checks that every documentation reference names the documented
   SDK version ([`sdk/version.mjs check`](../sdk/version.mjs)), maps the changed paths to checks
   ([`changes.mjs`](../.github/scripts/changes.mjs)), looks up evidence that a needed check already passed for the same
   inputs ([`evidence.mjs`](../.github/scripts/evidence.mjs)), lints the workflows when they changed, and lists each
   game's demo key and the package the site would use ([`demos.mjs plan --policy none`](../site/scripts/demos.mjs)):
   daily CI never builds a release web package ([Demo packages](#demo-packages)).
2. **Checks** run what is needed and not already proven. Windows and native Linux start only after the Linux tests
   pass, so a broken change never occupies a Windows runner. **SDK** (`sdk.yml`) runs beside them when a package
   input changed: pack, check, a game made from the packages on Windows, Linux and macOS, and trimmed and NativeAOT
   programs published and run on Linux ([NativeAOT](#nativeaot)). The **browser engine**
   suites run beside them too, one job per game the change reaches and browser. Every job that builds .NET, the SDK
   check's included, starts after **Native packages**, which `ci.yml` makes once per run, after the `natives` check
   when that runs ([SDL packages](#sdl-packages), [Browser tests](#browser-tests)). **Box2D**
   (`box2d.yml`) runs beside them when Box2D's natives, the physics or what it builds on changed
   ([Box2D natives](#box2d-natives)).
3. **Deploy**: a protected preview for pull requests that change the site; production for pushes to
   `main` that change the published site (documentation, site, game pages). Production always uses the latest
   demo release, and is held (the current deployment stays, with a warning) while the documentation presents an SDK
   version nuget.org does not serve yet or SDK changes are pending
   ([Releasing](releasing.md#documentation-and-releases)), and never while publication is frozen
   ([Publication freeze](#publication-freeze)). The decision is `deployTarget` in
   [`freeze.mjs`](../.github/scripts/freeze.mjs).
4. **CI result** is the gate: it fails if anything needed failed, was cancelled or did not run, or if a wanted
   deployment did not succeed. Its summary says, per check, whether it ran here, was proven by an earlier run (with a
   link) or was not needed, and what the run cost.

Pull requests are cancelled when a newer commit arrives; pushes to `main` are not, because they may deploy.

### What runs for a change

| Change | .NET Linux | .NET Windows | Native Linux | SDK | Browser suites | Browser engine | Deploy |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Engine core (`src/MicroEngine`) | yes | yes | yes | yes | — | all games | — |
| raylib backend (`src/MicroEngine.Raylib`, desktop only) | yes | yes | yes | yes | — | all games | — |
| SDL backend (`src/MicroEngine.Sdl`) | yes | yes | yes | yes | — | all games | — |
| One game's code (`games/<Name>`) | that game's tests | — | that game's captures | — | — | that game | — |
| A game's Markdown or screenshots | — | — | — | — | layout | — | preview, production |
| Engine or backend tests | those tests | yes | backend tests only | — | — | — | — |
| One game's tests | those tests | — | — | — | — | — | — |
| Samples | compile only | — | — | — | — | — | — |
| The tool, the template, SDK tests and the sample they play (`src/MicroEngine.Cli`, `templates/`, `sdk/tests/external.mjs`, `samples/AssetGallery`) | the tool's, template's and sample's tests | the tool's | — | yes | — | browser host only | — |
| Documented SDK version (`sdk/version.json`, `sdk/version.mjs`, `sdk/tests/docs.mjs`) | all, with the documented samples | — | — | — | — | — | — |
| Desktop capture scripts and references (`web/tests`) | — | — | yes | its browser driver only | — | the scenarios, the desktop runner, the suites (`run.mjs`, `mobile.mjs`, `measure.mjs`) and the browser driver | — |
| Web host or toolchain (`web/`) | — | — | — | toolchain, server | all | all games | preview, production |
| Site (`site/`) | — | — | — | — | all | — | preview, production |
| Documentation (`docs/`, other Markdown) | — | — | — | — | layout | — | preview, production |
| Daily workflows (`sdk.yml`, `box2d.yml` and `natives.yml` too), their scripts, build settings | yes | yes | yes | yes | all | all games | preview, production |
| Manual workflows (validate, release, sdk-release, platforms, rollback) | lint only | — | — | — | — | — | — |
| Mobile hosts (`platforms/`) | advisory only: run validate or platforms | — | — | — | — | — | — |
| Task records, experiments (`odd/`, `experiments/`) | — | — | — | — | — | — | — |
| Films' sources (`media/`, rendered and published by hand: [`media/README.md`](../media/README.md)) | — | — | — | — | — | — | — |
| Films' catalog and notice (`media/films.json`, `media/LICENSE`) | — | — | — | layout | — | — | preview, production |
| A path no rule knows | everything | everything | everything | yes | all | all games | preview, production |

No change builds a release web package here: the browser engine column is where a game's code is compiled to
WebAssembly and played ([Demo packages](#demo-packages)).

- **Scope** comes from the project graph ([`projects.mjs`](../.github/scripts/projects.mjs), ADR 0014): the .NET jobs
  run the test projects that reference the changed project, directly or not, and native Linux compares the captures
  of the games it reaches. The engine core reaches everything; the raylib backend reaches every game and the backend
  tests but not the core tests. A file outside every project (build settings, `web/tests`, a new folder) runs
  everything. The Plan summary prints the scope; evidence keys include it.
- **Advisory** means the Plan summary recommends running macOS, Android or iOS. Daily CI never starts an emulator or
  a simulator; it starts a macOS runner only on public runners (below), for the same changes as the advisory, and
  never twice for the same inputs ([Evidence](#evidence-a-check-runs-once-per-content)).
- **Windows** runs for the engine, the backend, their tests and build settings. A game is managed code the Linux
  tests already ran; Windows-only behaviour lives in the engine. Every full validation runs the games' tests on
  Windows.
- **Browser suites** (`site/tests/browser.mjs --suites`): `layout` opens every page at three widths; `play` loads,
  plays, restarts and exits each demo; `touch` checks the touch panels. They run on the packages the site uses
  (each game's current one when stored, else the released one); a release runs all three on exactly the packages it
  publishes.
- **Browser engine** (`web/tests/run.mjs`, [Browser tests](#browser-tests)): one job per game and browser (Chrome
  with the emulated phones and the measurements, Firefox), on a development package built in the job. It plays the games whose own folders changed when every change that needs it
  is a game's; any other input (the engine, the raylib and SDL backends, SDL for the web, the web host and build, the
  suites, an unknown path) plays all four. A change to the desktop launcher alone (`src/MicroEngine.Desktop`) does
  not run it, although its assembly ships in the web packages (so it changes their keys).
- **Box2D** (`box2d.yml`, [Box2D natives](#box2d-natives)) is not a column: it runs for Box2D's manifest and layer
  (`natives/box2d/`), the toolchains and the driver that make them, the Box2D backend (`src/MicroEngine.Physics.Box2D`), the physics contract and what it builds on (`MicroEngine.Kernel`,
  `Scene`, `Physics`, `Physics.Tiles`), their tests and shared suites (`tests/MicroEngine.Physics.Box2D.Tests`,
  `tests/Shared/Physics`), the substitution sample (`samples/PhysicsSubstitution`), the web toolchain its browser
  library is linked with, daily CI itself and a path no rule knows.
- **Natives** (`natives.yml`, [Native dependencies](#native-dependencies)) is not a column either: it runs for the
  manifests, the toolchains and the driver in `natives/` (which also run the .NET tests, for the driver's own), the
  web toolchain, daily CI itself and a path no rule knows. Notes in `natives/` (Markdown) run nothing, except a
  library's generated coverage report (`natives/<library>/bindings/coverage.md`), which the check compares.

### Evidence: a check runs once per content

Each check has a key: a hash of the Git blobs of every file it can read. Files are excluded by rule, not included,
so a new folder is an input until a rule says otherwise; `.github/` is an input of every check.

| Check | Not an input |
| --- | --- |
| `dotnet`, `windows`, `macos` | `docs/`, `site/`, `web/`, `platforms/`, `odd/`, `experiments/`, Markdown (except in a game's `Content/`) |
| `native` | the same, but `web/tests/` is an input |
| `site` | `src/`, `tests/`, `samples/`, `platforms/`, `odd/`, `experiments/`, game files other than Markdown and screenshots; the key adds the demo packages used and the browser suites |
| `sdk` | `docs/`, `site/`, `platforms/`, `games/`, `tests/`, `samples/`, `odd/`, `experiments/`, Markdown outside `src/`, `templates/` and `sdk/` (except `THIRD-PARTY-NOTICES.md`, which the packages ship) |
| `box2d` | `natives/` other than Box2D's folder, the toolchains, the bindings headers and the driver; everything outside `MicroEngine.Physics*`, `Kernel` and `Scene` in `src/`; tests other than the Box2D tests and `tests/Shared`; samples other than `samples/PhysicsSubstitution`; `games/`, `site/`, `platforms/`, `templates/`, `sdk/`, `benchmarks/`, documentation |
| `natives` | `src/`, `tests/`, `games/`, `samples/`, `site/`, `platforms/`, `templates/`, `sdk/`, `benchmarks/`, `packaging/`, `web/` other than its toolchain (`toolchain.env`, `setup.sh`), documentation |
| `web` (browser engine) | `docs/`, `site/`, `platforms/`, `tests/`, `samples/`, `sdk/`, `odd/`, `experiments/`, the Android and iOS hosts, Markdown (except in a game's `Content/`); the key adds the games played |

When a job passes it uploads the artifact `evidence-<check>-<key>` (kept 30 days); the browser engine check records
its evidence only when the job of every game passed. The evidence step is the job's last: a failed step skips it, so
a failure never becomes evidence. Plan skips a needed check when
such an artifact exists, is unexpired, and was produced by a commit with an identical `.github` folder. Each check's
key starts with its name, and the .NET checks add the test projects they ran, so evidence of one platform or of a
narrower run is never taken for another. Examples:

- A pull request that passed its engine tests and then gets a documentation fix runs only the site.
- Merging an up-to-date pull request into `main` re-runs nothing it already passed, macOS included; if `main` moved
  and the merge changes an input, the keys differ and the checks run.
- Any failure to look evidence up (API error, unknown commit) runs the check.

The informative macOS tests (`macos`) use the same mechanism: same inputs as the .NET tests, their own key, recorded
only when they passed. They still never gate: a macOS failure is reported in its job and in **CI result**'s summary,
records no evidence, and runs again on the next push that needs it.

### Demo packages

Packages are keyed by content ([publishing the site](deployment.md#demo-packages-are-addressed-by-content)). Daily
CI and full validation never build a release web package; nothing reads one before a release. What they check
instead, for every game a change reaches, is the game compiled to WebAssembly as a development package (the same
`web/build.sh`, toolchain and `microengine package web`; `--dev` only adds the input scripts and URL parameters the
suites drive) and played in Chrome, Firefox and emulated phones by the browser engine suites. An engine-wide change
plays all four games there.

Release web packages are built by the release workflow, on Linux, for each game whose key is not in the store: a
stored key is reused, a changed or missing one rebuilt, and the new package replaces the game's earlier one. The
release then plays exactly those packages before publishing ([Releases](#releases)). The site in a pull request or a
validation uses each game's current package when it is stored, otherwise the released one, and its build record
(`/play/demos.json`) says which.

## Full validation

Actions → **validate** → Run workflow: a ref, and boxes for each part. Every selected check runs, whatever changed
and whatever evidence exists; nothing is deployed or released. Native downloads that pass their checks are stored
in the integration store (prerelease `demo-artifacts`); a stored package replaces the earlier versions of its game
and target. Release web packages are not built here ([Demo packages](#demo-packages)): to check them without
publishing anything, run the release workflow with **dry run**. The nightly run first sweeps the store down to the
newest and current package of each, since a GitHub release holds at most 1000 assets
([publishing the site](deployment.md)).

**Nightly:** validate also runs every night at 03:17 UTC on `main` with every supported box (.NET, native Linux, web,
SDK, natives, native packages) and no experimental platform, so a drifted reference, runner image or toolchain shows within a
day instead of at the next release. Native packages are keyed by content: a night after a change to their inputs
builds and checks them; a night with no such change finds them stored and does not rebuild them. A red nightly run is
fixed like any failed check, by a pull request.

| Box | Jobs | Support |
| --- | --- | --- |
| .NET | .NET tests on Linux and Windows | supported |
| Native Linux | SDL and raylib under Xvfb: native tests, scripted captures against each backend's Linux reference | supported |
| Web | site; all browser suites in Chrome and Firefox; the browser engine suites on development packages of all four games | supported |
| SDK | `sdk.yml`: the packages packed, checked and used from outside the repository on Windows, Linux and macOS; trimmed and NativeAOT programs published and run on Linux and Windows ([NativeAOT](#nativeaot)) | supported |
| Natives | `natives.yml`: every runtime of every library in `natives/` made, verified and packed ([Native dependencies](#native-dependencies)) | supported |
| Packages | every missing native download built, checked as the file a player downloads (Linux packages also on other distributions) and stored | supported |
| macOS | .NET tests, OpenGL probe, captures when a window can be opened | experimental |
| Android | APK built with the NDK and played on an emulator | experimental |
| iOS | the iOS host in the simulator, headless | experimental |

The **Report by platform** job lists outcome and cost per platform and fails only when a supported check failed;
experimental failures are reported as such and never gate a release. Untick what is not needed: macOS minutes cost
about ten times Linux minutes.

## Platform workflow

[`platforms.yml`](../.github/workflows/platforms.yml) runs macOS, Android, iOS and the web demos on mobile: from validate, manually (each
platform separately), and on the 1st of each month on `main`, to notice runner image and toolchain drift (Xcode,
workloads). It no longer runs weekly or on pull requests: a full run cost about $0.36 before PLATFORM-3, of which the
iOS job's macOS minutes were half. The repository is public now, so hosted runners cost nothing; jobs are tuned for
wall-clock time instead (below). Run it after changing `platforms/`, the SDL or raylib backends, or the desktop launcher.

| Job | Proves |
| --- | --- |
| macOS | build and tests; the 15 scenarios on SDL (Metal) against `sdl-macos-arm64.json`; why raylib can or cannot open a window, and raylib captures when it can |
| Android | APKs on SDL for Meadow Run (code-first) and Neon Rift (content files), or the games listed in the `games` input: installed, started, drawn (captures against the emulator reference `sdl-android-x86_64.json`), audio device, keys, system taps on the confirm control and a finger held on the movement control at the positions the game logs, a scripted two-thumb run, background and back |
| iOS | the same games on SDL in the simulator: installed, started, drawn (captures against `sdl-ios-simulator-arm64.json`: the macOS Metal reference, which the simulator matches pixel for pixel, with its own touch-first Controls screens), audio device, scripted touches on the simulator's layout, background and back |
| Web mobile | the four web demos (development packages) on four emulated phones and tablets in Chrome with real multi-touch (`web/tests/mobile.mjs`); screenshots as an artifact |
| Natives | the [validation gates](../natives/README.md#validation) of every library's runtimes that `natives.yml` cannot run on Linux: `android-x64` on the emulator, `iossimulator-arm64` in the simulator, `osx-arm64` natively (files, exports, struct layouts against C, the manifests' smoke calls; `natives/verify-runtime.sh`) |

Time goes to waiting, not to the checks, so they run side by side wherever results cannot depend on it (PLATFORM-3,
validation runs 41257531549 and 41258648571; the repository is public, so runner minutes are not the constraint):

| Where | How | Before → after |
| --- | --- | --- |
| Scripted captures (`desktop.mjs --jobs`, default up to 4) | Deterministic scripted runs side by side; results print in scenario order | macOS 197 s → 98 s; Native Linux, now with SDL as well as raylib, 148 s → 127 s |
| Site browser checks (`browser.mjs`) | Chrome and Firefox at once; four layout pages at a time in Chrome (one in Firefox, whose WebDriver BiDi loses contexts opened together) | 186 s → 115 s |
| Android, iOS | One job per game | Android 404 s → 258 s and 316 s; iOS 18 min → about 8.5 min each |
| iOS | Xcode pinned (`IOS_XCODE`) instead of found by a failing build; the background check waits for the game's log lines | included above |

Tried and reverted: booting the iOS simulator while the app builds. On the 3-core runner the two compete; the build and
setup steps slowed by more than the boot (about 3.5 minutes) saved. The iOS job's floor is now the simulator boot
plus the AOT build (about 2.7 minutes).

Native Linux in daily CI checks both desktop platforms: raylib against `linux-x64.json` and SDL (OpenGL on Mesa
llvmpipe) against `sdl-linux-x64.json`, plus the native tests of both (`tests/MicroEngine.Raylib.Tests`,
`tests/MicroEngine.Desktop.Tests`): keyboard and sound-server output for each, SDL gamepads, renderer equivalence.

The same job checks the tier-1 graphics device (SDL_GPU) on a software rasterizer: it installs Mesa's Vulkan drivers,
points the Vulkan loader at lavapipe alone (`lvp_icd*.json`, found by pattern because its file name changes between
Mesa versions), logs `vulkaninfo`'s device lines, and runs the `Gpu` test category (`TestCategory=Gpu`: the device
conformance suite on SDL_GPU, the 3D path's properties and a tier-1 game through the launcher) with
`MICROENGINE_GPU_ADAPTER=llvmpipe`, which fails any device whose adapter is not lavapipe. The existing native step
excludes that category. Then it runs the `samples/Slice3D` game with its script on the same adapter and keeps its
capture as the `gpu-captures` artifact; the job summary records the adapter, driver, depth formats and the capture.
The native category's tests of SDL_GPU are skipped where no SDL_GPU driver exists (macOS runners in this job's sense,
machines without Direct3D 12, Vulkan or Metal) and fail under `MICROENGINE_NATIVE_TESTS=1` when the default driver
cannot start.

## SDK checks and releases

| Workflow | When | What |
| --- | --- | --- |
| `sdk.yml` | called by daily CI when a package input changed (the `sdk` check, with evidence, required through **CI result**), by validate, by `sdk-release.yml`, or by hand | makes, verifies and tests the Box2D natives (`box2d.yml`: every runtime for a release, the backend's tests and determinism check on every runtime that runs them; daily CI takes the same runtimes without repeating the Box2D check) and packs every SDK package (`MicroEngine.Physics.Box2D` with those natives, and SDL's packages from `natives.yml` copied into the same feed), checks them (`sdk/tests/packages.mjs`), then on Windows, Linux and macOS installs the tool and template from that feed into a folder outside the repository and creates, builds, runs and packages a game (`sdk/tests/external.mjs`); beside it, publishes trimmed and NativeAOT programs from the feed and runs them (`sdk/tests/trimmed.mjs`, [NativeAOT](#nativeaot)) |
| `sdk-release.yml` | after every ci run that passed for a push to `main`; by hand to resume | preflight (`sdk/version.mjs release-plan`) reads nuget.org and the GitHub release `sdk-v<version>`: nothing to do unless `main` documents a version nuget.org lacks; otherwise checks with `sdk.yml`, drafts, waits for the `nuget` environment's approval, pushes exactly the draft's packages with a one-hour Trusted Publishing key (GitHub OIDC), publishes the release, waits for nuget.org and builds a game and the documented samples from it, then deploys the site |

```mermaid
flowchart LR
  accTitle: SDK release
  accDescr: A merged release pull request passes CI, sdk-release checks and drafts, a person approves, the draft is pushed to nuget.org, verified there, and the site deploys.
  pr[Release pull request<br/>version.mjs release] --> ci[ci on main<br/>CI result]
  ci --> pre[sdk-release<br/>preflight]
  pre -->|nothing public| check[sdk.yml] --> draft[Draft<br/>sdk-v version]
  pre -->|stopped part way| approve
  draft --> approve{nuget environment<br/>approval}
  approve --> push[Push the draft's files<br/>publish the release]
  push --> verify[nuget.org serves it<br/>game and samples from it]
  verify --> site[Production site]
```

The procedure, the versions and recovery are in [Releasing](releasing.md). Nothing in daily CI publishes a package.

### NativeAOT

The SDK does not claim NativeAOT as a target ([AOT-1](evaluations/aot-1.md)); what it states is that saves with
declared types and achievements work in trimmed and NativeAOT programs. This check keeps that true and notices when
an engine change stops a NativeAOT game from starting, by publishing programs and **running the published
executables**, not by compiling them.

**Where.** The `trimmed` job of `sdk.yml` (`node sdk/tests/trimmed.mjs --feed sdk-feed --aot`), beside the external
project. It is not a workflow of its own because everything it needs already exists there:

| Reused | From |
| --- | --- |
| The packages | the `sdk-feed` artifact of the `pack` job; nothing is packed or built from source again |
| When it runs on a pull request | the planner's `sdk` check: `src/` (so `MicroEngine.Saves`, `MicroEngine.Achievements` and every project that sets `IsAotCompatible`), `sdk/` (the script), build settings (`Directory.Build.props`) and the daily workflows; a change to a game, a test, a sample, the site or the documentation does not start it |
| Once per content | the `sdk` evidence, which now also needs this job: a merge does not repeat what its pull request passed |
| The gate | `sdk.yml`'s result: **CI result** in daily CI, **Report by platform** in validate, and the draft of `sdk-release.yml`, which needs the check |
| The toolchains | the runners' own (clang on Linux, Visual Studio's C++ tools on Windows); no workload, no extra action |

No NuGet cache: the script gives its projects a package folder of their own, so that nothing but the feed and nuget.org
can supply a package; a shared cache would defeat that, as in the external project.

**When and on what.**

| Run | Systems | Why |
| --- | --- | --- |
| Daily CI (pull requests, pushes to `main`), when the `sdk` check is needed | Linux | one system is enough to catch a reflection call, a trim warning or a program that no longer starts; Linux runners start and install fastest, and have clang |
| Full validation (nightly, or by hand with the SDK box), `sdk.yml` by hand | Linux and Windows | Windows links with another toolchain (MSVC) against another system's libraries, and runs the saves' file code (atomic replace, a corrupt slot set aside) on another file system; it is what most games ship for |
| SDK release (`sdk-release.yml`, **Check**) | Linux and Windows | a release must not ship what only one system proved; the draft needs the check, so a failure leaves nothing to approve |

`ci.yml` passes `daily: true` to `sdk.yml`; every other caller gets both systems. macOS is not included: it would need
a third runner for a target the SDK does not claim, and no existing job has the feed and nothing else to do. Box2D is
not included either (its natives do not exist for every runtime of this check).

**Time.** The job runs beside the external project jobs and starts when they do, so the check grows only if this job
outlasts them; they install workloads and package a game for every target, and are expected to take longer. The
script itself took 63 s on a development machine (Windows x64, 12 checks: two trimmed publishes, one build, two
NativeAOT publishes, four programs run); with the runner's start, the two set-up actions and the feed download,
expect a few minutes. Measured only locally: the workflow has not run yet, so the first run's durations (and whether
the Linux and Windows runners link as expected) are to be read from it.

**What it checks** (each line is a `PASS` or `FAIL`; one `FAIL` makes the script exit with 1 and the step fail, with
the lines in the job summary):

1. The typed game (its own save types in a `JsonSerializerContext`, achievements) publishes trimmed with every warning
   an error, and the published program prints exactly the expected eight lines: a missing slot, a save, a load, a slot
   an earlier version wrote, a corrupt slot set aside, achievements unlocked, persisted and read from an earlier file.
2. The plain game (the reflection calls) is told so by the analyzers in its own file, and its trimmed program fails
   there.
3. The typed game publishes with NativeAOT without a trim or AOT warning; the publish leaves a native executable and no
   managed assembly of the game; that executable prints the same eight lines and exits with 0.
4. A game with a window (`MicroEngine.Desktop`: an image made in code, an atlas, a synthesized sound, a scene, text)
   publishes with NativeAOT without a warning; its executable plays a script in a hidden window on SDL's CPU renderer
   to `done: 70 updates`; its two captures are pictures (a frame with many different rows, not one colour) and differ,
   so scripted input moved the sprite. The game's source is in the script, not a sample: `samples/` is not an input of
   the `sdk` check, so a copied sample could change without running it.

Programs are started by their published executable, never through `dotnet`. The step keeps the script's exit code
through `tee` (`shell: bash`, which sets `pipefail`).

## Releases

A demo release `v<version>` is a GitHub release holding copies of the approved packages (`<Game>-<key>.tar.gz`
with their manifests), the native downloads (`<Game>-<game version>-<target>.<zip|tar.gz|apk>`, [packaging](../packaging/README.md))
and `release.json` (per game: key, archive SHA-256, the commit that built it, toolchain; per download: file, size,
SHA-256, versions, where it was checked). The **latest published release is what production serves**, and the demo
pages offer exactly its downloads; merging code never changes it.

Two kinds of artifact, never mixed up:

| | Integration packages | Approved packages |
| --- | --- | --- |
| Where | prerelease `demo-artifacts` | release `v<version>` |
| Written by | the release build (web and native), validation (native) | the release workflow only |
| Used by | CI site checks and previews | production |
| Identified by | content key | version, then key and SHA-256 |

### Publishing a release

Actions → **release** → Run workflow:

- **version**: `1.2.0` or `v1.2.0`; must be new. Empty takes the minor after the latest release (`v0.4.0` → `0.5.0`).
- **ref**: whose packages to release, default `main`. It must be on `main` and have a passed `ci` run (`main`'s head
  or a merge commit).
- **dry-run**: everything except deploying and publishing; the draft is discarded.

| Step | What it does | If it fails |
| --- | --- | --- |
| Preflight | version new; ref on `main` with a passed `ci` run; current `main` has a passed `ci` run (its site is deployed) and documents an SDK version nuget.org serves; chooses the downloadable targets (Android only with the signing key); lists missing packages | nothing happened |
| Build | builds only the packages whose key is not stored (a stored key is reused), into the integration store, each replacing its game's (and target's) earlier one: web packages on Linux, and native packages each built, played on its own system and only then stored | nothing public changed |
| Draft | copies every package after checking its archive against its manifest's SHA-256, native ones under player-facing names; writes `release.json`; refuses if any game lacks a package for an offered target | the partial draft is deleted |
| Verify | builds current `main`'s site with the draft's packages, checks every file against the release, downloads and hashes every native package again, runs unit tests, `check-dist` and every browser suite | the draft is discarded |
| Publish | `vercel build` with the draft's packages, every file checked again, staged production deployment, `vercel promote`, then the draft is published as latest | before the promote: nothing public changed; if publishing fails after it, production is rolled back |
| Record or clean up | a published release is written to the summary and each download's public address is checked; otherwise the draft is discarded | the release stays published (site and release agree); the address problem is reported |

Releases run one at a time, and the publish step holds the production lock from its build to the switch. If `main` moves while a release is
verified, it stops before deploying: run it again.

### First release

Until a demo release exists, production deployments from `main` are skipped with a warning and the current
production deployment stays. After this workflow reaches `main` and its `ci` run passes: run release with version
`0.1.0` and ref `main`. It builds the four web packages (and the native downloads validation has not stored yet).

### Rolling back

- **The site:** Actions → rollback (previous production deployment; the Hobby plan allows only that one).
- **The demos:** mark the previous release as latest (GitHub → Releases → edit → "Set as the latest release"), then
  roll back the site, or let the next production deployment pick it up. To publish older code, revert it on `main`
  and release a new version.

## Gates and required checks

`main` is protected by the repository ruleset **main**: changes arrive through pull requests, the **CI result**
check is required, force pushes and deletion are blocked (repository admins can bypass). Within a run, the
workflows are the gate:

| Kind | Examples | Effect |
| --- | --- | --- |
| Required | every needed daily check (the SDK check included); supported checks in validate and release | failure, cancellation or absence stops the deployment, fails **CI result** or refuses the release |
| Legitimately skipped | not needed for the change, or proven by evidence for identical inputs | reported as such in CI result |
| Informative | the Plan's advisory platforms, the cost summary | never blocks |
| Experimental | macOS, Android, iOS | reported per platform, never a gate |

Only **CI result** is required: it always runs and is green only when everything needed passed, so skipped jobs
never block a merge.

## Publication freeze

A long series of merges to `main` that must not reach the public (a reconstruction in progress) is protected by one
checked-in file, [`.github/phase-freeze`](../.github/phase-freeze). Its first line that is neither blank nor a `#`
comment is the reason shown in run summaries. It needs no secret, variable or repository setting.

| While the file exists on the commit | Effect |
| --- | --- |
| `ci.yml`, push to `main` | **Plan** decides `deploy=none` instead of `production` ([`freeze.mjs`](../.github/scripts/freeze.mjs) `deployTarget`); its summary says production was not deployed and why. Every check runs exactly as without the freeze, and **CI result** gates the same way |
| `ci.yml`, pull request | unchanged: the checks and the protected preview run |
| `sdk-release.yml` (after ci, or by hand) | **Preflight** ends with the decision `frozen` and a "Frozen" summary before asking nuget.org or GitHub ([`sdk/version.mjs`](../sdk/version.mjs) `release-plan`); check, draft, publish, verify and site are skipped. The run succeeds: a frozen merge is not a failure |
| `release.yml` | refused in **Preflight**, dry run included, when the file exists on the ref or on `main`: nothing is built, drafted or deployed |
| `rollback.yml` | unchanged: it only returns production to an earlier deployment |
| `validate.yml` (nightly and manual), `platforms.yml` | unchanged: they publish nothing |

Adding or removing the file is a change of its own for the planner (rule "publication freeze"): it builds the site and
checks its page layouts, nothing else.

**Lifting it** is the owner's decision: a pull request that deletes `.github/phase-freeze`. When it merges, `main`'s
ci deploys production with the site `main` accumulated meanwhile (held, as always, while the documentation presents an
SDK version nuget.org does not serve or SDK changes are pending), and sdk-release runs again: if `main` documents a version nuget.org lacks, it
checks, drafts and waits for the `nuget` environment's approval ([Releasing](releasing.md#publication-freeze)). Demo
releases are again possible by hand.

## Public repository

What changes when the repository is public (decision: ADR 0014; publication steps: [PUBLIC-1](evaluations/public-1.md)):

- **Runners.** Standard GitHub-hosted runners are free for public repositories; larger runners are not. Set the
  repository variable `PUBLIC_RUNNERS=true` and daily CI also runs the headless .NET tests on macOS when the engine
  or backend changes: informative, `continue-on-error`, never a gate; a pass is evidence (check `macos`), so a merge
  does not repeat it. Android and iOS stay in `platforms.yml`.
- **macOS runners switched off.** When GitHub has no macOS runner to give (jobs queued until they are cancelled, as
  during its macOS fleet migration on 2026-11-02), set the repository variable `MACOS_RUNNERS=off`: daily CI skips
  the informative macOS tests, the SDK check runs its external project on Windows and Linux only, and the macOS and
  iOS jobs of `platforms.yml` are skipped. Delete the variable to turn them back on; nothing else changes. Native
  macOS and iOS packages (releases) still need a macOS runner and are not skipped.
- **Fork pull requests are untrusted code.** They run under `pull_request` with a read-only token and no secrets;
  no workflow uses `pull_request_target`, and no self-hosted runner exists. Their runs are never accepted as evidence
  and record none; they never write to the demo store (daily CI builds no release package); they get no preview
  deployment.
- **Settings to apply at publication:** Actions → General → "Require approval for all external contributors";
  workflow permissions read-only (already); a ruleset on `main` requiring pull requests and the **CI result**
  check, no force pushes or deletions; private vulnerability reporting and secret scanning with push protection on;
  environments `preview` and `production` limited to `main` and branches of this repository.
- **The demo store becomes public.** Assets of the `demo-artifacts` prerelease are downloadable by anyone, including
  packages of unreleased commits. They carry the third-party notices; production still serves only releases.

## Measuring time

The repository is public, so runner minutes are free; what a change pays is the time it waits: its run's wall clock
and the time its jobs wait for a runner, which grows with the jobs every run starts (a public repository gets a fixed
number of concurrent jobs, fewer on macOS). [ADR 0089](decisions/0089-ci-wall-clock.md) tunes daily CI for that;
[CI-TIME-1](evaluations/ci-time-1.md) has the measurements and how to repeat them.

```bash
node .github/scripts/ci-time.mjs --since 2026-11-22 --save runs.json   # fetch the runs and jobs of a window, print the report
node .github/scripts/ci-time.mjs --data runs.json                      # the report again from saved data
```

The report gives, per workflow and event, wall clock, queue before the first job and jobs per run; per day, the pull
request runs' jobs, wall clock and longest job queue; and per job family (callers and runtimes folded together), how
often it ran, its duration and queue. A family that runs often for seconds after a long queue is a job to fold away.

## Measuring cost

GitHub bills each job, rounded up to whole minutes, at the runner's rate: Linux $0.006, Windows $0.010, macOS
$0.062 per minute ([runner pricing](https://docs.github.com/en/billing/reference/actions-runner-pricing), read
2026-10-31). GitHub Free includes $12 per month for private repositories. Wall-clock duration is not what is billed:
parallel jobs add up, and a 10-second macOS job costs a full macOS minute.

```bash
node .github/scripts/ci-cost.mjs measure <run-id> [<run-id> ...]   # measured: billed minutes and cost of finished runs
node .github/scripts/ci-cost.mjs estimate                          # estimated: every change class, before and after
gh run list -L 20                                                  # run ids
```

Every CI result and validate report includes the cost of its own run. Re-run attempts count each executed job once.

**Real consumption** (the authority; the tools above estimate at list rates):

- github.com/settings/billing → the Actions tab → **View details**, or the **Metered usage** view ("Actions grouped
  by SKU"; filters, group and time frame). **Get usage report** emails a CSV.
- **Budgets and alerts** → **New budget** → Product-level budget, Actions; scope the account or this repository;
  an amount; "Stop usage when budget limit is reached" if available; "Receive budget threshold alerts" (75 %, 90 %,
  100 %). Included-usage alerts at 90 % and 100 % can be switched on separately
  ([budgets](https://docs.github.com/en/billing/how-tos/set-up-budgets)).

## Troubleshooting

| Symptom | Cause | Fix |
| --- | --- | --- |
| Production deployment skipped: "No demo release is published yet" | no release exists | [First release](#first-release) |
| A check you expected did not run | proven by evidence, or not needed | the CI result summary links the run that proved it |
| A check should not have been skipped | a rule in `changes.mjs` or `evidence.mjs` is too narrow | fix the rule and its test; a manual validate run checks everything meanwhile |
| Release refused: "ci has no passed run on main" | the ref is an intermediate commit or its run failed | release `main`'s head or a merge commit |
| Release stopped: "main moved" | a merge landed during the release | run it again |
| Production deployment skipped: "The documentation presents SDK …, which nuget.org does not serve" | a release pull request was merged and is waiting for approval | approve sdk-release, or revert the release pull request ([Releasing](releasing.md)) |
| Release refused: "main documents SDK …" | the same window | let sdk-release finish first |
| Production deployment skipped: "main holds SDK changes that are not released yet" | the release notes list changes under "Next release" | release the SDK, or revert the pending change ([Releasing](releasing.md#documentation-and-releases)) |
| Release refused: "main holds SDK changes that are not released yet" | the same state | release the SDK first |
| sdk-release: "Nothing to release" | the normal outcome of every merge that is not an SDK release | nothing |
| sdk-release refused, or stopped after publishing | a state its preflight cannot repair, or a failed verification | [Releasing, Recovering](releasing.md#recovering) |
| `release-verify` fails | a deployed file differs from the release | nothing was published; inspect the build |
| Site (Chrome and Firefox) fails with `TimeoutError: Timed out after 30000 ms while waiting for the WS endpoint URL to appear in stdout!` after its unit tests passed (known flake, ci run 41540582635) | a browser took longer than puppeteer's default 30 s to start on a busy runner; no check had run | re-run the failed job. The launcher is `launch()` in `site/tests/browser.mjs`, which has no longer timeout or retry yet; the browser engine suites (`web/tests/run.mjs`) give the launch alone 90 s and one retry that prints the browser's output, never retrying a check |
| Browser engine job: a frame difference against the desktop build | the two builds drift in some scrolling scenes (see [Browser tests](#browser-tests)) | reported only; the job's own checks decide pass or fail |

## Engine checks beyond unit tests

Moved from the public testing guide, which is for game developers.

### Native desktop checks

Scripts force actions on `InputMap` and headless tests never open a window, so neither proves that the desktop
backend works on a given system. The native checks do, and on Linux they run under a virtual display (Xvfb) and a
virtual sound server (PulseAudio):

| Check | What it shows | Where it runs |
| --- | --- | --- |
| Scripted scenarios on the desktop build | raylib and SDL draw the 15 browser-test scenarios (138 captures), each compared with its per-system visual reference | Linux automatically (both backends); macOS: SDL against its reference, raylib attempted |
| Keyboard | Key events from the X server (XTEST) reach the game through raylib and through SDL: a held key gives one press, stays down and gives one release; a tap shorter than a frame is still seen; two keys are independent (`KeyboardTests`, `SdlKeyboardTests`) | Linux |
| Audio device | The raylib audio device opens on the sound server instead of falling back to silence | Linux; macOS attempted |
| Audio output | A 440 Hz tone played through the engine, as a sound and as streamed music, is recorded from the virtual sink and recognised by level and frequency, through raylib and through SDL's default device (`AudioTests`, `SdlAudioTests`) | Linux |
| Gamepads | SDL's virtual pads connect, are recognised by family, press, and hand over when one is unplugged (`GamepadTests`) | Linux |
| Native packages | The downloadable package played by its own executable against its target's SDL reference ([packaging](../packaging/README.md)) | validate (nightly on `main`) and release, on each target's runner |

The keyboard and sound-server helpers are shared by both backends' tests (`tests/MicroEngine.Raylib.Tests/Shared`,
linked into `MicroEngine.Desktop.Tests`).

The visual reference keeps, for each capture, its size, a hash of its exact pixels and the mean colour of each cell of
a 32 × 18 grid. A run passes when every capture is there with its size and no cell moved by more than 3 out of 255:
another driver may round blending differently without failing, while a missing sprite, a wrong frame or a changed
HUD digit fails. Exact pixel equality is reported. Windows and Linux are not expected to produce identical pixels,
so each system gets its own reference; hosted Windows runners have no GPU and render with WARP, so their package
checks use `sdl-windows-ci.json`. A change that alters a capture on purpose re-records it in every reference that
holds it (`desktop.mjs --write-reference`, or only the changed entries), the Windows runner one included: that one is
read only by the package checks of validate and release.

### SDL packages

The engine restores SDL from MicroEngine's own packages: the bindings `MicroEngine.Native.SDL3`, which depend on
`MicroEngine.Native.SDL3.Desktop` and `.Browser`, and `.Android` and `.iOS`, which the phone hosts reference
([natives/README.md](../natives/README.md#packages)). Inside the repository they come from the local feed
`artifacts/natives/packages`, which the natives driver makes; nothing builds .NET without it. So `checks.yml`,
`sdk.yml` and `platforms.yml` each start with a `natives` job (**Native packages**), a matrix of two sets that call
[`natives.yml`](../.github/workflows/natives.yml) with `gates: false`: SDL (`apple: false`) and the `microengine`
tool's shader compilers (below). For SDL every runtime is made (official artifacts
extracted, Linux and the browser built; normally cache hits, by `natives key`) and packed, without the validation
gates and the bindings job, which daily CI runs through the planner's `natives` check
([Native dependencies](#native-dependencies)); `natives pack` still checks every runtime's `SHA256SUMS` and exports.
Every job that builds .NET needs it and downloads its artifacts `<prefix>-*-packages` into
`artifacts/natives/packages`. In daily CI `ci.yml` makes them once (job **Native packages**, artifacts
`ci-natives-*-packages`) and passes them to `checks.yml` and `sdk.yml` (input `packages`), whose own `natives` jobs are
then skipped; it starts after the `natives` check when that runs, so the runtimes come from the caches the check just
saved instead of a second build. It runs on every push to `main` too, even when evidence skips every check, so
`main`'s Actions cache, which every pull request reads, holds the packages of the current pins
([ADR 0089](decisions/0089-ci-wall-clock.md)). If it fails, the checks that need it do not run and **CI result** fails.

Such a call is normally one job ([ADR 0089](decisions/0089-ci-wall-clock.md)): without gates, the plan job computes one
key over every runtime's `natives key` and every file a package reads (the `natives/` tree, `Directory.Build.props` and
`.targets`, `global.json`, the web toolchain) and, when a run already packed exactly that, restores the packages from
the Actions cache (`natives-packages-<hash>`) and uploads them; no runtime or pack job starts, and the summary says
"Packages restored". On a miss the runtime jobs and the pack job run as above, and the pack job saves the key (with
gates too, since the bytes are the same). A caller that also needs the runtimes themselves (`runtimes-artifact`, the
daily SDK check's Box2D) gets them as one artifact `<prefix>-runtimes` (`<library>/<rid>`), cached under its own key.
Cold runs neither restore nor save it. Actions caches made on `main` (its pushes and the nightly validation) are
visible to every pull request; a pull request's own are visible only to its later runs, never to another pull request.
The packages keep the SDK's version while their content changes, so the jobs that cache `~/.nuget/packages` delete
`~/.nuget/packages/microengine.native.*` right after restoring it (step **Native packages of this run only**): a restore
always takes the packages this run made. An exclusion in the cache's `path` does not work, since `actions/cache`
archives the folder whole; it let a package with a wrong layout outlive its fix. `sdk.yml` copies them
into `sdk-feed`, the feed the SDK checks install from, and `sdk/version.mjs` lists them among the SDK's packages.

The `microengine` tool restores its shader compilers the same way (`MicroEngine.Native.Dxc.Desktop` and
`MicroEngine.Native.SpirvCross.Desktop`, from `natives/dxc` and `natives/spirv-cross`, ADR 0087), so the same `natives`
jobs have a second set, `tools`, one call for both libraries with `apple: true`: the tool carries both for every desktop
runtime, so the Desktop family is packed only with its macOS runtimes, which are built on macOS runners. Both are built
from their sources and cached by key, so a run after the first one is cache hits; a new DXC pin builds an LLVM fork on
four runners, two of them macOS (about 12 minutes each, the longest native build), which is why daily CI makes it once per
run, after the `natives` check, and keeps `main`'s cache warm. The driver builds Apple runtimes with Make and as many
jobs as the runner has processors: with no count Make runs every job at once, and the LLVM build starved the runner
until it stopped answering. The tool carries the compilers' native files itself, so `sdk.yml` does not copy those
packages into `sdk-feed`.

### Box2D natives

The Box2D physics backend (`MicroEngine.Physics.Box2D`, ADR 0031) calls native Box2D through the engine's own C layer
(`me_box2d`). Both are made by the natives driver like every native dependency ([Native
dependencies](#native-dependencies)): Box2D's manifest, [`natives/box2d/native.json`](../natives/box2d/native.json),
pins the Box2D commit, and its companion project `natives/box2d/companion/` builds the layer with it for every runtime
identifier. [`box2d.yml`](../.github/workflows/box2d.yml) runs `natives.yml` for Box2D alone, then the backend's
tests and package check. Daily CI calls it when the planner's `box2d` check is needed ([What runs for a
change](#what-runs-for-a-change)); `sdk.yml` calls it before it packs, so the package a release publishes (ADR 0051)
holds only natives whose gates, tests and determinism check passed (artifacts `sdk-box2d-natives-box2d-<rid>`, since
one run can call both and artifact names are unique per run); full validation runs it through its SDK check. Daily
CI's SDK check (`daily`) does not repeat it: it takes Box2D's runtimes from `natives.yml` without gates
(`runtimes-artifact`, one job when cached, artifact `sdk-box2d-runtimes`), since the Box2D check runs, with its own
evidence, whenever Box2D's inputs change ([ADR 0089](decisions/0089-ci-wall-clock.md)); it
can also be started by hand (Actions → box2d). Nothing in it publishes: its package stays a workflow artifact and the
artifacts expire. A change to Box2D's manifest or layer, the backend or the substitution sample also runs the SDK
check.

| Job | What it shows |
| --- | --- |
| `natives` (`natives.yml` for `box2d`: one job per runtime on its toolchain's runner: `win-x64` with MSVC on Windows; `linux-x64` in the AlmaLinux 9 container (glibc 2.34); `android-arm64`, `android-x64` with the pinned NDK and `browser-wasm` with Emscripten on Linux; `osx-arm64`, `osx-x64`, `ios-arm64`, `iossimulator-arm64` with the pinned Xcode on macOS) | the library builds; it is cached by `natives key`; its `SHA256SUMS` verify; the validation gates pass: files and exports everywhere, struct layouts and smoke calls on `linux-x64`, `win-x64` and `browser-wasm` (under Node and in Chrome), Box2D's own unit tests on `linux-x64`; the bindings are what the headers generate; artifact `box2d-natives-box2d-<rid>`, 7 days |
| `tests` (Windows, Linux, macOS) | the backend's tests (`tests/MicroEngine.Physics.Box2D.Tests`) pass with that runtime's library, the determinism test included (the benchmark scene's state hash is pinned, so every runtime compares itself with the same value); `MICROENGINE_BOX2D_REQUIRED=1` makes a missing library fail instead of skipping |
| `browser` | the same test classes, determinism included, pass in headless Chrome on the .NET browser runtime (interpreter), Box2D linked statically, so every function of the native layer goes through the interpreter's P/Invoke path |
| `package` | the `MicroEngine.Physics.Box2D` package packs with every runtime made (the files the project lists, which a test compares with the manifest's outputs) and holds the files it must hold; artifact `box2d-package`, 7 days |
| `compare` (**Box2D determinism**) | one table of every runtime's files and toolchain; it fails unless the jobs above passed, and records the evidence of the check |

The macOS and iOS runtimes build only when macOS runners are on (daily CI passes the repository variable
`MACOS_RUNNERS`; a release and a manual run always build them); otherwise they are reported as not built and the
macOS test job does not run.

### Native dependencies

Native libraries consumed from their upstream projects are described as data, one manifest per library
(`natives/<library>/native.json`, [natives/README.md](../natives/README.md), ADR 0084), and made by one driver
(`natives/MicroEngine.Natives`), the program developers run locally the same way. [`natives.yml`](../.github/workflows/natives.yml)
runs it for every runtime of every manifest, each on the runner its toolchain names (`natives/toolchains.json`
`runners`). Daily CI calls it when the planner's `natives` check is needed, for the libraries the change reaches
(`changes.mjs` `natives_libraries`: the libraries whose folders changed, or all of them for the toolchains, the
driver, the shared headers, the web toolchain, daily CI itself or an unknown path; the evidence key includes them);
full validation runs it every night;
`box2d.yml` calls it for Box2D alone ([Box2D natives](#box2d-natives)); it can also be started by hand (Actions →
natives). Nothing in it publishes: the packages stay a workflow artifact and the artifacts expire. The Box2D package
ships Box2D's natives, and the engine restores SDL from these packages ([SDL packages](#sdl-packages)): the jobs that
only need packages call it with `library` naming theirs (a comma-separated list), the `gates` input off (no validation gates, no bindings job) and a
prefix of their own, so their artifact (`<prefix>-packages`) never collides with daily CI's. Runtimes compiled for Apple
run only when macOS runners are on (`MACOS_RUNNERS`); otherwise they are listed as not made and their families are not
packed.

| Job | What it shows |
| --- | --- |
| `plan` | every manifest and the toolchains file are valid (`natives check`); the runtimes to make (`natives list --json`) |
| `runtime` (one per library and runtime, on its toolchain's runner) | official artifacts download with their pinned SHA-256 and the named files are found in them (disk images read with 7-Zip); the other runtimes build: Linux in the pinned AlmaLinux 9 container, whose glibc 2.34 is the oldest supported, and no library may need a newer one; the browser with the .NET workload's Emscripten; Android with the pinned NDK; Windows with MSVC; macOS and iOS with the pinned Xcode. Cached by `natives key` (every input of the runtime's bytes, the driver's sources included); `sha256sum -c` passes on cached and new runtimes alike, and the [validation gates](../natives/README.md#validation) run (`natives verify --gates`): files and exports on every runtime; on `linux-x64`, `browser-wasm` and (on a Windows runner) `win-x64` also the struct layouts against C, the manifest's smoke calls (natively, under Node and in Chrome) and the library's test suite; the other runtimes' layouts and smoke calls run in `platforms.yml`; artifact `natives-<library>-<rid>` (`<prefix>-<library>-<rid>` when a caller names a prefix), 7 days |
| `bindings` | for each library with bindings: the committed C# bindings, the bindings project and the coverage report are what the pinned headers generate (`natives generate --check`, which also fails when a declaration is neither bound, ported nor given a reason), and every ported macro gives the value a C program built from the same headers and linked with the browser runtime prints (`natives values`) |
| `pack` | one NuGet package per library and platform family (`Desktop`, `Browser`, `Android`, `iOS`) from runtimes whose checksums and exports still hold (`natives pack` runs both gates itself, so a future release path runs them too), once `runtime` and `bindings` passed; artifact `natives-packages`, 7 days; records the evidence of the check |

`natives.yml` pins its actions by commit (the comment names the release) and has no `permissions` block of its own:
it takes its caller's (`contents: read` from `ci.yml` and `validate.yml`). Its input `cold`, used only by
[`natives-watch.yml`](#native-updates-and-provenance), skips the cache, makes every runtime from nothing, compares its
`SHA256SUMS` with the cached runtime of the same key (any difference fails: the build is not reproducible or a
toolchain drifted; with no cached runtime it notes that nothing was compared) and attests the files with
`actions/attest-build-provenance` (`SHA256SUMS` as the subjects).

### Native updates and provenance

Upstream releases of the libraries in `natives/` reach `main` as pull requests that `natives.yml` has validated
([natives/README.md](../natives/README.md#updates-and-provenance)). Renovate proposes them ([Dependency
updates](#dependency-updates)): its regex manager reads each manifest's `repository` and `tag` (in that order, with
`version` between them) and moves the tag alone on a branch `renovate/natives-<library>-…`. Its push starts
[`natives-watch.yml`](../.github/workflows/natives-watch.yml), which completes the pin on that branch
(`natives update <library> --pending`: version, commit, URLs and every SHA-256, the source archive's signature and
recorded commit checked; nothing written when any fails), regenerates the bindings, pushes, and runs `natives.yml` on
it. Renovate reads tags with their prefix kept (`release-`, `v`), so SDL's development releases (`prerelease-`,
`preview-`) are never proposed; a tag the manifest's update policy still refuses fails the manifest check on that
branch, and its pull request is closed. Nothing in either names a library.

| Job of `natives-watch.yml` | What it does |
| --- | --- |
| `plan` | by hand, or weekly when the repository variable `NATIVES_WATCHER` is `schedule` (the fallback without Renovate): `natives outdated --json`, the newest tag each policy accepts that is newer than the pin; a release whose branch `natives/update-<library>-<tag>` exists is not proposed again. On a Renovate push: that branch |
| `update` | on the branch (from `main`, or Renovate's): `natives update` (`--pending` on Renovate's), `natives generate` for a library with bindings (a coverage failure is left to the validation), one commit, pushed |
| `validate` | `natives.yml` on the branch: every runtime made and verified, bindings compared, values checked, packed |
| `propose` | not on Renovate's branches, which have their pull request: a pull request whose body gives the validation's result; when the repository does not let workflows create pull requests, an issue "Native update ready: <library> <tag>" with the link that opens it (commented on, not duplicated, later) |
| `rebuild` | every Monday and by hand (`rebuild`): `natives.yml` with `cold`, granted `id-token` and `attestations` write |

By hand: Actions → natives-watch → Run workflow, with a library and optionally a tag its policy accepts (an older one
too: that is how an update is rehearsed without waiting for upstream). Locally the same steps are `natives outdated`,
`natives update <library> [tag]` and `natives generate <library>`. The driver's watcher is kept because it knows each
manifest's update policy and needs nothing installed: it is the rehearsal path and the fallback if Renovate is removed.

On a Renovate branch only the libraries whose manifest the branch moves (compared with the default branch) are
validated, and a push of `natives-watch.yml`'s own commit ("Moved by natives-watch.yml") starts nothing: the run that
pushed it validated it. Daily CI recognizes Renovate's own commit by its diff (a manifest whose `tag` moved and whose
`commit` did not, step **Pending native pins** of Plan): it runs no check on it and **CI result** fails with that reason
until the completed pin arrives, since every check would build the old library under the new tag
([ADR 0089](decisions/0089-ci-wall-clock.md)).

Pushes and pull requests made with the workflow's own token start no workflow, so after `natives-watch.yml` pushes
to a branch, daily CI (and the required **CI result**) runs on it only once someone pushes to it or closes and
reopens its pull request; `validate` is the check meanwhile. A secret `NATIVES_UPDATE_TOKEN` (a fine-grained token or
a GitHub App's, with contents and pull-requests write on this repository) is used instead when it exists, and CI then
runs on its own. The repository does not let workflows create pull requests (Settings → Actions → General), which is
why `propose` falls back to an issue.

### Dependency updates

[Renovate](https://docs.renovatebot.com/) (installed on the repository by the owner, 2026-12-05) reads
[`renovate.json`](../renovate.json). What it proposes arrives as ordinary pull requests and runs the checks its
changed paths need; nothing is merged automatically. A dependency dashboard issue lists what is pending or waiting for
approval.

| Ecosystem | Enabled | How |
| --- | --- | --- |
| Natives (`natives/*/native.json`, regex manager) | yes | one pull request per library and release, Mondays; completed and validated by `natives-watch.yml` ([above](#native-updates-and-provenance)); labels `dependencies`, `natives` |
| GitHub Actions (every workflow) | yes | pinned by commit (ADR 0084) and kept current, all in one pull request on the 1st of the month; label `ci` |
| npm (`site/`, `media/*`, `web/tests`) | yes | minor and patch updates in one pull request a month |
| NuGet (projects, `.config/dotnet-tools.json`) | yes | minor and patch updates in one pull request a month |
| Major updates (Actions, npm, NuGet) and the .NET SDK (`global.json`, which carries the browser workload's Emscripten) | on approval | proposed only once ticked on the dependency dashboard |
| MicroEngine's own packages (`MicroEngine.*` in samples) | no | versioned by `sdk/version.mjs` ([releasing](releasing.md#versions)) |
| `experiments/` | no | not maintained |

At most five Renovate pull requests are open at once and two are opened per hour. Security fixes skip the schedule.

### Browser tests

`web/tests/run.mjs` plays development packages (`web/build.sh --dev`, SDL 3 in WebAssembly) in real browsers. In daily
CI (the **Browser engine** jobs, Chrome and Firefox on a virtual X server with a virtual sound server, Firefox also
under a window manager (Openbox), without which Firefox 160 and later never complete a fullscreen request; one job per
game the change reaches) and in validate (all four games), it runs these suites, and the job fails when any of their checks
fails:

| Suite | What it shows |
| --- | --- |
| `platform` | loading, starting by a gesture, audio running after it, the canvas filling the page and the game frame filling the canvas, about 60 updates per second, held, released and sub-frame key presses, focus loss releasing keys, saves (corrupt and full storage, with Neon Rift's and Meadow Run's), playing again without reloading |
| `scripts` | the games' scripts replayed in the browser to their end; their captures are then compared byte for byte with the same scripts on the SDL desktop build (OpenGL on Mesa, `desktop.mjs --backend sdl` with the same `--out`). The comparison is **measured, not a gate**: on the first runs most captures were identical, but some scrolling scenes drift by a few pixels between the two builds (Meadow Run's level, Neon Rift's stage 1, a few Courtyard Key frames), so differences are listed in the job summary and kept as an artifact |
| `keyboard` | the same scripts typed through the browser's real key events reach the scene the scripted run ends in |
| `framerate` | 60 updates per second whether the page draws every frame, every second or every fourth |
| `audio` | the sound reaching the page's audio output has a measurable level within 15 seconds of the start (the result says when it came: title music is rendered in the background, later on a slow runner); suspended audio is explained and resumed by one click; a hidden page suspends its sound and resumes it when shown |
| `repeat` | each script played twice in fresh pages writes byte-identical captures (scripted runs are deterministic in a page as on desktop) |
| `gamepad` | an emulated standard-mapping gamepad (the Gamepad API, faked in the page): d-pad and left stick held and released, unplugging releases what it held |

Every suite runs in Chrome and in Firefox; each job then plays the game on four emulated phones and tablets
(`web/tests/mobile.mjs`: multi-touch, safe-area insets, rotation, focus loss; Chromium with mobile user agents, not
Safari), which also fails the job, and reports without gating the package's download size, its load and start-up time
and the time inside each frame (`web/tests/measure.mjs`, medians of three runs in Chrome). These are the checks that
made SDL the browser platform in place of raylib (they ran on both until then). Real phones, Safari and iOS are not
checked by CI.

The `autopilot` suite (Neon Rift's autopilot clearing stages 1 to 3) is run by hand:
`node web/tests/run.mjs platform scripts autopilot --browsers chrome,firefox`. Each scenario names a game, a script
and its environment; from the browser test scenarios:

```json
{ "game": "MeadowRun", "script": "smoke.script", "keyboard": true, "env": {} },
{ "game": "CourtyardKey", "script": "boss.script", "env": { "COURTYARD_START": "boss" } },
```

## Documentation checks

- The site build fails when a quoted code block differs from its sample (`site/src/lib/repo-docs.mjs`) or a page links
  to a page or anchor the site does not have (`site/scripts/check-dist.mjs`).
- The Linux .NET job checks that `docs/api` matches the XML comments (`site/scripts/api-reference.mjs --check`) when an
  engine project is tested, and builds the documented samples outside the repository (`sdk/tests/docs.mjs`) when
  `tests/Samples.Tests` is selected. Since ARCH-1 stage 5 (2026-11-05) the required build is against the SDK built from
  source: this commit's packages, packed into the copy's folder and mapped as the only source of every `MicroEngine`
  package, at the version this commit packs. When the documented version is on nuget.org the copies are also built
  from nuget.org at that version. That build is an informative report (`REPORT` lines that do not fail the job) while
  the release notes list SDK changes under `## Next release`: the documentation presents the next release
  ([ADR 0048](decisions/0048-docs-ship-with-the-sdk.md)), so a sample may use an API merged since the last
  publication, which the build against this commit's packages proves. It is also a report while the documented SDK
  version is still the last one published before stage 5 (`reportOnlyVersion` in the script): stage 5 changed public
  APIs the samples use (the synthesizer's namespace, the tile mover's result type). Otherwise, with nothing pending, it
  is required.
- Plan checks that every active documentation reference names the documented SDK version (`sdk/version.mjs check`,
  [Releasing, Versions](releasing.md#versions)).
- The CI planner (`.github/scripts/projects.mjs`) reads the `ProjectReference` items a `Directory.Build.targets` adds,
  so an engine change also selects `tests/Samples.Tests`.

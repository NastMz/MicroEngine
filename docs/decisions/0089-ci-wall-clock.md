# 0089 — CI is tuned for wall clock: cached native packages in one job, native checks per library, browsers in parallel

Status: Proposed (2026-12-07). Amends [ADR 0013](0013-ci-cost-and-manual-releases.md) (evidence by content stays; what a
daily run starts changes) and the CI side of [ADR 0084](0084-common-native-pipeline.md). Measurements:
[CI-TIME-1](../evaluations/ci-time-1.md). Operation: [CI](../ci.md).

## Context

The repository is public: runner minutes are free, and what a change pays is the time it waits. A public repository
gets a fixed number of concurrent jobs (fewer on macOS), so that time grows with the number of jobs every run starts.
After the native pipeline (ADR 0084) reached daily CI, every caller of `natives.yml` without its gates (the SDL and
shader tool packages of `checks.yml`, `sdk.yml` and `platforms.yml`, and Box2D through `sdk.yml`) started one job per
runtime, almost always to restore a cached runtime: on 2026-12-06, 64 % of the pull request jobs were such native jobs,
pull request runs started 49 jobs (median, up to 130), and jobs waited up to an hour for a runner. A daily SDK check
also ran the whole Box2D check (18 jobs) again, and a Renovate bump of one library validated every library, twice.

The macOS runners are the narrowest queue. DXC (an LLVM fork) is built from source for `osx-arm64` and `osx-x64`, and each
build ran for two hours without finishing; a change to its pin was built by every caller at once: three callers (the shader tool packages of
`checks.yml` and `sdk.yml`, and the `natives` check), so six cold macOS builds per push against five macOS runners,
each push cancelling the last. A pull request's caches are invisible to other pull requests, and no run on `main` had
made the macOS runtimes, so every pull request that needed the tool's packages started those builds again. The builds
that did get a runner failed after two hours ("The hosted runner lost communication with the server", three of them in
ci run 47717265632): the driver built Apple runtimes with `cmake --build --parallel` and no count, which gives Make
unlimited jobs, so the LLVM build starved the runner.

## Decision

- **Cached native packages in one job.** A call of `natives.yml` without its gates computes, in its plan job, one key
  over every runtime's `natives key` and every file a package reads (the `natives/` tree, the build settings, the web
  toolchain). When a run already packed exactly that, the plan job restores the packages (and the runtimes, when the
  caller asks for them) from the Actions cache and no runtime or pack job starts. Otherwise the jobs run as before and
  the pack job saves the key. Calls with gates (the `natives` and `box2d` checks, validation, releases) and cold
  rebuilds never take this path.
- **Native packages once per run, and `main` keeps them.** Daily CI makes the packages its jobs restore (SDL without
  its Apple runtimes; DXC and SPIRV-Cross with them) in one job of `ci.yml`, after the `natives` check when it runs
  (whose runtime caches it then restores), and passes them to `checks.yml` and `sdk.yml`. The job also runs on every
  push to `main`, so the Actions cache every pull request reads holds the packages of the current pins.
- **The driver gives Apple builds a job count** (the runner's processors), as Ninja on Linux and MSBuild on Windows
  already have one. The driver is an input of every runtime's key, so every library's runtimes are made again once.
- **The daily SDK check reuses Box2D's natives.** In daily CI `sdk.yml` takes Box2D's runtimes from `natives.yml`
  without gates (one job when cached) instead of running `box2d.yml`; the Box2D check (its gates, tests and determinism
  comparison) runs on its own, with its own evidence, whenever its inputs change. Validation and the SDK release still
  run `box2d.yml` before packing, so a published package holds only natives that passed all of it.
- **Native checks per library.** The planner names the libraries a change reaches (`natives_libraries`: the libraries
  whose folder changed, or all of them for the toolchains, the driver, the web toolchain, daily CI itself or an unknown
  path); the `natives` check validates only those, and its evidence key includes them.
- **Pending native pins run nothing.** A pull request whose manifest moved its tag but not its commit (Renovate's own
  commit, which `natives-watch.yml` completes moments later) runs no check, and **CI result** fails until the completed
  pin arrives. `natives-watch.yml` validates only the libraries a Renovate branch moves and does not run again for its
  own commit.
- **Browsers in parallel.** The browser engine suites run as one job per game and browser (Chrome, with the emulated
  phones and the measurements; Firefox), instead of one job per game running both browsers in turn.
- **Measured, repeatedly.** `.github/scripts/ci-time.mjs` reports wall clock, queue and jobs per workflow, job family and
  day; the evaluation says how to repeat the analysis.

## Alternatives considered

- **The packages cache alone, each caller making its own**: one job per caller on a hit, but on a miss every caller
  builds the same runtimes at once, which for DXC means several macOS runners per caller, and a pull request's cache
  never reaches another pull request. Kept for the other callers (validate, platforms, release), which run off hours
  or by hand on `main`'s cache.
- **Taking DXC's macOS runtimes out of daily CI**: the SDK check verifies that the tool package carries the compilers
  for every desktop system (`sdk/tests/packages.mjs`), so a pin that cannot be built for macOS would only be found at
  release.
- **Restoring each runtime's own cache in one job**: `actions/cache` restores one key per step, and the runtimes of a
  library are data (`natives list`), not steps.
- **Running Chrome and Firefox side by side in one job**: the `framerate` and `audio` suites measure time on a shared
  runner, so two browsers at once could fail them; separate jobs cost only a second setup.
- **Fewer browsers or games in daily CI**: a loss of coverage the owner has not accepted; wall clock was recovered
  without it.

## Consequences

- A pull request that needs the .NET jobs, the SDK and Box2D starts about a third of the jobs it did, and its .NET jobs
  no longer wait for a chain of native jobs (see the evaluation for the measured before and after).
- The browser engine check's critical path is its slower browser (Firefox) instead of both browsers in turn.
- A Renovate bump of one native library runs that library's validation (in `natives-watch.yml` and once in daily CI on
  the completed pin), the .NET checks its rule names and the SDK check; never every library.
- In daily CI a regression that only Box2D's gates, tests or determinism check would catch is caught by the Box2D check,
  which runs when Box2D's inputs change; the SDK check alone no longer repeats them.
- A change to a DXC pin still builds DXC for macOS on its pull request (once, after the `natives` check) and once more
  on `main` after the merge, since the pull request's caches are not visible there; every later pull request restores
  them.
- Every push to `main` starts the packages job (one job per set when cached), even when evidence skips every check.
- The packages cache adds one entry per distinct set of runtime keys to the repository's Actions cache (10 GB, least
  recently used first); a miss costs the old path, never a wrong package, since the key covers every input.

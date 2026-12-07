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

## Decision

- **Cached native packages in one job.** A call of `natives.yml` without its gates computes, in its plan job, one key
  over every runtime's `natives key` and every file a package reads (the `natives/` tree, the build settings, the web
  toolchain). When a run already packed exactly that, the plan job restores the packages (and the runtimes, when the
  caller asks for them) from the Actions cache and no runtime or pack job starts. Otherwise the jobs run as before and
  the pack job saves the key. Calls with gates (the `natives` and `box2d` checks, validation, releases) and cold
  rebuilds never take this path.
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

- **One package job per run, shared by every caller** (the SDL packages made once in `ci.yml` and passed to
  `checks.yml` and `sdk.yml`): saves one job more per caller, but every other caller (validate, platforms, release)
  would need the same wiring. The cache makes each call one job without changing the callers.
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
- The packages cache adds one entry per distinct set of runtime keys to the repository's Actions cache (10 GB, least
  recently used first); a miss costs the old path, never a wrong package, since the key covers every input.

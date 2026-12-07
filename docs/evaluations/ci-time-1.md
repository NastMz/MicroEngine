# CI-TIME-1: where daily CI's wall clock goes, and what was changed

Date: 2026-12-07. Branch `feat/ci-wall-clock`. Decision: [ADR 0089](../decisions/0089-ci-wall-clock.md). Operation:
[CI](../ci.md). Earlier cost work: [INFRA-1](infra-1.md) (ADR 0013), PLATFORM-3 (`docs/ci.md`, "Platform workflow").

Evidence words: **Run** (executed, output read), **Read** (file or API data, cited), **Not run** (inference).

## 1. Question

The repository is public, so runner minutes are free (ADR 0014). What a change pays is wall clock: its run's duration
and the time its jobs wait for a runner. In early December the queue congested: a pull request's `ci` run sat queued
for a long time, and a Renovate bump of one native library (#288, SPIRV-Cross) started `ci` and `natives-watch`. The
question: which jobs run without their inputs changing, which checks repeat across workflows, which caches are missing,
which serial work could run in parallel, and what a native bump should cost.

## 2. Method

Every run created from 2026-11-22 to 2026-12-07 00:45 UTC was fetched with its jobs from the GitHub API (197 runs of
`ci`, `validate`, `platforms` and `natives-watch`; `sdk-release` only checks whether to publish and was left out; 4 runs
whose job list the API refused were skipped). Read. The script is now
[`ci-time.mjs`](../../.github/scripts/ci-time.mjs) (section 7). Wall clock is a finished, not cancelled run's start to
its last update; queue is a job's creation to its start.

## 3. Before

### 3.1 Runs

| Workflow | Event | Runs | Wall p50 | Wall p90 | Jobs ran p50 |
| --- | --- | --- | --- | --- | --- |
| ci | pull request | 110 | 19.4 min | 24.9 min | 28 |
| ci | push to `main` | 59 | 0.9 min | 16.5 min | 3 |
| validate | nightly | 14 | 21.4 min | 23.7 min | 26 |
| platforms | manual | 12 | 17.6 min | 119 min | 6 |

Pushes to `main` cost almost nothing: evidence (ADR 0013) already skips what the pull request passed. Read. The pull
requests are where the time goes, and they changed when the native pipeline reached daily CI (natives S1, B1, P1 and
the shader tools, 2026-12-05 and 06):

| Pull request runs | Runs | Jobs ran p50 | Wall p50 | Wall p90 | .NET Linux starts after (p50, p90) | Longest job queue (max) |
| --- | --- | --- | --- | --- | --- | --- |
| 2026-11-22 to 12-04 | 31 | 13 | 19.6 min | 24.9 min | 0.5, 0.6 min | 10 min |
| 2026-12-05 | 21 | 24 | 19.4 min | 21.3 min | 0.5, 0.6 min | 3 min |
| 2026-12-06 | 56 | 49 | 19.7 min | 28.4 min | 0.9, 4.2 min | 62 min |

On 2026-12-06 single runs started up to 130 jobs and took up to 85 minutes (runs 47707921831, 47715203910), almost all
of it waiting. Read.

### 3.2 What the jobs were

- **Native jobs that restore a cache.** On 2026-12-06, 1,864 of the 2,893 jobs pull request runs started (64 %) were
  `natives.yml` jobs: a plan job, one job per runtime and a pack job, for every caller. Each runtime job took 15 to 45 s
  and found its runtime cached (302 of the 334 "Make" steps of `checks.yml`'s package jobs took under 15 s), after a median queue of 136 s (p90
  456 s) behind the other runs' jobs. A run that needed the .NET jobs, the SDK and Box2D started SDL's packages twice
  (12 jobs each, `checks.yml` and `sdk.yml`), SPIRV-Cross's twice (3 each), the whole Box2D check inside `sdk.yml`
  (18) and, when Box2D changed, the Box2D check again (12) and the `natives` check (21). On the macOS runners, which a
  public repository gets fewer of, 453 jobs waited a median 22 s but 19 minutes at p90. Read.
- **The Box2D check twice.** `sdk.yml` called `box2d.yml` on every SDK check (53 runs: natives for every runtime with
  their gates, tests on three systems and in Chrome, package, comparison), and 9 of those runs also ran the Box2D check
  itself on the same content. Their Box2D runtime jobs alone took 1,390 runner-minutes over the window. Read.
- **The critical path is the browser engine.** The slowest browser engine job (one per game) took 17.7 to 18.2 minutes
  (p50) in every period: Chrome suites (371 s in CourtyardKey's run 47616085688) then Firefox suites (401 s) in the same
  job, then phones (60 s), measurements (26 s) and the frame comparison (31 s). The .NET jobs (5 to 8 minutes), native
  Linux (5) and the SDK (4 after packing) all finish earlier. Read.
- **Cancelled runs** (29, superseded by a newer commit: the concurrency group works) had used 3,736 runner-minutes,
  mostly native and browser jobs of runs that were already queued behind others. Read.
- **Caches** exist where they matter: NuGet (excluding MicroEngine's native packages, which keep the SDK version while
  their content changes), npm, the web toolchain (`web-tools-*`) and every native runtime (`natives-<key>`), DXC
  included. What was missing was a cache one level up, for the packed result. Read.

### 3.3 A native bump (Renovate #288)

The branch moves `natives/spirv-cross/native.json`'s tag only. Read. Before this change it started:

| Where | What | Needed |
| --- | --- | --- |
| `ci` on Renovate's commit | .NET Linux and Windows, the SDK check (with the whole Box2D check), the `natives` check for every library (SDL, Box2D, SPIRV-Cross, DXC: about 30 jobs with gates) | no: the pin is incomplete (the tag moved, the commit, URLs and hashes did not), so every check builds the old library under the new tag |
| `natives-watch` on Renovate's push | completes the pin, pushes, validates every library | only SPIRV-Cross |
| `natives-watch` on its own push (when the push token starts workflows) | nothing to complete, validates every library again | no |
| `ci` on the completed pin (after approval) | the same as the first row | yes, but only SPIRV-Cross's natives |

### 3.4 macOS and DXC (SHADERS-XPLAT-1, #281)

#281 made DXC and SPIRV-Cross for macOS (`osx-arm64`, `osx-x64`; DXC from source on the `apple` toolchain, an LLVM fork
that never finished there before this change, and takes 12 minutes per runtime with it). Read, from its runs:

- Every push needing the tool's packages started DXC's two macOS builds in three callers (`checks.yml`, `sdk.yml` and
  the `natives` check): six cold macOS builds against the five macOS jobs a public repository runs at once, plus the
  informative macOS tests and SDL's and SPIRV-Cross's macOS runtimes. Each new push cancelled the queued ones.
- The caches a pull request saves are visible only to that pull request, and no push to `main` had made the macOS
  runtimes, so every pull request touching shader or native inputs paid the same cold builds again.
- In ci run 47717265632 (the last before the merge) the builds that ran failed after 126 to 141 minutes with "The hosted
  runner lost communication with the server" (`Natives / dxc osx-arm64`, `Natives / dxc osx-x64`,
  `SDK / dxc package / dxc osx-arm64`), not a compile error; the job logs were not available from the API. Read in
  the driver (`Builder.cs`, toolchain `apple`): Apple runtimes are built with CMake's default generator (Make) and
  `cmake --build --parallel` with no count, which runs Make with unlimited jobs; Linux (Ninja) and Windows (MSBuild)
  cap them. Not run: unlimited LLVM compiles starved the runner. The driver now passes the processor count (found by
  the SHADERS-XPLAT-1 session, its log L8).

#281 was merged with an administrator override. `main` therefore carries the macOS DXC recipes without a successful
build of them; this branch's pull request is the first run to build them with a job count. Its first run (47737837354)
built each in 12 minutes (`Natives / dxc osx-x64` and `osx-arm64`; the packages job then restored them), and found two more defects
#281 had left on `main`: the packer gave the Unix `dxc` executable a `PackagePath` without an extension, which NuGet
reads as a folder (the package held `native/dxc/dxc`, so the tool's tests found no DXC on Linux), and the committed
SPIRV-Cross bindings were not what its headers generate. Both are fixed here. The next run still found no DXC: the
NuGet cache of the .NET jobs held the broken package under the same version, because the cache's exclusion of
`microengine.native.*` never applied (`actions/cache` archives `~/.nuget/packages` whole); those jobs now delete the
native packages after restoring the cache. That run also lost three Box2D macOS jobs that never got a runner ("The job
was not acquired by Runner of type hosted even after multiple attempts"), which re-running them fixed. Not changed here
and worth a follow-up: the `natives` check and the Box2D check build Box2D's macOS and iOS runtimes at the same time
when both run.

## 4. Decisions

Each is ADR 0089's; numbers are per run of the case named.

| Problem | Change | Effect |
| --- | --- | --- |
| Every caller builds the same native packages, at once, in pull request scope | `ci.yml` makes SDL's (without Apple runtimes) and the tool's (with them) once per run, after the `natives` check, and passes them to `checks.yml` and `sdk.yml`; it also runs on every push to `main` | one cold DXC macOS build per runtime per pull request instead of three; later pull requests restore `main`'s packages |
| DXC's macOS builds lose their runner | the driver passes the processor count to Apple builds (`--parallel <n>`); every runtime is made again once, since the driver is part of each key | to be confirmed by this branch's run (section 5) |
| A gates-off `natives.yml` call starts plan, one job per runtime and pack to restore cached runtimes | the plan job keys the packed result (every runtime's `natives key`, the `natives/` tree, build settings, web toolchain) and restores it from the Actions cache; runtime and pack jobs start only on a miss, and the pack job saves the key | SDL packages 12 jobs → 1, SPIRV-Cross 3 (4 runtimes with #281) → 1, DXC → 1, per caller; the .NET jobs no longer wait for a chain of three native job hops |
| The daily SDK check runs the whole Box2D check | daily CI's `sdk.yml` takes Box2D's runtimes from a gates-off `natives.yml` call (`runtimes-artifact`, so one job when cached); validation and the SDK release keep `box2d.yml` | 18 jobs → 1 per SDK check; the Box2D check runs only when its inputs change |
| The `natives` check validates every library for any native change | `changes.mjs` names the libraries (`natives_libraries`); `natives.yml` takes a list; the evidence key includes it | a one-library bump validates one library |
| Renovate's incomplete commit runs every check | Plan's **Pending native pins** step: no check runs, **CI result** fails until the completed pin | one full run saved per native bump |
| `natives-watch` validates every library, and again for its own push | only the libraries the branch moves; its own commit starts nothing | one library, once |
| Chrome and Firefox suites in turn | one browser engine job per game and browser | the critical path becomes the slower browser's job |

Not changed, with the reason:

- **Nightly validation repeats every check on an unchanged `main`.** That is its purpose: runner images and toolchains
  drift without a commit (ADR 0013). It runs at 03:17 UTC, off hours, and its native calls now take the same one-job
  path.
- **Validation and the platform workflow** keep their own native package jobs: they run off hours or by hand on
  `main`, whose cache the push after each merge fills.
- **The informative macOS .NET tests** (5 minutes, macOS queue) stay: they are evidence-backed, so a merge does not
  repeat them, and they are the only per-change macOS signal.
- **Concurrency groups.** `ci` cancels superseded pull request runs and never `main`'s (it may deploy); `natives-watch`
  queues per branch without cancelling (a push must not lose its validation); validate, platforms and release are
  manual or scheduled with groups of their own. Nothing to change.
- **Coverage.** No browser, game, system or suite was dropped from daily CI.

## 5. After

Measured on this branch's pull request and the runs after it. Filled in from the runs named; see section 7 to repeat.

| Case | Before | After |
| --- | --- | --- |
| Pull request touching `.github/` (every check), jobs started | 96–130 | (to measure) |
| Same, .NET Linux starts after | 4–13 min under load | (to measure) |
| Same, wall clock | 19.7 min p50, up to 85 min | (to measure) |
| Browser engine critical path | 17.7–18.2 min | (to measure) |

## 6. Tests that only cost time (for the test audit)

Handed to the test audit session (TEST-AUDIT-1, pull requests #289 to #291); nothing was removed here.

| Where | Cost per run | Why it is a candidate |
| --- | --- | --- |
| Browser engine, "Browser frames against the desktop build" | about 30 s per game and browser (a desktop build and the comparison) | measured, not a gate: some scrolling scenes drift between the builds, so it never fails |
| Browser engine, "Size, start-up and frame time" (`measure.mjs`) | 26 s per game | measured, not a gate |
| .NET Linux, "Documented samples build against the published SDK" | 64 s | a report while the release notes list unreleased changes (most of the time), required only otherwise |
| .NET Linux, "API reference is up to date" | 65 s | needed, but its own job could run beside the tests instead of after them |
| The `framerate` and `repeat` suites in both browsers | part of 371 + 401 s per game | the timing and determinism they check are the page's, not the browser's; one browser may be enough |

## 7. How to repeat this analysis

Do it after any change to the workflows' shape and every few weeks; compare with section 3.

1. `node .github/scripts/ci-time.mjs --since <date two weeks ago> --save runs.json > report.md` (needs `gh`, logged in;
   a few minutes for 200 runs).
2. Read "Pull request runs of ci, by day": a rise in jobs per run or in the longest job queue is the signal; wall clock
   follows it under load.
3. In "Jobs of ci", look for families that run often for seconds after a long queue (work to fold into one job), the
   same work under two callers (a duplicated check), and the longest job (the critical path).
4. For a dependency bump, list the runs of its branch (`gh run list -b <branch>`) and check that only the libraries it
   moves were validated.
5. Record the numbers here, or in a new evaluation, with the run ids.

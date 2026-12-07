# 0084 — One pipeline for native dependencies, with no runtime layer

Status: Accepted (2026-12-05) by the owner, on [NATIVES-1](../evaluations/natives-1.md) (issue #254), with the
condition that the existing Box2D pipeline be audited before any of it is reused (NATIVES-1 §4). Not yet implemented:
each stage of NATIVES-1 §8 counts as done only when its checks run on the real engine. Generalizes the per-library
builds of [ADR 0051](0051-box2d-optional-package.md) and [ADR 0047](0047-sdl-browser-platform.md); applies first to SDL
([ADR 0083](0083-sdl-revision-owned-by-microengine.md)). Amended by [ADR 0087](0087-shader-compilers-built-from-source.md): DXC is no
longer consumed from the official package but built from its sources by this pipeline.

## Context

MicroEngine consumes native libraries in two ways: through intermediary packages (`ppy.SDL3-CS`,
`Silk.NET.SPIRV.Cross`, `HarfBuzzSharp`, DXC, raylib) and through two hand-written pipelines (Box2D and SDL's browser
build) that copy each other and already diverge. #247 showed what a fixed intermediary costs; the audit of the Box2D
pipeline showed what an ad-hoc one costs: floating toolchains, untested reproducibility, no iOS simulator or iOS link,
a release path that runs fewer tests than pull requests, actions pinned by tag.

## Decision

- **Scope.** One infrastructure acquires, builds, generates bindings for, validates and distributes native libraries.
  It adds **no runtime abstraction**: a game receives the library's own binary and generated declarations of its own
  API, nothing in between.
- **A library is data.** Each library is a manifest (`natives/<library>/native.json`, validated by the driver): the upstream
  commit and its tag, hash-pinned sources and official artifacts, per runtime either an official artifact or a CMake
  build with each disabled option and its technical reason, the bindings configuration, optional companion sources and
  the library's tests. No part of the mechanism names a library; a new library or version changes a manifest only.
- **One driver**, a .NET tool in the repository, runs every step locally and in CI and shells out to CMake, the
  platforms' toolchains and ClangSharpPInvokeGenerator. Toolchains are pinned where the platform allows (Linux
  container at the glibc floor the CLI promises, NDK, Emscripten read from the .NET workload, Xcode version) and
  recorded where it does not.
- **Bindings cover all technically representable API**, generated and committed, with a regeneration check and a
  coverage report listing every declaration not bound and why. Value macros and inline functions are ported per
  library and checked against C. Variadic functions, and what the .NET WebAssembly interpreter cannot call, are taken
  on when needed through **companions**: C sources in the manifest, built by the same pipeline into the same package
  and bound by the same generator. No change to the infrastructure is needed to add one.
- **Validation is the same on every path**: export diff, struct layout test, smoke loads per runtime, the library's
  tests and the engine's suites, in pull requests and in releases.
- **Distribution**: a bindings package per library whose target-framework dependency groups bring native packages by
  platform family; portable RIDs only; checksums and licences inside the packages.
- **Updates and provenance**: a watcher (Renovate, or a scheduled driver command) opens a pull request per upstream
  release, which refreshes hashes, regenerates and validates; actions pinned by SHA; CI-built natives attested.
- **Intermediaries are judged one by one** (NATIVES-1 §7): SDL first, SPIRV-Cross second; `HarfBuzzSharp` and the
  official DXC package are kept; Box2D moves onto the pipeline progressively and keeps `me_box2d` as its companion;
  raylib's future as a backend is a separate decision.

## Consequences

- Two pipelines become one; gaps found in Box2D's (iOS simulator, iOS link, release-path tests, provenance) close for
  every library together.
- New work, built once: the driver and schema, a reusable workflow, the bindings step and its gates, the packaging
  pieces, the update configuration. Per library afterwards: a manifest, a response file, a macro/inline file, tests.
- MicroEngine maintains the pipeline, not the libraries: sources are never patched.
- What a proof of concept demonstrated is not counted as an engine capability; WebAssembly, Android, iOS and NativeAOT
  are claimed for a library only after its tests ran there on the real engine.

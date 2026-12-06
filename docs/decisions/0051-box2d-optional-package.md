# 0051 — Box2D is published as an optional SDK package; the tile backend stays the default

Status: Accepted (2026-11-11). Amends [0031](0031-physics-contract.md) (the optional package "is not published") and
[0019](0019-sdk-packages.md) (the published package set). Evidence: [PHYS-1](../evaluations/phys-1.md).

## Context

ADR 0031 gave 2D physics one contract, `IPhysicsWorld2D`, with two backends: the tile backend inside the
`MicroEngine` package, and Box2D v3 behind the engine's own C layer, packed only on request and never published. A
developer outside the repository can therefore move boxes through tile levels, but cannot use dynamic bodies,
rotation, round or polygon shapes, continuous collision, friction or mass: the only backend that has them cannot be
installed. PHYS-1 asked first whether Box2D should replace the tile backend instead. It measured that Box2D declares
neither tile geometry nor moving solids, rests up to its skin away from surfaces, has no `TileMotion`, and runs the
kinematic tile scenario every demo plays 3 to 4.6 times slower than the tile backend.

## Decision

- **`MicroEngine.Physics.Box2D` is an SDK package**, released with the other packages, at the same version, by the
  same release workflow and approval (ADR 0022). Its native libraries come from the pinned Box2D build that
  `box2d.yml` produces and checks (checksums, self-test, cross-runtime determinism hash).
- **It is optional.** No other package, the `dotnet new` template or a demo depends on it. A game that needs dynamics
  adds the package and creates `Box2DPhysicsWorld2D` where it creates its world; the contract's capability errors
  already state what each backend refuses.
- **The tile backend and `TileMotion` stay in `MicroEngine`**, unchanged, as the default for tile games.
- **Declared platform levels** for the package: Windows x64, Linux x64 and the browser are tested on every change
  that reaches physics; macOS is built and tested when Apple runs are requested; Android and iOS are built, not run
  on a device. The documentation states these levels and the backend's limits (skin, at most 128 worlds per process,
  creation and disposal from one thread at a time).
- **Upgrading Box2D stays deliberate** (`native/box2d.env`): results change between Box2D versions, so an upgrade is
  a release-notes entry.

## Alternatives considered

- **Standardise on Box2D** (PHYS-1 option 2): the adapters it would need (tile grids rebuilt on cell changes, push and
  carry, `TileMotion`) are the tile backend's behaviour rewritten over shape casts; every game would ship a native
  library on every target; tile movement would be slower and rest off the floor. About 1,400 lines saved.
- **A staged transition** (option 3): there is no better destination for tile movement to move to.
- **Keep Box2D repository-only**: leaves dynamics out of reach of every game outside this repository.
- **Box2D.NET (managed port)** instead of native Box2D: ADR 0031's P6 measured native Box2D 3.4 to 4.4 times faster
  in the browser and 6 times faster on Windows; the port stays the documented fallback.

## Consequences

- The release publishes one more package, and its check builds and runs a game against it from the packed feed.
- The browser build of a game that references the package links Box2D's static archives into the WebAssembly runtime
  (the host already builds native WebAssembly for SDL).
- Every Box2D native runtime the package carries must be built before a release; a release cannot ship a package
  that lacks a runtime it declares.

## Amendment (2026-11-19): joints and dynamics

[ADR 0068](0068-physics-contract-version-2.md): the package declares `PhysicsCapabilities.Joints` and implements the
contract's dynamics members. Its native layer carries a version, `ME_API_VERSION` in
`natives/box2d/companion/me_box2d.h` (7 since the later layer additions; this record said 3 when it was written); the
managed assembly refuses a library of another version, so both always come from the same package version. It still declares neither `TileGeometry` nor
`MovingSolids`.

## Amendment (2026-12-05): the common native pipeline

ADR 0084, NATIVES-B1: Box2D's natives are made by the natives driver like every native dependency. Box2D's manifest
(`natives/box2d/native.json`) replaces `native/box2d.env` and `native/build.sh`, and its companion project
(`natives/box2d/companion/`) holds the me_box2d layer. `box2d.yml` makes them through `natives.yml` and checks them
with the pipeline's gates (files, exports, layouts, smoke calls, Box2D's unit tests); the C self-test is gone, and the
cross-runtime determinism hash is the backend's pinned test, which every runtime that runs the tests compares itself
with. The release path (`sdk.yml`) runs all of it before it packs. Linux builds in the pinned AlmaLinux 9 container
(glibc 2.34), and the package carries `iossimulator-arm64` and links its iOS archives into the app
(`NativeReference`). Upgrading Box2D stays deliberate: a manifest change, the pinned hash updated when every runtime
agrees on it, and a release-notes entry.

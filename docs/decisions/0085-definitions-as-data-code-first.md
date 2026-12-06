# 0085 — Definitions as data with a code-first surface; the 2D/3D boundary of the scene

Status: Accepted (2026-12-05). The SDK is in Alpha: new public types carry no compatibility commitment. Evidence:
[EDITOR-FOUNDATION-1](../evaluations/editor-foundation-1.md). Issue NastMz/MicroEngine#191. Builds on
[0030](0030-one-object-model.md) (one object model, transforms stored in 3D), [0034](0034-content-handles-loaders-sources.md)
(asset kinds and scopes), [0054](0054-saves-without-reflection.md) and [0063](0063-versioned-saves-and-the-games-store.md)
(source-generated `JsonTypeInfo`, versions and migration steps), [0060](0060-scene-systems-and-module-lifecycle.md)
(scene systems) and [0043](0043-minimal-3d-path.md) (the 3D path).

## Context

MicroEngine is code-first and stays so. A future visual editor, a modding tool or a CI check has to read and write what
a game configures without running the game's code, and a future 3D module has to join the engine's lifecycle without
the 2D implementation. The audit found that every subsystem either already has data or has local gaps, except the
composition of a scene: entities, hierarchy, transforms and configured components exist only as C# that creates them.
It also found that the scene world, content and kernel are already dimension-neutral, and that the 2D coupling is
concentrated in the `Scene` class, in where scene systems live, and in how a scene reaches the tier-1 device.

## Decision

- **Definitions are data; the C# API builds them.** A scene's composition is a `SceneDefinition`: entities with a
  stable string id, an optional name, an optional parent id, a `Transform` (the world's, stored in 3D) and component
  data. A fluent C# surface builds the same objects; it is an authoring interface over the model, never the model.
- **A component is a registered record.** `DefinitionTypes.Add<T>(name, JsonTypeInfo<T>, create, validate)` registers
  a data type under a stable name with the game's source-generated metadata, the function that builds its attachment
  from the data, and its validation rules. The name is the stable reference to the behaviour; the behaviour stays an
  ordinary C# class. Definitions never contain delegates or method bodies.
- **Inspection without reflection.** A registered type's fields (name, type, get, set) come from its `JsonTypeInfo`,
  which the .NET SDK generates at build time; trimmed and NativeAOT builds keep them.
- **References.** `AssetReference(Kind, Path)` names content as the asset store does and is resolved through the
  instantiating scope, which then owns the asset; `EntityReference(Id)` names an entity of the same definition.
- **One file format, versioned like saves.** `SceneDefinitionFormat` reads and writes `*.scene.json`: the engine's
  format number (`"format"`), the game's version (`"@version"`, as saves) with `Migrate(from, step)` over a
  `JsonObject`, planar transforms written without Z, and component types the reader does not know kept as raw JSON and
  written back unchanged. Validation is a separate, data-only pass.
- **One owner per definition.** A definition is built in code or loaded from a file, never merged. Exporting a
  code-built definition makes the file the source of truth. Changes a game makes after instantiating are runtime state
  and are never written back. Layered overrides are deferred.
- **`MicroEngine.Definitions` is its own assembly** in the `MicroEngine` package, referencing the kernel, the platform
  contracts, content and the scene world only: no 2D or 3D implementation. Nothing in the engine depends on it.
- **`IWorld.AttachmentsOf`** lists an entity's attachments without knowing their types, for inspectors of live state.
- **The 2D/3D boundary.** The kernel, platform, content, input, audio, saves, localization, the graphics device and the
  scene world are shared; 2D drawing, the 2D physics contract and `SpatialIndex2D` are 2D-specific; the 3D path is
  3D-specific. The 2D helpers of `Transform` and `IWorld.DrawPosition2D` stay: they are ergonomics over 3D storage,
  not a restriction. The accidental couplings are, in order: the scene's only world draw hook takes `IRenderer` and
  the scene stack pushes a `Camera2D`; `Scene` and `SceneSystem` live in the assembly that bundles the 2D layer; the
  tier-1 device is reached by downcasting core types. Each has a remediation in the evaluation's priority table and is
  the starting point of a 3D initiative, not part of this decision's implementation.

## Consequences

- A game, a tool or a test can define a level as data, check it in CI, load it without running gameplay code, and
  instantiate it into any `IWorld`; a 3D module can use the same types.
- A component that should appear in a file needs a record and one registration; games that do not want files change
  nothing.
- State machines, tracks, materials, audio graphs and UI layouts remain code until their own extensions (priorities 4
  to 9) give them a description; their data hangs from definitions as component records in the meantime.

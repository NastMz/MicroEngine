# EDITOR-FOUNDATION-1: declarative models, editor readiness and the 2D/3D boundary

Evaluation of 2026-12-05 for NastMz/MicroEngine#191, read against `main` at `8cac941f` (after the
[CONSOLIDATION-1 closure](../../odd/tasks/consolidation-1/closure.md)). Decision:
[ADR 0085](../decisions/0085-definitions-as-data-code-first.md). Record:
[`odd/tasks/editor-foundation-1.md`](../../odd/tasks/editor-foundation-1.md).

The question is not "what would an editor look like". It is what a tool that is not the game (a future editor, a
level-validation step in CI, a modding tool, a test) must write against the public API to discover, inspect, edit,
validate, save, load and rebuild what a game configures, and whether a future first-party 3D module can join the same
lifecycle without depending on the 2D implementation. The editor itself, visual scripting and 3D rendering are out of
scope (the issue's own limits).

## A. Need

Configuration that a person tunes by eye and a program reads is everywhere in games, whatever the genre or the number
of dimensions:

- A level: rooms, enemies with their health, speed and patrol points, pickups that refer to sprites, doors that refer
  to other doors. Today every MicroEngine level is C# that creates entities and attaches objects, or a Tiled map whose
  objects the game interprets by hand.
- A designer adjusting numbers without recompiling: the character's jump, an enemy's chase distance, a spawn table.
- Modding and user content: players ship levels; the game loads and validates them without running their code.
- A CI check that every level of a game refers to assets that exist and to entities that exist.
- A 3D scene: meshes, materials and cameras placed in a hierarchy, the same problem with a different transform.

What all of them need from the engine is the same: a **model** of the configuration that is data, with types a tool
can discover, stable identities, references that survive a save, a versioned file and a way back to running objects.
What none of them needs is for gameplay code (an `Update`, a guard, an AI) to become data.

## B. What a developer or a tool writes today

The inventory below was made from the source (path:line evidence) for every area the issue lists. "Ready" means a
tool can read and write the configuration as data today; "adapter" means the data exists but a small public seam is
missing; "extension" means the public contract must grow; "remodel" means the configuration only exists as executable
code or closures.

### B.1 Readiness matrix

| Area | Authoring today | Data model | File | AOT-safe I/O | Readiness | Gap for a tool |
| --- | --- | --- | --- | --- | --- | --- |
| Scene composition (entities, hierarchy, transforms, attachments) | C# in `Scene.Enter`: `Objects.Create`, `Attach<T>` | None: `EntityId(Index, Generation)` is a runtime slot (`src/MicroEngine.Scene/EntityId.cs:10`); no name or persistent id | None | n/a | **Remodel** (missing model) | A scene definition: stable ids, components as typed data, a file, instantiation |
| Live world inspection | `IWorld.TryGet<T>`, `All<T>` (generic only) | Attachments are stored per type; the non-generic store interface is internal (`src/MicroEngine.Scene/Attachments.cs:17`) | n/a | n/a | **Adapter** | A non-generic "what is attached to this entity" |
| Custom behaviour classes (`Enemy` with `Update`) | Plain classes as attachments | The class is the behaviour; its tunables are constructor arguments | None | n/a | **Remodel** (missing model) | A stable name for the behaviour type and its configuration as a record |
| Assets and references | `Assets.Scope.Load<T>(kind, path)` | `AssetKey(Kind, Path, Options, Variant)` (`src/MicroEngine.Content/Store/AssetKey.cs:11`); `Asset<T>` is a runtime handle | Files themselves | yes | **Adapter** | A serializable reference (kind, path); `Options` is an untyped `object` |
| Sprite sheets, clips | `.sheet` JSON or constructors | Read-only parse result holding pixels (`SpriteSheet.cs:10`) | `.sheet` (no version by design, `SpriteSheet.cs:68`), Aseprite | reader yes | **Ready** for reading; writer missing | A DTO and writer for a sheet editor |
| Tiled maps | Tiled editor | Read-only model (`TiledMap.cs:33`) | `.tmx`/`.tmj` | reader yes | **Ready** (external editor) | none |
| String tables | `.strings.json`/`.csv` | `StringTableData` (`StringTables.cs:9`) | yes, unversioned | reader yes | **Ready** for reading | A writer for a table editor |
| Input maps | Fluent `Bind` | Saved set `InputBindingSet` v2 (`Bindings.cs:82`) | JSON slot, versioned | yes, by hand | **Ready** for bindings; defaults are code | Defaults as data (optional) |
| Particles | `new ParticleSpec { ... }` | `sealed record` (`Particles.cs:6`) | None | no context; tuple properties | **Adapter** | Converters for tuples and `Color` |
| Physics bodies, shapes, character motion | Record structs and records with factories | `BodyDescription`, `ShapeDescription` (`Descriptions.cs:22,136`), `CharacterMotion` (`CharacterController2D.cs:68`) | None | no: `Vector2` fields, `+Infinity` defaults, `default(ShapeDescription)` collides with nothing | **Adapter** | Numerics converters, named float literals, symbolic body references for joints |
| Navigation settings | `new NavAgentSettings(r, speed)` | `sealed record` with validating `init` (`NavAgents.cs:21`) | None | no | **Adapter** | Constructor-aware data form |
| Animation tracks and timelines | `Track.Float(new(0,0), new(0.35f, -2.2f, Ease.OutCubic))` | Keys are data; easing is `Func<float,float>` and `Ease` has no names (`MathX.cs:51`); bindings are closures (`Timeline.cs:62`) | None | no | **Extension** | Named easings, named binding targets |
| State machines | Fluent `State(...).When(() => ..., target)` | Internal `Node`/`Rule` (`StateMachine.cs:90-117`); only runtime snapshots are public | None | snapshot only | **Extension** | A read-only description of states and transitions; guards stay code |
| Audio buses, effects, spatial | `Audio.AddBus`, `Bus(...).Add(effect)`, setters | Settings records (`AudioEngine.cs:22,107`); the bus graph is imperative; `SoundEmitter.Curve` is a delegate | None | no | **Extension** | A bus-graph description; effect parameters by name |
| Materials, post-processing | `Material("x.shader").Set("Amount", 0.004f)`, `PostProcess.Add(new Bloom{...})` | Shader metadata is a versioned file (`CompiledShader.cs:109,201`); parameter values are bytes (`Material2D.cs:374`); uniforms have no type (`CompiledShader.cs:14`) | `.shader` only | shader yes | **Extension** (coordinate with #190) | Typed uniforms, a material file; effects as polymorphic data |
| UI | Widget trees in code with `Action` callbacks; `UiTheme` record with delegate skins (`UiTheme.cs:11`, `ControlSkin.cs:44`) | Theme partly | None | no | **Remodel** for layouts | A layout format; skins and callbacks stay code |
| Touch layouts | Records (`VirtualControls.cs:65`) | yes, polymorphic | None | no | **Adapter** | Polymorphism metadata |
| Saves and settings | `SaveSchema<T>(version, JsonTypeInfo<T>).Migrate(from, step)` (`SaveSchema.cs:152,229`) | yes | JSON slots with `"@version"` | **yes** (source generation) | **Ready** | none: the precedent to follow |
| ECS components (`MicroEngine.Ecs`) | `EcsComponents.Add<T>()` | Registry keyed by `Type`, internal entries (`EcsComponents.cs:49,128`) | None | n/a | **Adapter** | The same definition types can describe component data; rows stay runtime |
| Module and plugin registration | `IEngineModule.Configure(EngineBuilder)` | Explicit registries, no reflection (`EngineBuilder.cs:18`) | n/a | yes | **Ready** | none |
| Debug introspection | `Scene.Describe`, state hash sections | Text and hashes | n/a | yes | **Ready** for what it does | Inspection of attachments (above) |

Three facts dominate the table:

1. **The only missing *model* is the composition of a scene.** Every subsystem below it either already has data
   (records, files) or has gaps that are local to that subsystem (named easings, a machine description, typed uniforms).
   But there is no data form of "these entities, with these transforms, these parents and these configured
   components", which is what an editor edits first and what every other subsystem's data would hang from.
2. **The engine already owns the mechanism that makes data inspectable without reflection.** `SaveSchema<T>` takes the
   game's source-generated `JsonTypeInfo<T>` (ADR 0054, 0063). A `JsonTypeInfo` lists its properties with their names,
   types, getters and setters, and it is produced at build time, so it works trimmed and under NativeAOT. That is a type
   registry with field metadata that the .NET SDK already generates; nothing new has to be invented to discover fields.
3. **No engine type stops a definition from being 3D.** `Transform` is stored in 3D (`Transform.cs:13-17`, ADR 0030),
   content is keyed by kind strings for any `T` (`AssetLoaders.cs:12-25`), and the world takes any class as an
   attachment. The 2D coupling is elsewhere (section B.2).

### B.2 The 2D/3D boundary matrix

| Subsystem | Classification | Evidence | Verdict |
| --- | --- | --- | --- |
| Kernel: modules, services, capabilities, frame schedule, lifecycle, state hash | Shared | `EngineBuilder.cs:35-93`, `FramePhase.cs:8-32`, `EngineLifecycle.cs:51-63`: no 2D type | Keep |
| Platform host, storage, content sources | Shared | `MicroEngine.Platform` references the kernel only | Keep |
| Content (`AssetStore`, scopes, loaders, kinds) | Shared | Loader registry keyed by kind (`AssetLoaders.cs:161-186`); Graphics3D registers `"mesh"` (`MeshAssets.cs:13`) | Keep |
| Input, audio mixer, saves, localization | Shared | No 2D type in their contracts; spatial sound positions are a scene concern | Keep |
| Graphics device contract | Shared | Device, passes, pipelines, depth; the tier-1 device draws 3D (`Renderer3D.cs:97-263`) | Keep; one naming nit: `Presentation.HighResolution2D` (`Presentation.cs:71`) |
| Scene world (`IWorld`, `SceneWorld`, `Transform`, hierarchy, interpolation) | Shared, with 2D helpers | 3D storage; `Position2D`/`Rotation2D` helpers on `Transform`; `DrawPosition2D` on `IWorld` (`IWorld.cs:87`) is a fast path for translation-only 2D hierarchies (`SceneWorld.cs:217-232`) | Keep: the 2D helpers are the ergonomics the issue asks to preserve, and a 3D module uses `WorldMatrix` |
| `SpatialIndex2D<T>` in the scene assembly | 2D-specific, shared assembly | `SpatialIndex2D.cs:50` | Keep: an opt-in type beside the world, not a member of it; a 3D index would be a sibling |
| 2D drawing (`IRenderer`, `Renderer2D`, `Camera2D`, sprites, `Material2D`, `PostProcess`) | Dimension-specific | `MicroEngine.Graphics2D` | Keep separate |
| 3D path (`MeshAssets`, `Camera3D`, `Renderer3D`, `MeshRenderer`) | Dimension-specific | References Graphics, Content, Scene, Kernel, Platform only (`ArchitectureTests.cs:78`) | Keep separate: already free of 2D implementation |
| 2D physics contract and backends | Dimension-specific | `IPhysicsWorld2D` | Keep separate; a 3D contract would be a sibling |
| `Scene` (the class games derive from) | **Accidentally coupled** | Abstract `Draw(IRenderer)` is the only world render hook (`Scene.cs:193`); `WorldCamera : Camera2D?` pushed by the stack (`Scene.cs:214,529`); `PostProcess`, `Effects : SpriteEffects`, `Font : BitmapFont` on the base class (`Scene.cs:39,127,229`); `Physics` fixed to `IPhysicsWorld2D` (`Scene.cs:114`, `ScenePhysics.cs:49`) | **Blocker 1** |
| Scene systems (ADR 0060) | Shared in signature, coupled in packaging and hooks | `SceneSystem` has `Start`, `Update`, `LateUpdate`, `BeginDraw`, `Stop` but no draw hook (`SceneSystems.cs:66-102`); it lives in `MicroEngine.dll`, which bundles 2D, tiles and UI | **Blocker 2** |
| Reaching the tier-1 device from a scene | **Accidentally coupled** | Slice3D casts `Game.Graphics is DeviceGraphics` and `r is DeviceRenderer`, then `Flush()` and `Target` (`samples/Slice3D/Slice3DGame.cs:61,114-123`) | **Blocker 3** |
| `Game` façade | Coupled, by design of a 2D-first façade | `CreateCamera()` returns `Camera2D` (`Game.cs:236`), `PhysicsBackend : Func<IPhysicsWorld2D>` (`Game.cs:220`) | Acceptable for now; resolved with blocker 1 |
| Physics-to-transform sync | 2D-specific, correctly placed | `PhysicsModule.cs:108-124` writes `Position2D`/`Rotation2D` | Keep |

### B.3 What the 3D spike showed

The spike (`tests/MicroEngine.Definitions.Tests/ThreeDimensionalModuleTests.cs`) is a hypothetical 3D module written
against public contracts only, in a test project that references neither `MicroEngine.Graphics2D` nor the core
assembly (the test asserts it). It:

- registers a mesh-renderer component whose data is a 3D transform, a mesh reference and a material reference
  (asset references by kind and path), with a stable type name, through the same definition types a 2D game uses;
- loads the scene from a file, validates it, instantiates it into a `SceneWorld`, and loads its meshes through an
  `AssetScope` with a loader registered under its own kind, so the meshes are owned and released by that scope;
- runs its own "render system" over the world's attachments at their 3D world matrices, through a module registered on
  an `EngineBuilder` that schedules a frame system in the `Render` phase.

What it **could not** do through public contracts: become a *scene system* (started, stepped, hashed and stopped with a
scene), because `SceneSystem` and `Scene` live in the core assembly, and draw as part of a scene without the 2D
`Scene.Draw(IRenderer)` hook. Those are blockers 1 to 3, and they are where a 3D initiative should start. The
definition model, the world, the asset store and the kernel did not block anything.

## C. Alternatives

For the model of a scene's composition, the question the readiness matrix leaves open:

| Option | What a developer writes | What a tool writes | Verdict |
| --- | --- | --- | --- |
| C1. Keep C# only; an editor generates C# | Code, as today | A C# emitter and a C# parser to read edits back (Roslyn); recovering a level means running the game's code | Rejected: the issue excludes rewriting C# from edits and recovering meaning by running builders; it would also make modding impossible |
| C2. Fluent builders as the model (expression trees, captured lambdas) | `scene.Entity("e").With(...)` | Must run the game's builder to see the result | Rejected as the model: fluent syntax is kept as an *authoring surface over* the model |
| C3. Reflection-based serialization of runtime objects (Unity/Godot style: serialize the live attachment) | Mark fields | Read any object by reflection | Rejected: needs reflection that trimming and NativeAOT remove (ADR 0054); mixes live state with configuration; serializes behaviour classes whose fields are runtime state |
| C4. A universal node graph for everything (one IR for scenes, machines, shaders, audio) | Graph nodes for every feature | One generic graph editor | Rejected: imposes graph semantics on trees, records and curves; the issue warns against it; #190 has its own typed graph |
| C5. **Definitions as data, typed by registered records, persisted with the game's source-generated `JsonTypeInfo`** | Records for configuration, normal classes for behaviour, one registration per component type; optional fluent helpers that build the same definitions | Reads and writes the definition files and inspects fields through `JsonTypeInfo.Properties`, without loading game code to run it | **Chosen** |

Precedent for C5 in mature engines, and what is taken from each:

- **Bevy** (Rust): scenes are entities with component values described by a *type registry* filled at compile time
  (`#[derive(Reflect)]`), saved as `.scn.ron`. Taken: a registry of component types with stable names; the scene file
  lists components by type name. Not taken: a general reflection system; .NET's source-generated `JsonTypeInfo`
  already gives the metadata.
- **Godot**: `.tscn` text scenes with nodes, properties and external resources referenced by path; `ClassDB` exposes
  properties to the editor. Taken: asset references by path and kind; properties discovered by name and type.
- **Unity**: prefabs and scenes in YAML with `fileID`/GUID references; behaviours referenced by script GUID. Taken:
  stable identifiers for entities and a stable reference to the behaviour type. Not taken: serializing live behaviour
  instances (C3).
- **Stride and Flax** (C#): scenes and assets as YAML/JSON with entity GUIDs and component types by name. Taken: the
  same shape, with JSON because the engine's other formats are JSON (`.sheet`, `.strings.json`, saves) and the .NET SDK
  generates its metadata.

The format library is System.Text.Json: it is part of .NET, its source generator is what saves already use, and it
needs no package. No new dependency is added.

## D. Target experience

### D.1 The model

- **A definition is data, a component is a registered record, a behaviour is a C# class.** A game declares the
  configuration of its `Enemy` as a record (`EnemyData { Health, Speed, Sprite, PatrolTo, ChaseDistance }`), keeps
  `Enemy` as an ordinary class with its `Update`, and registers the record once under a stable name with a function
  that builds the attachment from the data. The name is the stable reference to the behaviour type; the record is what
  a tool sees and edits.
- **Stable identity.** Every entity of a definition has a string id that is unique in its definition and survives save
  and load; parents and entity references in component data use it. Runtime `EntityId`s are produced when the
  definition is instantiated, with a map back to the stable ids.
- **References.** `AssetReference(Kind, Path)` names an asset as the content store does; it is resolved through the
  scene's `AssetScope`, so assets loaded for an instantiated definition are owned by that scope.
  `EntityReference(Id)` names another entity of the definition.
- **Transforms in 3D storage, written in 2D when they are 2D.** An entity's transform is the world's `Transform`. The
  file writes a planar transform as `[x, y]` and an angle, and a 3D transform as `[x, y, z]` and a quaternion; a 2D
  game never writes a Z.
- **Versioned files.** A definition file carries the engine's format number and the game's own version, with migration
  steps registered as with saves (`Migrate(from, step)` over a `JsonObject`). Unknown component types survive a load
  and a save unchanged, so a tool without a game's plugin does not destroy its data, and validation reports them.
- **Validation** is data-only and runs without instantiating: missing or duplicate ids, unknown parents, cycles,
  unknown component types, two components of one type on an entity, and each component type's own rules.
- **Inspection** goes through `DefinitionType.Fields`: name, type, get and set for every property of a registered
  record, from its `JsonTypeInfo`. No reflection, so it works in a trimmed editor or a NativeAOT game.

### D.2 What deliberately stays imperative C#

`Update` methods, AI, algorithms, guards and actions of state machines, audio effect DSP, custom shaders' code, UI
callbacks and skins, timeline bindings. The definition holds the *numbers and references* those use (a chase distance,
an initial state, a sprite), never the code. A definition never contains a delegate.

### D.3 Source of truth when code and files both define something

- **One owner per definition.** A definition is either built in code (a game's `static SceneDefinition Build()`) or
  loaded from a file; the engine does not merge the two. The same model is produced either way, so the rest of the
  game does not know which.
- **Moving from code to a file is a one-time export.** `Write` turns a code-built definition into a file; from then on
  the file is the source of truth and the code that built it is deleted. An editor writes files only; it never edits
  C#.
- **Code may adjust after loading, as runtime state.** A game may load a file and then change the instantiated
  objects (difficulty scaling, a seed). Those changes are runtime state and are never written back to the definition.
- **Layered overrides are not part of this decision.** A prefab-like "file B overrides file A" needs override
  semantics per property; it is deferred until an editor or modding scenario needs it, and the stable ids are what it
  would build on.

## E. Responsibility limit

The engine owns the model (definitions, the type registry, references, identity, the file format, validation,
migrations, instantiation into a world). The game owns its component records, its behaviour classes and the names it
registers them under. An editor (future, out of scope) owns presentation: inspectors, gizmos, undo. A 3D module owns its
own component types; no definition type knows about meshes or sprites.

## F. Integration

- A new assembly, `MicroEngine.Definitions`, shipped inside the `MicroEngine` package like the scene world and saves,
  referencing only the kernel, the platform contracts, content and the scene world. It references no 2D or 3D
  assembly, so a 3D module, an editor or a CLI tool can use it without the 2D implementation. Nothing in the engine
  depends on it; a game that does not use it pays nothing.
- `IWorld` gains a non-generic inspection of an entity's attachments, for debuggers and inspectors of live state.
- Numerics converters (`Vector2`, `Vector3`, `Quaternion`) for the game's `JsonSerializerContext`, so records with
  vectors serialize without `IncludeFields`.

## G. Trade-offs

- A component needs a record and a registration line. That is the price of a stable name and of field metadata
  without reflection; a game that does not want files writes no record and keeps creating entities in code.
- JSON is verbose for large levels; tile layers stay in Tiled maps, and a definition refers to them as assets.
- Instantiation creates entities in document order with no batching; a level of tens of thousands of entities is a
  candidate for an ECS store or tiles, not for one entity each.

## H. Decision

ADR 0085: definitions as data with a code-first surface (C5), the `MicroEngine.Definitions` assembly, the inspection
seam on `IWorld`, and the 3D blockers recorded with their remediation order. Per-subsystem extensions are proposed as
their own issues (section H.1) rather than built here, because each is a contract change in a subsystem with its own
owner, and none of them blocks the scene model.

### H.1 Prioritized remediation

| Priority | Item | Kind | Compatibility impact |
| --- | --- | --- | --- |
| 1 | A dimension-neutral scene draw hook: a scene system that draws, given the frame's device target and pass, so a 3D renderer joins a scene without `Scene.Draw(IRenderer)` and without casting to `DeviceRenderer` (blockers 1, 3) | Contract extension in the core; coordinate with #192 | Additive; `Draw(IRenderer)` stays for 2D |
| 2 | Move `Scene`, `SceneManager` and `SceneSystem` to a dimension-neutral assembly, leaving the 2D members (`WorldCamera`, `PostProcess`, `Effects`, `Font`, `Widgets`, `Physics`) to the 2D layer as scene systems or extension points (blocker 2) | Remodel | Breaking for `Scene` subclasses that use those members only in where they are declared; namespaces kept |
| 3 | The tier-1 device as a capability or service a scene can ask for, not `DeviceGraphics`/`DeviceRenderer` downcasts (blocker 3) | Contract extension | Additive |
| 4 | A read-only description of a state machine's states and transitions (names, parents, targets, times, events), guards as named opaque entries | Contract extension | Additive |
| 5 | Named easings (`Ease` by name) and tracks readable as data, so timelines can be stored | Contract extension | Additive |
| 6 | Typed uniforms in `.shader` metadata and a material file (with #190) | Contract extension | Additive |
| 7 | Serialization-ready physics and navigation descriptions (default-safe shape data, symbolic body references for joints) | Adapter | Additive |
| 8 | A data form for audio bus graphs and post-processing chains | Extension | Additive |
| 9 | Writers for `.sheet` and string tables (an editor for content that already has a format) | Adapter | Additive |

## I. Validation

- `tests/MicroEngine.Definitions.Tests`: the format (read, write, round trip, 2D and 3D transforms, unknown types kept,
  migrations, version errors), validation, inspection through fields, instantiation with entity and asset references,
  and the 3D spike (B.3), in a project that does not reference the 2D layer.
- `tests/Samples.Tests/DefinitionsExampleTests.cs`: the editorless vertical slice through a real `Game` and `Scene`,
  on the tour's level-as-data example (`samples/Examples/Examples/DefinitionsExample.cs`, the file
  `samples/Examples/Content/levels/guards.scene.json`): the same level authored in code and as a file (written equal),
  with a custom C# guard behaviour whose state machine is configured by its data, a sprite reference owned by the
  scene's assets and a particle configuration (colours through `ColorJsonConverter`); inspected, serialized and read
  back, edited through fields, validated (bad edits reported with entity, type and rule), instantiated, run (patrol,
  then chase) and instantiated again after an edit.
- `tests/MicroEngine.Tests/Worlds/WorldRulesTests.cs`: `IWorld.AttachmentsOf`.
- The tour script captures the example (`47-level-as-data.png`).

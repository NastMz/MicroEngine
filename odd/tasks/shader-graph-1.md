# SHADER-GRAPH-1: a typed shader graph, its C# builder and its editor-ready file

Objective: a first-party shader graph that is the canonical model of a material (typed nodes, ports, links,
parameters, functions), built from fluent C#, saved as a deterministic versioned file a future node editor reads and
writes, validated with readable diagnostics, and turned into HLSL that the existing `microengine shaders` command
compiles into the same `.shader` files hand-written HLSL gives. Issue NastMz/MicroEngine#190. Decision:
[ADR 0088](../../docs/decisions/0088-shader-graph.md). Coverage matrix:
[`docs/evaluations/shader-graph-1.md`](../../docs/evaluations/shader-graph-1.md). Branches `feat/shader-graph-1-*`,
chained pull requests (feature-branch chain), the last one closing the issue. Test runner:
`dotnet test MicroEngine.slnx -c Release` (focused: `tests/MicroEngine.Shaders.Tests`, `tests/MicroEngine.Cli.Tests`,
`tests/Samples.Tests`).

## Specs

Quoted fragments are the issue's text, verbatim (L1).

- S1 "Define a **typed, backend-agnostic shader expression/graph IR**, independent of the fluent builder or future
  editor UI. Nodes, typed input/output sockets, links, shader stages, parameters, constants, textures and semantic
  outputs are explicit."
- S2 "Provide a fluent C# API that **builds the graph**, not a translator for arbitrary C# and not a collection of
  string-based HLSL templates."
- S3 "A future node editor must consume and produce the **same graph representation**. Design stable node identifiers,
  editable metadata, deterministic serialization/versioning and round trips from the outset; do not build the editor
  in this issue."
- S4 "Validate incompatible types, graph cycles, disconnected outputs, missing parameters, unsupported
  operations/stages and backend limitations with actionable diagnostics."
- S5 "Generate compatible shader code/artifacts via a maintainable backend (initially HLSL -> existing DXC/SPIRV-Cross
  chain where appropriate); avoid tying graph semantics to HLSL registers." and "Decide when compilation occurs
  (build-time/incremental/offline), how inputs and generated files are discovered, how cache keys are computed, and how
  artifacts enter normal asset scopes. Distinguish offline shader compilation from driver/pipeline creation on
  players' machines."
- S6 "Survey mature shader graph systems (e.g. Unity Shader Graph, Unreal Material Editor, Godot VisualShader and
  other relevant models) and define an explicit **industry-standard baseline** with a documented coverage matrix." and
  "Record exclusions individually, with technical/platform, maintenance or architectural reasoning."
- S7 "Expose reusable, named, typed parameters that integrate with `Material2D` and benefit from
  reflection/validation." and "Ensure graph-produced materials use the **same normal renderer**, textures, render
  targets, fallback declarations, loading and disposal mechanisms as hand-authored HLSL materials."
- S8 "Ensure the graph format can round-trip and be manipulated by tools without a C# runtime or original
  fluent-builder source."
- S9 "A user can define, build and use a representative shader from C# Fluent alone on each verified development
  host, with no manual HLSL or CLI step." and "The retained HLSL + CLI path is tested and documented as an advanced
  workflow."
- S10 "Backend output capabilities and gaps, especially Metal and prospective WebGPU/WGSL, are recorded without
  assuming untested support." and "Target support, shader-capable devices, browser/tier-0 fallbacks,
  NativeAOT/trimming, licensing and build-host compatibility are documented and tested where possible."
- S11 "Illustrate representative authoring workflows in idiomatic C#, from a simple tint/pulse through texture
  distortion and multi-input compositing, plus a richer graph combining multiple standard node categories." and
  "Documentation includes real authoring examples, trade-offs against direct HLSL, extension mechanisms, and the
  contract a future visual editor will consume."
- S12 "Automated tests cover major node categories, serialization round trips, generated shader correctness, error
  paths and representative gameplay effects." and "Relevant ADR, migration notes and API docs updated".

Coordination (L2): the graph emits HLSL and feeds it to `microengine shaders`; it calls no compiler itself (#279 owns
the per-backend toolchain). ADR number 0088 (#279 takes 0087).

## Tasks

| ID | Specs | Route | Status | Commit |
|----|-------|-------|--------|--------|
| T1 | S1, S3, S4, S6 | inline | done | commit A (PR 1) |
| T2 | S3, S8 | inline | done | commit B (PR 2) |
| T3 | S5, S7, S10 | inline | done | commit A (PR 1) |
| T4 | S2, S11 | inline | done | commit B (PR 2) |
| T5 | S5, S7, S9 | inline | done | commit C (PR 3) |
| T6 | S6, S10, S11, S12 | inline | done | commit D (PR 4) |

- T1 the model (`MicroEngine.Shaders`: types, graph, nodes, links, parameters, functions), the node catalog and
  validation, with tests.
- T2 the `*.shadergraph.json` format: deterministic, versioned, editor data kept in its own fields (metadata, node
  positions and comments), unknown fields refused by name, with tests.
- T3 HLSL generation (registers assigned by the generator, never stored in the graph), compiled through the tool's
  existing chain in a Windows test, with reflection matching the graph's parameters.
- T4 the fluent C# builder (typed values, operators, one generic method per node family).
- T5 build integration: `microengine shaders` compiles graph files and the graphs a game declares in C#; an MSBuild
  target runs it after build; `AssetCache.Material(graph)`.
- T6 sample, guide, coverage matrix, ADR, release and migration notes.

Route: inline for every task (no writer reason: one behaviour chain, each task depends on the previous one).

## Log

- L1 (2026-12-06) The issue's text, NastMz/MicroEngine#190 (title "SHADER-GRAPH-1 — Typed fluent C# shader graph and
  editor-ready node model"), with its comment pointing at #279. The specs above quote it.
- L2 (2026-12-06) Coordination from the orchestrating session: emit HLSL to `microengine shaders`, never call DXC or
  SPIRV-Cross directly; check #279's comments before finalizing code generation; ADR 0088; the WebGL 2 device
  (ADR 0086) is a target too. #279 had no comments when generation was written.
- L3 (2026-12-06) T1 and T3: 136 node types in 18 categories; every one generates HLSL that the tool compiles to DXIL,
  SPIR-V, MSL and GLSL ES (`ShaderGraphCompileTests`, Windows). Found while doing it: `texture.load` and
  `texture.size` cannot reach GLSL ES through SPIRV-Cross with the tool's one combined sampler per slot (`texelFetch`
  and `textureSize` on a separate image need a sampler SPIRV-Cross invents and the tool does not name), so they are
  excluded and recorded as a gap for #279; a texture's size is passed as a float2 parameter. `Time` and `ScreenSize`
  are parameters the game sets, not engine-fed uniforms: a paused or slowed game keeps its effects in step, and the
  material needs no new renderer contract. Function names and ports may be shader keywords (the generator prefixes
  them); parameter names may not (they are the uniform block's and reflection's names).
- L4 (2026-12-06) T2 and T4: the file format and the fluent builder (`ShaderGraphBuilder`, typed values with
  operators, `ShaderMath` with one method per catalog node). A builder graph with every parameter kind, a function and
  an alpha clip compiles, and its reflection lists exactly the graph's parameters in order, the draw's texture in slot
  0 and texture parameters after it. Delivery: four chained pull requests (library core; format and builder; build
  integration; sample and documentation); the library is one behaviour chain, and the catalog is mostly data, so the
  first slice is larger than the 400-line heuristic.
- L5 (2026-12-06) T5 evidence: `ShaderGraphSources` reads `*.shadergraph.json` files and the public static graphs of a
  game assembly loaded in a collectible context (each graph copied through the game's own `ShaderGraphFormat`, so the
  game and the tool may carry different library versions); `microengine shaders --assembly` compiles them, refuses a
  graph with errors (its diagnostics) and two sources of one file. `MicroEngineShaderGraphs` runs it after each build
  on Windows, incrementally (stamp in the intermediate folder) and copies the files to the output; checked on a
  scratch game: first build compiles and copies, second skips, a missing tool fails with ME0021 (exit 9009). The first
  run found the stamp folder was never created (MSB3371); fixed with `MakeDir`. `AssetCache.Material(graph)` loads
  `shaders/<name>.frag.shader`, sets defaults once per material and refuses a file without a parameter the graph
  declares. Tests: MicroEngine.Tests 2 new (Debug run shows 6 allocation tests failing in Debug only; Release passes
  them), Cli.Tests 186 pass, Shaders.Tests 49 pass.
- L6 (2026-12-06) T6 evidence: `samples/Examples/ShaderGraphs.cs` declares three graphs (pulse: tint and pulse;
  water: the HLSL water node for node, distortion; dissolve: a second texture, a blend mode, fractal noise and an alpha
  clip), drawn by the new "Shader graphs" screen with `Assets.Material(graph)`; their compiled files are committed and
  `SampleShaderGraphTests` (Cli.Tests, Windows) compiles the same C# again and compares bytes. `Examples.csproj` sets
  `MicroEngineShaderGraphs` as a developer's project would; `samples/Directory.Build.targets` turns it off inside the
  repository (the installed tool is the published one). Captured on sdl-gpu (Direct3D 12): the water mirrors and
  tints, the dissolve burns with a glowing edge, the pulse moves between the sprite's colours and gold over four
  frames. Guide `docs/guide/shader-graphs.md` (published), coverage matrix `docs/evaluations/shader-graph-1.md`, ADR
  0088, architecture and release notes. CI planner tests adjusted on PR 1: `MicroEngine.Shaders.Tests` references no
  engine project. Not covered: Metal and WGSL (recorded), compiling off Windows (ADR 0087's compilers; the build
  target's Windows condition widens then). Samples.Tests 133 pass, Cli.Tests 190 pass.

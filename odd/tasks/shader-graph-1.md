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
- S13 (owner, L7) "Implementa la opción 3, con destinos declarados en el proyecto": the project declares the platforms
  it ships on; WebGL 2's limits hold only when browsers are among them, the tool writes only the formats those
  platforms run, and (L8) hand-written HLSL is held to the same browser limits as graphs, or the documentation warns.
- S14 (owner, L10) "Agrega los nodos faltantes para no-browser": the nodes left out only because WebGL 2 cannot run
  them are in the catalog for the other platforms.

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
| T7 | S13 | inline | done | commit E (PR 5) |
| T8 | S14 | inline | done | commit F (PR 5) |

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
- T7 shader targets: `ShaderTargets`, `ShaderGraph.Validate(targets)`, `--targets`, `MicroEngineShaderTargets`, the
  browser limits for HLSL files and the ME0022 warning.
- T8 per-target nodes: `ShaderNodeType.UnsupportedTargets`, SG0018, coarse and fine derivatives, texel loads and sizes.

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
- L7 (2026-12-06) The owner, after asking whether the WebGL check limits the other platforms (it did: SG0014 was
  checked for every graph, and the builder threw it): "Implementa la opción 3, con destinos declarados en el proyecto".
- L8 (2026-12-06) The owner, on the same change: "también cuando es por archivo, ¿cierto? Cuando es la versión avanzada
  por el propio HLSL, que también se hiciera esta validación" (or, if too complex, a note in the documentation). It is
  not complex: the compiled shader's reflection gives its texture count and block sizes, so HLSL files are checked.
- L9 (2026-12-06) T7 evidence: `ShaderTargets` (MicroEngine.Shaders) and `BrowserShaderLimits` (16 textures, 224
  fragment and 256 vertex vectors); `Validate()` keeps checking every platform, `Validate(targets)` checks SG0014 only
  with `Browser`, the builder checks `None` (a platform's limit is not thrown at field initialisation). The tool:
  `--targets` (commas or semicolons, any case, `web` an alias of `browser`), formats per target (Windows DXIL+SPIR-V,
  Linux/Android SPIR-V, macOS/iOS MSL, browser GLSL ES; DXC skips DXIL when it is not asked for), and
  `Shaders.BrowserProblem` on each compiled HLSL file when browsers are a target. MSBuild: `MicroEngineShaderTargets`,
  written to an input file so a change recompiles, and ME0022 for a runtime identifier the list leaves out (checked in
  a scratch project with `echo` as the tool: arguments passed, no rerun unchanged, rerun on a change, ME0022 for
  linux-x64 not listed, none for `all` or `web` on browser-wasm). `SampleShaderGraphTests` now compares through the
  parsed file (a Windows checkout's CRLF last line made raw bytes differ). Shaders.Tests 51 pass, Cli.Tests 197 pass.
  Left for later: excluded nodes justified by WebGL alone (coarse and fine derivatives) could become nodes refused for
  browser targets.
- L10 (2026-12-06) The owner: "Agrega los nodos faltantes para no-browser".
- L11 (2026-12-06) T8 evidence: `ShaderNodeType.UnsupportedTargets` and SG0018 (`UnsupportedTarget`), reported for
  used nodes only, with what to use instead. Six nodes, `ShaderTargets.Browser` unsupported: `derivative.ddx-coarse`,
  `ddy-coarse`, `ddx-fine`, `ddy-fine` (HLSL `ddx_coarse`...), `texture.load` (`Load(int3(int2(pixel), lod))`) and
  `texture.size` (helper `me_texture_size`, `GetDimensions` of a mip level); builder methods `ShaderMath.DdxCoarse`...,
  `ShaderTexture.Load` and `Size`. The catalog has 142 types; the evaluation's exclusions are ten. Every node type
  compiles to the formats of every platform it runs on (`EveryNodeType_...`, DXIL, SPIR-V and MSL for these six); an
  outline graph using four of them compiles for Windows, Linux and macOS and is refused for browsers. Shaders.Tests 58
  pass, Cli.Tests 204 pass. Compiled, not run on a GPU: the six nodes' values were not captured on a device.

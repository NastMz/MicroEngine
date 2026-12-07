# 0088 — Shader graphs: a typed graph model in the core, built from C#, compiled through the HLSL tool chain at build time

Status: Proposed (2026-12-06), for the owner, on [SHADER-GRAPH-1](../evaluations/shader-graph-1.md) (issue #190).
Task record: [`odd/tasks/shader-graph-1.md`](../../odd/tasks/shader-graph-1.md). Builds on
[ADR 0042](0042-offline-shader-toolchain.md) (shaders compiled ahead of time), [0057](0057-materials-on-the-2d-batcher.md)
(materials on the 2D batcher), [0085](0085-definitions-as-data-code-first.md) (definitions as data, code first) and
[0086](0086-programmable-browser-device-on-webgl2.md) (the WebGL 2 device). The per-backend compilers are
ADR 0087's (issue #279, pull request #281).

## Context

A material is a fragment shader the game writes in HLSL and compiles with `microengine shaders`. That asks a 2D game
developer for a shading language, the SDL_GPU binding rules and a command, for effects that mature engines let them
build from nodes (Unity Shader Graph, Unreal's Material Editor, Godot's VisualShader). A node editor is a later step;
whatever it edits must be the model C# builds, stored in a form tools read without the game's code.

## Decision

- **A model of its own.** `MicroEngine.Shaders` (in the core package, no engine references, AOT-compatible) describes a
  fragment shader as a `ShaderGraph`: nodes with stable ids and types from a catalog (`ShaderNodes`, 142 types),
  links between typed ports, parameters, reusable functions and named outputs (colour, alpha clip). Ports may be
  dynamic (any vector size); `ShaderGraph.TypeOf` resolves them. Editor data (a node's place, comment, metadata) is
  part of the model and has no effect on the shader.
- **The baseline.** The catalog covers the families the surveyed systems share for 2D and unlit shading; the
  [evaluation](../evaluations/shader-graph-1.md) holds the coverage matrix and the ten exclusions, each with its
  reason (vertex stage, 3D lighting and spaces, sampler nodes, integers, matrix inverse, cube and 3D textures, scene depth, custom code, variants, engine-specific state).
- **Validation with codes.** `ShaderGraph.Validate` lists every problem with a code, a message that says what to do,
  the node and the port: unknown types (with the closest names), dangling links, types that do not fit, cycles, a
  missing colour, undeclared parameters, operations the fragment stage cannot run and the limits of the platforms
  the game targets.
- **C# builds the graph.** `ShaderGraphBuilder.Fragment(name, g => ...)` records nodes through typed values and
  operators; `ShaderMath` has a method per catalog node. It is not a translator of C# and emits no text: the builder's
  output is the same `ShaderGraph` an editor would produce. A builder graph with errors every platform refuses throws
  them; a platform's limits are left to the tool, which knows the game's platforms.
- **Declared targets.** `ShaderTargets` names the platforms a game ships on; `ShaderGraph.Validate(targets)` checks
  WebGL 2's limits (`BrowserShaderLimits`) only when `Browser` is among them (`Validate()` checks every platform).
  `microengine shaders --targets` and `<MicroEngineShaderTargets>` write only the formats the targets run and hold
  hand-written HLSL to the same browser limits, read from the compiled shader's reflection; a build for a runtime
  identifier the list leaves out warns (ME0022), since a material there would fail to load. Without targets, every
  format and every limit, as before: browsers do not constrain a game that does not ship there. A node type names
  the targets that cannot run it (`UnsupportedTargets`): coarse and fine derivatives, texel loads and texture sizes
  exist for every platform but browsers, and a graph using one is refused for browser targets only (SG0018).
- **A versioned file.** `ShaderGraphFormat` writes `*.shadergraph.json` deterministically (fixed field order, sorted
  maps, shortest exact floats), with a format version; unknown fields are refused by name.
- **HLSL as the one backend.** `ShaderGraphHlsl.Generate` writes the graph as a `.frag.hlsl` file and the existing
  tool compiles it into every format, like hand-written HLSL. Registers are the generator's, never stored in the graph:
  the draw's texture in slot 0, texture parameters after it, value parameters in one block. The graph library calls no
  compiler, so the compilers can change without it (#279).
- **Compiled at build time, loaded by the graph.** `microengine shaders` compiles graph files in `Shaders` and, with
  `--assembly`, the public static `ShaderGraph` fields and properties of a game's built assembly, loaded in a
  collectible context and copied through the game's own `ShaderGraphFormat` (the game and the tool may carry different
  versions). `<MicroEngineShaderGraphs>true</MicroEngineShaderGraphs>` runs it after each build, incrementally (inputs:
  the built assembly and the `Shaders` folder; a stamp in the intermediate folder), on the hosts that can compile;
  elsewhere the committed files are used. `Assets.Material(graph)` loads `shaders/<name>.frag.shader`, sets the
  graph's defaults once per material and refuses a file that lacks a declared parameter (compiled from an older graph).
  Graph materials are `Material2D`s: same renderer, fallbacks, scopes and disposal as hand-written ones.
- **Offline compilation, not pipeline creation.** What the tool produces is the device-ready shader code; creating
  pipelines from it stays the device's work when a material is first drawn (ADR 0057), as for HLSL materials.
- **HLSL stays.** Hand-written HLSL is the advanced path for what the catalog does not have; graphs and HLSL files
  share the folder, the command and the format, and two sources of one file are refused.

## Consequences

- A developer writes a material in C# and draws it with no HLSL and, with one property, no command.
- An editor reads and writes `*.shadergraph.json` and the catalog (`ShaderNodes.All`: ids, titles, descriptions,
  ports, properties) without running the game; it shows `Validate`'s diagnostics on nodes.
- Graphs compile where the tool compiles: x64 Windows, x64 Linux and macOS since ADR 0087, whose change removed the
  build target's Windows condition and nothing else.
- MSL is generated and not run (no Mac among the verified hosts); no WGSL is produced. Graph shaders inherit the
  formats of hand-written shaders and their gaps.
- Inside the repository the samples' graphs are not compiled by their builds (the tool a developer installs is the
  published one); the committed files are checked against the C# by `SampleShaderGraphTests` wherever the tool's tests run.
- The node set grows by adding catalog entries and their HLSL; a new node changes no format version. Removing or
  renaming a node id is a format change.

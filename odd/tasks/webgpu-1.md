# WEBGPU-1: a shader-capable renderer in browsers

Objective: game code using `IRenderer`, `Material2D`, `Assets` and render targets runs its shaders unchanged in
browsers (issue NastMz/MicroEngine#192). Branch `feat/webgpu-1`. Delivery: one pull request per reviewable slice,
never merged by the session. Test runner: `dotnet test MicroEngine.slnx -c Release` plus the browser checks
(`web/tests`). Evaluation [WEBGPU-1](../../docs/evaluations/webgpu-1.md), [ADR 0086](../../docs/decisions/0086-programmable-browser-device-on-webgl2.md).

## Specs

Quoted fragments are the issue's words, verbatim (L1).

- S1 Research: "Verify actual current upstream state and maintenance for SDL_GPU-over-WebGPU alternatives, native
  WebGPU approaches and WebGL 2; include licensing, browser/OS limits and mobile-browser considerations."
- S2 Decision: "Comparative decision: SDL_GPU-compatible reuse vs MicroEngine backend vs hybrid/fallback, with
  architecture, costs, risks and evidence; no presupposed winner."
- S3 Contracts: "Identify precise integration changes to existing MicroEngine contracts and preserve normal
  `IRenderer`, `Material2D`, `Assets` lifecycle with no game-side second rendering path."
- S4 Proof: "Validate a real shader material plus render target and multiple passes on representative supported
  browser/device configurations, or explicitly delimit blockers and unverified targets."
- S5 Fallback: "Define WebGPU feature detection, supported capability tiers and graceful fallback to the current
  browser path."
- S6 Shaders: "Evaluate WGSL generation/translation and shader parameter binding interoperability with native formats
  and Shader Graph #190."
- S7 Loading: "Analyze first-use GPU pipeline preparation, predictable loading and feasible precache strategies."
- S8 Record: "Record verified results, performance/GC/memory where relevant, deployment size, debug diagnostics,
  maintenance implications, ADR and focused implementation follow-ups if research establishes an approach."

## Tasks

| ID | Specs | Route | Status | Evidence |
| --- | --- | --- | --- | --- |
| T1 | S1, S2, S5, S6, S7 | inline | done | evaluation, ADR 0086 (Proposed) |
| T2 | S3, S6 | inline | done | `ShaderFormat.GlslEs`, `microengine shaders` writes GLSL ES, `.shader` version 3, all committed shaders recompiled |
| T3 | S3, S4, S5 | inline | done | `MicroEngine.Graphics.WebGL` + `webgl.js`; browser profile offers `sdl-gpu`; `WebGlDeviceTests` (12) |
| T4 | S4, S8 | inline | done | `web/tests/webgl.mjs`: Examples tour in Chrome and Firefox vs desktop `sdl-gpu` (evaluation §6) |

## Log

- L1 (2026-12-05) Issue #192, verbatim in the issue; the session brief adds: deliverable evaluation + ADR + record,
  then the implementation the evaluation justifies, in slices with tests and a browser check; SDL migration files
  (#259–#264) belong to another session.
- L2 (2026-12-05) Research: SDL `ea7a2da` (pinned) has no WebGPU backend; SDL `main` `61c9109` has one that needs
  Asyncify and Emdawnwebgpu (Emscripten ≥ 4.0.10); .NET 10 ships Emscripten 3.1.56 without Asyncify. WebGPU
  availability gaps on Android and Firefox Linux; WGSL converters have no prebuilt binaries. Decision: WebGL 2 device
  now, SDL_GPU WebGPU when the toolchain allows (ADR 0086). ADR number 0086 because 0085 is claimed by the
  EDITOR-FOUNDATION-1 session.
- L3 (2026-12-05) T2: `microengine shaders` writes GLSL ES 3.00 through SPIRV-Cross (flattened blocks `me_v{slot}`/
  `me_f{slot}`, combined samplers `me_t{slot}`, varyings `me_io{location}`, depth fixup and y flip in the vertex
  stage); the 14 committed `.shader` files are recompiled (version 3, other formats byte-identical). Checks:
  MicroEngine.Cli.Tests 45 passed (ShadersTests 10 + 1 skipped off-Windows), MicroEngine.Graphics.Tests 118,
  MicroEngine.Tests 1765 passed.
- L4 (2026-12-05) T3: `MicroEngine.Graphics.WebGL` (`WebGlDevice`, `WebGlBackendFactory`): the .NET half validates
  through the shared core and encodes each list into integers plus the list's payload (`WebGlCommands`); the page half
  (`wwwroot/webgl.js`, registered as `webgl` in main.js's imports) keeps the WebGL objects behind integer ids. The
  browser profile offers `sdl-gpu`, which creates `WebGlDevice` in a page. A unit test caught that the core's
  `CreateShader` still accepted only SPIR-V, DXIL and MSL: fixed. Development packages accept `graphics=<device>`
  (`WebHost.Start(script, graphics)`) so a page can be run on `sdl-gpu` without changing the game.
- L5 (2026-12-05) T4: `web/tests/webgl.mjs` played the Examples tour on `sdl-gpu` in headed Chrome and Firefox
  (ANGLE D3D11, RTX 4070 Ti SUPER): 47 of 53 captures pixel-identical to desktop `sdl-gpu`, Chrome and Firefox
  identical to each other; the other 6 are page facts also seen on `sdl-renderer` (4), the page's mouse (1) and one
  level on 273 pixels (1). No WebGL 2: the game stops with the reason. +26 KB Brotli. Not run: phones, Safari, the 3D
  path, pipeline precaching (evaluation §6 and "What was not run"). The Examples project declares no scripts folder,
  so the check copied `tour.script` into the built package.

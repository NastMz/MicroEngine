# 0086 — The browser's tier-1 device is MicroEngine's WebGL 2 device; WebGPU follows when .NET's toolchain allows SDL's

Status: Proposed (2026-12-05), for the owner, on [WEBGPU-1](../evaluations/webgpu-1.md) (issue #192). Task record:
[`odd/tasks/webgpu-1.md`](../../odd/tasks/webgpu-1.md). Builds on [ADR 0028](0028-graphics-device-contract.md) (the
device contract), [0042](0042-offline-shader-toolchain.md) (shaders compiled ahead of time),
[0046](0046-tier1-device-selection.md) (device selection), [0047](0047-sdl-browser-platform.md) (SDL in browsers),
[0064](0064-drawing-api-over-the-device-layer.md) and [0071](0071-post-processing-window-stage-mip-levels-draw-order.md)
(materials, targets and post-processing on `IRenderer`). Amends 0057's consequence "deferred until SDL_GPU has a web
backend".

## Context

Materials, render targets and post-processing run their shaders on the tier-1 device (`sdl-gpu`), which browsers do
not have: the browser build runs SDL_Renderer only, so a game's shaders show their fallbacks there. SDL's `main` has a
WebGPU backend for SDL_GPU, but it requires Asyncify and Emscripten 4.0.10 or later, while the .NET 10 browser runtime
supports no Asyncify and ships Emscripten 3.1.56, which every native library of the build must use. It also accepts
only WGSL, which the shader tool cannot produce. WebGPU itself is missing on much of Android and on Firefox for Linux.
WebGL 2 runs in every current browser, covers every operation of the device contract, keeps readback synchronous, and
its shading language is a backend of SPIRV-Cross, which the shader tool already runs.

## Decision

- **A WebGL 2 device.** `MicroEngine.Graphics.WebGL` implements the device contract on WebGL 2 through `[JSImport]`
  (one interop call per command list and per resource created), with the features `sdl-gpu` declares: render targets,
  repeat and mirror addressing, mip levels, custom blending, shaders, depth, instancing, separate filters. No SDL. It
  is carried by `MicroEngine.Sdl`, like the SDL_GPU device, and its JavaScript module ships in the web host.
- **Selected as the tier-1 device.** In a browser, `GraphicsSettings.Device = "sdl-gpu"` (or `--graphics sdl-gpu`)
  creates it on the page's canvas instead of SDL_Renderer. A game's settings and drawing code are the same on every
  platform; the capabilities and diagnostics name `webgl2`.
- **A shader format.** `ShaderFormat.GlslEs` (GLSL ES 3.00 source), written by `microengine shaders` for every shader
  from the SPIR-V it already compiles: uniform blocks flattened to `vec4` arrays so the Direct3D packing is uploaded
  as is, combined samplers named by slot, stage inputs and outputs named by location, depth remapped to [−1, 1], and
  y negated because every pass of the device renders into a framebuffer object whose row 0 is its top. Compiled files
  become format version 3; every committed `.shader` is recompiled.
- **Fallback.** ADR 0046 holds: a game asking for the tier-1 device where WebGL 2 cannot start stops with the reason,
  never on tier 0 silently. A game on the default device keeps its materials' fallbacks (ADR 0064).
- **WebGPU is sequenced, not rejected.** SDL_GPU's WebGPU backend becomes the WebGPU path when the .NET browser
  toolchain ships Emscripten 4.0.10 or later with Asyncify or JSPI, and SDL releases the backend as stable; then the
  shader tool gains WGSL and the browser offers both devices, WebGL 2 remaining the fallback. A device of MicroEngine's
  own on WebGPU is not built: it would need a WGSL converter the tool cannot obtain as a binary, an asynchronous
  readback the contract does not have, and still WebGL 2 beside it, for no operation the contract lacks today.

## Evidence

[WEBGPU-1 §6](../evaluations/webgpu-1.md#6-results-of-the-implementation): the Examples sample's tour on `sdl-gpu`
gives captures pixel-identical to desktop `sdl-gpu` in Chrome and Firefox (47 of 53; the rest differ for reasons of
the page, the same on the default device, or by one level on one capture); a page without WebGL 2 refuses with the
reason; the device adds about 26 KB with Brotli.

## Consequences

- Shaders, materials, render targets and post-processing chains run in browsers on the tier-1 device, from the same
  game code and the same `.shader` files; the 3D path uses the same operations and has not been run in a browser yet.
- One more device to keep conformant; it is exercised by the browser checks, not by the desktop test run.
- `.shader` files grow by a GLSL ES copy of each shader; an older SDK refuses version-3 files with a message to
  recompile.
- On-screen touch controls are not drawn on the tier-1 device (they are SDL_Renderer drawings), in browsers as on
  desktop.
- First use of a pipeline links its GLSL in the browser; precaching during loading is possible and left for later.
- Not decided here: compute shaders and storage buffers in the contract; a WGSL converter in the tool.

# WEBGPU-1: a shader-capable renderer in browsers

Issue NastMz/MicroEngine#192. Decision: [ADR 0086](../decisions/0086-programmable-browser-device-on-webgl2.md). Task
record: [`odd/tasks/webgpu-1.md`](../../odd/tasks/webgpu-1.md). Checked 2026-12-05.

## 1. The developer's problem

A game that draws with `Material2D`, render targets and `PostProcess` (ADRs 0057, 0064, 0071) sees its shaders on
desktops and phones when it selects the tier-1 device (`GraphicsSettings.Device = "sdl-gpu"`), and sees the material's
fallback in a browser, where only SDL_Renderer runs (ADR 0047). Scenarios beyond the four demos that this blocks in a
browser build, each with the same code that already works on desktop:

- a pixel-art game with a palette-swap or outline material on its sprites (one material, a thousand sprites);
- a top-down game with a water or heat-haze material on a tile layer drawn into a render target;
- any game with `Blur`, `Bloom`, `Crt` or a `ShaderEffect` of its own in a `PostProcess` chain (the reduced forms
  of ADR 0071 replace the picture with an approximation, and `ShaderEffect` disappears);
- a jam game published only as a web page, whose author never sees the shader they wrote unless they ship a download;
- the 3D path (`Renderer3D`), which needs depth and custom shaders and has no browser device at all.

What a developer must write today to get any of these in a browser: nothing works; there is no device to select and
no shader format a browser can run. The issue's requirement is that the same `IRenderer`, `Material2D`, `Assets` and
render-target code runs unchanged.

## 2. What exists, verified

### 2.1 The engine's seams

- **Device contract** (`MicroEngine.Graphics.Devices`, ADR 0028): `IGraphicsDevice` with textures, render targets,
  samplers, buffers, shaders, pipelines, command lists, fenced readback (`ReadPixels` returns a `ReadbackRequest`
  whose `Wait()` blocks) and a surface target. A command list is a flat array of `Command` records plus one payload
  buffer, executed at `Submit`.
- **Tier 1 today**: `SdlGpuDevice` (`src/MicroEngine.Graphics.SdlGpu`, 849 lines) on Direct3D 12, Vulkan and Metal.
  Its surface target is a device-owned texture copied to the swapchain at `Present`.
- **Shader files** (`CompiledShader`, ADR 0042): one HLSL source per stage compiled by `microengine shaders` with DXC
  to DXIL and SPIR-V; SPIRV-Cross (in process, `Silk.NET.SPIRV.Cross` 2.22.0) turns the SPIR-V into MSL and reflects
  the parameters. Uniform data follow Direct3D's packing (`-fvk-use-dx-layout`). Committed `.shader` files: 14.
- **Browser host** (`src/MicroEngine.Cli/Hosts/web`): .NET 10 `browser-wasm`, single-threaded, SDL 3.5.0 at
  `ea7a2da` compiled with the workload's Emscripten 3.1.56 (`web/toolchain.env`), `SDL_GPU=OFF`. JavaScript
  interop precedent: `BrowserAudioSink` calls the page through `[JSImport(..., "microengine")]`.
- **Device selection** (ADR 0046): `GraphicsSettings.Device`; the browser profile offers only `sdl-renderer`.

### 2.2 SDL_GPU over WebGPU (alternative 1)

Read in SDL `main` at `61c9109` (2026-12-05); the commit MicroEngine pins (`ea7a2da`, 2026-10) has no
`src/gpu/webgpu` at all.

- The backend exists (`src/gpu/webgpu/SDL_gpu_webgpu.c`, 6,025 lines) and is the upstreamed form of the SDL_GPU
  WebGPU port; CMake calls it "experimental" (`SDL_WEBGPU`, default ON only under Emscripten). It accepts only WGSL
  (`shader_formats = SDL_GPU_SHADERFORMAT_WGSL`); SPIR-V, DXIL and MSL are not accepted.
- Under Emscripten it links Emdawnwebgpu (`--use-port=emdawnwebgpu`, `cmake/sdlchecks.cmake`), whose remote port
  needs **Emscripten 4.0.10 or later**. The .NET 10 workload ships **3.1.56**, and native libraries in a .NET browser
  build must be compiled by the workload's own Emscripten (`web/README.md`). A newer Emscripten cannot be swapped in.
- It **requires Asyncify**: device creation fails with "SDL was not linked with Asyncify! The SDLGPU WebGPU backend
  requires Asyncify." Adapter and device requests, fences and buffer downloads spin on `wgpuInstanceWaitAny` with
  `SDL_DelayNS`, which under Emscripten yields only through Asyncify. The .NET browser runtime is not built for
  Asyncify; JSPI support for .NET is an open proposal (dotnet/runtime#80904, milestone "Future").
- Licence: zlib (SDL). Maintenance: inside SDL, released with 3.6 at the earliest.

Verdict: not adoptable now, for reasons outside MicroEngine and outside SDL's control of the backend: the .NET
toolchain's Emscripten version and its lack of Asyncify. Both conditions are checkable and recorded as the ADR's
revisit trigger. It would also need WGSL, which the shader tool cannot produce (§2.5).

### 2.3 A MicroEngine WebGPU device (alternative 2)

The device contract maps onto WebGPU closely (render passes, pipelines, bind groups), and .NET can reach WebGPU only
through JavaScript (`[JSImport]`); there is no maintained WebGPU binding for .NET's browser target, and Emdawnwebgpu
needs the newer Emscripten of §2.2. Facts that set its cost:

- **Availability** (web.dev, November 2025): Chrome and Edge 113+ on Windows, macOS, ChromeOS; Chrome 121+ on
  Android 12+ with Qualcomm or ARM GPUs only; Firefox 141+ on Windows and 145+ on Apple Silicon (not Linux, Android
  or Intel Macs); Safari 26 on macOS and iOS. A second device is therefore still needed for a large part of Android
  and for Firefox on Linux.
- **Shaders**: WGSL only. SPIRV-Cross has no WGSL backend. The converters are Tint (Dawn, C++) and Naga (wgpu,
  Rust); neither publishes a prebuilt command-line binary (Naga's documented install is `cargo install naga-cli`), so
  the shader tool would gain a Rust or C++ build dependency on every developer host, or a converter compiled to
  WebAssembly shipped in every page.
- **Readback**: `GPUBuffer.mapAsync` is asynchronous and a single-threaded page cannot block, so
  `ReadbackRequest.Wait()` cannot be honoured; captures would need a contract change (readback completed by the frame
  loop).
- **Start-up**: `requestAdapter`/`requestDevice` are promises; the page would request the device before the game
  starts. Pipeline creation has an async form (`createRenderPipelineAsync`) for precaching.

### 2.4 A MicroEngine WebGL 2 device (alternative 3)

- **Availability**: every current browser on every platform the browser build supports (Chrome 56+, Firefox 51+,
  Safari 15+, Android and iOS browsers); SDL_Renderer itself already draws on WebGL in the browser build
  (`-sMAX_WEBGL_VERSION=2`).
- **Contract coverage**: render targets (framebuffers), repeat and mirror addressing, mip levels
  (`generateMipmap`), every blend factor and operation including min and max, depth attachments (16, 24, 32-bit
  float), instancing, separate filters, 16 and 32-bit indices, uniform data. The one tier-1 feature it lacks is
  compute, which no operation of the contract uses (`GraphicsFeatures.ComputeShaders` is not declared by `sdl-gpu`
  either). `DrawIndexed`'s base vertex has no core WebGL 2 call; rebinding the vertex attributes at an offset of
  `baseVertex × stride` gives the same result.
- **Readback**: `readPixels` is synchronous, so the contract's `Wait()` holds unchanged.
- **Shaders**: GLSL ES 3.00 is a SPIRV-Cross backend the tool already links, from the SPIR-V it already makes. The
  differences from Direct3D conventions are handled at compile time: uniform blocks are flattened to `vec4` arrays,
  so the Direct3D packing the reflection records is uploaded byte for byte (GLSL ES 3.00 cannot declare member
  offsets); separate textures and samplers become combined samplers named by slot; stage inputs and outputs are named
  by location (ES 3.00 matches them by name); clip-space depth is remapped from [0, 1] to [−1, 1]. Rows: every pass
  renders into a framebuffer object with the vertex stage's y negated, so row 0 of every target is its top, as on
  Direct3D; the surface is such an object too, copied to the canvas flipped at `Present` (the same one copy per frame
  `SdlGpuDevice` makes).
- **Interop**: one `[JSImport]` call per command list (the list's commands encoded into one buffer, payload passed as
  a memory view without copying), plus one call per resource created. The batcher's draws stay batched; a frame is a
  few calls, not one per GL function.
- **Cost of a second backend**: about the size of `SdlGpuDevice` in C# plus a JavaScript module of similar size,
  tested by the existing device and renderer conformance code through the browser checks.

### 2.5 The shader toolchain

| Target | From | Tool | State |
| --- | --- | --- | --- |
| DXIL, SPIR-V | HLSL | DXC (Windows package) | shipped |
| MSL | SPIR-V | SPIRV-Cross (in process) | shipped |
| GLSL ES 3.00 | SPIR-V | SPIRV-Cross (in process) | this issue |
| WGSL | SPIR-V | Tint or Naga (no prebuilt binaries) | not available to the tool |

Shader Graph (#190) compiles a typed graph to the same `.shader` files, so a new format added to the tool reaches
graph-authored materials without work in #190. Compiling on Linux and macOS (DXC) stays with GRAPHICS-3 #181 and
CONTENT-1 #113; GLSL ES output adds nothing there, because SPIRV-Cross already runs on every host.

Runtime preparation: GLSL is compiled by the browser when a pipeline is created. The engine already creates pipelines
on first use per blend state and target format (ADR 0057); first-use hitching in WebGL is the shader link of that
pipeline. `KHR_parallel_shader_compile`, where present, lets a loader create pipelines during loading and poll
completion; that precache is a later step, not needed for correctness (§5).

## 3. Comparison

| | 1. SDL_GPU on WebGPU | 2. MicroEngine WebGPU | 3. MicroEngine WebGL 2 |
| --- | --- | --- | --- |
| Can run in the .NET browser build today | no (Asyncify, Emscripten ≥ 4.0.10) | yes, through JS | yes, through JS |
| Browsers | WebGPU ones | WebGPU ones (gaps on Android, Firefox Linux) | all current |
| Shader formats | WGSL | WGSL | GLSL ES 3.00 |
| Shader tool cost | new converter (Rust/C++) | new converter (Rust/C++) | none (SPIRV-Cross, already linked) |
| Device contract unchanged | yes | no (async readback) | yes |
| Fallback still needed | yes | yes | only for browsers without WebGL 2 (the tier-0 device) |
| Engine code to write | build flags | device + JS module | device + JS module |
| Capabilities beyond the contract | compute, storage | compute, storage | none |
| Maintenance | SDL's | the engine's, plus a moving WebGPU spec | the engine's; WebGL 2 is frozen |

Performance is a constraint, not the criterion: the 2D batcher issues a handful of draws per frame on any of them,
and one interop call per command list keeps .NET-to-JavaScript crossings per frame in single digits.

## 4. Decision (ADR 0086)

- **The browser's tier-1 device is a MicroEngine WebGL 2 device** (`MicroEngine.Graphics.WebGL`), reached through
  JavaScript interop, implementing the device contract unchanged. In a browser, `GraphicsSettings.Device = "sdl-gpu"`
  (the SDL platform's tier-1 device) creates it, so a game's settings, materials, render targets and post-processing
  are the same code on every platform; `Capabilities.Backend` and the diagnostics say `webgl2`.
- **A shader format `GlslEs`** produced by `microengine shaders` for every shader, with the conventions of §2.4;
  compiled files move to format version 3.
- **Fallback**: unchanged rules of ADR 0046 and 0064. A game that asks for the tier-1 device and runs where WebGL 2
  is missing stops with the reason (it never runs on tier 0 silently); a game on the default device keeps its
  materials' fallbacks.
- **WebGPU is not rejected; it is sequenced**: alternative 1 becomes the WebGPU path when the .NET browser toolchain
  ships Emscripten ≥ 4.0.10 and either Asyncify or JSPI support, and SDL's backend leaves "experimental"; until then
  nothing in the contract needs what only WebGPU gives (compute and storage buffers are not operations of the
  contract). When they become operations, the WebGPU device is added beside WebGL 2, which stays as the fallback.

## 5. Integration, concretely

| Where | Change |
| --- | --- |
| `ShaderFormat` | `GlslEs = 8` (additive) |
| `CompiledShader` | accepts and writes `"glsl-es"`; `FormatVersion` 3 (an older SDK reading a new file says to recompile) |
| `microengine shaders` | adds GLSL ES output; every committed `.shader` is recompiled in the same change |
| `MicroEngine.Graphics.WebGL` (new, carried by `MicroEngine.Sdl`) | `WebGlDevice : GraphicsDeviceBase`, `[JSImport]` only, no SDL |
| web host `wwwroot` | `webgl.js`, registered with the page's other imports |
| `SdlPlatform` (browser) | offers `sdl-gpu`; creates `WebGlDevice` on the page's canvas, with no SDL_Renderer |
| docs | render targets and shaders guide, packaging, release notes, migrations |

Known differences on that device, named: on-screen touch controls are drawn with SDL_Renderer and are not drawn on
the tier-1 device (as on desktop `sdl-gpu`); VSync is the page's.

## What was not run

- SDL's WebGPU backend was read, not built: its two blockers are stated by its own code and build files.
- No WebGPU device was prototyped; §2.3 rests on the WebGPU specification's asynchronous readback and the converters'
  distribution, not on a measurement.
- Availability figures are web.dev's (November 2025), not measured on devices.
- Results of the WebGL 2 implementation (browser checks, comparison with desktop `sdl-gpu`, size) are recorded in
  the task record as each slice lands.

# 0087 — Shader compilers built from their sources, so shaders compile on every desktop system

Status: Accepted (2026-12-06), on [SHADERS-XPLAT-1](../evaluations/shaders-xplat-1.md) (issue #279). Supersedes the
"Windows only for compiling" and "DXC is not redistributed" items of
[ADR 0042](0042-offline-shader-toolchain.md); amends [ADR 0084](0084-common-native-pipeline.md), whose decision kept the
official DXC package.

## Context

`microengine shaders` compiled only on x64 Windows: DXC (HLSL to DXIL and SPIR-V) came from Microsoft's
`Microsoft.Direct3D.DXC` package, which has Windows binaries only, restored on first use; SPIRV-Cross (SPIR-V to MSL
and GLSL ES, and the reflection) was built by the native pipeline for `win-x64` only until this decision. A developer on
Linux or a Mac could not change a shader, and a CI job that checks committed shaders had to run on Windows.

Microsoft also publishes a Linux x64 archive, but no macOS build, and each official build names itself differently in
the DXIL it writes (the package `dxcoob 1.8.2505.32 (b106a961d)`, the Linux archive `dxc(private) 1.8.0.4950`), so two
hosts using official binaries write different bytes for the same shader. Since DXC 1.8.2505 the compiler validates
and signs DXIL itself, so the Windows-only `dxil` library is not needed (evaluation §4, Run).

## Decision

- **DXC is built from its pinned sources by the native pipeline** (`natives/dxc`): the commit of the package the
  repository used (`b106a961d`, tag `v1.8.2505.1`), its three submodules pinned as source modules, the settings of
  DXC's own predefined cache, the `dxc` target only (the program and the `dxcompiler` library), and the fixed version
  file of the sources (`HLSL_ENABLE_FIXED_VER`), so every build names the compiler `dxcoob 1.8.2505.0` and every host
  writes the same bytes. Runtimes: `win-x64`, `linux-x64`, `osx-arm64`, `osx-x64`.
- **SPIRV-Cross returns to every desktop runtime** (the same four).
- **The tool ships both compilers** (`MicroEngine.Native.Dxc.Desktop` and `MicroEngine.Native.SpirvCross.Desktop`, NCSA,
  Apache 2.0 and MIT, with their licence files in the tool's notices). The `Microsoft.Direct3D.DXC` package and its
  first-use restore are gone; `MICROENGINE_DXC` still names another dxc program. DXC runs as a program, as before; on
  Linux and macOS the tool puts the program's own folder on the library path, because LLVM's build points it at `../lib`.
- **`microengine shaders` runs on the four runtimes**; elsewhere it stops with exit code 3 and names the systems it runs
  on. The file format, the command and its options do not change. HLSL stays the source language.
- **The pipeline gains two general manifest fields**: `upstream.modules` (source archives pinned by commit and hash,
  extracted into a relative path; `natives update` moves each to the commit the new tag records) and a recipe's
  `targets` (the CMake targets to build).
- **CI** makes DXC and SPIRV-Cross for every desktop runtime (macOS ones on macOS runners) wherever .NET builds; the
  shaders tests compile every shader folder of the repository and compare it with the committed files on Linux,
  Windows and macOS; platforms.yml's macOS job runs the 3D slice on `sdl-gpu`, which on macOS is Metal, so the MSL the
  tool writes is executed.

## Consequences

- A developer on Windows x64, Linux x64 or a Mac (Apple silicon or Intel) changes shaders with the same command and
  writes the same files as everyone else. Windows on Arm and Linux on Arm are not covered yet: each is a recipe.
- Every committed `.shader` file changed once, in its DXIL's compiler string and hash; the code is the same.
- The repository builds DXC (an LLVM fork) on three kinds of runner. The first build of a pin is long; later runs hit
  the cache by key. A DXC update is `natives update dxc` and a recompilation of the repository's shaders.
- The tool package is larger: DXC is about 22 MB per runtime.
- NATIVES-1's "DXC: keep the official package" no longer holds: the official package cannot cover macOS nor give the
  same bytes as a Linux build.

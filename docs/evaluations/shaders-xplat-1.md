# SHADERS-XPLAT-1: compiling shaders on Windows, Linux and macOS

Date: 2026-12-06. Issue #279. Branch `claude/shaders-xplat-1-10a511` (from `main` 83cc9c7). Decision:
[ADR 0087](../decisions/0087-shader-compilers-built-from-source.md). Record:
[`odd/tasks/shaders-xplat-1.md`](../../odd/tasks/shaders-xplat-1.md).

Evidence words as in NATIVES-1: **Run** (executed, output read), **Read** (file, repository or official page, cited),
**Not run** (inference).

## 1. Question

`microengine shaders` compiled only on x64 Windows ([ADR 0042](../decisions/0042-offline-shader-toolchain.md)): DXC
came from Microsoft's `Microsoft.Direct3D.DXC` package, Windows binaries only, and NATIVES-1 P1 built SPIRV-Cross for
`win-x64` only until this issue. The owner's rules for the answer:

- DXC need not produce every format: DXIL is for Direct3D 12, SPIR-V for Vulkan, MSL for Metal.
- Different tools per format or per host are acceptable when licensing, availability or quality call for it.
- The API stays single: one HLSL source, one `microengine shaders` command, one `CompiledShader` (`.shader`) with every
  format.

What a developer outside the repository needs: install the tool on the machine they work on (Windows, Linux or a Mac),
change a shader, run `microengine shaders`, commit the result, and have every other machine (their CI included) agree
that the committed files are current.

## 2. What each format needs

| Format | Consumer | Producer today | Off-Windows constraint |
| --- | --- | --- | --- |
| DXIL | SDL_GPU on Direct3D 12 | DXC (HLSL front end and DXIL back end) | Only DXC emits DXIL from HLSL. DXIL must carry a validator hash or Direct3D 12 refuses it. |
| SPIR-V | SDL_GPU on Vulkan | DXC `-spirv` | Any HLSL-to-SPIR-V compiler would do, but the reflection and the other three formats derive from it. |
| MSL | SDL_GPU on Metal | SPIRV-Cross from the SPIR-V | SDL_GPU takes MSL *source*; Apple's `metal` compiler (Xcode only) is not needed. |
| GLSL ES 3.00 | the browser's WebGL 2 device (ADR 0086) | SPIRV-Cross from the SPIR-V | none |

So the question is DXC (DXIL and the SPIR-V the rest derives from) and SPIRV-Cross (already built from source by the
native pipeline, ADR 0084).

## 3. Candidates

| Tool | Licence, redistribution | Hosts with binaries | Native pipeline can build it | Output and reflection | Maintenance |
| --- | --- | --- | --- | --- | --- |
| DXC, `Microsoft.Direct3D.DXC` NuGet (today) | `dxc.exe`, `dxcompiler.dll`: NCSA. `dxil.dll`: Microsoft licence, "solely for use on Windows". Not redistributed by the tool. | win-x64, win-arm64 | n/a (official binaries) | reference | Microsoft, monthly-ish releases |
| DXC, GitHub release archives | Windows zip as above; `linux_dxc_*.x86_64.tar.gz`: NCSA, with `libdxil.so` under the same Windows-only licence file | win-x64, win-arm64, **linux-x64 only**; no macOS, no Linux arm64 | n/a | DXIL code identical to the NuGet build; the embedded version string differs (§4) | Microsoft |
| DXC built from its sources (pinned commit, CMake) | NCSA, plus SPIRV-Tools (Apache 2.0), SPIRV-Headers and DirectX-Headers (MIT): redistributable everywhere | any host CMake and a C++17 compiler reach: win-x64, linux-x64, osx-arm64, osx-x64 | yes: one CMake project, three submodules (§5) | byte-identical to the NuGet build apart from the version string (§4) | MicroEngine pins and rebuilds; Microsoft maintains the code |
| Vortice.Dxc.Native 1.0.6 | Microsoft licence with `requireLicenseAcceptance` | win-x64, win-arm64, linux-x64 | n/a | DXC's own binaries | third party |
| Slang | Apache 2.0 WITH LLVM-exception | 6 hosts | yes | its HLSL dialect differs; **DXIL still needs dxcompiler** | NVIDIA / Khronos |
| glslang (HLSL front end) | BSD-3 and others | many | yes | no DXIL; its HLSL front end has been deprecated since April 2026 | Khronos |
| SDL_shadercross | zlib | none: no releases or tags | yes | wraps the same DXC and SPIRV-Cross | SDL team |
| Apple `metal` | Xcode licence, not redistributable | macOS with Xcode | no | metallib; not needed, SDL_GPU compiles MSL source | Apple |
| SPIRV-Cross built from source (today, win-x64) | Apache 2.0 | n/a | yes, already (natives/spirv-cross) | reference | Khronos |

Read: DXC's GitHub releases page and `LICENSE-MS.txt`; nuget.org metadata of `Microsoft.Direct3D.DXC` and
`Vortice.Dxc.Native`; Slang's releases; glslang's README; SDL_shadercross's repository.

## 4. What DXIL means off Windows

Two facts settle it.

**The validator is not needed.** Since DXC 1.8.2502 the validator's hash is open source, and since 1.8.2505 the
compiler always uses its internal validator. Run: the Linux release archive compiled the repository's shaders with
`libdxil.so` removed and wrote the same DXIL as with it. So DXIL off Windows needs only `dxcompiler` (NCSA), never the
Windows-only `dxil` library.

**The bytes depend on the build, not the host.** Run, over the repository's shader stages:

- SPIR-V from the Linux release archive equals the Windows NuGet package's, byte for byte, on all 18 stages compared.
- DXIL from the Linux archive differs from the NuGet package's in two places only: the compiler identification string
  the DXIL carries (`dxc(private) 1.8.0.4950` against `dxcoob 1.8.2505.32 (b106a961d)`) and the hash that covers the
  container. The code is identical.
- The NuGet build 1.8.2505.32 is commit `b106a961d` (tag `v1.8.2505.1`). Built from that commit with
  `HLSL_ENABLE_FIXED_VER=ON` (the version file of the sources, `utils/version/version.inc`, no git needed), DXC
  writes `dxcoob 1.8.2505.0`: SPIR-V identical to the NuGet package's on 23/23 stages, DXIL identical apart from that
  string and the hash.

So official binaries cannot give the same DXIL on every host (the Linux archive and the Windows package name themselves
differently, and there is no macOS binary at all), while one pinned source build with the fixed version file names
itself the same way wherever it is built.

**The new DXIL runs.** Run: the conformance suite of the SDL_GPU device on Direct3D 12 (NVIDIA RTX 4070 Ti SUPER,
`shaders=Dxil`) plus the Material2D and 3D slice GPU tests, 116 passed, with every committed shader recompiled by the
source-built DXC (the palette swap and the full-screen effects among them).

## 5. Building DXC with the native pipeline

DXC is one CMake project (an LLVM 3.7 fork) with three submodules it builds with: SPIRV-Headers, SPIRV-Tools and
DirectX-Headers (googletest is for its tests). The pipeline needed two additions, both general:

- **`modules`** in a manifest's `upstream`: a source archive pinned by commit and hash, extracted into a relative path
  of the source tree. `natives update` moves each module to the commit the new tag records (`git ls-tree` of the
  submodule's gitlink, fetched without blobs), so an update stays one command.
- **`targets`** in a build recipe: the CMake targets to build (`dxc` and the `dxcompiler` library it loads), so the
  hundreds of LLVM tools DXC's tree defines are not built.

The recipes use the settings of DXC's own `cmake/caches/PredefinedParams.cmake` with its tests off and the fixed
version file. Windows links the C runtime in (`/MT`) as SPIRV-Cross does. On Linux and macOS, LLVM's build sets the
program's library search path to `../lib`, which does not exist in a package, so the tool puts the program's own folder
on the library path when it runs it.

Run: the driver built `dxc win-x64` from the pinned archives (source and modules hash-checked), and the tool compiled
every shader folder of the repository with it. Not run here: the Linux container and macOS builds (Docker Desktop on the
evaluation machine stopped responding mid-build); CI builds them, and `--check` on Linux and macOS proves they write
the same bytes as Windows.

## 6. Decision

DXC is built from its pinned sources by the native pipeline (`natives/dxc`) for win-x64, linux-x64, osx-arm64 and
osx-x64, with the fixed version file, and ships with the tool next to SPIRV-Cross, which returns to every desktop
runtime. HLSL stays the source language. The `Microsoft.Direct3D.DXC` package and its first-use restore are removed.

Why not the alternatives:

- **Official binaries per host** (NuGet on Windows, the release archive on Linux): no macOS binary exists, and the two
  official builds write different DXIL bytes, so `--check` would fail on one host for files the other wrote.
- **Slang or glslang**: neither produces DXIL without DXC; glslang's HLSL front end is deprecated.
- **SDL_shadercross**: no releases, and it wraps the same two compilers.
- **Vortice.Dxc.Native**: no macOS, and Microsoft's licence terms.

This supersedes the NATIVES-1 row "DXC: keep the official package (owner, 2026-12-05)": that decision held while
compiling was Windows-only; the official package has no macOS build and cannot give the same bytes as a Linux build.

## 7. Consequences

- `microengine shaders` runs on win-x64, linux-x64, osx-arm64 and osx-x64, and every one of them writes the same files.
  win-arm64 and linux-arm64 developers get a clear error; adding them is a recipe each (follow-up).
- Every committed `.shader` changes once: the DXIL's compiler string becomes `dxcoob 1.8.2505.0` and its hash follows.
  Nothing else in any file changes.
- The tool package grows by DXC for four runtimes (22 MB for win-x64, Run; the others are measured when CI packs
  them) and carries DXC's licence files.
- The first CI run builds DXC on three runners (Windows, the Linux container, macOS); later runs hit the cache by key.
- MSL is executed on Metal for the first time: platforms.yml's macOS job runs the 3D slice on `sdl-gpu`.

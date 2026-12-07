# SHADERS-XPLAT-1: compiling shaders on Windows, Linux and macOS

Objective: `microengine shaders` compiles on every desktop system, with one HLSL source, one command and one `.shader`
file. Issue #279. Branch `claude/shaders-xplat-1-10a511` (from `main` 83cc9c7). Delivery: `single-pr`. Tests:
`dotnet test tests/MicroEngine.Cli.Tests`, `dotnet test tests/MicroEngine.Natives.Tests`, `node --test .github/scripts`.
Evaluation [`docs/evaluations/shaders-xplat-1.md`](../../docs/evaluations/shaders-xplat-1.md), decision
[ADR 0087](../../docs/decisions/0087-shader-compilers-built-from-source.md).

## Specs

- S1 Goal: "Today `microengine shaders` compiles only on Windows (ADR 0042) [...] Make it compile on Windows, Linux and
  macOS."
- S2 Owner rules: "DXC does NOT have to produce every format." "Using different tools per format or per host system is
  fine when licensing, availability or quality call for it." "What stays single is the API: one shader source, one
  `microengine shaders` command, one `CompiledShader` (`.shader`) with every format the device needs."
- S3 Research first: a comparison per format and host (licence and redistribution, x64 and arm64 hosts, whether
  `natives/` can build it, output against today's Windows output, reflection, maintenance) over DXC on Linux and
  macOS, glslang, Slang, SPIRV-Cross, Apple's `metal`, SDL_shadercross, `Vortice.Dxc.Native`. "Decide what DXIL means off
  Windows." Evaluation under `docs/evaluations/`, its conclusion posted on #279.
- S4 "Write an ADR that supersedes ADR 0042's \"Windows only for compiling\"", numbered 0087, `docs/decisions/README.md`
  re-checked on origin/main before the PR.
- S5 Implement: the command on all three desktop systems; SPIRV-Cross (or its replacement) for every desktop runtime
  through the native pipeline; P1's temporary restriction removed (#279 references in `natives/`,
  `.github/workflows/`, docs); CI restores the natives on each system that needs them; "Execute MSL output on Metal at
  least once."
- S6 Docs that state the Windows limit, `docs/guide/release-notes.md` under `## Next release`, migrations if anything
  breaks.
- S7 Coordination: "Keep HLSL as the accepted source language unless your evaluation gives a strong reason not to."

## Tasks

| ID | Specs | Route | Status | Evidence |
| --- | --- | --- | --- | --- |
| T1 | S2, S3 | inline | done | evaluation §3–§4 (Run: Linux archive, source build against the NuGet build, D3D12 conformance) |
| T2 | S5 | inline | done | driver: `upstream.modules`, recipe `targets`, `natives update` of modules; `natives/dxc`; spirv-cross four runtimes; Natives tests 56/56 |
| T3 | S1, S5 | inline | done | `Shaders.cs` runs the tool's DXC on four runtimes; every `.shader` recompiled; ShadersTests 11/11 on Windows |
| T4 | S5 | inline | done locally; CI runs on the pull request | `shader-tools` matrix job (`apple: true`) in checks, platforms and sdk; Metal step in platforms.yml's macOS job |
| T5 | S4, S6, S7 | inline | done | ADR 0087, 0042 and 0084 amended, guides, release notes, migrations, notices |

## Log

- L1 (2026-12-06) The request, verbatim:

  > Background (from the session that started this one):
  > MicroEngine is a C# 2D game engine and SDK. Its shader toolchain is defined by ADR 0042: HLSL is compiled ahead of time by `microengine shaders` (in `src/MicroEngine.Cli`) into `.shader` files. DXC produces DXIL and SPIR-V, and SPIRV-Cross produces MSL and reflection. DXC's NuGet package has Windows binaries only, so compiling works only on Windows.
  >
  > The native dependency initiative (ADR 0084, `natives/`, issues #254 and #258–#264, all merged) builds libraries from manifests. NATIVES-P1 (#262, PR #280) moved SPIRV-Cross onto that pipeline, but for win-x64 only, as a temporary patch that references #279.
  >
  > The owner wants a strategy that uses the right tool per backend, so each format may come from a different tool. Everything stays behind one shader API, and the work must be designed together with SHADER-GRAPH-1 (#190). The repository is public. Pull requests need the "CI result" check, and the orchestrator merges them.
  >
  > Task:
  > Work issue NastMz/MicroEngine#279 (SHADERS-XPLAT-1). Read it in full with `gh issue view 279`, and read AGENTS.md and the docs it points to before planning.
  >
  > ## Goal
  > Today `microengine shaders` compiles only on Windows (ADR 0042), because the whole chain depends on DXC from the `Microsoft.Direct3D.DXC` package. Make it compile on Windows, Linux and macOS.
  >
  > ## Rules from the owner
  > - DXC does NOT have to produce every format. Each GPU backend takes its own format:
  >   - DXIL for Direct3D 12
  >   - SPIR-V for Vulkan
  >   - MSL/metallib for Metal
  > - Using different tools per format or per host system is fine when licensing, availability or quality call for it.
  > - What stays single is the API: one shader source, one `microengine shaders` command, one `CompiledShader` (`.shader`) with every format the device needs.
  >
  > ## Steps
  > 1. **Research first.** Build a comparison table per format and per host system, covering:
  >    - licence and whether the MIT tool package may redistribute it
  >    - which hosts it runs on (x64 and arm64)
  >    - whether the native pipeline of ADR 0084 (`natives/`) can build it from source, or it ships as an official package
  >    - output correctness against today's Windows output (byte-identical where possible, otherwise executed on the device)
  >    - reflection data (the resource counts SDL_GPU needs)
  >    - maintenance and upstream activity
  >
  >    Candidates to evaluate:
  >    - DXC on Linux and macOS
  >    - glslang
  >    - Slang
  >    - SPIRV-Cross (already built by the native pipeline, see `natives/spirv-cross`)
  >    - Apple's `metal`
  >    - SDL_shadercross
  >    - `Vortice.Dxc.Native`
  >
  >    Decide what DXIL means off Windows. The `dxil.dll` signing licence is Windows-only.
  >
  >    Prior notes are in `docs/evaluations/graphics-1.md` (rows "Compiling shaders outside Windows" and "DXC for Linux", §7).
  >
  >    Write the evaluation under `docs/evaluations/`, and post its conclusion as a comment on #279.
  > 2. **Decide and record.** Write an ADR that supersedes ADR 0042's "Windows only for compiling".
  >    - ADR numbering: the last ADR on main is 0086. Another session is working on SHADER-GRAPH-1 (#190) at the same time. Take 0087 for this ADR, and re-check `docs/decisions/README.md` on origin/main right before opening the PR.
  > 3. **Implement.**
  >    - Make `microengine shaders` work on all three desktop systems.
  >    - Build SPIRV-Cross (or its replacement) for every desktop runtime through the native pipeline.
  >    - Remove P1's temporary Windows-only restriction. Search for #279 references in `natives/`, `.github/workflows/` and the docs.
  >    - Make CI restore the natives on each system that needs them.
  >    - Execute MSL output on Metal at least once. `platforms.yml` macOS runners can do this.
  > 4. **Update** the docs that state the Windows limit (guides, `docs/guide/release-notes.md` under `## Next release`, migrations if anything breaks).
  >
  > ## Coordination
  > SHADER-GRAPH-1 (#190) generates shaders from a typed graph, which emits HLSL source today. Keep HLSL as the accepted source language unless your evaluation gives a strong reason not to. If you change it, say so on #190.
  >
  > ## Delivery
  > - Follow the repository's ODD workflow: a feature record in `odd/tasks/`.
  > - Conventional Commits, with no AI attribution or Co-Authored-By lines.
  > - Never force-push or rebase. Resolve conflicts by merging origin/main.
  > - Open the PR yourself with `Closes #279`.
  > - If CI fails, fix it.
  > - Stop and ask only for a real product decision, for example a licence trade-off that drops a platform. The parent orchestrator session merges PRs once "CI result" passes.

- L2 (2026-12-06) Research and decision: see the evaluation. DXC built from the package's own commit (`b106a961d`)
  with the fixed version file writes SPIR-V byte-identical to the NuGet package on 23/23 stages and DXIL that differs
  only in the compiler string and hash; the D3D12 conformance suite and the GPU tests passed with it (116). Official
  binaries have no macOS build and name themselves differently per host, so they cannot give one set of bytes. This
  replaces NATIVES-1's "DXC: keep the official package (owner, 2026-12-05)", reported to the parent session. HLSL stays.
- L3 (2026-12-06) The driver built `dxc win-x64` from the manifest (source and three modules hash-checked), the gates
  pass, and the tool compiled the repository's shaders with it to the same bytes as the hand build. The Linux
  container build was not finished locally (Docker Desktop stopped responding); CI builds Linux and macOS, and the
  shaders tests compare their output with the committed files there.
- L4 (2026-12-06) First CI run of #281 (head e915459):
  - DXC win-x64 failed in DXC's check of its generated sources against the runner's clang-format; fixed with
    `HLSL_DISABLE_SOURCE_GENERATION`.
  - DXC linux-x64 failed touching `utils/GetCommitInfo.py` in the read-only source mount; fixed with
    `HLSL_SUPPORT_QUERY_GIT_COMMIT_INFO=OFF`. The DXIL's compiler string comes from the fixed version alone.
  - SPIRV-Cross linux-x64 and osx-x64 failed the exports gate: they export C++ standard library template
    instantiations (`_Z*`), which are now listed in `privateExports`.
  - The `shader-tools` matrix used the default fail-fast, so one failure cancelled the macOS DXC jobs; it now runs
    with `fail-fast: false`.
- Next: CI on the pull request (Linux and macOS `--check`), a manual platforms.yml run for the Metal step, the
  conclusion posted on #279. Follow-ups: win-arm64 and linux-arm64 recipes.
- L5 (2026-12-06), CI round 3: DXC osx-arm64 failed in the manual platforms run. The macOS runner's Apple clang
  refuses `llvm/ADT/StringRef.h`'s specialization of `std::is_nothrow_constructible` (`-Winvalid-specialization`,
  an error by default). Both macOS recipes now pass `-Wno-invalid-specialization` through
  `CMAKE_CXX_FLAGS_RELEASE`, because the driver owns `CMAKE_CXX_FLAGS` (its prefix maps). DXC win-x64 and linux-x64
  build in CI.
- L6 (2026-12-06), CI round 4: the pull request's macOS runners have an older Apple clang that does not know
  `-Wno-invalid-specialization`, and SPIRV-Tools builds with `-Werror`, so the unknown option failed the build. The
  macOS recipes now add `-Wno-unknown-warning-option` and set `SPIRV_WERROR=OFF`.
- L7 (2026-12-06): merged origin/main, which brought shader graphs (ADR 0088). Kept main's `Compile` (graphs,
  targets) without its Windows-only host check; the graph build target (`MicroEngineCompileShaderGraphs`) runs the
  tool on every system (exit code 3 still gives ME0020); the graph tests lost their `[OSCondition(Windows)]`; the
  three example graph shaders were recompiled with the source-built DXC; the shader-graph guide and ADR 0088 say
  where compiling runs. Cli.Tests 205/205.
- L8 (2026-12-07): DXC osx-x64 ran two hours on macos-15 and its runner stopped answering ("lost communication").
  The apple toolchain built with `cmake --build --parallel` and no count, which gives Make unlimited jobs; LLVM then
  starves the runner (Ninja on Linux and MSBuild on Windows already cap the jobs). The driver now passes the
  processor count. This changes the driver's hash, so every library's runtimes are made again once.

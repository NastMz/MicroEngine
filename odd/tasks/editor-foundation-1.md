# EDITOR-FOUNDATION-1: declarative models, editor readiness and the 2D/3D boundary

Objective: the audit the issue asks for, its decision, and the foundations the evidence justifies, without an editor and
without 3D rendering. Branch `feat/editor-foundation-1`, one pull request in slices; issue NastMz/MicroEngine#191.
Evaluation: [`docs/evaluations/editor-foundation-1.md`](../../docs/evaluations/editor-foundation-1.md); decision:
[ADR 0085](../../docs/decisions/0085-definitions-as-data-code-first.md). Test runner:
`dotnet test MicroEngine.slnx -c Release` (focused: the projects named per task).

## Specs

Quoted fragments are the issue's text, verbatim (L1).

- S1 "Repo-wide inventory and **readiness matrix**: ready / adapter or metadata needed / contract extension /
  fundamental remodel, with source-level evidence and developer impact."
- S2 "A 2D/3D boundary matrix categorizes each relevant subsystem as shared, dimension-specific, or accidentally
  coupled, with source-level evidence."
- S3 "Architectural options and a clear decision on the **declarative models + code-first Fluent** approach, including
  what deliberately remains imperative C#." and "Explicit rules for serializability, stable identity, schema evolution,
  type/behavior registry or source generation, interoperability, editor inspection, and runtime/editor separation".
- S4 "Editorless end-to-end slice proving inspection, serialize/roundtrip, edit, validation and reconstruction,
  retaining a custom C# behavior." The slice: "multiple entities (including a C#-implemented custom enemy behavior),
  editable properties, resource references, a visual/animation/FSM configuration, and at least one configuration from a
  different subsystem", "Exercise at least one user-defined extension type", "the same definition could be authored
  from code and loaded from a persisted asset", without "an editor executable, raw code parsing, dynamic reflection
  unavailable on NativeAOT".
- S5 "an **architecture-level 3D integration spike (not a 3D renderer)** that demonstrates or disproves through public
  contracts whether a hypothetical 3D module can register a scene system, own a 3D transform and mesh/material
  reference, participate in the engine lifecycle/asset ownership and expose serializable editor-inspectable
  configuration **without depending on a sprite/2D-world implementation**."
- S6 "Propose prioritized remediation issues for blockers with clear ownership and backward-compatibility impact".
- S7 "Document source-of-truth handling when both code and editor-authored definitions exist."
- S8 "Preserve easy code-first paths, module replaceability, supported platforms and NativeAOT/trimming requirements;
  tests and ADR/manual updates for any actual implementation." "no forced 3D types or speculative abstraction hierarchy
  in normal 2D games."
- S9 "No visual editor, no visual scripting system, no universal programming-language transpiler, no forced rewrite of
  all public APIs as Fluent."

Assumption (mine): remediation issues are proposed in the evaluation's priority table, not opened on GitHub, until
the owner decides which to open.

## Tasks

Route: inline, in this worktree (one understood change per task; no writer trigger). Status: `[ ]` pending, `[x]` done
with its evidence.

| ID | Task | Specs | Status |
| --- | --- | --- | --- |
| T1 | Evaluation (readiness and boundary matrices, options, rules, remediation) and ADR 0085 | S1, S2, S3, S6, S7, S9 | [x] this commit |
| T2 | `IWorld.AttachmentsOf`: an entity's attachments without their types | S1 (adapter), S8 | [ ] |
| T3 | `MicroEngine.Definitions`: model, registry with fields, references, format with versions and migrations, validation, instantiation, numerics converters | S3, S4, S8 | [ ] |
| T4 | 3D spike in a project without the 2D layer | S5 | [ ] |
| T5 | Vertical slice through `Game` and `Scene`; tour example, guide page, release notes, architecture | S4, S8 | [ ] |

## Log

- L1 (2026-12-05) The request, from the session that started this one: "Issue #191 (NastMz/MicroEngine)
  EDITOR-FOUNDATION-1: audit declarative APIs, editor readiness and future 3D extensibility, and prepare the public
  architecture for a future visual editor without building the editor." Deliverable: "an evaluation
  `docs/evaluations/editor-foundation-1.md` ..., an ADR (next free number on origin/main; 0082-0084 are taken), and
  then the generic changes the evidence justifies, each with tests and a sample/docs update, in reviewable slices".
- L2 (2026-12-05) Mapping by two read-only explorers (scene/world/3D coupling; declarative surfaces per subsystem);
  their path:line evidence is in the evaluation's matrices. ADR 0085 claimed in the shared session notes.

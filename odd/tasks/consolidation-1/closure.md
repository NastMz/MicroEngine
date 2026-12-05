# CONSOLIDATION-1: the done-when review

Task T15 of [`consolidation-1.md`](../consolidation-1.md), spec S10. Written on 2026-12-05 against `main` at
`58c7e8ce`. It goes through the ten clauses of section 11 of [the mission](mission.md) one by one: what the evidence
is (task, pull request, decision record, task record) and, for each, what was delimited rather than done. It ends with
the specs that have no task of their own, the audit's decisions that no task took, the defects that outlive the
closure and the three demos that follow.

"Tn" is a task of the record's table, "Ln" an entry of its log. Nothing in this file was measured or run again for
it: it reads the records, the decision records, the source and the issues. Where a statement was checked in the
source for this review, the line says so.

The mission says what is not enough: closed issues, a repository that compiles, tests that pass, better benchmarks,
updated documentation, demos that still work. This review therefore does not count them. It asks, for each clause,
what a developer outside the repository would find.

## 1. The questioned decisions were re-evaluated

Section 4 of [the audit](../../../docs/evaluations/consolidation-1.md) lists eleven. Each has a decision record that
says what it changes in the earlier one, and since this closure the earlier record says so in its own status and in
the [index](../../../docs/decisions/README.md).

| Questioned decision | Re-evaluated in | Outcome |
| --- | --- | --- |
| ADR 0059, no first-party ECS | T9, PR #193, `docs/evaluations/entity-1b.md` | Superseded by ADR 0065: an optional package over Arch. The modelling comparison went both ways (L12) and is recorded as such |
| KTX side path (PR #172) | T3 and T8 | Rejected by the owner before the mission; its cause (two texture families) removed by ADR 0064. Compressed textures themselves: delimited (clause 2) |
| ADR 0055, state machines are game rules | T4, PR #186 | Amended by ADR 0061: a machine in the core. Stateless documented for event workflows, no adapter |
| INPUT-1, the mouse is not bindable | T5, PR #187 | Amended by ADR 0062 (amends 0020) |
| AUDIO-1, no effects, listener, ducking, crossfade | T7, PRs #199 and #209 | ADRs 0067 (amends 0033) and 0072 |
| NAV-1 / ADR 0056, behaviour stays in games | T11, PR #201 | Amended by ADR 0069 |
| ADR 0031, no joint API | T10, PRs #198 and #208 | Amended by ADR 0068, extended by 0075 and 0078 |
| ADR 0057, no post-processing | T13, PR #204 | Amended by ADRs 0064 and 0071 |
| ADR 0025, no content step | T8, PR #197 | Amended by ADR 0066: data and optional tools, still no content build |
| SAVE-1, migrations left to the game | T6, PR #194 | ADR 0063 (amends 0054), amended by 0073 |
| Localization, never evaluated | T12, PR #202 | ADR 0070 |

"Other historical decisions" (S4): the audit re-read and kept six, each named in its section 4 (no skeletal runtime,
UI as primitives, Box2D optional with tiles as default, Tiled through DotTiled, no shaders in browsers, the spatial
index beside the world). Of those, "UI as primitives" (ADR 0050) was amended twice afterwards, by 0077 and 0080, when
the demos showed that behaviour without a look had been removed together with the looks.

Delimited: a decision the audit re-read and kept was not evaluated again with the method of S5; it was kept on a
reading. "No shaders in browsers" in particular rests on SDL_GPU having no web backend and is the subject of an open
issue, #192.

## 2. Real and relevant deficiencies were corrected or delimited with a reason

Corrected: the five structural causes of the audit's section 2, each by the tasks that name it. A module can live
(T2, ADR 0060); one graphics type family (T3, ADR 0064); the content seam goes past loading (T8, ADR 0066); the
closed representations of input, audio and physics were opened (T5, T7, T10); the games use the engine's contracts
(T14, clause 7). What the demos then still wrote by hand was listed in issue #218 and closed in two rounds (T17,
ADRs 0074 to 0077; T18, ADRs 0078 to 0080), and a scripted run no longer touches the player's saves (T16, ADR 0073).

Delimited, with the reason on record. The reason is quoted so that it can be held against S2:

| Left out | Reason on record | Where |
| --- | --- | --- |
| Reload of assets while the game runs | It needs a change in how sprites refer to their atlas, the most used type of the 2D API; the design is written | `docs/evaluations/content-2.md`, "Reload: the design that was not built" |
| Per-platform variants of a file | Which variants exist is a packaging decision; no asset in the repository has two forms to prove it on | `docs/evaluations/content-2.md`, decisions table |
| Multi-page atlases | `SpriteAtlas` would hold several textures, a change to a type every game uses; `content check` reports the 4096 limit | same |
| Baked glyph atlases, BMFont files | A font kind, not a content matter; deferred to text work | same |
| Compressed textures | A format per platform family and a fallback; mip levels were delivered instead (T13) | `content-2.md`; ADR 0071, "Not added" |
| Stencil, several colour targets, multisampling, the shader tool on Linux and macOS | Each with its reason in the evaluation | ADR 0071; `docs/evaluations/graphics-3.md` |
| Gestures (tap, long press, swipe, pinch) | The thresholds and the arbitration are the capability and are tuned on a touch screen in a hand; none was available | `docs/evaluations/input-2.md`, section J |
| Slopes on the tile backend, a box character on slope tiles, rotated or polygon query shapes | T10's row; the first needs a step-up rule | `odd/tasks/phys-2.md` |
| A CJK font in the localization sample, a shaped-font asset kind | A third-party file is the owner's decision | T12's row; `odd/tasks/loc-1.md` |
| Navigation meshes, formations, generated links between platforms | Stated as limits | `docs/guide/navigation.md`, "Costs and limits" |
| Slider, toggle and value-selector widgets; a dialogue box that holds pages; an achievements screen (the scene around the list); focus that follows the pointer; a message the next one replaces | Found by the third pass and the samples pass (L39); stated as limits at this closure, not evaluated | `docs/manual/ui.md`, "Limitations"; `docs/reference/limitations.md` |
| A box that starts inside a solid is not pushed out by the controller; a state's time only counts up; one-way moving platforms with reach; which tile a head hit; a solid that depends on where the character ends; what a `SpriteEffects` plays; a call order for same-update timers | Same origin (L39); the last was declined with a reason in L35 | The pages of each; `docs/reference/limitations.md` |

The last two rows are the weakest part of this clause. They are deficiencies a developer outside the repository
meets (four demos and the samples met them), they were found too late for an evaluation, and what this closure did
is write them down as limits. Several of them were met by one game being moved bit for bit and would not stop a new
game (`duration - time` for a countdown, `Clear` then `Show` for a replaced message); three would: the widgets a
settings screen needs, the pages of a dialogue and the screen around the achievements list are the same code in
every game that has them. They are follow-on work, listed under "Open follow-on" below.

On S2: two reasons in the table lean on what the repository has rather than on what a developer needs ("no asset in
the repository has two forms", "nothing measured here shows a game reaching the limit" for atlas pages). They are
recorded as given, and both items are open follow-on rather than closed questions.

One row of the samples record was wrong and is corrected at this closure: "the text of every control bound to an
action" exists (`ActionPrompts.TextAll(action, separator, device)`, read in the source for this review).

## 3. Contracts and subsystems form a coherent architecture

- One way for a part to live with a scene: `SceneSystem` (ADR 0060). What the consolidation added uses it instead of
  a path of its own: the ECS store (`EcsStore`, read in the source for this review), `ScenePhysics`, `NavAgents`,
  `Scene.Sounds`, `Scene.Effects`, `SceneTimers`.
- One texture type and one draw path: a render target is a `Texture`, a material and a state go through `IRenderer`
  (ADR 0064); post-processing and draw order are built from that API, not beside it (ADR 0071).
- One control representation for binding, listening and the saved format (ADR 0062).
- One rule for how seconds become updates on timers and machines, with the other rules named and convertible
  (`StepCount`, ADRs 0074 and 0079).
- One physics contract, version 2, with capabilities that refuse by name what a backend lacks (ADR 0068); five
  places where the two backends disagreed on a query now follow one written rule (L24).
- Graphics resources, sounds and string tables are assets with scope ownership, like textures (ADRs 0064, 0066,
  0070, 0072).

Delimited:

- `Wait.Seconds` and tween lengths count in single precision and can last one update more than a timer or a state
  of the same length. Unifying them would move 35 waits and 2 tweens of the demos; it was kept as two named rules
  (L29, L35). It is an inconsistency a developer can meet, stated in the limitations page. After this review the
  owner chose one rule and the recordings were made again: `odd/tasks/exact-flow.md`, ADR 0081.
- The scene's built-in coroutines, tweens, world and widgets stay fixed members and are not scene systems
  (ADR 0060, L5).
- No blanket interface over the façade services (L4): the seams are below the façades.
- The voice and bus API of audio works on the engine's mixer; a platform replaces the sink or the device under it.

## 4. Common capabilities are available without repeated integration

What a game no longer writes, with the record that shows the code that went away:

| Was written in every game | Now | Shown by |
| --- | --- | --- |
| Creating, stepping, hashing and destroying a store or a world in four places | A scene system | `samples/EcsSwarm` 272 to 246 lines, captures identical (L12) |
| Ten steps and about 45 lines for a shader | A material asset | `samples/Examples/Examples/WaterExample.cs`, L9 |
| Gravity, grounded and jump logic over `TileMotion` (five copies) | `CharacterController2D` | Meadow Run and Neon Rift's movers, 0 steps apart from the old code (L34, L37) |
| `new SaveStore(id, dir)` and hand-written versions | `Game.Saves`, `SaveSchema<T>` | The four demos' first pass (L26) |
| Eight hand-rolled state machines | `StateMachine` | L32, L37; kept where a machine would only move a nine-line `switch` |
| Hand-typed sheet tables and frame rates | `.sheet` files, `microengine content` | Three demos (L26) |
| Menus, typewriter, list cursor, unlock banner and achievements list in `games/Shared` | `MenuCursor`, `TextReveal`, `AchievementBanner`, `AchievementList`, `Game.Overlay` | `games/Shared` deleted, PR #238 |
| Number caches so a HUD makes no garbage, a one-shot clip player | Interpolated text on fonts, `SpriteEffects` | ADR 0076; L32 |

Delimited: the three repeated pieces named under clause 2 (settings widgets, dialogue pages, the achievements
screen). The records of each demo list what each game kept and why, with numbers
(`odd/tasks/demo-modern-1/*.md`, "Kept" rows): most of it is the game's own rules or a hand-written form that the
engine's piece would only move.

## 5. Substitution works where modularity requires it

The audit (2.6) asked for one table of what is replaceable and where. It is
[`docs/manual/extending.md`](../../../docs/manual/extending.md), "Extension points", completed at this closure with
the physics backend, content sources, asset loaders, skins and a search space.

| Seam | Replaced by | Evidence that it works |
| --- | --- | --- |
| Physics backend | `Game.PhysicsBackend` | `samples/PhysicsSubstitution`; default behaviour bit-identical over 20,000 steps on both backends (L24); a character controller on either |
| Audio effect, audio format | `AudioEffect`, `AudioDecoders.Add` | Examples quoted in the extending page; MP3 is itself a registered decoder (L23) |
| Save medium | `ISaveStorage`, `host.Storage`, `--saves` | `MemorySaveStorage` for runs nobody plays (T16) |
| Content source, asset loader | `host.Content`, `Assets.Loaders.Add` | The Aseprite and Tiled packages are loaders registered from outside the core |
| The ECS store | Arch's own types are public | ADR 0065 |
| A look for a widget | `ControlSkin`, the achievements skins | The four demos needed no skin: the default drawing with the game's theme gave the same pixels (L37) |
| Platform, device, input source | Profiles and `PlatformRequest` | Unchanged by the mission; conserved (audit 2.6) |

Delimited: façade services are concrete, sealed types (`AssetCache`, `AudioMixer`, `InputMap`): `Services.Replace`
swaps an instance, not an implementation (decided in L4). A renderer or a graphics device of the game's own is not
an extension point (extending page, "What is not an extension point"). No substitution was exercised on Android,
iOS or macOS by this mission.

## 6. The developer experience is understandable and consistent

Evidence: every capability has a manual or guide page whose code is quoted from a sample that compiles against the
SDK and runs in the tests (the site build refuses a block that differs from its region); the capabilities are listed
on the status page and the roadmap since this closure; the limits are on one page with a link to each subsystem's
own. Each unit that changed public behaviour has an entry in the migration notes.

Delimited, and this is the clause with the least evidence. Nobody outside the repository has built a game on the
consolidated SDK: the experience was judged by four demos moved under the rule that no picture changes (which shows
that the engine can reproduce what existed, a stricter and narrower test than building something new) and by the
samples. DEMO-5, DEMO-6 and DEMO-7 are that test. The SDK that holds the consolidation is not published: the
release is the owner's decision (S9). The public site was not built for this closure (the site's packages are not
installed in the worktree it was written in); the quoted-code check and the anchor check were run.

## 7. Examples and reference games use the SDK correctly

- Demos: three passes (T14; PRs #212 to #217, #226 to #229, #234 to #237), one record per game in
  `odd/tasks/demo-modern-1/` with a row for everything replaced or kept. After each pass every script of each game
  was compared file by file with the code before it: 212, 89, 94 and 143 files identical in the third pass, with the
  start variables the scripts need (L33, L37).
- `games/Shared` is deleted (PR #238).
- Samples: PR #239, `odd/tasks/demo-modern-1/samples.md`: six replacements in 19 files; the hand-written technique
  kept where a sample teaches it.

Delimited:

- The comparison of the first pass and of the units of T17 was run without the start variables 24 scripts need
  (L33). It was repeated for the second and third passes, not for those; their guarantee is the CI comparison
  against references.
- Kept on purpose in the demos, with measures in each record: Neon Rift's troopers on `TileMotion`, Courtyard Key's
  nine-line mover and its draw order sorted with `List.Sort` (the owner's call), countdowns read as amounts, menus
  drawn on the canvas, Trail Duel's text box.
- `samples/PhysicsPlayground` could not be captured on the machine of the samples pass (no Box2D native library);
  its particles were left as they were.
- Trail Duel asks for the older position rule of pixel snapping in one line, so that its CI references stand (L35).
  After this review it moved to the corner rule and was recorded again (`odd/tasks/exact-flow.md`).

## 8. No known regression is left untreated or undocumented

Treated during the mission, each with a test seen failing first: what the independent verifiers found in T6, T7,
T10, T11, T12, T13, T16, T17 and T18 (L10, L13, L16, L18, L22, L23, L24, L28, L34), the Box2D world table (L15) and
the unattended key label and number format (L27).

Known and open, with an issue:

| Defect | Issue |
| --- | --- |
| `No available video device` fails one desktop test on Linux now and then (four times: L14, L17, L30) | #196 |
| Firefox, `MeadowRun menus.script by keyboard` ends on the title scene now and then (L8, L25, L40) | #210 |

Defects that had no issue when this review was written. Each is real and was seen; the integrator opened an issue
for each at the closure (the number is in its row), except the last, which waits for the owner.

| Defect | Seen | What is known |
| --- | --- | --- |
| `08-saving.png` of the Examples tour differs between two runs | L9 (every run, before RENDER-1 too), L30 (once for a writer, not at integration) | Cause not looked at (#242) |
| A full run of the native suite ended with the test host aborted and no test named | L19, once; six runs after it were clean | Unexplained (#243) |
| `AssetCacheTests.Loads_during_play_are_counted_and_slow_ones_reported_once` failed once in a whole-solution run | L36 | Timed on the wall clock in an assembly that runs in parallel; the same family as the two tests moved to run alone in PR #223 (L30) (#244) |
| A key label read from the keyboard layout came back as `?` once in each of three demos | L27 | Worked around: an unattended run takes no label from the layout. Why the read fails is not established, and a played game still reads it (#245) |
| Five `TrailDuel/master-battle` frames differ on the maintainer's machine from the reference recorded on the WARP rasterizer | L31 | Not acted on (#246) |
| Files written by tests under the owner's data folder during RUN-1 are still there | L22, L31 | The owner was asked and has not said to delete them; nothing was deleted |

Three more, found late (L36, L39), were taken by the engine unit of this closure:

| Item | Outcome |
| --- | --- |
| `SpriteAtlas.Clip` called from two threads | Fixed: clips and frames are kept safely from several threads, a hit allocates nothing; a test from 8 threads failed 3 runs of 3 before and passes after; verified independently |
| Repeating summed timers with an interval shorter than the update step | Not a defect: the timer follows the documented rule (`at += interval`, called while `at <= time`) at 50, 60, 120 and 144 updates a second, 36 of 36 cases; a hand scheduler that looks once an update falls behind below the step, which is what the earlier probe compared against. The manual names the rule and tests pin it |
| Additive shapes on the software renderer | Not the engine's code: SDL's software rasterizer (the native shipped, 3.5.0) writes triangles without blending in the premultiplied alpha and additive modes, so circles, ellipses, triangles, slanted lines and rotated sprites come out unblended on `sdl-software`; rectangles, unrotated sprites and multiply are right. Stated as a limit; a later SDL native has the missing cases (#247) |

Also on record and not defects of the engine: a macOS runner abandoned twice at 15 minutes (L36), the Docker daemon
of the maintainer's machine (L40), the incident of a worktree removed under a running writer (L40).

Not verified by anyone during the mission, stated where it applies: sound on a device (T7); a real mouse on a
visible window, a browser's pointer lock (L8); GRAPHICS-3 in browsers, on Linux desktop, macOS and phones (L19);
the system language outside Windows (L19); a touch screen (gestures).

## 9. The decision records reflect what is implemented

Twenty-one records, 0060 to 0080, one or more per unit. Each was written by the unit that implemented it and, for
the units with an independent verification, corrected after it (for example ADR 0074 records that its first
tolerance grew with the time and why the final one never does).

Corrected at this closure, found by an independent read of the records against each other:

- The index row of ADR 0074 and a heading of the migration notes said the tolerance grows with the time. The record
  and `src/MicroEngine.Kernel/Time/Timers.cs` say it does not.
- Eighteen amended or extended records did not say so in their own status (0006, 0019, 0020, 0025, 0031, 0038,
  0050, 0055, 0060, 0061, 0063, 0066, 0068, 0071, 0074, 0075, 0076, 0077). Each now names the record that amends or
  extends it.
- Ten index rows stated a reopened decision as if it stood (0006, 0020, 0025, 0031, 0033, 0050, 0054, 0055, 0056,
  0057), and three rows had no status.

Delimited: the records were checked against each other and, for the points above, against the source. They were not
all read again line by line against the code. The 13 broken anchors that the anchor script reports under
`docs/evaluations`, `docs/decisions` and `docs/releasing.md` predate the mission and were not examined (L21).

## 10. The 2D core is a base for the roadmap

- What the next games need exists as capabilities and not as plans: see "The three demos" below.
- The two foundations other work lands on are in place and already carried later work without being reopened: scene
  systems carried ECS, physics per scene, agents, sounds, effects and timers; the drawing API carried
  post-processing, draw order and mip levels.
- The open issues beyond this mission would build on it: #190 (a shader graph) on materials as assets with parameters
  by name, #191 (editor readiness) on content as data, #192 (a web backend with shaders) on the one drawing API. That
  is a reading of their titles, not an evaluation of them.

Delimited: nothing here was proved by building the next thing. Phones are experiments, not supported platforms, and
no unit of this mission ran on one. Performance was a constraint checked on doubts, not a goal: the limits of
`odd/tasks/perf-3.md` were not measured again after the consolidation.

## Specs without a task

| Spec | Where its evidence is |
| --- | --- |
| S1, capabilities ready to use with defaults, replaceable | Clause 4 (ready to use) and clause 5 (replaceable). Defaults: tiles as the physics backend, the default drawing of widgets and achievements, `Game.Saves` on the composition's medium, a mix without effects that renders the same bits (ADR 0067) |
| S2, the seven insufficient reasons | The audit's section 1 names them and its section 4 lists where earlier evaluations closed with them; clause 1 is what became of each. The reasons this mission itself gave for leaving something out are in the table of clause 2, with the two that lean on the repository named there |
| S5, the method per capability | One evaluation per unit under `docs/evaluations/`: `fsm-1`, `input-2`, `save-2`, `render-1`, `content-2`, `entity-1b`, `audio-2`, `phys-2`, `nav-2`, `loc-1`, `graphics-3`, `run-1`, `gaps-*` (four) and `gaps2-*` (three). Nine of the nineteen follow the lettered sections A to I; the others are organized by capability. Benchmarks answered concrete doubts: `benchmarks/FsmCompare` (L6), `benchmarks/EcsModel` (L12), `benchmarks/NavCrowd` |
| S6, the four levels | The audit's section 3 gives a level per area. As done: extend for the kernel, content, state machines, ECS, physics, navigation, persistence and rendering capabilities; remodel for graphics resources, input bindings and the mixer's render graph; new for localization; conserve for UI, cameras, particles, tweens, Tiled and diagnostics. Nothing was rebuilt. The UI, first conserved, was extended after the demos (T17, T18) |
| S9, stop conditions and what could not be verified | No SDK release was made; no dependency with a cost was taken (Arch is Apache-2.0, AsepriteDotNet and NLayer are MIT, each named in its record). Left to the owner: a CJK font file (T12), Courtyard Key's draw order, the files under the data folder (L22, L31). What was not verified is listed per unit in the log (L8, L16, L19, L23) and under clause 8 |

## Audit decisions that no task took

| Audit decision | State |
| --- | --- |
| The built-in sprite vertex shader | Done, inside T3: a material is a fragment shader and the vertex stage is the engine's (`Material2D.SpriteVertexShader`, ADR 0064; read in the source for this review). It had no line of its own in the table |
| Reload during development | Delimited with a design (clause 2). Open follow-on |
| Platform variants | Delimited (clause 2); the reason is one of the two that lean on the repository. Open follow-on |
| Gestures | Delimited for lack of a touch screen (S9). Open follow-on, with a starting design (a recogniser fed from the input events, thresholds in millimetres); DEMO-7 is where it is needed |
| Uniforms by name, draw depth | Done in T3 and T13 (`.shader` version 2; `SortedRenderer`) |
| Slot listing and settings | Done in T6. Settings are a slot, not a store of their own (ADR 0063, decision 11) |
| Flow fields and time-sliced search | Done in T11 (`DistanceField`, `SearchBudget`) |

## Open follow-on

None of these has an issue at the time of writing. In the order a developer would feel them:

1. Slider, toggle and value-selector widgets; a dialogue box that holds pages; an achievements screen.
2. Gestures, with a device at hand.
3. Reload of assets while developing.
4. A character pushed out of a solid it starts in; one-way moving platforms with reach; which tile was hit.
5. Platform variants of a file; multi-page atlases; compressed textures.
6. One rule for `Wait.Seconds` and tween lengths, when the demos' references can be recorded again. Done after
   this review (`odd/tasks/exact-flow.md`, ADR 0081).
7. Antialiased shapes on HD canvases; the shader tool on Linux and macOS.

## The three demos

DEMO-5, DEMO-6 and DEMO-7 (#114, #115, #116) are follow-on work and are not started. The mission asked for the base
to be prepared (section 10, point 5), not for the games. What the repository has for each:

| Demo | Needs | Has | Does not have |
| --- | --- | --- | --- |
| DEMO-5 (#114), a substantial HD action-platformer | Movement and combat, HD art, camera, effects, saves, a production workflow, the entity-model question | `CharacterController2D` with a tunable feel on either backend; state machines; HD canvases, post-processing, draw order, mip levels; sheets and Aseprite files as data, `microengine content`; versioned saves; one-shot effects, points and boxes on frames for hit boxes; the optional ECS package and its modelling comparison (the question #114 was to settle has an answer to test) | Reload while developing; compressed textures for large art; antialiased shapes; slopes on the tile backend |
| DEMO-6 (#115), a local multiplayer arena under load | Several players and pads, many objects, sustained measurement | Input as device events with players and layers (not changed by the mission); the ECS package for many alike objects; `SpatialIndex2D`; agents that avoid each other; audio buses and a limiter; `benchmarks/StressBench` and its baseline (`odd/tasks/perf-3.md`) | A measurement of the consolidated engine against that baseline; rumble on raylib |
| DEMO-7 (#116), a touch-first puzzle | Tap, drag, gestures, portrait layout, safe areas, pause and resume | Pointer edges and motion, the pointer in actions; widgets with pointer events, on the canvas or in the UI view, and above every scene; localization; versioned saves | Gesture recognition; settings widgets; a phone as a supported platform (phones are experiments) |

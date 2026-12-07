# TEST-AUDIT-1: what the test suite checks, and what it costs

Date: 2026-12-06. Base: `main` at `ad8e79f`. Removal pull requests: `fix/test-audit-engine` and
`fix/test-audit-games`.

The question: which tests earn their keep (they pin public behaviour, a persisted format or a past regression), and
which repeat another test, check nothing worth checking, or only cost time. The bar is the project's rule: test public
behaviour. A test is removed only with evidence (the covering test, named) and kept whenever that evidence is not
clear.

**Measured** means read from a run described in section 1. **Read** means judged from the test's source, not run.

## 1. How it was measured

- .NET: `dotnet build MicroEngine.slnx -c Release`, then
  `dotnet test MicroEngine.slnx -c Release --no-build --filter "TestCategory!=Native" --logger trx`, the filter CI's
  Windows and Linux jobs use (`.github/scripts/dotnet-test.sh`). One run before the removals (`main` at `ad8e79f`) and
  one after (both removal branches merged locally). Per-test durations come from the TRX files.
- Machine: Windows 11 Pro 10.0.26300, x64, .NET 10. Other sessions were working on the machine, so absolute times are
  noisy; `dotnet test` runs the test projects in parallel, so a test's own duration includes contention with the
  others. Compare times within this document, not with CI.
- The Box2D natives were not built in this worktree, so 323 of the 338 Box2D tests reported "skipped" here
  (`Box2DTesting.RequireNatives`); they run in CI. Native and Gpu tests (`TestCategory`) are outside the filter and
  were read, not run.
- Node: `node --test .github/scripts/*.test.mjs packaging/*.test.mjs sdk/tests/version.test.mjs` (the `ci.yml` line).
  The site's `site/tests/*.test.mjs` run through `npm test` in `site/package.json` and were read, not run (the site's
  dependencies were not installed).

## 2. Totals and time by area (measured, before)

| Test project | Tests run | Summed test time (s) | Wall time of the project (s) |
| --- | ---: | ---: | ---: |
| MicroEngine.Tests | 1,769 | 201.5 | 29 |
| CourtyardKey.Tests | 80 | 179.2 | 27 |
| MeadowRun.Tests | 74 | 134.1 | 24 |
| Samples.Tests | 139 | 87.6 | 52 |
| MicroEngine.Cli.Tests | 205 | 85.9 | 86 |
| MicroEngine.Natives.Tests | 53 | 76.5 | 76 |
| MicroEngine.Navigation.Tests | 88 | 61.7 | 61 |
| NeonRift.Tests | 86 | 45.9 | 7 |
| TrailDuel.Tests | 143 | 26.1 | 26 |
| MicroEngine.Graphics.Tests | 130 | 8.0 | 1 |
| Benchmarks.Tests | 84 | 7.7 | 7 |
| MicroEngine.Physics.Box2D.Tests | 338 (323 skipped here) | 4.6 | 5 |
| MicroEngine.Desktop.Tests (non-native) | 79 | 2.5 | 2 |
| Graphics3D, Ecs, Tiled, Aseprite, Definitions, Shaders | 148 | 2.6 | under 1 each |
| **.NET total** | **3,414** | **924.6** | **109 (whole solution)** |
| Node (`ci.yml`) | 104 | 8.7 | 18 |

Source size: 70,000 lines of C# under `tests/` (38,000 of them in `MicroEngine.Tests`), 2,400 lines of node tests.
`tests/Shared` holds the conformance suites every backend runs: 163 physics methods (compiled into `MicroEngine.Tests`
and twice into the Box2D tests, metre and pixel worlds) and 40 graphics-device methods.

**Where the time goes.** 80 tests of 2 s or more take 671 s of the 925 s summed (73%). The wall time of the solution
is set by its slowest projects (CLI 86 s, Natives 76 s, Navigation 61 s, Samples 52 s), and in each of those one or two
tests are most of it. Removing quick tests barely moves the total: the time is in a short list of long tests, all of
which check something real (section 4).

Node: four tests take 7.3 of the 8.7 s (`changes.test.mjs` keys, `public-audit.test.mjs` history, `evidence.test.mjs`
acceptance, the site keys test): each runs `git` over the real repository.

## 3. Classification

Every test file was read by area. Categories: **VALUABLE** (pins public behaviour or a real past regression),
**REDUNDANT** (same assertion as another test, or covered by a higher-level test that would fail too), **TRIVIAL**
(language or framework behaviour, a constant, an enum's member list, the absence of a removed type, a test with no
assertion), **SLOW-BUT-VALUABLE** (kept; a cheaper form is proposed).

| Area | Tests (methods) | Verdict |
| --- | ---: | --- |
| MicroEngine.Tests, root | 553 | VALUABLE except 5 removed (section 5) |
| MicroEngine.Tests, Audio, Achievements, Content, Platform | 187 | VALUABLE |
| MicroEngine.Tests, Kernel, Hosting, Text | 245 | VALUABLE except 2 removed; the day-long timer loops are SLOW-BUT-VALUABLE |
| MicroEngine.Tests, UI, Input, Localization, Graphics, Physics, Worlds | 458 | VALUABLE except 1 removed |
| Desktop, Graphics, Graphics3D, Natives, Raylib, Shaders, Shared/Graphics | 366 | VALUABLE except 1 removed |
| Navigation, Box2D, Ecs, Tiled, Definitions, Aseprite, Cli, Benchmarks, Shared/Physics | 455 | VALUABLE; Cli, Natives and Navigation hold the slowest tests |
| CourtyardKey, MeadowRun, NeonRift, TrailDuel | 303 | VALUABLE except 3 removed; replays of the same long runs are SLOW-BUT-VALUABLE |
| Samples.Tests | 134 | VALUABLE |
| Node tests (14 files) | 199 | VALUABLE |

The suite is lean. Almost every test is named for an observable outcome and asserts it; many pin a save format, an
error message, a recorded run, an allocation limit or a defect named in a record. Fifteen tests met the bar for
removal. A larger number were proposed by the read and kept, with the reason, in section 6: the bar is evidence, and a
test that adds one assertion of its own stays.

**What a test has to protect.** A test earns its place by what it checks in the engine, never by who cites it. A
decision record or a task record that names a test describes that test; it is not a reason to keep it, and when the
test goes the record is corrected. Two kinds of "architecture" test look alike and are not:

- **A removed name stays absent** (a type, a property, a project, a constructor shape that is gone). It fails only if
  the same name comes back; a regression under another name passes. It protects the text of a past change, not
  behaviour: TRIVIAL.
- **Which assembly may depend on which** (the `ArchitectureTests` table and the `The_compiled_*_references_only...`
  tests). It protects a property that can break silently and that a developer feels: a game that uses the core does
  not carry an optional package (Ecs, Box2D, Tiled) or its library, which decides what a build contains and what
  trimming can remove. VALUABLE, for that consequence.

## 4. Slow but valuable: what each costs and a cheaper form

Durations are from the before run (section 1). None of these is removed: each is the only test of what it checks.

| Test | Time (s) | What it checks | Cheaper form (proposed, not done) |
| --- | ---: | --- | --- |
| `Cli.Tests/NoticesTests.cs:65` `The_runtime_pack_is_resolved_with_the_publish_properties_that_move_the_restore_output` | 51.8 | a real `dotnet restore` and MSBuild evaluation find the runtime pack | keep the JSON parsing test (`:44`); check the restore command line through a faked tool runner, and leave the real restore to a packaging job |
| `Natives.Tests/UpdateTests.cs:117` `ASimulatedReleaseIsPinnedWithItsHashesAndCommit` | 51.4 | the update driver pins a release's hashes and commit | profile it first: it spawns no process, so the time is the simulated archive; a smaller archive would do |
| `Navigation.Tests/CrowdTests.cs:172` `A_crowd_squeezed_through_one_cell_overlaps_by_a_small_part_of_its_radii` | 42.5 | 400 agents through one cell, up to 14,400 steps | about 100 agents and a tighter step cap; `CrowdTests.cs:58` (200 followers, 14.2 s) likewise |
| `Samples.Tests/AssetGalleryTests.cs:99` `EveryScriptedRunOfTheTourCapturesTheSameFrames` | 36.5 | two rasterized tours capture the same frames | share one `PlayTour()` result with the gallery's other tests (a class-level cache); `TheScriptedTourReportsNoHitch` (15.5 s) plays the same tour |
| `CourtyardKey.Tests/MoverDifferentialTests.cs:24` `TheTileWorldMovesEveryActorAsTileMotionDoes` | 26.9 | the tile world and `TileMotion` move every actor alike | fewer random moves with a fixed seed |
| `MeadowRun.Tests/CapturePropertyTests.cs:52` | 24.0 | the level start shows Pip where the state says | one rasterized frame instead of a capture series |
| `MicroEngine.Tests/Kernel/FlowTimeTests.cs:436` `Every_count_ends_with_a_number_or_a_refusal_on_any_float` | 19.6 | the step counter ends on every float | sample the float space (bit patterns at each exponent) instead of a long sweep |
| `MicroEngine.Tests/Kernel/TimeCorrectionTests.cs:24`, `:44`, `:107` | 7 to 10 each | counting drift over a day at five rates | assert `StepCount.Exact` arithmetically and step only the first and last updates |
| `AssetPreloadTests`, `AssetCacheTests` (3 tests) | 15 each | background loading off the game's thread | a completion signal instead of polling with `Sleep(1)` |
| Game determinism (`TwoRunsOfAScriptRecordTheSameState*`, 8 to 14 rows per game) | 3 to 12 each | two runs of each recorded script agree | run each script once and compare with a recorded trace, or share runs: NeonRift plays the same three autopilot stages in `PinnedBehaviourTests`, `AchievementTests` and `PlaythroughTests`; MeadowRun plays level 1 under the autopilot in three tests |
| `Cli.Tests` shader compiles (`CommittedGraphShaders_AreWhatTheirGraphsCompileTo`, `ShadersTests.cs:43`) | about 5 per row | committed shaders equal what their graphs compile to | compile one output format in the per-node loop; compare content hashes for the committed shaders |
| Node: `changes.test.mjs` keys, `public-audit.test.mjs` history, `evidence.test.mjs` | 1.8 to 2.2 each | content keys, history audit, evidence acceptance over the real repository | a small fixture repository created once per file |

## 5. Removed: each test with its covering test

| Test removed | Category | Why | Covered by |
| --- | --- | --- | --- |
| `MicroEngine.Tests/PresentationSettingsTests.cs` `Pixel_Art_Is_The_Default_Presentation` | REDUNDANT | its three assertions are made, with more cases, by two tests | `TextureFilteringTests.The_default_texture_filter_follows_the_canvas_scaling_unless_the_game_chooses_one` (both filters); `RenamedApiTests.A_games_presentation_is_pixel_art_unless_it_chooses_another` (`AreSame(PixelArt)`) |
| `MicroEngine.Tests/TextureFilteringTests.cs` `Touch_controls_keep_whole_factors_only_for_pixel_scaling` | REDUNDANT | one window, two presentations: `controls.Frame` equals `FrameLayout.Fit` | `PresentationSettingsTests.On_Screen_Controls_Without_Shown_Controls_Leave_The_Frame_Where_The_Old_Switch_Put_It` (13 windows, 3 safe areas, both presentations) with `PresentationSettingsTests` tying `FrameLayout.Fit` to the same rule |
| `MicroEngine.Tests/TimelineTests.cs` `A_step_track_holds_each_value_until_the_next_key` | REDUNDANT | the same `Track.Step` boundary cases with strings | `TrackTests.A_step_track_switches_exactly_at_the_keys_time` (one float step before each key, at the key, before the first key) |
| `MicroEngine.Tests/SceneTests.cs` `Tween_reaches_its_end_value_and_calls_done_once` | REDUNDANT | a `Tweener` test in the scene tests: end value, one `done`, count 0 | `TweenTests.A_tween_applies_its_starting_value_when_it_is_added_and_advances_from_the_next_update` (end value, count 0) and `TweenTests`' cancel/complete test (`done` once) |
| `MicroEngine.Tests/RenamedApiTests.cs` `CanvasScaling_and_GameSettings_Scaling_are_gone` | TRIVIAL | reflection that a removed type and two removed properties do not exist; no behaviour can regress | none needed |
| `MicroEngine.Tests/Kernel/ArchitectureTests.cs` `The_core_no_longer_carries_the_legacy_entities` | TRIVIAL | two removed type names are absent from the core | none needed; ADR 0030 no longer cites it |
| `MicroEngine.Tests/Kernel/ArchitectureTests.cs` `No_project_references_the_removed_entity_adapter` | TRIVIAL | a deleted project's folder, references and solution entry stay absent | an engine project that referenced a project outside the table fails `Every_engine_project_is_in_the_table_and_references_only_allowed_assemblies`; ADR 0030 no longer cites it |
| `MicroEngine.Desktop.Tests/PlatformConformanceBackends.cs` `A_call_written_for_the_old_positional_options_no_longer_compiles` | TRIVIAL | reflection that `DesktopOptions` has no positional constructor; its default values moved to the test beside it | `BackendOptionsTests.Desktop_options_wait_for_the_display_and_open_shown_with_sound_by_default` (the defaults) |
| Reflection lines only: `PlatformHostTests` (now `Platform_requests_wait_for_the_display_and_open_their_own_audio_by_default`), `BackendOptionsTests`, two `RenamedApiTests` | TRIVIAL | asserts that removed members and old type locations stay absent | the same tests keep their asserts of documented defaults and of where public types live |
| `MicroEngine.Tests/Physics/TilePhysicsTests.cs` `D6_a_rising_platform_lifts_a_resting_body_and_it_stays_on_ground_E2` | REDUNDANT | a kinematic solid rises under a resting body; flush on top, on the ground after its own fall | `Shared/Physics/CapabilityConformance.A_rising_solid_lifts_the_body_resting_on_it_without_embedding_it`, which the tile world runs: an embedded body or a lost ground contact fails it |
| `MicroEngine.Tests/Kernel/TimersTests.cs` `A_delay_in_seconds_ends_after_exactly_seconds_times_rate_updates_at_every_rate` | REDUNDANT | `Timers.After` over every rate and duration | `FlowTimeTests.The_exact_count_is_the_rule_and_what_a_machine_and_a_timer_take`, which runs the same matrix for a timer and a machine; it skipped counts over 40,000 updates and now runs them all |
| `MicroEngine.Tests/Kernel/MachineTimeTests.cs` `A_time_in_seconds_ends_after_exactly_seconds_times_rate_updates_at_every_rate` | REDUNDANT | `StateMachine.After` over every rate and duration | the same `FlowTimeTests` test |
| `MicroEngine.Graphics.Tests/CoreContractTests.cs` `BuiltInPipeline_HasOneKind_Textured` | TRIVIAL | an enum's member list and a version constant | none needed |
| `TrailDuel.Tests/ProbeTests.cs` `Probe` (file deleted) | TRIVIAL | no assertion: prints positions; can only fail by crashing, which the playthrough tests already would | none needed |
| `CourtyardKey.Tests/RulesTests.cs` `SaveRoundTripPreservesTheWholeAdventure` | REDUNDANT | save and load of the same adventure values | `SaveFormatTests.SavingWritesTheEnginesVersionAndTheSameAdventure` (loads, saves and reloads the same values through `AssertTheAdventure`); `PlaythroughTests` asserts `HasSave` after the sword |
| `CourtyardKey.Tests/RulesTests.cs` `CorruptSaveIsTreatedAsNoSave` | REDUNDANT | `SaveSlots.Load` only forwards to `SaveStore.Load(slot, schema)` | `MicroEngine.Tests/SaveSchemaTests.Corrupt_data_is_set_aside_like_any_corrupt_slot` |

## 6. Proposed by the read and kept

Each was reported as a candidate and kept because it pins something no other test does, or the evidence was not
clear. They are the place to look first in a later pass.

| Test | Kept because |
| --- | --- |
| `ArchitectureTests.The_table_only_allows_edges_between_assemblies_it_knows` | the reference test reads the table but never checks an edge to an unknown key |
| `ArchitectureTests`, the 14 `The_compiled_*_references_only...` tests | they read compiled references (and type placement and forwards), not project files; merging them into one data-driven test would keep that and shorten the file |
| `TimelineTests.The_guard_against_an_update_that_never_ends_does_not_wait_for_the_thread_pool` | it tests the hang guard other tests rely on, as `AllocationAssertTests` tests the allocation check |
| `DiagnosticsTests.A_profiled_run_with_diagnostics_matches_one_without` | close to `PerformanceTests.A_profiled_run_matches_an_unprofiled_one`, but runs the profiler and enabled diagnostics together |
| `AchievementTests.A_game_that_tracks_achievements_keeps_their_progress` | the only test of `HasAchievements` |
| `ViewsTests.A_density_2_UI_view_draws_UI_units_as_two_window_pixels` | reads the UI size the scene sees during a frame, not `GameViews` |
| `Renderer2DTests.AState_HasNoMaterial_UnlessGivenOne` | pins the default state's blend and sampler, not only record equality |
| `Natives.Tests/DriverTests.TheDriverNamesNoLibrary` | a library special-cased in the driver would mean the next library needs driver code, not only its `native.json`; unlike an absent name, that can regress |
| `Box2DTests` declaration and reference tests, `SubstitutionTests` tunnelling | the declaration pins skin and version together; the substitution case runs the sample's tile geometry, not the conformance boxes |
| `EcsArchitectureTests` | reads compiled assemblies, including the package reference to Arch, which the project-file test does not see |
| `TrailDuel.Tests/BattleTests.SaveAndLoadRoundTrip`, `MoveInspectionTests.SummaryDrawsBothPagesAndStaysOpen` | each asserts one thing the covering test does not (a poisoned party member; drawing the moves page) |
| Game corrupt-save fallbacks (`MeadowRun PlaythroughTests.CorruptSaveFallsBackToFreshProgress`) | asserts the game's own fallback (`Unlocked == 1`) |
| `site/tests/contrast.test.mjs` `the command exits 0 and reports the count` | the only run of the contrast script as a command; no workflow runs it |
| `site/tests/repo-docs.test.mjs` `every quoted block of the published pages matches its sample` | probably repeated by the site build, not confirmed |
| `Cli.Tests` `TheExamplesDeclareGraphs`, `TheRepositoryHasShaderFoldersToCheck`, `CourtyardKey SaveFormatTests.TheFixturesAreThere` | guards against a data-driven test running over nothing |

## 7. Before and after (measured)

| | Before | After | Change |
| --- | ---: | ---: | ---: |
| .NET tests run (filter `TestCategory!=Native`) | 3,414 | 3,399 | -15 |
| Test methods in source | 2,765 | 2,750 | -15 |
| Summed test time (s) | 924.6 | 870.3 | -54.3 |
| Wall time of `dotnet test MicroEngine.slnx` (s) | 109 | 80 | -29 |
| Node tests (`ci.yml`) | 104 | 104 | 0 |

The times after were measured with the first twelve removals. The last three (the name-absence tests) were measured
by project: MicroEngine.Tests ran 1,759 tests and MicroEngine.Desktop.Tests 78, both passing; they took milliseconds.

**The time difference is noise, not the removals.** The removed tests took under 1 s together in the before run (the two per-rate loops 0.7 s, the rest milliseconds), while the after run differs by 29 s of wall time. Almost all of it is in projects nothing was removed from: the CLI (86 s to 58 s), Natives (76 s to 41 s) and Samples (52 s to 38 s), whose slow tests depend on the restore cache and on what else the machine was doing. MicroEngine.Tests stayed at 29 s; the widened `FlowTimeTests` case now also runs the long durations the two removed loops ran, so its time is unchanged in total.

## 8. What would make the suite faster

The removals take fifteen tests and about 220 lines; they do not change CI's time. What would, in order of the time it
saves (section 4):

1. The CLI's real `dotnet restore` test and the natives' simulated release (about 50 s each): each sets its project's
   wall time alone.
2. The navigation crowd tests (57 s for two tests).
3. Shared runs in the games and the asset gallery: the same tours and autopilot stages are played two or three times.
4. The day-long counting tests in `TimeCorrectionTests` and `FlowTimeTests` (about 50 s together).

Each is a change to what a test runs, not a removal, and needs its own check that it still fails on the defect it
pins.

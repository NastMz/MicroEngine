# MicroEngine contributor entry point

Read [README](README.md), [architecture](docs/architecture.md), [making a game](docs/making-a-game.md)
and [decisions](docs/decisions/README.md) before planning or editing. Repository context must be
sufficient without previous chats or agent memory.

## Current state

- `main` holds the rebuilt engine (`src/`, SDK Alpha: `MicroEngineVersion` in `Directory.Build.props`, [SDK status](docs/guide/sdk.md)),
  the `microengine` tool (`src/MicroEngine.Cli`, which also holds the browser, Android and iOS hosts), the `dotnet new`
  template (`templates/`) and four demo games (`games/`), playable in browsers and as native downloads built by
  `microengine package` and checked by [`packaging/`](packaging/README.md). A game's name, id, version and icon live
  only in its project file ([application identity](docs/guide/app-identity.md)); `sdk/tests/` checks the SDK from a
  project outside the repository. The SDK version the documentation presents is in `sdk/version.json`
  (published on nuget.org, tag `sdk-v<version>`; [versions](docs/releasing.md#versions)); a release is published only
  with the owner's approval, through `sdk-release.yml` (Trusted Publishing, `nuget` environment). SDK tags `sdk-v*` and demo
  releases `v*` are separate series. The public history starts on 2026-10-30;
  the previous implementation and the first days of the rebuild live only in the maintainer's archive, so commit
  hashes and Actions run IDs quoted in older records point there. Never push branches from an old clone.
- The active rebuild record (specs, tasks, log) is [`odd/tasks/engine-rebuild.md`](odd/tasks/engine-rebuild.md); the latest
  feature records are [`odd/tasks/docs-1.md`](odd/tasks/docs-1.md), [`odd/tasks/sdk-1.md`](odd/tasks/sdk-1.md),
  [`odd/tasks/input-1.md`](odd/tasks/input-1.md), [`odd/tasks/product-1.md`](odd/tasks/product-1.md),
  [`odd/tasks/asset-1.md`](odd/tasks/asset-1.md) (the asset pipeline, ADR 0025),
  [`odd/tasks/demo-refresh.md`](odd/tasks/demo-refresh.md) (the four demos modernized, new art for the two hybrids),
  [`odd/tasks/tile-1.md`](odd/tasks/tile-1.md) (maps from the Tiled editor, the optional `MicroEngine.Tiled` package, ADR 0052),
  [`odd/tasks/graphics-2.md`](odd/tasks/graphics-2.md) (canvas prescale and whole-pixel presentation),
  [`odd/tasks/graphics-1.md`](odd/tasks/graphics-1.md) (render targets, blend states and materials for a game's own rendering techniques, ADR 0057),
  [`odd/tasks/aot-1.md`](odd/tasks/aot-1.md) (saves without reflection for trimmed builds, the NativeAOT and trimming audit, ADR 0054),
  [`odd/tasks/anim-1.md`](odd/tasks/anim-1.md) (keyframe tracks and timelines, ADR 0055),
  [`odd/tasks/audio-1.md`](odd/tasks/audio-1.md) (voices, buses and live pitch on `Game.Audio`, output latency),
  [`odd/tasks/nav-1.md`](odd/tasks/nav-1.md) (pathfinding, the optional `MicroEngine.Navigation` package, ADR 0056),
  [`odd/tasks/perf-3.md`](odd/tasks/perf-3.md) (the stress harness `benchmarks/StressBench`, measured limits, a
  baseline to compare later runs against),
  [`odd/tasks/world-1.md`](odd/tasks/world-1.md) (large worlds and nearby objects: `SpatialIndex2D`, the tile broad
  phase on it, a world whose release and step copy follow the work, ADR 0058) and
  [`odd/tasks/entity-1.md`](odd/tasks/entity-1.md) (Entity Component Systems: the scene world is the default
  model, and the optional `MicroEngine.Ecs` package keeps a component store of the Arch library in a scene as a scene
  system, with the `EcsEffects` and `EcsSwarm` samples and the comparisons `benchmarks/EcsModel` and
  `benchmarks/EcsBench`, ADR 0065).
- The architectural consolidation is closed: [`odd/tasks/consolidation-1.md`](odd/tasks/consolidation-1.md) (issue
  #183) holds its initiatives, their order and their log,
  [`docs/evaluations/consolidation-1.md`](docs/evaluations/consolidation-1.md) the audit behind them, and
  [`odd/tasks/consolidation-1/closure.md`](odd/tasks/consolidation-1/closure.md) its done-when review: each closing
  criterion with its evidence, what was left out and why, the defects that outlive it and the open follow-on. It
  reopened earlier "defer" decisions (ECS, state machines, pointer bindings, audio effects, joints, post-processing,
  content processing, save migrations) and judges a capability by what a developer outside the repository must write,
  never by what the demos use or by a benchmark alone. Read it before proposing or declining an engine capability.
  Its initiatives have records of their own, among them [`odd/tasks/nav-2.md`](odd/tasks/nav-2.md) (agents that
  follow routes, clearance and reachability in `MicroEngine.Navigation`, ADR 0069),
  [`odd/tasks/loc-1.md`](odd/tasks/loc-1.md) (localization in the core: string tables, plurals, a language that
  changes while the game runs, ADR 0070) and [`odd/tasks/graphics-3.md`](odd/tasks/graphics-3.md) (draw order,
  post-processing chains, the window stage and mip levels, ADR 0071); scene systems, state machines, pointer bindings,
  save versions, the ECS package, content files, audio effects and the physics contract's version 2 are ADRs 0060 to
  0068. Audio decoders and spatial sound are ADR 0072; runs nobody plays, which take nothing from the machine, ADR
  0073. After the closure the owner chose one rule for seconds: `Wait.Seconds` and tweens count as timers do, and
  the demos' recordings were made again ([`odd/tasks/exact-flow.md`](odd/tasks/exact-flow.md), ADR 0081).
- The four demos were moved onto those capabilities in three passes, under the rule that nothing a player sees or a
  script records changes (`odd/tasks/demo-modern-1/`, one record per game with what it replaced, what it kept and
  why). What stopped them was closed in the engine in two rounds: `odd/tasks/gaps-*.md` (time, character, drawing,
  interface; ADRs 0074 to 0077) and `odd/tasks/gaps2-*.md` (the exact contact rule and per-move solids, immediate
  state changes and timers that count as a hand-kept clock, achievements on screen and widgets above scenes; ADRs
  0078 to 0080). After the third pass the movers of Meadow Run and Neon Rift are on `CharacterController2D`, the
  achievements of the four games on the SDK's widgets, and `games/Shared` no longer exists: a demo's code is its own
  folder and the SDK. The samples had a pass of their own
  ([`odd/tasks/demo-modern-1/samples.md`](odd/tasks/demo-modern-1/samples.md)). DEMO-5, DEMO-6 and DEMO-7 (issues
  #114 to #116) are the next games and are not started.
- Shader graphs: [`odd/tasks/shader-graph-1.md`](odd/tasks/shader-graph-1.md) (issue #190, ADR 0088): materials as
  typed node graphs built from C# (`MicroEngine.Shaders`), compiled through `microengine shaders` at build time, with
  the node baseline and its exclusions in [the evaluation](docs/evaluations/shader-graph-1.md).
- Editor readiness and the 2D/3D boundary: [`odd/tasks/editor-foundation-1.md`](odd/tasks/editor-foundation-1.md)
  (issue #191, ADR 0085): definitions as data (`MicroEngine.Definitions`), the readiness and boundary matrices and the
  remediation order a 3D initiative starts from ([evaluation](docs/evaluations/editor-foundation-1.md)).
- Native dependencies ([`natives/`](natives/README.md), ADR 0084): libraries consumed from upstream are described
  as data (`natives/<library>/native.json`) and made by one driver; SDL 3.4.22 is the first (ADR 0083), not yet used
  by the engine; Box2D's natives (the `MicroEngine.Physics.Box2D` package and its me_box2d layer) are made by it. The record is [`odd/tasks/natives-1.md`](odd/tasks/natives-1.md) (issues #254, #258–#264). DXC and SPIRV-Cross, the
  `microengine shaders` compilers, are built by it for Windows, Linux and macOS, so shaders compile on all three (ADR
  0087, [`odd/tasks/shaders-xplat-1.md`](odd/tasks/shaders-xplat-1.md)).
- CI ([docs/ci.md](docs/ci.md), ADR 0013): `ci.yml` runs the checks a change needs, once per content (evidence),
  the SDK check included; `validate.yml` runs everything on demand; `platforms.yml` holds the monthly and manual
  macOS, Android and iOS experiments of [`platforms/`](platforms/README.md), which are not supported platforms. Demos
  reach the public site only through `release.yml`; merging never publishes them. An SDK release is one pull request
  (`node sdk/version.mjs release <version>`) and the `nuget` environment's approval ([releasing](docs/releasing.md),
  ADR 0022); never hand-edit version references.
- `site/` is the public site (Astro + Starlight): it publishes the Markdown listed in `site/src/lib/repo-docs.mjs`
  straight from `docs/` and `games/`, so edit those files, never a copy. See [publishing the site](docs/deployment.md).
- Licensing ([ADR 0015](docs/decisions/0015-mit-engine-reserved-demos.md)): the engine, samples, tools, site code and
  docs are MIT (`LICENSE`); the four demo games, their tests and builds are all rights reserved (`games/LICENSE`),
  except the third-party files listed in each game's `CREDITS.md`. Never describe a demo as MIT; every demo page
  must carry its notice (the site build checks it). The repository is public ([PUBLIC-1](docs/evaluations/public-1.md)):
  `main` is protected by a ruleset (pull request and the **CI result** check), and pull requests from forks are
  untrusted code (ADR 0014).

## Working rules

- Keep the engine genre-neutral; game rules live in `games/<Name>`.
- Content is code-first by default (ADR 0002). Neon Rift (ADR 0004) and the Courtyard Key and Trail Duel hybrids
  (ADR 0005) ship CC0 or CC BY files under `games/<Name>/Content`, each listed (with its attribution) in the game's
  `CREDITS.md`; Meadow Run stays fully procedural.
- Test public behaviour; for visual or feel changes, run scripted captures and inspect them.
  Never report something as verified unless it was run or looked at.
- Significant architectural changes get an ADR in `docs/decisions/`.
- The site is product documentation for people making games. Decision records, evaluations, task records, CI and
  release procedures and project code names (PLATFORM-3, SDK-1...) are engineering material: they stay in the
  repository and are never published, linked or quoted on public pages (`site/src/lib/repo-docs.mjs` refuses such
  links, `site/scripts/check-dist.mjs` refuses such content). Public pages state capabilities and functional limits,
  not how they were tested.
- Public documentation describes the published SDK. Its code is quoted from samples (`samples/GemGarden`,
  `samples/Examples`, `samples/HelloEngine`), which reference the published packages and build against the source in the
  repository; a fenced block after `<!-- code: path#region -->` must equal that file region (the site build checks it;
  `node site/scripts/snippets.mjs --write` refreshes them). `docs/api` is generated from the XML comments by
  `node site/scripts/api-reference.mjs`; never edit it by hand.
- Documentation is written in the present tense, as if the SDK that contains it were published: never "not published
  yet", "next SDK" or "coming in". A pull request that changes the SDK lists the change under `## Next release` in
  `docs/guide/release-notes.md` (and breaking changes under `## Next release` in `docs/migrations.md`); while that
  section has content, production keeps its deployment, and the SDK release that ships it deploys the site
  ([documentation and releases](docs/releasing.md#documentation-and-releases)).
- Technical artifacts in English. Conventional Commits, no AI attribution lines.
- Branch names: `feat/<topic>`, `fix/<topic>`, `docs/<topic>`. No force-push, PR or release without the owner asking.

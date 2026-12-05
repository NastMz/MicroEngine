# What MicroEngine offers today

**MicroEngine SDK 0.6.0-alpha.1.** A working 2D engine for .NET 10, open source under the MIT License, installed from
nuget.org ([Getting MicroEngine](getting-microengine.md)). Games built with it run on Windows, Linux, macOS, Android,
iOS and in web browsers. It is in Alpha: public APIs may still change between 0.x versions ([Versions](sdk.md)).

## What you get

| Area | What it does |
| --- | --- |
| Engine core | Game loop with a fixed step, scene stack with overlays and transitions, coroutines, tweens and timers ([Scenes](../manual/scenes.md)), state machines ([State machines](state-machines.md)), input actions (digital and analog, the mouse included, with rebinding) and per-game touch controls ([Input](../manual/input.md)), a scene world of entities with transform hierarchies ([Scenes](../manual/scenes.md#the-scene-world)), saves with versions and migrations ([Persistence](../manual/persistence.md#versions-and-migrations)), achievements with an unlock banner and a list ([Achievements](../manual/achievements.md)), and localization: string tables, plurals and a language that changes while the game runs ([Localization](../manual/localization.md)) |
| Graphics | Pixel-art and HD graphics with smooth scaling and texture filtering, sprite atlases, tile worlds, cameras and parallax, particles and light, draw order by layer and depth, post-processing chains on a scene, the canvas or the window ([Rendering](../manual/rendering.md#post-processing)), render targets, materials and shaders of your own ([Render targets and shaders](render-targets-and-shaders.md)), the built-in pixel font and TTF/OTF fonts ([Text](../manual/text.md)), UI widgets in the UI view or on the canvas, with skins ([UI widgets](../manual/ui.md)) |
| Content | An asset cache for images, atlases from packing tools, fonts, sounds and shaders; sheets and animations described in content files, Aseprite files through an optional package, and the optional `microengine content` command, which checks, names and packs them ([Assets](../manual/assets.md)); maps from the Tiled editor through an optional package ([Maps from Tiled](../manual/world.md#maps-from-tiled)) |
| Audio | Synthesized and file-based sound and music (WAV, OGG, MP3), buses with effects (filters, compressor, reverb, delay, a limiter), ducking, fades and crossfades, playback position, seeking and loop regions, and 2D spatial sound ([Audio](../manual/audio.md)) |
| Physics and movement | Physics worlds owned by their scene, with a tile backend and an optional Box2D backend (dynamic bodies, joints, shape queries), and character controllers with a tunable feel on either ([Physics](../manual/physics.md)); optional pathfinding and agents that follow routes, avoid each other and have a size ([Navigation](navigation.md)) |
| Many objects | An optional Entity Component System package beside the scene world ([Entity Component Systems](entity-component-systems.md)) and a spatial index for nearby objects ([Large worlds](large-worlds.md)) |
| Platforms | SDL 3 on Windows, Linux, macOS, Android, iOS and in browsers (WebAssembly); raylib on desktops; a headless platform for tests; your own platforms as profiles ([Platforms](platforms.md)) |
| Tooling | The `microengine` tool: create a game from a template, run it, build it, and package it for every target ([The microengine tool](cli.md)) |
| Distribution | Packages for players on each platform, with the game's own name, id, version and icon ([Packaging](packaging.md), [Application identity](app-identity.md)) |
| Testing | Headless runs, scripted input and screenshot captures for automated tests of your game ([Testing](../examples/testing.md)) |
| Diagnostics | Live frame and per-system timings, draw calls, allocations and voices, debug drawing with a physics view, input routing, crash reports and .NET metrics for `dotnet-counters` ([Diagnosing a game](../manual/diagnostics.md)) |
| Examples | Hello Engine (the smallest complete game) and four complete demo games ([demos](/demos/)) |

## What it does not do

| Not included | Notes |
| --- | --- |
| A visual editor or level editor | MicroEngine is code-first: content is code (`PixelImage.FromMap`, `TileLayer.Parse` over text rows) or files made with other tools (images, sheets, packing tools' atlases, Tiled maps, fonts) loaded at run time; the optional `microengine content` command checks, names and packs them. A visual editor is a long-term vision on the [roadmap](/roadmap/) |
| 3D | The SDK is 2D. A minimal 3D path (glTF meshes, a perspective camera, depth) exists in the engine's repository only, in no package ([The 3D path](../manual/rendering.md#the-3d-path)); a 3D renderer is a long-term vision |
| Networking or a scripting language | Not part of the engine's design ([Architecture](../architecture.md)) |
| Cloud saves | Saves stay on the device (files) or in the browser (`localStorage`) |
| Android App Bundles (`.aab`) for Google Play | `microengine package android` builds APKs |

The complete list, with requirements per platform: [Requirements and limitations](../reference/limitations.md).

## Planned work

The [roadmap](/roadmap/) lists what comes next, without dates, and keeps apart what is published and what is only in
the repository. A visual editor and a 3D renderer appear there only as a
long-term vision, not as available or committed features.

## Stability of the API

There is no 1.0 and no backward-compatibility promise yet. The types in [Contracts](../reference/contracts.md) are
the core ones a game uses; when one changes, the [migration notes](../migrations.md) say what changed and how to
update.

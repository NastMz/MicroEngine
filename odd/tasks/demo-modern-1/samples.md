# DEMO-MODERN-1: the samples on the current SDK

Part of DEMO-MODERN-1 (issue #182, CONSOLIDATION-1 T14). Branch `feat/samples-modern`. The question for each sample:
is there code here a developer would no longer write by hand? A replacement is made where the sample gets shorter or
clearer for its reader; code is kept where the engine's piece would only move it, or where the sample exists to teach
the hand-written technique. No feature and no example was added; `src/`, `games/` and `docs/api` are untouched.
Test runner: `dotnet test tests/Samples.Tests -c Release`.

## Result

Six replacements in 19 source files (four project files change one comment), 75 lines added and 103 removed under
`samples/`. Five of the six change no picture; the sixth (the Tiled level's hero) changes one capture of three. Two
engine gaps are listed at the end.

## Decisions

Lines are the file's line count before and after.

| Sample / area | Decision | Lines |
| --- | --- | --- |
| Pathfinding: a click read as "down now, not down last step" (`_pointerWasDown`) | **Replaced** with `Input.Pointer.Pressed(PointerButton.Primary)` in the three scenes | `DefenceScene` 151 → 149, `RoomScene` 199 → 197, `SkirmishScene` 99 → 97 |
| Pathfinding: `DefenceScene` spawn countdown and "refused" message timer | **Kept.** The spawn waits for the gate to be free, so it is a condition checked every step and not a period; the message timer is a fade read every frame | - |
| Pathfinding: `Courier` following a route by hand | **Kept**: the sample shows both, a `NavAgent` and a hand-followed route, and says so | - |
| GemGarden parts 3 and 4, Examples (Sound, Skin, Sprites, Depth): `new ContentFolder()` passed around to read files | **Replaced** with `Assets.Sound`, `Assets.Texture`, `Assets.Image`. A `ContentFolder` reads only a folder; `Assets` reads whatever the build produced. `SkinExample` no longer keeps and releases its texture | `MainGame` (part 3) 73 → 72, (part 4) 109 → 108, `SoundExample` 58 → 57, `SkinExample` 57 → 52, `SpritesExample` 54 → 52, `DepthExample` 81 → 80 |
| Examples (Text, Inventory), GemGarden part 4 HUD: text measured and placed by hand to end at a right edge | **Replaced** with `DrawRight` and interpolated text | `TextExample` 43 → 42, `InventoryExample` 93 → 92, `PlayScene` 136 → 135 |
| Examples (Effects, Mask, PostProcess, ScreenEffects, Water): `_time += dt` | **Replaced** with the scene's `Age` | 130 → 128, 86 → 84, 95 → 93, 64 → 62, 73 → 72 |
| Examples, `MixExample`: a countdown that plays a chime every two seconds | **Replaced** with `Timers.Every(period, Chime, first:)`; the ring on screen reads `Timers.Remaining` | 140 → 139 |
| TiledLevel: gravity, jump, clamp and box resolution written in the scene, over a tile grid with no tiles | **Replaced.** The map's solids are boxes of one static body in the scene's physics world, the hero a `CharacterController2D` | `LevelScene` 99 → 101 (the motion code 23 lines → 3; the body setup is new) |
| PhysicsPlayground: sparks, dust and flash kept as lists of structs | **Kept, not verifiable here.** `ParticleSystem` could hold them, but the sample needs the Box2D native library, which this machine does not have, so no capture could prove the change | - |
| Examples, `LayerExample` banner | **Kept**: it teaches a layer's offset and opacity driven by tweens | - |
| Examples, `SettingsExample` (slider, toggle, choice) and `InventoryExample` (`ItemSlot`) | **Kept**: they teach writing a widget. Gap 2 | - |
| Examples, `RebindExample`, `GamepadExample`, `MouseActionsExample`: the list of an action's controls built by hand | **Kept, and not a gap** (corrected at the closure, 2026-12-05): `Prompts.TextAll(action, separator, device)` and `Prompts.All(action, device)` give every control bound to an action on one device, the mouse's with the keyboard's ([Showing controls](../../../docs/manual/input.md#showing-controls-to-the-player)). These three examples print the bindings as data (`GetBindings`), which is what a page about bindings teaches; a rebinding screen that shows names can call `TextAll` once per device | - |
| Examples, `MenuExample`, `PixelMenuExample`: focus moved to the widget under the pointer by comparing the hovered one each step | **Kept.** Gap 1 | - |
| Examples: invariant-culture number formatting (`MusicTime`, `MouseActions`, `StateMachine`) | **Kept**: the examples show fractions; the engine's fonts take the text as given | - |
| GemGarden: `_timeLeft` of a round, the hero's hurt time, the slime's clock; `PlatformerExample` coin bob | **Kept**: game rules on plain objects that have no scene clock of their own | - |
| Examples, `SpritesExample` sheet built in code | **Kept**: it teaches `AddGrid` and cropping | - |
| Examples, `VoicesExample` | **Kept**: it teaches voices; `SpatialSoundExample` covers emitters | - |
| Examples: textures generated in code (`Shapes`, `MipLevels`, `OccludedLight`) | **Kept**: content is code-first by default | - |
| AssetGallery, EcsEffects, EcsSwarm, Slice3D, PhysicsSubstitution, HelloEngine, GemGarden parts 1 and 2, and the examples added with each capability | Already on the engine's pieces. Nothing to do | - |

## Captures

Every scripted tour was run twice before and twice after; the two runs of each were byte-identical every time.

| Tour | Files | Differ before / after |
| --- | --- | --- |
| `samples/Examples/scripts/tour.script` | 53 | 0 |
| `samples/Examples/scripts/pixel-menu.script` | 7 | 0 |
| `samples/Pathfinding/scripts/tour.script` | 9 | 0 |
| GemGarden part 4, a script written for this pass (title, start of play, later) | 3 | 0 |
| `samples/TiledLevel/scripts/tour.script` | 3 | 1: `jump.png` |
| `samples/PhysicsPlayground/scripts/tour.script` | - | did not run before or after (`me_box2d` not found) |

`jump.png` is taken in the middle of a jump. The hero is on the same column and the same place of the screen in both
pictures; the world behind it sits about 11 pixels lower in the old one, so the hero is about 11 pixels higher at that
step with the controller. The controller integrates the jump its own way; `start.png` and `platform.png`, where the
hero stands, are identical, and the sample's two tests (the map loads; the hero lands, runs, collects and jumps) pass unchanged.

## Documentation

Quoted code refreshed by `node site/scripts/snippets.mjs --write`: `docs/guide/navigation.md`,
`docs/guide/render-targets-and-shaders.md`, `docs/examples/focused.md`, `docs/howto.md`, `docs/manual/audio.md`,
`docs/manual/rendering.md`, `docs/manual/text.md`, `docs/manual/ui.md`, `docs/manual/world.md`, and tutorial pages
01, 03, 06, 08, 09, 10, 11 and 12. Prose changed where it described the old code: the tutorial's drawing, sound and
HUD pages, `docs/manual/text.md` and `docs/examples/focused.md`.

## Gaps

1. A developer making a menu that works with keys and with the mouse has to compare the hovered widget every step and
   move the focus to it, because a `UiRoot` has no option that makes focus follow the pointer.
2. A developer making a settings screen has to write the slider, the toggle and the choice between values, because the
   engine's widgets are labels, buttons, panels, stacks, grids, scroll views and text fields.

A third gap was listed here and was wrong: "the text of every control bound to an action". `Prompts.TextAll` gives it
per device (see the row of `RebindExample` above); what a game writes is one call per device it wants to show.

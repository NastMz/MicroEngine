# Requirements and limitations

What a MicroEngine game needs, and the functional limits to plan around. For what each platform runs on, see
[Platforms](../guide/platforms.md).

## Requirements

| To | You need |
| --- | --- |
| Develop | The .NET 10 SDK on Windows, Linux or macOS |
| Package for Windows | A Windows machine |
| Package for Linux | Any system |
| Package for macOS, iOS | A Mac with Xcode; for iOS, the .NET `ios` workload |
| Package for Android | The .NET `android` workload, an Android SDK, Java 17 or later |
| Package for the web | The .NET `wasm-tools` workload |

| Players need | |
| --- | --- |
| Windows | Windows 10 or 11, 64-bit, a GPU with Direct3D 11, OpenGL or Vulkan (or `--platform sdl-software`) |
| Linux | x86_64, glibc 2.34 or later (2.38 for `--platform raylib`), X11 or Wayland with OpenGL, PulseAudio or PipeWire |
| macOS | macOS 14 or later on Apple silicon |
| Android | Android 7.0 (API 24) or later, 64-bit (arm64-v8a or x86_64) |
| iOS | iOS 15 or later |
| Web | A browser with WebAssembly and WebGL |

## Engine

| Limitation | More |
| --- | --- |
| 2D only in the SDK packages. A minimal 3D path (glTF meshes, a perspective camera, depth) is in the engine's repository only, in no package; there is no 3D renderer | [The 3D path](../manual/rendering.md#the-3d-path) |
| No networking or scripting language | [Architecture](../architecture.md) |
| Objects are plain entities with attachments by default. An Entity Component System is an optional package (`MicroEngine.Ecs`), without events, relations between rows or saving of its own | [Entity Component Systems](../guide/entity-component-systems.md) |
| No visual editor or level editor: content is code, or files loaded through `Game.Assets`; the optional `microengine content` command checks, names and packs them | [Assets](../manual/assets.md) |
| On `--platform sdl-software` (SDL's CPU renderer), circles, ellipses, triangles, slanted lines and rotated sprites are drawn without blending in the default and additive modes: half-transparent colours come out opaque and the transparent texels of a rotated sprite black. Rectangles, unrotated sprites and multiply blending are right | [Platforms](../guide/platforms.md) |
| Assets are not reloaded while the game runs, there are no per-platform variants of a file, textures are not block-compressed, and mip levels (`TextureFilter.LinearMipmap`) exist on `sdl-gpu` and desktop raylib only | [Assets](../manual/assets.md#limitations) |
| Navigation is an optional package (`MicroEngine.Navigation`). Its agents walk grids of square cells: no navigation meshes, no formations, and no automatic links between platforms. An agent wider than a cell needs a passage three cells wide, and a dense crowd queues at a narrow passage | [Navigation](../guide/navigation.md#costs-and-limits) |
| Only one-shot effects (`SpriteEffects`) snap to whole pixels, and in the coordinates they are drawn in: sprites a game draws itself have no snapping option, and under a camera that is not on whole pixels at a zoom of 1 a snapped effect is not on whole canvas pixels | [Rendering](../manual/rendering.md#whole-pixels-for-pixel-art) |
| `SpriteEffects` tells how many effects are alive and whether a given one plays, not which clips are playing; an effect has no rotation and one scale for both axes | [Rendering](../manual/rendering.md#one-shot-effects) |
| A scene has one widget root, in the UI view or on the canvas, and the game one more above every scene; a root takes the pointer or leaves it as a whole; Skins draw buttons and panels only, a text reveal has no effect per character, and a held direction moves a menu's cursor once (no key repeat) | [UI widgets](../manual/ui.md#limitations) |
| Focus does not follow the pointer by itself: a menu that works with keys and with the mouse moves the focus to the hovered widget in its update. There is no dialogue box that holds pages of text (a text reveal shows one text), and sliders, toggles and value selectors are widgets the game writes | [UI widgets](../manual/ui.md#limitations) |
| A notice queue shows its notices one after another: a message that the next one replaces at once is `Clear` followed by `Show`. | [UI widgets](../manual/ui.md#limitations) |
| The achievements list is a widget, not a screen: the scene around it (what closes it, what is drawn behind) is the game's. Achievements are local, with no platform services and no unlock times | [Achievements](../manual/achievements.md#limitations) |
| Text uses the built-in pixel font (`Game.Font`) or TrueType and OpenType fonts at any size (`Assets.Font`). Bitmap font files (AngelCode BMFont) are not read | [Text](../manual/text.md) |
| Localization formats no dates, times, currencies or grouped numbers, has no ordinal plurals, and does not mirror layouts for right-to-left languages (labels start from the right). On the raylib platform a packaged game starts in its fallback language until the player chooses | [Localization](../manual/localization.md#limits) |
| Times in seconds on timers and state machines end on the update the rule gives (`seconds x R`, rounded up) at a fixed update rate; `Wait.Seconds` and tweens count in single precision as a hand-written loop does and may last one update more (`StepCount` gives either count). Lengths in updates (`AfterSteps`, `Wait.Steps`, `AddSteps`) do not follow slow motion and change in seconds with the update rate. A machine's `SummedTime` and a `Timers` created with `TimeCounting.Summed` drift as a single-precision sum does. Timers due on the same update are called in the order they were added; there is no other order. A repeating timer is called at whole multiples of its interval counted from its start: it has no count that starts again from the interval at each call. A coroutine cannot be paused, and a tween added by the first line of a coroutine is one update behind one added beside `Start`. Coroutines keep the engine's time: there is no `Wait` on the world's clock. A timer's action is not saved: an object saved with timers waiting adds them again | [Scenes](../manual/scenes.md#when-a-timer-is-called) |
| A state machine's time in a state counts up from zero; there is no remaining time counted down, so a countdown is the state's length minus its time | [State machines](../guide/state-machines.md#limits) |
| Below 12 drawn frames per second the game slows down instead of skipping updates (at most five steps per frame) | [Architecture](../architecture.md#the-frame) |

## Physics

| Limitation | More |
| --- | --- |
| The default tile backend has axis-aligned boxes only: no slopes, dynamic bodies, rotation or joints. They need the optional `MicroEngine.Physics.Box2D` package | [Physics](../manual/physics.md#choosing-a-backend) |
| The Box2D backend has no solids that push kinematic bodies. Its tile geometry is read when it is added (add the tiles again after changing them), is hollow inside solid tiles, and has two slope tiles (the diagonals of a tile), which a capsule character walks on and a box character does not; the tile backend refuses slope tiles. Two tile areas added with two calls have a seam where they meet. A level costs about 0.7 KB of native memory per straight edge of its outline (1000 × 1000 random tiles: 520 MB, 1.6 s to add) | [Physics](../manual/physics.md#tile-levels) |
| Calling Box2D's own API (`Box2DPhysicsWorld2D.NativeIds`) works on Windows, Linux, macOS and Android, not in the browser or on iOS; what is changed that way is outside the state hash | [Physics](../manual/physics.md#box2ds-own-api) |
| Impacts and contact points (`ContactImpacts`, `ContactsOf`) exist only between a dynamic body and something else, so only on the Box2D backend; a query shape is a box, a circle or a standing capsule, never a rotated or polygon shape | [Physics](../manual/physics.md#queries-and-contacts) |
| A body on the tile backend and `TileMotion.Move` give the same positions bit for bit only when the body's origin is the box's top-left corner; with another origin every edge of the box carries a rounding allowance and they agree to within 0.001 units. The helper's sub-steps (a move longer than half a tile in one step) and its lift onto a rectangle that rose are not the world's. The allowance is 0.001 units: beyond about 16,000 units from the origin it is smaller than the spacing of the numbers, there and in `TileMotion`, so a box whose edge is exactly at a ledge's face can rest on the ledge with no overlap | [Physics](../manual/physics.md#beyond-the-parameters) |
| Solids given to one move (`QueryFilter.Solids`) exist on the tile backend only, block moves and are not seen by queries; a rectangle with no area or a value that is not finite is no obstacle, and a character standing on one is grounded with `Ground` equal to `ShapeId.None`. A character's `Solid` rule is asked before the move, with the position the step started from | [Physics](../manual/physics.md#obstacles-that-are-the-games-own-objects) |
| A character placed with `Position` or `Teleport` inside a wall or a floor, however little, goes through it: a body ignores what it already overlaps. `Shift` moves with collision | [Physics](../manual/physics.md#a-character) |
| A character whose box starts inside a solid is not pushed out of it. `TileMotion.Move` does push a box out of the side of a step it starts in, so a game that places movers by column keeps the helper for them | [Physics](../manual/physics.md#a-character) |
| A one-way platform that moves catches a character only when a step lands on it: `LandingReach` is for floors under a falling character and gives no margin at a platform's ends or from inside it, so a late catch is the game's rule through `StandOn`. A ceiling hit names the shape that was hit, not the tile of a tile shape: the game finds the cell from the character's position | [Physics](../manual/physics.md#ground-the-game-decides) |
| A character's `CharacterMotion` is not in its state hash; a game that changes it while it plays hashes what chose it | [Physics](../manual/physics.md#a-character) |
| A character's ground with a rule of the game's own (`StandOn`) is asked again by the game after every step; the controller does not keep the rule | [Physics](../manual/physics.md#ground-the-game-decides) |
| Box2D on Android and iOS is experimental | [Physics](../manual/physics.md#what-differs-on-box2d) |

## Input

| Limitation | More |
| --- | --- |
| The raylib platform reads four gamepads and has no rumble; SDL reads every gamepad, each a device of its own, and vibrates the ones with motors. In browsers gamepads depend on the browser's Gamepad API | [Input](../manual/input.md#limitations) |
| No gesture recognition (tap, long press, swipe, pinch): the game reads the fingers | [Input](../manual/input.md#limitations) |
| In a browser the cursor locks only after a click or a key press; phones have no cursor to control | [Input](../manual/input.md#the-cursor) |
| No in-game rebinding screen or layout editor: bindings and touch layouts are code | [Input](../manual/input.md#limitations) |
| No haptics on iOS | [Input](../manual/input.md#limitations) |
| On screens near 16:9 the game frame shrinks while touch controls are shown, so none covers it | [Input](../manual/input.md#keeping-the-game-visible) |

## Saves

| Limitation | More |
| --- | --- |
| No cloud saves: files on desktops and phones, `localStorage` in browsers | [Persistence](../manual/persistence.md) |
| `localStorage` holds about 5 MB per site, shared with everything on that site; browsers may evict it under storage pressure, private windows discard it, and Safari may delete it for sites not visited for seven days | [Persistence](../manual/persistence.md) |
| In a browser page a scripted run reads and writes the page's `localStorage`, so it depends on what earlier runs in that browser profile saved; on desktops and phones it keeps its saves in memory | [Persistence](../manual/persistence.md#scripted-runs-and-tests) |
| `--hidden`, `--mute` and `--report` alone do not make a run one nobody plays: without a script, `--frames`, `--headless` or `--time deterministic` it uses the player's saves. A slot kept in memory has no time of writing, and a game that sets `host.Storage` decides where its scripted runs save | [Persistence](../manual/persistence.md#scripted-runs-and-tests) |

When storage is full or blocked, the game keeps running and the page says progress could not be saved;
`SaveStore` never overwrites a slot it could not read, nor a save written by a newer release of the game, with or
without a schema. A save carries a version only when the game declares one for its type
([Versions and migrations](../manual/persistence.md#versions-and-migrations)); a step migrates one save at a time,
never across slots; and a build of the game released before it declared versions reads and replaces a versioned save
like any other.

## Audio

| Limitation | More |
| --- | --- |
| Effects are on buses (32 at most), not on single voices; a seek backward in streamed music decodes from the file's beginning; spatial sound is 2D, by volume and pan only | [Audio](../manual/audio.md#limitations) |

## Browsers

| Limitation | More |
| --- | --- |
| Sound starts only after the player's first click, tap or key press, and stops while the tab is hidden (the game pauses with it) | [Platforms](../guide/platforms.md#web-browsers) |
| F11 is the browser's own fullscreen; the game's fullscreen is Alt+Enter or the page's button | [The browser host](../examples/embedding.md) |
| The download includes the .NET runtime: about 2 MB compressed for a small game, more with large music or art | [Platforms](../guide/platforms.md#web-browsers) |

## Packaging and distribution

| Limitation | More |
| --- | --- |
| Android packages are APKs; Google Play asks for Android App Bundles (`.aab`), which the tool does not build yet | [Packaging](../guide/packaging.md#android) |
| Packages are x64 on Windows and Linux and arm64 on macOS: no Intel Mac, 32-bit or ARM Linux packages | [Packaging](../guide/packaging.md) |
| Windows executables are not code-signed by the tool, so SmartScreen may warn until you sign them | [Signing](../guide/signing.md#windows) |
| macOS apps without a Developer ID signature and notarization need Open Anyway in Privacy & Security on first launch | [Signing](../guide/signing.md#macos) |
| iOS device builds and App Store distribution need an Apple Developer account | [Signing](../guide/signing.md#ios) |
| Desktop packages include raylib next to SDL (for `--platform raylib`); a game that references only `MicroEngine.Sdl` ships SDL alone | [Install the SDK](../guide/getting-microengine.md#adding-microengine-to-an-existing-project) |

## API stability

MicroEngine is in Alpha (0.x): public APIs may change incompatibly between versions, and every change is listed in
the [migration notes](../migrations.md) ([Versions](../guide/sdk.md)).

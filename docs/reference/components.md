# Components

This page lists every project and engine namespace of MicroEngine with its responsibility and its
dependencies, and then traces what calls what during a run. Use it to find where a change belongs: the core,
the backend, a game, or the browser host.

## Projects

| Project | Kind | Responsibility | References |
| --- | --- | --- | --- |
| `src/MicroEngine` | Library | Backend-independent core: loop, scenes, input, graphics model, world, audio synthesis, UI, saves, achievements, headless platform | Nothing outside the .NET base library |
| `src/MicroEngine.Sdl` | Library | SDL 3 backend (`SdlPlatform`, `SdlAudioDevice`): the default on Windows, Linux, macOS, Android and iOS, and the browser platform (`BrowserLauncher`, `BrowserPage`) | `MicroEngine`, `MicroEngine.Native.SDL3`, `NVorbis` |
| `src/MicroEngine.Raylib` | Library | raylib backend (`RaylibPlatform`, `RaylibAudioDevice`), the alternative desktop platform, and a raylib-only `DesktopLauncher` | `MicroEngine`, NuGet `Raylib-cs` 8.1.0 |
| `src/MicroEngine.Desktop` | Library | `DesktopLauncher` with the official desktop catalog (`sdl`, `raylib`, `sdl-software`, `headless`) | `MicroEngine.Sdl`, `MicroEngine.Raylib` |
| `src/MicroEngine.Hosting` | Library (inside the `MicroEngine` package) | The launcher model every host shares: `LaunchRequest` and its rules, `ProfileSelection`, `HostEnvironment`, `HostBuilder` (the composition a game configures with its `Configure` entry point) | `MicroEngine.Kernel`, `MicroEngine.Platform` |
| `src/MicroEngine.Audio` | Library (inside the `MicroEngine` package) | The one mixer every backend plays through (`AudioEngine`, `VoiceHandle`, `PlayParameters`, `AudioBus`, `IAudioStream`, `MixerAudioDevice`, `OfflineAudioSink`), the device contract and game façade (`IAudioDevice`, `AudioMixer`, `CaptureAudioDevice`, `SilentAudioDevice`), clips, music files and their decoders (`AudioClip`, `EncodedAudio`, `AudioDecoders`: WAV, OGG, MP3), synthesis (`Synth`, `Song`, in the `MicroEngine.Audio.Retro` namespace) | `MicroEngine.Kernel`, `MicroEngine.Platform`, `MicroEngine.Content`, NuGet `NVorbis`, `NLayer` |
| `src/MicroEngine.Content` | Library (inside the `MicroEngine` package) | The asset store under `Game.Assets`: `AssetStore`, `AssetScope`, typed handles `Asset<T>`, the loader registry (`IAssetLoader<T>`, `AssetLoaderRegistry`), the reserved `IAssetImporter`, `AssetLoadException`, and content sources beyond folders (`ZipContentSource`, `ListedContentSource`, `ContentSources.Open`) | `MicroEngine.Kernel`, `MicroEngine.Platform` |
| `tests/MicroEngine.Cli.Tests` | MSTest | The tool's own logic: finding a game's `Configure` entry point in its built assembly | `MicroEngine.Cli`, `CourtyardKey` |
| `games/MeadowRun`, `games/CourtyardKey`, `games/TrailDuel`, `games/NeonRift` | Executable | One complete game each: rules, scenes, art, audio, content | `MicroEngine.Desktop` |
| `samples/HelloEngine` | Executable | Minimal example game | `MicroEngine.Desktop` |
| `tests/MicroEngine.Tests` | MSTest | Engine contracts | `MicroEngine` |
| `tests/MicroEngine.Desktop.Tests` | MSTest (native) | SDL and raylib draw the same frames; replacing audio; platform errors | `MicroEngine.Desktop` |
| `tests/<Game>.Tests` | MSTest | Game rules, headless playthroughs, content checks | The game project |
| `src/MicroEngine.Cli` (`microengine`) | .NET tool | Creates, runs, builds and packages games ([the microengine tool](../guide/cli.md)); holds the browser, Android and iOS host templates (`Hosts/`) | `MicroEngine` (icons) |
| `src/MicroEngine.Cli/Hosts/web` | WebAssembly host template, built by `microengine package web` | The page bridge (`WebHost`) and page files; one package per game | The game project, and through it its platforms; it runs on `MicroEngine.Raylib` |
| `templates/MicroEngine.Templates` | `dotnet new` template package | `microengine-game`: a complete starting game | `MicroEngine.Desktop` (package) |

The core references no backend library. Games reference only `MicroEngine.Desktop`, which brings the backends and the core with it. The phone and browser hosts are templates inside `microengine`, built for each game by `microengine package`.

## Core namespaces

| Namespace | Folder | Responsibility | Main types |
| --- | --- | --- | --- |
| `MicroEngine` | `Math/` | Value types and maths helpers | `Color`, `RectF`, `MathX`, `Ease` |
| `MicroEngine.Core` | `Core/` | Game lifecycle, the loop, platform boundary, runs and scripts, saves, content files, achievements | `Game`, `GameSettings`, `IPlatform`, `GameRunner`, `GameLoop`, `GameSession`, `RunOptions`, `InputScript`, `HeadlessPlatform`, `SaveStore`, `ISaveStorage`, `FileSaveStorage`, `ContentFolder`, `Achievement`, `AchievementTracker` |
| `MicroEngine.Scenes` | `Scenes/` | The scene stack, transitions, per-scene coroutines and tweens | `Scene`, `SceneManager`, `Transition`, `CoroutineRunner`, `Tweener` |
| `MicroEngine.Input` | `Input/` | Device state, named actions (digital and analog), touch controls | `Key`, `PadButton`, `PadAxis`, `IInputSource`, `IActionSource`, `InputMap`, `ITouchScreen`, `TouchLayout`, `TouchDPad`, `TouchStick`, `TouchButton`, `VirtualControls`, `FrameLayout` |
| `MicroEngine.Graphics` | `Graphics/` | CPU images, procedural art, PNG decoding, sprites, animation, camera, parallax, particles, lighting, font, drawing interfaces | `PixelImage`, `Art`, `SpriteAtlasBuilder`, `SpriteAtlas`, `Sprite`, `Animator`, `Camera2D`, `ParallaxLayer`, `ParticleSystem`, `LightMap`, `BitmapFont`, `IRenderer`, `IGraphicsDevice`, `Texture` |
| `MicroEngine.World` | `World/` | Tile maps, swept collision, autotiling | `TileLayer`, `TileGrid`, `TileMotion`, `Autotile`, `TileRenderer` (a scene keeps its objects in `Scene.Objects`, an `IWorld`; [The scene world](../manual/scenes.md#the-scene-world)) |
| `MicroEngine.Audio` | `Audio/` | PCM clips and WAV decoding, the device interface, mixing, synthesis, sequenced music | `AudioClip`, `IAudioDevice`, `SilentAudioDevice`, `AudioMixer`, `Synth`, `Song` (`Synth` and `Song` in `MicroEngine.Audio.Retro`) |
| `MicroEngine.Kernel`, `MicroEngine` | `Localization/` | String tables, messages with values and plurals, the language in use, variants of files per language, table checks | `Localizer`, `GameLocalization`, `Message`, `PluralRules`, `StringTables`, `LocalizedText`, `StringTableChecks`, `FontCoverage` |
| `MicroEngine.UI` | `UI/` | A widget tree with focus, pointer and text input, themes and prompt glyphs (`MicroEngine.UI.dll`) | `UiRoot`, `Widget`, `Label`, `Button`, `Panel`, `Stack`, `ScrollView`, `Grid`, `Layer`, `TextField`, `UiTheme`, `PromptText` |

The manual covers each area: [lifecycle](../manual/lifecycle.md), [scenes](../manual/scenes.md),
[rendering](../manual/rendering.md), [input](../manual/input.md), [audio](../manual/audio.md),
[assets](../manual/assets.md), [UI](../manual/ui.md), [localization](../manual/localization.md), [persistence](../manual/persistence.md),
[achievements](../manual/achievements.md), [backends](../manual/backends.md).

## Backend types

| Type | Responsibility |
| --- | --- |
| `RaylibPlatform` | `IPlatform` over raylib: window, scaled and letterboxed canvas, renderer, texture creation, keyboard, gamepad and mouse, captures; the engine's `fullscreen` action (F11, Alt+Enter) switches full screen, and the backend only delivers the keys. Desktops only |
| `RaylibAudioDevice` | `IAudioDevice` over raylib audio: the engine's mixer and decoders playing through a raylib audio stream |
| `SdlPlatform` | `IPlatform` over SDL 3: window (full screen on phones), SDL renderer into a virtual-size texture, keyboard, mouse, gamepad, touch screen (safe area, density, Android vibration), lifecycle events, captures; `CreateProfile(renderer)` fixes a render driver |
| `SdlAudioDevice` | `IAudioDevice` over SDL audio streams: the engine's mixer and decoders (WAV, OGG, MP3); usable with another platform |
| `GameLauncher` (core) | Parses launcher flags, builds `RunOptions` and a `PlatformRequest`, resolves a profile from a `PlatformCatalog`, calls `GameRunner.Run`, returns an exit code |
| `DesktopLauncher` | `GameLauncher` with the official desktop catalog (in `MicroEngine.Desktop`) or with raylib only (in `MicroEngine.Raylib`) |
| `BrowserLauncher` (in `MicroEngine.Sdl`) | Returns a `GameSession` that composes every run with the game's `Configure` and the shared launch rules, on the SDL platform of one `BrowserPage` |
| `GameHost` (core) | The one launch path: composes a host (its defaults, then the game's `Configure`), decides `RunOptions` and the `PlatformRequest` from a `LaunchRequest`, chooses and starts the platform, applies the composition to the engine; `GameLauncher`, `BrowserLauncher`, the phone hosts and tests call it |
| `BrowserStorage` (`MicroEngine.Platform`) | `IStorage` over `localStorage`, keys `microengine/<gameId>/<slot>`: the default save medium in browsers |

## What calls what

### Desktop

```mermaid
flowchart TB
  accTitle: Desktop launch
  accDescr: Program.cs calls DesktopLauncher.Run, which parses the arguments into RunOptions, resolves a platform profile from the catalog, creates the platform and calls GameRunner.Run.
  program["Program.cs"] --> launcher["DesktopLauncher.Run(game, args) <br/> → GameLauncher.Run"]
  launcher --> parse["LaunchArguments.Parse"] --> options["RunOptions <br/> (script, captures, <br/> seed, limits, mute)"]
  launcher --> platform["catalog.Resolve(--platform) <br/> .Create(PlatformRequest) <br/> (SDL, raylib or headless)"]
  launcher --> runner["GameRunner.Run( <br/> game, platform, options)"]
```

```mermaid
flowchart TB
  accTitle: Desktop game loop
  accDescr: GameRunner.Run drives the GameLoop: Start loads the game and pushes the first scene; each Tick runs the fixed steps and then draws the frame; Finish unloads the game.
  runner["GameRunner.Run(game, platform, options)"] --> loop
  subgraph loop["GameLoop"]
    direction TB
    subgraph start["Start"]
      direction LR
      load["Game.Load"] --> push["Scenes.Push(first scene)"]
    end
    subgraph tick["Tick (repeat)"]
      direction LR
      subgraph step["per fixed step"]
        direction TB
        apply["InputScript.Apply"] --> sample["InputMap.Sample"] --> update["Scenes.Update"] --> mixer["AudioMixer.Update"] --> flush["achievement <br/> banners and flush"]
      end
      subgraph frame["once per frame"]
        direction TB
        clear["Clear"] --> draw["Scenes.Draw"] --> banners["banners"] --> capture["capture"]
      end
      step --> frame
    end
    subgraph finish["Finish"]
      unload["Game.Unload, <br/> achievements flushed"]
    end
    start --> tick --> finish
  end
```

### Browser

```mermaid
flowchart TB
  accTitle: Browser call flow
  accDescr: main.js calls WebHost, which uses a GameSession from BrowserLauncher.CreateSession; the session starts, ticks and ends the game loop.
  main["main.js"] --> host["WebHost.Start/Frame/Outcome/Stop <br/> (Hosts/web/Program.cs, [JSExport])"]
  host --> session["GameSession from <br/> BrowserLauncher.CreateSession(GameEntry.Configure, page)"]
  session --> start["Start"] --> create["new game + <br/> new SdlPlatform"] --> loopStart["GameLoop.Start"]
  session --> tick["Tick"] --> loopTick["GameLoop.Tick <br/> (one per <br/> requestAnimationFrame)"]
  session --> stop["end"] --> finish["GameLoop.Finish"] --> disposed["platform disposed"]
```

`GameEntry` is generated at build time from the game's entry in the browser build configuration: `GameEntry.Configure`
calls the game's own `Configure` entry point, which
`microengine` finds in the built game; `BrowserLauncher.CreateSession(GameEntry.Configure, page)` composes each run
with it through `GameHost`, and `Start` takes a `LaunchRequest` (the script, when there is one), decided by the same
rules as a desktop `--script` run.

### Tests

```mermaid
flowchart TB
  accTitle: Test call flow
  accDescr: A test creates the game, initializes it with a HeadlessPlatform and steps it, or runs it with GameRunner.Run.
  test["test"] --> create["new MyGame(tempDir)"] --> init["game.InitializeForTest( <br/> new HeadlessPlatform())"] --> step["game.StepForTest() <br/> (InputMap.Sample + one fixed step)"]
  test -- or --> run["GameRunner.Run(game, <br/> new HeadlessPlatform(), <br/> new RunOptions { <br/> Script = ... })"]
```

## Where a change belongs

| Change | Place |
| --- | --- |
| A rule specific to one genre or game | `games/<Name>` |
| Something genre-neutral, or needed by two games | `src/MicroEngine` (with tests in `tests/MicroEngine.Tests`) |
| Anything that touches raylib | `src/MicroEngine.Raylib` |
| Anything that touches the browser | `src/MicroEngine.Sdl` or `web/` |
| A new windowing or audio library | A new `IPlatform` implementation; no game changes |
| A significant architectural change | Also a recorded design decision |

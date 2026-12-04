using MicroEngine.Audio;
using MicroEngine.Graphics;
using MicroEngine.Input;
using MicroEngine.Kernel;
using MicroEngine.Localization;
using MicroEngine.Platform;
using MicroEngine.Scenes;
using MicroEngine.UI;

namespace MicroEngine.Core;

/// <summary>
/// Base class for a game. Subclasses declare <see cref="Settings"/>, build content in
/// <see cref="Load"/> and push the first scene. The runner owns the loop.
/// </summary>
/// <remarks>
/// The engine services (<see cref="Graphics"/>, <see cref="Audio"/>, <see cref="Input"/>, <see cref="Scenes"/>,
/// <see cref="Font"/>) exist from <see cref="Load"/> on; reading them in the constructor fails. The simulation advances in
/// fixed steps of <c>1 / UpdateRate</c> seconds; drawing happens once per frame.
/// <para>
/// A game is an engine module (<see cref="IEngineModule"/>): its services are registered in the engine's
/// <see cref="Services"/> and its per-frame work runs as named systems of the frame <see cref="Schedule"/>. Override
/// <see cref="Configure"/> to add systems, replace services or change the <see cref="Kernel.TimeSettings"/>.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// public sealed class MyGame : Game
/// {
///     public override GameSettings Settings { get; } = new("My Game", 320, 180);
///
///     protected override void Load() => Scenes.Push(new TitleScene());
/// }
/// </code>
/// </example>
public abstract class Game : IEngineModule, IStateHashed
{
    private IPlatform? _platform;
    private Engine? _engine;

    /// <summary>The title, virtual canvas size, window scale, update rate and background colour of the game. Read once when the game starts; keep it constant.</summary>
    public abstract GameSettings Settings { get; }
    /// <summary>Creates textures from images (<see cref="PixelImage"/>, atlases, fonts). Available from <see cref="Load"/> on; throws <see cref="InvalidOperationException"/> before.</summary>
    public IGraphicsDevice Graphics => Platform.Graphics;
    /// <summary>The mixer that loads and plays sound effects and music. Created before <see cref="Load"/>.</summary>
    public AudioMixer Audio { get; private set; } = null!;
    /// <summary>
    /// The input actions of player 1, built by <see cref="CreateInput"/> before <see cref="Load"/> and sampled once per
    /// update. With no setup player 1 owns every device, so a single-player game reads only this.
    /// </summary>
    public InputMap Input { get; private set; } = null!;
    /// <summary>
    /// The engine's input (<see cref="Input.InputSystem"/>): the local players (<see cref="InputSystem.Players"/>;
    /// player 1's map is <see cref="Input"/>), the devices and their events, the input layers events pass through before
    /// gameplay (<see cref="InputSystem.Layers"/>; the on-screen controls are one), this update's events no layer took
    /// (<see cref="InputSystem.Events"/>) and the text channel (<see cref="InputSystem.Text"/>). Created before
    /// <see cref="Load"/>.
    /// </summary>
    public InputSystem InputSystem { get; private set; } = null!;
    /// <summary>
    /// The on-screen touch controls (<see cref="CreateTouchLayout"/>), available from <see cref="Configure"/> on. They are
    /// an opt-in module: active, drawn and read on a touch-first screen (<see cref="ITouchScreen.TouchFirst"/>: phones,
    /// tablets, touch-only browsers) or once the game sets their <see cref="VirtualControls.Layout"/> (in
    /// <see cref="Configure"/>, <see cref="Load"/> or a scene), on any platform with a touch screen; otherwise inactive,
    /// with no frame system, input layer, action source or overlay (<see cref="VirtualControls.IsActive"/>). Controls
    /// activated after the engine was built join the game at the start of the next frame.
    /// </summary>
    public VirtualControls Touch { get; private set; } = null!;
    /// <summary>
    /// How to name each action to the player on the device in use (<c>Prompts.Format("Press {confirm}")</c>), from the
    /// bindings of <see cref="Input"/> and the controls of <see cref="Touch"/>. Created with them, before <see cref="Load"/>.
    /// </summary>
    public ActionPrompts Prompts { get; private set; } = null!;
    /// <summary>
    /// The game's texts and language (<see cref="GameLocalization"/>): string tables loaded from the content
    /// (<c>Localization.Load("text")</c>), the text of a key in the language in use
    /// (<c>Localization.Format("hud.gems", ("count", 3))</c>), the language and its change at any time, and the variant
    /// of an asset for it (<c>Localization.Path("ui/title.png")</c>). Widgets holding a
    /// <see cref="LocalizedText"/> and the names in <see cref="Prompts"/> follow it. A game that loads no table pays
    /// nothing for it. Created before <see cref="Load"/>.
    /// </summary>
    public GameLocalization Localization { get; private set; } = null!;
    /// <summary>The scene stack. Push the first scene from <see cref="Load"/>.</summary>
    public SceneManager Scenes { get; private set; } = null!;
    /// <summary>
    /// The world view and the UI view, and the mapping between window pixels, canvas pixels and UI units, with the
    /// pointer in each (<see cref="GameViews"/>).
    /// </summary>
    public GameViews Views => _views ??= new GameViews(this);
    private GameViews? _views;

    private SceneUiLayer? _uiLayer;

    /// <summary>
    /// A scene's widgets (<see cref="Scene.Widgets"/>): actions from <see cref="Input"/> under its names, typing through the
    /// text channel, the platform's clipboard, the game's font, the pointer mapped into UI units by <see cref="Views"/>. The first one adds the
    /// layer that gives the top scene's widgets their input, above every other layer.
    /// </summary>
    internal UI.UiRoot CreateUi()
    {
        if (_uiLayer is null)
        {
            _uiLayer = new SceneUiLayer(this);
            InputSystem.Layers.Add(_uiLayer, InputLayerOrder.UI);
        }
        var root = new UI.UiRoot(Input, InputSystem.Text)
        {
            Clipboard = TryGetCapability(out IClipboard? clipboard) ? clipboard : null,
            Font = Font,
            Localization = Localization,
        };
        // A root lives in the UI view or, when the scene says so (UiSpace.Canvas), in the canvas: its size and the
        // pointer are then the canvas's, and the scene draws it from its own Draw instead of the engine in the UI view.
        root.PointerToUi = p => root.Space == UI.UiSpace.Canvas ? p : Views.CanvasToUi(p);
        root.UiToCanvas = p => root.Space == UI.UiSpace.Canvas ? p : Views.UiToCanvas(p);
        root.UiViewToRoot = p => root.Space == UI.UiSpace.Canvas ? Views.UiToCanvas(p) : p;
        root.ViewSize = space => space == UI.UiSpace.Canvas ? Views.CanvasSize : Views.UiSize;
        root.InterfacePass = () => _drawingInterfaces;
        return root;
    }

    /// <summary>Whether the scenes' interfaces are being drawn (the UI view, or the canvas where the platform has no UI view).</summary>
    private bool _drawingInterfaces;

    /// <summary>The UI input layer: what reaches it goes to the widgets of the scene on top, when it has any.</summary>
    private sealed class SceneUiLayer(Game game) : IInputLayer
    {
        // The game's own widgets are above every scene: they are offered the event first.
        public bool Handle(in InputEvent e) =>
            (game._overlay is { } overlay && overlay.Handle(e)) || (game.Scenes.Current?.UiOrNull is { } ui && ui.Handle(e));
    }

    private UI.UiRoot? _overlay;

    /// <summary>Whether a point of the UI view lies on a widget of the game's own that takes the pointer.</summary>
    internal bool OverlayContains(System.Numerics.Vector2 uiPoint) => _overlay?.Contains(uiPoint) ?? false;

    /// <summary>
    /// The game's own widgets (<see cref="UI.UiRoot"/>), above every scene: what belongs to the game rather than to
    /// one scene and stays while scenes change, such as an unlock banner, a notice, a saving mark or a mute button.
    /// Created the first time it is read, from <see cref="Load"/> on; set its <see cref="UI.UiRoot.Content"/> (a
    /// <see cref="UI.Layer"/> places several things) and the engine does the rest:
    /// <list type="bullet">
    /// <item>It is drawn after every scene and their transition: in the UI view over the scenes' interfaces, or, with
    /// <see cref="UI.UiSpace.Canvas"/>, in the canvas after <see cref="DrawAboveScenes"/>. On the canvas it goes
    /// through the game's <see cref="PostProcess"/> and not through a scene's own chain (which ends with the scene);
    /// in either space it goes through <see cref="ScreenPostProcess"/>.</item>
    /// <item>It is updated once per update with the step's length, after the scenes and the systems the game added
    /// to <see cref="FramePhase.FixedUpdate"/> and before the ones it added to <see cref="FramePhase.PostFixed"/>:
    /// what a scene or a fixed system did shows in that update's frame, and what a <c>PostFixed</c> system does (an
    /// unlock raised there) is first advanced in the next update. It goes on while scenes change, pause or are
    /// replaced.</item>
    /// <item>Its widgets take the pointer before any scene's (a press on one never reaches a scene), and the pointer
    /// over them is on the UI (<see cref="GameViews.PointerOnUi"/>).</item>
    /// <item>It takes no focus by itself (<see cref="UI.UiRoot.AutoFocus"/> is off), so the keyboard and the gamepad
    /// stay with the scenes. Because it is updated after them, an action it acted on was already read by the scenes:
    /// a screen that takes the keyboard is a scene.</item>
    /// <item>Its widgets' state is part of the state hash (section <c>engine.overlay</c>).</item>
    /// </list>
    /// A game that never reads it has no overlay and pays nothing.
    /// </summary>
    /// <exception cref="InvalidOperationException">The game has not started (read from its constructor or from <see cref="Configure"/>).</exception>
    public UI.UiRoot Overlay
    {
        get
        {
            if (_overlay is not null) return _overlay;
            _ = Engine;
            var root = CreateUi();
            root.AutoFocus = false;
            return _overlay = root;
        }
    }
    /// <summary>
    /// The game's content files: textures, atlases and fonts loaded from <c>Content/</c>, shared and released by the
    /// engine (<see cref="AssetCache"/>). Created before <see cref="Load"/>; everything it loaded is disposed after
    /// <see cref="Unload"/>.
    /// </summary>
    public AssetCache Assets { get; private set; } = null!;
    /// <summary>
    /// A content folder of the game's own for <see cref="Assets"/>, which then wins over the composition's content. Null
    /// (the default) reads the content the composition names (<see cref="Hosting.HostBuilder.Content"/>: a macOS bundle's
    /// resources, a phone's unpacked files, a zip archive), or else the <c>Content</c> folder next to the executable
    /// (<see cref="ContentFolder.DefaultRoot"/>). Tests override it to point at the game's sources.
    /// </summary>
    protected virtual string? ContentRoot => null;
    /// <summary>The built-in pixel font, created before <see cref="Load"/> and disposed by the engine when the game shuts down.</summary>
    public BitmapFont Font { get; private set; } = null!;
    /// <summary>Seconds of simulated time since start.</summary>
    public float Time { get; private set; }
    /// <summary>Number of fixed updates simulated since start (0 during <see cref="Load"/>).</summary>
    public long UpdateCount { get; private set; }
    /// <summary>
    /// How far the frame being drawn is between the last update and the next one, from 0 to 1: the part of a step of
    /// real time that has passed but not been simulated yet. Updates run at a fixed rate and frames at the display's, so
    /// on a display whose rate is not a multiple of <see cref="GameSettings.UpdateRate"/> (75, 100, 144 Hz...) some
    /// frames show no new update; drawing moving things at
    /// <c>Vector2.Lerp(previousPosition, position, FrameBlend)</c> makes their motion even (drawn up to one update behind,
    /// like every interpolating loop). Always 1 when time advances one step per frame (headless, scripted runs), so
    /// captures show exactly the last update.
    /// </summary>
    public float FrameBlend { get; internal set; }
    /// <summary>
    /// The screen while the game runs: displays, VSync, frame limit, window mode, and the graphics API and GPU in use
    /// (<see cref="GraphicsSettings"/> for the options it starts with). Available from <c>Load</c>.
    /// </summary>
    public GameScreen Screen { get; private set; } = null!;
    /// <summary>
    /// Deterministic per-run randomness, seeded by the launcher (<see cref="RunOptions.Seed"/>): a
    /// <see cref="SeededRandom"/>, which draws exactly what <c>new Random(seed)</c> draws and whose state is part of the
    /// per-step state hash (<see cref="ComputeStateHash"/>).
    /// </summary>
    public Random Random { get; private set; } = new(1);
    private Func<Physics.IPhysicsWorld2D> _physicsBackend = static () => new Physics.Tiles.TilePhysicsWorld2D();
    /// <summary>
    /// Makes the physics world of each scene that uses physics (<see cref="Scenes.Scene.Physics"/>): the tile backend by
    /// default. The one place a game names another backend, for example
    /// <c>PhysicsBackend = () =&gt; new Box2DPhysicsWorld2D(options)</c> in its constructor or <c>Load</c>.
    /// </summary>
    public Func<Physics.IPhysicsWorld2D> PhysicsBackend
    {
        get => _physicsBackend;
        set => _physicsBackend = value ?? throw new ArgumentNullException(nameof(value));
    }
    /// <summary>True after <see cref="Quit"/>; the loop stops at the end of the current frame.</summary>
    public bool QuitRequested { get; private set; }
    /// <summary>Width of the virtual canvas in pixels (<see cref="GameSettings.VirtualWidth"/>).</summary>
    public int Width => Settings.VirtualWidth;
    /// <summary>Height of the virtual canvas in pixels (<see cref="GameSettings.VirtualHeight"/>).</summary>
    public int Height => Settings.VirtualHeight;
    /// <summary>
    /// A camera the size of the canvas whose defaults follow the game's presentation
    /// (<see cref="GameSettings.Presentation"/>): snapped to whole pixels for pixel art, smooth for
    /// high-resolution 2D.
    /// </summary>
    public Camera2D CreateCamera() => new(Width, Height, Settings.Presentation);
    /// <summary>
    /// The game's saves: one <see cref="SaveStore"/> for its slots (progress, settings, achievements, key bindings),
    /// created the first time it is used (<see cref="CreateSaves"/>). Where it keeps them is decided for the run, in
    /// this order: the medium the run names (<see cref="RunOptions.Saves"/>, the launcher's <c>--saves DIR</c>); the
    /// medium of the host's composition (<see cref="Hosting.HostBuilder.Storage"/>); a store of the run's own, in
    /// memory and empty at start (<see cref="MemorySaveStorage"/>), when nobody plays the run: it has a script, ends by
    /// itself after a number of updates, advances in deterministic time or has no window (the headless platform), as
    /// scripted runs, checks and tests do; else the platform's default medium:
    /// files in the user's data folder, the page's localStorage in browsers. So a scripted run never reads or writes the
    /// player's saves, and two of them start from the same state. Use it from <see cref="Configure"/>,
    /// <see cref="Load"/> or later, not from the game's constructor: the run hands over its medium when it starts.
    /// </summary>
    /// <example>
    /// <code>
    /// protected override void Load()
    /// {
    ///     _progress = Saves.Load("progress", ProgressSchema).Value ?? new Progress();
    /// }
    /// </code>
    /// </example>
    public SaveStore Saves => _saves ??= CreateSaves() ?? throw new InvalidOperationException("CreateSaves returned null.");
    private SaveStore? _saves;
    private Func<string, IStorage>? _hostStorage;
    private IStorage? _runStorage;
    private bool _savesOnDefault;
    private string? _saveId;

    /// <summary>
    /// The id the game's saves are kept under: it names the save folder and the browser's key prefix. By default the
    /// application id of the game's project (<see cref="AppIdentity.Id"/>), else the title as a folder name. A game
    /// that changes its application id after release overrides it with the old one, so its players keep their saves.
    /// </summary>
    protected virtual string SaveId => _saveId ??= DefaultSaveId(AppIdentity.Of(this)?.Id, Settings.Title);

    /// <summary>The application id when the project declares one, else the title as a folder name.</summary>
    internal static string DefaultSaveId(string? applicationId, string title) => applicationId ?? FolderName(title);

    /// <summary>
    /// Creates <see cref="Saves"/>, once. By default a store for <see cref="SaveId"/> on the medium of the run
    /// (<see cref="Saves"/> says which), else on the platform's default
    /// (<see cref="SaveStore.DefaultStorage(string)"/>). Override it to build the store by hand, for a game that must
    /// keep its saves in one place whatever the run says (<c>new SaveStore(storage)</c>): a store built here is the
    /// game's own, and neither <c>--saves</c> nor a scripted run's own store reaches it.
    /// </summary>
    protected virtual SaveStore CreateSaves()
    {
        if (_runStorage is { } run) return new(run);
        if (_hostStorage?.Invoke(SaveId) is { } composed) return new(composed);
        _savesOnDefault = true;
        return new(SaveStore.DefaultStorage(SaveId));
    }

    /// <summary>
    /// The run reaches the game before its engine is composed: <paramref name="saves"/> (the run's own medium) or, for a
    /// run nobody plays and a composition that names no medium, a store in memory becomes the medium of
    /// <see cref="Saves"/>.
    /// </summary>
    private void AttachRun(IStorage? saves, bool unattended)
    {
        var medium = saves ?? (unattended && _hostStorage is null ? new MemorySaveStorage() : null);
        if (medium is null) return;
        if (_saves is not null)
        {
            // A store the game built by hand (CreateSaves) or on its composition's medium stays; one that fell back to
            // the platform's default before the run began would be the player's saves.
            if (_savesOnDefault)
                throw new InvalidOperationException("The game used Saves before its run began (in its constructor, or before it was initialized), so they are the player's saves in the platform's default folder and not the ones this run keeps (a scripted, deterministic or test run has a store of its own; --saves and RunOptions.Saves name one). Use Saves from Configure, Load or later.");
            return;
        }
        _runStorage = medium;
    }

    /// <summary>
    /// The host's composition reaches a game it created: its save medium becomes the medium of <see cref="Saves"/>.
    /// </summary>
    internal void AttachHost(Hosting.HostBuilder host)
    {
        if (HostBuilderExtensions.RunStorage(host) is not { } storage || ReferenceEquals(storage, _hostStorage)) return;
        if (_saves is not null)
            throw new InvalidOperationException("The game used Saves in its constructor, before the host could hand over the save medium of this launch (the composition's HostBuilder.Storage, the folder of --saves, or the store of its own a scripted, headless or --frames run keeps), so its saves would not be kept there. Use Saves from Configure, Load or later; declare achievements from Configure.");
        _hostStorage = storage;
    }

    /// <summary>A title as a folder name on every system: what a file name cannot hold becomes "_".</summary>
    private static string FolderName(string title)
    {
        var name = string.Create(title.Length, title, static (span, text) =>
        {
            for (int i = 0; i < span.Length; i++)
                span[i] = text[i] < ' ' || text[i] is '/' or '\\' or ':' or '*' or '?' or '"' or '<' or '>' or '|' ? '_' : text[i];
        }).Trim(' ', '.');
        return name.Length == 0 ? "game" : name;
    }

    private AchievementTracker? _achievements;
    /// <summary>The game's achievements; available after <see cref="TrackAchievements"/>.</summary>
    public AchievementTracker Achievements => _achievements ?? throw new InvalidOperationException("Achievements are off: call TrackAchievements from the game's constructor or Configure.");
    /// <summary>Whether <see cref="TrackAchievements"/> was called, so <see cref="Achievements"/> can be read without throwing.</summary>
    public bool HasAchievements => _achievements is not null;
    /// <summary>The platform running the game (window, audio, input). Throws <see cref="InvalidOperationException"/> before the game starts.</summary>
    protected IPlatform Platform => _platform ?? throw new InvalidOperationException("Game is not running.");
    internal Engine Engine => _engine ?? throw new InvalidOperationException("Game is not running.");
    /// <summary>The engine once the game started (also after it shut down); null before.</summary>
    internal Engine? EngineOrNull => _engine;
    /// <summary>
    /// The engine's services: every built-in service (<see cref="InputMap"/>, <see cref="AudioMixer"/>,
    /// <see cref="SceneManager"/>, <see cref="AssetCache"/>, <see cref="GameLocalization"/>, <see cref="VirtualControls"/>, <see cref="ActionPrompts"/>,
    /// <see cref="BitmapFont"/>, <see cref="GameScreen"/>, <see cref="IPlatform"/>, <see cref="System.Random"/>, this
    /// game) and those the game's <see cref="Configure"/> registered, found by the type they were registered as.
    /// Available from <see cref="Load"/> on.
    /// </summary>
    public ServiceRegistry Services => Engine.Services;
    /// <summary>The frame's systems by phase, the built-in ones named <c>engine.*</c>; fixed once the game starts.</summary>
    public FrameSchedule Schedule => Engine.Schedule;
    /// <summary>Engine events: suspension, resumption, quit requests (with veto) and, where the platform reports them, resizing and focus.</summary>
    public IEngineLifecycle Lifecycle => Engine.Lifecycle;
    /// <summary>Where the engine's diagnostics go (the <see cref="ILog"/> service; standard error by default).</summary>
    public ILog Log => Engine.Log;
    /// <summary>The time policy of the run: fixed rate, catch-up limits and whether time follows the wall clock or advances one step per frame.</summary>
    public TimeSettings TimeSettings => Engine.Time;
    /// <summary>The time of the frame being run (<see cref="FrameContext"/>): its delta, the fixed step, the blend and the frame number.</summary>
    public FrameContext Frame => Engine.Clock.Context;
    private GameDiagnostics? _diagnostics;
    /// <summary>
    /// The live measurements of the run: the last frame's times, allocations, graphics work and audio voices, and the time
    /// of each frame system. Off until <see cref="GameDiagnostics.Enabled"/> is set or a tool listens to the engine's meter.
    /// </summary>
    public GameDiagnostics Diagnostics => _diagnostics ??= new GameDiagnostics(this);
    /// <summary>What the platform reported before the engine existed; replayed into <see cref="Log"/> when the game starts.</summary>
    internal StartupLog StartupLog { get; } = new();
    private DebugDraw? _debugDraw;
    /// <summary>
    /// Lines, shapes, text and physics worlds any code can ask to see, drawn above the scenes at the end of the frame
    /// (<see cref="Core.DebugDraw"/>). Calls do nothing until <see cref="Core.DebugDraw.Enabled"/> is set.
    /// </summary>
    public DebugDraw DebugDraw => _debugDraw ??= new DebugDraw(this);

    /// <summary>
    /// An optional feature, if there is one: one the engine declared (<see cref="EngineBuilder.Capabilities"/>), else one
    /// the platform offers (<see cref="IPlatformHost.TryGetCapability{T}"/>: its <see cref="ITouchScreen"/>, its
    /// <see cref="IDisplayControl"/>, its <see cref="IPlatformDiagnostics"/>...). False before the game starts.
    /// </summary>
    public bool TryGetCapability<T>([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out T? capability) where T : class
    {
        if (_engine is { } engine && engine.TryGetCapability(out capability)) return true;
        if (_platform is { } platform) return platform.TryGetCapability(out capability);
        capability = null;
        return false;
    }

    /// <summary>
    /// Called once when the game starts, after the built-in services and systems were registered and before
    /// <see cref="Load"/>: add frame systems (<c>builder.Schedule.Add</c>), register or replace services
    /// (<c>builder.Services</c>), edit settings such as <see cref="Kernel.TimeSettings"/> (<c>builder.Configure</c>) and
    /// subscribe to <c>builder.Lifecycle</c>. A run's own choices (<see cref="RunOptions.TimeMode"/>) are applied after
    /// it. The default does nothing.
    /// </summary>
    public virtual void Configure(EngineBuilder builder) { }

    /// <summary>Called once after the platform exists. Create atlases, sounds and push the first scene.</summary>
    protected abstract void Load();
    /// <summary>Called once before the platform is disposed.</summary>
    protected virtual void Unload() { }
    /// <summary>Called when the platform suspends the game (sent to the background), after music paused and achievements were saved.</summary>
    protected virtual void OnSuspended() { }
    /// <summary>Called when a suspended game comes back, before its next update.</summary>
    protected virtual void OnResumed() { }
    /// <summary>Override to change bindings; the default suits most games.</summary>
    protected virtual InputMap CreateInput() => InputMap.CreateDefault();
    /// <summary>
    /// Override to choose the on-screen controls for touch screens: which d-pad, joystick and buttons press which actions,
    /// and where. The default (<see cref="TouchLayout.CreateDefault"/>) matches <see cref="InputMap.CreateDefault"/> and is
    /// used on touch-first screens only. A layout of the game's own, returned without calling the base method, is the
    /// game setting a layout: it activates the controls on any platform with a touch screen (<see cref="Touch"/>).
    /// </summary>
    protected virtual TouchLayout CreateTouchLayout()
    {
        _touchLayoutDeclared = false;
        return TouchLayout.CreateDefault(_inputNames);
    }

    private ActionNames? _inputNames; // the names of the map CreateInput built, for the default touch layout
    private bool _touchLayoutDeclared; // CreateTouchLayout returned the game's own layout

    /// <summary>Asks the loop to stop. The current frame finishes, then every scene exits and <see cref="Unload"/> runs.</summary>
    public void Quit() => QuitRequested = true;

    /// <summary>
    /// Turns achievements on: call it from the game's constructor or from <see cref="Configure"/>, before the engine is
    /// composed. It adds the achievements module (an <see cref="AchievementTracker"/> service over
    /// <paramref name="catalog"/> and the <c>engine.achievements</c> system that writes progress) and the saves module
    /// when the game has none. Progress persists in the "achievements" slot of <paramref name="store"/>: the game's own
    /// saves (<see cref="Saves"/>) when it is null, which is the usual call from <see cref="Configure"/>
    /// (<c>TrackAchievements(catalog)</c>); the constructor is too early for <see cref="Saves"/>. Report progress
    /// through <see cref="Achievements"/>. The game shows unlocks its own way: subscribe to
    /// <see cref="AchievementTracker.Unlocked"/> on <see cref="Achievements"/>, and draw a banner above every scene from
    /// <see cref="DrawAboveScenes"/>. A game that never calls it has no achievement service, system or file.
    /// </summary>
    /// <exception cref="InvalidOperationException">The engine was already composed (called from <see cref="Load"/> or later).</exception>
    protected AchievementTracker TrackAchievements(IEnumerable<Achievement> catalog, SaveStore? store = null)
    {
        if (_engine is not null)
            throw new InvalidOperationException("Achievements are declared before the engine is composed: call TrackAchievements from the game's constructor or from Configure, not from Load.");
        store ??= Saves;
        _achievements = new AchievementTracker(catalog, store);
        _achievementStore = store;
        return _achievements;
    }

    private SaveStore? _achievementStore;

    /// <summary>The modules of what the game declared: saves and achievements when it called <see cref="TrackAchievements"/>.</summary>
    private void AddDeclaredModules(EngineBuilder builder)
    {
        if (_achievements is not { } tracker) return;
        if (!builder.HasModule<Saves.SavesModule>() && !builder.Services.Contains<SaveStore>()) builder.Add(new Saves.SavesModule(_achievementStore!));
        builder.Add(new Achievements.AchievementsModule(tracker));
    }

    /// <summary>
    /// Composes the engine (the built-in services and systems, then <see cref="Configure"/>, then
    /// <paramref name="host"/>'s additions and the run's <paramref name="mode"/>), resolves the services from it and runs
    /// <see cref="Load"/>.
    /// </summary>
    internal void Initialize(IPlatform platform, int seed, GraphicsSettings graphics, TimeMode? mode = null, Action<EngineBuilder>? host = null, IStorage? saves = null, bool unattended = false)
    {
        _platform = platform;
        // A preset the composition states (the headless platform's: deterministic) comes first; the game's Configure and the
        // run's choice win over it.
        platform.TryGetCapability<RunPreset>(out var preset);
        // Nobody plays a run with a script or an end of its own (the loop says so), in deterministic time (as the run or
        // the platform's preset says, before the game's own Configure) or without a window: it keeps its saves to itself,
        // and writes numbers the same on every machine.
        _unattended = unattended || preset is { Unattended: true } || (mode ?? preset?.TimeMode) == TimeMode.Deterministic;
        EnterRunCulture();
        try { Compose(platform, preset, seed, graphics, mode, host, saves); }
        catch
        {
            ExitRunCulture();
            throw;
        }
    }

    private bool _unattended;
    private System.Globalization.CultureInfo? _playerCulture;

    /// <summary>
    /// In a run nobody plays, makes the invariant culture the formatting culture of the game's thread, so numbers and
    /// dates the game formats (<c>$"{seconds:0.0}"</c>) are the same text on every machine; a run somebody plays keeps
    /// the player's culture. Entered once, before the game loads, and left when the game shuts down
    /// (<see cref="ExitRunCulture"/>): changing a thread's culture allocates, so it is not done every frame. The
    /// interface culture is left alone: where a platform names no language, the game's localization reads it.
    /// </summary>
    internal void EnterRunCulture()
    {
        if (!_unattended || _playerCulture is not null) return;
        _playerCulture = System.Globalization.CultureInfo.CurrentCulture;
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
    }

    /// <summary>Gives the thread the culture it had before <see cref="EnterRunCulture"/>; does nothing when it was not entered.</summary>
    internal void ExitRunCulture()
    {
        if (_playerCulture is not { } culture) return;
        System.Globalization.CultureInfo.CurrentCulture = culture;
        _playerCulture = null;
    }

    private void Compose(IPlatform platform, RunPreset? preset, int seed, GraphicsSettings graphics, TimeMode? mode, Action<EngineBuilder>? host, IStorage? saves)
    {
        var builder = new EngineBuilder();
        AttachRun(saves, _unattended);
        builder.Configure<TimeSettings>(time => time with { FixedRate = Settings.UpdateRate, Mode = preset?.TimeMode ?? time.Mode });
        builder.Add(new GameModule(this, platform, seed, graphics));
        builder.Add(this);
        AddDeclaredModules(builder);
        // A layout set in Configure activates the on-screen controls on any screen.
        if (Touch.IsActive && !_touchScheduled) AddTouchControls(builder, builder.Services.Get<InputMap>(), builder.Services.Get<InputSystem>());
        host?.Invoke(builder);
        if (mode is { } chosen) builder.Configure<TimeSettings>(time => time with { Mode = chosen });
        var engine = _engine = builder.Build();
        var services = engine.Services;
        Screen = services.Get<GameScreen>();
        Random = services.Get<Random>();
        Input = services.Get<InputMap>();
        InputSystem = services.Get<InputSystem>();
        Touch = services.Get<VirtualControls>();
        Prompts = services.Get<ActionPrompts>();
        Assets = services.Get<AssetCache>();
        Assets.Log = engine.Log;
        Localization = services.Get<GameLocalization>();
        StartupLog.Attach(engine.Log);
        Audio = services.Get<AudioMixer>();
        Audio.Log = engine.Log;
        // Deterministic runs keep audio state on the simulation's timeline only (songs render when waited for, sounds
        // never re-anchor to the device), so two runs hash and sound the same.
        Audio.Deterministic = engine.Time.Mode == TimeMode.Deterministic;
        Font = services.Get<BitmapFont>();
        Scenes = services.Get<SceneManager>();
        Load();
        Scenes.ApplyPending();
        engine.Lifecycle.RaiseStarted();
    }

    /// <summary>
    /// The game's built-in services and frame systems, registered before the game's own <see cref="Configure"/>. The
    /// services are created in the order the engine always created them; the systems keep the order of a step.
    /// </summary>
    private sealed class GameModule(Game game, IPlatform platform, int seed, GraphicsSettings graphics) : IEngineModule
    {
        public void Configure(EngineBuilder builder)
        {
            var services = builder.Services;
            services.Add(game);
            services.Add(platform);
            services.Add(new GameScreen(platform, graphics));
            services.Add<Random>(new SeededRandom(seed));
            var input = game.CreateInput();
            // The full-screen toggle is the engine's own action: a map that never mentions it gets F11 and Alt+Enter; one
            // that unbound or rebound it keeps its choice.
            if (input.GetBindings(input.Names.Fullscreen) is null) input.BindFullscreenDefaults();
            game._inputNames = input.Names;
            // The on-screen controls exist from here on (Configure may set their layout) but stay inactive, costing
            // nothing, until the game sets a layout or the screen is touch-first (AddTouchControls, RouteInput).
            game._touchLayoutDeclared = true;
            var touch = game.Touch = new VirtualControls(game.CreateTouchLayout());
            if (game._touchLayoutDeclared) touch.Activate();
            var system = CreateInputSystem(platform, input);
            services.Add(input);
            services.Add(system);
            services.Add(system.Players);
            services.Add(touch);
            // Keys are named as the player's layout prints them where the platform knows the layout.
            services.Add(new ActionPrompts(input, touch) { KeyLabels = system.KeyLabels });
            // Optional features are found by query, never by casting the platform.
            platform.TryGetCapability<ITouchScreen>(out var screen);
            game._touchScreen = screen;
            platform.Graphics.DefaultFilter = game.Settings.DefaultTextureFilter;
            services.Add(new AssetCache(platform.Graphics, game.ContentRoot));
            // The game's texts: prompts name keys and controls from its tables ("prompt.Space") and follow its language.
            var localization = new GameLocalization(game);
            var prompts = services.Get<ActionPrompts>();
            prompts.Names = name => localization.HasTables ? localization.TextOrNull(StringTables.PromptPrefix + name) : null;
            localization.Changed += prompts.Invalidate;
            services.Add(localization);
            services.Add(new AudioMixer(platform.Audio));
            services.Add(BitmapFont.CreateDefault(platform.Graphics));
            services.Add(new SceneManager(game));

            var schedule = builder.Schedule;
            schedule.Add(FramePhase.BeginFrame, "engine.assets", _ => game.Assets.Update());
            schedule.Add(FramePhase.Input, "engine.input.events", frame => game.RouteInput(screen, (float)frame.Delta));
            // A touch-first screen or a layout of the game's own activates the controls now, so their system keeps its place.
            if (touch.IsActive || screen is { TouchFirst: true }) game.AddTouchControls(builder, input, system);
            schedule.Add(FramePhase.PreFixed, "engine.input", _ => game.InputSystem.Sample());
            schedule.Add(FramePhase.PreFixed, "engine.fullscreen", _ =>
            {
                if (game.Input.Pressed(game.Input.Names.Fullscreen)) game.Screen.ToggleFullscreen();
            });
            schedule.Add(FramePhase.FixedUpdate, "engine.time", step =>
            {
                game.Time += (float)step.FixedDelta;
                game.UpdateCount++;
            });
            schedule.Add(FramePhase.FixedUpdate, "engine.scenes", step => game.Scenes.Update((float)step.FixedDelta));
            schedule.Add(FramePhase.PostFixed, "engine.audio", step => game.Audio.Update((float)step.FixedDelta));
            schedule.Add(FramePhase.PostFixed, "engine.input.end", step =>
            {
                // The game's own widgets: after the scenes and the game's FixedUpdate systems, before the update's
                // input ends (and so before the PostFixed systems the game added, which come after the engine's).
                game._overlay?.Update((float)step.FixedDelta);
                game.InputSystem.EndUpdate();
                // A touch tap shorter than a frame is down in one update only, as a key tap is.
                if (game._touchWired) game.Touch.EndUpdate();
            });
            // From the first update on, a load can show as a hitch: the cache reports slow ones.
            schedule.Add(FramePhase.PostFixed, "engine.assets.playing", _ => game.Assets.Playing = true);
            schedule.Add(FramePhase.Render, "engine.render", _ => game.Render(platform.BeginFrame()));
            schedule.Add(FramePhase.Present, "engine.present", _ => platform.EndFrame());
            // Audio work of the host frame, outside the simulation step: songs rendering in slices, music decoded ahead,
            // pumped sinks (browsers).
            schedule.Add(FramePhase.EndFrame, "engine.audio.pump", _ => game.Audio.Pump());
            // The game's own handling comes first, so later handlers see music paused and progress saved.
            builder.Lifecycle.Suspending += game.Suspend;
            builder.Lifecycle.Resumed += game.Resume;
            // A window that loses the focus never hears the releases of what was held.
            builder.Lifecycle.FocusChanged += focused => { if (!focused) game.InputSystem.ReleaseAll(); };
        }
    }

    /// <summary>
    /// The engine's input over <paramref name="platform"/>: its event backend and the optional features it offers when
    /// it has one, otherwise its polled source as one device; a host's extra polled sources as devices of their own.
    /// The on-screen controls join as the touch layer when they activate (<see cref="WireTouch"/>).
    /// </summary>
    private static InputSystem CreateInputSystem(IPlatform platform, InputMap input)
    {
        var system = new InputSystem(input);
        platform.TryGetCapability<IInputBackend>(out var backend);
        platform.TryGetCapability<IKeyLabels>(out var labels);
        platform.TryGetCapability<IGamepadRumble>(out var rumble);
        platform.TryGetCapability<ITextInputControl>(out var text);
        system.Connect(backend, labels, rumble, text);
        var polled = platform.Input;
        if (backend is null) system.AddPolled(polled);
        else if (polled is CompositeInput composite)
        {
            // The backend's own polled view is the same device as its events: only the host's additions are read.
            foreach (var source in composite.Sources)
                if (!ReferenceEquals(source, backend)) system.AddPolled(source);
        }
        else if (!ReferenceEquals(polled, backend)) system.AddPolled(polled);
        return system;
    }

    private ITouchScreen? _touchScreen;
    // Whether the on-screen controls are wired in (source, layer, overlay), and whether engine.touch runs them.
    private bool _touchWired, _touchScheduled;

    /// <summary>
    /// Activates the on-screen controls while the engine is composed: wires them in and schedules <c>engine.touch</c>
    /// right after <c>engine.input.events</c>. Called for a touch-first screen, and after <see cref="Configure"/> when it
    /// set a layout.
    /// </summary>
    private void AddTouchControls(EngineBuilder builder, InputMap input, InputSystem system)
    {
        Touch.Activate();
        WireTouch(input, system);
        builder.Schedule.Add(FramePhase.Input, "engine.touch", frame => UpdateTouch(_touchScreen, (float)frame.Delta), after: "engine.input.events");
        _touchScheduled = true;
    }

    /// <summary>The on-screen controls join the game: an action source of <paramref name="input"/>, the touch layer, the screen's overlay.</summary>
    private void WireTouch(InputMap input, InputSystem system)
    {
        input.AddSource(Touch);
        system.Layers.Add(Touch, InputLayerOrder.TouchControls);
        if (_touchScreen is not null) _touchScreen.Overlay = Touch;
        _touchWired = true;
    }

    private readonly List<TouchEvent> _touches = [];

    /// <summary>
    /// The frame's input routing: the backend's events and those sent by scripts and tests, then the screen's touches
    /// (and scripted touches) as pointers in screen and canvas pixels, all through the input layers to gameplay.
    /// </summary>
    /// <remarks>
    /// The safe point where on-screen controls activated after the engine was built (a layout set in <see cref="Load"/>
    /// or by a scene, or a screen that became touch-first) join the game: at the start of the next frame, before its
    /// input is routed. Those controls are then updated here, at the end of the routing, where <c>engine.touch</c> would
    /// have run them.
    /// </remarks>
    internal void RouteInput(ITouchScreen? screen, float dt = 0)
    {
        if (!_touchWired)
        {
            if (screen is { TouchFirst: true }) Touch.Activate();
            if (Touch.IsActive) WireTouch(Input, InputSystem);
        }
        RouteEvents(screen);
        if (_touchWired && !_touchScheduled) UpdateTouch(screen, dt);
    }

    private void RouteEvents(ITouchScreen? screen)
    {
        if (_touchWired)
        {
            Touch.SetContext(Scenes.Current?.TouchActions);
            Touch.BeginFrame(screen);
        }
        InputSystem.BeginFrame();
        if (screen is null) return;
        _touches.Clear();
        screen.ReadTouches(_touches);
        if (_touchWired) Touch.TakeScripted(_touches);
        if (_touches.Count == 0) return;
        var frame = screen.Overlay?.Frame(screen.Size, screen.SafeArea, Settings.VirtualWidth, Settings.VirtualHeight, Settings.Presentation)
            ?? FrameLayout.Fit(screen.Size, screen.SafeArea, Settings.VirtualWidth, Settings.VirtualHeight, Settings.Presentation);
        foreach (var t in _touches)
        {
            var canvas = FrameLayout.ToCanvas(t.Position, frame, Settings.VirtualWidth, Settings.VirtualHeight);
            var e = t.Phase switch
            {
                TouchPhase.Began => InputEvent.PointerDown(DeviceId.TouchScreen, t.Finger, PointerKind.Touch, canvas),
                TouchPhase.Moved => InputEvent.PointerMove(DeviceId.TouchScreen, t.Finger, PointerKind.Touch, canvas),
                TouchPhase.Ended => InputEvent.PointerUp(DeviceId.TouchScreen, t.Finger, PointerKind.Touch, canvas),
                _ => new InputEvent { Kind = InputEventKind.PointerCancel, Device = DeviceId.TouchScreen, Pointer = t.Finger, PointerKind = PointerKind.Touch, Position = canvas },
            };
            InputSystem.Route(e with { ScreenPosition = t.Position });
        }
    }

    internal void UpdateTouch(ITouchScreen? screen, float dt) => Touch.EndFrame(dt, Input.LastDevice);


    /// <summary>Whether the game is drawing a frame (<see cref="Render"/>): simulation state must not be created now.</summary>
    internal bool Drawing { get; private set; }

    internal void Render(IRenderer renderer)
    {
        Drawing = true;
        try { RenderFrame(renderer); }
        finally { Drawing = false; }
    }

    /// <summary>
    /// The game's post-processing chain for the canvas (<see cref="MicroEngine.Graphics.PostProcess"/>): while it holds an enabled
    /// effect, everything drawn into the canvas (the background, every visible scene, their transition and
    /// <see cref="DrawAboveScenes"/> and an <see cref="Overlay"/> on the canvas) goes through the effects, at the canvas's resolution. Debug drawing and the
    /// interface (the UI view) are drawn after it and are not affected; <see cref="ScreenPostProcess"/> covers them.
    /// Captures of the canvas show the result. The engine releases the chain when the game ends.
    /// </summary>
    public PostProcess PostProcess { get; } = new();

    /// <summary>
    /// The game's post-processing chain for the window (<see cref="MicroEngine.Graphics.PostProcess"/>): while it holds
    /// an enabled effect, the finished frame goes through the effects at the window's resolution, after the canvas was
    /// scaled into the window: the letterbox, the world and the interface (the UI view) over it. Use it for effects that
    /// belong to the screen rather than to the world (a tube's curve and lines, a fade over everything), or that need
    /// the window's pixels. Captures then show the window as it was presented. On a platform without a window stage
    /// (<see cref="IScreenEffects"/>) the chain runs on the canvas instead: over the interface where the interface is
    /// drawn in the canvas, under it otherwise. The engine releases the chain when the game ends.
    /// </summary>
    public PostProcess ScreenPostProcess { get; } = new();

    private void RenderFrame(IRenderer renderer)
    {
        // The window's chain runs in the platform's window stage; without one, around everything drawn into the canvas.
        bool windowStage = TryGetCapability(out IScreenEffects? stage);
        if (windowStage) stage!.ScreenEffects = ScreenPostProcess.IsActive ? ScreenPostProcess : null;
        bool onCanvas = !windowStage && ScreenPostProcess.Begin(renderer, Graphics, Color.Black);
        try { RenderViews(renderer); }
        finally { if (onCanvas) ScreenPostProcess.End(renderer, opaque: true); }
    }

    private void RenderViews(IRenderer renderer)
    {
        // With post-processing the frame is drawn into the chain's picture, which starts as the background.
        bool processed = PostProcess.Begin(renderer, Graphics, Settings.Background);
        if (!processed) renderer.Clear(Settings.Background);
        Scenes.Draw(renderer);
        DrawAboveScenes(renderer);
        if (_overlay is { Space: UI.UiSpace.Canvas } onCanvas) onCanvas.Draw(renderer);
        if (processed) PostProcess.End(renderer, opaque: true);
        _debugDraw?.Flush(renderer, Scenes.Current?.WorldCamera, (float)Frame.Delta);
        // The UI view: at the window's resolution where the platform offers it, else in the canvas over the world.
        // The UI view starts at the first thing drawn in it, so a frame whose scenes draw no interface has none (and is
        // captured as the canvas alone, IViewCapture).
        _drawingInterfaces = true;
        try
        {
            // The game's own widgets come last: over the scenes' interfaces and over their transition.
            var overlay = _overlay is { Space: UI.UiSpace.UiView } ? _overlay : null;
            if (!TryGetCapability(out IScreenView? screen))
            {
                Scenes.DrawUi(renderer);
                overlay?.Draw(renderer);
                return;
            }
            var ui = _uiView.Begin(screen);
            Scenes.DrawUi(ui);
            if (ui.Started) Scenes.DrawTransitionUi(ui);
            overlay?.Draw(ui);
        }
        finally { _drawingInterfaces = false; }
    }

    /// <summary>
    /// Draws above every scene, in the canvas, once the scenes and their transition are drawn and before the scenes'
    /// interfaces: drawing of the game's own that is not widgets, such as a mark in a corner or a pass over the whole
    /// picture. Advance what it shows from a frame system (<c>builder.Schedule.Add</c> in <see cref="Configure"/>).
    /// Widgets that belong to the game (an unlock banner, a notice) go in <see cref="Overlay"/>, which the engine
    /// updates and draws after this. The default draws nothing.
    /// </summary>
    /// <param name="canvas">The canvas renderer, in the game's virtual pixels.</param>
    protected virtual void DrawAboveScenes(IRenderer canvas) { }

    private readonly UiViewRenderer _uiView = new();

    /// <summary>A renderer for the UI view that begins it (<see cref="IScreenView.BeginUi"/>) at its first draw call.</summary>
    private sealed class UiViewRenderer : IRenderer
    {
        private IScreenView _screen = null!;
        private IRenderer? _ui;

        public bool Started => _ui is not null;

        public UiViewRenderer Begin(IScreenView screen)
        {
            (_screen, _ui) = (screen, null);
            return this;
        }

        private IRenderer Ui => _ui ??= _screen.BeginUi();

        // The size in UI units without beginning the view, as the view's renderer computes it.
        public int Width => _ui?.Width ?? (int)MathF.Floor(_screen.ScreenPixels.Width / _screen.UiScale + 1e-4f);
        public int Height => _ui?.Height ?? (int)MathF.Floor(_screen.ScreenPixels.Height / _screen.UiScale + 1e-4f);
        public void Clear(Color color) => Ui.Clear(color);
        public void Draw(Texture texture, RectF source, System.Numerics.Vector2 position, Color tint, in DrawOptions options = default) => Ui.Draw(texture, source, position, tint, options);
        public void DrawStretched(Texture texture, RectF source, RectF destination, Color tint) => Ui.DrawStretched(texture, source, destination, tint);
        public void FillRect(RectF rect, Color color) => Ui.FillRect(rect, color);
        public void FillCircle(System.Numerics.Vector2 center, float radius, Color color) => Ui.FillCircle(center, radius, color);
        public void FillTriangle(System.Numerics.Vector2 a, System.Numerics.Vector2 b, System.Numerics.Vector2 c, Color color) => Ui.FillTriangle(a, b, c, color);
        public void DrawLine(System.Numerics.Vector2 from, System.Numerics.Vector2 to, float thickness, Color color) => Ui.DrawLine(from, to, thickness, color);
        public void PushCamera(Camera2D camera) => Ui.PushCamera(camera);
        public void PopCamera() => Ui.PopCamera();
        public void SetBlendMode(BlendMode mode) => Ui.SetBlendMode(mode);
        public void SetClip(RectF? screenRect) => Ui.SetClip(screenRect);
        public void PushState(in DrawState state) => Ui.PushState(state);
        public void PopState() => Ui.PopState();
        public void PushTarget(RenderTarget2D target) => Ui.PushTarget(target);
        public void PopTarget() => Ui.PopTarget();
    }

    private bool _pausedMusicForSuspension;

    internal void Suspend()
    {
        // Music the game paused itself stays paused after resuming.
        _pausedMusicForSuspension = !Audio.MusicPaused;
        if (_pausedMusicForSuspension) Audio.PauseMusic(true);
        _achievements?.Flush();
        // The system never lifts fingers that were down when the game left, nor keys held when it went away.
        Touch.CancelAll();
        InputSystem.ReleaseAll();
        OnSuspended();
    }

    internal void Resume()
    {
        if (_pausedMusicForSuspension) Audio.PauseMusic(false);
        _pausedMusicForSuspension = false;
        OnResumed();
    }

    internal void Shutdown()
    {
        try
        {
            Scenes.Clear();
            _engine?.Lifecycle.RaiseStopping();
            _achievements?.Flush();
            Unload();
            PostProcess.Dispose();
            ScreenPostProcess.Dispose();
            if (TryGetCapability(out IScreenEffects? stage)) stage.ScreenEffects = null;
            Assets.Dispose();
            Font.Dispose();
        }
        // The run is over: the thread has the culture it had before the game loaded.
        finally { ExitRunCulture(); }
    }

    /// <summary>
    /// Adds the game's own simulation state to the per-step state hash (<see cref="ComputeStateHash"/>), after the
    /// engine's sections, in a section named <c>game</c>: the fields of this class that decide what happens next
    /// (progress, a session's lives and score...). Leave out what only drawing or the platform uses (caches written while
    /// drawing, textures, save locations). The default adds nothing; scenes add their own state
    /// (<see cref="Scene.HashState"/>).
    /// </summary>
    public virtual void HashState(StateHasher hash) { }

    private readonly StateHasher _stateHasher = new();

    /// <summary>
    /// Hashes the simulation state now (<see cref="StateHasher"/>), in sections: <c>engine.time</c> (update count and
    /// time), <c>engine.random</c> (<see cref="Random"/>), <c>engine.input</c> (<see cref="Input"/> after sampling, then the other players and the pairings when there are any),
    /// <c>engine.audio</c> (the music playing or paused and the volumes), <c>engine.assets</c> (how many assets are
    /// loaded), <c>engine.localization</c> (the language in use, once the game loaded a string table), the sections modules added (<see cref="Kernel.StateSections"/>: <c>engine.achievements</c> when on, then
    /// any other), <c>engine.overlay</c> (the game's own widgets, once it read <see cref="Overlay"/>), <c>engine.scenes</c> (the stack and the transition), one
    /// <c>scene[i]:Type</c> per scene from the bottom (its age, coroutines, tweens, objects, widgets and systems, then <see cref="Scene.HashState"/>)
    /// and <c>game</c> (<see cref="HashState"/>). The loop records it after every fixed step of a run given a
    /// <see cref="RunOptions.StateTrace"/>; drawing never changes it.
    /// </summary>
    /// <param name="sections">Whether the result carries each section's hash, to name the state that differs.</param>
    /// <exception cref="InvalidOperationException">The game has not started.</exception>
    public StepHash ComputeStateHash(bool sections = false)
    {
        _ = Engine;
        var hash = _stateHasher;
        hash.Reset();
        hash.Section("engine.time");
        hash.Add(UpdateCount);
        hash.Add(Time);
        hash.Section("engine.random");
        hash.Add(Random as IStateHashed);
        hash.Section("engine.input");
        Input.HashState(hash);
        // Nothing for one player without pairings, so single-player hashes are player 1's map alone.
        InputSystem.HashState(hash);
        // Logical music state only. In browsers songs still render in wall-clock slices, so this section can differ
        // there until music state is independent of rendering.
        hash.Section("engine.audio");
        hash.Add(Audio.CurrentMusic);
        hash.Add(Audio.MusicPaused);
        hash.Add(Audio.MusicVolume);
        hash.Add(Audio.SfxVolume);
        hash.Section("engine.assets");
        hash.Add(Assets.Count);
        // Only once the game has string tables, so games without them hash as they always did.
        if (Localization.HasTables)
        {
            hash.Section("engine.localization");
            hash.Add(Localization.Language);
        }
        // What modules own: achievements when on, then the sections other modules added, in the order they were added.
        Engine.StateSections.HashAll(hash);
        // Only once the game has widgets of its own, so games without them hash as they always did.
        if (_overlay is { } overlay)
        {
            hash.Section("engine.overlay");
            overlay.HashState(hash);
        }
        Scenes.HashState(hash);
        hash.Section("game");
        HashState(hash);
        return new StepHash(UpdateCount, hash.Value, sections ? hash.Sections : []);
    }

    /// <summary>
    /// Test hook: initializes against a platform without running the loop. The game's saves (<see cref="Saves"/>) go to
    /// <paramref name="saves"/>; null follows the rule of every run: on a platform whose preset is deterministic time
    /// (<see cref="HeadlessPlatform"/>) a store of the game's own, in memory and empty, so a test never reads or
    /// writes the player's saves. A test that starts the game twice over the same saves hands both the same
    /// <see cref="MemorySaveStorage"/>, or a <see cref="FileSaveStorage"/> on a temporary folder.
    /// </summary>
    /// <remarks>
    /// On a platform nobody plays on, the calling thread formats with the invariant culture from this call on, so the
    /// game's numbers read the same on every machine (a test that needs another culture sets it after this call, or
    /// passes it where it formats).
    /// </remarks>
    /// <exception cref="InvalidOperationException">The game already used <see cref="Saves"/> on the platform's default medium, which this run does not keep its saves in.</exception>
    public void InitializeForTest(IPlatform platform, int seed = 1, IStorage? saves = null) => Initialize(platform, seed, Settings.Graphics, saves: saves);
    /// <summary>Test hook: advances one fixed step after sampling input.</summary>
    /// <remarks>
    /// Runs the phases that come before drawing for one fixed step, with a frame that stands for exactly one step:
    /// <see cref="FramePhase.BeginFrame"/>, <see cref="FramePhase.Input"/>, the four fixed phases,
    /// <see cref="FramePhase.Update"/> and <see cref="FramePhase.LateUpdate"/>. The loop's clock does not move.
    /// </remarks>
    public void StepForTest()
    {
        var engine = Engine;
        double step = engine.Time.FixedDelta;
        var frame = new FrameContext(step, step, 1f, UpdateCount, engine.Clock.Frame);
        engine.Run(FramePhase.BeginFrame, frame);
        engine.Run(FramePhase.Input, frame);
        engine.RunFixedStep(frame with { Blend = 0 });
        engine.Run(FramePhase.Update, frame with { FixedStep = UpdateCount });
        engine.Run(FramePhase.LateUpdate, frame with { FixedStep = UpdateCount });
    }
}

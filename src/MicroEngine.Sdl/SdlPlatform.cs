using System.Numerics;
using System.Runtime.InteropServices;
using MicroEngine.Audio;
using MicroEngine.Core;
using MicroEngine.Graphics;
using GraphicsDeviceOptions = MicroEngine.Graphics.Devices.GraphicsDeviceOptions;
using PresentMode = MicroEngine.Graphics.Devices.PresentMode;
using Dev = MicroEngine.Graphics.Devices;
using GpuBackend = MicroEngine.Graphics.SdlGpu;
using WebGlBackend = MicroEngine.Graphics.WebGL;
using MicroEngine.Input;
using MicroEngine.Kernel;
using MicroEngine.Platform;
using MicroEngine.Native.SDL3;
using static MicroEngine.Native.SDL3.SDL;

// SDL's event watch (WatchLifecycle) returns C's bool: an [UnmanagedCallersOnly] method with bool in its signature is
// accepted only in an assembly without runtime marshalling, as SDL's bindings are (ADR 0083).
[assembly: System.Runtime.CompilerServices.DisableRuntimeMarshalling]

namespace MicroEngine.Sdl;

/// <summary>
/// SDL3-backed platform. Games draw through SDL's 2D renderer into a texture of the virtual size, which is scaled to
/// the window by the largest integer factor that fits (letterboxed), as on the raylib platform. SDL chooses the
/// graphics API per system (Direct3D, Metal, OpenGL, OpenGL ES, Vulkan, or its software renderer); the
/// <c>SDL_RENDER_DRIVER</c> environment variable forces one (for example <c>software</c> on a machine without a GPU).
/// Fingers go to the game's on-screen controls through <see cref="ITouchScreen"/> (<see cref="SdlTouchScreen"/>), which
/// also reports the window's safe area and density; a system that sends the app to the background suspends it
/// (<see cref="IEngineEventSink.Suspending"/>). Its capabilities (<see cref="TryGetCapability{T}"/>):
/// <see cref="IDisplayControl"/>, <see cref="IPlatformDiagnostics"/>, <see cref="IDisplayPacing"/>,
/// <see cref="ITouchScreen"/> and, outside browsers, <see cref="IPreciseDelay"/>.
/// </summary>
/// <remarks>
/// In a browser (SDL compiled to WebAssembly, <see cref="BrowserProfile"/>) the platform is page-driven
/// (<see cref="CanBlock"/> is false): the page calls one frame per animation frame, so nothing waits (no VSync, no
/// delay, no wait while suspended); the window is the page's canvas, sized from the canvas after start; a hidden page
/// suspends the game; touches, safe-area insets, density and vibration come from the page (<see cref="BrowserPage"/>);
/// sound plays through the page's AudioWorklet (<see cref="SdlAudioDevice"/>); full screen and the window's place
/// belong to the page.
/// </remarks>
public sealed unsafe class SdlPlatform : IPlatform, IPlatformDiagnostics, IDisplayControl, IDisplayPacing, IPreciseDelay, IMonotonicClock, IScreenView, IViewCapture, IScreenEffects
{
    private readonly GameSettings _settings;
    private readonly ILog _log;
    private readonly int _captureScale;
    private readonly SDL_Window* _window;
    private readonly SDL_Renderer* _sdl; // null on the sdl-gpu device: SDL_GPU owns the window's swapchain
    private readonly Dev.GraphicsDeviceBase _device;
    private readonly DeviceCanvas _canvas;
    private readonly SdlInput _input;
    private readonly IInputSource _combinedInput;
    private readonly IAudioDevice _audio;
    private readonly HostSurface _surface;
    private readonly Kernel.CapabilityRegistry _capabilities = new();
    private readonly SdlTouchScreen _touch;
    private readonly ulong _start;
    private readonly bool _paced; // a visible real-time window: the only kind VSync applies to
    private readonly bool _mobile;
    private readonly bool _browser;
    private readonly BrowserPage? _page;
    private bool _vsync;
    private bool _suspended, _focused, _disposed;
    // Written by the lifecycle watch on the thread the system uses to send the event.
    private volatile bool _background;
    private int _wentToBackground; // 1 after a trip to the background the loop has not seen; exchanged atomically
    private GCHandle _self;

    /// <summary>
    /// The SDL3 platform as a catalog entry for Windows, Linux, macOS, Android and iOS. A browser page uses
    /// <see cref="BrowserProfile"/>, which knows its page.
    /// </summary>
    public static PlatformProfile Profile { get; } = CreateProfile();

    /// <summary>The default graphics device (<see cref="GraphicsSettings.Device"/>): SDL's 2D renderer behind the device contract, tier 0.</summary>
    public const string RendererDevice = SdlRendererDevice.BackendName;

    /// <summary>
    /// The tier-1 graphics device (<see cref="GraphicsSettings.Device"/>, <c>--graphics sdl-gpu</c>): SDL_GPU (Direct3D 12,
    /// Vulkan, Metal) with custom shaders and depth, which the 3D path needs. A system without an SDL_GPU driver refuses
    /// it when the platform starts, saying why. On-screen touch controls are not drawn on it.
    /// </summary>
    public const string GpuDevice = GpuBackend.SdlGpuDevice.BackendName;

    /// <summary>
    /// The SDL3 platform of a browser page, named <c>sdl</c>: the WebGL canvas, page input and Web Audio sound, with the
    /// touches, screen facts, visibility and vibration of <paramref name="page"/>. The browser host offers this
    /// profile; a game's composition may offer others.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="page"/> is null.</exception>
    public static PlatformProfile BrowserProfile(BrowserPage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        return new("sdl", "SDL 3 in a browser page: WebGL canvas, page input and Web Audio sound", request => new SdlPlatform(request, null, page))
        {
            CheckSupport = () => OperatingSystem.IsBrowser() ? null : "a browser page profile runs only in a browser",
            // SDL for the web is built without SDL_GPU (natives/sdl/native.json): a page draws with SDL_Renderer on WebGL, or
            // with the tier-1 device on WebGL 2 (MicroEngine.Graphics.WebGL), which games select by the same name.
            GraphicsDevices = [RendererDevice, GpuDevice],
        };
    }

    /// <summary>
    /// The SDL3 platform with a fixed render driver ("direct3d11", "direct3d12", "metal", "opengl", "opengles2",
    /// "vulkan", "gpu", "software"), named <c>sdl-&lt;driver&gt;</c>; null lets SDL choose (the <c>sdl</c> profile).
    /// A driver this system lacks fails when the platform is created, naming the drivers it has.
    /// </summary>
    public static PlatformProfile CreateProfile(string? renderer = null) => new(
        renderer is null ? "sdl" : $"sdl-{renderer}",
        renderer is null
            ? "SDL 3: window, 2D renderer (Direct3D, Metal, OpenGL, Vulkan or software), input, touch and audio"
            : $"SDL 3 with its {renderer} renderer",
        request => new SdlPlatform(request, renderer))
    {
        CheckSupport = () => OperatingSystem.IsBrowser() ? "in a browser the page's own profile runs SDL (SdlPlatform.BrowserProfile)" : null,
        // A fixed render driver is SDL_Renderer's: only the default profile can draw with SDL_GPU.
        GraphicsDevices = renderer is null ? [RendererDevice, GpuDevice] : [RendererDevice],
    };

    /// <summary>The render drivers this SDL build offers on this system, in SDL's order of preference.</summary>
    public static IReadOnlyList<string> RenderDrivers
    {
        get
        {
            var names = new List<string>();
            for (int i = 0, n = SDL_GetNumRenderDrivers(); i < n; i++)
                if (SdlText.Of(SDL_GetRenderDriver(i)) is { } name) names.Add(name);
            return names;
        }
    }

    /// <summary>
    /// Opens the SDL window, renderer and (unless the request says otherwise) audio for <paramref name="request"/>, with
    /// the audio device and extra input sources the request supplies. Hosts usually go through <see cref="Profile"/> or
    /// <see cref="CreateProfile"/> instead.
    /// </summary>
    /// <param name="request">The game's settings and window options.</param>
    /// <param name="renderer">An SDL render driver name (see <see cref="RenderDrivers"/>), or null to let SDL choose.</param>
    public SdlPlatform(PlatformRequest request, string? renderer = null) : this(request, renderer, null) { }

    /// <summary>
    /// The platform of <paramref name="page"/> outside a browser: what the page feeds (touches, screen facts,
    /// visibility, vibration) behaves as in a browser, on a desktop window. For tests of the page path.
    /// </summary>
    internal static SdlPlatform ForPage(PlatformRequest request, BrowserPage page) => new(request, null, page ?? throw new ArgumentNullException(nameof(page)));

    /// <summary>Nobody plays this run (<see cref="PlatformRequest.Unattended"/>): nothing of the machine reaches the picture.</summary>
    internal bool Unattended { get; }

    private SdlPlatform(PlatformRequest request, string? renderer, BrowserPage? page)
    {
        ArgumentNullException.ThrowIfNull(request);
        _browser = OperatingSystem.IsBrowser();
        _page = page;
        _settings = request.Settings;
        _log = request.Log;
        Unattended = request.Unattended;
        Letterbox = _settings.Letterbox;
        _captureScale = Math.Max(1, request.CaptureScale);
        SdlText.SetHint(SDL_HINT_APP_NAME, _settings.Title);
        // The game's identity (its project's ApplicationTitle and ApplicationId): the name and id desktops group
        // windows by (Wayland's app id, X11's class), so a packaged game is not shown under a generic name.
        if (request.Identity is { } identity)
            fixed (byte* title = SdlText.Utf8(identity.Title))
            fixed (byte* version = SdlText.Utf8(identity.Version))
            fixed (byte* id = SdlText.Utf8(identity.Id))
                SDL_SetAppMetadata(title, version, id);
        // Mobile systems deliver input to the game's thread through the event queue; keep mouse and touch apart.
        SdlText.SetHint(SDL_HINT_TOUCH_MOUSE_EVENTS, "0");
        SdlText.SetHint(SDL_HINT_MOUSE_TOUCH_EVENTS, "0");
        // By default SDL on Android blocks inside event polling while the app is paused and sends the background and
        // foreground events together on resume, so the loop would never see the suspension (music on, progress unsaved).
        SdlText.SetHint(SDL_HINT_ANDROID_BLOCK_ON_PAUSE, "0");
        // Diagnostics: SDL logs every event it delivers (1 = without motion, 2 = all). Read through .NET, because on
        // mobile hosts .NET's environment variables never reach the native environment SDL reads its hints from.
        if (Environment.GetEnvironmentVariable("MICROENGINE_SDL_EVENT_LOGGING") is { Length: > 0 } logging)
            SdlText.SetHint(SDL_HINT_EVENT_LOGGING, logging);
        bool mobile = _mobile = OperatingSystem.IsAndroid() || OperatingSystem.IsIOS();
        var graphics = _settings.Graphics;
        // Pixel-art games are wide; without this SDL lets a phone turn the window to portrait.
        if (mobile) SdlText.SetHint(SDL_HINT_ORIENTATIONS, (request.Identity?.Orientation ?? AppOrientation.Landscape) switch
        {
            AppOrientation.Portrait => "Portrait PortraitUpsideDown",
            AppOrientation.Any => "LandscapeLeft LandscapeRight Portrait PortraitUpsideDown",
            _ => "LandscapeLeft LandscapeRight",
        });
        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        if (!SDL_Init(SDL_INIT_VIDEO))
            throw new InvalidOperationException($"SDL could not start its video subsystem: {SdlText.Error()}");
        Mark("video", ref started);
        int scale = request.Scale ?? _settings.Scale;
        var flags = SDL_WINDOW_RESIZABLE;
        // A page's canvas keeps one pixel per CSS pixel, as the page's touches and insets are measured (and as raylib's
        // was): with SDL's high pixel density the backing store and the canvas's CSS size stop following the page.
        if (!_browser) flags |= SDL_WINDOW_HIGH_PIXEL_DENSITY;
        // A window placed on a chosen display or opened full screen is shown once it is there, so it never appears
        // first where the system would have put it.
        bool placed = !mobile && (graphics.Display is not null || graphics.WindowMode != WindowMode.Windowed);
        if (request.Hidden || placed) flags |= SDL_WINDOW_HIDDEN;
        if (mobile) flags |= SDL_WINDOW_FULLSCREEN;
        var (windowWidth, windowHeight) = mobile ? (_settings.VirtualWidth * scale, _settings.VirtualHeight * scale) : InitialWindowSize(scale);
        fixed (byte* title = SdlText.Utf8(_settings.Title)) _window = SDL_CreateWindow(title, windowWidth, windowHeight, flags);
        if (_window == null) throw Fail("SDL could not open a window");
        if (placed)
        {
            if (graphics.Display is { } index) MoveToDisplay(index);
            if (graphics.WindowMode != WindowMode.Windowed) SetWindowMode(graphics.WindowMode);
            if (!request.Hidden) SDL_ShowWindow(_window);
        }
        if (!mobile && !_browser && request.Identity?.Icon is { } icon) SetWindowIcon(icon);
        Mark("window", ref started);
        // SDL can choose a GPU only for its Metal and GPU renderers; elsewhere the system decides (GpuPreference).
        if (graphics.Gpu != GpuPreference.Automatic)
        {
            string lowPower = graphics.Gpu == GpuPreference.PowerSaving ? "1" : "0";
            SdlText.SetHint(SDL_HINT_RENDER_GPU_LOW_POWER, lowPower);
            SdlText.SetHint(SDL_HINT_RENDER_METAL_PREFER_LOW_POWER_DEVICE, lowPower);
        }
        _surface = new HostSurface((nint)_window, PixelSize, () => SDL_GetWindowPixelDensity(_window) is > 0 and var d ? d : 1,
            () => (WindowFlags() & SDL_WINDOW_MINIMIZED) != 0);
        // A page paces its own frames (requestAnimationFrame): SDL's VSync needs a main loop SDL owns, which it never has there.
        _paced = !request.Hidden && request.WaitForDisplay && !_browser;
        // The graphics device on SDL's renderer: the game's preferred APIs first (SDL tries a comma-separated list in
        // order), then the profile's driver or SDL's own choice.
        var present = _paced && graphics.VSync ? PresentMode.VSync : PresentMode.Immediate;
        bool gpu = string.Equals(graphics.Device ?? RendererDevice, GpuDevice, StringComparison.OrdinalIgnoreCase);
        if (!gpu && !string.Equals(graphics.Device ?? RendererDevice, RendererDevice, StringComparison.OrdinalIgnoreCase))
        {
            SDL_DestroyWindow(_window);
            SDL_QuitSubSystem(SDL_INIT_VIDEO);
            throw new PlatformConfigurationException($"SDL has no graphics device '{graphics.Device}'; it offers: {RendererDevice}, {GpuDevice}.");
        }
        if (gpu)
        {
            // The tier-1 device: SDL_GPU on the window (no SDL_Renderer). The first preferred renderer that names an
            // SDL_GPU API is asked for; the device reports the API SDL chose.
            _device = CreateGpuDevice(present, graphics);
            _sdl = null;
            RendererName = $"{GpuDevice} {_device.Capabilities.ApiName}";
            _vsync = _paced && graphics.VSync;
        }
        else
        {
            _device = CreateRendererDevice(present, graphics, renderer);
            _sdl = ((SdlRendererDevice)_device).Renderer;
            RendererName = SdlText.Of(SDL_GetRendererName(_sdl)) ?? "unknown";
        }
        Mark("renderer", ref started);
        // A page may be smaller than the virtual canvas (a small iframe); the canvas then scales down instead of being cropped.
        if (!_browser)
        {
            var (minWidth, minHeight) = WindowSizing.Minimum(_settings);
            SDL_SetWindowMinimumSize(_window, minWidth, minHeight);
        }
        if (_sdl != null)
        {
            _vsync = _paced && graphics.VSync && SDL_SetRenderVSync(_sdl, 1);
            if (_paced && !graphics.VSync) SDL_SetRenderVSync(_sdl, 0);
        }
        // The game draws into a canvas render target through the 2D batcher; EndFrame composes it into the window.
        _canvas = new DeviceCanvas(_device, _settings.VirtualWidth, _settings.VirtualHeight);
        _canvas.Graphics.DefaultFilter = _settings.DefaultTextureFilter;
        _touch = new SdlTouchScreen(_window, _sdl, mobile, page?.Feed);
        _input = new SdlInput(this);
        _combinedInput = request.CombineInput(_input);
        Mark("frame", ref started);
        _audio = request.CreateAudio(() => SdlAudioDevice.TryCreate(request.Log));
        Mark("audio", ref started);
        // A host that shows a start screen asks for the gamepad subsystem to start after it (StartGamepads); without one,
        // a window that showed the game's first frame and then froze would be worse than one that appears a moment later.
        if (!request.StartGamepadsAfterFirstFrame) StartGamepads();
        _focused = (WindowFlags() & SDL_WINDOW_INPUT_FOCUS) != 0;
        _capabilities.Add<IDisplayControl>(this);
        _capabilities.Add<IPlatformDiagnostics>(this);
        _capabilities.Add<IDisplayPacing>(this);
        _capabilities.Add<IScreenView>(this);
        _capabilities.Add<IViewCapture>(this);
        _capabilities.Add<IScreenEffects>(this);
        if (CanBlock) _capabilities.Add<IPreciseDelay>(this);
        _capabilities.Add<ITouchScreen>(_touch);
        _capabilities.Add<IInputBackend>(_input);
        _capabilities.Add<IKeyLabels>(_input);
        _capabilities.Add<IGamepadRumble>(_input);
        _capabilities.Add<ITextInputControl>(_input);
        // A phone has no cursor to hide or lock; a desktop and a browser page do.
        if (!OperatingSystem.IsAndroid() && !OperatingSystem.IsIOS()) _capabilities.Add<ICursorControl>(_input);
        _capabilities.Add<IClipboard>(_page is not null ? new PageClipboard(_page.Feed) : new SdlClipboard());
        // The player's languages, so a game with string tables starts in one of them where .NET has no culture data.
        _capabilities.Add<MicroEngine.Localization.ISystemLanguages>(new SdlLanguages());
        // Phones announce backgrounding from their own thread; a page announces it through visibilitychange (BrowserPage.Hidden).
        if (!_browser)
        {
            _self = GCHandle.Alloc(this);
            SDL_AddEventWatch(&WatchLifecycle, (void*)GCHandle.ToIntPtr(_self));
        }
        _start = SDL_GetTicksNS();
    }

    /// <summary>The tier-1 device on the window, or a clear error naming why SDL_GPU cannot start here.</summary>
    private Dev.GraphicsDeviceBase CreateGpuDevice(PresentMode present, GraphicsSettings graphics)
    {
        // A page has no SDL_GPU (SDL for the web is built without it): its tier-1 device is WebGL 2 on the page's canvas.
        Dev.IGraphicsBackendFactory factory = OperatingSystem.IsBrowser() ? new WebGlBackend.WebGlBackendFactory() : new GpuBackend.SdlGpuBackendFactory();
        string? why = factory.UnsupportedReason(_surface);
        Dev.IGraphicsDevice? created = null;
        if (why is null)
        {
            string? api = graphics.Renderers.FirstOrDefault(r => r is "direct3d12" or "vulkan" or "metal");
            try { created = factory.Create(_surface, new GraphicsDeviceOptions(present, api, PreferLowPower: graphics.Gpu == GpuPreference.PowerSaving)); }
            catch (Exception e) when (e is InvalidOperationException or NotSupportedException) { why = e.Message; }
        }
        if (created is Dev.GraphicsDeviceBase device) return device;
        created?.Dispose();
        SDL_DestroyWindow(_window);
        SDL_QuitSubSystem(SDL_INIT_VIDEO);
        throw new InvalidOperationException(_browser
            ? $"The graphics device '{GpuDevice}' cannot start in this page: {why}. Use the graphics device {RendererDevice} (tier 0, no shaders) or a browser with WebGL 2."
            : $"SDL's graphics device '{GpuDevice}' cannot start here: {why}. Run with --graphics {RendererDevice} (tier 0, no 3D) or on a system with Direct3D 12, Vulkan or Metal.");
    }

    /// <summary>The tier-0 device on SDL_Renderer: the game's preferred APIs first, then the profile's driver or SDL's choice.</summary>
    private SdlRendererDevice CreateRendererDevice(PresentMode present, GraphicsSettings graphics, string? renderer)
    {
        SdlRendererDevice? device = null;
        if (renderer is null && graphics.Renderers.Count > 0)
        {
            try { device = new SdlRendererDevice(_surface, new GraphicsDeviceOptions(present, string.Join(',', graphics.Renderers))); }
            catch (InvalidOperationException e)
            {
                _log.Write(LogLevel.Warning, "platform", $"none of the preferred renderers ({string.Join(", ", graphics.Renderers)}) could start here ({e.Message}); SDL chooses (drivers here: {string.Join(", ", RenderDrivers)})");
            }
        }
        try { device ??= new SdlRendererDevice(_surface, new GraphicsDeviceOptions(present, renderer)); }
        catch (InvalidOperationException e)
        {
            SDL_DestroyWindow(_window);
            SDL_QuitSubSystem(SDL_INIT_VIDEO);
            throw new InvalidOperationException(renderer is null
                ? $"SDL could not create a renderer: {e.Message}"
                : $"SDL could not create its '{renderer}' renderer (drivers here: {string.Join(", ", RenderDrivers)}): {e.Message}", e);
        }
        return device;
    }

    /// <summary>
    /// The graphics API in use, for logs and tests: SDL_Renderer's driver ("direct3d11", "metal", "opengl", "software"...),
    /// or "sdl-gpu" and the SDL_GPU API ("sdl-gpu vulkan") on the tier-1 device.
    /// </summary>
    public string RendererName { get; }
    /// <summary>The graphics device the platform draws with: <see cref="RendererDevice"/> or <see cref="GpuDevice"/>.</summary>
    public string GraphicsDeviceName => _sdl == null ? GpuDevice : RendererDevice;
    /// <summary>"SDL renderer" followed by the name of the render driver in use, or "SDL sdl-gpu" and the API.</summary>
    public override string ToString() => _sdl == null ? $"SDL {RendererName}" : $"SDL renderer {RendererName}";

    /// <inheritdoc/>
    public IReadOnlyDictionary<string, string> Diagnostics
    {
        get
        {
            var facts = new Dictionary<string, string>
            {
                ["sdl"] = $"{SDL_GetVersion() / 1000000}.{SDL_GetVersion() / 1000 % 1000}.{SDL_GetVersion() % 1000}",
                ["renderer"] = RendererName,
                ["videoDriver"] = SdlText.Of(SDL_GetCurrentVideoDriver()) ?? "unknown",
            };
            int vsync;
            if (_sdl == null) facts["vsync"] = _vsync ? "1" : "0";
            else if (SDL_GetRenderVSync(_sdl, &vsync)) facts["vsync"] = vsync.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (CurrentDisplay is >= 0 and var current && Displays is var displays && current < displays.Count)
            {
                var d = displays[current];
                facts["display"] = string.Create(System.Globalization.CultureInfo.InvariantCulture,
                    $"{d.Width}x{d.Height} @ {d.RefreshRate:0.##} Hz, #{d.Index}{(d.Primary ? " primary" : "")} \"{d.Name}\", scale {d.Scale:0.##}");
                facts["displays"] = displays.Count.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
            facts["windowMode"] = WindowMode.ToString();
            var (w, h) = WindowPixels();
            facts["output"] = $"{w}x{h}";
            facts["graphicsDevice"] = GraphicsDeviceName;
            if (Adapter() is { } adapter) facts["adapter"] = adapter;
            foreach (var (step, ms) in _startSteps)
                facts[$"start.{step}"] = ms.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " ms";
            return facts;
        }
    }
    /// <inheritdoc/>
    public IGraphicsDevice Graphics => _canvas.Graphics;
    /// <summary>
    /// The graphics device the platform draws with: SDL's renderer behind the device contract (<see cref="SdlRendererDevice"/>),
    /// or SDL_GPU (<c>SdlGpuDevice</c>) when <see cref="GraphicsSettings.Device"/> is <see cref="GpuDevice"/>.
    /// </summary>
    public Dev.GraphicsDeviceBase Device => _device;
    /// <summary>The canvas the game draws into, with the 2D batcher's counts for the last frame.</summary>
    public DeviceCanvas Canvas => _canvas;
    /// <inheritdoc/>
    public IAudioDevice Audio => _audio;
    /// <summary>
    /// The keyboard, gamepads and mouse as a polled source, read together with the request's extra sources. The engine
    /// reads SDL's input as events instead (the <see cref="IInputBackend"/> capability).
    /// </summary>
    public IInputSource Input => _combinedInput;
    /// <summary>SDL's nanosecond ticks since the platform opened, in seconds (the platform is its own clock).</summary>
    public IMonotonicClock Clock => this;
    /// <inheritdoc/>
    public double Now => (SDL_GetTicksNS() - _start) / 1e9;
    /// <summary>The window: an <c>SDL_Window*</c> as <see cref="ISurface.NativeWindow"/>, its size in pixels and density.</summary>
    public ISurface MainSurface => _surface;
    ISurface? IPlatformHost.MainSurface => _surface;
    /// <summary>True on SDL's native hosts, which own their thread; false in a browser, whose page drives the frames.</summary>
    public bool CanBlock => !_browser;
    /// <inheritdoc/>
    public bool TryGetCapability<T>([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out T? capability) where T : class => _capabilities.TryGet(out capability);

    private (int Width, int Height) PixelSize()
    {
        int w, h;
        return SDL_GetWindowSizeInPixels(_window, &w, &h) ? (w, h) : (0, 0);
    }
    /// <summary>The refresh rate of the display the window is on while VSync paces the frames; 0 otherwise.</summary>
    public double DisplayRate
    {
        get
        {
            if (!_vsync) return 0;
            var mode = SDL_GetCurrentDisplayMode(SDL_GetDisplayForWindow(_window));
            return mode == null ? 0 : mode->refresh_rate;
        }
    }
    /// <summary>Whether the system took the app away (a phone app in the background, a hidden page); no frame runs meanwhile.</summary>
    public bool Suspended => _suspended;

    /// <summary>The window's flags.</summary>
    private ulong WindowFlags() => SDL_GetWindowFlags(_window);
    /// <summary>The touch screen (also the <see cref="ITouchScreen"/> capability).</summary>
    public ITouchScreen Touch => _touch;

    /// <summary>
    /// Phones announce backgrounding from their own thread and may stop the game thread soon after, so SDL asks for
    /// these events to be handled as they are sent (an event watch) rather than when the loop next polls. A trip to
    /// the background is latched until the loop has seen it, even if the app came back before it polled.
    /// </summary>
    [UnmanagedCallersOnly(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvCdecl)])]
    private static bool WatchLifecycle(void* self, SDL_Event* e)
    {
        if (GCHandle.FromIntPtr((nint)self).Target is not SdlPlatform platform) return true;
        switch ((SDL_EventType)e->type)
        {
            case SDL_EventType.SDL_EVENT_WILL_ENTER_BACKGROUND:
            case SDL_EventType.SDL_EVENT_DID_ENTER_BACKGROUND:
                platform._background = true;
                Interlocked.Exchange(ref platform._wentToBackground, 1);
                break;
            case SDL_EventType.SDL_EVENT_DID_ENTER_FOREGROUND:
                platform._background = false;
                break;
        }
        return true;
    }

    private readonly List<(string Step, double Milliseconds)> _startSteps = [];

    /// <summary>The GPU the renderer draws with, when its graphics API can name it (Direct3D 11, SDL's GPU renderer); null otherwise.</summary>
    private string? Adapter()
    {
        if (_sdl == null) return _device.Capabilities.Adapter is { } named ? $"{named} ({_device.Capabilities.ApiName})" : null;
        nint gpu;
        fixed (byte* key = SDL_PROP_RENDERER_GPU_DEVICE_POINTER) gpu = (nint)SDL_GetPointerProperty(SDL_GetRendererProperties(_sdl), key, null);
        if (gpu != 0)
        {
            var props = SDL_GetGPUDeviceProperties((SDL_GPUDevice*)gpu);
            string? name, driver;
            fixed (byte* key = SDL_PROP_GPU_DEVICE_NAME_STRING) name = SdlText.Of(SDL_GetStringProperty(props, key, null));
            fixed (byte* key = SDL_PROP_GPU_DEVICE_DRIVER_NAME_STRING) driver = SdlText.Of(SDL_GetStringProperty(props, key, null));
            return name is null ? null : driver is null ? name : $"{name} ({driver})";
        }
        return OperatingSystem.IsWindows() ? Direct3DAdapter() : null;
    }

    /// <summary>
    /// The graphics adapter SDL's Direct3D 11 renderer draws with, by its DXGI description (on a machine with two GPUs,
    /// which one the game got); null with another renderer or when it cannot be read.
    /// </summary>
    private string? Direct3DAdapter()
    {
        nint device;
        fixed (byte* key = SDL_PROP_RENDERER_D3D11_DEVICE_POINTER) device = (nint)SDL_GetPointerProperty(SDL_GetRendererProperties(_sdl), key, null);
        if (device == 0) return null;
        nint dxgi = 0, adapter = 0;
        try
        {
            // ID3D11Device → IDXGIDevice (IUnknown::QueryInterface, slot 0) → IDXGIDevice::GetAdapter (slot 7)
            // → IDXGIAdapter::GetDesc (slot 8): DXGI_ADAPTER_DESC starts with the adapter's name in 128 UTF-16 units.
            var iid = new Guid("54ec77fa-1377-44e6-8c32-88fd5f44c84c");
            if (((delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)(*(nint**)device)[0])(device, &iid, &dxgi) != 0) return null;
            if (((delegate* unmanaged[Stdcall]<nint, nint*, int>)(*(nint**)dxgi)[7])(dxgi, &adapter) != 0) return null;
            var desc = stackalloc byte[512];
            if (((delegate* unmanaged[Stdcall]<nint, byte*, int>)(*(nint**)adapter)[8])(adapter, desc) != 0) return null;
            return new string((char*)desc, 0, 128).TrimEnd('\0');
        }
        finally
        {
            if (adapter != 0) ((delegate* unmanaged[Stdcall]<nint, uint>)(*(nint**)adapter)[2])(adapter);
            if (dxgi != 0) ((delegate* unmanaged[Stdcall]<nint, uint>)(*(nint**)dxgi)[2])(dxgi);
        }
    }

    /// <summary>The window size for <paramref name="scale"/>, kept inside the display the window opens on (<see cref="WindowSizing.Initial"/>).</summary>
    private (int Width, int Height) InitialWindowSize(int scale)
    {
        var display = SDL_GetPrimaryDisplay();
        int count;
        var ids = SDL_GetDisplays(&count);
        if (ids != null)
        {
            if (_settings.Graphics.Display is { } index && index >= 0 && index < count) display = ids[index];
            SDL_free(ids);
        }
        SDL_Rect usable;
        bool known = SDL_GetDisplayUsableBounds(display, &usable);
        return WindowSizing.Initial(_settings, scale, known ? usable.w : 0, known ? usable.h : 0);
    }

    /// <summary>Records how long a step of the constructor took, for <see cref="Diagnostics"/>.</summary>
    private void Mark(string step, ref long since)
    {
        long now = System.Diagnostics.Stopwatch.GetTimestamp();
        _startSteps.Add((step, System.Diagnostics.Stopwatch.GetElapsedTime(since, now).TotalMilliseconds));
        since = now;
    }

    private static InvalidOperationException Fail(string what) => new($"{what}: {SdlText.Error()}");

    /// <summary>The game's icon on its window and taskbar entry (Windows also shows the executable's own icon).</summary>
    private void SetWindowIcon(PixelImage icon)
    {
        byte[] rgba = icon.ToRgba();
        fixed (byte* pixels = rgba)
        {
            var surface = SDL_CreateSurfaceFrom(icon.Width, icon.Height, SDL_PixelFormat.SDL_PIXELFORMAT_ABGR8888, pixels, icon.Width * 4);
            if (surface == null) return;
            SDL_SetWindowIcon(_window, surface);
            SDL_DestroySurface(surface);
        }
    }

    /// <summary>
    /// Processes SDL's pending events and delivers the engine's: a trip to the background (latched by the lifecycle
    /// watch, so one that ended before this pump is still delivered as <c>Suspending</c> then <c>Resumed</c>), one quit
    /// request however many close and quit events arrived together, focus changes and size changes of the window.
    /// While suspended it waits 50 ms instead of spinning, except in a browser, whose page stops calling while hidden.
    /// </summary>
    public bool PumpEvents(IEngineEventSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        _input.BeginFrame();
        // A hidden page is the browser's trip to the background (the page releases its own fingers).
        if (_page is not null && _page.Hidden != _background)
        {
            _background = _page.Hidden;
            if (_background) Interlocked.Exchange(ref _wentToBackground, 1);
        }
        if (Interlocked.Exchange(ref _wentToBackground, 0) == 1 && !_suspended)
        {
            // Fingers and keys held when the app left are never released by the system.
            ReleaseAll();
            _suspended = true;
            sink.Suspending();
        }
        if (_suspended && !_background)
        {
            _suspended = false;
            sink.Resumed();
        }
        bool quit = false;
        SDL_Event e;
        while (SDL_PollEvent(&e))
        {
            switch ((SDL_EventType)e.type)
            {
                case SDL_EventType.SDL_EVENT_QUIT:
                case SDL_EventType.SDL_EVENT_WINDOW_CLOSE_REQUESTED:
                case SDL_EventType.SDL_EVENT_TERMINATING:
                    // A window's close button sends a close request and a quit: one request for the game.
                    if (!quit) sink.QuitRequested();
                    quit = true;
                    break;
                case SDL_EventType.SDL_EVENT_WINDOW_FOCUS_GAINED:
                    if (!_focused) sink.FocusChanged(_focused = true);
                    break;
                case SDL_EventType.SDL_EVENT_WINDOW_PIXEL_SIZE_CHANGED:
                    _surface.Pump(sink);
                    break;
                case SDL_EventType.SDL_EVENT_FINGER_DOWN:
                    _touch.Finger(e.tfinger, TouchPhase.Began);
                    break;
                case SDL_EventType.SDL_EVENT_FINGER_MOTION:
                    _touch.Finger(e.tfinger, TouchPhase.Moved);
                    break;
                case SDL_EventType.SDL_EVENT_FINGER_UP:
                    _touch.Finger(e.tfinger, TouchPhase.Ended);
                    break;
                case SDL_EventType.SDL_EVENT_FINGER_CANCELED:
                    _touch.Finger(e.tfinger, TouchPhase.Canceled);
                    break;
                case SDL_EventType.SDL_EVENT_WINDOW_FOCUS_LOST:
                    // Keys and fingers held while another window takes over would never be released to the game.
                    ReleaseAll();
                    if (_focused) sink.FocusChanged(_focused = false);
                    break;
                default:
                    // Keys, text, mouse, wheel and gamepads become the input backend's events.
                    _input.Handle(e);
                    break;
            }
        }
        // A size change SDL reported without its own event (or with one that came before the size settled).
        _surface.Pump(sink);
        // A suspended app draws nothing (a phone may have taken its surface away); wait instead of spinning.
        if (_suspended && !_browser) SDL_Delay(50);
        return !_suspended;
    }

    private void ReleaseAll()
    {
        _input.ReleaseAll();
        _touch.CancelAll();
    }

    /// <summary>Where the frame is drawn in the window, in render pixels (the shared letterbox rule).</summary>
    internal RectF FrameRect()
    {
        var (sw, sh) = WindowPixels();
        var window = new Vector2(sw, sh);
        var presentation = _settings.Presentation;
        return _touch.Overlay?.Frame(window, _touch.SafeArea, _settings.VirtualWidth, _settings.VirtualHeight, presentation)
            ?? presentation.Fit(window, _touch.SafeArea, _settings.VirtualWidth, _settings.VirtualHeight);
    }

    /// <summary>A window position in SDL's window coordinates as virtual canvas pixels.</summary>
    internal Vector2 ToCanvas(float x, float y) =>
        FrameLayout.ToCanvas(ToPixels(x, y), FrameRect(), _canvas.Target.Width, _canvas.Target.Height);

    /// <summary>A window position in SDL's window coordinates as render pixels (the touch screen's and overlay's pixels).</summary>
    internal Vector2 ToPixels(float x, float y)
    {
        float density = SDL_GetWindowPixelDensity(_window);
        return new Vector2(x, y) * (density > 0 ? density : 1);
    }

    /// <summary>A rectangle in virtual canvas pixels as a rectangle in SDL's window coordinates (where an input method places its candidates).</summary>
    internal SDL_Rect WindowRect(RectF canvas)
    {
        var frame = FrameRect();
        float density = SDL_GetWindowPixelDensity(_window);
        if (density <= 0) density = 1;
        float sx = frame.Width / _settings.VirtualWidth / density, sy = frame.Height / _settings.VirtualHeight / density;
        return new SDL_Rect
        {
            x = (int)MathF.Floor((frame.X / density) + canvas.X * sx),
            y = (int)MathF.Floor((frame.Y / density) + canvas.Y * sy),
            w = Math.Max(1, (int)MathF.Ceiling(canvas.Width * sx)),
            h = Math.Max(1, (int)MathF.Ceiling(canvas.Height * sy)),
        };
    }

    /// <summary>An SDL event timestamp (nanoseconds since SDL started) on this platform's clock, in seconds.</summary>
    internal double Seconds(ulong timestamp) => timestamp >= _start ? (timestamp - _start) / 1e9 : 0;

    /// <inheritdoc/>
    public IRenderer BeginFrame()
    {
        // An expanding presentation grows the canvas with the window.
        var (width, height) = WindowPixels();
        var area = _touch.SafeArea is { Width: > 0, Height: > 0 } safe ? safe : new RectF(0, 0, width, height);
        var (cw, ch) = _settings.Presentation.CanvasSize(area, _settings.VirtualWidth, _settings.VirtualHeight);
        _canvas.EnsureSize(cw, ch);
        _frameHasUi = false;
        return _canvas.BeginFrame();
    }

    private (int Width, int Height) WindowPixels()
    {
        // The window's size in pixels, whatever target is bound (SDL_GPU has no renderer to ask).
        int w, h;
        if (_sdl != null) SDL_GetRenderOutputSize(_sdl, &w, &h);
        else SDL_GetWindowSizeInPixels(_window, &w, &h);
        return (Math.Max(1, w), Math.Max(1, h));
    }

    (int Width, int Height) IScreenView.ScreenPixels => WindowPixels();
    (int Width, int Height) IScreenView.CanvasSize => (_canvas.Target.Width, _canvas.Target.Height);
    RectF IScreenView.WorldFrame => FrameRect();
    float IScreenView.UiScale => _settings.Presentation.UiScaleFor(_surface.PixelDensity);
    IRenderer IScreenView.BeginUi()
    {
        var (width, height) = WindowPixels();
        _frameHasUi = true;
        return _canvas.BeginUi(width, height, _settings.Presentation.UiScaleFor(_surface.PixelDensity));
    }

    private bool _frameHasUi;

    /// <inheritdoc/>
    public PostProcess? ScreenEffects { get; set; }

    /// <summary>Whether the last frame went through the screen's chain, so its capture is the window and not the canvas.</summary>
    private bool ScreenEffectsShown => ScreenEffects is { IsActive: true };

    /// <inheritdoc/>
    public Color Letterbox { get; set; }

    /// <inheritdoc/>
    public void EndFrame()
    {
        _canvas.EndFrame();
        // The canvas into the window as the presentation says; nothing to present while minimised.
        if (_canvas.Compose(_settings.Presentation, FrameRect(), Letterbox, ScreenEffects))
        {
            // The on-screen controls, over the letterboxed frame in window pixels (never in captures).
            if (_touch.Canvas is { } overlayCanvas) _touch.Overlay?.Draw(overlayCanvas);
            _device.Present();
        }
        if (!_gamepadsStarted) StartGamepads();
    }

    private bool _gamepadsStarted;

    /// <summary>
    /// Starts SDL's gamepad subsystem. A game with a start screen does it once that screen is shown, before the game
    /// loads: on some Windows machines it takes about a second (measured in PERF-1, with every joystick driver of SDL
    /// turned off as well), which would otherwise keep the window from appearing. SDL reports the pads already connected
    /// as added, so none is missed.
    /// </summary>
    private void StartGamepads()
    {
        _gamepadsStarted = true;
        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        if (!SDL_InitSubSystem(SDL_INIT_GAMEPAD))
            _log.Write(LogLevel.Warning, "input", $"gamepads unavailable ({SdlText.Error()})");
        Mark("gamepad", ref started);
    }

    /// <inheritdoc/>
    /// <summary>
    /// Writes what the player saw as a PNG: the canvas at the capture scale, or, for a frame that drew a UI, the window with
    /// the UI view over the world (<see cref="IViewCapture.CaptureScreen"/>) at the window's size.
    /// </summary>
    public void SaveScreenshot(string path)
    {
        if (!_frameHasUi && !ScreenEffectsShown) _canvas.SaveCapture(path, _captureScale);
        else
        {
            var screen = ((IViewCapture)this).CaptureScreen();
            File.WriteAllBytes(path, PngEncoder.Encode(screen.ToRgba(), screen.Width, screen.Height));
        }
    }

    bool IViewCapture.FrameHasUi => _frameHasUi;
    PixelImage IViewCapture.CaptureWorld() => _canvas.Capture();
    PixelImage? IViewCapture.CaptureUi() => _frameHasUi ? _canvas.CaptureUi() : null;
    PixelImage IViewCapture.CaptureScreen()
    {
        // A frame presented through the screen's post-processing chain is captured as the window showed it.
        if (_canvas.CapturePresented() is { } presented) return presented;
        var world = _canvas.Capture();
        if (!_frameHasUi || _canvas.CaptureUi() is not { } ui) return world;
        // A prescaled canvas is sampled from its enlargement, as the window's frame was.
        return ScreenCapture.Compose(world, ui, ((IScreenView)this).ScreenPixels, FrameRect(), Letterbox, _settings.Presentation, _device.Capabilities.Limits.MaxRenderTargetSize);
    }
    void IViewCapture.SaveWorldScreenshot(string path) => _canvas.SaveCapture(path, _captureScale);

    /// <summary>Switches between the window and borderless full screen (exclusive full screen goes back to the window).</summary>
    public void ToggleFullscreen() => SetWindowMode(WindowMode == WindowMode.Windowed ? WindowMode.Fullscreen : WindowMode.Windowed);

    /// <summary>Waits with SDL's precise delay (a high-resolution timer, then a short spin); never offered in a browser, whose page cannot be blocked.</summary>
    public void Delay(double seconds)
    {
        if (_browser) throw new InvalidOperationException("A browser page cannot be blocked: the page paces the frames.");
        if (seconds > 0) SDL_DelayPrecise((ulong)(seconds * 1e9));
    }

    /// <inheritdoc/>
    public IReadOnlyList<DisplayInfo> Displays
    {
        get
        {
            var list = new List<DisplayInfo>();
            int count;
            var ids = SDL_GetDisplays(&count);
            if (ids == null) return list;
            try
            {
                var primary = SDL_GetPrimaryDisplay();
                for (int i = 0; i < count; i++)
                {
                    var mode = SDL_GetCurrentDisplayMode(ids[i]);
                    list.Add(new DisplayInfo(i, SdlText.Of(SDL_GetDisplayName(ids[i])) ?? "", mode == null ? 0 : mode->w, mode == null ? 0 : mode->h,
                        mode == null ? 0 : mode->refresh_rate, SDL_GetDisplayContentScale(ids[i]), ids[i] == primary));
                }
            }
            finally { SDL_free(ids); }
            return list;
        }
    }

    /// <inheritdoc/>
    public int CurrentDisplay
    {
        get
        {
            var current = SDL_GetDisplayForWindow(_window);
            int count;
            var ids = SDL_GetDisplays(&count);
            if (ids == null) return -1;
            try
            {
                for (int i = 0; i < count; i++) if (ids[i] == current) return i;
                return -1;
            }
            finally { SDL_free(ids); }
        }
    }

    /// <inheritdoc/>
    public bool VSync => _vsync;

    /// <summary>Turns VSync on or off; hidden windows and requests that do not wait for the display keep it off.</summary>
    public bool SetVSync(bool on)
    {
        if (!_paced) return !on;
        // SDL_GPU's present mode is set once, when the device is created: the tier-1 device keeps it.
        if (_sdl != null && SDL_SetRenderVSync(_sdl, on ? 1 : 0)) _vsync = on;
        return _vsync == on;
    }

    /// <inheritdoc/>
    public WindowMode WindowMode
    {
        get
        {
            if ((WindowFlags() & SDL_WINDOW_FULLSCREEN) == 0) return WindowMode.Windowed;
            return SDL_GetWindowFullscreenMode(_window) == null ? WindowMode.Fullscreen : WindowMode.ExclusiveFullscreen;
        }
    }

    /// <summary>Changes the window's mode; phones keep theirs (always full screen), and a page owns its full screen (the Fullscreen API needs a gesture).</summary>
    public bool SetWindowMode(WindowMode mode)
    {
        if (_browser) return false;
        if (_mobile) return mode != WindowMode.Windowed;
        if (mode == WindowMode.Windowed) return SDL_SetWindowFullscreen(_window, false);
        // Exclusive: the display's desktop mode (its native resolution and refresh rate); null: borderless.
        var exclusive = mode == WindowMode.ExclusiveFullscreen ? SDL_GetDesktopDisplayMode(SDL_GetDisplayForWindow(_window)) : null;
        return SDL_SetWindowFullscreenMode(_window, exclusive) && SDL_SetWindowFullscreen(_window, true);
    }

    /// <summary>Moves the window to the centre of display <paramref name="index"/>; a full-screen window follows to that display.</summary>
    public bool MoveToDisplay(int index)
    {
        if (_mobile || _browser) return false;
        int count;
        var ids = SDL_GetDisplays(&count);
        if (ids == null) return false;
        try
        {
            if (index < 0 || index >= count) return false;
            var mode = WindowMode;
            if (mode != WindowMode.Windowed) SDL_SetWindowFullscreen(_window, false);
            int position = SDL_WINDOWPOS_CENTERED_DISPLAY((int)ids[index]);
            bool moved = SDL_SetWindowPosition(_window, position, position);
            SDL_SyncWindow(_window);
            if (mode != WindowMode.Windowed) SetWindowMode(mode);
            return moved;
        }
        finally { SDL_free(ids); }
    }

    /// <summary>Closes the window, the renderer and the audio device the platform opened.</summary>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_self.IsAllocated)
        {
            SDL_RemoveEventWatch(&WatchLifecycle, (void*)GCHandle.ToIntPtr(_self));
            _self.Free();
        }
        (_audio as IDisposable)?.Dispose();
        _canvas?.Dispose();
        _input?.Dispose();
        _touch?.Dispose();
        _page?.Feed.Clear(); // a new run on the same page starts with no touches of this one
        _device?.Dispose(); // destroys SDL's renderer
        if (_window != null) SDL_DestroyWindow(_window);
        if (_gamepadsStarted) SDL_QuitSubSystem(SDL_INIT_GAMEPAD);
        SDL_QuitSubSystem(SDL_INIT_VIDEO);
    }

    internal SDL_Window* Window => _window;
}

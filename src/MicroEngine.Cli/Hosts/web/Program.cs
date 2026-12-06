using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using MicroEngine.Core;
using MicroEngine.Hosting;
using MicroEngine.Kernel;
using MicroEngine.Sdl;

[assembly: SupportedOSPlatform("browser")]

// Main only brings the runtime up; the page starts the game (WebHost.Start) once the player asks to play.
Console.WriteLine($"{GameEntry.Title}: ready");

/// <summary>
/// The page's bridge to the game (wwwroot/main.js): start a run, one frame per animation frame, and how the run
/// ended. The game is the one `microengine package web` built this package for, composed by its own <c>Configure</c>
/// entry point (<see cref="GameEntry"/>) through the launcher model every host shares. The page's events reach the
/// one <see cref="BrowserPage"/> this host owns, never a process-wide state of the engine.
/// </summary>
public static partial class WebHost
{
    private static readonly BrowserPage Page = new();
    // Development packages: the actions down in any fixed update since the last Probe. A frame that catches up with
    // several updates has a press shorter than a frame down in its first update only, so the state after the frame's
    // last update would not show it.
    private static readonly HashSet<string> DownSinceProbe = new(StringComparer.Ordinal);
    // Development packages: how many times each action was pressed in this run (a press is one update's Pressed).
    private static readonly SortedDictionary<string, int> PressCounts = new(StringComparer.Ordinal);
    private static readonly GameSession Session = BrowserLauncher.CreateSession(host =>
    {
        GameEntry.Configure(host);
        if (GameEntry.DevHooks) host.ConfigureEngine(engine => engine.Schedule.Add(FramePhase.PreFixed, "web.probe", _ => RecordDown(), after: "engine.input"));
    }, Page);

    private static void RecordDown()
    {
        if (Session.Game is not { } game) return;
        var input = game.Input;
        foreach (var action in input.Actions)
        {
            if (input.Down(action)) DownSinceProbe.Add(action);
            if (input.Pressed(action)) PressCounts[action] = PressCounts.GetValueOrDefault(action) + 1;
        }
        foreach (var action in game.Touch.Actions) if (input.Down(action)) DownSinceProbe.Add(action);
    }

    /// <summary>
    /// Starts a new run; returns "" on success, otherwise the error. In development packages a non-empty
    /// <paramref name="script"/> plays scripted input with captures written to /captures, as --script does on desktop:
    /// in deterministic time, one fixed step per frame, with seed 1, so two runs write the same captures; a non-empty
    /// <paramref name="graphics"/> names the graphics device, as --graphics does on desktop. Release packages ignore both.
    /// </summary>
    [JSExport]
    public static string Start(string script, string graphics)
    {
        var request = GameEntry.DevHooks && script.Length > 0
            ? new LaunchRequest { ScriptText = script, ScriptName = "script", CaptureDirectory = "/captures" }
            : new LaunchRequest();
        if (GameEntry.DevHooks && graphics.Length > 0) request = request with { Graphics = graphics };
        PressCounts.Clear();
        try { return Session.Start(request) ? "" : Describe(Session.Result?.Error); }
        catch (FormatException e) { return e.Message; }
    }

    /// <summary>Runs one frame; false once the run has ended (then see <see cref="Outcome"/>).</summary>
    [JSExport]
    public static bool Frame() => Session.Tick();

    /// <summary>How the last run ended: "" when the game quit normally, otherwise the error.</summary>
    [JSExport]
    public static string Outcome() => Session.Result?.Error is { } e ? Describe(e) : "";

    /// <summary>Ends a running game, saving what it saves on shutdown (the page is being closed).</summary>
    [JSExport]
    public static void Stop() => Session.Stop();

    /// <summary>
    /// A touch or pen pointer on the canvas (Pointer Events): phase 0 down, 1 move, 2 up, 3 cancel; position in canvas
    /// pixels. It reaches the game's on-screen controls through the platform's touch screen.
    /// </summary>
    [JSExport]
    public static void Pointer(double id, int phase, double x, double y) => Page.Pointer((long)id, phase, (float)x, (float)y);

    /// <summary>The page's safe-area insets in canvas pixels, canvas pixels per CSS pixel, and whether touch is the main input.</summary>
    [JSExport]
    public static void Screen(double left, double top, double right, double bottom, double pixelsPerDp, bool touchFirst) =>
        Page.Screen((float)left, (float)top, (float)right, (float)bottom, (float)pixelsPerDp, touchFirst);

    /// <summary>The text of a paste on the page: the game's clipboard text from now on (a page cannot read the clipboard itself).</summary>
    [JSExport]
    public static void Paste(string text) => Page.Paste(text);

    /// <summary>The page was hidden or shown again: a hidden page suspends the game (music paused, fingers released).</summary>
    [JSExport]
    public static void Visibility(bool hidden) => Page.Hidden = hidden;

    /// <summary>Diagnostics for tests and validation: "updates frames" of the current or last run.</summary>
    [JSExport]
    public static string Stats() => $"{Session.Game?.UpdateCount ?? 0} {Session.Frames}";

    /// <summary>
    /// Development diagnostics: the current scene's type, the input actions that were down in any fixed update since the
    /// last call or are down now (a press shorter than a frame shows even when its frame ran several updates), and the
    /// touch controls' state ("touch=shown:2" = drawn, two fingers down). The page calls it once per frame.
    /// </summary>
    [JSExport]
    public static string Probe()
    {
        if (!GameEntry.DevHooks || !Session.IsRunning || Session.Game is not { } game) return "";
        var input = game.Input;
        var actions = input.Actions.Concat(game.Touch.Actions).Distinct().Where(a => input.Down(a) || DownSinceProbe.Contains(a)).ToList();
        DownSinceProbe.Clear();
        return $"{game.Scenes.Current?.GetType().Name} {string.Join(',', actions)} touch={(game.Touch.Shown ? "shown" : "hidden")}:{game.Touch.FingerCount} {game.Scenes.Current?.Describe()}";
    }

    /// <summary>
    /// Development diagnostics: how many times each action was pressed in the current or last run, "confirm:2,right:5"
    /// (a press counts once, in the update that reads it pressed).
    /// </summary>
    [JSExport]
    public static string Presses() => GameEntry.DevHooks ? string.Join(',', PressCounts.Select(p => $"{p.Key}:{p.Value}")) : "";

    /// <summary>
    /// Development diagnostics: the touch controls as last laid out, one per line, "id x y radius visible" in canvas
    /// pixels, then "frame x y width height shown": where the game frame was drawn.
    /// </summary>
    [JSExport]
    public static string Controls()
    {
        if (!GameEntry.DevHooks || !Session.IsRunning || Session.Game is not { } game) return "";
        var touch = game.Touch;
        var lines = new List<string>();
        foreach (var control in touch.Layout.Controls)
        {
            var (c, r) = touch.Geometry(control.Id);
            lines.Add(FormattableString.Invariant($"{control.Id} {c.X:0.#} {c.Y:0.#} {r:0.#} {(touch.IsVisible(control.Id) ? 1 : 0)}"));
        }
        var f = touch.LastFrame;
        lines.Add(FormattableString.Invariant($"frame {f.X:0.#} {f.Y:0.#} {f.Width:0.#} {f.Height:0.#} {(touch.Shown ? 1 : 0)}"));
        return string.Join('\n', lines);
    }

    /// <summary>Development diagnostics: the PNG captures scripted runs wrote, by file name.</summary>
    [JSExport]
    public static string[] Captures() => GameEntry.DevHooks && Directory.Exists("/captures")
        ? [.. Directory.GetFiles("/captures", "*.png").Select(Path.GetFileName).OfType<string>().Order(StringComparer.Ordinal)]
        : [];

    /// <summary>Development diagnostics: one capture as base64 PNG data.</summary>
    [JSExport]
    public static string CaptureData(string name) => GameEntry.DevHooks && !name.Contains('/') && !name.Contains('\\')
        ? Convert.ToBase64String(File.ReadAllBytes(Path.Combine("/captures", name)))
        : "";

    private static string Describe(Exception? e)
    {
        if (e is null) return "";
        Console.Error.WriteLine(e);
        return $"{e.GetType().Name}: {e.Message}";
    }
}

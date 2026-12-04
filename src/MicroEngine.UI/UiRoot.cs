using System.Numerics;
using MicroEngine.Graphics;
using MicroEngine.Input;
using MicroEngine.Kernel;

namespace MicroEngine.UI;

/// <summary>A move of the focus, as <see cref="UiRoot.FocusChanged"/> reports it.</summary>
/// <param name="From">The widget that had the focus, or null.</param>
/// <param name="To">The widget that has it now, or null.</param>
public readonly record struct FocusChange(Widget? From, Widget? To);

/// <summary>
/// The actions engine widgets answer to. A member left null (the default) is the input map's own name for it
/// (<see cref="InputMap.Names"/>), read at every update: a game that renames <c>confirm</c> with
/// <see cref="ActionNames"/> keeps working widgets, and a gameplay action that happens to be called <c>confirm</c>
/// never presses a button. Set a member to give the widgets an action of the game's own.
/// </summary>
public sealed record UiActions
{
    /// <summary>The map's names for every action (all members null).</summary>
    public static UiActions Default { get; } = new();

    /// <summary>Moves the focus up; null is <see cref="ActionNames.Up"/>.</summary>
    public string? Up { get; init; }
    /// <summary>Moves the focus down; null is <see cref="ActionNames.Down"/>.</summary>
    public string? Down { get; init; }
    /// <summary>Moves the focus left, or the caret of a text field; null is <see cref="ActionNames.Left"/>.</summary>
    public string? Left { get; init; }
    /// <summary>Moves the focus right, or the caret of a text field; null is <see cref="ActionNames.Right"/>.</summary>
    public string? Right { get; init; }
    /// <summary>Presses the focused button or submits the focused text field; null is <see cref="ActionNames.Confirm"/>.</summary>
    public string? Confirm { get; init; }
    /// <summary>Raises <see cref="UiRoot.Cancelled"/>; null is <see cref="ActionNames.Cancel"/>.</summary>
    public string? Cancel { get; init; }

    /// <summary>The action <paramref name="action"/> is read from on <paramref name="names"/>.</summary>
    public string NameOf(UiAction action, ActionNames names)
    {
        ArgumentNullException.ThrowIfNull(names);
        return action switch
        {
            UiAction.Up => Up ?? names.Up,
            UiAction.Down => Down ?? names.Down,
            UiAction.Left => Left ?? names.Left,
            UiAction.Right => Right ?? names.Right,
            UiAction.Confirm => Confirm ?? names.Confirm,
            _ => Cancel ?? names.Cancel,
        };
    }
}

/// <summary>
/// Shows one widget tree in the UI view and drives it: lays <see cref="Content"/> out in UI units at
/// <see cref="Anchor"/>, keeps the focus, moves it with the engine's direction actions, gives the focused widget confirm
/// and cancel, and, as the highest input layer (<see cref="InputLayerOrder.UI"/>), takes pointer presses that land on
/// the content and, while a text field has the focus, the keyboard. What it takes never reaches gameplay: a press on a
/// button is not a press in the world, and the actions it acts on are consumed (<see cref="InputMap.Consume"/>), so the
/// scene's update, which runs after the root's, does not see them. A scene has one in <c>Scene.Widgets</c>, which the engine
/// updates, draws and routes input to; a root can also be driven by hand (<see cref="Update"/>, <see cref="Draw"/>,
/// <see cref="Handle"/>).
/// </summary>
public sealed class UiRoot : IInputLayer, IStateHashed
{
    private readonly InputMap _input;
    private readonly Queue<InputEvent> _events = new();
    private readonly Queue<KeyModifiers> _keyModifiers = new(); // the modifiers held at each queued key-down
    private KeyModifiers _modifiers; // held now, as the events arrive
    private readonly List<Widget> _focusable = [];
    private Widget? _content;
    private long _pressPointer = -1; // the press the layer took, as events arrive
    private long _heldPointer = -1;  // the press a widget holds, as the update applies them
    private Vector2 _pressStart;     // where that press started (UI units)
    private bool _dragTaken;         // a container took that press from the child it started on
    private Vector2 _size;
    private bool _focusTouched;

    /// <summary>A root reading actions from <paramref name="input"/> and typed text from <paramref name="text"/> (null: text fields cannot be typed in).</summary>
    public UiRoot(InputMap input, TextInput? text = null)
    {
        _input = input ?? throw new ArgumentNullException(nameof(input));
        TextInput = text;
    }

    /// <summary>The input map the root reads its actions from, for widgets of the engine that read them themselves.</summary>
    internal InputMap Input => _input;

    /// <summary>The text channel text fields type through, or null.</summary>
    public TextInput? TextInput { get; }

    /// <summary>
    /// The clipboard text fields copy, cut and paste through (Ctrl or Command with C, X and V); null: they cannot. A
    /// scene's widgets get the platform's (<see cref="IClipboard"/>).
    /// </summary>
    public IClipboard? Clipboard { get; set; }

    /// <summary>The widget tree shown; setting it drops the focus, the hover and any press.</summary>
    /// <exception cref="InvalidOperationException">The widget already belongs to another widget or root.</exception>
    public Widget? Content
    {
        get => _content;
        set
        {
            if (ReferenceEquals(value, _content)) return;
            if (value is not null && (value.Parent is not null || value.Root is not null))
                throw new InvalidOperationException("The widget already belongs to another widget or root; remove it there first.");
            Focus(null);
            CancelPress();
            _content?.SetRoot(null);
            _content = value;
            value?.SetRoot(this);
            Hovered = null;
            _pressPointer = -1;
            _focusTouched = false;
        }
    }

    /// <summary>
    /// The view the widgets live in (<see cref="UiSpace.UiView"/> by default). With <see cref="UiSpace.Canvas"/> they
    /// are laid out in canvas pixels, on whole pixels, take the pointer in canvas pixels, and are part of the scene's
    /// picture: the engine draws them in the canvas right after the scene's <c>Draw</c>, over what it drew, inside the
    /// scene's post-processing. A scene that wants them elsewhere in its picture (under an effect of its own) calls
    /// <c>Widgets.Draw(renderer)</c> from its <c>Draw</c> at that point, and the engine then does not draw them again
    /// in that frame. Set it before the content, usually first thing in <c>Enter</c>.
    /// </summary>
    public UiSpace Space { get; set; }

    /// <summary>The size of the view of a space, when the engine made the root: it then sets <see cref="Size"/> at every update.</summary>
    internal Func<UiSpace, Vector2>? ViewSize { get; set; }
    /// <summary>Whether the engine is drawing the scenes' interfaces in the UI view now: a root on the canvas then draws nothing.</summary>
    internal Func<bool>? InterfacePass { get; set; }
    /// <summary>Maps a point of the UI view into this root's units, when the engine made the root (see <see cref="Contains"/>).</summary>
    internal Func<Vector2, Vector2>? UiViewToRoot { get; set; }

    /// <summary>The font widgets measure and draw text with. The engine sets the game's font; it must be set before drawing.</summary>
    public IFont? Font { get; set; }
    /// <summary>
    /// The game's texts: widgets holding a <see cref="MicroEngine.Localization.LocalizedText"/> (<see cref="Label.Localized"/>,
    /// <see cref="Button.Localized"/>, <see cref="TextField.LocalizedPlaceholder"/>) show it in the language in use and
    /// change with it, and labels start from the right in a right-to-left language. The engine sets the game's
    /// (<c>Game.Localization</c>); null (a root made by hand) shows keys as written.
    /// </summary>
    public MicroEngine.Localization.Localizer? Localization { get; set; }
    /// <summary>The colours (<see cref="UiTheme.Default"/> by default).</summary>
    public UiTheme Theme { get; set; } = UiTheme.Default;
    /// <summary>The actions the widgets answer to (<see cref="UiActions.Default"/>: the input map's names).</summary>
    public UiActions Actions { get; set; } = UiActions.Default;
    /// <summary>The point of the UI view the content is placed at (<see cref="Anchor.Center"/> by default).</summary>
    public Anchor Anchor { get; set; } = Anchor.Center;
    /// <summary>Moves the content from its anchor, in UI units.</summary>
    public Vector2 Offset { get; set; }
    /// <summary>Whether the first focusable widget takes the focus when nothing has it, so a keyboard or a gamepad can use the UI at once (true by default).</summary>
    public bool AutoFocus { get; set; } = true;
    /// <summary>Whether moving the focus past the last widget in a direction continues from the other side (true by default).</summary>
    public bool WrapFocus { get; set; } = true;

    /// <summary>
    /// Whether the widgets take the pointer (true by default): the mouse, touch and the wheel. Off, the root is driven
    /// by the actions alone (keyboard and gamepad): presses and the wheel over its widgets go on to gameplay as if the
    /// root were not there, nothing is hovered, and the pointer over them is not on the UI
    /// (<see cref="Contains"/> is false). For a menu that was never meant to be clicked, or one whose game reads taps
    /// on the canvas itself. Turning it off lets go of a press in course.
    /// </summary>
    public bool PointerInput
    {
        get => _pointerInput;
        set
        {
            if (value == _pointerInput) return;
            _pointerInput = value;
            if (value) return;
            CancelPress();
            Hovered = null;
            _pressPointer = -1;
        }
    }
    private bool _pointerInput = true;
    /// <summary>
    /// Maps a pointer event's position (virtual canvas pixels, <see cref="InputEvent.Position"/>) into UI units. The engine
    /// sets it to the game's view mapping; the identity by default (UI units are canvas pixels).
    /// </summary>
    public Func<Vector2, Vector2> PointerToUi { get; set; } = static p => p;
    /// <summary>Maps a UI position into virtual canvas pixels, for the caret an input method shows its candidates by; the identity by default.</summary>
    public Func<Vector2, Vector2> UiToCanvas { get; set; } = static p => p;
    /// <summary>The size of the UI view in UI units: set by every <see cref="Draw"/> from the renderer's size, and by the engine before each update.</summary>
    public Vector2 Size { get => _size; set => _size = value; }
    /// <summary>Seconds the root has been updated.</summary>
    public float Time { get; private set; }

    /// <summary>The widget with the focus, or null.</summary>
    public Widget? Focused { get; private set; }
    /// <summary>
    /// Seconds the focused widget has had the focus, on this root's clock; zero while nothing has it. It starts again
    /// whenever the focus moves, and when the content is shown again after being hidden (<see cref="Widget.Visible"/>),
    /// so a cursor drawn from it always starts its motion at the same point. A focused widget hidden on its own hands
    /// the focus on, which starts the time as any move does.
    /// </summary>
    public float FocusTime => Focused is null ? 0 : Time - _focusedAt;
    private float _focusedAt;
    private bool _hidden;
    /// <summary>The widget under the pointer, or null.</summary>
    public Widget? Hovered { get; private set; }
    /// <summary>The widget a held pointer press started on, or null.</summary>
    public Widget? Pressed { get; private set; }
    /// <summary>Raised when cancel is pressed and no focused widget used it; the press is then consumed (for example to close a menu).</summary>
    public event Action? Cancelled;
    /// <summary>
    /// Raised whenever the focus moves, by the arrows, a press, <see cref="Focus"/> or the first focus
    /// <see cref="AutoFocus"/> gives (whose <see cref="FocusChange.From"/> is null): for a cursor sound, or a description
    /// that follows the focus.
    /// </summary>
    public event Action<FocusChange>? FocusChanged;

    private UiContext Context => new(Font ?? throw new InvalidOperationException("Set UiRoot.Font before laying out or drawing the UI."),
        Theme, UiTheme.Unit(Font), Time) { Localization = Localization, PixelSnap = Space == UiSpace.Canvas, Direction = RightToLeft() };

    /// <summary>Whether the language in use reads right to left, asked of the localizer once per change of its texts.</summary>
    private bool RightToLeft()
    {
        if (Localization is not { } texts) return false;
        if (!ReferenceEquals(texts, _directionOf) || texts.Version != _directionVersion)
            (_directionOf, _directionVersion, _rightToLeft) = (texts, texts.Version, texts.RightToLeft);
        return _rightToLeft;
    }

    private MicroEngine.Localization.Localizer? _directionOf;
    private int _directionVersion;
    private bool _rightToLeft;

    /// <summary>The visible widgets of the content in focus and drawing order (depth first).</summary>
    public IEnumerable<Widget> AllWidgets
    {
        get
        {
            if (_content is null) yield break;
            var pending = new Stack<Widget>();
            pending.Push(_content);
            while (pending.Count > 0)
            {
                var w = pending.Pop();
                if (!w.Visible) continue;
                yield return w;
                for (int i = w.Children.Count - 1; i >= 0; i--) pending.Push(w.Children[i]);
            }
        }
    }

    /// <summary>Gives <paramref name="widget"/> the focus (null removes it); false when it cannot take it (not focusable, disabled, hidden or not in this root).</summary>
    public bool Focus(Widget? widget)
    {
        if (widget is not null && (!widget.CanFocus || !ReferenceEquals(widget.Root, this))) return false;
        _focusTouched = true;
        if (ReferenceEquals(widget, Focused)) return true;
        var previous = Focused;
        Focused = widget;
        _focusedAt = Time;
        previous?.OnFocusChanged(false);
        widget?.OnFocusChanged(true);
        FocusChanged?.Invoke(new FocusChange(previous, widget));
        return true;
    }

    /// <summary>
    /// Moves the focus to the nearest focusable widget in <paramref name="direction"/> (up, down, left or right) by the
    /// widgets' last layout; past the last one it continues from the other side when <see cref="WrapFocus"/> is on.
    /// Returns whether the focus moved.
    /// </summary>
    public bool MoveFocus(UiAction direction)
    {
        if (direction is UiAction.Confirm or UiAction.Cancel) return false;
        Collect();
        if (_focusable.Count == 0) return false;
        if (Focused is null || !_focusable.Contains(Focused)) return Focus(_focusable[0]);
        var from = Center(Focused.Bounds);
        var axis = direction switch { UiAction.Up => -Vector2.UnitY, UiAction.Down => Vector2.UnitY, UiAction.Left => -Vector2.UnitX, _ => Vector2.UnitX };
        var cross = new Vector2(MathF.Abs(axis.Y), MathF.Abs(axis.X));
        Widget? best = null;
        float bestScore = float.MaxValue;
        foreach (var w in _focusable)
        {
            if (ReferenceEquals(w, Focused)) continue;
            var d = Center(w.Bounds) - from;
            float along = Vector2.Dot(d, axis);
            if (along <= 0.5f) continue;
            float score = along + 2 * MathF.Abs(Vector2.Dot(d, cross));
            if (score < bestScore) (best, bestScore) = (w, score);
        }
        if (best is null && WrapFocus)
        {
            // From the far side: the widget furthest against the direction, nearest across.
            foreach (var w in _focusable)
            {
                if (ReferenceEquals(w, Focused)) continue;
                var d = Center(w.Bounds) - from;
                float score = Vector2.Dot(d, axis) + 2 * MathF.Abs(Vector2.Dot(d, cross));
                if (Vector2.Dot(d, axis) < -0.5f && score < bestScore) (best, bestScore) = (w, score);
            }
        }
        return best is not null && Focus(best);
    }

    private static Vector2 Center(RectF r) => new(r.X + r.Width / 2, r.Y + r.Height / 2);

    private void Collect()
    {
        _focusable.Clear();
        _visible.Clear();
        if (_content is not null) Gather(_content, _visible);
        foreach (var w in _visible)
            if (w.CanFocus) _focusable.Add(w);
    }

    private readonly List<Widget> _visible = [], _updating = [];

    /// <summary>The visible widgets under <paramref name="widget"/>, itself first, in <see cref="AllWidgets"/>' order, without making anything.</summary>
    private static void Gather(Widget widget, List<Widget> into)
    {
        if (!widget.Visible) return;
        into.Add(widget);
        var children = widget.Children;
        for (int i = 0; i < children.Count; i++) Gather(children[i], into);
    }

    /// <summary>
    /// Whether <paramref name="uiPoint"/>, a point of the UI view in UI units, lies on a widget of the content that takes
    /// the pointer (<see cref="Widget.BlocksPointer"/>): there the root takes presses and the wheel. A scene's root on
    /// the canvas (<see cref="UiSpace.Canvas"/>) maps the point into canvas pixels first; a root made by hand takes it
    /// in its own units. <see cref="WidgetAt"/> always takes the root's own units.
    /// </summary>
    public bool Contains(Vector2 uiPoint) => _pointerInput && WidgetAt(UiViewToRoot is { } map ? map(uiPoint) : uiPoint) is not null;

    /// <summary>Whether a point in the root's own units lies on a widget that takes the pointer.</summary>
    private bool Takes(Vector2 point) => WidgetAt(point) is not null;

    /// <summary>
    /// The deepest visible widget under <paramref name="uiPoint"/>, or null; the last one drawn where several overlap.
    /// Children of a widget that clips them (<see cref="Widget.ClipsChildren"/>) count only inside its bounds.
    /// </summary>
    public Widget? WidgetAt(Vector2 uiPoint) => _content is { Visible: true } content ? Deepest(content, uiPoint) : null;

    private static Widget? Deepest(Widget widget, Vector2 point)
    {
        bool inside = widget.Bounds.Contains(point);
        if (!inside && widget.ClipsChildren) return null;
        Widget? hit = inside && widget.BlocksPointer ? widget : null;
        foreach (var child in widget.Children)
            if (child.Visible && Deepest(child, point) is { } deeper) hit = deeper;
        return hit;
    }

    /// <summary>
    /// The widget a press at <paramref name="uiPoint"/> goes to: the hit widget or its nearest container that can take the
    /// focus or intercepts drags (<see cref="Widget.InterceptsDrag"/>), enabled; or null.
    /// </summary>
    private Widget? TargetAt(Vector2 uiPoint)
    {
        for (var w = WidgetAt(uiPoint); w is not null; w = w.Parent)
            if (w.CanFocus || (w.InterceptsDrag && w.IsEnabledInTree && w.IsVisibleInTree)) return w;
        return null;
    }

    /// <summary>The nearest enabled container of <paramref name="widget"/> that takes drags from its children, or null.</summary>
    private static Widget? Interceptor(Widget widget)
    {
        for (var w = widget.Parent; w is not null; w = w.Parent)
            if (w.InterceptsDrag && w.IsEnabledInTree) return w;
        return null;
    }

    /// <summary>How far a press moves, in layout units, before a container that intercepts drags takes it.</summary>
    private const float DragSlop = 4;

    /// <summary>Measures the content and places it in the UI view (<see cref="Size"/>) at <see cref="Anchor"/>.</summary>
    /// <exception cref="InvalidOperationException"><see cref="Font"/> is not set.</exception>
    public void Layout()
    {
        if (_content is null) return;
        var context = Context;
        var size = _content.Measure(context);
        float x = Anchor switch
        {
            Anchor.TopLeft or Anchor.Left or Anchor.BottomLeft => 0,
            Anchor.Top or Anchor.Center or Anchor.Bottom => MathF.Round((_size.X - size.X) / 2),
            _ => _size.X - size.X,
        };
        float y = Anchor switch
        {
            Anchor.TopLeft or Anchor.Top or Anchor.TopRight => 0,
            Anchor.Left or Anchor.Center or Anchor.Right => MathF.Round((_size.Y - size.Y) / 2),
            _ => _size.Y - size.Y,
        };
        _content.Arrange(new RectF(x + Offset.X, y + Offset.Y, size.X, size.Y), context);
    }

    /// <summary>
    /// Advances the UI by one update: lays it out, applies the pointer events and keys it took since the last update,
    /// updates the widgets, then gives the actions to the focused widget and to focus navigation, consuming those it acts
    /// on. The engine calls it before the scene's own update.
    /// </summary>
    public void Update(float dt)
    {
        Time += dt;
        if (ViewSize is { } view) _size = view(Space);
        if (_content is null || !_content.Visible)
        {
            _events.Clear();
            _keyModifiers.Clear();
            _hidden = true;
            return;
        }
        if (_hidden)
        {
            // Shown again: the focus is where it was, and its time starts over.
            _hidden = false;
            _focusedAt = Time;
        }
        if (Font is not null) Layout();
        Collect();
        // A focused widget that was disabled or hidden hands the focus on to the first one that can take it.
        if (Focused is not null && !Focused.CanFocus) Focus(_focusable.Count > 0 ? _focusable[0] : null);
        if (Focused is null && AutoFocus && !_focusTouched && _focusable.Count > 0) Focus(_focusable[0]);
        while (_events.TryDequeue(out var e)) Apply(e);
        // A copy: a widget's update may change the tree.
        _updating.Clear();
        Gather(_content, _updating);
        foreach (var w in _updating) w.Update(dt);
        _updating.Clear();
        ReadActions();
    }

    private void Apply(in InputEvent e)
    {
        // Pointer events taken before the pointer was turned off are dropped.
        if (!_pointerInput && e.Kind is not InputEventKind.KeyDown) return;
        switch (e.Kind)
        {
            case InputEventKind.PointerMove:
            {
                var p = PointerToUi(e.Position);
                Hovered = WidgetAt(p);
                if (Pressed is not { } held || e.Pointer != _heldPointer || !held.IsEnabledInTree) break;
                float slop = DragSlop * (Font is { } font ? UiTheme.Unit(font) : 1);
                if (!_dragTaken && Vector2.Distance(p, _pressStart) > slop && Interceptor(held) is { } container)
                {
                    // A container that scrolls takes the press from the child it started on: the child is cancelled.
                    CancelPress();
                    Pressed = container;
                    _dragTaken = true;
                    container.OnPointerDown(_pressStart);
                }
                Pressed!.OnPointerMove(p);
                break;
            }
            case InputEventKind.PointerDown:
            {
                var p = PointerToUi(e.Position);
                CancelPress();
                Hovered = WidgetAt(p);
                Pressed = TargetAt(p);
                if (Pressed is null) break;
                _heldPointer = e.Pointer;
                _pressStart = p;
                _dragTaken = false;
                Focus(Pressed);
                Pressed.OnPointerDown(p);
                break;
            }
            case InputEventKind.PointerUp:
            {
                if (Pressed is not { } pressed || e.Pointer != _heldPointer) break;
                var p = PointerToUi(e.Position);
                Pressed = null;
                if (!pressed.IsEnabledInTree) break;
                pressed.OnPointerUp(p);
                if (ReferenceEquals(TargetAt(p), pressed)) pressed.OnClick();
                break;
            }
            case InputEventKind.PointerCancel:
                if (e.Pointer == _heldPointer) CancelPress();
                break;
            case InputEventKind.Wheel:
                for (var w = WidgetAt(PointerToUi(e.Position)); w is not null; w = w.Parent)
                    if (w.IsEnabledInTree && w.OnWheel(e.Wheel)) break;
                break;
            case InputEventKind.KeyDown:
            {
                var modifiers = _keyModifiers.TryDequeue(out var held) ? held : default;
                if (Focused is TextField field && !field.OnKey(e.Key, modifiers)) Navigate(e.Key, field);
                break;
            }
        }
    }

    /// <summary>Ends the press a widget holds, telling it (<see cref="Widget.OnPointerCancel"/>).</summary>
    private void CancelPress()
    {
        if (Pressed is not { } pressed) return;
        Pressed = null;
        pressed.OnPointerCancel();
    }

    private void Navigate(Key key, TextField field)
    {
        switch (key)
        {
            case Key.Up: MoveFocus(UiAction.Up); break;
            case Key.Down or Key.Tab: MoveFocus(UiAction.Down); break;
            case Key.Escape: if (ReferenceEquals(Focused, field)) Focus(null); break;
        }
    }

    private void ReadActions()
    {
        var names = _input.Names;
        foreach (var action in (ReadOnlySpan<UiAction>)[UiAction.Up, UiAction.Down, UiAction.Left, UiAction.Right, UiAction.Confirm, UiAction.Cancel])
        {
            string name = Actions.NameOf(action, names);
            if (!_input.Pressed(name)) continue;
            bool used = Focused is { } focused && focused.IsEnabledInTree && focused.OnAction(action);
            if (!used && action is UiAction.Up or UiAction.Down or UiAction.Left or UiAction.Right) used = MoveFocus(action);
            if (!used && action == UiAction.Cancel && Cancelled is { } cancelled)
            {
                cancelled();
                used = true;
            }
            if (used) _input.Consume(name);
        }
    }

    /// <summary>
    /// Lays the content out for <paramref name="ui"/>'s size and draws it there. The engine calls it for a scene's
    /// widgets: in the UI view, or, for widgets on the canvas (<see cref="UiSpace.Canvas"/>), in the canvas after the
    /// scene's <c>Draw</c>. A scene may call it itself from its <c>Draw</c> with the canvas's renderer to place canvas
    /// widgets earlier in its picture; the engine then leaves them as drawn. Canvas widgets are drawn in canvas
    /// pixels, not moved by the scene's world camera, and a call during the pass over the UI view (from
    /// <c>DrawUi</c>) draws nothing.
    /// </summary>
    /// <exception cref="InvalidOperationException"><see cref="Font"/> is not set.</exception>
    public void Draw(IRenderer ui)
    {
        ArgumentNullException.ThrowIfNull(ui);
        if (_content is null) return;
        if (Space != UiSpace.Canvas)
        {
            _size = new Vector2(ui.Width, ui.Height);
            Layout();
            _content.Draw(ui, Context);
            return;
        }
        if (InterfacePass?.Invoke() == true) return;
        _size = new Vector2(ui.Width, ui.Height);
        Layout();
        // Canvas pixels whatever camera the scene draws its world with.
        if (_canvasCamera is null || _canvasCamera.ViewWidth != ui.Width || _canvasCamera.ViewHeight != ui.Height)
            _canvasCamera = new Camera2D(ui.Width, ui.Height);
        ui.PushCamera(_canvasCamera);
        try { _content.Draw(ui, Context); }
        finally { ui.PopCamera(); }
        _drawnInScenePass = true;
    }

    private Camera2D? _canvasCamera;
    private bool _drawnInScenePass;

    /// <summary>The engine is about to call the scene's <c>Draw</c>: nothing of this root is drawn yet in this frame.</summary>
    internal void BeginScenePass() => _drawnInScenePass = false;

    /// <summary>The scene's <c>Draw</c> returned: a root on the canvas the scene did not draw is drawn now, over its picture.</summary>
    internal void EndScenePass(IRenderer canvas)
    {
        if (Space == UiSpace.Canvas && !_drawnInScenePass) Draw(canvas);
    }

    /// <summary>
    /// Takes an event as the UI's input layer (see <see cref="IInputLayer"/>): a pointer press on the content, everything
    /// of a press it took, the wheel over the content, and keys while a text field has the focus. Taken events are
    /// applied at the next <see cref="Update"/>. Pointer moves are watched (for the hover) but left to gameplay, and text
    /// goes to the text channel. Without <see cref="PointerInput"/> it takes keys only.
    /// </summary>
    public bool Handle(in InputEvent e)
    {
        if (e.Kind is InputEventKind.KeyDown or InputEventKind.KeyUp) Track(e.Key, e.Kind == InputEventKind.KeyDown);
        if (_content is not { Visible: true }) return false;
        if (!_pointerInput && e.Kind is not (InputEventKind.KeyDown or InputEventKind.KeyUp)) return false;
        switch (e.Kind)
        {
            case InputEventKind.PointerDown:
                if (e.PointerKind == PointerKind.Mouse && e.PointerButton != PointerButton.Primary) return Takes(PointerToUi(e.Position));
                if (!Takes(PointerToUi(e.Position))) return false;
                _pressPointer = e.Pointer;
                _events.Enqueue(e);
                return true;
            case InputEventKind.PointerUp or InputEventKind.PointerCancel:
                if (e.Pointer != _pressPointer) return false;
                _pressPointer = -1;
                _events.Enqueue(e);
                return true;
            case InputEventKind.PointerMove:
                _events.Enqueue(e);
                return e.Pointer == _pressPointer;
            case InputEventKind.Wheel:
                if (!Takes(PointerToUi(e.Position))) return false;
                _events.Enqueue(e);
                return true;
            case InputEventKind.KeyDown or InputEventKind.KeyUp:
                if (Focused is not TextField || !Focused.IsEnabledInTree) return false;
                if (e.Kind == InputEventKind.KeyDown)
                {
                    _events.Enqueue(e);
                    _keyModifiers.Enqueue(_modifiers);
                }
                return true;
            default:
                return false;
        }
    }

    /// <summary>Follows the modifier keys, which text fields read with the keys they take (Shift+arrows, Ctrl+C).</summary>
    private void Track(Key key, bool down)
    {
        var modifier = key switch
        {
            Key.LeftShift or Key.RightShift => KeyModifiers.Shift,
            Key.LeftControl or Key.RightControl => KeyModifiers.Control,
            Key.LeftSuper or Key.RightSuper => KeyModifiers.Command,
            _ => KeyModifiers.None,
        };
        if (down) _modifiers |= modifier;
        else _modifiers &= ~modifier;
    }

    /// <summary>Adds the focus and the widgets' state (in tree order) to the scene's state hash.</summary>
    public void HashState(StateHasher hash)
    {
        ArgumentNullException.ThrowIfNull(hash);
        int index = -1, i = 0;
        foreach (var w in AllWidgets)
        {
            if (ReferenceEquals(w, Focused)) index = i;
            i++;
        }
        hash.Add(index);
        foreach (var w in AllWidgets) w.HashState(hash);
    }

    internal void StartText(TextField field)
    {
        if (TextInput is null) return;
        var b = field.Bounds;
        var a = UiToCanvas(new Vector2(b.X, b.Y));
        var c = UiToCanvas(new Vector2(b.Right, b.Bottom));
        TextInput.Start(new RectF(a.X, a.Y, c.X - a.X, c.Y - a.Y));
    }

    internal void StopText(TextField field)
    {
        if (Focused is TextField) return; // another field took the focus and the channel with it
        TextInput?.Stop();
    }

    /// <summary>A widget left the tree: it loses the focus, the hover and the press.</summary>
    internal void Forget(Widget widget)
    {
        foreach (var w in Descendants(widget))
        {
            if (ReferenceEquals(Focused, w)) Focus(null);
            if (ReferenceEquals(Hovered, w)) Hovered = null;
            if (ReferenceEquals(Pressed, w)) CancelPress();
        }
    }

    private static IEnumerable<Widget> Descendants(Widget root)
    {
        yield return root;
        foreach (var child in root.Children)
            foreach (var w in Descendants(child)) yield return w;
    }
}

/// <summary>The modifier keys held with a key a text field takes.</summary>
[Flags]
internal enum KeyModifiers
{
    None = 0,
    Shift = 1,
    /// <summary>Either Control key.</summary>
    Control = 2,
    /// <summary>Either Command (macOS), Windows or Super key.</summary>
    Command = 4,
}

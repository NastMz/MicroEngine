using System.Numerics;
using MicroEngine.Core;
using MicroEngine.Graphics;
using MicroEngine.Kernel;

namespace MicroEngine.UI;

/// <summary>What an unlock banner shows when it is drawn, as its skin receives it (<see cref="AchievementBannerSkin"/>).</summary>
/// <param name="Bounds">Where the banner rests when it is fully in, in the root's units.</param>
/// <param name="Achievement">The achievement that was unlocked.</param>
/// <param name="Heading">The banner's first line (<see cref="AchievementBanner.Heading"/>).</param>
/// <param name="Description">The achievement's description, wrapped to the banner's width: at most two lines, none when it has no description.</param>
/// <param name="Shown">How far in the banner is, 0..1, linear (<see cref="NoticeQueue{T}.Shown"/>): ease it for a slide, or use it as an opacity.</param>
/// <param name="Time">Seconds the banner has been up.</param>
/// <param name="View">The size of the view the banner is in, to slide it in from an edge.</param>
public readonly record struct AchievementBannerState(RectF Bounds, Achievement Achievement, string Heading, IReadOnlyList<string> Description, float Shown, float Time, Vector2 View);

/// <summary>
/// Draws an unlock banner in the game's own look, from its <paramref name="state"/>: the box, the icon, the lines and
/// the way it comes in and goes out. Set on <see cref="AchievementBanner.Skin"/>; the banner keeps its queue, its
/// timing and its size.
/// </summary>
/// <param name="renderer">The renderer of the view the banner is drawn in.</param>
/// <param name="context">The font, the theme, the layout unit and the root's clock.</param>
/// <param name="state">The achievement, where the banner rests and how far in it is.</param>
public delegate void AchievementBannerSkin(IRenderer renderer, in UiContext context, in AchievementBannerState state);

/// <summary>
/// "Achievement unlocked" banners, one at a time: every unlock of a tracker is queued and shown for a few seconds,
/// sliding in from the nearest edge and out again. It reads no input and lets the pointer through, so play goes on
/// under it. Put it in the game's own widgets (<c>Game.Overlay</c>) and it stays up while scenes change:
/// <c>Overlay.Content = new Layer().Add(new AchievementBanner(Achievements), Anchor.Top, new Vector2(0, 4));</c>
/// The queue and its timing are <see cref="Queue"/> (a <see cref="NoticeQueue{T}"/>, part of the state hash); the look
/// is the theme's, or the game's own with <see cref="Skin"/>. While nothing shows it takes no room and draws nothing.
/// </summary>
/// <example>
/// <code>
/// protected override void Load()
/// {
///     var banner = new AchievementBanner(Achievements);
///     banner.Queue.Started += _ =&gt; Audio.TryPlay("unlock");
///     Overlay.Space = UiSpace.Canvas;                       // a pixel-art game: canvas pixels
///     Overlay.Content = new Layer().Add(banner, Anchor.Top, new Vector2(0, 4));
/// }
/// </code>
/// </example>
public sealed class AchievementBanner : Widget
{
    private (Achievement? Achievement, IFont? Font, float Width, string Heading) _laidOut;
    private string[] _description = [];
    private Vector2 _size;

    /// <summary>
    /// A banner for every unlock of <paramref name="tracker"/> from now on, until <see cref="Detach"/>. The tracker
    /// does not keep the banner alive: one made by a scene goes with the scene.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="tracker"/> is null.</exception>
    public AchievementBanner(AchievementTracker tracker)
    {
        ArgumentNullException.ThrowIfNull(tracker);
        _feed = new Feed(tracker, Queue);
    }
    private readonly Feed? _feed;

    /// <summary>
    /// Stops hearing the tracker's unlocks: what shows and what waits go on to their end and nothing is added. A
    /// scene that made the banner calls it when it leaves (<c>Exit</c>), so an unlock after that queues nothing; a
    /// banner nobody holds any more stops by itself. Calling it again does nothing.
    /// </summary>
    public void Detach() => _feed?.Stop();

    /// <summary>The tracker's listener: it holds the queue weakly, so the tracker (which lives as long as the game) keeps no banner.</summary>
    private sealed class Feed
    {
        private readonly AchievementTracker _tracker;
        private readonly WeakReference<NoticeQueue<Achievement>> _queue;

        public Feed(AchievementTracker tracker, NoticeQueue<Achievement> queue)
        {
            (_tracker, _queue) = (tracker, new WeakReference<NoticeQueue<Achievement>>(queue));
            tracker.Unlocked += OnUnlocked;
        }

        public void Stop() => _tracker.Unlocked -= OnUnlocked;

        private void OnUnlocked(Achievement achievement)
        {
            if (_queue.TryGetTarget(out var queue)) queue.Show(achievement);
            else Stop();
        }
    }

    /// <summary>A banner the game feeds itself (<c>banner.Queue.Show(achievement)</c>).</summary>
    public AchievementBanner() { }

    /// <summary>
    /// The unlocks: the one that shows, the ones waiting, how long each stays (<see cref="NoticeQueue{T}.ShowTime"/>)
    /// and how long it takes to come in and go out (<see cref="NoticeQueue{T}.SlideTime"/>). The banner advances it at
    /// every update of its root.
    /// </summary>
    public NoticeQueue<Achievement> Queue { get; } = new();

    /// <summary>The achievement on screen, or null.</summary>
    public Achievement? Current => Queue.Current;

    /// <summary>The first line of every banner ("ACHIEVEMENT UNLOCKED" by default). Null counts as empty.</summary>
    public string Heading { get => _heading; set => _heading = value ?? ""; }
    private string _heading = "ACHIEVEMENT UNLOCKED";

    /// <summary>The widest a banner gets, in UI units (240 by default); it is never wider than the view less a margin.</summary>
    public float MaxWidth { get; set; } = 240;

    /// <summary>
    /// Draws the banner in the game's own look; null (the default) draws the theme's panel with the icon, the heading
    /// in the accent colour, the name and the description, sliding in from the edge of the view it is nearest to.
    /// </summary>
    public AchievementBannerSkin? Skin { get; set; }

    /// <summary>False: a banner never takes a press from what is under it.</summary>
    public override bool BlocksPointer => false;

    /// <inheritdoc/>
    protected internal override void Update(float dt) => Queue.Update(dt);

    /// <inheritdoc/>
    protected internal override void HashState(StateHasher hash)
    {
        hash.Add(Queue);
        hash.Add(Queue.Current?.Id);
    }

    /// <summary>The banner's size for the achievement that shows; nothing while none does.</summary>
    protected override Vector2 MeasureContent(UiContext context)
    {
        if (Queue.Current is not { } a) return Vector2.Zero;
        var font = context.Font;
        float u = context.Unit, view = Root?.Size.X ?? 0;
        if (_laidOut == (a, font, view, _heading)) return _size;
        float icon = IconRoom(a, u);
        float maxText = MathF.Min(view - 16 * u, MaxWidth) - 16 * u - icon;
        _description = a.Description.Length == 0 ? [] : [.. font.Wrap(a.Description, maxText).Take(2)];
        float textWidth = MathF.Max(font.MeasureWidth(_heading), font.MeasureWidth(a.Name));
        foreach (string line in _description) textWidth = MathF.Max(textWidth, font.MeasureWidth(line));
        float pitch = font.LineHeight + u;
        _size = new Vector2(textWidth + 16 * u + icon, 8 * u + pitch * (2 + _description.Length));
        _laidOut = (a, font, view, _heading);
        return _size;
    }

    private static float IconRoom(Achievement a, float unit) => a.Icon is { } s ? MathF.Max(s.Width, s.Height) + 6 * unit : 0;

    /// <inheritdoc/>
    protected override void DrawContent(IRenderer renderer, UiContext context)
    {
        if (Queue.Current is not { } a || Bounds.Width <= 0) return;
        MeasureContent(context);
        var view = Root?.Size ?? new Vector2(renderer.Width, renderer.Height);
        if (Skin is { } skin)
        {
            skin(renderer, context, new AchievementBannerState(Bounds, a, _heading, _description, Queue.Shown, Queue.Time, view));
            return;
        }
        var font = context.Font;
        var theme = context.Theme;
        float u = context.Unit, pitch = font.LineHeight + u, icon = IconRoom(a, u);
        // It slides in from the edge of the view it is nearest to, and out the same way.
        float shown = Ease.OutCubic(Queue.Shown);
        bool fromTop = Bounds.Y + Bounds.Height / 2 <= view.Y / 2;
        float y0 = fromTop ? MathX.Lerp(-Bounds.Height - 2 * u, Bounds.Y, shown) : MathX.Lerp(view.Y + 2 * u, Bounds.Y, shown);
        var box = new RectF(Bounds.X, MathF.Round(y0), Bounds.Width, Bounds.Height);
        renderer.Panel(box, theme.Panel);
        if (a.Icon is { } sprite) renderer.Draw(sprite, new Vector2(box.X + 8 * u, MathF.Round(box.Y + (box.Height - sprite.Height) / 2)) + sprite.Origin);
        float x = box.X + 8 * u + icon, y = box.Y + 5 * u;
        var shadow = new Vector2(u);
        font.DrawShadowed(renderer, _heading, new Vector2(x, y), theme.Accent, theme.TextShadow, shadow);
        font.DrawShadowed(renderer, a.Name, new Vector2(x, y + pitch), theme.Text, theme.TextShadow, shadow);
        for (int i = 0; i < _description.Length; i++)
            font.Draw(renderer, _description[i], new Vector2(x, y + pitch * (2 + i)), theme.Muted);
    }
}

/// <summary>A row of an achievement list when it is drawn, as its skin receives it (<see cref="AchievementRowSkin"/>).</summary>
/// <param name="Bounds">Where the row is, in the root's units.</param>
/// <param name="Status">The achievement, its progress and whether it is unlocked.</param>
/// <param name="Index">The achievement's place in the catalog.</param>
/// <param name="Selected">Whether the cursor is on the row.</param>
/// <param name="Secret">Whether the achievement is hidden and still locked: its name and description are not to be shown.</param>
/// <param name="Focused">Whether the list has the focus.</param>
public readonly record struct AchievementRowState(RectF Bounds, AchievementStatus Status, int Index, bool Selected, bool Secret, bool Focused);

/// <summary>
/// Draws one row of an <see cref="AchievementList"/> in the game's own look, from its <paramref name="state"/>. Set on
/// <see cref="AchievementList.RowSkin"/>; the list keeps its cursor, its window and the rows' places.
/// </summary>
/// <param name="renderer">The renderer of the view the list is drawn in.</param>
/// <param name="context">The font, the theme, the layout unit and the root's clock.</param>
/// <param name="state">The row's bounds and the achievement's state.</param>
public delegate void AchievementRowSkin(IRenderer renderer, in UiContext context, in AchievementRowState state);

/// <summary>
/// The list of a game's achievements: a box with a title, the count of unlocked ones, and a row per achievement with
/// its icon, name, description and state (unlocked ones lit, locked ones dimmed, a bar under the progressive ones,
/// secrets shown as a placeholder). The cursor moves with up and down and stops at the ends, and the rows scroll to
/// keep it in sight (<see cref="Cursor"/>, a <see cref="MenuCursor"/>); a press on a row puts the cursor there and the
/// wheel moves it. By default it fills the view less a margin; give it a <see cref="Widget.Width"/> and a
/// <see cref="Widget.Height"/> for another size. It takes the focus. The look is the theme's, or the game's own row by
/// row with <see cref="RowSkin"/>.
/// </summary>
/// <example>
/// A screen over the title, closed with cancel or confirm:
/// <code>
/// sealed class AchievementsScreen : Scene
/// {
///     public override bool IsOverlay =&gt; true;
///     public override void Enter() =&gt; Widgets.Content = new AchievementList(Game.Achievements);
///     public override void Update(float dt)
///     {
///         if (Input.Pressed("cancel") || Input.Pressed("confirm")) Game.Scenes.Pop();
///     }
///     public override void Draw(IRenderer r) =&gt; r.FillRect(new RectF(0, 0, r.Width, r.Height), Color.Black.WithAlpha(0.55f));
/// }
/// </code>
/// </example>
public sealed class AchievementList : Widget
{
    private readonly AchievementTracker _tracker;
    private int _first;
    private bool _usedVertical;
    private char[] _fit = new char[64];

    /// <summary>A list of the achievements of <paramref name="tracker"/>, in catalog order.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="tracker"/> is null.</exception>
    public AchievementList(AchievementTracker tracker)
    {
        _tracker = tracker ?? throw new ArgumentNullException(nameof(tracker));
        Cursor = new MenuCursor(tracker.Count) { Wrap = false };
    }

    /// <summary>
    /// The list's cursor: <see cref="MenuCursor.Index"/> is the highlighted achievement in catalog order and
    /// <see cref="MenuCursor.Moved"/> is raised when it moves (for a sound). It stops at the ends
    /// (<see cref="MenuCursor.Wrap"/> is off; turn it on to go round).
    /// </summary>
    public MenuCursor Cursor { get; }

    /// <summary>The highlighted achievement, in catalog order.</summary>
    public int Selected => Cursor.Index;

    /// <summary>The first achievement shown: the rows scroll just enough to keep the cursor in sight.</summary>
    public int FirstVisible => _first;

    /// <summary>How many rows fit in the list at its current size (at least one).</summary>
    public int VisibleRows { get; private set; } = 1;

    /// <summary>The heading ("ACHIEVEMENTS" by default). Null counts as empty.</summary>
    public string Title { get => _title; set => _title = value ?? ""; }
    private string _title = "ACHIEVEMENTS";

    /// <summary>The state shown for a locked achievement without progress ("LOCKED" by default).</summary>
    public string LockedLabel { get => _locked; set => _locked = value ?? ""; }
    private string _locked = "LOCKED";

    /// <summary>The state shown for an unlocked achievement ("UNLOCKED" by default).</summary>
    public string UnlockedLabel { get => _unlocked; set => _unlocked = value ?? ""; }
    private string _unlocked = "UNLOCKED";

    /// <summary>What stands for the name of a secret achievement (<see cref="Achievement.Hidden"/>) until it is unlocked ("???" by default); its description and progress are not shown.</summary>
    public string SecretLabel { get => _secret; set => _secret = value ?? ""; }
    private string _secret = "???";

    /// <summary>Draws each row in the game's own look; null (the default) draws the built-in row in the theme's colours.</summary>
    public AchievementRowSkin? RowSkin { get; set; }

    /// <inheritdoc/>
    public override bool Focusable => true;

    /// <summary>The view less a margin of 8 layout units on every side.</summary>
    protected override Vector2 MeasureContent(UiContext context)
    {
        var view = Root?.Size ?? Vector2.Zero;
        return new Vector2(MathF.Max(0, view.X - 16 * context.Unit), MathF.Max(0, view.Y - 16 * context.Unit));
    }

    private float Pitch(in UiContext context) => context.Font.LineHeight + context.Unit;
    private float RowHeight(in UiContext context) => Pitch(context) * 2 + 7 * context.Unit;
    private float RowsTop(in UiContext context) => Bounds.Y + 8 * context.Unit + Pitch(context) + 4 * context.Unit;

    /// <inheritdoc/>
    protected override void ArrangeContent(RectF bounds, UiContext context) =>
        VisibleRows = Math.Max(1, (int)((bounds.Bottom - 6 * context.Unit - RowsTop(context)) / RowHeight(context)));

    /// <summary>Moves the cursor with the direction actions (opposite ones cancel out) and scrolls the rows to it.</summary>
    protected internal override void Update(float dt)
    {
        Cursor.Count = _tracker.Count;
        _usedVertical = false;
        if (IsFocused && IsEnabledInTree && Root is { } root)
        {
            var names = root.Input.Names;
            bool up = root.Input.Pressed(root.Actions.NameOf(UiAction.Up, names)), down = root.Input.Pressed(root.Actions.NameOf(UiAction.Down, names));
            // Both at once cancel out and stay with the list; at an end the press is left for the focus to move on.
            _usedVertical = (up && down) || Cursor.Move(root.Input, root.Actions);
        }
        _first = Cursor.Top(VisibleRows);
    }

    /// <summary>Up and down belong to the list while its cursor can move.</summary>
    protected internal override bool OnAction(UiAction action) => action is UiAction.Up or UiAction.Down && _usedVertical;

    /// <inheritdoc/>
    protected internal override void OnPointerDown(Vector2 position)
    {
        if (Root is not { Font: { } font } root) return;
        float unit = UiTheme.Unit(font), pitch = font.LineHeight + unit;
        float top = Bounds.Y + 8 * unit + pitch + 4 * unit, rowHeight = pitch * 2 + 7 * unit;
        if (position.Y < top) return;
        int row = (int)((position.Y - top) / rowHeight);
        if (row < VisibleRows) Cursor.MoveTo(_first + row);
        _first = Cursor.Top(VisibleRows);
    }

    /// <summary>A notch of the wheel moves the cursor one achievement.</summary>
    protected internal override bool OnWheel(Vector2 delta)
    {
        if (delta.Y == 0) return false;
        bool moved = Cursor.Move(delta.Y > 0 ? UiAction.Up : UiAction.Down);
        _first = Cursor.Top(VisibleRows);
        return moved;
    }

    /// <inheritdoc/>
    protected internal override void HashState(StateHasher hash) => hash.Add(Cursor);

    /// <inheritdoc/>
    protected override void DrawContent(IRenderer renderer, UiContext context)
    {
        var font = context.Font;
        var theme = context.Theme;
        float u = context.Unit, pitch = Pitch(context);
        var panel = Bounds;
        if (theme.PanelSkin is { } box) box(renderer, context, new ControlState(panel, "", IsEnabledInTree, IsFocused, IsHovered, IsPressed, FocusTime));
        else renderer.Panel(panel, theme.Panel);

        int total = _tracker.Count, unlocked = 0;
        var catalog = _tracker.Catalog;
        for (int i = 0; i < total; i++)
            if (_tracker.IsUnlocked(catalog[i].Id)) unlocked++;
        font.DrawShadowed(renderer, _title, new Vector2(panel.X + 8 * u, panel.Y + 6 * u), theme.Accent, theme.TextShadow, new Vector2(u));
        Span<char> count = stackalloc char[24];
        ReadOnlySpan<char> counted = Ratio(count, unlocked, total);
        font.DrawShadowed(renderer, counted, new Vector2(panel.Right - 8 * u - font.MeasureWidth(counted), panel.Y + 6 * u), theme.Text, theme.TextShadow, new Vector2(u));

        // The window as the last update left it, kept inside the list as it is now; drawing changes nothing.
        float rowHeight = RowHeight(context), top = RowsTop(context);
        int visible = VisibleRows, selected = Math.Clamp(Cursor.Index, 0, Math.Max(0, total - 1));
        int first = Math.Clamp(_first, Math.Max(0, selected - visible + 1), selected);
        for (int i = first; i < Math.Min(total, first + visible); i++)
        {
            var status = _tracker.Get(catalog[i].Id);
            var row = new RectF(panel.X + 4 * u, top + (i - first) * rowHeight, panel.Width - 8 * u, rowHeight - 2 * u);
            var state = new AchievementRowState(row, status, i, i == selected, status.Definition.Hidden && !status.Unlocked, IsFocused);
            if (RowSkin is { } skin) skin(renderer, context, state);
            else DrawRow(renderer, context, state);
        }
        if (first > 0) font.Draw(renderer, "^", new Vector2(panel.Right - 10 * u, top - 4 * u), theme.Accent);
        if (first + visible < total) font.Draw(renderer, "v", new Vector2(panel.Right - 10 * u, panel.Bottom - pitch), theme.Accent);
    }

    private void DrawRow(IRenderer r, in UiContext context, in AchievementRowState state)
    {
        var font = context.Font;
        var theme = context.Theme;
        float u = context.Unit, pitch = Pitch(context);
        var row = state.Bounds;
        var s = state.Status;
        var shadow = new Vector2(u);
        if (state.Selected) r.DrawRect(row, theme.Accent, u);
        float x = row.X + 5 * u;
        if (s.Definition.Icon is { } icon)
        {
            r.Draw(icon, new Vector2(x, MathF.Round(row.Y + (row.Height - icon.Height) / 2)) + icon.Origin, s.Unlocked ? null : theme.Muted);
            x += icon.Width + 5 * u;
        }
        bool progress = s.IsProgressive && !s.Unlocked && !state.Secret;
        Span<char> counted = stackalloc char[24];
        ReadOnlySpan<char> label = progress ? Ratio(counted, s.Progress, s.Goal) : s.Unlocked ? _unlocked : _locked;
        float labelX = row.Right - 5 * u - font.MeasureWidth(label);
        font.DrawShadowed(r, label, new Vector2(labelX, row.Y + 3 * u), s.Unlocked ? theme.Accent : theme.Muted, theme.TextShadow, shadow);
        font.DrawShadowed(r, Fit(font, state.Secret ? _secret : s.Definition.Name, labelX - 6 * u - x), new Vector2(x, row.Y + 3 * u), s.Unlocked ? theme.Accent : theme.Text, theme.TextShadow, shadow);
        if (!state.Secret) font.Draw(r, Fit(font, s.Definition.Description, row.Right - 5 * u - x), new Vector2(x, row.Y + 3 * u + pitch), theme.Muted);
        if (progress)
        {
            var bar = new RectF(x, row.Bottom - 3 * u, row.Right - 5 * u - x, 2 * u);
            r.FillRect(bar, theme.TextShadow);
            r.FillRect(bar with { Width = MathF.Round(bar.Width * s.Fraction) }, theme.Accent);
        }
    }

    /// <summary>
    /// "<paramref name="count"/>/<paramref name="of"/>" written into <paramref name="buffer"/>. Each number is formatted
    /// on its own: an interpolated string boxes its integers in code the JIT has not optimized (issue #274).
    /// </summary>
    private static ReadOnlySpan<char> Ratio(Span<char> buffer, int count, int of)
    {
        count.TryFormat(buffer, out int a);
        buffer[a] = '/';
        of.TryFormat(buffer[(a + 1)..], out int b);
        return buffer[..(a + 1 + b)];
    }

    /// <summary><paramref name="text"/>, or its beginning and "..." when it is wider than <paramref name="width"/>; written into a buffer the list keeps.</summary>
    private ReadOnlySpan<char> Fit(IFont font, string text, float width)
    {
        if (font.MeasureWidth(text) <= width) return text;
        if (_fit.Length < text.Length + 3) _fit = new char[text.Length + 3];
        text.CopyTo(_fit);
        for (int n = text.Length - 1; n > 0; n--)
        {
            int kept = text.AsSpan(0, n).TrimEnd().Length;
            _fit.AsSpan(kept, 3).Fill('.');
            var cut = _fit.AsSpan(0, kept + 3);
            if (font.MeasureWidth(cut) <= width) return cut;
        }
        return default;
    }
}

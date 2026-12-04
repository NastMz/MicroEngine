using MicroEngine.Kernel;

namespace MicroEngine.UI;

/// <summary>
/// Notices shown one at a time: an unlock banner, a "saved" mark, a pickup line. It keeps which one shows, for how
/// long, how far in or out it is, and the ones waiting behind it; it holds no look and draws nothing. Advance it with
/// the clock of whatever shows it: a widget of the game's own widgets (<c>Game.Overlay</c>) stays up while scenes
/// change. <c>AchievementBanner</c> shows a game's unlocks with one.
/// </summary>
/// <typeparam name="T">What a notice is: a text, an achievement, a record of the game's own.</typeparam>
/// <example>
/// <code>
/// var notices = new NoticeQueue&lt;string&gt; { ShowTime = 2f };
/// notices.Show("SAVED");
/// // every update
/// notices.Update(dt);
/// // drawing
/// if (notices.Showing) Font.Draw(r, notices.Current!, new Vector2(4, -10 + 14 * Ease.OutCubic(notices.Shown)), Gold);
/// </code>
/// </example>
public sealed class NoticeQueue<T> : IStateHashed
{
    private readonly Queue<T> _queue = new();

    /// <summary>Seconds each notice stays, its way in and its way out included (3.4 by default).</summary>
    public float ShowTime { get; set; } = 3.4f;

    /// <summary>Seconds a notice takes to come in, and to go out (0.25 by default); zero or less shows it at once.</summary>
    public float SlideTime { get; set; } = 0.25f;

    /// <summary>
    /// The most notices that wait behind the one that shows; null (the default) is no limit. A notice shown while that
    /// many wait is dropped and counted in <see cref="Dropped"/>: a hundred unlocks in one update would otherwise
    /// queue minutes of banners.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is negative.</exception>
    public int? MaxPending
    {
        get => _maxPending;
        set
        {
            if (value < 0) throw new ArgumentOutOfRangeException(nameof(value), value, "A queue's limit is zero or more.");
            _maxPending = value;
        }
    }
    private int? _maxPending;

    /// <summary>How many notices were dropped because <see cref="MaxPending"/> were waiting, since the queue was made or cleared.</summary>
    public int Dropped { get; private set; }

    /// <summary>Whether a notice is showing.</summary>
    public bool Showing { get; private set; }

    /// <summary>The notice that shows; the default of <typeparamref name="T"/> (null for a class) while none does.</summary>
    public T? Current { get; private set; }

    /// <summary>How many notices wait behind the one that shows.</summary>
    public int Pending => _queue.Count;

    /// <summary>Seconds the notice that shows has been up; zero while none shows.</summary>
    public float Time { get; private set; }

    /// <summary>
    /// How far in the notice is, from 0 (out of sight) to 1 (in place): it rises over the first
    /// <see cref="SlideTime"/> seconds, stays at 1 and falls over the last <see cref="SlideTime"/>. Linear: give it to
    /// an easing function for the motion (<c>Ease.OutCubic(queue.Shown)</c>), or use it as an opacity. Zero while
    /// nothing shows.
    /// </summary>
    public float Shown => !Showing ? 0 : SlideTime > 0 ? Math.Clamp(MathF.Min(Time, ShowTime - Time) / SlideTime, 0, 1) : 1;

    /// <summary>Raised when a notice starts showing, at once or when its turn comes (for a sound).</summary>
    public event Action<T>? Started;

    /// <summary>
    /// Queues <paramref name="notice"/>; it shows at once when no other does. While <see cref="MaxPending"/> notices
    /// wait it is dropped instead.
    /// </summary>
    public void Show(T notice)
    {
        if (Showing && _maxPending is { } max && _queue.Count >= max)
        {
            Dropped++;
            return;
        }
        _queue.Enqueue(notice);
        if (!Showing) Next();
    }

    /// <summary>
    /// Advances the notice that shows by <paramref name="dt"/> seconds; when it has been up <see cref="ShowTime"/> the
    /// next one takes its place, starting from zero. Nothing happens while none shows.
    /// </summary>
    public void Update(float dt)
    {
        if (!Showing) return;
        Time += dt;
        if (Time >= ShowTime) Next();
    }

    /// <summary>Drops the notice that shows and the ones waiting.</summary>
    public void Clear()
    {
        _queue.Clear();
        Showing = false;
        Current = default;
        Time = 0;
        Dropped = 0;
    }

    private void Next()
    {
        Time = 0;
        if (_queue.TryDequeue(out var next))
        {
            (Showing, Current) = (true, next);
            Started?.Invoke(next);
        }
        else (Showing, Current) = (false, default);
    }

    /// <summary>Adds whether a notice shows, how long it has been up and how many wait to a state hash: a rule may wait for a notice to leave.</summary>
    public void HashState(StateHasher hash)
    {
        ArgumentNullException.ThrowIfNull(hash);
        hash.Add(Showing);
        hash.Add(Time);
        hash.Add(_queue.Count);
    }
}

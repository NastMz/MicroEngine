namespace MicroEngine;

/// <summary>How a <see cref="Timers"/> counts seconds.</summary>
public enum TimeCounting
{
    /// <summary>
    /// The exact rule: <c>seconds x R</c> updates at R updates a second, wherever in a run the timer is added. What a
    /// new game wants.
    /// </summary>
    Exact,
    /// <summary>
    /// A clock kept as a single-precision sum of the steps, and a timer due at <c>clock + seconds</c> worked out in
    /// single precision when it is added: the scheduler a game writes by hand (<c>time += dt</c>, a list of times,
    /// <c>if (at &gt; time) continue</c>). A delay whose product with the rate is whole then takes N or N + 1 updates
    /// depending on where the clock stands. A repeating timer moves its time on by the interval at every call and is
    /// called while that time is not above the clock, once for every interval that passed: a scheduler that looks
    /// once an update calls on the same updates for any interval that is not shorter than the step. For a game that
    /// moves such a scheduler here and keeps every update.
    /// </summary>
    Summed,
}

/// <summary>
/// How many updates a time in seconds takes at a fixed step, by each of the ways seconds are counted: the engine's exact
/// rule, and the three loops a game writes by hand. It turns a time written in seconds into the count for a piece that
/// takes updates (<c>AfterSteps</c>, <c>EverySteps</c>, <c>Wait.Steps</c>, <c>AddSteps</c>), so a length keeps being
/// written in seconds and a hand-kept timer moves onto the engine without changing the update it ends on.
/// </summary>
/// <remarks>
/// <para>
/// The counts hold for a step that stays the same (a fixed update rate, no slow motion while the time runs), and for a
/// hand-kept timer that starts from zero; a clock that keeps running between timers is <see cref="TimeCounting.Summed"/>
/// on a <see cref="Timers"/>, and a time in a state is <c>StateMachine.SummedTime</c>.
/// </para>
/// <para>
/// Every count returns or throws for any pair of numbers: a time or a step that is not one (negative, infinite, not
/// a number, a step of zero) and a count that an <c>int</c> does not hold or that single precision never reaches
/// are <see cref="ArgumentOutOfRangeException"/>, so a step read from a corrupt file cannot stall a game here.
/// </para>
/// <para>
/// Which piece counts how: timers and a machine's <c>After</c> follow <see cref="Exact"/>; a tween's length follows
/// <see cref="SummedTo"/>; <c>Wait.Seconds</c> follows <see cref="CountedDown"/>.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// // The heartbeat was: if ((_beat -= dt) &lt;= 0) { _beat = 0.9f; Beat(); }      55 updates at 60 a second
/// Timers.EverySteps(StepCount.CountedDown(0.9f, EngineStep), Beat);
/// // A wait that follows the exact rule instead of counting down:              60 updates, not 61
/// yield return Wait.Steps(StepCount.Exact(1f, EngineStep));
/// </code>
/// </example>
public static class StepCount
{
    /// <summary>
    /// The engine's rule, which timers and a state machine's <c>After</c> follow: <c>seconds / step</c> updates when that
    /// is a whole number, the next whole number when it is not; zero seconds is one update.
    /// </summary>
    /// <param name="seconds">The time, zero or more.</param>
    /// <param name="step">The step of every update, in seconds (<c>Scene.EngineStep</c>, or what <c>Update</c> receives).</param>
    /// <exception cref="ArgumentOutOfRangeException">An argument is not a finite number in its range, or the count does not fit an <c>int</c>.</exception>
    public static int Exact(float seconds, float step)
    {
        Check(seconds, step);
        double meant = StepClock.Meant(seconds), counted = StepClock.Counted(step);
        // A quotient past what an int holds is refused before anything is counted: turned into a whole number it
        // would stop at the largest one, and a count from there would never get to the time.
        double quotient = meant / counted;
        if (!(quotient < int.MaxValue)) throw TooMany(seconds, step);
        long updates = Math.Max(1, (long)Math.Floor(quotient) - 2);
        var clock = new StepClock();
        clock.Advance(step);
        // The same comparison a timer makes, at the time `updates` updates of this step add up to.
        while (updates * counted < meant - clock.ReachAt(meant, updates * counted))
            if (++updates > int.MaxValue) throw TooMany(seconds, step);
        return (int)updates;
    }

    /// <summary>
    /// The loop <c>t += step; if (t &gt; seconds)</c> from <c>t = 0</c>, in single precision: the update on which the sum is
    /// first above the time.
    /// </summary>
    /// <param name="seconds">The time, zero or more.</param>
    /// <param name="step">The step of every update, in seconds.</param>
    /// <exception cref="ArgumentOutOfRangeException">An argument is not a finite number in its range, or the sum never gets there in single precision.</exception>
    public static int SummedPast(float seconds, float step)
    {
        Check(seconds, step);
        float t = 0;
        for (int update = 1; ; update++)
        {
            float next = t + step;
            if (next > seconds) return update;
            t = Advanced(t, next, seconds, step, update);
        }
    }

    /// <summary>
    /// The loop <c>t += step; if (t &gt;= seconds)</c> from <c>t = 0</c>, in single precision: the update on which the sum
    /// first reaches the time. It is how long a tween of <paramref name="seconds"/> lasts after it is added.
    /// </summary>
    /// <param name="seconds">The time, zero or more.</param>
    /// <param name="step">The step of every update, in seconds.</param>
    /// <exception cref="ArgumentOutOfRangeException">An argument is not a finite number in its range, or the sum never gets there in single precision.</exception>
    public static int SummedTo(float seconds, float step)
    {
        Check(seconds, step);
        float t = 0;
        for (int update = 1; ; update++)
        {
            float next = t + step;
            if (next >= seconds) return update;
            t = Advanced(t, next, seconds, step, update);
        }
    }

    /// <summary>
    /// The loop <c>t -= step; if (t &lt;= 0)</c> from <c>t = seconds</c>, in single precision: the update on which a
    /// countdown runs out. It is how long <c>Wait.Seconds(seconds)</c> lasts.
    /// </summary>
    /// <param name="seconds">The time, zero or more.</param>
    /// <param name="step">The step of every update, in seconds.</param>
    /// <exception cref="ArgumentOutOfRangeException">An argument is not a finite number in its range, or the countdown never runs out in single precision.</exception>
    public static int CountedDown(float seconds, float step)
    {
        Check(seconds, step);
        float t = seconds;
        for (int update = 1; ; update++)
        {
            float next = t - step;
            if (next <= 0) return update;
            t = Advanced(t, next, seconds, step, update);
        }
    }

    private static void Check(float seconds, float step)
    {
        if (!(seconds >= 0) || float.IsInfinity(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "A time is zero or more seconds.");
        if (!StepClock.IsTime(step)) throw new ArgumentOutOfRangeException(nameof(step), step, "A step is above zero seconds.");
    }

    private static float Advanced(float t, float next, float seconds, float step, int update)
    {
        if (next == t || update == int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(seconds), seconds, $"A single-precision count of steps of {step} s never gets to {seconds} s.");
        return next;
    }

    private static ArgumentOutOfRangeException TooMany(float seconds, float step) =>
        new(nameof(seconds), seconds, $"{seconds} s in steps of {step} s is more updates than an int holds.");
}

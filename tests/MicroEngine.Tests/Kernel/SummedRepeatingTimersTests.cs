namespace MicroEngine.Tests.Kernel;

/// <summary>
/// A repeating timer of a <see cref="Timers"/> that counts <see cref="TimeCounting.Summed"/>, against the schedulers a
/// game writes by hand, at several update rates and for intervals below, equal to and above the step.
/// </summary>
[TestClass]
public sealed class SummedRepeatingTimersTests
{
    private const int Updates = 20000;

    private static readonly int[] Rates = [50, 60, 120, 144];

    /// <summary>The intervals tried at a rate: well below the step, just below it, the step itself, just above it and well above.</summary>
    private static float[] Intervals(int rate)
    {
        float step = 1f / rate;
        return [0.001f, step * 0.3f, step * 0.96f, 0.016f, step, step * 1.04f, step * 2.4f, 0.1f, 0.9f];
    }

    /// <summary>How many times a summed <c>Every(interval)</c> is called on each update.</summary>
    private static int[] Engine(float interval, float step)
    {
        var timers = new Timers(TimeCounting.Summed);
        var calls = new int[Updates + 1];
        int update = 0;
        timers.Every(interval, () => calls[update]++);
        for (update = 1; update <= Updates; update++) timers.Update(step);
        return calls;
    }

    /// <summary>The scheduler the summed set stands for: a time on a clock that keeps running, moved on by the interval at every call.</summary>
    private static int[] ClockAndTimes(float interval, float step, bool everyIntervalThatPassed)
    {
        var calls = new int[Updates + 1];
        float time = 0;
        float at = time + interval;
        for (int update = 1; update <= Updates; update++)
        {
            time += step;
            if (everyIntervalThatPassed)
            {
                while (!(at > time)) { calls[update]++; at += interval; }
            }
            else if (!(at > time)) { calls[update]++; at += interval; }
        }
        return calls;
    }

    /// <summary>Another scheduler kept by hand, which the summed set does not stand for: time gathered and taken away an interval at a time.</summary>
    private static int[] GatheredTime(float interval, float step)
    {
        var calls = new int[Updates + 1];
        float gathered = 0;
        for (int update = 1; update <= Updates; update++)
        {
            gathered += step;
            while (gathered >= interval) { gathered -= interval; calls[update]++; }
        }
        return calls;
    }

    private static int FirstDifference(int[] a, int[] b)
    {
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return i;
        return -1;
    }

    [TestMethod]
    public void A_summed_repeating_timer_is_called_as_the_clock_and_times_scheduler_calls_every_interval_that_passed()
    {
        foreach (int rate in Rates)
        {
            float step = 1f / rate;
            foreach (float interval in Intervals(rate))
            {
                int[] engine = Engine(interval, step), byHand = ClockAndTimes(interval, step, everyIntervalThatPassed: true);
                int at = FirstDifference(engine, byHand);
                Assert.AreEqual(-1, at, $"{interval} s at {rate} updates a second: update {at}, timer {(at < 0 ? 0 : engine[at])}, by hand {(at < 0 ? 0 : byHand[at])}");
            }
        }
    }

    [TestMethod]
    public void A_scheduler_that_calls_once_an_update_is_the_same_only_while_the_interval_is_not_under_the_step()
    {
        foreach (int rate in Rates)
        {
            float step = 1f / rate;
            foreach (float interval in Intervals(rate))
            {
                int[] engine = Engine(interval, step), onceAnUpdate = ClockAndTimes(interval, step, everyIntervalThatPassed: false);
                int at = FirstDifference(engine, onceAnUpdate);
                if (interval >= step)
                {
                    Assert.AreEqual(-1, at, $"{interval} s at {rate} updates a second: update {at}");
                    Assert.AreEqual(1, engine.Max(), $"{interval} s at {rate} updates a second: calls in one update");
                }
                else
                {
                    // Under the step that scheduler falls behind for good and calls on every update; the timer calls
                    // every interval that passed.
                    Assert.AreNotEqual(-1, at, $"{interval} s at {rate} updates a second");
                    Assert.AreEqual(Updates, onceAnUpdate.Sum(), $"{interval} s at {rate} updates a second, once an update");
                    Assert.IsTrue(engine.Sum() > Updates && engine.Max() >= 2, $"{interval} s at {rate} updates a second: {engine.Sum()} calls");
                }
            }
        }
    }

    [TestMethod]
    public void Sixteen_thousandths_of_a_second_is_one_or_two_calls_an_update_at_50_and_60_and_one_at_most_at_120_and_144()
    {
        foreach (var (rate, most, calls) in new[] { (50, 2, 24998), (60, 2, 20830), (120, 1, 10414), (144, 1, 8679) })
        {
            int[] engine = Engine(0.016f, 1f / rate);
            Assert.AreEqual(most, engine.Max(), $"at {rate} updates a second");
            Assert.AreEqual(calls, engine.Sum(), $"at {rate} updates a second");
            Assert.AreEqual(-1, FirstDifference(engine, ClockAndTimes(0.016f, 1f / rate, everyIntervalThatPassed: true)), $"at {rate} updates a second");
        }
    }

    [TestMethod]
    public void By_the_exact_rule_the_calls_of_an_interval_under_the_step_can_be_worked_out()
    {
        // The n-th call is on update n x seconds x R, rounded up: by update u there were u / (seconds x R) calls, rounded down.
        foreach (int rate in Rates)
        {
            var timers = new Timers();
            int calls = 0;
            timers.Every(0.016f, () => calls++);
            decimal updatesACall = 0.016m * rate;
            for (int update = 1; update <= 3000; update++)
            {
                timers.Update(1f / rate);
                Assert.AreEqual((int)Math.Floor(update / updatesACall), calls, $"at {rate} updates a second, by update {update}");
            }
        }
    }
}

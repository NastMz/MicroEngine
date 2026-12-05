using System.Collections;
using MicroEngine.Kernel;
using MicroEngine.Scenes;

namespace MicroEngine.Tests.Kernel;

/// <summary>
/// The ways seconds are counted, named (<see cref="StepCount"/>), each checked against the piece that counts that way
/// and against a real loop; and timers that pause and that start at once.
/// </summary>
[TestClass]
public sealed class FlowTimeTests
{
    private enum S { Wait, Done }

    private static readonly int[] Rates = [60, 50, 144, 30, 120];

    private static int LoopPast(float seconds, float dt)
    {
        float t = 0;
        for (int update = 1; ; update++) { t += dt; if (t > seconds) return update; }
    }

    private static int LoopTo(float seconds, float dt)
    {
        float t = 0;
        for (int update = 1; ; update++) { t += dt; if (t >= seconds) return update; }
    }

    private static int LoopDown(float seconds, float dt)
    {
        float t = seconds;
        for (int update = 1; ; update++) { if ((t -= dt) <= 0) return update; }
    }

    private static List<float> GameSeconds()
    {
        var seconds = new List<float> { 0.05f, 0.45f, 0.5f, 0.6f, 0.18f, 0.22f, 0.25f, 0.26f, 0.35f, 1f, 7f, 12.5f };
        foreach (var (_, s, _) in MachineTimeTests.RecordedThresholds) seconds.Add(s);
        return seconds;
    }

    [TestMethod]
    public void The_three_hand_written_loops_are_counted_as_a_real_loop_counts_them_at_any_rate()
    {
        foreach (int rate in Rates)
        {
            float dt = 1f / rate;
            foreach (float s in GameSeconds())
            {
                Assert.AreEqual(LoopPast(s, dt), StepCount.SummedPast(s, dt), $"t > {s} at {rate}");
                Assert.AreEqual(LoopTo(s, dt), StepCount.SummedTo(s, dt), $"t >= {s} at {rate}");
                Assert.AreEqual(LoopDown(s, dt), StepCount.CountedDown(s, dt), $"countdown from {s} at {rate}");
            }
        }
    }

    [TestMethod]
    public void The_demos_recorded_timers_come_out_of_their_seconds()
    {
        const float dt = 1f / 60f;
        foreach (var (game, seconds, recorded) in MachineTimeTests.RecordedThresholds)
            Assert.AreEqual(recorded, StepCount.SummedPast(seconds, dt), $"{game}: {seconds} s");

        // Courtyard Key's Warden: six thresholds one update after the exact rule, four on it.
        (float Seconds, int Game, int Rule)[] warden =
            [(1.6f, 97, 96), (1.4f, 85, 84), (0.9f, 55, 54), (0.7f, 43, 42), (2.4f, 145, 144), (1.8f, 109, 108), (0.5f, 30, 30), (0.45f, 27, 27), (0.6f, 36, 36), (0.05f, 3, 3)];
        foreach (var (seconds, game, rule) in warden)
        {
            Assert.AreEqual(game, StepCount.SummedPast(seconds, dt), $"the Warden's {seconds} s");
            Assert.AreEqual(rule, StepCount.Exact(seconds, dt), $"{seconds} s by the rule");
        }

        // Meadow Run's phases.
        (float Seconds, int Game)[] meadow = [(1.9f, 115), (2.0f, 121), (2.4f, 145), (4.2f, 253)];
        foreach (var (seconds, game) in meadow) Assert.AreEqual(game, StepCount.SummedPast(seconds, dt), $"Meadow Run's {seconds} s");

        // Courtyard Key's heartbeat and ambience: countdowns.
        (float Seconds, int Game, int Rule)[] periods = [(0.9f, 55, 54), (0.2f, 13, 12), (0.25f, 16, 15), (1f, 61, 60), (0.18f, 11, 11), (0.22f, 14, 14), (0.35f, 21, 21)];
        foreach (var (seconds, game, rule) in periods)
        {
            Assert.AreEqual(game, StepCount.CountedDown(seconds, dt), $"a countdown of {seconds} s");
            Assert.AreEqual(rule, StepCount.Exact(seconds, dt), $"{seconds} s by the rule");
        }
    }

    /// <summary>
    /// The sixteen thresholds of Neon Rift's record: nine fall one update after the rule at 60 updates a second (eight
    /// compared with <c>&gt;</c>, 1.2 s with <c>&gt;=</c>), the rest on it. Each comes out of its seconds, at 60 as
    /// recorded and at two other rates as a real loop counts it, and a machine leaves on that update by its summed time.
    /// </summary>
    [TestMethod]
    public void Neon_rifts_thresholds_come_out_of_their_seconds_at_three_rates()
    {
        (float Seconds, bool Reaching, int At60)[] thresholds =
        [
            (2.6f, false, 157), (1.3f, false, 79), (2.4f, false, 145), (3.2f, false, 193), (1.0f, false, 61),
            (2.8f, false, 169), (4f, false, 241), (2.2f, false, 133), (1.2f, true, 73),
            (5.5f, false, 0), (0.6f, false, 0), (0.35f, false, 0), (0.2f, false, 0), (0.7f, true, 0), (1.2f, false, 0),
            (0.9f, false, 0),
        ];
        foreach (int rate in new[] { 60, 50, 144 })
        {
            float dt = 1f / rate;
            foreach (var (seconds, reaching, at60) in thresholds)
            {
                int loop = reaching ? LoopTo(seconds, dt) : LoopPast(seconds, dt);
                int counted = reaching ? StepCount.SummedTo(seconds, dt) : StepCount.SummedPast(seconds, dt);
                Assert.AreEqual(loop, counted, $"{seconds} s at {rate}");
                if (rate == 60 && at60 != 0)
                {
                    Assert.AreEqual(at60, counted, $"{seconds} s as recorded");
                    Assert.AreEqual(at60 - 1, StepCount.Exact(seconds, dt), $"{seconds} s by the rule");
                }

                var machine = new StateMachine<S>(S.Wait);
                machine.State(S.Wait).When(() => reaching ? machine.SummedTime >= seconds : machine.SummedTime > seconds, S.Done);
                int left = 0;
                for (int update = 1; left == 0 && update <= loop + 3; update++)
                {
                    machine.Update(dt);
                    if (machine.Current == S.Done) left = update;
                }
                Assert.AreEqual(loop, left, $"a machine by its summed time, {seconds} s at {rate}");
            }
        }
    }

    [TestMethod]
    public void The_exact_count_is_the_rule_and_what_a_machine_and_a_timer_take()
    {
        foreach (int rate in MachineTimeTests.Rates)
        {
            float dt = (float)(1.0 / rate);
            foreach (string seconds in MachineTimeTests.Durations)
            {
                int expected = MachineTimeTests.UpdatesFor(seconds, rate);
                float s = MachineTimeTests.Seconds(seconds);
                Assert.AreEqual(expected, StepCount.Exact(s, dt), $"{seconds} s at {rate}");
                if (expected > 40000) continue;

                var machine = new StateMachine<S>(S.Wait);
                machine.State(S.Wait).After(s, S.Done);
                int left = 0;
                for (int update = 1; update <= expected + 3 && left == 0; update++)
                {
                    machine.Update(dt);
                    if (machine.Current == S.Done) left = update;
                }
                Assert.AreEqual(expected, left, $"a machine, {seconds} s at {rate}");

                var timers = new Timers();
                int called = 0, now = 0;
                timers.After(s, () => called = now);
                for (now = 1; now <= expected + 3; now++) timers.Update(dt);
                Assert.AreEqual(expected, called, $"a timer, {seconds} s at {rate}");
            }
        }
        Assert.AreEqual(1, StepCount.Exact(0, 1f / 60f), "zero seconds is the next update");
        Assert.AreEqual(1, StepCount.SummedPast(0, 1f / 60f));
        Assert.AreEqual(1, StepCount.SummedTo(0, 1f / 60f));
        Assert.AreEqual(1, StepCount.CountedDown(0, 1f / 60f));
        // A step that is not 1 / R is summed as it is.
        Assert.AreEqual(4, StepCount.Exact(1f, 0.3f));
    }

    [TestMethod]
    public void A_wait_and_a_tween_last_what_the_exact_rule_says()
    {
        foreach (int rate in Rates)
        {
            float dt = 1f / rate;
            foreach (float s in GameSeconds())
            {
                // Wait.Seconds: the updates from the one that yields it to the one that goes on.
                var runner = new CoroutineRunner();
                int resumed = 0, update = 0;
                IEnumerator Routine()
                {
                    yield return Wait.Seconds(s);
                    resumed = update;
                }
                runner.Start(Routine());
                runner.Update(dt);          // the coroutine starts and yields the wait
                for (update = 1; resumed == 0; update++) runner.Update(dt);
                Assert.AreEqual(StepCount.Exact(s, dt), resumed, $"Wait.Seconds({s}) at {rate}");

                // A tween: the updates after it is added until its final value.
                var tweens = new Tweener();
                int ended = 0;
                tweens.Add(s, _ => { }, done: () => ended = update);
                for (update = 1; ended == 0; update++) tweens.Update(dt);
                Assert.AreEqual(StepCount.Exact(s, dt), ended, $"a tween of {s} s at {rate}");
            }
        }
        Assert.AreEqual(61, StepCount.CountedDown(1f, 1f / 60f), "a countdown of 1 s kept by hand at 60");
        Assert.AreEqual(55, StepCount.CountedDown(0.9f, 1f / 60f), "a countdown of 0.9 s kept by hand at 60");
        Assert.AreEqual(55, StepCount.SummedTo(0.9f, 1f / 60f), "a sum to 0.9 s kept by hand at 60");
        Assert.AreEqual(61, StepCount.SummedTo(1f, 1f / 60f), "a sum to 1 s kept by hand at 60");
        Assert.AreEqual(60, StepCount.Exact(1f, 1f / 60f));
        Assert.AreEqual(54, StepCount.Exact(0.9f, 1f / 60f));
    }

    [TestMethod]
    public void A_count_that_cannot_be_made_is_refused()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => StepCount.Exact(-1, 1f / 60f));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => StepCount.Exact(float.NaN, 1f / 60f));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => StepCount.Exact(1, 0));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => StepCount.SummedPast(1, float.PositiveInfinity));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => StepCount.SummedTo(1, -1f));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => StepCount.CountedDown(float.PositiveInfinity, 1f));
        // A step too small to move a single-precision sum of that size: a loop written by hand would never end.
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => StepCount.SummedPast(1e9f, 1f));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => StepCount.CountedDown(1e9f, 1f));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => StepCount.Exact(1e12f, 1f / 1000f));
    }

    // ---------------------------------------------------------------- pausing

    [TestMethod]
    public void A_paused_timer_keeps_what_it_counted_and_goes_on_from_there()
    {
        const float dt = 1f / 60f;
        foreach (bool inSteps in new[] { false, true })
        {
            var timers = new Timers();
            int called = 0, update = 0;
            var handle = inSteps ? timers.AfterSteps(60, () => called = update) : timers.After(1f, () => called = update);
            Assert.IsFalse(timers.IsPaused(handle));
            float leftAtPause = 0;
            for (update = 1; update <= 100; update++)
            {
                if (update == 11) { Assert.IsTrue(timers.SetPaused(handle, true)); leftAtPause = timers.Remaining(handle); }
                if (update == 26) Assert.IsTrue(timers.SetPaused(handle, false));
                if (update is > 11 and < 26)
                {
                    Assert.IsTrue(timers.IsPaused(handle));
                    Assert.AreEqual(leftAtPause, timers.Remaining(handle), "what is left stands still");
                    Assert.IsTrue(timers.IsActive(handle), "a paused timer is still waiting");
                }
                timers.Update(dt);
            }
            Assert.AreEqual(75, called, $"ten updates counted, fifteen paused, fifty more (in steps: {inSteps})");
            Assert.IsFalse(timers.SetPaused(handle, true), "a timer that ended");
            Assert.IsFalse(timers.IsPaused(handle));
        }
    }

    [TestMethod]
    public void A_repeating_timer_pauses_between_calls_and_from_its_own_action_and_the_hash_follows()
    {
        const float dt = 1f / 60f;
        var timers = new Timers();
        var other = new Timers();
        var calls = new List<int>();
        int update = 0;
        TimerHandle beat = default;
        beat = timers.Every(0.5f, () =>
        {
            calls.Add(update);
            if (calls.Count == 2) timers.SetPaused(beat, true);     // pauses itself: no further call in this update
        });
        for (update = 1; update <= 200; update++)
        {
            if (update == 100) timers.SetPaused(beat, false);
            timers.Update(dt);
        }
        CollectionAssert.AreEqual(new[] { 30, 60, 129, 159, 189 }, calls, "paused from its second call to update 100: the next is one interval of counted time later");

        Assert.IsFalse(other.SetPaused(beat, true), "a handle belongs to the timers that gave it");
        Assert.IsFalse(timers.IsPaused(beat));

        var a = new Timers();
        var b = new Timers();
        var inA = a.After(1f, () => { });
        b.After(1f, () => { });
        Assert.AreEqual(Hash(a), Hash(b));
        a.SetPaused(inA, true);
        Assert.AreNotEqual(Hash(a), Hash(b), "a paused timer and a running one will not do the same");
        a.Update(dt);
        b.SetPaused(new TimerHandle(1), true);
        a.SetPaused(inA, false);
        a.Cancel(inA);
        Assert.AreEqual(0, a.Count);
    }

    [TestMethod]
    public void Pausing_and_counting_allocate_nothing()
    {
        var timers = new Timers();
        int beats = 0;
        var beat = timers.EverySteps(3, () => beats++);
        bool low = false;
        MicroEngine.Testing.AllocationAssert.None(() =>
        {
            low = !low;
            timers.SetPaused(beat, !low);
            timers.Update(1f / 60f);
        }, calls: 50, because: "pausing a timer on a condition every update");
        Assert.IsTrue(beats > 0);
    }

    /// <summary>
    /// Courtyard Key's low-health heartbeat as the game keeps it: a countdown that runs only while the hero has one
    /// heart or less, beats at once the first time and then every 0.9 s of that time, and keeps what it counted when
    /// the hero is healed.
    /// </summary>
    [TestMethod]
    public void Courtyard_keys_heartbeat_counts_only_while_the_condition_holds()
    {
        foreach (int rate in new[] { 60, 30, 120 })
        {
            float dt = 1f / rate;
            // Low health comes and goes: a script of spans in updates.
            bool Low(int update) => update is (>= 20 and < 95) or (>= 130 and < 141) or (>= 300 and < 700);

            var byHand = new List<int>();
            float timer = 0;
            int beatsWhileHealed = 0;
            for (int update = 1; update <= 800; update++)
                if (Low(update) && (timer -= dt) <= 0) { timer = 0.9f; byHand.Add(update); }

            var onTimers = new List<int>();
            var timers = new Timers();
            int now = 0;
            var beat = timers.EverySteps(StepCount.CountedDown(0.9f, dt), () => { onTimers.Add(now); if (!Low(now)) beatsWhileHealed++; }, first: 1);   // the next counted update, then one period after each beat
            for (now = 1; now <= 800; now++)
            {
                timers.SetPaused(beat, !Low(now));
                timers.Update(dt);
            }
            CollectionAssert.AreEqual(byHand, onTimers, $"at {rate} updates a second");
            Assert.AreEqual(20, byHand[0], "the first beat is on the first update of low health");
            Assert.IsTrue(byHand.Count >= 4, $"{byHand.Count} beats at {rate}");
            Assert.AreEqual(0, beatsWhileHealed);
        }
    }

    // ---------------------------------------------------------------- the first call

    [TestMethod]
    public void A_repeating_timer_can_be_given_the_time_of_its_first_call()
    {
        const float dt = 1f / 60f;
        var timers = new Timers();
        var seconds = new List<int>();
        var steps = new List<int>();
        var resumed = new List<int>();
        int update = 0;
        timers.Every(0.5f, () => seconds.Add(update), first: 0);
        timers.EverySteps(10, () => steps.Add(update), first: 3);
        timers.Every(0.5f, () => resumed.Add(update), times: 3, first: 0.2f);    // what a save had left of it
        for (update = 1; update <= 70; update++) timers.Update(dt);
        CollectionAssert.AreEqual(new[] { 1, 31, 61 }, seconds, "at once (the next update), then one whole interval after every call");
        CollectionAssert.AreEqual(new[] { 3, 13, 23, 33, 43, 53, 63 }, steps);
        CollectionAssert.AreEqual(new[] { 12, 42 }, resumed.Take(2).ToList(), "a time that is not zero counts from when the timer was added, which keeps a saved timer on its updates");
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => timers.Every(0.5f, () => { }, first: -0.1f));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => timers.Every(0.5f, () => { }, first: float.NaN));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => timers.EverySteps(5, () => { }, first: -1));
    }

    [TestMethod]
    public void A_beat_that_starts_at_once_repeats_one_interval_after_each_beat_however_it_counts()
    {
        const float dt = 1f / 60f;
        // The heartbeat kept by hand: a countdown that starts run out, put back to the period at every beat.
        var byHand = new List<int>();
        float left = 0;
        for (int update = 1; update <= 100; update++)
            if ((left -= dt) <= 0) { left = 0.5f; byHand.Add(update); }
        CollectionAssert.AreEqual(new[] { 1, 31, 61, 91 }, byHand);

        foreach (var counting in new[] { TimeCounting.Exact, TimeCounting.Summed })
        {
            var timers = new Timers(counting);
            var seconds = new List<int>();
            var zero = new List<int>();
            var one = new List<int>();
            var late = new List<int>();
            int update = 0;
            for (update = 1; update <= 7; update++) timers.Update(dt);      // a clock that is already running
            timers.Every(0.5f, () => seconds.Add(update - 7), first: 0);
            timers.EverySteps(30, () => zero.Add(update - 7), first: 0);
            timers.EverySteps(30, () => one.Add(update - 7), first: 1);
            timers.Every(0.5f, () => late.Add(update - 7), times: 2, first: 0);
            for (update = 8; update <= 107; update++) timers.Update(dt);
            if (counting == TimeCounting.Exact) CollectionAssert.AreEqual(byHand, seconds, "in seconds, by the exact rule");
            else
            {
                // On a summed set the beat is a time on the running single-precision clock: the scheduler kept by
                // hand, whose second time is the clock plus the period at the first beat, and a period more after that.
                var scheduled = new List<int>();
                float time = 0, at = 0;
                for (int tick = 1; tick <= 107; tick++)
                {
                    time += dt;
                    if (tick == 7) at = time;
                    if (tick > 7 && !(at > time)) { at = scheduled.Count == 0 ? time + 0.5f : at + 0.5f; scheduled.Add(tick - 7); }
                }
                CollectionAssert.AreEqual(scheduled, seconds, "in seconds, on the summed clock");
                Assert.AreEqual(1, seconds[0]);
                Assert.IsTrue(seconds[1] is 31 or 32 && seconds[2] - seconds[1] is 30 or 31, string.Join(",", seconds));
            }
            CollectionAssert.AreEqual(byHand, zero, "in updates, zero and one update are the same wait");
            CollectionAssert.AreEqual(byHand, one);
            CollectionAssert.AreEqual(new[] { 1, 31 }, late, "a number of calls counts the first one");
        }
    }

    [TestMethod]
    public void A_way_of_counting_that_is_not_one_of_the_two_is_refused()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new Timers((TimeCounting)7));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new Timers((TimeCounting)(-1)));
        Assert.AreEqual(TimeCounting.Summed, new Timers(TimeCounting.Summed).Counting);
        Assert.AreEqual(TimeCounting.Exact, new Timers(TimeCounting.Exact).Counting);
    }

    // ---------------------------------------------------------------- numbers no game means

    private static readonly float[] OddSeconds =
    [
        0f, float.Epsilon, 1e-40f, 1e-30f, 1e-6f, 1f / 60f, 1f, 1e10f, 1e18f, 1e19f, 1e20f, float.MaxValue,
        -0f, -1f, -float.Epsilon, float.NaN, float.PositiveInfinity, float.NegativeInfinity,
    ];

    private static readonly float[] OddSteps =
    [
        float.Epsilon, 1e-40f, 1e-30f, 1e-6f, 1f / 60f, 1f, 1e10f, float.MaxValue,
        0f, -0f, -1f, float.NaN, float.PositiveInfinity, float.NegativeInfinity,
    ];

    [TestMethod]
    [Timeout(120_000)]
    public void Every_count_ends_with_a_number_or_a_refusal_on_any_float()
    {
        // The five that never returned: a quotient past what a long holds.
        foreach (var (seconds, step) in new[] { (1e19f, 1f), (1e20f, 1f), (float.MaxValue, 1f / 60f), (1f, float.Epsilon), (1f, 1e-30f) })
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => StepCount.Exact(seconds, step), $"Exact({seconds}, {step})");

        Func<float, float, int>[] counts = [StepCount.Exact, StepCount.SummedPast, StepCount.SummedTo, StepCount.CountedDown];
        int numbers = 0, refusals = 0;
        foreach (float seconds in OddSeconds)
            foreach (float step in OddSteps)
                foreach (var count in counts)
                {
                    try
                    {
                        int updates = count(seconds, step);
                        Assert.IsTrue(updates >= 1, $"{count.Method.Name}({seconds}, {step}) = {updates}");
                        numbers++;
                    }
                    catch (ArgumentOutOfRangeException) { refusals++; }
                }
        Assert.IsTrue(numbers > 100 && refusals > 100, $"{numbers} numbers, {refusals} refusals");
        // What is not a time or not a step is refused, by every count.
        foreach (var count in counts)
        {
            foreach (float seconds in new[] { -1f, -float.Epsilon, float.NaN, float.PositiveInfinity, float.NegativeInfinity })
                Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => count(seconds, 1f / 60f), $"{count.Method.Name}({seconds})");
            foreach (float step in new[] { 0f, -0f, -1f, float.NaN, float.PositiveInfinity, float.NegativeInfinity })
                Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => count(1f, step), $"{count.Method.Name}(1, {step})");
            Assert.AreEqual(1, count(0f, float.Epsilon), "zero seconds is one update, whatever the step");
        }
        Assert.AreEqual(1, StepCount.Exact(float.Epsilon, float.Epsilon));
    }

    [TestMethod]
    [Timeout(120_000)]
    public void Timers_and_a_machine_stepped_with_numbers_no_game_means_do_not_hang()
    {
        float[] delays = [0f, float.Epsilon, 1e-30f, 0.5f, 1e19f, float.MaxValue];
        foreach (var counting in new[] { TimeCounting.Exact, TimeCounting.Summed })
            foreach (float step in OddSteps)
            {
                var timers = new Timers(counting);
                int calls = 0;
                foreach (float delay in delays)
                {
                    timers.After(delay, () => calls++);
                    timers.After(delay, () => calls++, unscaled: true);
                    if (delay > 0) timers.Every(delay, () => calls++);
                    timers.Every(0.5f, () => calls++, first: delay);
                }
                for (int update = 0; update < 50; update++) timers.Update(step, 1f / 60f);
                for (int update = 0; update < 50; update++) timers.Update(1f / 60f, step);
                Assert.IsTrue(calls <= 100 * 20 * Timers.MaxCallsPerUpdate, $"{calls} calls with a step of {step}");
                if (!StepClock.IsTime(step)) continue;
                Assert.IsTrue(calls > 0, $"a step of {step} is a time: the timers of zero seconds are called");
            }

        foreach (float step in OddSteps)
            foreach (float after in delays)
                foreach (float set in delays)
                {
                    var machine = new StateMachine<S>(S.Wait);
                    machine.State(S.Wait).After(after, S.Done);
                    machine.State(S.Done).After(after, S.Wait);
                    machine.Start();
                    machine.SetTime(set);
                    for (int update = 0; update < 20; update++) machine.Update(step);
                    machine.Update(1f / 60f);
                    machine.SetTime(set);
                    for (int update = 0; update < 20; update++) machine.Update(step);
                    Assert.IsTrue(machine.Changes <= 41, $"at most one change an update: {machine.Changes}");
                }
    }

    [TestMethod]
    public void A_paused_timer_of_a_summed_set_goes_on_within_one_update_of_where_it_was()
    {
        // The clock of a summed set is a single-precision sum, and a timer on it is a time on that clock: put back
        // after a pause it is worked out again where the clock then stands, and may round to the update before or after.
        const float dt = 1f / 60f;
        int moved = 0, trials = 0;
        for (int pauseAt = 1; pauseAt < 40; pauseAt += 3)
            for (int pause = 1; pause < 400; pause += 37)
            {
                int Run(bool pauses)
                {
                    var timers = new Timers(TimeCounting.Summed);
                    int called = 0, counted = 0;
                    var timer = timers.After(0.7f, () => called = counted);
                    for (int update = 1; called == 0 && update < 1000; update++)
                    {
                        bool held = pauses && update > pauseAt && update <= pauseAt + pause;
                        timers.SetPaused(timer, held);
                        if (!held) counted++;
                        timers.Update(dt);
                    }
                    return called;
                }
                int plain = Run(false), paused = Run(true);
                Assert.IsTrue(Math.Abs(plain - paused) <= 1, $"paused at {pauseAt} for {pause}: {plain} against {paused}");
                if (plain != paused) moved++;
                trials++;
            }
        Assert.IsTrue(trials > 100);
        Console.WriteLine($"{moved} of {trials} paused timers moved by one update");
    }

    private static ulong Hash(IStateHashed timers)
    {
        var hash = new StateHasher();
        timers.HashState(hash);
        return hash.Value;
    }
}

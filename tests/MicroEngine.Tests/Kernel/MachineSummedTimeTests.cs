using MicroEngine.Kernel;

namespace MicroEngine.Tests.Kernel;

/// <summary>
/// <c>SummedTime</c>: the seconds in a state added one step at a time in single precision, the very number a timer kept
/// by hand holds. A game that moves such timers onto a machine compares and draws with it and keeps every update and
/// every value, at any rate; <c>After</c> stays the exact rule.
/// </summary>
[TestClass]
public sealed class MachineSummedTimeTests
{
    private enum S { Wait, Done, Other, Parent }

    private static readonly float[] Steps = [1f / 60f, 1f / 50f, 1f / 144f, 1f / 30f, 1f / 120f];

    /// <summary>The update on which a hand-kept timer first holds more than <paramref name="seconds"/>.</summary>
    private static int UpdatesOfAFloatTimer(float seconds, float dt)
    {
        float t = 0;
        for (int update = 1; ; update++)
        {
            t += dt;
            if (t > seconds) return update;
        }
    }

    private static int UpdatesUntilDone(StateMachine<S> machine, float dt, int limit)
    {
        for (int update = 1; update <= limit; update++)
        {
            machine.Update(dt);
            if (machine.Current == S.Done) return update;
        }
        return -1;
    }

    [TestMethod]
    public void The_summed_time_is_the_hand_kept_timer_bit_for_bit_on_every_update()
    {
        foreach (float dt in Steps)
        {
            var machine = new StateMachine<S>(S.Wait);
            machine.Start();
            float t = 0;
            int differsFromTime = 0;
            for (int update = 1; update <= 2000; update++)
            {
                machine.Update(dt);
                t += dt;
                Assert.AreEqual(BitConverter.SingleToInt32Bits(t), BitConverter.SingleToInt32Bits(machine.SummedTime), $"update {update} at a step of {dt}");
                if (machine.Time != t) differsFromTime++;
            }
            // Why there are two numbers: the time the machine reports is not the float sum (Neon Rift's death spin and
            // strafe are drawn from the sum, and differed on most updates).
            Assert.IsTrue(differsFromTime > 0, $"Time and the float sum at a step of {dt}");
        }
    }

    [TestMethod]
    public void A_condition_on_the_summed_time_leaves_on_the_update_the_hand_kept_timer_did()
    {
        // Every threshold the demos' records list, at the rate they were recorded at.
        foreach (var (game, seconds, recorded) in MachineTimeTests.RecordedThresholds)
        {
            var machine = new StateMachine<S>(S.Wait);
            machine.State(S.Wait).When(() => machine.SummedTime > seconds, S.Done);
            Assert.AreEqual(recorded, UpdatesUntilDone(machine, 1f / 60f, recorded + 5), $"{game}: {seconds} s");
        }

        // Courtyard Key's Warden (six thresholds one update after the exact rule at 60) and Meadow Run's phases, by
        // name, with the count the exact rule gives beside them.
        (float Seconds, int Game, int Rule)[] named =
        [
            (0.7f, 43, 42), (0.9f, 55, 54), (1.4f, 85, 84), (1.6f, 97, 96), (1.8f, 109, 108), (2.4f, 145, 144),
            (1.9f, 115, 114), (2.0f, 121, 120), (4.2f, 253, 252),
            (0.05f, 3, 3), (0.45f, 27, 27), (0.5f, 30, 30), (0.6f, 36, 36),
        ];
        foreach (var (seconds, game, rule) in named)
        {
            var summed = new StateMachine<S>(S.Wait);
            summed.State(S.Wait).When(() => summed.SummedTime > seconds, S.Done);
            Assert.AreEqual(game, UpdatesUntilDone(summed, 1f / 60f, 300), $"{seconds} s as the game counts it");
            var exact = new StateMachine<S>(S.Wait);
            exact.State(S.Wait).After(seconds, S.Done);
            Assert.AreEqual(rule, UpdatesUntilDone(exact, 1f / 60f, 300), $"{seconds} s by the exact rule");
        }
    }

    [TestMethod]
    public void It_holds_at_other_rates_against_a_real_float_loop()
    {
        var seconds = new List<float> { 0.05f, 0.45f, 0.5f, 0.6f };
        foreach (var (_, s, _) in MachineTimeTests.RecordedThresholds) seconds.Add(s);
        int apartFromTheRule = 0;
        foreach (float dt in Steps)
        {
            foreach (float s in seconds)
            {
                int loop = UpdatesOfAFloatTimer(s, dt);
                var machine = new StateMachine<S>(S.Wait);
                machine.State(S.Wait).When(() => machine.SummedTime > s, S.Done);
                Assert.AreEqual(loop, UpdatesUntilDone(machine, dt, loop + 5), $"{s} s at a step of {dt}");

                var exact = new StateMachine<S>(S.Wait);
                exact.State(S.Wait).After(s, S.Done);
                if (UpdatesUntilDone(exact, dt, loop + 5) != loop) apartFromTheRule++;
            }
        }
        Assert.IsTrue(apartFromTheRule > 20, "the float timer and the exact rule are apart on many durations: that is the reason for the second number");
    }

    [TestMethod]
    public void It_follows_a_step_that_changes_and_stands_still_on_a_step_that_is_no_time()
    {
        float[] steps = [1f / 60f, 1f / 120f, 0f, 1f / 60f, 0.3f / 60f, float.NaN, -1f, 1f / 60f, 1f / 240f];
        var machine = new StateMachine<S>(S.Wait);
        machine.Start();
        float t = 0;
        for (int update = 0; update < 900; update++)
        {
            float dt = steps[update % steps.Length];
            machine.Update(dt);
            if (dt > 0) t += dt;
            Assert.AreEqual(t, machine.SummedTime, $"update {update}");
        }
    }

    [TestMethod]
    public void It_starts_at_zero_in_each_state_and_a_parent_keeps_its_own()
    {
        const float dt = 1f / 60f;
        var machine = new StateMachine<S>(S.Wait);
        machine.State(S.Wait).SubstateOf(S.Parent);
        machine.State(S.Other).SubstateOf(S.Parent);
        float inParent = 0, inState = 0;
        for (int update = 1; update <= 50; update++)
        {
            machine.Update(dt);
            inParent += dt;
            inState += dt;
            if (update == 20) { machine.Go(S.Other); inState = 0; }
            Assert.AreEqual(inState, machine.SummedTime, $"update {update}");
            Assert.AreEqual(inParent, machine.SummedTimeIn(S.Parent), $"the parent at update {update}");
        }
        Assert.AreEqual(0f, machine.SummedTimeIn(S.Done), "a state the machine is not in");
        machine.Go(S.Done);
        Assert.AreEqual(0f, machine.SummedTime);

        machine.SetTime(0.5f);
        Assert.AreEqual(0.5f, machine.SummedTime, "a head start is one for the summed time too");
        machine.Update(dt);
        Assert.AreEqual(0.5f + dt, machine.SummedTime);
    }

    [TestMethod]
    public void A_snapshot_carries_it_so_a_restored_machine_leaves_on_the_same_update()
    {
        const float dt = 1f / 60f;
        StateMachine<S> Build()
        {
            var built = new StateMachine<S>(S.Wait);
            built.State(S.Wait).When(() => built.SummedTime > 1.6f, S.Done);
            return built;
        }

        for (int savedAt = 1; savedAt < 97; savedAt += 5)
        {
            var machine = Build();
            for (int i = 0; i < savedAt; i++) machine.Update(dt);
            var snapshot = machine.Snapshot();
            Assert.AreEqual(machine.SummedTime, snapshot.SummedTime);

            var restored = Build();
            restored.Restore(snapshot);
            Assert.AreEqual(machine.SummedTime, restored.SummedTime);
            Assert.AreEqual(Hash(machine), Hash(restored), $"the hash after restoring at update {savedAt}");
            Assert.AreEqual(97 - savedAt, UpdatesUntilDone(restored, dt, 200), $"saved at update {savedAt}");
        }

        // A snapshot written before the summed time existed has none: it is taken from the time.
        var old = Build();
        old.Restore(new MachineSnapshot<S>(S.Wait, 0.75f, 45));
        Assert.AreEqual(0.75f, old.SummedTime);
    }

    [TestMethod]
    public void The_hash_follows_the_summed_time()
    {
        var a = new StateMachine<S>(S.Wait);
        var b = new StateMachine<S>(S.Wait);
        a.Restore(new MachineSnapshot<S>(S.Wait, 0.5f, 30, 0.5f));
        b.Restore(new MachineSnapshot<S>(S.Wait, 0.5f, 30, 0.50000006f));
        Assert.AreNotEqual(Hash(a), Hash(b), "two machines whose conditions on the summed time will differ are not in the same state");
        b.Restore(new MachineSnapshot<S>(S.Wait, 0.5f, 30, 0.5f));
        Assert.AreEqual(Hash(a), Hash(b));
    }

    private static ulong Hash(IStateHashed machine)
    {
        var hash = new StateHasher();
        machine.HashState(hash);
        return hash.Value;
    }
}

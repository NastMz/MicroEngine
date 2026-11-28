using MicroEngine.Kernel;

namespace MicroEngine.Tests.Kernel;

/// <summary>
/// A change of state asked for from a state's own update: it is made at once, so rules that end a phase in the middle
/// of an update read the phase back in the same update, as rules that keep the phase in a field do. The two games that
/// could not move onto a machine for this are reproduced here beside their hand-written form.
/// </summary>
[TestClass]
public sealed class MachineFlowTests
{
    private enum S { Idle, Run, Jump, Hurt, Dead, Alive, Grounded }
    private enum E { Hit, Poke }

    private const float Step = 1f / 60f;

    private static StateMachine<S, E> Logged(List<string> log)
    {
        var m = new StateMachine<S, E>(S.Idle);
        foreach (var s in new[] { S.Idle, S.Run, S.Jump, S.Hurt, S.Dead })
        {
            m.State(s)
                .OnEnter(() => log.Add($"enter {s}"))
                .OnExit(() => log.Add($"exit {s}"));
        }
        m.Changed += (from, to) => log.Add($"changed {from}>{to}");
        return m;
    }

    [TestMethod]
    public void A_state_asked_for_from_an_update_is_entered_before_the_call_returns()
    {
        var log = new List<string>();
        var m = Logged(log);
        m.State(S.Idle).OnUpdate(_ =>
        {
            log.Add("update Idle");
            m.Go(S.Run);
            log.Add($"after Go: {m.Current}, previous {m.Previous}, time {m.Time}, steps {m.Steps}");
        });
        m.State(S.Run).OnUpdate(_ => log.Add("update Run"));
        m.Start();
        log.Clear();

        m.Update(Step);
        CollectionAssert.AreEqual(new[]
        {
            "update Idle", "exit Idle", "enter Run", "changed Idle>Run", "after Go: Run, previous Idle, time 0, steps 0",
        }, log, "the change is whole inside the handler, and the new state's update waits for the next step");
        Assert.AreEqual(S.Run, m.Current);
        Assert.AreEqual(1, m.Changes);

        log.Clear();
        m.Update(Step);
        CollectionAssert.AreEqual(new[] { "update Run" }, log);
        Assert.AreEqual(1, m.Steps, "the state entered in the middle of an update counts its first step in the next one");
        Assert.AreEqual(Step, m.Time, 1e-7f);
    }

    [TestMethod]
    public void Nothing_else_of_the_state_that_was_left_runs_in_that_step()
    {
        var log = new List<string>();
        var m = new StateMachine<S, E>(S.Idle);
        bool leave = false;
        m.State(S.Alive).OnUpdate(_ => { log.Add("update Alive"); if (leave) m.Go(S.Dead); });
        m.State(S.Idle).SubstateOf(S.Alive)
            .OnUpdate(_ => log.Add("update Idle, first"))
            .OnUpdate(_ => { log.Add("update Idle, second"); if (!leave && m.Steps == 2) m.Go(S.Run); })
            .OnUpdate(_ => log.Add("update Idle, third"))
            .When(() => true, S.Jump);
        m.State(S.Run).SubstateOf(S.Alive).OnUpdate(_ => log.Add("update Run")).AfterSteps(0, S.Jump);
        m.State(S.Jump).SubstateOf(S.Alive);
        m.State(S.Dead).OnUpdate(_ => log.Add("update Dead"));
        m.Start();

        // Step 1 leaves by the declared way out (Jump); put it back to watch a handler leave.
        m.Update(Step);
        Assert.AreEqual(S.Jump, m.Current);
        m.Go(S.Idle);
        m.SetSteps(1);
        log.Clear();

        m.Update(Step);   // steps: 2, so the second handler of Idle goes to Run
        CollectionAssert.AreEqual(new[] { "update Alive", "update Idle, first", "update Idle, second" }, log,
            "the handler after the one that left does not run, nor the update of the state entered");
        Assert.AreEqual(S.Run, m.Current, "and no way out is taken in a step whose handler already changed the state");

        log.Clear();
        leave = true;
        m.Go(S.Idle);
        m.Update(Step);
        CollectionAssert.AreEqual(new[] { "update Alive" }, log, "a parent that leaves stops the updates of its parts");
        Assert.AreEqual(S.Dead, m.Current);
    }

    [TestMethod]
    public void An_event_fired_from_an_update_is_taken_before_the_call_returns()
    {
        var log = new List<string>();
        var m = Logged(log);
        m.State(S.Idle).OnUpdate(_ =>
        {
            bool taken = m.Fire(E.Hit);
            log.Add($"after Fire: {m.Current} {taken}");
        });
        m.Any.On(E.Hit, S.Hurt);
        m.State(S.Hurt).Do(E.Poke, () =>
        {
            m.Go(S.Dead);
            log.Add($"after Go in an action: {m.Current}");
        });
        m.Start();
        log.Clear();

        m.Update(Step);
        CollectionAssert.AreEqual(new[] { "exit Idle", "enter Hurt", "changed Idle>Hurt", "after Fire: Hurt True" }, log);

        log.Clear();
        m.Fire(E.Poke);
        CollectionAssert.AreEqual(new[] { "exit Hurt", "enter Dead", "changed Hurt>Dead", "after Go in an action: Dead" }, log,
            "an action that takes an event without leaving the state may leave it, at once");
    }

    [TestMethod]
    public void The_machine_is_not_updated_or_restored_from_an_update_and_a_handler_that_throws_leaves_it_usable()
    {
        var m = new StateMachine<S, E>(S.Idle);
        int mode = 0;
        m.State(S.Idle).OnUpdate(_ =>
        {
            if (mode == 1) m.Update(Step);
            if (mode == 2) m.Restore(new MachineSnapshot<S>(S.Run, 1f));
            if (mode == 3) { m.Go(S.Run); throw new InvalidOperationException("the game's own failure"); }
        });
        m.State(S.Run).OnEnter(() => { if (mode == 4) throw new InvalidOperationException("an entry that fails"); });
        m.Update(Step);
        mode = 1;
        Assert.ThrowsExactly<InvalidOperationException>(() => m.Update(Step));
        mode = 2;
        Assert.ThrowsExactly<InvalidOperationException>(() => m.Update(Step));
        mode = 3;
        Assert.ThrowsExactly<InvalidOperationException>(() => m.Update(Step));
        Assert.AreEqual(S.Run, m.Current, "the change made before the failure stands");
        mode = 0;
        m.Update(Step);
        m.Go(S.Idle);
        mode = 4;
        Assert.ThrowsExactly<InvalidOperationException>(() => m.Go(S.Run));
        mode = 0;
        m.Go(S.Idle);
        m.Update(Step);
        Assert.AreEqual(S.Idle, m.Current, "the machine still changes and steps after a handler threw");
        Assert.AreEqual(1, m.Steps);
    }

    [TestMethod]
    public void The_hash_and_a_snapshot_taken_inside_the_update_are_those_of_the_state_entered()
    {
        StateMachine<S, E> Build(Action<StateMachine<S, E>>? inside)
        {
            var machine = new StateMachine<S, E>(S.Idle);
            machine.State(S.Idle).OnUpdate(_ =>
            {
                if (machine.Steps < 3) return;
                machine.Go(S.Run);
                inside?.Invoke(machine);
            });
            machine.State(S.Run).AfterSteps(5, S.Jump);
            return machine;
        }

        ulong inside = 0;
        MachineSnapshot<S> taken = default;
        var m = Build(machine => { inside = Hash(machine); taken = machine.Snapshot(); });
        for (int i = 0; i < 3; i++) m.Update(Step);
        Assert.AreEqual(S.Run, m.Current);
        Assert.AreEqual(Hash(m), inside, "the state hash read in the middle of the update is the one read after it");
        Assert.AreEqual(m.Snapshot(), taken);
        Assert.AreEqual((S.Run, 0f, 0), (taken.State, taken.Time, taken.Steps));

        var restored = Build(null);
        restored.Restore(taken);
        for (int i = 1; i <= 8; i++)
        {
            m.Update(Step);
            restored.Update(Step);
            Assert.AreEqual(m.Current, restored.Current, $"update {i} after the snapshot");
            Assert.AreEqual(m.Steps, restored.Steps);
        }
        Assert.AreEqual(S.Jump, m.Current);
    }

    private static ulong Hash(IStateHashed machine)
    {
        var hash = new StateHasher();
        machine.HashState(hash);
        return hash.Value;
    }

    // ---------------------------------------------------------------- Meadow Run: the stage's phases

    private enum Phase { Playing, Dying, Done }

    /// <summary>What the stage does in an update, and what both forms must do alike.</summary>
    private sealed class Trace
    {
        public readonly List<string> Lines = [];
        public void Add(int update, string what) => Lines.Add($"{update}: {what}");
    }

    /// <summary>
    /// The shape of Meadow Run's stage: the playing update moves the player, lets the hazards hurt him (which may end
    /// the phase), and goes on only while the phase is still playing; the update itself reads the phase again for the
    /// camera. The phase is a field.
    /// </summary>
    private sealed class StageByHand(Trace trace, int[] hurtOn, int timeUp)
    {
        public Phase Phase = Phase.Playing;
        public float PhaseTime;
        public int Update;

        public void Step(float dt)
        {
            Update++;
            PhaseTime += dt;
            switch (Phase)
            {
                case Phase.Playing: UpdatePlaying(); break;
                case Phase.Dying: UpdateDying(); break;
            }
            if (Phase != Phase.Dying) trace.Add(Update, "camera follows");
        }

        private void UpdatePlaying()
        {
            trace.Add(Update, "player steps");
            if (Array.IndexOf(hurtOn, Update) >= 0) Die("hit");
            if (Phase != Phase.Playing) return;          // the phase ended in the middle of the update
            trace.Add(Update, "enemies step");
            if (Update >= timeUp && Phase == Phase.Playing) Die("time");
        }

        private void Die(string cause)
        {
            if (Phase != Phase.Playing) return;
            Phase = Phase.Dying;
            PhaseTime = 0;
            trace.Add(Update, $"dies of {cause}");
        }

        private void UpdateDying()
        {
            if (PhaseTime < 0.3f) return;
            trace.Add(Update, "falls");
            if (PhaseTime > 2.4f) { Phase = Phase.Done; trace.Add(Update, "done"); }
        }
    }

    /// <summary>
    /// The same stage with the phase on a machine: the same lines, the guards read <c>Current</c>, and the phase time
    /// the game kept in a float is the machine's summed time.
    /// </summary>
    private sealed class StageOnAMachine
    {
        private readonly StateMachine<Phase> _phase = new(Phase.Playing);
        private readonly Trace _trace;
        private readonly int[] _hurtOn;
        private readonly int _timeUp;
        public int Update;

        public Phase Phase => _phase.Current;

        public StageOnAMachine(Trace trace, int[] hurtOn, int timeUp)
        {
            (_trace, _hurtOn, _timeUp) = (trace, hurtOn, timeUp);
            _phase.State(Phase.Playing).OnUpdate(_ => UpdatePlaying());
            _phase.State(Phase.Dying)
                .OnEnter(() => { })
                .OnUpdate(_ => UpdateDying())
                .When(() => _phase.SummedTime > 2.4f, Phase.Done);   // the game's own comparison, on the same number
            _phase.State(Phase.Done).OnEnter(() => _trace.Add(Update, "done"));
        }

        public void Step(float dt)
        {
            Update++;
            _phase.Update(dt);
            if (Phase != Phase.Dying) _trace.Add(Update, "camera follows");
        }

        private void UpdatePlaying()
        {
            _trace.Add(Update, "player steps");
            if (Array.IndexOf(_hurtOn, Update) >= 0) Die("hit");
            if (Phase != Phase.Playing) return;
            _trace.Add(Update, "enemies step");
            if (Update >= _timeUp && Phase == Phase.Playing) Die("time");
        }

        private void Die(string cause)
        {
            if (Phase != Phase.Playing) return;
            _phase.Go(Phase.Dying);
            _trace.Add(Update, $"dies of {cause}");
        }

        private void UpdateDying()
        {
            if (_phase.SummedTime < 0.3f) return;
            _trace.Add(Update, "falls");
        }
    }

    [TestMethod]
    public void Meadow_runs_stage_ends_a_phase_in_the_middle_of_an_update_and_reads_it_back_on_a_machine()
    {
        foreach (float step in new[] { Step, 1f / 50f, 1f / 144f })
        foreach (var (hurtOn, timeUp) in new[] { (new[] { 40 }, 9999), (Array.Empty<int>(), 25), (new[] { 1 }, 9999), (new[] { 30, 31 }, 30) })
        {
            var byHand = new Trace();
            var onMachine = new Trace();
            var hand = new StageByHand(byHand, hurtOn, timeUp);
            var machine = new StageOnAMachine(onMachine, hurtOn, timeUp);
            for (int update = 1; update <= 460; update++)
            {
                hand.Step(step);
                machine.Step(step);
                Assert.AreEqual(hand.Phase, machine.Phase, $"the phase after update {update}");
            }
            CollectionAssert.AreEqual(byHand.Lines, onMachine.Lines, $"hurt on {string.Join(",", hurtOn)}, time up at {timeUp}, step {step}");
            Assert.AreEqual(Phase.Done, machine.Phase);
        }
    }

    // ---------------------------------------------------------------- Courtyard Key: the play mode

    private enum Mode { Play, Scroll, Cutscene }

    /// <summary>
    /// The shape of Courtyard Key's play update: the hero and the actors step, any of them may start a cutscene or a
    /// scroll, and the exits of the room are checked only when the mode is still play.
    /// </summary>
    [TestMethod]
    public void Courtyard_keys_play_update_sets_the_mode_and_reads_it_again_on_a_machine()
    {
        int[] cutsceneOn = [5, 20], scrollOn = [11], backOn = [8, 15, 23];
        var byHand = new List<string>();
        var onMachine = new List<string>();

        // By hand: a field.
        {
            var mode = Mode.Play;
            for (int update = 1; update <= 30; update++)
            {
                if (Array.IndexOf(backOn, update) >= 0) mode = Mode.Play;
                switch (mode)
                {
                    case Mode.Play:
                        byHand.Add($"{update}: actors step");
                        if (Array.IndexOf(cutsceneOn, update) >= 0) mode = Mode.Cutscene;
                        if (Array.IndexOf(scrollOn, update) >= 0) mode = Mode.Scroll;
                        if (mode == Mode.Play) byHand.Add($"{update}: exits checked");
                        break;
                    case Mode.Scroll: byHand.Add($"{update}: scrolls"); break;
                    case Mode.Cutscene: byHand.Add($"{update}: effects step"); break;
                }
                byHand.Add($"{update}: hud, mode {mode}");
            }
        }

        // On a machine: the same lines inside the states' updates.
        {
            var mode = new StateMachine<Mode>(Mode.Play);
            int update = 0;
            mode.State(Mode.Play).OnUpdate(_ =>
            {
                onMachine.Add($"{update}: actors step");
                if (Array.IndexOf(cutsceneOn, update) >= 0) mode.Go(Mode.Cutscene);
                if (Array.IndexOf(scrollOn, update) >= 0) mode.Go(Mode.Scroll);
                if (mode.Current == Mode.Play) onMachine.Add($"{update}: exits checked");
            });
            mode.State(Mode.Scroll).OnUpdate(_ => onMachine.Add($"{update}: scrolls"));
            mode.State(Mode.Cutscene).OnUpdate(_ => onMachine.Add($"{update}: effects step"));
            for (update = 1; update <= 30; update++)
            {
                if (Array.IndexOf(backOn, update) >= 0) mode.Go(Mode.Play);
                mode.Update(Step);
                onMachine.Add($"{update}: hud, mode {mode.Current}");
            }
        }

        CollectionAssert.AreEqual(byHand, onMachine);
    }
}

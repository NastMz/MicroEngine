using MicroEngine.Kernel;

namespace MicroEngine;

/// <summary>The event type of a state machine that has no events (<see cref="StateMachine{TState}"/>).</summary>
public enum NoEvent { }

/// <summary>Something stepped like a state machine: what a scene's <c>StateMachines</c> system runs.</summary>
public interface IStateMachine : IStateHashed
{
    /// <summary>Advances the machine by one step of <paramref name="dt"/> seconds.</summary>
    void Update(float dt);
}

/// <summary>A machine's state and how long it has been in it, to save and restore (<see cref="StateMachine{TState, TEvent}.Restore"/>).</summary>
/// <param name="State">The state.</param>
/// <param name="Time">Seconds in that state.</param>
/// <param name="Steps">Updates in that state (<see cref="StateMachine{TState, TEvent}.Steps"/>).</param>
/// <param name="SummedTime">
/// The seconds in that state as a single-precision sum (<see cref="StateMachine{TState, TEvent}.SummedTime"/>); null,
/// what a save written before it existed holds, restores it from <paramref name="Time"/>.
/// </param>
public readonly record struct MachineSnapshot<TState>(TState State, float Time, int Steps = 0, float? SummedTime = null);

/// <summary>A state machine without events: its states change by conditions, by time and by <c>Go</c>.</summary>
/// <typeparam name="TState">The states, usually an enum.</typeparam>
public sealed class StateMachine<TState> : StateMachine<TState, NoEvent> where TState : notnull
{
    /// <summary>Creates a machine that starts in <paramref name="initial"/>.</summary>
    public StateMachine(TState initial) : base(initial) { }
}

/// <summary>
/// A state machine for gameplay: a character's moves, an enemy's behaviour, a boss's phases, the flow of a level. Each
/// state has what runs when it is entered, every step while it lasts and when it is left, and the ways out of it: a
/// condition checked every step (<c>When</c>), a time in the state in seconds (<c>After</c>) or in updates
/// (<c>AfterSteps</c>) or an event the game fires (<c>On</c>). The machine keeps the seconds and the updates spent in
/// the current state, runs on whatever step it is given (so it follows a scene's clock through slow motion and a
/// hitstop), needs no scene (the owner of a rule object calls <see cref="Update"/>), takes part in the state hash and
/// can be saved and restored. Stepping and firing allocate nothing.
/// </summary>
/// <remarks>
/// <para>
/// One step (<see cref="Update"/>) adds the step to the time, runs the update of the current state (its parents'
/// first), then takes at most one way out: the current state's, in the order they were declared, then its parents',
/// then those declared on <see cref="Any"/>. That order is the priority of an interruption.
/// </para>
/// <para>
/// A change runs to completion: the exits, then the entries, then <see cref="Changed"/>. An event fired or a state
/// asked for from inside an exit or an entry waits and is applied right after, in the order asked, so a handler
/// never sees the machine half changed.
/// </para>
/// <para>
/// From a state's update (<c>OnUpdate</c>) the machine is whole, so <see cref="Go"/> and <see cref="Fire"/> change the
/// state at once: the exits and the entries have run when the call returns, <see cref="Current"/> is the new state on
/// the next line, and the rules that end a phase in the middle of an update read it back in the same update
/// (<c>Die(); if (machine.Current != Phase.Playing) return;</c>). Nothing else of the state that was left runs in that
/// step: no further update handler (its own, its parts') and no way out; the new state's update starts with the next
/// step, with a time of zero.
/// </para>
/// <para>
/// A state may be a part of another (<c>SubstateOf</c>): the parent's ways out and events apply to all its parts, and
/// its entry and exit run only when the machine crosses its border.
/// </para>
/// </remarks>
/// <typeparam name="TState">The states, usually an enum.</typeparam>
/// <typeparam name="TEvent">The events the game fires, usually an enum.</typeparam>
/// <example>
/// <code>
/// var enemy = new StateMachine&lt;Enemy, Hit&gt;(Enemy.Patrol);
/// enemy.State(Enemy.Patrol)
///     .OnUpdate(dt => Walk(dt))
///     .When(() => SeesPlayer, Enemy.Chase);
/// enemy.State(Enemy.Chase)
///     .OnEnter(() => Audio.Play("alert"))
///     .OnUpdate(dt => RunAtPlayer(dt))
///     .When(() => !SeesPlayer, Enemy.Patrol);
/// enemy.State(Enemy.Stunned).After(0.8f, Enemy.Patrol);
/// enemy.Any.On(Hit.Stomp, Enemy.Stunned);
///
/// enemy.Update(dt);          // every step
/// enemy.Fire(Hit.Stomp);     // when it happens
/// </code>
/// </example>
public class StateMachine<TState, TEvent> : IStateMachine
    where TState : notnull
    where TEvent : notnull
{

    internal sealed class Node(TState? id, int index)
    {
        public readonly TState? Id = id;
        public readonly int Index = index;
        public Node? Parent;
        public Action? Enter, Exit;
        public List<Action<float>>? Updates;
        public readonly List<Rule> Rules = [];
        public readonly List<EventRule> Events = [];
        public double EnteredAt;      // on the clock the ways out by time are measured on
        public double EnteredSum;     // on the plain sum of the steps, which Time reports
        public long EnteredStep;
        public float Summed;          // the steps since it was entered, added in single precision as a hand-kept timer adds them
        public bool Restored;         // EnteredAt came from a snapshot's float and waits for the first step
    }

    internal readonly record struct Rule(Func<bool>? When, double After, int Steps, Node Target);
    internal readonly record struct EventRule(TEvent Event, Node? Target, Func<bool>? Guard, Action? Action);
    private readonly record struct Request(bool IsEvent, TEvent? Event, Node? Target);

    /// <summary>
    /// The most changes of state one call makes (<see cref="Update"/>, <see cref="Go"/>, <see cref="Fire"/>,
    /// <see cref="Start"/>), counting those its handlers ask for: entries, exits or handlers of <see cref="Changed"/>
    /// that keep asking for the next change never settle, and the call that reaches this number throws.
    /// </summary>
    public const int MaxChangesPerCall = 1000;

    private readonly Dictionary<TState, Node> _nodes = [];
    private readonly List<Node> _path = [];
    private readonly Queue<Request> _waiting = new();
    private readonly Node _any = new(default, -1);
    private readonly EqualityComparer<TEvent> _events = EqualityComparer<TEvent>.Default;
    private Node _current;
    private TState _previous;
    private StepClock _time;
    private bool _timed;      // whether the update in progress has time: ways out by time are taken only then
    private double _clock => _time.Now;
    private double _sum;      // the steps as given, added up: what Time has always reported
    private long _steps => _time.Updates;
    private bool _started;
    private bool _changing;   // exits or entries are running: a change asked for now waits
    private int _handlers;    // handlers of the machine on the stack: it cannot be updated or restored from them
    private int _changes;
    private int _calls;       // calls of the machine on the stack: the changes of the outermost one are counted together
    private int _chain;       // changes made since the outermost call began
    private List<TState>? _round;   // the states of the latest changes, kept only near the limit, to name them

    /// <summary>Creates a machine that starts in <paramref name="initial"/>. Its entry runs at the first step, the first event or <see cref="Start"/>, so the states can be declared first.</summary>
    public StateMachine(TState initial)
    {
        ArgumentNullException.ThrowIfNull(initial);
        _current = NodeOf(initial);
        _previous = initial;
        Any = new StateConfig(this, _any);
    }

    /// <summary>The current state.</summary>
    public TState Current => _current.Id!;
    /// <summary>The state before the latest change; the initial state until the first one.</summary>
    public TState Previous => _previous;
    /// <summary>
    /// Seconds spent in the current state: 0 when it is entered, then the sum of the steps since, as they were given. It
    /// is a number to read, draw and save; leave a state after a time with <c>After</c>, which counts exactly, and not
    /// by comparing this sum with the time.
    /// </summary>
    public float Time => (float)(_sum - _current.EnteredSum);
    /// <summary>
    /// Seconds spent in the current state, added one step at a time in single precision: bit for bit the number a timer
    /// kept by hand holds (<c>t = 0</c> on entry, <c>t += dt</c> every update). A game that moves such a timer onto a
    /// machine compares and draws with this one and changes nothing: <c>When(() => machine.SummedTime > 1.6f, next)</c>
    /// leaves on the update <c>if (t > 1.6f)</c> did, at any update rate and through slow motion, where
    /// <c>After(1.6f, next)</c> leaves on the exact one. Like any single-precision sum it drifts (a tenth of a second
    /// after ten minutes at 60 updates a second): <see cref="Time"/> and <see cref="Steps"/> are the numbers that do not.
    /// </summary>
    public float SummedTime => _current.Summed;
    /// <summary>Updates spent in the current state: 0 when it is entered, then one more for every update of more than zero seconds.</summary>
    public int Steps => (int)(_steps - _current.EnteredStep);
    /// <summary>How many changes of state the machine made.</summary>
    public int Changes => _changes;
    /// <summary>Whether the initial state was entered.</summary>
    public bool IsStarted => _started;

    /// <summary>Raised after every change, with the state left and the state entered, once the entries ran.</summary>
    public event Action<TState, TState>? Changed;
    /// <summary>Raised when an event is fired that no way out of the current state, its parents or <see cref="Any"/> takes.</summary>
    public event Action<TState, TEvent>? Unhandled;
    /// <summary>When true, an event nothing takes throws <see cref="InvalidOperationException"/> instead of being ignored. False by default.</summary>
    public bool ThrowOnUnhandled { get; set; }

    /// <summary>What applies in every state, after the state's own and its parents': ways out and events that interrupt anything (a hit that stuns, a death).</summary>
    public StateConfig Any { get; }

    /// <summary>Declares or continues declaring <paramref name="state"/>.</summary>
    public StateConfig State(TState state) => new(this, NodeOf(state));

    /// <summary>Whether the machine is in <paramref name="state"/> or in one of its parts.</summary>
    public bool IsIn(TState state)
    {
        for (var node = _current; node is not null; node = node.Parent)
            if (EqualityComparer<TState>.Default.Equals(node.Id, state)) return true;
        return false;
    }

    /// <summary>Seconds since <paramref name="state"/> was entered while the machine is in it or in one of its parts; 0 otherwise.</summary>
    public float TimeIn(TState state)
    {
        for (var node = _current; node is not null; node = node.Parent)
            if (EqualityComparer<TState>.Default.Equals(node.Id, state)) return (float)(_sum - node.EnteredSum);
        return 0;
    }

    /// <summary>The single-precision sum of the seconds since <paramref name="state"/> was entered (<see cref="SummedTime"/>) while the machine is in it or in one of its parts; 0 otherwise.</summary>
    public float SummedTimeIn(TState state)
    {
        for (var node = _current; node is not null; node = node.Parent)
            if (EqualityComparer<TState>.Default.Equals(node.Id, state)) return node.Summed;
        return 0;
    }

    /// <summary>Updates since <paramref name="state"/> was entered while the machine is in it or in one of its parts; 0 otherwise.</summary>
    public int StepsIn(TState state)
    {
        for (var node = _current; node is not null; node = node.Parent)
            if (EqualityComparer<TState>.Default.Equals(node.Id, state)) return (int)(_steps - node.EnteredStep);
        return 0;
    }

    /// <summary>
    /// Sets the seconds spent in the current state, as if it had been entered that long ago: a head start
    /// (<c>Go</c> then <c>SetTime</c>), a state held at a moment while something else finishes, a countdown put back.
    /// Its ways out by time count from the new value and <see cref="SummedTime"/> takes it; nothing runs. The parents
    /// of the state keep their own time, and <see cref="Steps"/> does not change.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="seconds"/> is negative or not a number.</exception>
    public void SetTime(float seconds)
    {
        if (!(seconds >= 0) || float.IsInfinity(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "A time is zero or more seconds.");
        _current.EnteredAt = _clock - StepClock.Meant(seconds);
        _current.EnteredSum = _sum - seconds;
        _current.Summed = seconds;
        _current.Restored = false;
    }

    /// <summary>
    /// Sets the updates spent in the current state (<see cref="Steps"/>), as <see cref="SetTime"/> sets its seconds.
    /// Its ways out by steps count from the new value. The parents of the state keep their own.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="steps"/> is negative.</exception>
    public void SetSteps(int steps)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(steps);
        _current.EnteredStep = _steps - steps;
    }

    /// <summary>
    /// Enters the initial state now (its parents' entries first) and makes what those entries ask for with
    /// <see cref="Go"/> or <see cref="Fire"/>: it returns in the state they settled on, which is the one the first
    /// step updates. Does nothing once started.
    /// </summary>
    /// <exception cref="InvalidOperationException">The entries ask for more than <see cref="MaxChangesPerCall"/> changes.</exception>
    public void Start()
    {
        if (_started) return;
        _started = true;
        Begin();
        try
        {
            _changing = true;
            _handlers++;
            try { EnterFrom(null, _current); }
            finally { _changing = false; _handlers--; }
            Drain();
        }
        finally { _calls--; }
    }

    /// <summary>Opens a call of the machine: the changes made until the outermost one returns count against <see cref="MaxChangesPerCall"/>.</summary>
    private void Begin()
    {
        if (_calls++ > 0) return;
        _chain = 0;
        _round?.Clear();
    }

    /// <summary>Advances the machine by one step: see the remarks of <see cref="StateMachine{TState, TEvent}"/>.</summary>
    /// <param name="dt">
    /// The step in seconds. Zero runs the updates and the conditions without moving the time or the steps, and takes no
    /// way out by time or by steps; a negative, infinite or not-a-number step is taken as zero.
    /// </param>
    /// <exception cref="InvalidOperationException">Called from one of the machine's own handlers, or its handlers ask for more than <see cref="MaxChangesPerCall"/> changes.</exception>
    public void Update(float dt)
    {
        if (_handlers > 0) throw new InvalidOperationException("A state machine cannot be updated from one of its own handlers.");
        Begin();
        try { Step(dt); }
        finally { _calls--; }
    }

    private void Step(float dt)
    {
        Start();
        // A step that is no time (zero, negative, infinite, not a number) moves no clock and takes no way out by time.
        if (StepClock.IsTime(dt)) SettleRestored(dt);
        _timed = _time.Advance(dt);
        if (_timed)
        {
            _sum += dt;
            for (var node = _current; node is not null; node = node.Parent) node.Summed += dt;
        }
        else dt = 0;
        int before = _changes;
        _handlers++;
        try { UpdatePath(_current, dt, before); }
        finally { _handlers--; }
        Drain();
        // A handler that changed the state already took this step's way out.
        if (_changes != before) return;
        if (FindRule() is { } target) Change(target);
    }

    /// <summary>
    /// A snapshot holds the time in a state as a float. When that time is the saved number of updates of the step the
    /// machine now runs on, to the precision a float has, the state is taken as entered exactly that many updates ago,
    /// so a restored machine leaves on the update the saved one would have.
    /// </summary>
    private void SettleRestored(float dt)
    {
        for (var node = _current; node is not null; node = node.Parent)
        {
            if (!node.Restored) continue;
            node.Restored = false;
            double saved = _clock - node.EnteredAt, counted = (_steps - node.EnteredStep) * StepClock.Counted(dt);
            if (Math.Abs(counted - saved) <= 1e-6 * Math.Max(1, saved)) node.EnteredAt = _clock - counted;
        }
    }

    /// <summary>
    /// Runs the updates of the path to <paramref name="node"/>, outermost first, until one of them changes the state:
    /// what is left belongs to a state the machine is no longer in.
    /// </summary>
    private void UpdatePath(Node node, float dt, int changes)
    {
        if (node.Parent is { } parent) UpdatePath(parent, dt, changes);
        if (node.Updates is not { } updates) return;
        for (int i = 0; i < updates.Count && _changes == changes; i++) updates[i](dt);
    }

    /// <summary>
    /// The first way out that applies, or null. A condition that changes the state itself ends the search with
    /// nothing: the ways out that are left belong to a state the machine is no longer in.
    /// </summary>
    private Node? FindRule()
    {
        int changes = _changes;
        for (var node = _current; node is not null; node = node.Parent)
        {
            var found = FirstRule(node, node, changes);
            if (found is not null || _changes != changes) return found;
        }
        return FirstRule(_any, _current, changes);
    }

    private Node? FirstRule(Node owner, Node timed, int changes)
    {
        foreach (var rule in owner.Rules)
        {
            if (rule.After >= 0 && (!_timed || _clock - timed.EnteredAt < rule.After - _time.Reach(rule.After))) continue;
            if (rule.Steps >= 0 && (!_timed || _steps - timed.EnteredStep < rule.Steps)) continue;
            if (rule.When is { } when)
            {
                bool holds = when();
                if (_changes != changes) return null;
                if (!holds) continue;
            }
            return rule.Target;
        }
        return null;
    }

    /// <summary>
    /// Fires <paramref name="trigger"/>: the first way out that takes it (the current state's, then its parents', then
    /// <see cref="Any"/>'s) changes the state or runs its action, before the call returns. Fired from an exit or an
    /// entry, it waits until the change in progress is complete. A guard that changes the state itself takes the
    /// event: no other way out of the state that was left is looked at.
    /// </summary>
    /// <returns>False when nothing took the event; true when it was taken or is waiting.</returns>
    /// <exception cref="InvalidOperationException">Nothing took the event and <see cref="ThrowOnUnhandled"/> is set, or the change leads to more than <see cref="MaxChangesPerCall"/> changes.</exception>
    public bool Fire(TEvent trigger)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        if (_changing) { _waiting.Enqueue(new Request(true, trigger, null)); return true; }
        Begin();
        try
        {
            Start();
            bool taken = FireNow(trigger);
            Drain();
            return taken;
        }
        finally { _calls--; }
    }

    private bool FireNow(TEvent trigger)
    {
        int changes = _changes;
        for (var node = _current; node is not null; node = node.Parent)
            if (TryEvents(node, trigger, changes)) return true;
        if (TryEvents(_any, trigger, changes)) return true;
        Unhandled?.Invoke(Current, trigger);
        if (ThrowOnUnhandled) throw new InvalidOperationException($"Nothing takes the event {trigger} in the state {Current}.");
        return false;
    }

    private bool TryEvents(Node node, TEvent trigger, int changes)
    {
        foreach (var rule in node.Events)
        {
            if (!_events.Equals(rule.Event, trigger)) continue;
            if (rule.Guard is { } guard)
            {
                bool holds = guard();
                // A guard that changed the state took the event: what is left belongs to a state the machine left.
                if (_changes != changes) return true;
                if (!holds) continue;
            }
            if (rule.Action is { } action) Run(action);
            if (rule.Target is { } target) ChangeNow(target);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Changes to <paramref name="state"/> whatever the declared ways out say, running the exits and the entries.
    /// Going to the current state leaves and enters it again. The change is complete when the call returns, also from
    /// a state's update: <see cref="Current"/> is <paramref name="state"/> on the next line. Called from an exit or an
    /// entry, it waits until the change in progress is complete.
    /// </summary>
    /// <exception cref="InvalidOperationException">The change leads to more than <see cref="MaxChangesPerCall"/> changes: entries, exits or handlers of <see cref="Changed"/> that keep asking for the next one.</exception>
    public void Go(TState state)
    {
        var target = NodeOf(state);
        if (_changing) { _waiting.Enqueue(new Request(false, default, target)); return; }
        Begin();
        try
        {
            Start();
            Change(target);
        }
        finally { _calls--; }
    }

    /// <summary>The current state, its time and its steps, to write into a save.</summary>
    public MachineSnapshot<TState> Snapshot() => new(Current, Time, Steps, SummedTime);

    /// <summary>
    /// Puts the machine in the state of <paramref name="snapshot"/> with its time and steps, without running any exit or
    /// entry: what loading a save does. The parents of the state take the same time and steps. The machine counts as
    /// started, and its ways out by time and by steps are taken on the update the saved machine would have taken them.
    /// </summary>
    /// <exception cref="InvalidOperationException">Called from one of the machine's own handlers.</exception>
    public void Restore(MachineSnapshot<TState> snapshot)
    {
        if (_handlers > 0) throw new InvalidOperationException("A state machine cannot be restored from one of its own handlers.");
        _current = NodeOf(snapshot.State);
        _previous = snapshot.State;
        _started = true;
        _waiting.Clear();
        for (var node = _current; node is not null; node = node.Parent)
        {
            node.EnteredAt = _clock - snapshot.Time;
            node.EnteredSum = _sum - snapshot.Time;
            node.EnteredStep = _steps - snapshot.Steps;
            node.Summed = snapshot.SummedTime ?? snapshot.Time;
            node.Restored = true;
        }
    }

    /// <summary>Adds the current state (by the order the states were first named) and the time, the steps and the summed time in it and in each of its parents.</summary>
    public void HashState(StateHasher hash)
    {
        ArgumentNullException.ThrowIfNull(hash);
        hash.Add(_started);
        for (var node = _current; node is not null; node = node.Parent)
        {
            hash.Add(node.Index);
            hash.Add((float)(_sum - node.EnteredSum));
            hash.Add(_steps - node.EnteredStep);
            hash.Add(node.Summed);
        }
    }

    private Node NodeOf(TState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (!_nodes.TryGetValue(state, out var node)) _nodes[state] = node = new Node(state, _nodes.Count);
        return node;
    }

    private void Change(Node target)
    {
        ChangeNow(target);
        Drain();
    }

    private void ChangeNow(Node target)
    {
        var from = _current;
        Count(from, target);
        var border = from == target ? target.Parent : CommonParent(from, target);
        _changing = true;
        _handlers++;
        try
        {
            for (var node = from; node is not null && node != border; node = node.Parent) node.Exit?.Invoke();
            _previous = from.Id!;
            _current = target;
            _changes++;
            EnterFrom(border, target);
        }
        finally { _changing = false; _handlers--; }
        Changed?.Invoke(_previous, Current);
    }

    /// <summary>
    /// Counts one more change of the call in progress, and refuses it past <see cref="MaxChangesPerCall"/>: entries,
    /// exits or handlers that keep asking for the next change would otherwise never return.
    /// </summary>
    private void Count(Node from, Node target)
    {
        const int Named = 8;
        if (++_chain > MaxChangesPerCall - Named) (_round ??= []).Add(from.Id!);
        if (_chain <= MaxChangesPerCall) return;
        // Nothing of the round is left waiting: the machine stays in the state it reached and goes on from there.
        _waiting.Clear();
        string round = string.Join(" > ", _round!) + " > " + target.Id;
        _round!.Clear();
        _chain = 0;
        throw new InvalidOperationException(
            $"More than {MaxChangesPerCall} changes of state in one call: they never settle. The last ones: {round}. " +
            "An entry, an exit or a handler of Changed asks for a change that leads back to itself.");
    }

    /// <summary>Enters the states from just under <paramref name="border"/> down to <paramref name="target"/>, outermost first.</summary>
    private void EnterFrom(Node? border, Node target)
    {
        int start = _path.Count;
        for (var node = target; node is not null && node != border; node = node.Parent) _path.Add(node);
        for (int i = _path.Count - 1; i >= start; i--)
        {
            _path[i].EnteredAt = _clock;
            _path[i].EnteredSum = _sum;
            _path[i].Summed = 0;
            _path[i].Restored = false;
            _path[i].EnteredStep = _steps;
            _path[i].Enter?.Invoke();
        }
        _path.RemoveRange(start, _path.Count - start);
    }

    private static Node? CommonParent(Node a, Node b)
    {
        for (var x = a; x is not null; x = x.Parent)
            for (var y = b; y is not null; y = y.Parent)
                if (x == y) return x;
        return null;
    }

    /// <summary>Runs the action of an event taken without leaving the state: the machine is whole, so it may change it.</summary>
    private void Run(Action action)
    {
        _handlers++;
        try { action(); }
        finally { _handlers--; }
    }

    private void Drain()
    {
        while (!_changing && _waiting.TryDequeue(out var request))
        {
            if (request.IsEvent) FireNow(request.Event!);
            else ChangeNow(request.Target!);
        }
    }

    /// <summary>The declaration of one state (or of <see cref="Any"/>); every call returns it, to chain them.</summary>
    public sealed class StateConfig
    {
        private readonly StateMachine<TState, TEvent> _machine;
        private readonly Node _node;

        internal StateConfig(StateMachine<TState, TEvent> machine, Node node)
        {
            _machine = machine;
            _node = node;
        }

        private bool IsAny => _node == _machine._any;

        /// <summary>Runs when the state is entered. Several calls add up, in order.</summary>
        /// <exception cref="InvalidOperationException">Declared on <see cref="Any"/>, which is never entered.</exception>
        public StateConfig OnEnter(Action action)
        {
            ArgumentNullException.ThrowIfNull(action);
            ThrowIfAny(nameof(OnEnter));
            _node.Enter += action;
            return this;
        }

        /// <summary>
        /// Runs every step while the machine is in the state or in one of its parts, with the step. Several calls add
        /// up, in order. A handler may change the state (<c>Go</c>, <c>Fire</c>): the change is made at once, and the
        /// handlers after it do not run in that step.
        /// </summary>
        /// <exception cref="InvalidOperationException">Declared on <see cref="Any"/>.</exception>
        public StateConfig OnUpdate(Action<float> action)
        {
            ArgumentNullException.ThrowIfNull(action);
            ThrowIfAny(nameof(OnUpdate));
            (_node.Updates ??= []).Add(action);
            return this;
        }

        /// <summary>Runs when the state is left. Several calls add up, in order.</summary>
        /// <exception cref="InvalidOperationException">Declared on <see cref="Any"/>, which is never left.</exception>
        public StateConfig OnExit(Action action)
        {
            ArgumentNullException.ThrowIfNull(action);
            ThrowIfAny(nameof(OnExit));
            _node.Exit += action;
            return this;
        }

        /// <summary>Makes the state a part of <paramref name="parent"/>: the parent's ways out and events apply to it, and the parent's entry and exit run only when the machine crosses the parent's border.</summary>
        /// <exception cref="InvalidOperationException">Declared on <see cref="Any"/>, the state already has a parent, or the parent is the state or one of its parts.</exception>
        public StateConfig SubstateOf(TState parent)
        {
            ThrowIfAny(nameof(SubstateOf));
            var node = _machine.NodeOf(parent);
            if (_node.Parent is not null && _node.Parent != node)
                throw new InvalidOperationException($"{_node.Id} is already a part of {_node.Parent.Id}.");
            for (var up = node; up is not null; up = up.Parent)
                if (up == _node) throw new InvalidOperationException($"{parent} cannot be the parent of {_node.Id}: it is that state or one of its parts.");
            _node.Parent = node;
            return this;
        }

        /// <summary>A way out checked every step: when <paramref name="condition"/> is true the machine changes to <paramref name="target"/>.</summary>
        public StateConfig When(Func<bool> condition, TState target)
        {
            ArgumentNullException.ThrowIfNull(condition);
            _node.Rules.Add(new Rule(condition, -1, -1, _machine.NodeOf(target)));
            return this;
        }

        /// <summary>
        /// A way out by time: once the state lasted <paramref name="seconds"/> (and <paramref name="condition"/> is true,
        /// when given) the machine changes to <paramref name="target"/>, on the update on which the time reaches them.
        /// At a fixed rate of R updates a second that is after exactly <paramref name="seconds"/> x R updates when the
        /// product is a whole number (1.9 seconds at 60: 114) and after the next whole number otherwise; zero seconds is
        /// the first update in the state that has time. Declared on a parent, the time is the parent's; declared on
        /// <see cref="Any"/>, the current state's.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="seconds"/> is negative or not a number.</exception>
        public StateConfig After(float seconds, TState target, Func<bool>? condition = null)
        {
            if (!(seconds >= 0) || float.IsInfinity(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "A time is zero or more seconds.");
            _node.Rules.Add(new Rule(condition, StepClock.Meant(seconds), -1, _machine.NodeOf(target)));
            return this;
        }

        /// <summary>
        /// A way out by updates: once the state lasted <paramref name="steps"/> updates (and <paramref name="condition"/>
        /// is true, when given) the machine changes to <paramref name="target"/>, on that update. It counts updates,
        /// not time: the length in seconds follows the update rate, slow motion does not stretch it, and an update of
        /// zero seconds (a frozen world) is not counted. For a game that thinks in frames, and for a hand-kept timer
        /// moved onto a machine without changing the update it ends on. Declared on a parent, the steps are the
        /// parent's; declared on <see cref="Any"/>, the current state's.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="steps"/> is negative.</exception>
        public StateConfig AfterSteps(int steps, TState target, Func<bool>? condition = null)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(steps);
            _node.Rules.Add(new Rule(condition, -1, steps, _machine.NodeOf(target)));
            return this;
        }

        /// <summary>A way out by event: when <paramref name="trigger"/> is fired (and <paramref name="guard"/> is true, when given) the machine changes to <paramref name="target"/>.</summary>
        public StateConfig On(TEvent trigger, TState target, Func<bool>? guard = null)
        {
            ArgumentNullException.ThrowIfNull(trigger);
            _node.Events.Add(new EventRule(trigger, _machine.NodeOf(target), guard, null));
            return this;
        }

        /// <summary>Takes an event without leaving the state: when <paramref name="trigger"/> is fired (and <paramref name="guard"/> is true, when given) <paramref name="action"/> runs. An empty action ignores the event on purpose.</summary>
        public StateConfig Do(TEvent trigger, Action action, Func<bool>? guard = null)
        {
            ArgumentNullException.ThrowIfNull(trigger);
            ArgumentNullException.ThrowIfNull(action);
            _node.Events.Add(new EventRule(trigger, null, guard, action));
            return this;
        }

        private void ThrowIfAny(string member)
        {
            if (IsAny) throw new InvalidOperationException($"{member} belongs to a state; Any only holds ways out and events.");
        }
    }
}

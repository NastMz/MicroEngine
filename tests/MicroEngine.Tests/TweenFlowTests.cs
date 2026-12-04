using System.Collections;
using MicroEngine.Core;
using MicroEngine.Graphics;
using MicroEngine.Kernel;
using MicroEngine.Scenes;

namespace MicroEngine.Tests;

/// <summary>
/// What a tween tells and takes beyond its progress: the time it has played and has left, a pause, a delay in updates;
/// and when a tween and a coroutine started in a scene's <c>Enter</c> first run.
/// </summary>
[TestClass]
public sealed class TweenFlowTests
{
    private const float Step = 1f / 60f;
    private static readonly int[] Rates = [60, 50, 144];

    private static int Bits(float value) => BitConverter.SingleToInt32Bits(value);

    private sealed class TestGame(Scene first) : Game
    {
        public override GameSettings Settings { get; } = new("tween-flow");
        protected override void Load() => Scenes.Push(first);
    }

    private sealed class Stage : Scene
    {
        public int Updates;
        public Action<Stage>? OnEnter;
        public Action<Stage>? OnUpdate;
        public override void Enter() => OnEnter?.Invoke(this);
        public override void Update(float dt) { Updates++; OnUpdate?.Invoke(this); }
        public override void Draw(IRenderer renderer) { }
    }

    private static TestGame Start(Scene scene)
    {
        var game = new TestGame(scene);
        game.InitializeForTest(new HeadlessPlatform());
        return game;
    }

    private static ulong Hash(IStateHashed hashed)
    {
        var hash = new StateHasher();
        hashed.HashState(hash);
        return hash.Value;
    }

    // ---------------------------------------------------------------- elapsed and remaining

    [TestMethod]
    public void A_tween_tells_the_seconds_it_has_played_and_has_left()
    {
        var tweener = new Tweener();
        var tween = tweener.Add(0.5f, _ => { }, Ease.Linear, delay: 2 * Step);
        Assert.AreEqual(0f, tween.Elapsed);
        Assert.AreEqual(0.5f, tween.Remaining, "the whole length while it waits for its delay");
        tweener.Update(Step);
        tweener.Update(Step);       // the delay ends: the starting value
        Assert.AreEqual(0f, tween.Elapsed);
        float t = 0;
        for (int update = 1; update < 30; update++)
        {
            tweener.Update(Step);
            t += Step;
            Assert.AreEqual(Bits(t), Bits(tween.Elapsed), $"update {update}");
            Assert.AreEqual(Bits(0.5f - t), Bits(tween.Remaining), $"update {update}");
            Assert.AreEqual(Bits(t / 0.5f), Bits(tween.Progress));
        }
        tweener.Update(Step);
        Assert.IsTrue(tween.IsFinished);
        Assert.AreEqual(0.5f, tween.Elapsed, "at its end a tween has played its length");
        Assert.AreEqual(0f, tween.Remaining);

        var cancelled = tweener.Add(1f, _ => { });
        tweener.Update(Step);
        cancelled.Cancel();
        Assert.AreEqual(Step, cancelled.Elapsed, "a cancelled tween keeps what it had played");
        var completed = tweener.Add(1f, _ => { });
        completed.Complete();
        Assert.AreEqual(1f, completed.Elapsed);
        Assert.AreEqual(0f, completed.Remaining);
    }

    [TestMethod]
    public void A_tween_in_updates_tells_them_in_updates()
    {
        var tweener = new Tweener();
        var tween = tweener.AddSteps(4, _ => { });
        Assert.AreEqual(4f, tween.Remaining);
        tweener.Update(Step);
        Assert.AreEqual(1f, tween.Elapsed);
        Assert.AreEqual(3f, tween.Remaining);
        for (int i = 0; i < 3; i++) tweener.Update(Step);
        Assert.AreEqual(4f, tween.Elapsed);
        Assert.IsTrue(tween.IsFinished);
    }

    /// <summary>
    /// Trail Duel's exclamation bubble: a coroutine loop that hands the seconds elapsed to the drawing
    /// (<c>for (t = 0; t &lt; 0.7f; t += step) { _bubbleTime = t; yield return null; }</c>), and the shrine's glow
    /// (1.8 s, fed to a sine). As a yielded tween read through <c>Elapsed</c>: the same bits on the same updates, and the
    /// line after it on the same update.
    /// </summary>
    [TestMethod]
    public void A_yielded_tween_read_through_its_elapsed_time_replaces_trail_duels_loops_that_draw_from_seconds()
    {
        foreach (int rate in Rates)
        {
            float dt = 1f / rate;
            foreach (float seconds in new[] { 0.7f, 1.8f, 0.5f, 0.9f })
            {
                // The game's loop.
                var byHand = new List<int>();
                int handOver = 0, update = 0;
                float bubbleTime = -1;
                bool bubbleOn = false;
                IEnumerator Loop()
                {
                    bubbleOn = true;
                    for (float t = 0; t < seconds; t += dt) { bubbleTime = t; yield return null; }
                    bubbleOn = false;
                    handOver = update;
                }
                var loops = new CoroutineRunner();
                loops.Start(Loop());
                for (update = 1; handOver == 0; update++)
                {
                    loops.Update(dt);
                    if (bubbleOn) byHand.Add(Bits(bubbleTime));
                }

                // The same on a tween.
                var onTween = new List<int>();
                int tweenOver = 0;
                var tweener = new Tweener();
                var runner = new CoroutineRunner();
                Tween? bubble = null;
                IEnumerator Yielded()
                {
                    yield return bubble = tweener.Add(seconds, _ => { });
                    bubble = null;
                    tweenOver = update;
                }
                runner.Start(Yielded());
                for (update = 1; tweenOver == 0; update++)
                {
                    tweener.Update(dt);     // a scene's order: tweens, then coroutines
                    runner.Update(dt);
                    if (bubble is not null) onTween.Add(Bits(bubble.Elapsed));
                }

                Assert.AreEqual(handOver, tweenOver, $"{seconds} s at {rate}: the update the line after it runs");
                CollectionAssert.AreEqual(byHand, onTween, $"{seconds} s at {rate}: the seconds the drawing reads");
            }
        }
    }

    // ---------------------------------------------------------------- pausing

    [TestMethod]
    public void A_paused_tween_applies_nothing_keeps_its_time_and_goes_on_from_there()
    {
        var tweener = new Tweener();
        var values = new List<float>();
        bool done = false;
        var tween = tweener.AddSteps(4, values.Add, Ease.Linear, () => done = true);
        Assert.IsFalse(tween.Paused);
        tweener.Update(Step);
        tween.Paused = true;
        ulong paused = Hash(tweener);
        for (int i = 0; i < 10; i++) tweener.Update(Step);
        CollectionAssert.AreEqual(new[] { 0f, 0.25f }, values, "no value while paused");
        Assert.AreEqual(1f, tween.Elapsed);
        Assert.IsFalse(tween.IsFinished);
        Assert.AreEqual(1, tweener.Count, "a paused tween is still there");
        Assert.AreEqual(paused, Hash(tweener), "nothing moves while it is paused");
        tween.Paused = false;
        Assert.AreNotEqual(paused, Hash(tweener), "a paused tween and a running one will not do the same");
        for (int i = 0; i < 3; i++) tweener.Update(Step);
        CollectionAssert.AreEqual(new[] { 0f, 0.25f, 0.5f, 0.75f, 1f }, values);
        Assert.IsTrue(done);
        tween.Paused = true;
        Assert.IsFalse(tween.Paused, "a tween that ended is not paused");
    }

    [TestMethod]
    public void A_pause_holds_a_delay_and_a_waiting_coroutine_and_a_paused_tween_can_be_completed_or_cancelled()
    {
        var tweener = new Tweener();
        float value = -1;
        const float q = 1f / 64f;       // a step whose sums are exact
        var delayed = tweener.Add(2 * q, t => value = t, Ease.Linear, delay: 3 * q);
        tweener.Update(q);
        delayed.Paused = true;
        for (int i = 0; i < 10; i++) tweener.Update(q);
        Assert.AreEqual(-1f, value, "the delay does not run out while it is paused");
        delayed.Paused = false;
        tweener.Update(q);
        Assert.AreEqual(-1f, value);
        tweener.Update(q);
        Assert.AreEqual(0f, value, "three updates of delay counted in all");

        var runner = new CoroutineRunner();
        bool resumed = false;
        var held = tweener.AddSteps(2, _ => { });
        IEnumerator Routine()
        {
            yield return held;
            resumed = true;
        }
        runner.Start(Routine());
        held.Paused = true;
        for (int i = 0; i < 5; i++) { tweener.Update(Step); runner.Update(Step); }
        Assert.IsFalse(resumed, "a coroutine goes on waiting for a paused tween");
        held.Complete();
        Assert.IsTrue(held.IsFinished);
        Assert.IsFalse(held.Paused);
        tweener.Update(Step);
        runner.Update(Step);
        Assert.IsTrue(resumed);

        var dropped = tweener.Add(1f, t => value = t);
        dropped.Paused = true;
        dropped.Cancel();
        Assert.IsTrue(dropped.IsFinished);
    }

    /// <summary>
    /// Courtyard Key's room tag: an envelope read every frame whose time stops while an achievement banner shows
    /// (<c>if (!banner) t += dt</c>). On a tween paused by that condition: the same seconds on every update.
    /// </summary>
    [TestMethod]
    public void A_tween_paused_on_a_condition_counts_as_the_envelope_kept_by_hand()
    {
        foreach (int rate in Rates)
        {
            float dt = 1f / rate;
            bool Banner(int update) => update is (>= 20 and < 95) or (>= 100 and < 103);
            const float Length = 2.2f;

            var tweener = new Tweener();
            var tag = tweener.Add(Length, _ => { });
            float t = 0;
            int handEnded = 0, tweenEnded = 0;
            for (int update = 1; update <= 500; update++)
            {
                if (handEnded == 0 && !Banner(update))
                {
                    t += dt;
                    if (t >= Length) handEnded = update;
                }
                tag.Paused = Banner(update);
                tweener.Update(dt);
                if (tweenEnded == 0 && tag.IsFinished) tweenEnded = update;
                if (handEnded == 0) Assert.AreEqual(Bits(t), Bits(tag.Elapsed), $"update {update} at {rate}");
            }
            Assert.IsTrue(handEnded > 0);
            Assert.AreEqual(handEnded, tweenEnded, $"at {rate}");
        }
    }

    [TestMethod]
    public void Pausing_a_tween_and_reading_its_time_allocate_nothing()
    {
        var tweener = new Tweener();
        float sink = 0;
        var tween = tweener.Add(100f, t => sink = t);
        bool hold = false;
        MicroEngine.Testing.AllocationAssert.None(() =>
        {
            hold = !hold;
            tween.Paused = hold;
            tweener.Update(Step);
            sink += tween.Elapsed + tween.Remaining;
        }, calls: 50, because: "pausing a tween on a condition every update");
        Assert.IsTrue(tween.Elapsed > 0);
    }

    // ---------------------------------------------------------------- a delay in updates

    [TestMethod]
    public void A_tween_in_seconds_takes_a_delay_in_updates()
    {
        var tweener = new Tweener();
        var values = new List<float>();
        var tween = tweener.Add(2 * Step, values.Add, Ease.Linear, delaySteps: 3);
        Assert.AreEqual(0, values.Count, "a delayed tween leaves its target alone");
        tweener.Update(Step);
        tweener.Update(0);          // an update of no time is not counted
        tweener.Update(Step);
        Assert.AreEqual(0, values.Count);
        tweener.Update(Step);
        CollectionAssert.AreEqual(new[] { 0f }, values, "the starting value on the third update");
        tweener.Update(Step);
        tweener.Update(Step);
        Assert.AreEqual(3, values.Count);
        Assert.AreEqual(1f, values[2]);
        Assert.IsTrue(tween.IsFinished);

        // With a delay in seconds too, the tween starts when both have passed.
        values.Clear();
        tweener.Add(Step, values.Add, Ease.Linear, delay: 2 * Step, delaySteps: 5);
        for (int i = 0; i < 4; i++) tweener.Update(Step);
        Assert.AreEqual(0, values.Count);
        tweener.Update(Step);
        Assert.AreEqual(1, values.Count);
        tweener.Clear();
        values.Clear();
        tweener.Add(Step, values.Add, Ease.Linear, delay: 5 * Step, delaySteps: 2);
        for (int i = 0; i < 4; i++) tweener.Update(Step);
        Assert.AreEqual(0, values.Count);
        tweener.Update(Step);
        tweener.Update(Step);
        Assert.IsTrue(values.Count >= 1);

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => tweener.Add(1f, _ => { }, delaySteps: -1));

        var a = new Tweener();
        var b = new Tweener();
        a.Add(1f, _ => { }, delaySteps: 2);
        b.Add(1f, _ => { }, delaySteps: 3);
        Assert.AreNotEqual(Hash(a), Hash(b), "the updates of delay left are state");
    }

    // ---------------------------------------------------------------- a scene's first update

    /// <summary>
    /// Courtyard Key's opening fade. The game starts it from a coroutine in <c>Enter</c>
    /// (<c>yield return Tweens.Add(0.5f, t => _fade = 1 - t, Ease.Linear)</c>), because a tween added in <c>Enter</c>
    /// itself advances one update sooner. With a delay of one update the tween added in <c>Enter</c> gives the same
    /// value on every update.
    /// </summary>
    [TestMethod]
    public void A_tween_added_in_enter_with_one_update_of_delay_matches_the_coroutine_that_starts_it()
    {
        static List<int> Fades(Action<Stage, Action<float>> begin)
        {
            float fade = 1;
            var seen = new List<int>();
            var scene = new Stage { OnEnter = s => begin(s, t => fade = 1 - t) };
            scene.OnUpdate = _ => seen.Add(Bits(fade));
            var game = Start(scene);
            seen.Add(Bits(fade));                       // what the first frame would draw before any update
            for (int i = 0; i < 40; i++) game.StepForTest();
            return seen;
        }
        static IEnumerator Uncover(Stage s, Action<float> apply)
        {
            yield return s.Tweens.Add(0.5f, apply, Ease.Linear);
        }

        var coroutine = Fades((s, apply) => s.Coroutines.Start(Uncover(s, apply)));
        var delayed = Fades((s, apply) => s.Tweens.Add(0.5f, apply, Ease.Linear, delaySteps: 1));
        var direct = Fades((s, apply) => s.Tweens.Add(0.5f, apply, Ease.Linear));

        CollectionAssert.AreEqual(coroutine, delayed, "frame for frame");
        // Without the delay the tween is one update ahead: it advances on the scene's first update, the one on which
        // the coroutine runs its first line.
        CollectionAssert.AreEqual(coroutine.Skip(2).ToList(), direct.Skip(1).Take(coroutine.Count - 2).ToList());
        Assert.AreEqual(Bits(0f), coroutine[31], "the coroutine's fade is over on update 31");
        Assert.AreNotEqual(Bits(0f), coroutine[30]);
        Assert.AreEqual(Bits(0f), direct[30], "the tween added in Enter, on update 30");
        Assert.AreNotEqual(Bits(0f), direct[29]);
    }

    [TestMethod]
    public void In_a_scenes_first_update_a_tween_added_in_enter_advances_and_a_coroutine_started_there_runs_its_first_line()
    {
        var seen = new List<string>();
        float tween = -1;
        IEnumerator Routine(Stage s)
        {
            seen.Add($"coroutine starts with {s.Updates} updates done, the tween at {(int)MathF.Round(tween * 100)}");
            yield return null;
        }
        var scene = new Stage
        {
            OnEnter = s =>
            {
                s.Coroutines.Start(Routine(s));
                s.Tweens.Add(4 * Step, t => tween = t, Ease.Linear);
                seen.Add($"enter: the tween at {(int)MathF.Round(tween * 100)}");
            },
        };
        var game = Start(scene);
        game.StepForTest();
        CollectionAssert.AreEqual(new[] { "enter: the tween at 0", "coroutine starts with 0 updates done, the tween at 25" }, seen);
    }
}

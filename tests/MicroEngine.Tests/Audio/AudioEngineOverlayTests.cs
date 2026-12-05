using MicroEngine.Audio;
using MicroEngine.Platform;

namespace MicroEngine.Tests.Audio;

/// <summary>
/// A sink whose queued audio accepts additions (<see cref="IAudioOverlaySink"/>, the browser's): a sound starts in the
/// queue, at the first frame the sink still reaches, not after everything queued; the rest of it follows in the next
/// block without a gap or a repeated frame, through the limiter too while it is not limiting. Sounds that cannot be
/// added afterwards (while the limiter limits, or through a bus with effects) and deterministic runs start after the
/// queue, as with any sink.
/// </summary>
[TestClass]
public sealed class AudioEngineOverlayTests
{
    private const int Rate = 48000, StepFrames = Rate / 60, Queue = 4800, Margin = 736;
    private static readonly AudioFormat Stereo = new(Rate, 2);

    /// <summary>
    /// A queue like the page's: <see cref="IAudioSink.Pump"/> renders until <see cref="Queue"/> frames are ahead of the
    /// frames played, and additions reach frames from <see cref="Margin"/> after the played ones. Keeps the left channel.
    /// </summary>
    private sealed class QueueSink : IAudioSink, IAudioOverlaySink
    {
        private AudioRender? _render;
        private readonly float[] _block = new float[Queue * 2];
        public readonly List<float> Left = [];
        public readonly List<(long Frame, int Frames)> Additions = [];
        public long Played;
        public AudioFormat Format => Stereo;
        public AudioSinkSchedule Schedule => AudioSinkSchedule.HostPump;
        public int LatencyFrames => Queue;
        public long OverlayFrom => Math.Min(Left.Count, Played + Margin);
        public void Start(AudioRender render) => _render = render;
        public void Dispose() => _render = null;

        public void Pump()
        {
            int frames = (int)(Played + Queue - Left.Count);
            if (frames <= 0) return;
            var block = _block.AsSpan(0, frames * 2);
            _render!(block);
            for (int i = 0; i < block.Length; i += 2) Left.Add(block[i]);
        }

        public void Overlay(long frame, ReadOnlySpan<float> samples)
        {
            Assert.IsGreaterThanOrEqualTo(Played + Margin, frame, "an addition starts before the frames the sink reaches");
            Assert.IsLessThanOrEqualTo(Left.Count, frame + samples.Length / 2, "an addition reaches past the frames rendered");
            Additions.Add((frame, samples.Length / 2));
            for (int i = 0; i < samples.Length / 2; i++) Left[(int)frame + i] = Math.Clamp(Left[(int)frame + i] + samples[i * 2], -1, 1);
        }
    }

    private const int ToneFrames = 2000;
    private static readonly AudioClip Tone = new([.. Enumerable.Repeat(0.5f, ToneFrames)], Rate);

    /// <summary>Runs host frames of one step each (steps, then the pump, then the device plays a step); returns the frames rendered when the sound was played.</summary>
    private static (long Played, long Rendered) Run(AudioEngine engine, QueueSink sink, Action<AudioEngine>? configure = null)
    {
        configure?.Invoke(engine);
        (long played, long rendered) = (0, 0);
        for (int frame = 0; frame < 120; frame++)
        {
            if (frame == 60)
            {
                (played, rendered) = (sink.Played, sink.Left.Count);
                Assert.IsFalse(engine.Play(Tone, new PlayParameters()).IsNone);
            }
            engine.Advance();
            sink.Pump();
            sink.Played += StepFrames;
        }
        return (played, rendered);
    }

    private static (int First, int Count) Heard(List<float> left)
    {
        int first = left.FindIndex(v => v != 0);
        return (first, first < 0 ? 0 : left.Skip(first).TakeWhile(v => v != 0).Count());
    }

    [TestMethod]
    public void A_sound_starts_where_the_sink_still_reaches_and_continues_without_a_seam()
    {
        var sink = new QueueSink();
        using var engine = new AudioEngine(sink);
        var (played, rendered) = Run(engine, sink);

        Assert.HasCount(1, sink.Additions);
        var (first, count) = Heard(sink.Left);
        Assert.AreEqual(played + Margin, first, $"the sound starts a margin after the frames played (rendered {rendered}, additions {string.Join(",", sink.Additions)})");
        Assert.IsLessThan(rendered, first, "the sound starts in the queued audio, not after it");
        Assert.AreEqual(ToneFrames, count, "every frame of the sound is heard once, the seam included");
        float level = sink.Left[first];
        for (int i = first; i < first + count; i++) Assert.AreEqual(level, sink.Left[i], 1e-6f, $"frame {i}");
    }

    [TestMethod]
    public void A_deterministic_run_adds_nothing_to_the_queue()
    {
        var sink = new QueueSink();
        using var engine = new AudioEngine(sink) { Deterministic = true };
        Run(engine, sink);

        Assert.IsEmpty(sink.Additions);
        Assert.AreEqual(ToneFrames, Heard(sink.Left).Count);
    }

    [TestMethod]
    public void A_sound_through_a_limiter_that_does_not_limit_starts_in_the_queue()
    {
        var sink = new QueueSink();
        using var engine = new AudioEngine(sink, new AudioEngineSettings { Limiter = true });
        var (played, _) = Run(engine, sink);

        Assert.HasCount(1, sink.Additions);
        Assert.AreEqual(played + Margin, Heard(sink.Left).First);
        Assert.AreEqual(ToneFrames, Heard(sink.Left).Count);
    }

    [TestMethod]
    public void A_sound_while_the_limiter_limits_starts_after_the_queue()
    {
        var sink = new QueueSink();
        using var engine = new AudioEngine(sink, new AudioEngineSettings { Limiter = true });
        var loud = new AudioClip([.. Enumerable.Repeat(-1.5f, 48000)], Rate);
        var (_, rendered) = Run(engine, sink, e => e.Play(loud, new PlayParameters { Loop = true }));
        int first = sink.Left.FindIndex((int)rendered, v => v > -0.999f);

        Assert.IsEmpty(sink.Additions);
        Assert.IsGreaterThanOrEqualTo(rendered, first, "the tone is heard (the level rises off the limited loop) only after the queue");
    }
}

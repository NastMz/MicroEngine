namespace MicroEngine.Platform;

/// <summary>
/// A sink whose queue can still be added to: audio rendered earlier and not played yet accepts samples mixed into it.
/// A sink that queues far ahead of its device (browsers: the page renders once per frame, so its queue covers the
/// longest frame) implements it, and the engine's mixer starts a new sound in the queued audio, at the first frame it
/// still reaches, instead of after everything queued: the queue keeps playback safe from slow frames, and a sound waits
/// only for <see cref="OverlayFrom"/>, not for the whole queue.
/// </summary>
/// <remarks>
/// Frames are counted as the sink's render function produced them: frame 0 is the first one it asked for after
/// <see cref="IAudioSink.Start"/>. Both members are called by the render function, on the thread that renders (rule 1
/// of <see cref="IAudioSink"/>), and never block or allocate.
/// </remarks>
public interface IAudioOverlaySink
{
    /// <summary>
    /// The first rendered frame that samples added now still reach before the device plays it: the frames played so
    /// far plus a margin for the time the addition takes to arrive. Never more than the frames rendered.
    /// </summary>
    long OverlayFrom { get; }

    /// <summary>
    /// Adds interleaved <paramref name="samples"/> (the sink's format) to the queued audio from <paramref name="frame"/>
    /// on, keeping each sum within -1..1. Frames the device has played by the time they arrive are dropped. The samples
    /// are copied before it returns.
    /// </summary>
    /// <param name="frame">Rendered frame of the first sample frame; at least <see cref="OverlayFrom"/> when it was read.</param>
    /// <param name="samples">Samples to add, all before the end of what was rendered.</param>
    void Overlay(long frame, ReadOnlySpan<float> samples);
}

using System.Numerics;
using MicroEngine.Core;
using MicroEngine.Graphics;
using MicroEngine.Testing;

namespace MicroEngine.Tests;

/// <summary>
/// One <see cref="SpriteAtlas"/> read from several threads at once (tests that share an atlas, a loading thread beside
/// the game): the clips and frame lists it builds the first time they are asked for are the same for every thread.
/// </summary>
[TestClass]
public sealed class SpriteAtlasThreadsTests
{
    private const int Clips = 400, Threads = 8;

    private static SpriteAtlas Atlas()
    {
        var builder = new SpriteAtlasBuilder();
        for (int i = 0; i < Clips; i++)
            builder.AddFrames("clip" + i + "_", [new PixelImage(2, 2), new PixelImage(2, 2)], 10, Vector2.Zero, loop: i % 2 == 0);
        return builder.Build(new HeadlessGraphicsDevice());
    }

    [TestMethod]
    public void Clips_and_frames_asked_for_by_several_threads_at_once_are_built_and_shared()
    {
        // The first call for a name builds and keeps it: every round is a new atlas, so every thread meets every name new.
        for (int round = 0; round < 40; round++)
        {
            using var atlas = Atlas();
            var clips = new AnimationClip[Threads][];
            var once = new AnimationClip[Threads][];
            var frames = new IReadOnlyList<Sprite>[Threads][];
            using var start = new Barrier(Threads);
            var failures = new List<Exception>();
            var threads = new Thread[Threads];
            for (int t = 0; t < Threads; t++)
            {
                int thread = t;
                threads[t] = new Thread(() =>
                {
                    var (looping, played, lists) = (new AnimationClip[Clips], new AnimationClip[Clips], new IReadOnlyList<Sprite>[Clips]);
                    try
                    {
                        start.SignalAndWait();
                        for (int i = 0; i < Clips; i++)
                        {
                            string name = "clip" + i + "_";
                            looping[i] = atlas.Clip(name, loop: true);
                            played[i] = atlas.Clip(name, loop: false);
                            lists[i] = atlas.Frames(name);
                        }
                    }
                    catch (Exception e)
                    {
                        lock (failures) failures.Add(e);
                    }
                    (clips[thread], once[thread], frames[thread]) = (looping, played, lists);
                });
                threads[t].Start();
            }
            foreach (var thread in threads) thread.Join();
            Assert.AreEqual(0, failures.Count, $"round {round}: {(failures.Count > 0 ? failures[0].ToString() : "")}");
            for (int i = 0; i < Clips; i++)
            {
                string name = "clip" + i + "_";
                Assert.AreNotSame(clips[0][i], once[0][i]);
                Assert.IsTrue(clips[0][i].Loop);
                Assert.IsFalse(once[0][i].Loop);
                Assert.AreEqual(2, frames[0][i].Count);
                for (int t = 0; t < Threads; t++)
                {
                    Assert.AreSame(clips[0][i], clips[t][i], $"round {round}, {name}, thread {t}");
                    Assert.AreSame(once[0][i], once[t][i], $"round {round}, {name} once, thread {t}");
                    Assert.AreSame(frames[0][i], frames[t][i], $"round {round}, the frames of {name}, thread {t}");
                }
                Assert.AreSame(clips[0][i], atlas.Clip(name, loop: true));
                Assert.AreSame(frames[0][i], atlas.Frames(name));
                Assert.AreSame(i % 2 == 0 ? clips[0][i] : once[0][i], atlas.Clip(name), "what the data says");
            }
        }
    }

    [TestMethod]
    public void A_clip_or_a_frame_list_asked_for_again_makes_no_garbage()
    {
        using var atlas = Atlas();
        var names = Enumerable.Range(0, Clips).Select(i => "clip" + i + "_").ToArray();
        long Measure()
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            foreach (string name in names)
            {
                atlas.Clip(name);
                atlas.Clip(name, loop: true);
                atlas.Clip(name, loop: false);
                atlas.Frames(name);
            }
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }
        Measure();
        long least = long.MaxValue;
        for (int round = 0; round < 4; round++) least = Math.Min(least, Measure());
        Assert.AreEqual(0, least);
    }
}

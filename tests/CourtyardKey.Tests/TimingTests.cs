using CourtyardKey.Scenes;

namespace CourtyardKey.Tests;

/// <summary>
/// Presentation sequences advance by the step the loop provides, so they last the same seconds at any update rate.
/// </summary>
[TestClass]
public sealed class TimingTests
{
    [TestMethod]
    [DataRow(30)]
    [DataRow(60)]
    [DataRow(120)]
    public void TheOpeningFadeLastsHalfASecondAtAnyUpdateRate(int rate)
    {
        using var h = new Harness("road", rate);
        int steps = 0;
        bool faded = false;
        while (steps < rate * 3)
        {
            h.Step();
            steps++;
            if (h.Game.Play is not { } play) continue;
            if (play.FadeAmount > 0) faded = true;
            else if (faded) break;
        }
        Assert.IsTrue(faded, "The play scene never faded in.");
        Assert.AreEqual(0.5, steps / (double)rate, 2.5 / rate, $"{steps} steps at {rate} Hz");
    }

    [TestMethod]
    [DataRow(30)]
    [DataRow(60)]
    [DataRow(120)]
    public void TheDeathSequenceLastsTheSameSecondsAtAnyUpdateRate(int rate)
    {
        using var h = new Harness("road", rate);
        h.Step(rate);
        h.Play.Hero.TakeDamage(99, h.Play.Hero.Position);
        int steps = 0;
        while (h.Game.Scenes.Current is not GameOverScene && steps < rate * 5)
        {
            h.Step();
            steps++;
        }
        Assert.IsInstanceOfType<GameOverScene>(h.Game.Scenes.Current, "The game over screen never showed.");
        Assert.AreEqual(1.8, steps / (double)rate, 2.5 / rate, $"{steps} steps at {rate} Hz");
    }

    /// <summary>
    /// How far the screen is covered on each update of the two fades the scene starts by itself: on entering, and on
    /// continuing after a fall. Each is written as the first covered update, the last, and a sum of the values' bits.
    /// </summary>
    [TestMethod]
    public void TheSceneUncoversOnTheSameUpdates()
    {
        using var h = new Harness("road");
        Assert.AreEqual("1..30 263364942", Fade(h, 45), "entering");
        h.Play.Hero.TakeDamage(99, h.Play.Hero.Position);
        h.WaitUntil(() => h.Game.Scenes.Current is GameOverScene, 400, "game over");
        h.Step(60);
        h.Platform.Keys.Set(MicroEngine.Input.Key.Z, true);
        Assert.AreEqual("2..37 354612654", Fade(h, 60), "continuing");
    }

    private static string Fade(Harness h, int updates)
    {
        int first = 0, last = 0;
        long sum = 0;
        for (int update = 1; update <= updates; update++)
        {
            h.Step();
            float fade = h.Game.Play?.FadeAmount ?? 0;
            if (fade <= 0) continue;
            if (first == 0) first = update;
            last = update;
            sum += BitConverter.SingleToInt32Bits(fade) % 1000003 * update;
        }
        return $"{first}..{last} {sum}";
    }
}

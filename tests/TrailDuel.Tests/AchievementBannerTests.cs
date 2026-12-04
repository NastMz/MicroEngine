using MicroEngine.Core;
using TrailDuel.Rules;
using TrailDuel.Scenes;

namespace TrailDuel.Tests;

/// <summary>
/// The unlock banner follows the game's updates: it comes up on the update of the unlock, stays 3.4 seconds (205
/// updates at 60 a second: 204 sixtieths add up to a hair under 3.4 in single precision) and a second unlock waits behind the first. The update numbers are the ones the banner has
/// always had; they were recorded before the banner moved to the engine's widget.
/// </summary>
[TestClass]
public sealed class AchievementBannerTests
{
    private static Achievement? Shown(Harness h) => h.Game.Banner.Current;
    private static int Waiting(Harness h) => h.Game.Banner.Queue.Pending;

    [TestMethod]
    public void TheEvolutionsBannerComesUpWithTheUnlockAndLeavesAfterItsTime()
    {
        using var h = new Harness("evolve");
        int unlocked = -1, up = -1, gone = -1, step = 0;
        h.Game.Achievements.Unlocked += _ => unlocked = step;
        for (step = 1; step <= 1200 && gone < 0; step++)
        {
            if (step is 100 or 110) h.Game.Input.SetForced("confirm", step == 100);    // one press, which closes the first text
            h.Step();
            if (up < 0 && Shown(h) is not null) up = step;
            else if (up >= 0 && Shown(h) is null) gone = step;
        }
        Assert.AreEqual((EvolutionUnlocked, EvolutionUnlocked, EvolutionUnlocked + BannerUpdates - 1), (unlocked, up, gone));
    }

    /// <summary>The update of the <c>evolve</c> start on which the creature evolves, with confirm pressed at update 100.</summary>
    private const int EvolutionUnlocked = 361;
    /// <summary>The updates that count a banner's 3.4 seconds, the one of the unlock included when a scene unlocks.</summary>
    private const int BannerUpdates = 205;

    [TestMethod]
    public void TwoUnlocksOnTheSameUpdateShowOneAfterTheOther()
    {
        using var h = new Harness("town");
        h.Step(30);
        h.Game.Achievements.Unlock(TrailAchievements.FirstWin);
        h.Game.Achievements.Unlock(TrailAchievements.FirstCatch);
        Assert.AreEqual((TrailAchievements.FirstWin, 1), (Shown(h)?.Id, Waiting(h)));
        h.Step(BannerUpdates - 1);
        Assert.AreEqual((TrailAchievements.FirstWin, 1), (Shown(h)?.Id, Waiting(h)));
        h.Step();
        Assert.AreEqual((TrailAchievements.FirstCatch, 0), (Shown(h)?.Id, Waiting(h)));
        h.Step(BannerUpdates - 1);
        Assert.AreEqual(TrailAchievements.FirstCatch, Shown(h)?.Id);
        h.Step();
        Assert.IsNull(Shown(h));
    }

    [TestMethod]
    public void AnAchievementAlreadyInTheSaveRaisesNoBannerWhenTheGameStarts()
    {
        using var first = new Harness("town");
        first.Step(10);
        first.Game.Achievements.Unlock(TrailAchievements.Champion);
        first.Step(10);
        Assert.IsNotNull(Shown(first));

        var again = new TrailDuelGame("town");
        again.InitializeForTest(new HeadlessPlatform(), 3, first.Saves);
        Assert.IsTrue(again.Achievements.IsUnlocked(TrailAchievements.Champion), "read from the save");
        for (int i = 0; i < 30; i++)
        {
            again.StepForTest();
            Assert.IsNull(again.Banner.Current);
        }
        Assert.IsInstanceOfType<OverworldScene>(again.Scenes.Current);
    }
}

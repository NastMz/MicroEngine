using Examples;

namespace Samples.Tests;

/// <summary>
/// The duel example: a phase ended from the rules is read back in the same update, the charge lasts what its hand-kept
/// timer did, the heartbeat counts only at one heart, and the scene's tweens tell their time and hold.
/// </summary>
[TestClass]
public sealed class PhasesExampleTests
{
    private const float Step = 1f / 60f;

    [TestMethod]
    public void TheDuelsRulesRunWithoutASceneAndEndAPhaseInTheMiddleOfAnUpdate()
    {
        var duel = new Duel();
        int struck = 0, landed = 0, aimedAgain = 0;
        float aimedBefore = 0;
        for (int update = 1; update <= 400 && aimedAgain == 0; update++)
        {
            float aimed = duel.Aimed;
            var before = duel.Current;
            duel.Update(Step);
            if (struck == 0 && duel.Current == Duel.Phase.Charge)
            {
                struck = update;
                aimedBefore = aimed;
                // The strike ended the phase inside the state's update: what followed it there did not run.
                Assert.AreEqual(aimed, duel.Aimed, "the update that strikes is not an update of aiming");
                Assert.AreEqual(0f, duel.Lunge, "and the charge starts with the next one");
            }
            else if (struck == 0) Assert.IsTrue(duel.Aimed > aimed, "every other update of the phase is");
            if (landed == 0 && duel.Current == Duel.Phase.Rest) landed = update;
            if (landed != 0 && before == Duel.Phase.Rest && duel.Current != Duel.Phase.Rest) aimedAgain = update;
        }
        Assert.IsTrue(struck > 100, $"the warden walks up first: {struck}");
        Assert.AreEqual(1, duel.Strikes);
        Assert.AreEqual(struck + 55, landed, "0.9 s as a timer kept by hand counts it: 55 updates, where the rule says 54");
        Assert.AreEqual(landed + 60, aimedAgain, "one second by the rule: 60 updates");
        Assert.AreEqual(2, duel.Health, "the hero stood still");
        Assert.AreEqual(aimedBefore, duel.Aimed);
    }

    [TestMethod]
    public void TheHeartbeatCountsOnlyWhileTheHeroIsAtOneHeart()
    {
        var duel = new Duel();
        var beats = new List<int>();
        int atOneHeart = 0, healed = 0;
        for (int update = 1; update <= 700; update++)
        {
            int before = duel.Beats;
            if (atOneHeart != 0 && healed == 0 && beats.Count == 2 && update == beats[1] + 11) { duel.Heal(); healed = update; }    // healed before this update: ten were counted
            duel.Update(Step);
            if (duel.Beats != before) beats.Add(update);
            if (atOneHeart == 0 && duel.Health == 1) atOneHeart = update;
        }
        Assert.IsTrue(atOneHeart > 0 && healed > 0);
        Assert.AreEqual(atOneHeart + 1, beats[0], "at once: on the first update at one heart");
        Assert.AreEqual(atOneHeart + 31, beats[1], "then half a second of that time after every beat");
        // Healed with ten updates counted after the second beat, the timer keeps those ten; back at one heart it needs twenty more.
        Assert.IsTrue(beats.Count >= 3, "the hero is hit again");
        int back = 0;
        var again = new Duel();
        for (int update = 1; update <= 700; update++)
        {
            if (update == healed) again.Heal();
            again.Update(Step);
            if (update > healed && back == 0 && again.Health == 1) back = update;
        }
        Assert.IsTrue(back > healed);
        Assert.AreEqual(back + 20, beats[2], "ten updates counted before, twenty after");
        Assert.IsFalse(beats.Any(b => b > healed && b <= back), "no beat while the hero was well");
    }

    [TestMethod]
    public void TheSceneFadesInFromEnterAndItsBannerStopsWhileTheWardenCharges()
    {
        var (game, platform) = SettingsExampleTests.Start(new PhasesExample());
        var scene = (PhasesExample)game.Scenes.Current!;
        Assert.IsTrue(scene.Fade < 1, "the fade added in Enter advanced on the scene's first update");

        int frames = 2, clear = 0, started = 0, held = 0, ran = 0;
        float last = scene.BannerTime;
        // The scene sets the pause in its Update from the phase it sees there; the tweens advance at the start of the
        // next update.
        var seenByUpdate = scene.Duel.Current;
        for (; frames < 420; frames++)
        {
            var phase = scene.Duel.Current;
            SettingsExampleTests.Frame(game, platform);
            if (clear == 0 && scene.Fade == 0) clear = frames + 1;
            if (started == 0 && scene.BannerTime > 0) started = frames + 1;
            if (started != 0 && (scene.BannerUp || scene.BannerTime != last))
            {
                if (seenByUpdate == Duel.Phase.Charge) { Assert.AreEqual(last, scene.BannerTime, "held during the charge"); held++; }
                else { Assert.IsTrue(scene.BannerTime > last, "and counts the rest of the time"); ran++; }
            }
            last = scene.BannerTime;
            seenByUpdate = phase;
        }
        Assert.IsTrue(started is >= 30 and <= 33, $"the banner waits thirty updates: {started}");
        Assert.IsTrue(clear is >= 29 and <= 31, $"half a second of updates: {clear}");
        Assert.IsTrue(held >= 50, $"a whole charge held the banner: {held}");
        Assert.IsTrue(ran is >= 115 and <= 122, $"two seconds of its own time: {ran}");
        Assert.IsFalse(scene.BannerUp);
    }
}

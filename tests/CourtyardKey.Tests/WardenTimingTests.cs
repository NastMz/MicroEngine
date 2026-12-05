using CourtyardKey.Entities;
using CourtyardKey.Model;

namespace CourtyardKey.Tests;

/// <summary>
/// The updates the Moss Warden's phases start on: its entrance, the stalk and each telegraphed attack, a boomerang
/// daze cut short, the rage below half health with its volley, and its fall. The lengths are the game's seconds, so the
/// same fight is pinned at 30, 60 and 120 updates a second; at 60 the place it stands in on each change is pinned too.
/// </summary>
[TestClass]
public sealed class WardenTimingTests
{
    private const string At60 =
        "1:Intro@480,80 97:Stalk@480,80 182:TellCharge@480,114.00013 225:Charge@480,114.00013 239:Dazed@480,144 384:Stalk@480,144 "
        + "479:TellLeap@480,144 506:Leap@480,144 557:Stalk@480,144 600:Dazed@480,144 691:Stalk@480,144 786:TellCharge@480,144 "
        + "829:Charge@480,144 832:Dazed@480,144 960:TellVolley@480,144 1004:Stalk@480,144 1064:TellCharge@480,144 1094:Charge@480,144 "
        + "1097:Dazed@480,144 1218:Stalk@480,144 1278:TellVolley@480,144 1300:Dying@480,144";
    private const string At30 =
        "1:Intro 49:Stalk 92:TellCharge 113:Charge 121:Dazed 194:Stalk 243:TellLeap 257:Leap 283:Stalk 300:Dazed 346:Stalk 395:TellCharge "
        + "416:Charge 418:Dazed 480:TellVolley 503:Stalk 533:TellCharge 549:Charge 551:Dazed 614:Stalk 644:TellVolley 650:Dying";
    private const string At120 =
        "1:Intro 193:Stalk 362:TellCharge 447:Charge 475:Dazed 763:Stalk 950:TellLeap 1005:Leap 1105:Stalk 1200:Dazed 1380:Stalk 1567:TellCharge "
        + "1652:Charge 1659:Dazed 1900:TellVolley 1989:Stalk 2107:TellCharge 2168:Charge 2175:Dazed 2420:Stalk 2538:TellVolley 2600:Dying";

    [TestMethod]
    [DataRow(60, At60)]
    [DataRow(30, At30)]
    [DataRow(120, At120)]
    public void TheWardensPhasesStartOnTheSameUpdates(int rate, string expected)
    {
        using var h = new Harness("boss", rate);
        h.Step(1);
        var play = h.Play;
        var warden = play.Actors.OfType<Warden>().Single();
        var log = new List<string>();
        WardenState? state = null;
        int scale(int update60) => update60 * rate / 60;
        for (int update = 1; update <= scale(1320); update++)
        {
            // The hero stands where the fight starts and never falls: the fight alone is measured.
            play.Hero.Health.Heal(99);
            if (update == scale(600) || update == scale(1300)) warden.OnHit(new Hit(0, play.Hero.Position, HitKind.Boomerang));
            if (update > scale(820) && update <= scale(1310) && update % scale(10) == 0 && warden.Alive && warden.Vulnerable)
                warden.OnHit(new Hit(Combat.SwordDamage, play.Hero.Center, HitKind.Sword));
            if (warden.State != state)
                log.Add(rate == 60
                    ? FormattableString.Invariant($"{update}:{state = warden.State}@{warden.Position.X:R},{warden.Position.Y:R}")
                    : $"{update}:{state = warden.State}");
            h.Step();
        }
        Assert.AreEqual(expected, string.Join(" ", log));
    }
}

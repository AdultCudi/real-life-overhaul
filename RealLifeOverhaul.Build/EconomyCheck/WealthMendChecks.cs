using System;
using System.Collections.Generic;
using System.Linq;
using RealLifeOverhaul;
using RealLifeOverhaul.Flare;
using RealLifeOverhaul.Wealth;

// Wealth, the review's mends (run with --wealth): what money did with a person goes when the cast gives their place to somebody new, the price shown is the price taken, the fast
// lane is asked again for the fee as well, a night that comes out in the day pass is told to the player, and the giveaway's week and Guide figure hold.
internal static partial class Program
{
    private static void WealthMendChecks()
    {
        // A person let go: their gifts, their paid plans and the night they knew of go, and nobody else's.
        var w = new WealthWorld { Cash = 1000000, Today = 400 };
        var st = new WealthState { Seed = 31 };
        SocialPerson gone = WealthOrdinary(w, st, 40), kept = WealthOrdinary(w, st, 40);
        PersonWealth pg = st.PersonOf(gone.Index, true), pk = st.PersonOf(kept.Index, true);
        pg.Gifts = 3;
        pg.AffDone = 80;
        pg.PaidYes = 2;
        pg.ExpectsUntil = 440;
        pk.Gifts = 1;
        WealthDesk.Knows(st, w, gone.Index, 395);
        WealthDesk.Knows(st, w, kept.Index, 396);
        Check(WealthStore.Drop(st, gone.Index) && st.PersonOf(gone.Index, false) == null && st.KnowerOf(gone.Index) == null && st.PersonOf(kept.Index, false) == pk && pk.Gifts == 1
              && st.KnowerOf(kept.Index) != null && !WealthStore.Drop(st, gone.Index) && !WealthStore.Drop(st, 99),
            "wealth mend: when somebody is let go their gifts, plans and night go and nobody else's do, and letting go twice or a place nobody had changes nothing");
        WealthState back = WealthStore.Load(new Dictionary<string, string> { { WealthStore.Key, WealthStore.Write(st) } }, out _);
        Check(back != null && back.PersonOf(gone.Index, false) == null && back.KnowerOf(gone.Index) == null && back.PersonOf(kept.Index, false) != null && back.KnowerOf(kept.Index) != null,
            "wealth mend: what was let go stays gone through a save and a load");
        string lose = ModSource(@"Social\SocialDirector.Lose.cs"), links = ModSource(@"Wiring\Wiring.WealthLinks.cs"), director = ModSource(@"Wealth\WealthDirector.cs");
        Check(lose.Contains("SocialLinks.WealthForget?.Invoke(index);") && ModSource(@"Social\SocialLife.cs").Contains("public static Action<int> WealthForget;")
              && links.Contains("SocialLinks.WealthForget = Forgot;") && links.Contains("SocialLinks.WealthForget = null;") && director.Contains("public bool ForgetPerson(int person)")
              && director.Contains("WealthStore.Drop(line, person)"),
            "wealth mend: the cast's loss of a person (lose touch, a made room, the played heir leaving) tells Wealth, wired and put back like the others, the save's line too while the option is off");

        // The price on the button is the price taken, although the spare cash moved while the question was open.
        var hw = new WealthWorld { Cash = 1000000, Today = 400 };
        var hs = new WealthState { Seed = 52 };
        SocialPerson k = WealthOrdinary(hw, hs, 40);
        WealthDesk.Knows(hs, hw, k.Index, 390);
        int shown = WealthDesk.HushPrice(hw, 1);
        int day = HushDayFor(hs, hw, k, 1, WealthVerdict.Takes);
        hw.Cash = 3000000;   // the takings of an hour: today's ask is now larger than the one shown
        Check(day > 0 && WealthDesk.HushPrice(hw, 1) > shown, "wealth mend: a larger balance gives a larger ask than the one that was shown");
        HushResult r = WealthDesk.Hush(hs, hw, k, 1, shown);
        Check(r.Outcome == HushOutcome.Takes && r.Price == shown && hw.Paid == shown && hw.Ledger.Count == 1 && hw.Ledger[0] == WealthDesk.HushKey + ":" + shown && hs.KnowerOf(k.Index).LastPrice == shown,
            "wealth mend: the money taken for silence is the figure the button showed");
        var sw = new WealthWorld { Cash = 1000000, Today = 400, Floor = 999000 };
        var ss = new WealthState { Seed = 52 };
        SocialPerson broke = WealthOrdinary(sw, ss, 40);
        WealthDesk.Knows(ss, sw, broke.Index, 390);
        HushResult nothing = WealthDesk.Hush(ss, sw, broke, 1, 5000);
        Check(nothing.Outcome == HushOutcome.Short && sw.Paid == 0 && sw.Ledger.Count == 0, "wealth mend: a shown price the spare cash no longer covers takes nothing");
        string talk = ModSource(@"Wealth\WealthTalk.cs");
        Check(talk.Contains("entry.OnConfirm = () => Quiet(step, price);") && talk.Contains("WealthDesk.Hush(dir.State, WealthGame.World, _p, step, shown)"),
            "wealth mend: the button carries its price into the press");

        // The hospital's fast lane: the fee of the visit is held for when the player says yes, and the way in must be free.
        Check(WealthRules.FastCovers(1000, 0, 40, 60) && WealthRules.FastCovers(100, 0, 40, 60) && !WealthRules.FastCovers(99, 0, 40, 60) && !WealthRules.FastCovers(1000, 950, 40, 60)
              && WealthRules.FastCovers(1050, 950, 40, 60) && WealthRules.FastCovers(60, 0, -5, 60) && !WealthRules.FastCovers(59, 0, -5, 60),
            "wealth mend: the fast lane's price and the visit's fee are held together over the investors' floor");
        bool offered = WealthRules.FastOffered(5, 10, 40, 40, 60, 100, 0) == (WealthRules.FastCovers(100, 0, 40, 60) && !WealthRules.DeskStrict(5, 10))
                       && !WealthRules.FastOffered(5, 10, 40, 40, 60, 99, 0);
        Check(offered, "wealth mend: the offer is made on the same rule the yes is asked again by");
        string routines = ModSource(@"Home\HomeDirector.Routines.cs");
        Check(director.Contains("!WealthRules.FastCovers(WealthGame.Cash, WealthGame.ReservedNow, fee, price)") && links.Contains("director.FastPay(price, fee)")
              && ModSource(@"Home\DoctorFast.cs").Contains("public static Func<int, int, bool> Pay;")
              && routines.Contains("_later == null && DoctorFast.Pay(price, HomeBalance.ConsultationFee)") && routines.Contains("Later(DoctorVisit.Open, 3)"),
            "wealth mend: saying yes at the desk asks the wallet again for the price and the fee, and is refused while the home's one later step is taken");

        // A night that comes out in the day pass reaches the player, once, whatever the hour (the person's own text is held back at night).
        var dw = new WealthWorld { Cash = 1000000, Today = 2000, Clock = 0 };
        var ds = new WealthState { Seed = 89 };
        for (int i = 0; i < 20; i++)
        {
            SocialPerson p = dw.Add(40, i % 2 == 0 ? SocialTrait.Envious : SocialTrait.None);
            WealthDesk.Knows(ds, dw, p.Index, 2000);
        }
        for (int d = 2001; d <= 2100; d++)
        {
            dw.Today = d;
            WealthDesk.Days(ds, dw);
        }
        int told = ds.Knowers.Count(x => x.State == KnowerState.Talked);
        Check(told >= 1 && dw.Out.Count == told && dw.Out.Distinct().Count() == told && dw.Told.Count == told,
            "wealth mend: every night that comes out in the day pass is told to the player in a notice, once (" + told + " of 20)");
        var ow = new WealthWorld { Cash = 1000000, Today = 400 };
        var os = new WealthState { Seed = 63 };
        SocialPerson envy = WealthOrdinary(ow, os, 40, SocialTrait.Envious);
        WealthDesk.Knows(os, ow, envy.Index, 390);
        int exDay = HushDayFor(os, ow, envy, 0, WealthVerdict.Exposes);
        HushResult ex = exDay > 0 ? WealthDesk.Hush(os, ow, envy, 0) : default;
        Check(exDay > 0 && ex.Talked && ow.Out.Count == 1 && ow.Out[0] == envy.Index, "wealth mend: a night brought out by an insult is told in the same one notice");
        string desk = ModSource(@"Wealth\WealthDesk.Hush.cs");
        Check(!talk.Contains("reallife_wealth_hush_out") && ModSource(@"Wealth\WealthGame.cs").Contains("\"reallife_wealth_hush_out\"") && desk.Contains("w.NightOut(p);"),
            "wealth mend: the notice of a night that came out is made in one place, not in each dialog");

        // The giveaway: the week's rule survives the pruning of old posts, and the Guide's figure is the rule's.
        FlareFile f = FlareRules.Open(7, 1, 10, 50);
        f.Posts.Add(GivePost(1, 10, 9, 0 + FlareGiveRules.GiveArg + 1));
        for (int i = 0; i < 60; i++)
        {
            f.Posts.Add(GivePost(10 + i, 10 + i / 10, 12, 0));
        }
        FlareRules.Prune(f);
        Check(f.Post(1) != null && FlareGiveRules.DaysLeft(f.Posts, 15) == 2 && f.OwnPosts <= FlareRules.OwnMost + 1,
            "giveaway mend: a giveaway of the last week is kept when an active player's old posts are folded away, so the next cannot go up early (" + f.OwnPosts + " own posts)");
        FlareFile later = FlareRules.Open(7, 1, 10, 50);
        later.Posts.Add(GivePost(1, 10, 9, FlareGiveRules.GiveArg + 1));
        for (int i = 0; i < 60; i++)
        {
            later.Posts.Add(GivePost(10 + i, 30 + i / 10, 12, 0));
        }
        FlareRules.Prune(later);
        Check(later.Post(1) == null && later.OwnPosts == FlareRules.OwnMost, "giveaway mend: a giveaway older than its week is folded away like any old post, the forty newest stay");
        Check(FlareGiveRules.BotsOneIn == 6 && FlareGiveRules.BotsChance * FlareGiveRules.BotsOneIn > 900 && FlareGiveRules.BotsChance * FlareGiveRules.BotsOneIn < 1100
              && ModSource(@"Social\Flare\FlareGiveGuide.cs").Contains("\"1 in \" + FlareGiveRules.BotsOneIn"),
            "giveaway mend: the Guide's bots figure is the rule's one in six, not the integer quotient of the constant");
        string give = ModSource(@"Social\Flare\FlareDirector.Giveaway.cs");
        Check(give.Contains("\"reallife_wealth_give_poor\", \"pool\", FlareText.Money(FlareGiveRules.Pool(1, level)),") && give.Contains("\"spare\", FlareText.Money(FlareGiveRules.Pool(1, level) * FlareGiveRules.SpareTimes)")
              && LocaleFile("en")["reallife_wealth_give_poor"].Contains("{pool}") && LocaleFile("en")["reallife_wealth_give_poor"].Contains("{spare}"),
            "giveaway mend: the refusal for a player who cannot afford the smallest giveaway names its cost and the spare cash it needs, two true figures");
    }
}

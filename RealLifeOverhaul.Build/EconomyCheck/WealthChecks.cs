using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Wealth;

// Wealth (Scripts/Wealth, run with --wealth): who somebody is where money is concerned and the one answer to money offered, the gifts and everything a gift does (the closeness bars, the
// answer by who they are, the window that caps the warmth, a quarrel mended, a person who leans for more and the first no free), the hospital desk's fast lane, the save, the sources and the
// texts. Every step is the very code the game runs (WealthDesk) against a world of the checks' own that keeps a ledger of every money move.
internal static partial class Program
{
    /// <summary>The checks' own world: what the game would answer, set by each check, and a ledger of every money move.</summary>
    private sealed class WealthWorld : IWealthWorld
    {
        public bool IsOn = true, TextsGo = true, PlanOn;
        public int Today = 100, Clock = 12, PriceLevel = PriceRules.Start, FamilyChanged, Contacts;
        public long Cash = 100000, Floor;
        public readonly List<SocialPerson> Cast = new List<SocialPerson>();
        public readonly List<string> Ledger = new List<string>(), Texts = new List<string>(), Logs = new List<string>();
        public int OfferPerson = -1, OfferKind, OfferAmount, OfferMinutes;
        public long Paid;
        public float AffectionGiven, TrustGiven;
        public bool NightsAreOn = true;
        public int Recog = 60, Dents, GossipLost;
        public readonly List<string> Told = new List<string>();
        public readonly List<int> Out = new List<int>();
        public long[] RivalWorths = { -1, -1, -1 };
        public long RivalFloor;

        public bool On => IsOn;
        public int Day => Today;
        public int Hour => Clock;
        public int Level => PriceLevel;
        public long Money => Cash;
        public long Spare => Math.Max(0, Cash - Floor);
        public long Reserved => Floor;
        public int People => Cast.Count;
        public SocialPerson Person(int index) => index >= 0 && index < Cast.Count ? Cast[index] : null;
        public int Age(SocialPerson person) => person.Age;
        public SocialTrait Passion(SocialPerson person) => person.Traits & SocialTrait.PassionMask;

        public bool Pay(long amount, string key)
        {
            if (amount > Spare)
            {
                return false;
            }
            Cash -= amount;
            Paid += amount;
            Ledger.Add(key + ":" + amount);
            return true;
        }

        public void Change(SocialPerson person, float familiarity, float affection, float trust)
        {
            FamilyChanged += familiarity != 0f ? 1 : 0;
            AffectionGiven += affection;
            TrustGiven += trust;
            SocialRules.Change(person, familiarity, affection, trust);
            person.Stage = SocialRules.Earned(person, Today);   // (the social life's Restage)
        }

        public void Remember(SocialPerson person, MemoryCode code) => person.Remember(code, Today);

        public void Forgive(SocialPerson person, int day, int days)
        {
            for (int i = person.Memories.Count - 1; i >= 0; i--)
            {
                MemoryCode c = person.Memories[i].Code;
                if ((c == MemoryCode.StoodUp || c == MemoryCode.Rude || c == MemoryCode.NotRepaid) && day - person.Memories[i].Day <= days)
                {
                    person.Memories.RemoveAt(i);
                }
            }
        }

        public void Contacted(SocialPerson person) => Contacts++;

        public void Clue(SocialPerson person, int points, string what) { }

        public bool OfferFree => OfferPerson < 0 && !PlanOn;

        public void SetOffer(SocialPerson person, int kind, int amount, int minutes)
        {
            OfferPerson = person.Index;
            OfferKind = kind;
            OfferAmount = amount;
            OfferMinutes = minutes;
        }

        public void ClearOffer() => OfferPerson = -1;

        public bool Text(SocialPerson person, string key, params string[] pairs)
        {
            if (!TextsGo)
            {
                return false;
            }
            Texts.Add(person.Index + ":" + key);
            return true;
        }

        public bool OfferIs(int person) => OfferPerson == person;

        public void Log(string line) => Logs.Add(line);

        public bool KnowersOn => NightsAreOn;
        public int Recognition => Recog;
        public void Dent(int points) => Dents += points;
        public void Gossip(int lost, int gained) => GossipLost += lost;
        public void Gossiped(int person, int nightDay) => Told.Add(person + ":" + nightDay);
        public void NightOut(SocialPerson person) => Out.Add(person.Index);
        public long RivalWorth(int tycoon) => tycoon >= 0 && tycoon < RivalWorths.Length ? RivalWorths[tycoon] : -1L;

        public long RivalPay(int tycoon, long amount)
        {
            long can = Math.Max(0L, RivalWorths[tycoon] - RivalFloor);
            long left = Math.Min(amount, can);
            RivalWorths[tycoon] -= left;
            return left;
        }

        public string RivalName(int tycoon) => "Tycoon " + tycoon;

        public SocialPerson Add(int closeness, SocialTrait traits = SocialTrait.None, int age = 30, SocialOrigin origin = SocialOrigin.Neighbour, SocialStage stage = SocialStage.Acquaintance)
        {
            var p = new SocialPerson
            {
                Index = Cast.Count, Name = "Person " + Cast.Count, Seed = 7000 + Cast.Count * 13, Traits = traits, Age = age, AgeDay = 1, Met = true, Origin = origin, Stage = stage,
                Familiarity = closeness, Affection = closeness, Trust = closeness
            };
            Cast.Add(p);
            return p;
        }
    }

    private static void Wealth()
    {
        WealthDeterminismChecks();
        WealthTableChecks();
        WealthGiftChecks();
        WealthQuarrelChecks();
        WealthLeanChecks();
        WealthHospitalChecks();
        WealthStoreChecks();
        WealthPaidChecks();
        WealthHushChecks();
        WealthRivalChecks();
        WealthMendChecks();
        WealthSourceChecks();
        WealthTextChecks();
    }

    // ---- 1: the same answer every time, from the seed alone

    private static void WealthDeterminismChecks()
    {
        bool same = true, inRange = true;
        for (int i = 0; i < 2000; i++)
        {
            int a = WealthRules.Roll(5 + i, 3, i * 7, i), b = WealthRules.Roll(5 + i, 3, i * 7, i);
            same &= a == b;
            inRange &= a >= 0 && a < 1000;
        }
        Check(same && inRange, "wealth rules: a roll is 0 to 999 and the same for the same save, purpose and subjects");
        int proud = 0, greedy = 0;
        for (int seed = 1; seed <= 10000; seed++)
        {
            WealthTemper t = WealthRules.TemperOf(99, seed, SocialTrait.None, SocialTrait.None, false, false);
            proud += t.Proud ? 1 : 0;
            greedy += t.Greedy ? 1 : 0;
        }
        Check(proud > 1800 && proud < 2200, "wealth rules: about one person in five is proud (" + proud + " of 10,000)");
        Check(greedy > 2300 && greedy < 2700, "wealth rules: about one in four who is neither generous nor a kind soul is greedy (" + greedy + " of 10,000)");
        bool generous = true, kind = true, gold = true, romantic = true;
        for (int seed = 1; seed <= 2000; seed++)
        {
            WealthTemper k = WealthRules.TemperOf(99, seed, SocialTrait.None, SocialTrait.KindSoul, false, false);
            generous &= !WealthRules.TemperOf(99, seed, SocialTrait.Generous, SocialTrait.None, false, false).Greedy;
            kind &= !k.Greedy && k.Sentimental;
            gold &= WealthRules.TemperOf(99, seed, SocialTrait.Generous, SocialTrait.GoldDigger, false, false).Greedy;
            romantic &= WealthRules.TemperOf(99, seed, SocialTrait.None, SocialTrait.Romantic, false, false).Sentimental;
        }
        Check(generous && kind && gold && romantic, "wealth rules: a generous person and a kind soul are never greedy, a gold digger always is, a kind soul and a romantic are sentimental");
        WealthTemper first = WealthRules.TemperOf(41, 8123, SocialTrait.Careful, SocialTrait.None, false, false), second = WealthRules.TemperOf(41, 8123, SocialTrait.Careful, SocialTrait.None, false, false);
        Check(first.Proud == second.Proud && first.Greedy == second.Greedy && first.Sentimental == second.Sentimental, "wealth rules: a person's temper is the same however often it is read");
        // A person whose passion has not been rolled yet answers as they do after it is: the caller passes the passion as it acts.
        bool rolledSame = true;
        for (int seed = 1; seed <= 400; seed++)
        {
            var fresh = new SocialPerson { Index = 1, Seed = seed * 31, Traits = SocialTrait.Late, Met = true, Origin = SocialOrigin.Gym };
            SocialTrait before = SocialPassionRules.Of(fresh);   // rolls it
            var other = new SocialPerson { Index = 1, Seed = seed * 31, Traits = SocialTrait.Late, Met = true, Origin = SocialOrigin.Gym };
            SocialTrait after = other.Passion;
            WealthTemper a = WealthRules.TemperOf(5, fresh.Seed, fresh.Traits, before, false, false), b = WealthRules.TemperOf(5, other.Seed, other.Traits, after, false, false);
            rolledSame &= before == after && a.Greedy == b.Greedy && a.Proud == b.Proud;
        }
        Check(rolledSame, "wealth rules: a person whose passion is read first and one whose passion was rolled already have the same temper");
    }

    // ---- 2: the one table

    private static void WealthTableChecks()
    {
        var kinds = new[] { WealthKind.MoodRefusal, WealthKind.BusyRefusal, WealthKind.Hush, WealthKind.PaidGuest };
        var tempers = new List<WealthTemper>();
        foreach (bool pr in new[] { false, true })
        {
            foreach (bool gr in new[] { false, true })
            {
                tempers.Add(new WealthTemper { Proud = pr, Greedy = gr });
            }
        }
        bool bounded = true, steps = true, proudLess = true, goldMore = true;
        foreach (WealthKind kind in kinds)
        {
            foreach (SocialTrait passion in new[] { SocialTrait.None, SocialTrait.GoldDigger, SocialTrait.KindSoul, SocialTrait.Romantic })
            {
                foreach (SocialTrait traits in new[] { SocialTrait.None, SocialTrait.Flaky, SocialTrait.Careful, SocialTrait.Envious })
                {
                    foreach (int closeness in new[] { 0, 40, 60, 100 })
                    {
                        foreach (WealthTemper t in tempers)
                        {
                            int last = -1;
                            for (int step = 0; step < 3; step++)
                            {
                                int takes = WealthRules.Takes(kind, step, t, traits, passion, closeness);
                                bounded &= takes >= 0 && takes <= WealthCatalogue.Ceiling;
                                steps &= takes >= last;
                                last = takes;
                                proudLess &= !t.Proud || takes <= WealthRules.Takes(kind, step, new WealthTemper { Greedy = t.Greedy }, traits, passion, closeness);
                                goldMore &= WealthRules.Takes(kind, step, t, traits, SocialTrait.GoldDigger, closeness) >= WealthRules.Takes(kind, step, t, traits, SocialTrait.None, closeness);
                            }
                        }
                    }
                }
            }
        }
        Check(bounded, "wealth table: the odds of a yes are always 0 to 950 in a thousand, so five in a hundred always say no");
        Check(steps, "wealth table: a bigger offer never lowers the odds, and Double beats Half for the same person");
        Check(proudLess && goldMore, "wealth table: a proud person takes it less than one who is not, and a gold digger more");
        var ordinary = new WealthTemper();
        var proudT = new WealthTemper { Proud = true };
        Check(WealthRules.Takes(WealthKind.MoodRefusal, 0, ordinary, SocialTrait.None, SocialTrait.None, 30) == 450 && WealthRules.Takes(WealthKind.MoodRefusal, 2, ordinary, SocialTrait.None, SocialTrait.None, 30) == 750
              && WealthRules.Takes(WealthKind.BusyRefusal, 0, ordinary, SocialTrait.None, SocialTrait.None, 30) == 300 && WealthRules.Takes(WealthKind.BusyRefusal, 2, ordinary, SocialTrait.None, SocialTrait.None, 30) == 600
              && WealthRules.Takes(WealthKind.MoodRefusal, 1, proudT, SocialTrait.None, SocialTrait.None, 30) == 300 && WealthRules.Takes(WealthKind.BusyRefusal, 0, proudT, SocialTrait.None, SocialTrait.None, 30) == 0,
            "wealth table: an ordinary person takes pay for a rough day 45, 60 and 75 in a hundred and for a busy day 30, 45 and 60, a proud one 15 to 45 and 0 to 30");
        Check(WealthRules.Takes(WealthKind.Hush, 0, ordinary, SocialTrait.None, SocialTrait.None, 20) == 200 && WealthRules.Takes(WealthKind.Hush, 1, ordinary, SocialTrait.None, SocialTrait.None, 20) == 600
              && WealthRules.Takes(WealthKind.Hush, 2, ordinary, SocialTrait.None, SocialTrait.None, 20) == 900, "wealth table: silence is taken 20, 60 and 90 in a hundred for half, what they ask and double");
        // The verdict bands: under the odds they take it, then the offence band, then they decline.
        int takesP = WealthRules.Takes(WealthKind.MoodRefusal, 0, proudT, SocialTrait.None, SocialTrait.None, 30);
        Check(WealthRules.Answer(WealthKind.MoodRefusal, 0, proudT, SocialTrait.None, SocialTrait.None, 30, takesP - 1) == WealthVerdict.Takes
              && WealthRules.Answer(WealthKind.MoodRefusal, 0, proudT, SocialTrait.None, SocialTrait.None, 30, takesP) == WealthVerdict.Offended
              && WealthRules.Answer(WealthKind.MoodRefusal, 0, proudT, SocialTrait.None, SocialTrait.None, 30, takesP + 299) == WealthVerdict.Offended
              && WealthRules.Answer(WealthKind.MoodRefusal, 0, proudT, SocialTrait.None, SocialTrait.None, 30, takesP + 300) == WealthVerdict.Declines,
            "wealth table: a proud person's band of offence is three in ten, and past it they decline");
        Check(WealthRules.OffendBand(WealthKind.PaidGuest, proudT) == 0 && WealthRules.OffendBand(WealthKind.Hush, ordinary) == 100 && WealthRules.OffendBand(WealthKind.Hush, new WealthTemper { Sentimental = true }) == 300,
            "wealth table: a fee to come to a party insults nobody, silence offered insults one in ten and a sentimental person three in ten");
        bool exposes = true;
        for (int roll = 0; roll < 1000; roll++)
        {
            WealthVerdict v = WealthRules.Answer(WealthKind.Hush, 0, new WealthTemper { Greedy = true }, SocialTrait.None, SocialTrait.None, 20, roll);
            WealthVerdict w = WealthRules.Answer(WealthKind.MoodRefusal, 0, new WealthTemper { Greedy = true }, SocialTrait.None, SocialTrait.None, 20, roll);
            exposes &= v != WealthVerdict.Offended && w != WealthVerdict.Exposes;
        }
        Check(exposes && WealthRules.Answer(WealthKind.Hush, 0, ordinary, SocialTrait.Envious, SocialTrait.None, 20, 250) == WealthVerdict.Exposes
              && WealthRules.Answer(WealthKind.Hush, 0, ordinary, SocialTrait.None, SocialTrait.None, 20, 250) == WealthVerdict.Offended,
            "wealth table: only silence offered to an envious or greedy person who is insulted is told, and no other money ever is");
        // Who the doors are shown to.
        bool never = true, adult = true;
        for (int age = 0; age <= 90; age++)
        {
            never &= !WealthRules.Offerable(true, false, age) && !WealthRules.Offerable(false, true, age) && !WealthRules.Offerable(true, true, age);
            adult &= WealthRules.Offerable(false, false, age) == (age >= 21) && WealthRules.MayBePaid(age) == (age >= 21);
        }
        Check(never && adult, "wealth table: the paid doors are never shown for family, for somebody the player is dating or whose partner they are, or for anybody under 21");
    }

    // ---- 3: gifts

    private static void WealthGiftChecks()
    {
        // The bars: nobody is bought out of a stranger.
        bool bars = true, refusalsFree = true;
        for (int tier = 1; tier < WealthCatalogue.Tiers; tier++)
        {
            var w = new WealthWorld { Cash = 1000000000 };
            var st = new WealthState { Seed = 12 };
            SocialPerson under = w.Add(WealthCatalogue.GiftBar[tier] - 1), at = w.Add(WealthCatalogue.GiftBar[tier]);
            bars &= !WealthRules.GiftShown(tier, under.Closeness, 30, 10000000, 1000) && WealthRules.GiftShown(tier, at.Closeness, 30, 10000000, 1000);
            GiftResult r = WealthDesk.Gift(st, w, under, tier);
            refusalsFree &= r.Outcome == GiftOutcome.Declined && w.Paid == 0 && w.Ledger.Count == 0 && r.Price == WealthRules.GiftCost(tier, 1000);
        }
        Check(bars && refusalsFree, "wealth gifts: no gift above a person's closeness bar is offered or taken, and a refusal moves no money");
        var ww = new WealthWorld();
        SocialPerson none = ww.Add(5);
        Check(WealthDesk.GiftsShown(ww, none) == 0 && WealthDesk.GiftTier(ww, none, 0) == -1, "wealth gifts: a stranger is offered no gift at all");
        SocialPerson mid = ww.Add(60);
        ww.Cash = 100000;
        Check(WealthDesk.GiftsShown(ww, mid) == 4 && WealthDesk.GiftTier(ww, mid, 3) == 3 && WealthDesk.GiftTier(ww, mid, 4) == -1, "wealth gifts: somebody who is 60 close is offered the first four, flowers to a lavish gift");
        ww.Cash = 4000;
        Check(WealthDesk.GiftsShown(ww, mid) == 3, "wealth gifts: a lavish gift shows only with three times its price to spare (4,000 holds a fine gift, not a lavish one)");
        ww.Cash = 70;
        Check(WealthDesk.GiftsShown(ww, mid) == 2, "wealth gifts: the two small gifts show whenever they can be paid for");
        ww.Cash = 4600;
        ww.Floor = 1000;
        Check(WealthDesk.GiftsShown(ww, mid) == 3, "wealth gifts: the investors' floor is not spare cash");
        SocialPerson young = ww.Add(90, SocialTrait.None, 19);
        ww.Floor = 0;
        ww.Cash = 10000000;
        Check(WealthDesk.GiftsShown(ww, young) == 2 && WealthDesk.Gift(new WealthState { Seed = 3 }, ww, young, 3).Outcome == GiftOutcome.Declined,
            "wealth gifts: nobody under 21 is offered or given a fine gift or more");

        // The price shown is the price taken, at any price level; a taken gift moves the ledger once.
        bool price = true;
        foreach (int level in new[] { 800, 1000, 1500, 3000 })
        {
            for (int tier = 0; tier < WealthCatalogue.Tiers; tier++)
            {
                var w = new WealthWorld { PriceLevel = level, Cash = 100000000 };
                var st = new WealthState { Seed = 4 };
                SocialPerson p = w.Add(90, SocialTrait.None, 30);
                GiftResult r = WealthDesk.Gift(st, w, p, tier);
                price &= r.Moved && w.Paid == WealthRules.GiftCost(tier, level) && w.Ledger.Count == 1 && w.Ledger[0] == WealthDesk.GiftKey + ":" + r.Price;
            }
        }
        Check(price, "wealth gifts: the price shown (at the day's prices) is the price taken, once, under the gift's own transaction key");
        Check(WealthRules.GiftCost(0, 1000) == 25 && WealthRules.GiftCost(1, 1000) == 60 && WealthRules.GiftCost(2, 1000) == 250 && WealthRules.GiftCost(3, 1000) == 1500 && WealthRules.GiftCost(4, 1000) == 12000,
            "wealth gifts: the five gifts cost 25, 60, 250, 1,500 and 12,000 at the start's prices");

        // The cash that cannot cover it: nothing taken, nothing earned.
        var poor = new WealthWorld { Cash = 20 };
        SocialPerson friend = poor.Add(80);
        GiftResult broke = WealthDesk.Gift(new WealthState { Seed = 1 }, poor, friend, 1);
        Check(broke.Outcome == GiftOutcome.Short && poor.Paid == 0 && poor.AffectionGiven == 0f, "wealth gifts: a gift the wallet cannot cover takes nothing and earns nothing");
        var off = new WealthWorld { IsOn = false };
        GiftResult nothing = WealthDesk.Gift(new WealthState { Seed = 1 }, off, off.Add(80), 0);
        Check(nothing.Outcome == GiftOutcome.Off && off.Paid == 0 && off.Contacts == 0 && WealthDesk.GiftsShown(off, off.Cast[0]) == 0, "wealth gifts: with the option off nothing is asked, taken or earned");

        // The window: all the gifts of thirty days give at most ten points of affection and three of trust.
        bool window = true, famNever = true, newWindow = true;
        foreach (SocialTrait passion in new[] { SocialTrait.None, SocialTrait.GoldDigger, SocialTrait.Romantic, SocialTrait.KindSoul })
        {
            var w = new WealthWorld { Cash = 1000000000 };
            var st = new WealthState { Seed = 21 };
            SocialPerson p = w.Add(90, passion, 40);
            p.Affection = p.Trust = 40f;
            float a0 = p.Affection, t0 = p.Trust;
            for (int i = 0; i < 40; i++)
            {
                w.Today = 100 + i % 25;
                WealthDesk.Gift(st, w, p, i % 4);
            }
            window &= p.Affection - a0 <= 10.01f && p.Trust - t0 <= 3.01f;
            famNever &= w.FamilyChanged == 0;
            w.Today = 100 + 31;
            float a1 = p.Affection;
            WealthDesk.Gift(st, w, p, 2);
            newWindow &= p.Affection > a1 || a1 >= 99.9f;
        }
        Check(window, "wealth gifts: forty gifts in a window give a person at most ten points of affection and three of trust, whoever they are");
        Check(famNever && newWindow, "wealth gifts: a gift adds no familiarity, and the next window starts after thirty days");
        {
            var w = new WealthWorld { Cash = 1000000000 };
            var st = new WealthState { Seed = 21 };
            SocialPerson p = w.Add(90);
            p.Affection = p.Trust = 45f;
            for (int i = 0; i < 12; i++)
            {
                WealthDesk.Gift(st, w, p, 3);
            }
            GiftResult last = WealthDesk.Gift(st, w, p, 3);
            Check(last.Moved && last.Full && last.Capped && w.Paid >= WealthRules.GiftCost(3, 1000) * 13, "wealth gifts: with the window full the money is taken gladly, the line says so, and nothing more moves");
        }

        // Who they are: a gold digger finds the small gifts small, the grand ones grand; a romantic is moved; a kind soul is embarrassed.
        WealthRules.GiftValue(1, SocialTrait.None, false, out int plainA, out int plainT);
        WealthRules.GiftValue(1, SocialTrait.GoldDigger, false, out int goldA, out int goldT);
        WealthRules.GiftValue(3, SocialTrait.None, false, out int plainBigA, out int plainBigT);
        WealthRules.GiftValue(3, SocialTrait.GoldDigger, false, out int goldBigA, out int goldBigT);
        WealthRules.GiftValue(2, SocialTrait.Romantic, false, out int romA, out _);
        WealthRules.GiftValue(2, SocialTrait.None, false, out int plainMidA, out _);
        WealthRules.GiftValue(4, SocialTrait.KindSoul, false, out int kindA, out int kindT);
        WealthRules.GiftValue(4, SocialTrait.None, false, out int plainTopA, out int plainTopT);
        WealthRules.GiftValue(4, SocialTrait.GoldDigger, false, out _, out int goldTopT);
        Check(goldA == plainA - 10 && plainA == 40 && plainT == 10 && goldT == plainT && goldBigA == plainBigA * 3 / 2 && romA == plainMidA * 3 / 2 && kindA == plainTopA / 2 && plainTopT == -10 && goldTopT == 0
              && kindT < 0, "wealth gifts: a gold digger finds a present small (a point less) and a lavish gift grand (half as much again), a romantic is moved, a kind soul is embarrassed, the ridiculous gift costs trust");
        Check(goldBigT == 0 && plainBigT == 0, "wealth gifts: the lavish gift earns no trust either way");

        // The answer: offence and refusals by who they are.
        Check(WealthRules.GiftAnswer(3, 60, 30, true, SocialTrait.None, false) == GiftVerdict.Offended && WealthRules.GiftAnswer(3, 70, 30, true, SocialTrait.None, false) == GiftVerdict.Takes
              && WealthRules.GiftAnswer(2, 60, 30, true, SocialTrait.None, false) == GiftVerdict.Takes && WealthRules.GiftAnswer(3, 60, 30, false, SocialTrait.None, false) == GiftVerdict.Takes,
            "wealth gifts: a proud person is insulted by a lavish gift from somebody they are not close to (70), and by nothing smaller");
        Check(WealthRules.GiftAnswer(4, 70, 30, false, SocialTrait.None, false) == GiftVerdict.Offended && WealthRules.GiftAnswer(4, 80, 30, false, SocialTrait.None, false) == GiftVerdict.Takes
              && WealthRules.GiftAnswer(4, 70, 30, false, SocialTrait.GoldDigger, false) == GiftVerdict.Takes && WealthRules.GiftAnswer(4, 90, 30, false, SocialTrait.KindSoul, false) == GiftVerdict.TooMuch,
            "wealth gifts: a ridiculous gift insults anybody who is not a gold digger and is under 80 close, and a kind soul will not have it at all");
        {
            var w = new WealthWorld { Cash = 1000000 };
            var st = new WealthState { Seed = 50 };
            SocialPerson p = w.Add(66);
            float before = p.Affection;
            GiftResult r = WealthDesk.Gift(st, w, p, 4);
            Check(r.Outcome == GiftOutcome.Offended && w.Paid == 0 && p.Affection == before - 3f && p.Remembers(MemoryCode.Rude),
                "wealth gifts: an insulted person takes nothing, loses three points of affection and remembers a rude word");
        }
        // Gifts alone never promote a person whose shared things are under the bar: money is not time together.
        {
            var w = new WealthWorld { Cash = 1000000000 };
            var st = new WealthState { Seed = 8 };
            SocialPerson p = w.Add(60, SocialTrait.None, 30);
            p.Familiarity = 80f;
            p.Affection = 30f;
            p.Trust = 30f;
            p.Shared = 0;
            for (int i = 0; i < 60; i++)
            {
                w.Today = 100 + i;
                WealthDesk.Gift(st, w, p, 2);
            }
            Check(p.Stage == SocialStage.Acquaintance && w.FamilyChanged == 0, "wealth gifts: a person who has done nothing with the player is never promoted to a friend by gifts alone");
        }
        Check(WealthKeys.Thanks.Length == WealthCatalogue.Tiers && WealthKeys.Thanks.All(t => t.Length == 3), "wealth gifts: every gift has three thank-yous of its own");
    }

    // ---- a quarrel mended

    private static void WealthQuarrelChecks()
    {
        var w = new WealthWorld { Cash = 1000000 };
        var st = new WealthState { Seed = 3 };
        SocialPerson calm = null;
        for (int i = 0; i < 60 && calm == null; i++)
        {
            SocialPerson p = w.Add(80);
            if (!WealthDesk.TemperOf(st, w, p).Proud)
            {
                calm = p;
            }
        }
        calm.Remember(MemoryCode.StoodUp, 95);
        calm.Remember(MemoryCode.BreakUp, 95);
        GiftResult flowers = WealthDesk.Gift(st, w, calm, 0);
        Check(flowers.Moved && !flowers.Mended && calm.Remembers(MemoryCode.StoodUp), "wealth quarrel: flowers do not mend a quarrel");
        GiftResult present = WealthDesk.Gift(st, w, calm, 1);
        WealthRules.GiftValue(1, SocialTrait.None, true, out int half, out _);
        WealthRules.GiftValue(1, SocialTrait.None, false, out int whole, out _);
        Check(present.Moved && present.Mended && !calm.Remembers(MemoryCode.StoodUp) && calm.Remembers(MemoryCode.BreakUp) && half == whole / 2,
            "wealth quarrel: a present mends a recent quarrel at half the warmth, and a break-up stays");
        SocialPerson old = w.Add(80);
        old.Remember(MemoryCode.Rude, 100 - 15);
        Check(!WealthRules.Quarrelled(old, 100) && WealthRules.Quarrelled(old, 98), "wealth quarrel: a quarrel older than fourteen days is not one to mend");
        SocialPerson proudOne = null;
        for (int i = 0; i < 200 && proudOne == null; i++)
        {
            SocialPerson p = w.Add(80);
            if (WealthDesk.TemperOf(st, w, p).Proud)
            {
                proudOne = p;
            }
        }
        proudOne.Remember(MemoryCode.NotRepaid, 99);
        long paid = w.Paid;
        GiftResult cross = WealthDesk.Gift(st, w, proudOne, 2);
        Check(cross.Outcome == GiftOutcome.Cross && w.Paid == paid && proudOne.Remembers(MemoryCode.NotRepaid), "wealth quarrel: a proud person will not be bought out of a quarrel, and nothing is taken");
    }

    // ---- a person who leans for more

    private static void WealthLeanChecks()
    {
        var w = new WealthWorld { Cash = 100000000 };
        var st = new WealthState { Seed = 17 };
        SocialPerson gold = w.Add(90, SocialTrait.GoldDigger | SocialTrait.Generous);
        SocialPerson kindly = w.Add(90, SocialTrait.KindSoul);
        w.Today = 200;
        GiftResult small = WealthDesk.Gift(st, w, gold, 2);
        Check(!small.Leans && st.PersonOf(gold.Index, false).HintDue == 0, "wealth leaning: a fine gift does not make anybody lean");
        GiftResult lavish = WealthDesk.Gift(st, w, gold, 3);
        PersonWealth g = st.PersonOf(gold.Index, false);
        Check(lavish.Leans && g.HintDue >= 200 + 20 && g.HintDue <= 200 + 40 && g.HintTier == 3, "wealth leaning: a greedy person who is given a lavish gift texts a hint in 20 to 40 days");
        WealthDesk.Gift(st, w, kindly, 3);
        Check(st.PersonOf(kindly.Index, false).HintDue == 0, "wealth leaning: a kind soul never leans");
        bool days = true;
        for (int seed = 0; seed < 300; seed++)
        {
            int d = WealthRules.HintAfter(seed, 3, 1);
            days &= d >= 20 && d <= 40;
        }
        Check(days, "wealth leaning: the days before a hint are always 20 to 40");
        // The hour's look.
        int due = g.HintDue;
        w.Today = due - 1;
        Check(!WealthDesk.Hints(st, w) && w.OfferPerson < 0, "wealth leaning: nobody leans before their day");
        w.Today = due;
        w.PlanOn = true;
        Check(!WealthDesk.Hints(st, w) && w.Texts.Count == 0, "wealth leaning: no hint while the player has a plan, which would take the one place for an ask");
        w.PlanOn = false;
        w.TextsGo = false;
        Check(!WealthDesk.Hints(st, w) && w.OfferPerson < 0 && g.HintDue > 0 && g.Hints == 0, "wealth leaning: a text that cannot go takes the ask back and tries again at the next hour");
        w.TextsGo = true;
        Check(WealthDesk.Hints(st, w) && w.OfferPerson == gold.Index && w.OfferKind == WealthDesk.AskKind && w.OfferAmount == 1500 && w.OfferMinutes == 48 * 60 && w.Texts.Count == 1 && g.Hints == 1 && g.HintDue == 0
              && st.LastAsk == due, "wealth leaning: the hint goes out once, with its ask waiting 48 hours at the lavish gift's price");
        Check(!WealthDesk.Hints(st, w) && w.Texts.Count == 1, "wealth leaning: an ask that waits is never asked over");
        // The first no is free, every later one costs a tenth of a point.
        float aff = gold.Affection;
        bool free = WealthDesk.Refuse(st, w, gold);
        float afterFirst = gold.Affection;
        bool costly = WealthDesk.Refuse(st, w, gold);
        Check(free && afterFirst == aff && !costly && Math.Abs(gold.Affection - (aff - 0.1f)) < 0.001f && w.OfferPerson < 0,
            "wealth leaning: the first no is free and each later no costs a tenth of a point, and the ask leaves its place");
        // A fortnight between two asks, then Buy it.
        w.Today += 5;
        g.HintDue = w.Today;
        g.HintTier = 3;
        Check(!WealthDesk.Hints(st, w) && w.OfferPerson < 0, "wealth leaning: a fortnight must pass between two asks of the cast");
        w.Today += WealthCatalogue.AskGapDays;
        Check(WealthDesk.Hints(st, w) && g.Hints == 2, "wealth leaning: after the fortnight the next hint goes out");
        long before = w.Paid;
        GiftResult bought = WealthDesk.Buy(st, w, gold);
        Check(bought.Moved && bought.Tier == 3 && w.Paid - before == 1500 && w.OfferPerson < 0, "wealth leaning: Buy it gives the same gift at today's price and the ask leaves its place");
        // Three hints at most for one person.
        for (int i = 0; i < 10; i++)
        {
            w.Today += 60;
            WealthDesk.Gift(st, w, gold, 4);
            WealthDesk.Hints(st, w);
            w.ClearOffer();
            g.HintDue = g.Hints < WealthCatalogue.HintsMost ? Math.Min(g.HintDue, w.Today) : g.HintDue;
        }
        Check(g.Hints <= WealthCatalogue.HintsMost && !WealthRules.Leans(new WealthTemper { Greedy = true }, 4, WealthCatalogue.HintsMost), "wealth leaning: one person never hints more than three times");
        var leave = new WealthWorld();
        var st2 = new WealthState { Seed = 5 };
        SocialPerson gone = leave.Add(70);
        st2.PersonOf(gone.Index, true).HintDue = 1;
        gone.Met = false;
        Check(!WealthDesk.Hints(st2, leave) && st2.PersonOf(gone.Index, false).HintDue == 0, "wealth leaning: somebody who is gone leans on nobody");
    }

    // ---- the hospital desk

    private static int WealthDayOf(bool strict)
    {
        for (int d = 1; d < 200; d++)
        {
            if (WealthRules.DeskStrict(77, d) == strict)
            {
                return d;
            }
        }
        return 1;
    }

    private static void WealthHospitalChecks()
    {
        Check(WealthRules.FastPrice(1000) == 60 && WealthRules.FastPrice(2000) == 120 && WealthRules.FastPrice(500) == 30, "wealth hospital: the fast lane costs 60 at the start's prices and follows the city's prices");
        int open = WealthDayOf(false);
        Check(!WealthRules.FastOffered(77, open, 5, 80, 60, 10000, 0) && !WealthRules.FastOffered(77, open, 19, 80, 60, 10000, 0) && WealthRules.FastOffered(77, open, 20, 80, 60, 10000, 0),
            "wealth hospital: a wait of under twenty minutes (an appointment kept) is never offered the fast lane");
        int strict = 0, offered = 0;
        bool sameAllDay = true;
        for (int day = 1; day <= 1200; day++)
        {
            bool s = WealthRules.DeskStrict(77, day);
            strict += s ? 1 : 0;
            sameAllDay &= s == WealthRules.DeskStrict(77, day);
            bool o = WealthRules.FastOffered(77, day, 25, 80, 60, 10000, 0);
            offered += o ? 1 : 0;
            sameAllDay &= o == !s;
        }
        Check(strict > 140 && strict < 260 && sameAllDay, "wealth hospital: the desk is strict about one day in six, and the same all day however often it is clicked (" + strict + " of 1,200)");
        Check(offered + strict == 1200, "wealth hospital: on every day that is not strict the fast lane is offered");
        Check(WealthRules.FastOffered(77, open, 25, 80, 60, 140, 0) && !WealthRules.FastOffered(77, open, 25, 80, 60, 139, 0) && !WealthRules.FastOffered(77, open, 25, 80, 60, 1139, 1000)
              && WealthRules.FastOffered(77, open, 25, 80, 60, 1140, 1000), "wealth hospital: the wallet must hold the visit's fee, the price and the investors' floor");
        Check(WealthDesk.FastKey == "reallife_transaction_wealth_fast", "wealth hospital: the fast lane has a transaction key of its own");
    }

    // ---- 8: the save

    private static void WealthStoreChecks()
    {
        var s = new WealthState { Seed = 12345, LastDay = 321, LastAsk = 300 };
        PersonWealth a = s.PersonOf(3, true), b = s.PersonOf(77, true);
        a.Start = 280; a.AffDone = 60; a.TrustDone = 20; a.Gifts = 5; a.LastGift = 290; a.LastTier = 3; a.Hints = 2; a.HintDue = 330; a.HintTier = 4; a.Nos = 3;
        b.Start = 10; b.Gifts = 1;
        string line = WealthStore.Write(s);
        WealthState back = WealthStore.Read(line, out int version);
        bool same = back != null && version == WealthStore.Version && back.Seed == 12345 && back.LastDay == 321 && back.LastAsk == 300 && back.People.Count == 2 && WealthStore.Write(back) == line;
        PersonWealth r = back != null ? back.PersonOf(3, false) : null;
        same &= r != null && r.Start == 280 && r.AffDone == 60 && r.TrustDone == 20 && r.Gifts == 5 && r.LastGift == 290 && r.LastTier == 3 && r.Hints == 2 && r.HintDue == 330 && r.HintTier == 4 && r.Nos == 3;
        Check(same, "wealth save: a state with people round trips to the same line");
        Check(WealthRules.SeedOf(0) == 0 && WealthRules.SeedOf(48048) > 0 && WealthRules.SeedOf(48048) == WealthRules.SeedOf(48048) && WealthRules.SeedOf(-7) > 0 && WealthRules.SeedOf(48048) != WealthRules.SeedOf(48049)
              && ModSource(@"Wealth\WealthDirector.cs").Contains("WealthRules.SeedOf(SocialState.CastSeed)"),
            "wealth save: a save with no line gets its seed from the social life's seed, so a reload before the first save gives the same temper and answers");
        Check(WealthStore.Read("not mine", out _) == null && WealthStore.Read("", out _) == null && WealthStore.Read("v=x^h:1", out _) == null, "wealth save: a line that is not this feature's is not read");
        WealthState empty = WealthStore.Read(WealthStore.Write(new WealthState()), out _);
        Check(empty != null && empty.People.Count == 0 && empty.Seed == 0, "wealth save: an empty state round trips, and a save without the line starts empty (the director makes the seed)");
        WealthState kept = WealthStore.Read(line + "^y:1|2|3^z:9;8", out _);
        Check(kept.Kept.Count == 2 && WealthStore.Write(kept).EndsWith("^y:1|2|3^z:9;8", StringComparison.Ordinal), "wealth save: a part this version does not know is kept as it was and written back");
        WealthState wild = WealthStore.Read("v=1^h:5|-9|-4^p:3|-5|9999|9999|-4|-1|99|99|-3|99|-8;4000|1;-2|1;3|1|1|1|1|1;3|7", out _);
        PersonWealth w3 = wild.PersonOf(3, false);
        Check(wild.LastDay == 0 && wild.LastAsk == 0 && w3 != null && w3.Start == 0 && w3.AffDone == 100 && w3.TrustDone == 30 && w3.Gifts == 0 && w3.LastTier == 4 && w3.Hints == 3 && w3.HintDue == 0 && w3.HintTier == 4
              && w3.Nos == 0 && wild.PersonOf(4000, false) == null && wild.PersonOf(-2, false) == null && wild.People.Count == 1,
            "wealth save: every figure is put inside its bounds, a person outside the cast is dropped and a person is read once");
        WealthState later = WealthStore.Read("v=5^h:9|9|9^p:1|2|3|4|5|6|7|8|9|10|11|12|13^z:future", out int newer);
        Check(later != null && newer == 5 && later.Seed == 9 && later.PersonOf(1, false).Nos == 11 && WealthStore.Write(later).EndsWith("^z:future", StringComparison.Ordinal),
            "wealth save: a line from a newer version is read as far as it goes, with the fields it adds ignored and its new parts kept");
        CultureInfo was = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            string german = WealthStore.Write(s);
            WealthState german2 = WealthStore.Read(german, out _);
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            Check(german == line && german2 != null && german2.Seed == 12345, "wealth save: the line is the same under a culture that writes a decimal comma");
        }
        finally
        {
            CultureInfo.CurrentCulture = was;
        }
        var many = new WealthState();
        for (int i = 0; i < 500; i++)
        {
            many.PersonOf(i % 400, true);
        }
        Check(many.People.Count == WealthCatalogue.PeopleMost, "wealth save: no more people are kept than a cast can hold");
    }

    // ---- the sources

    private static string WealthPath(string relative) => System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts", relative));

    private static void WealthSourceChecks()
    {
        string[] free =
        {
            "WealthCatalogue.cs", "WealthRules.cs", "WealthRules.Gift.cs", "WealthRules.Paid.cs", "WealthRules.Hush.cs", "WealthState.cs", "WealthStore.cs", "IWealthWorld.cs", "WealthDesk.cs",
            "WealthDesk.Gift.cs", "WealthDesk.Day.cs", "WealthDesk.Paid.cs", "WealthDesk.Hush.cs", "WealthDesk.Days.cs", "WealthKeys.cs"
        };
        bool gameFree = free.All(f =>
        {
            string t = ModSource(@"Wealth\" + f);
            return t.Length > 0 && !t.Contains("UnityEngine") && !t.Contains("System.Random") && !t.Contains("DateTime") && !t.Contains("GetHashCode") && !t.Contains("Random.");
        });
        Check(gameFree, "wealth sources: the rules, the desk, the state and the store are game-free and draw only from the save's seed through the one roll");
        string[] folder = Directory.GetFiles(System.IO.Path.GetDirectoryName(WealthPath(@"Wealth\WealthDirector.cs")), "*.cs");
        bool clean = true, narrow = true;
        foreach (string file in folder)
        {
            string text = File.ReadAllText(file);
            clean &= !text.Contains("TODO") && !text.Contains("NotImplemented") && !text.Contains("ProjectSettings") && !text.Contains("Update()") && !text.Contains("FindObjectsByType") && !text.Contains("GameManager.ChangeMoney");
            narrow &= !text.Split('\n').Any(l => l.TrimEnd('\r').Length > 200);
        }
        Check(folder.Length >= 20 && clean && narrow, "wealth sources: the feature's files have no stub, no per-frame code, no scene search, no money booked outside the one call and no line over 200 columns");
        string game = ModSource(@"Wealth\WealthGame.cs");
        Check(game.Contains("BizBooks.Book(-(float)amount, new TransactionInfo(key), null, null, force: false, showNotification: false)") && game.Contains("amount > SpareNow || amount > int.MaxValue / 2")
              && CountOfText(game, "BizBooks.Book(") == 1, "wealth sources: money leaves through the one booking call, from the cash over the investors' floor only");
        string dir = ModSource(@"Wealth\WealthDirector.cs");
        Check(dir.Contains("StartCoroutine(Guard.Routine(Tick()))") && dir.Contains("catch (Exception e)") && dir.Contains("using var hotSpot = HotSpots.Time(HotHour);") && dir.Contains("if (stamp != _lastHour)")
              && dir.Contains("new WaitForSecondsRealtime(1f)"), "wealth sources: the timer is a guarded coroutine once a second, its hour's pass is timed, and a fault switches the feature off for the session");
        string wiring = ModSource(@"Wiring\Wiring.cs");
        Check(CountOfText(wiring, "WealthLinks") == 2 && wiring.IndexOf("WealthLinks.Connect", StringComparison.Ordinal) > wiring.IndexOf("GivingLinks.Connect", StringComparison.Ordinal)
              && wiring.IndexOf("WealthLinks.Disconnect", StringComparison.Ordinal) < wiring.IndexOf("GivingLinks.Disconnect", StringComparison.Ordinal), "wealth sources: wealth is connected after giving and disconnected before it");
        string links = ModSource(@"Wiring\Wiring.WealthLinks.cs");
        int at = links.IndexOf("internal static void Connect()", StringComparison.Ordinal), until = links.IndexOf("internal static void Disconnect()", StringComparison.Ordinal);
        string connect = links.Substring(at, until - at), disconnect = links.Substring(until, 800);
        bool symmetric = Regex.Matches(connect, @"(\w+\.\w+) = ").Cast<Match>().All(m => disconnect.Contains(m.Groups[1].Value + " = null") || (disconnect.Contains("WealthBridges.Reset()")
            && m.Groups[1].Value.StartsWith("WealthBridges", StringComparison.Ordinal)) || (m.Groups[1].Value == "News.Extra" && disconnect.Contains("News.Extra = _paperBefore")));
        Check(symmetric && connect.Contains("DoctorFast.Offer = ") && connect.Contains("SocialPhone.WealthAsk = ") && links.Contains("Settings.Wealth") && CountOfText(links, "catch (Exception e)") >= 8 && connect.Contains("LoveLinks.NightKnown = ") && connect.Contains("News.Extra = Paper"),
            "wealth sources: every delegate set at connect is put back at disconnect, each reads its option on every call and each has its fault catch");
        string routines = ModSource(@"Home\HomeDirector.Routines.cs");
        string wait = ModSource(@"Home\WaitingRoomActivity.cs");
        Check(routines.Contains("WaitOrPay(new WaitingRoomActivity(this))") && routines.Contains("DoctorFast.Offer(wait.Minutes, HomeBalance.ConsultationFee)") && wait.Contains("public int Minutes => Total;")
              && CountOfText(wait, "DoctorVisit.Wait(Total)") == 1 && !routines.Contains("DoctorVisit.Wait") && routines.Contains("GameConfirm.TryShow(") && routines.Contains("Later(DoctorVisit.Open, 3)")
              && routines.Contains("Show(wait)"), "wealth sources: the desk builds the waiting room once, asks nothing of Health twice, puts the question in the game's own box and falls back to the wait");
        string person = ModSource(@"Social\PersonDialog.cs");
        string social = ModSource(@"Social\SocialDirector.cs");
        Check(person.Contains("WealthTalk.Offered(_p)") && person.Contains("SocialOffer.Wealth") && person.Contains("BirthdayGifts(entry)") && social.Contains("offer.Kind != SocialOffer.Wealth") && SocialOffer.Wealth == 102
              && ModSource(@"Social\SocialPhone.cs").Contains("WealthAsk"), "wealth sources: the call offers the gift, the birthday's present is the second gift, an unanswered hint costs nothing");
        string life = ModSource(@"Social\SocialLife.cs");
        int forgive = life.IndexOf("public static void Forgive(", StringComparison.Ordinal);
        Check(forgive > 0 && life.Substring(forgive, 700).Contains("MemoryCode.StoodUp") && life.Substring(forgive, 700).Contains("MemoryCode.Rude") && life.Substring(forgive, 700).Contains("MemoryCode.NotRepaid")
              && !life.Substring(forgive, 700).Contains("BreakUp"), "wealth sources: forgiving takes off a stood-up, a rude word and an unpaid loan, never a break-up");
        string settings = ModSource(@"Core\Settings.cs"), mod = ModSource(@"Core\RealLifeOverhaulMod.cs");
        Check(settings.Contains("WealthId = \"wealth\"") && settings.Contains("Wealth = Bool(modId, WealthId, Wealth)") && mod.Contains("Wealth.WealthOptions.AddWealth(o)") && mod.Contains("Guard.Step(\"wealth\"")
              && ModSource(@"Core\FeatureOwners.cs").Contains("{ \"RealLifeOverhaul.Wealth\", \"wealth\" }") && ModSource(@"Meta\FeatureList.cs").Contains("Wealth.WealthGuide.Register();")
              && ModSource(@"Meta\FeatureCities.cs").Contains("new Line(\"wealth\", CityScope.AnyCity") && ModSource(@"Meta\OptionsTree.cs").Contains("S(\"wealth\")"),
            "wealth sources: the feature has its option, its owner, its entry in the feature list, its city line and its row on the options page");
        string guide = ModSource(@"Wealth\WealthGuide.cs");
        Check(guide.Contains("Features.Add(\"wealth\"") && guide.Contains("WealthStore.Key") && guide.Contains("reallife_wealth_test_btn_gift") && guide.Contains("reallife_wealth_test_btn_back"),
            "wealth sources: the Guide entry names the save line and the tests");
        Check(!AnyWealthSourceSays("escort"), "wealth sources: no text, key, comment or doc of the feature uses the word the coordinator ruled out");
    }

    private static bool AnyWealthSourceSays(string word)
    {
        foreach (string file in Directory.GetFiles(System.IO.Path.GetDirectoryName(WealthPath(@"Wealth\WealthDirector.cs")), "*.cs"))
        {
            if (File.ReadAllText(file).IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
        }
        string[] more = { @"Wiring\Wiring.WealthLinks.cs", @"Social\PersonDialog.Wealth.cs", @"Home\DoctorFast.cs" };
        if (more.Any(f => ModSource(f).IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0))
        {
            return true;
        }
        foreach (KeyValuePair<string, string> pair in LocaleFile("en"))
        {
            if (pair.Key.Contains("wealth") && (pair.Key + pair.Value).IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
        }
        string doc = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\docs\features\wealth.md"));
        return File.Exists(doc) && File.ReadAllText(doc).IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    // ---- 9: texts and options

    private static void WealthTextChecks()
    {
        string[] sources =
        {
            @"Wealth\WealthDesk.cs", @"Wealth\WealthDesk.Gift.cs", @"Wealth\WealthDesk.Day.cs", @"Wealth\WealthDesk.Paid.cs", @"Wealth\WealthDesk.Hush.cs", @"Wealth\WealthDesk.Days.cs", @"Social\PersonDialog.cs",
            @"Wealth\WealthKeys.cs", @"Wealth\WealthText.cs", @"Wealth\WealthTalk.cs", @"Wealth\WealthDirector.cs",
            @"Wealth\WealthDirector.Tests.cs", @"Wealth\WealthGuide.cs", @"Wealth\WealthGame.cs", @"Social\PersonDialog.Wealth.cs", @"Social\PeopleDialog.cs", @"Home\HomeDirector.Routines.cs"
        };
        var keys = new HashSet<string>();
        foreach (string source in sources)
        {
            foreach (Match m in Regex.Matches(ModSource(source), "\"(reallife_(?:wealth|transaction_wealth|guide_wealth|meta_title_wealth|opt_sec_wealth|opt_tip_wealth)[a-z0-9_]*)\""))
            {
                keys.Add(m.Groups[1].Value);
            }
        }
        Dictionary<string, string> en = LocaleFile("en");
        IEnumerable<string> pools = WealthKeys.Thanks.SelectMany(t => t).Concat(WealthKeys.Hint.SelectMany(t => t)).Concat(WealthKeys.Ask.SelectMany(t => t)).Concat(WealthKeys.TierAsk)
            .Concat(WealthKeys.TierButton).Concat(WealthKeys.GoldSmall).Concat(WealthKeys.GoldBig).Concat(WealthKeys.Romantic).Concat(WealthKeys.Kind).Concat(WealthKeys.Mended).Concat(WealthKeys.Full)
            .Concat(WealthKeys.TooMuch).Concat(WealthKeys.Offended).Concat(WealthKeys.Cross).Concat(WealthKeys.PaidAsk).Concat(WealthKeys.PaidButton).Concat(WealthKeys.PaidTakesMood).Concat(WealthKeys.PaidTakesBusy)
            .Concat(WealthKeys.PaidDeclines).Concat(WealthKeys.PaidOffended).Concat(WealthKeys.PaidExpects).Concat(WealthKeys.HushAsk).Concat(WealthKeys.HushButton).Concat(WealthKeys.HushTakes)
            .Concat(WealthKeys.HushDeclines).Concat(WealthKeys.HushOffended).Concat(WealthKeys.HushExposes).Concat(WealthKeys.KnowerTold).Concat(WealthKeys.DemandText).Concat(WealthKeys.DemandAsk)
            .Concat(WealthKeys.DemandPaid).Concat(WealthKeys.DemandLast).Concat(WealthKeys.DemandTalked).Concat(WealthKeys.DemandLetGo).Concat(WealthKeys.PaperRival);
        foreach (string k in pools)
        {
            keys.Add(k);
        }
        foreach (string k in new[] { "reallife_wealth_enabled", "reallife_wealth_header", "reallife_opt_tip_wealth", "reallife_opt_sec_wealth", "reallife_meta_title_wealth", "reallife_guide_wealth_about" })
        {
            keys.Add(k);
        }
        List<string> lacking = keys.Where(k => !en.TryGetValue(k, out string v) || string.IsNullOrWhiteSpace(v)).ToList();
        Check(keys.Count > 170 && lacking.Count == 0, "wealth texts: all " + keys.Count + " keys are in English (" + (lacking.Count > 0 ? lacking[0] : "none missing") + ")");
        List<string> marks = keys.Where(k => en.TryGetValue(k, out string v) && (v.Contains("!") || v.Contains("—") || v.Contains("–") || v.Contains(" - ") || v.Contains(";"))).ToList();
        Check(marks.Count == 0, "wealth texts: no exclamation mark, dash or semicolon (" + string.Join(", ", marks.Take(3)) + ")");
        List<string> tooLong = keys.Where(k => !k.StartsWith("reallife_guide_wealth", StringComparison.Ordinal) && en.TryGetValue(k, out string v) && v.Length > 240).ToList();
        Check(tooLong.Count == 0, "wealth texts: no notice or line is over 240 characters (" + string.Join(", ", tooLong.Take(3)) + ")");
        Check(keys.Where(k => k.StartsWith("reallife_transaction_wealth_", StringComparison.Ordinal) && !k.EndsWith("_label", StringComparison.Ordinal)).All(k => en.ContainsKey(k + "_label")),
            "wealth texts: every transaction key has its label");
        string label = en["reallife_wealth_enabled"], tip = en["reallife_opt_tip_wealth"];
        Check(label.Split(' ').Length <= 9 && label.Length <= 60 && tip.Split(' ').Length <= 32 && tip.Length <= 190 && !new[] { "tier", "pool", "feature", "toggle", "bridge" }.Any(b => label.ToLowerInvariant().Contains(b)),
            "wealth texts: the option's label is at most 9 words and 60 characters, its tip at most 32 words and 190, and it uses none of the banned words");
        string[] tests =
        {
            "reallife_wealth_test_btn_gift", "reallife_wealth_test_btn_hint", "reallife_wealth_test_btn_fast", "reallife_wealth_test_btn_back", "reallife_wealth_test_btn_paid", "reallife_wealth_test_btn_knower",
            "reallife_wealth_test_btn_demand", "reallife_wealth_test_btn_rival"
        };
        Check(tests.All(k => en[k].Split(' ').Length <= 13 && en[k].Length <= 80), "wealth texts: every test button is at most 13 words and 80 characters");
        // What each line is filled with.
        var fills = new Dictionary<string, string[]>
        {
            { "reallife_wealth_fast_body", new[] { "minutes", "price" } }, { "reallife_wealth_ask_tier_0", new[] { "first" } }, { "reallife_wealth_ask_tier_4", new[] { "first" } },
            { "reallife_wealth_people_given", new[] { "count", "days", "gift" } }, { "reallife_wealth_people_none", new[] { "first" } }, { "reallife_wealth_people_page", new[] { "first", "gifts" } },
            { "reallife_wealth_test_gift", new[] { "amount", "gift", "name" } }, { "reallife_wealth_test_refused", new[] { "gift", "name" } }, { "reallife_wealth_test_hint", new[] { "name" } },
            { "reallife_wealth_test_fast", new[] { "amount" } }, { "reallife_wealth_gift_none", new[] { "first" } }, { "reallife_wealth_paid_ask_0", new[] { "first" } }, { "reallife_wealth_paid_ask_2", new[] { "first" } },
            { "reallife_wealth_hush_ask_1", new[] { "first" } }, { "reallife_wealth_paid_notice", new[] { "amount", "name" } }, { "reallife_wealth_hush_notice", new[] { "amount", "name" } },
            { "reallife_wealth_hush_out", new[] { "name" } }, { "reallife_wealth_paid_talked", new[] { "name" } }, { "reallife_wealth_test_paid", new[] { "a", "b", "c", "name" } },
            { "reallife_wealth_test_knower", new[] { "amount", "name" } }, { "reallife_wealth_test_rival", new[] { "amount", "rival" } }, { "reallife_wealth_paper_rival_1", new[] { "amount", "rival" } },
            { "reallife_wealth_paper_rival_2", new[] { "amount", "rival" } }, { "reallife_wealth_paper_rival_3", new[] { "amount", "rival" } }, { "reallife_wealth_hush_page", new[] { "first", "night" } },
            { "reallife_wealth_hush_page_knows", new[] { "first" } }
        };
        var wrong = new List<string>();
        foreach (string code in ModLanguages.All)
        {
            Dictionary<string, string> words = LocaleFile(code);
            foreach (KeyValuePair<string, string[]> fill in fills)
            {
                if (!words.TryGetValue(fill.Key, out string text))
                {
                    continue;   // a language that has not the key yet reads it in English
                }
                string[] names = Regex.Matches(text, "\\{([a-z_]+)\\}").Cast<Match>().Select(x => x.Groups[1].Value).Distinct().OrderBy(x => x).ToArray();
                if (!names.SequenceEqual(fill.Value.OrderBy(x => x)))
                {
                    wrong.Add(code + ":" + fill.Key);
                }
            }
        }
        Check(wrong.Count == 0, "wealth texts: each line's names are the ones the code fills, in every language that has it (" + string.Join(", ", wrong.Take(3)) + ")");
        // Every fact of the Guide page is filled by the entry.
        string page = en["reallife_guide_wealth"];
        string guide = ModSource(@"Wealth\WealthGuide.cs");
        List<string> asked = Regex.Matches(page, "\\{(wealth_[a-z_]+)\\}").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToList();
        Check(asked.Count >= 10 && asked.All(a => guide.Contains(".Fact(\"" + a + "\"")), "wealth texts: every fact the Guide page asks for is filled by the entry (" + asked.Count + ")");
        string coverage = File.ReadAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\StandardCheck\guide-coverage.txt")));
        Check(Regex.Matches(page, "<b>").Count == Regex.Matches(page, "</b>").Count && !page.Contains("!") && coverage.Contains("wealth\treallife_guide_wealth"),
            "wealth texts: the Guide page's bold marks are paired and the page is in the coverage list");
    }
}

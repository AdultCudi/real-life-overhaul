using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Wealth
{
    /// <summary>One piece of the City Ledger about a rival's secret that did not hold.</summary>
    public struct WealthStory
    {
        public int Tycoon;
        public int Paid;          // what they paid, today's whole money
        public string Key;
    }

    public static partial class WealthDesk
    {
        private const int CatchUpDays = 5;   // days of a pass made up for when the clock jumped (a sleep): never more

        /// <summary>
        /// The day's pass, once for every day since the last (at most five, then only today): a knower who was never paid may tell of their own accord (40 days from the night, 5 in a
        /// thousand a day, twice that for an envious or a greedy one), a payment's quiet wears off, an ask nobody answered lapses, and the rival tycoons may pay for a secret. Short:
        /// a few records, no loop of any size.
        /// </summary>
        public static void Days(WealthState st, IWealthWorld w)
        {
            if (!w.On)
            {
                return;
            }
            int today = w.Day;
            int from = st.LastDay <= 0 || st.LastDay > today ? today : st.LastDay + 1;
            from = Math.Max(from, today - CatchUpDays + 1);
            for (int day = from; day <= today; day++)
            {
                OneDay(st, w, day);
            }
            st.LastDay = today;
        }

        private static void OneDay(WealthState st, IWealthWorld w, int day)
        {
            for (int i = 0; i < st.Knowers.Count; i++)
            {
                WealthKnower k = st.Knowers[i];
                SocialPerson p = w.Person(k.Person);
                if (k.State == KnowerState.Silent)
                {
                    if (!w.KnowersOn)
                    {
                        continue;
                    }
                    if (p == null || !p.Met || day - k.Since > WealthCatalogue.KnowerDays)
                    {
                        k.State = KnowerState.Done;
                    }
                    else if (WealthRules.KnowerTalks(st.Seed, k.Person, day, WealthRules.Talks(TemperOf(st, w, p), p.Traits)))
                    {
                        Tells(st, w, k);
                    }
                }
                else if (k.State == KnowerState.Hushed)
                {
                    if (p == null || !p.Met)
                    {
                        k.State = KnowerState.Done;
                    }
                    else if (k.Demand > 0 && day >= k.DemandDay + WealthCatalogue.DemandLapseDays && !w.OfferIs(k.Person))
                    {
                        DemandNo(st, w, p, true);   // asked and never answered: it lapses, and they may tell
                    }
                    else if (k.Demand <= 0 && day > k.HushUntil)
                    {
                        k.State = KnowerState.Done;
                    }
                }
            }
            RivalPass(st, w, day);
        }

        /// <summary>
        /// Each rival tycoon who is forward may, once in 45 to 59 days, think of paying for a secret to be kept: one look in ten pays a thousandth of their worth (held between a
        /// least and a most at today's prices). Whether it holds is the table the player meets, for the usual person. A secret that does not hold comes out 10 to 30 days later and the City
        /// Ledger prints it the morning after. Nothing at all is told of one that holds. A tycoon pays only what really left them (their floor is kept), and never in a session.
        /// </summary>
        public static int RivalPass(WealthState st, IWealthWorld w, int day)
        {
            int paid = 0;
            for (int t = 0; t < WealthCatalogue.TycoonsMost; t++)
            {
                long worth = w.RivalWorth(t);
                if (worth < 0)
                {
                    continue;
                }
                WealthRival r = st.RivalOf(t, true);
                if (r == null)
                {
                    continue;
                }
                if (r.TalkDay > 0 && day > r.TalkDay + 1)
                {
                    r.TalkDay = 0;   // printed, or missed: done with
                }
                if (r.NextLook <= 0)
                {
                    r.NextLook = WealthRules.RivalNext(st.Seed, t, day);   // first seen: the first looks are spread, not all on one day
                    continue;
                }
                if (day < r.NextLook)
                {
                    continue;
                }
                r.NextLook = WealthRules.RivalNext(st.Seed, t, day);
                if (!WealthRules.RivalPays(st.Seed, t, day))
                {
                    continue;
                }
                paid += RivalSecret(st, w, t, worth, day, false) ? 1 : 0;
            }
            return paid;
        }

        /// <summary>
        /// A tycoon pays for a secret: what really left them is kept (nothing at all when it is their floor), and whether it holds is the table's answer for the day. A test may
        /// <paramref name="forceOut"/> a secret that does not hold. Returns whether anything was paid.
        /// </summary>
        public static bool RivalSecret(WealthState st, IWealthWorld w, int tycoon, long worth, int day, bool forceOut)
        {
            WealthRival r = st.RivalOf(tycoon, true);
            long left = r != null ? w.RivalPay(tycoon, WealthRules.RivalAmount(worth, w.Level)) : 0L;
            if (left <= 0)
            {
                return false;
            }
            r.Paid = (int)Math.Min(int.MaxValue / 2, left);
            bool holds = !forceOut && WealthRules.RivalAnswer(st.Seed, tycoon, day) == WealthVerdict.Takes;
            if (!holds)
            {
                r.TalkDay = forceOut ? day : WealthRules.RivalFailDay(st.Seed, tycoon, day);
            }
            w.Log("Wealth check (" + w.RivalName(tycoon) + " paid " + r.Paid + " for a secret on day " + day + "): "
                  + (holds ? "it holds, nothing is told" : "it will not hold, out on day " + r.TalkDay) + ": PASS");
            return true;
        }

        /// <summary>The morning's pieces for the City Ledger: each secret that did not hold and came out yesterday, once.</summary>
        public static void Stories(WealthState st, int day, List<WealthStory> into)
        {
            into.Clear();
            for (int i = 0; i < st.Rivals.Count; i++)
            {
                WealthRival r = st.Rivals[i];
                if (r.TalkDay > 0 && r.TalkDay == day - 1)
                {
                    into.Add(new WealthStory { Tycoon = r.Tycoon, Paid = r.Paid, Key = WealthKeys.Pick(WealthKeys.PaperRival, st.Seed, r.Tycoon, r.TalkDay, 50) });
                }
            }
        }
    }
}

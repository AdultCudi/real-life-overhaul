using System;
using System.Globalization;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>
    /// The pooled lab, the group's fifth synergy: what a tech firm's lab is given of the research the labs linked to it do (HoldingRules.Lab). The tech sector asks once a firm's lab day
    /// (TechBridges.LabPool) and tells what its lab was given (TechBridges.LabPoolGave); the group answers from yesterday's incomes, so the order of the firms changes nothing, and counts
    /// the points at their wage value into the day's cap with the other synergies. COST: nothing per frame; a few sums over at most 24 businesses once a firm's lab day and once a page is written.
    /// </summary>
    public sealed partial class HoldingDirector
    {
        private int _labDay = -1;
        private long _labValue;     // what the labs were given today, at the points' wage value, whole money: counted into the day's cap

        /// <summary>
        /// The thousandths of its own research points the pool adds to a firm's lab today (0 to <see cref="HoldingCatalogue.LabPoolMost"/>); 0 for a firm with no link, no lab, labs alone,
        /// a group that does not act, or with the option off.
        /// </summary>
        public static int LabPool(string place)
        {
            HoldingDirector d = Instance;
            return d != null && ActsFor(d) && !string.IsNullOrEmpty(place) ? d.LabPoolOf(place) : 0;
        }

        /// <summary>A lab was given research points today (thousandths of a point): counted for the Synergies tab and into the day's cap.</summary>
        public static void LabGave(string place, long milli)
        {
            HoldingDirector d = Instance;
            if (d == null || !ActsFor(d) || milli <= 0)
            {
                return;
            }
            d.RollLabDay(d.SaveDay);
            d._labValue += HoldingRules.LabValue(milli, Prices.Level);
            Saved(4, milli);
            if (Verbose)
            {
                Logger?.Info("Holding check (pooled lab, day " + d.SaveDay + "): " + place + " was given " + HoldingView.Points(milli) + " research point(s) by the labs linked to it, "
                             + d._labValue.ToString(CultureInfo.InvariantCulture) + " counted into the cap so far: PASS");
            }
        }

        private void RollLabDay(int day)
        {
            if (day != _labDay)
            {
                _labDay = day;
                _labValue = 0;
            }
        }

        private int LabPoolOf(string place)
        {
            HoldingFile f = _file;
            int day = SaveDay;
            long own = LabIncomeAt(place);
            if (own <= 0 || !HoldingRules.HasLink(f, place))
            {
                return 0;
            }
            long others = LabOthers(f, place);
            if (others <= 0)
            {
                return 0;
            }
            RollLabDay(day);
            return HoldingRules.LabPoolMille(f, place, day, own, others, CapRoomNow(f), Prices.Level, LabValueOfAll(f, day));
        }

        // What every linked lab would be given today at the points' wage value, before the cap: the cap's room is shared by all of them by the same share, so which lab asks first, or how often a
        // page asks again after the day's gifts, changes no figure.
        private static long LabValueOfAll(HoldingFile f, int day)
        {
            int n = f.Subs.Count;
            long[] income = new long[n];
            for (int i = 0; i < n; i++)
            {
                income[i] = LabIncomeAt(f.Subs[i].Place);
            }
            long total = 0;
            for (int i = 0; i < n; i++)
            {
                if (income[i] <= 0)
                {
                    continue;
                }
                long others = 0;
                for (int j = 0; j < n; j++)
                {
                    others += HoldingRules.Linked(f, f.Subs[i].Place, f.Subs[j].Place) ? income[j] : 0;
                }
                total += HoldingRules.LabValue(HoldingRules.LabGiveMilli(f, f.Subs[i].Place, day, income[i], others), Prices.Level);
            }
            return total;
        }

        // What the other synergies saved leaves less of the cap: the linked businesses' takings of yesterday by the cap's share, less the larger of the two days the other synergies are
        // counted for (their day may roll before or after the tech sector's). The labs' own gifts are not taken off here: the room is shared out among all of them in LabValueOfAll.
        private long CapRoomNow(HoldingFile f)
        {
            long takings = 0, today = 0, last = 0;
            for (int i = 0; i < f.Subs.Count; i++)
            {
                takings += HoldingRules.HasLink(f, f.Subs[i].Place) ? Math.Max(0L, f.Subs[i].Takings) : 0;
            }
            for (int k = 0; k < 4; k++)
            {
                today += _savedToday[k];
                last += _savedLast[k];
            }
            return HoldingRules.CapRoom(takings, Math.Max(today, last), 0);
        }

        private static long LabOthers(HoldingFile f, string place)
        {
            long sum = 0;
            for (int i = 0; i < f.Subs.Count; i++)
            {
                string other = f.Subs[i].Place;
                if (HoldingRules.Linked(f, place, other))
                {
                    sum += LabIncomeAt(other);
                }
            }
            return sum;
        }

        private static long LabIncomeAt(string place)
        {
            try
            {
                return HoldingBridges.LabIncome != null ? Math.Max(0L, HoldingBridges.LabIncome(place)) : 0L;
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                return 0L;
            }
        }

        /// <summary>
        /// Test: says which labs of the group are linked and what the pool would give each today, in research points. Changes nothing; the Synergies tab shows it. Run on a click, never per frame.
        /// </summary>
        public void TestLab()
        {
            if (!TestReady("Holding pooled lab"))
            {
                return;
            }
            TestGuard("pooled lab", () =>
            {
                HoldingFile f = _file;
                int labs = 0;
                long given = 0;
                for (int i = 0; f != null && f.Seated && i < f.Subs.Count; i++)
                {
                    long own = LabIncomeAt(f.Subs[i].Place);
                    int mille = own > 0 ? LabPoolOf(f.Subs[i].Place) : 0;
                    labs += own > 0 && LabOthers(f, f.Subs[i].Place) > 0 ? 1 : 0;
                    given += own * mille / 1000;
                }
                if (labs == 0)
                {
                    TestRefusals.TellKey(Logger, "Holding pooled lab", "reallife_hold_test_no_labs");
                    return;
                }
                TestDone(HoldingText.T("reallife_hold_test_lab_done", "n", Num(labs), "points", HoldingView.Points(given)), TabSynergies);
            });
        }

        // The fifth row of the Synergies tab: how many linked labs trade points, the share, and what it gave yesterday and since the game was loaded (in thousandths of a point).
        private HoldingSynergyFacts LabSynergy(HoldingFile g, int day, int share)
        {
            int labs = 0;
            if (HoldingBridges.LabIncome != null)
            {
                for (int i = 0; i < g.Subs.Count; i++)
                {
                    string place = g.Subs[i].Place;
                    labs += LabIncomeAt(place) > 0 && LabOthers(g, place) > 0 ? 1 : 0;
                }
            }
            return new HoldingSynergyFacts
            {
                Kind = 4, Active = labs > 0, Count = labs, Param = HoldingCatalogue.LabPoolMille * share / 1000, Last = _savedLast[4], Total = _savedTotal[4]
            };
        }
    }
}

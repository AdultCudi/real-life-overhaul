using System;
using System.Collections.Generic;
using BigAmbitions.Rivals;
using Extensions;
using UI.Notification;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The day's matched rivals' offers, told in one notice (<see cref="RivalMatchTally"/>): the Company's staff and the professionals each add what they matched, and the first hour of
    /// the day says it. It also answers the game's own offers to the player's employees (<see cref="RivalAnswerRules"/>) and says who was lost to one nobody answered, and why
    /// (<see cref="RivalLossTally"/>). Cost: nothing while no offer is open; an open offer is one pass an hour over the employees, a field read each.
    /// </summary>
    internal static class RivalMatches
    {
        private static readonly RivalMatchTally Tally = new RivalMatchTally();
        private static readonly RivalLossTally Losses = new RivalLossTally();

        /// <summary>The save's line of the matches not yet told: they are told from the first hour of the day, which a save left in the night's first hour would have lost.</summary>
        public const string Key = "reallife:rival_matches";

        /// <summary>The save's line of the people lost to an offer nobody matched and not yet told.</summary>
        public const string LossKey = "reallife:rival_losses";

        /// <summary>The tally of the save just loaded (RivalOfferGuard), replacing whatever the last save counted.</summary>
        public static void Load(Dictionary<string, string> data)
        {
            Tally.Read(data != null && data.TryGetValue(Key, out string line) ? line : null);
            Losses.Read(data != null && data.TryGetValue(LossKey, out string lost) ? lost : null);
            Ledger.Clear();
            Failed.Clear();
            _passed = -1;
        }

        /// <summary>Puts the matches waiting to be told into the save being written; with none, the line is taken out.</summary>
        public static void Write(Dictionary<string, string> data)
        {
            Put(data, Key, Tally.Write());
            Put(data, LossKey, Losses.Write());
        }

        private static void Put(Dictionary<string, string> data, string key, string line)
        {
            if (line.Length > 0)
            {
                data[key] = line;
            }
            else
            {
                data.Remove(key);
            }
        }

        /// <summary>An offer was matched on <paramref name="day"/>; <paramref name="monthlyCents"/> is what it adds to the monthly pay.</summary>
        public static void Matched(int day, long monthlyCents)
        {
            Tally.Add(day, monthlyCents);
        }

        // The game's own rival offers (EmployeeInstance.PoachByRival: a message with Accept and Decline) to the player's staff and professionals, answered through the game's own
        // Accept call, as if pressed, by whoever may: the switch within its limit, the manager of the place on duty, the people chief once it has waited the policy's days. One pass
        // an hour over the employees (a field read each; nearly none has an offer). What nobody may answer keeps its buttons for the player, and is counted as lost when the game's
        // days on it run out, with the reason.
        private static readonly System.Reflection.MethodInfo Accept = GameContract.OfferAccept.Method;
        private static readonly System.Reflection.FieldInfo DeadlineField = GameContract.OfferDeadline.Field;
        private static readonly System.Reflection.FieldInfo OfferDayField = GameContract.OfferDay.Field;

        private static readonly RivalOfferLedger Ledger = new RivalOfferLedger();
        private static readonly HashSet<string> Seen = new HashSet<string>();
        private static readonly HashSet<string> Failed = new HashSet<string>();
        private static int _passed = -1;

        /// <summary>The reason somebody who has just left was lost to an offer nobody matched; None for anybody else. Kept three days for the firms' reports.</summary>
        public static RivalAnswerRules.Why ReasonOf(string id) => Ledger.ReasonOf(id);

        private static void AnswerGameOffers(int day, int hour)
        {
            int stamp = day * 24 + hour;
            GameInstance save = SaveGameManager.Current;
            if (stamp == _passed || save == null || save.EmployeeInstances == null)
            {
                return;
            }
            _passed = stamp;
            if (Ledger.Count == 0 && Ledger.Remembered == 0 && !AnyOpen(save.EmployeeInstances))
            {
                return;
            }
            try
            {
                Pass(save, day, hour);
            }
            catch (Exception e)
            {
                RivalOfferGuard.Logger?.Warn("Rival offers: the hour's answers to the game's own offers failed and left them for the player: " + e.Message);
            }
        }

        private static bool AnyOpen(List<Entities.EmployeeInstance> staff)
        {
            for (int i = 0; i < staff.Count; i++)
            {
                if (RivalOfferGuard.OfferOpen(staff[i]))
                {
                    return true;
                }
            }
            return false;
        }

        private static void Pass(GameInstance save, int day, int hour)
        {
            List<Entities.EmployeeInstance> staff = save.EmployeeInstances;
            int limit = RivalAnswerRules.OfferLimit(Settings.EconomyCompanyAgreeUpTo, Economy.CompanyCatalogue.AgreeUpToMost);
            bool any = false;
            Seen.Clear();
            for (int i = staff.Count - 1; i >= 0; i--)
            {
                Entities.EmployeeInstance e = staff[i];
                if (!RivalOfferGuard.OfferOpen(e) || RivalOfferGuard.Standing(e, null) != RivalOfferRules.State.Live)
                {
                    continue;
                }
                BuildingRegistration at = Tech.TalentGame.Business(e);
                if (GoingPublic.InSession && !GoingPublic.Mine(at))
                {
                    continue;   // another player's staff are theirs to answer
                }
                Seen.Add(e.id);
                try
                {
                    any |= Answer(e, day, hour, limit);
                }
                catch (Exception ex)
                {
                    // one employee's failure must not stop everybody after them, every hour; said once for the offer
                    if (Failed.Add(e.id))
                    {
                        RivalOfferGuard.Logger?.Warn("Rival offers: answering " + NameOf(e) + "'s offer failed and it is left for the player: " + ex.Message);
                    }
                }
            }
            Ledger.Close(Seen, id => StillHere(staff, id), day, Losses, l => RivalOfferGuard.Logger?.Info("Rival offers: " + l.Name + " left for " + l.Rival + " on day " + day
                                                                                                            + ", the offer unanswered: " + RivalAnswerRules.WhyKey(l.Why) + "."));
            if (any)
            {
                RivalOfferGuard.Look("the game's own offers answered");
            }
        }

        private static bool Answer(Entities.EmployeeInstance e, int day, int hour, int limit)
        {
            int was = PaidWage.Base(e.hourlyWage), asked = PaidWage.Base(e.poachProposedHourlyWage);
            int offerDay = OfferDayField != null ? (int)OfferDayField.GetValue(e) : -1;
            int deadline = DeadlineField != null ? (int)DeadlineField.GetValue(e) : 0;
            var desk = new RivalAnswerRules.Desk
            {
                AutoOn = Settings.EconomyCompanyMatchRivals,
                AutoWithin = Settings.EconomyCompanyMatchRivals && asked > 0 && RivalMatchRules.WithinOffer(was, asked, limit),
                Paid = was,
                Asked = asked
            };
            bool tech = Tech.TechDirector.Instance != null && Tech.TechDirector.Instance.GameOfferDesk(e, ref desk);
            if (!tech && Economy.CompanyDirector.Instance != null)
            {
                Economy.CompanyDirector.Instance.GameOfferDesk(e, day, offerDay, ref desk);
            }
            RivalAnswerRules.By by = Accept != null ? RivalAnswerRules.Decide(desk) : RivalAnswerRules.By.Nobody;
            if (by == RivalAnswerRules.By.Nobody)
            {
                Track(e, offerDay, deadline, RivalAnswerRules.WhyNot(desk));
                return false;
            }
            int before = PaidWage.Cents(was, Prices.Level, PaidWage.RaiseOf(e.id));
            Accept.Invoke(e, null);
            int after = PaidWage.Cents(PaidWage.Base(e.hourlyWage), Prices.Level, PaidWage.RaiseOf(e.id));
            Matched(day, RivalMatchRules.Monthly(Math.Max(0, after - before), GameCalendar.MonthDays));
            Ledger.Matched(e.id);
            string who = by == RivalAnswerRules.By.Manager ? desk.ManagerName : by == RivalAnswerRules.By.Chief ? desk.ChiefName : null;
            string answerer = by == RivalAnswerRules.By.Auto ? "the switch (limit " + limit + "%)" : (by == RivalAnswerRules.By.Manager ? "the manager " : "the people chief ") + who;
            RivalOfferGuard.Logger?.Info("Rival offers: " + NameOf(e) + "'s offer of " + asked + " an hour (hundredths) over " + was + " matched on day " + day + " hour " + hour + " by "
                                         + answerer + ".");
            if (by == RivalAnswerRules.By.Manager || by == RivalAnswerRules.By.Chief)
            {
                if (tech)
                {
                    Tech.TechDirector.Instance.GameOfferMatched(e, who, day);
                }
                else
                {
                    Economy.CompanyDirector.Instance.GameOfferMatched(e, by == RivalAnswerRules.By.Chief, who, day, hour, offerDay);
                }
            }
            return true;
        }

        private static void Track(Entities.EmployeeInstance e, int offerDay, int deadline, RivalAnswerRules.Why why)
        {
            string name = NameOf(e), rival = e.poachedByRivalId.GetRivalName();
            if (Ledger.Track(e.id, name, rival, offerDay, deadline, why))
            {
                RivalOfferGuard.Logger?.Info("Rival offers: " + name + " has an offer from " + rival + " that nobody may match now (" + RivalAnswerRules.WhyKey(why) + "); it waits for the player.");
            }
        }

        private static bool StillHere(List<Entities.EmployeeInstance> staff, string id)
        {
            for (int i = 0; i < staff.Count; i++)
            {
                if (string.Equals(staff[i].id, id, StringComparison.Ordinal))
                {
                    return RivalOfferGuard.Standing(staff[i], null) == RivalOfferRules.State.Live;   // one the headhunter is replacing has gone to the rival too
                }
            }
            return false;
        }

        private static string NameOf(Entities.EmployeeInstance e)
        {
            return e.characterData != null && !string.IsNullOrEmpty(e.characterData.name) ? e.characterData.name : "?";
        }

        /// <summary>Called each game hour (by the guard, and by the parts that match): answers the game's offers, then says the night's matches and losses once, from the first hour.</summary>
        public static void Flush(int day, int hour)
        {
            AnswerGameOffers(day, hour);
            if (Tally.Take(day, hour, out int count, out long cents))
            {
                Say("reallife_rival_matches_notice", NotificationType.Info, new Dictionary<string, string>(2)
                {
                    { "count", count.ToString(System.Globalization.CultureInfo.InvariantCulture) },
                    { "cost", ((float)(cents / 100f)).ToCurrencyFormat() }
                });
            }
            if (Losses.Take(day, hour, out int over, out int nobody, out int off, out string names))
            {
                string why = Join(Join(Join(string.Empty, over, RivalAnswerRules.Why.OverLimit), nobody, RivalAnswerRules.Why.NobodyFree), off, RivalAnswerRules.Why.MatchOff);
                Say("reallife_rival_losses_notice", NotificationType.Warning, new Dictionary<string, string>(3)
                {
                    { "count", (over + nobody + off).ToString(System.Globalization.CultureInfo.InvariantCulture) },
                    { "who", names },
                    { "why", why }
                });
            }
        }

        private static string Join(string text, int count, RivalAnswerRules.Why why)
        {
            if (count <= 0)
            {
                return text;
            }
            string part = Tech.TechText.Fill(RivalAnswerRules.WhyKey(why), "count", count.ToString(System.Globalization.CultureInfo.InvariantCulture));
            return text.Length > 0 ? text + ", " + part : part;
        }

        private static void Say(string key, NotificationType type, Dictionary<string, string> data)
        {
            try
            {
                Notifications.Show(type, key, data, 12f);
            }
            catch (Exception)
            {
                // a notice that cannot be shown is not worth a fault in the night's pass
            }
        }
    }
}

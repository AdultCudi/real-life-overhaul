using System.Collections.Generic;
using UI.Notification;
using UnityEngine;
using Random = UnityEngine.Random;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The social director's part for who gets in touch, each hour, and the round of the day: the player's own news first, then
    /// yesterday's outing (SocialFollowRules.NextDay), then the hour's chance of an invitation, a favour or their news.
    /// </summary>
    public sealed partial class SocialDirector
    {
        private static readonly float[] WealthTiers = SocialPassionRules.WealthTiers;   // money they react to

        private static readonly int[] CircleScratch = new int[SocialRules.CircleSize];

        private bool _reactArrest;
        private int _reactedCrashDay, _reactedBreakInDay;

        internal void OnArrested()
        {
            if (_broken || !SocialState.Loaded || !Settings.Social || SocialState.LastArrestDay == SocialLife.Day)
            {
                return;
            }
            SocialState.LastArrestDay = SocialLife.Day;
            for (int i = 0; i < SocialState.Count; i++)
            {
                SocialPerson person = SocialState.Get(i);
                if (person == null || !person.Met)
                {
                    continue;
                }
                // Word gets round. Family worries more than it judges; a supportive friend hardly minds.
                float trust = person.IsFamily ? -2f : person.Has(SocialTrait.Supportive) ? -1f : SocialRules.ArrestTrust;
                SocialLife.Remember(person, MemoryCode.Arrest);
                SocialLife.Change(person, 0f, 0f, trust);
            }
            _reactArrest = true;
        }

        private void Hourly(float real, int day, int hour, bool skipping)
        {
            News.NoteWeather();
            if (!skipping)
            {
                LoveLife.Hourly(day, hour);   // the next day's texts about a night (Social/Love)
            }
            if (skipping || !Settings.SocialContact || SocialState.MetCount == 0 || !SocialLife.MayText())
            {
                return;
            }
            // Something that happened to the player comes first.
            if (_reactArrest)
            {
                _reactArrest = false;
                SocialPerson mom = SocialState.ByOrigin(SocialOrigin.Family);
                SocialPerson who = mom != null && MomContact.MayOn(day) && Random.value < 0.5f ? mom : Contactor(hour);
                if (who != null)
                {
                    SocialLife.SendText(who, SocialLines.Pick(who.IsFamily ? SocialCatalogue.TextArrestMom
                        : who.Has(SocialTrait.Supportive) || who.Together ? SocialCatalogue.TextArrestKind : SocialCatalogue.TextArrestStern), SocialLife.Data(who));
                }
                return;
            }
            if (_reactedCrashDay != day && News.Recent(NewsKind.PlayerCrash, 0, out Vector3 where, out _))
            {
                _reactedCrashDay = day;
                SocialPerson who = Contactor(hour);
                if (who != null && who.Stage >= SocialStage.Friend)
                {
                    SocialLife.SendText(who, SocialLines.Pick(SocialCatalogue.TextCrash), SocialLife.Data(who, "street", SocialPlaces.StreetAt(where)));
                    return;
                }
            }
            if (_reactedBreakInDay != day && News.Recent(NewsKind.BreakIn, 0, out _, out string shop))
            {
                _reactedBreakInDay = day;
                SocialPerson who = Contactor(hour);
                if (who != null && who.Stage >= SocialStage.Friend)
                {
                    SocialLife.SendText(who, SocialLines.Pick(SocialCatalogue.TextBreakIn), SocialLife.Data(who, "shop", shop ?? SocialLife.T("reallife_social_your_shop")));
                    return;
                }
            }
            // Then yesterday's outing, as it went.
            if (NextDayText(day, hour))
            {
                return;
            }
            if (MomentEchoText(day, hour))
            {
                return;
            }
            if (Random.value > SocialRules.TextChance(CircleCount(day)))
            {
                return;
            }
            SocialPerson person = Contactor(hour);
            if (person == null)
            {
                return;
            }
            bool free = !SocialState.Offer.Active && !SocialState.Plan.Active;
            if (free && Giving.GivingDirector.Instance != null && Giving.GivingDirector.Instance.TryAsk(person))
            {
                return;   // somebody in real trouble asked the player for help (Giving): rare, and nothing else waits
            }
            float roll = Random.value;
            if (free && Settings.SocialOutings && roll < 0.38f)
            {
                Invite(person, real);
            }
            else if (free && roll < 0.52f && person.Trust >= 20f)
            {
                AskFavour(person, real, -1);
            }
            else if (roll < 0.58f + SocialPassionRules.IntroExtra(person) && person.Stage >= SocialStage.Friend && Settings.SocialMeetings && day - SocialState.LastMeetDay >= SocialRules.MeetGapDays
                     && _introStranger == null && (!Settings.FriendsQuiz || SocialFriendsRules.IntroWait(person.IntroDay, day) == 0) && AnyStranger())
            {
                SocialPerson stranger = NextStranger();
                if (stranger != null && SocialLife.SendText(person, SocialLines.Pick(SocialCatalogue.TextIntro), SocialLife.Data(person, "other", stranger.Name)))
                {
                    QueueIntroduction(person, stranger);
                }
            }
            else if (PassionHint(person, day) is string hint && SendHint(person, hint, day))
            {
                return;   // what they live for slipped into a text (SocialDirector.Passion)
            }
            else if (SocialHintGame.Pick(person, HintWhere.Text, out int hintKind, out string hintKey, out Dictionary<string, string> hintData))
            {
                // A line of their own that lets something about themselves slip (the quiz's hints): heard once it is really sent.
                if (SocialLife.SendText(person, hintKey, hintData))
                {
                    SocialHintGame.Learned(person, hintKind);
                }
            }
            else
            {
                GreetSpan apart = SocialDateRules.SpanOfApart(SocialDateRules.ApartDays(day, person.LastContactDay, person.LastOutingDay, person.MetDay));
                string[] pool = person.MovedIn ? SocialCatalogue.TextHome : person.Together ? SocialCatalogue.TextLove
                    : person.Mood <= -1 ? SocialCatalogue.TextBadDay : SocialCatalogue.TextNewsBy[(int)apart];
                SocialLife.SendText(person, SocialLines.Pick(pool), SocialLife.Data(person));
            }
        }

        // Somebody of the circle awake who has not texted today; the closer, the likelier.
        private static SocialPerson Contactor(int hour)
        {
            float total = 0f;
            int day = SocialLife.Day;
            int bar = CircleBar();
            for (int i = 0; i < SocialState.Count; i++)
            {
                SocialPerson p = SocialState.Get(i);
                if (p != null && Reachable(p, hour, day, bar))
                {
                    total += Keenness(p);
                }
            }
            if (total <= 0f)
            {
                return null;
            }
            float roll = Random.value * total;
            for (int i = 0; i < SocialState.Count; i++)
            {
                SocialPerson p = SocialState.Get(i);
                if (p != null && Reachable(p, hour, day, bar))
                {
                    roll -= Keenness(p);
                    if (roll <= 0f)
                    {
                        return p;
                    }
                }
            }
            return null;
        }

        private static bool Reachable(SocialPerson p, int hour, int day, int bar)
        {
            return !p.Drifted && !p.Asleep(hour) && p.LastTextDay != day && SocialRules.InCircle(p, day, bar) && (!p.IsFamily || MomContact.MayOn(day)) && !LoveHooks.Quiet(p, day);
        }

        // The closeness the closest people of the cast have (SocialRules.CircleBar). One pass; nothing allocated.
        private static int CircleBar() => SocialRules.CircleBar(SocialState.People, SocialState.Count, CircleScratch);

        // How many of those met get in touch of their own accord.
        private static int CircleCount(int day)
        {
            int bar = CircleBar(), count = 0;
            for (int i = 0; i < SocialState.Count; i++)
            {
                SocialPerson p = SocialState.Get(i);
                count += p != null && SocialRules.InCircle(p, day, bar) ? 1 : 0;
            }
            return count;
        }

        private static float Keenness(SocialPerson p)
        {
            return 1f + p.Closeness / 25f + (p.Together ? 3f : 0f) + SocialPassionRules.Keenness(p);
        }

        // The day after an outing, one of them texts about how it went (SocialFollowRules.NextDay): Mom's, the partner's after a
        // date or a friend's line, good or bad, through the social life's own texts (its switch, the day's cap, the quiet hours
        // and one a person a day; a text from any feature today counts). One an hour at most; true when one was sent.
        private static bool NextDayText(int day, int hour)
        {
            for (int i = 0; i < SocialState.Count; i++)
            {
                SocialPerson p = SocialState.Get(i);
                if (p == null || !p.Met || p.AfterDay <= 0)
                {
                    continue;
                }
                if (p.IsFamily && !MomContact.On)
                {
                    p.AfterDay = 0;   // with Mom's own contact off the day-after text is let go, so switching it on again brings nothing late
                    continue;
                }
                int lastText = Mathf.Max(p.LastTextDay, SocialPhone.LastTextDay(p));
                SocialFollowRules.NextDayStep step = SocialFollowRules.NextDay(p.AfterDay, day, hour, p.Asleep(hour), lastText, p.LastContactDay);
                if (step == SocialFollowRules.NextDayStep.LetGo)
                {
                    p.AfterDay = 0;
                    continue;
                }
                if (step != SocialFollowRules.NextDayStep.Text)
                {
                    continue;
                }
                Dictionary<string, string> data = SocialLife.Data(p);
                data["t_place"] = p.AfterPlace ?? string.Empty;   // (for RLO Texts' card of a friend's good one: friend.thanks)
                data["t_kind"] = p.AfterKind.ToString();
                string key = SocialFollowRules.Line(SocialFollowRules.NextDayLines(p.IsFamily, p.Together, p.AfterWell), day, p.Seed);
                bool sent = SocialLife.SendText(p, key, data);
                if (Meta.Dev.Verbose)
                {
                    Logger?.Info("Social check (the day after): " + p.Name + "'s " + p.AfterKind + " of day " + p.AfterDay + (p.AfterWell ? " went well" : " went badly") + "; on day " + day
                                 + " at " + hour + ":00 " + (sent ? "they text " + key + ": PASS" : "the text could not go now (the day's cap, the switch or one a person a day): PASS"));
                }
                if (sent)
                {
                    p.AfterDay = 0;
                    return true;
                }
            }
            return false;
        }

        // Only what they have a free hour for in the days ahead (the call that answers it looks again, PersonDialog.Asked). The
        // tour of the player's business only of a player who has one, once, and not again for a long time (SocialAskRules):
        // somebody whose wish it is asks for a coffee meanwhile.
        private void Invite(SocialPerson person, float real)
        {
            var kind = (PlanKind)SocialAskRules.InviteKind((int)person.Wants, MayAskTour(person));
            OutingDef def = SocialCatalogue.Outing(kind);
            if (person.Stage < def.Needs && !person.IsFamily)
            {
                kind = PlanKind.Coffee;
                def = SocialCatalogue.Outing(kind);
            }
            if (SocialLife.NextSlot(person, kind, SocialLife.Now + SocialRules.PlanLead) < 0f)
            {
                return;
            }
            SocialOffer offer = SocialState.Offer;
            offer.Person = person.Index;
            offer.Kind = (int)kind;
            offer.Amount = 0;
            offer.Expires = SocialLife.Now + 36f * 60f;
            int askedBefore = person.TourAskDay;
            if (kind == PlanKind.Business)
            {
                person.TourAskDay = SocialLife.Day;
            }
            // Somebody close may ring; a text is answered by calling them.
            if (person.Closeness >= 40 && Random.value < 0.3f && StartRing(person, real))
            {
                return;
            }
            int apart = SocialDateRules.ApartDays(SocialLife.Day, person.LastContactDay, person.LastOutingDay, person.MetDay);   // read before this contact is noted
            if (!SocialLife.SendText(person, def.InviteFor(apart), SocialLife.Data(person)))
            {
                offer.Clear();
                person.TourAskDay = askedBefore;   // (never heard: not an ask)
            }
        }

        // Whether this person may ask to be shown round the player's business today: there is one, theirs long enough for word
        // of it to have got round, and they have neither been shown round nor asked lately.
        private static bool MayAskTour(SocialPerson person)
        {
            int held = SocialPlaces.BusinessHeldDays(SocialLife.Day);
            bool may = SocialAskRules.MayAskTour(held >= 0, held, person.TourAskDay, person.TourDay, SocialLife.Day);
            if (Meta.Dev.Verbose && person.Wants == PlanKind.Business)
            {
                Logger?.Info("Social check (the tour): " + person.Name + " would like the tour; the player " + (held < 0 ? "has no business" : "has had a business for " + held + " day(s)")
                             + ", they last asked on day " + person.TourAskDay + " and were shown round on day " + person.TourDay + " (0: never); "
                             + (may ? "they ask for it" : "they ask for a coffee instead") + ": PASS");
            }
            return may;
        }

        // Money or help moving only of a friend. which: 0 a lift, 1 a loan, 2 a move, -1 at random.
        private void AskFavour(SocialPerson person, float real, int which)
        {
            bool friend = person.Stage >= SocialStage.Friend;
            bool canCarry = ClipLibrary.Has("carry_box_hold") && PropLibrary.Ready;
            int kind = which >= 0 ? which : Random.Range(0, friend ? 3 : 1);
            if (kind == 2 && !canCarry)
            {
                kind = 0;
            }
            if (kind == 0 && !LineNeeds.AnyFits(SocialCatalogue.TextLiftAsk))
            {
                // A lift is asked only of somebody with a car (Core/LineNeeds); a friend asks for something else, anyone else nothing.
                if (!friend)
                {
                    return;
                }
                kind = canCarry && Random.value < 0.5f ? 2 : 1;
            }
            SocialOffer offer = SocialState.Offer;
            offer.Person = person.Index;
            offer.Expires = SocialLife.Now + 6f * 60f;
            offer.Amount = 0;
            string[] text;
            if (kind == 1)
            {
                float money = SaveGameManager.Current != null ? SaveGameManager.Current.Money : 0f;
                offer.Kind = SocialOffer.Loan;
                // The money is read to a billion: past an int a cast is no number (Core/WholeMoney).
                offer.Amount = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(money, 1e9f) * 0.02f / 10f) * 10, Prices.At(40), Prices.At(400));
                offer.Expires = SocialLife.Now + 24f * 60f;
                text = SocialCatalogue.TextLoanAsk;
            }
            else if (kind == 2)
            {
                offer.Kind = (int)PlanKind.Moving;
                offer.Expires = SocialLife.Now + 24f * 60f;
                text = SocialCatalogue.TextMovingAsk;
            }
            else
            {
                offer.Kind = (int)PlanKind.Lift;
                text = SocialCatalogue.TextLiftAsk;
            }
            if (Random.value < 0.4f && StartRing(person, real))
            {
                return;
            }
            Dictionary<string, string> data = SocialLife.Data(person, "amount", SocialLife.Money(offer.Amount));
            if (!SocialLife.SendText(person, SocialLines.Pick(text), data, which >= 0))
            {
                offer.Clear();
            }
        }

        private void Daily(int day)
        {
            int perYear = SocialPlaces.DaysPerYear;
            int today = (Mathf.Max(1, day) - 1) % perYear + 1;
            int yesterday = (Mathf.Max(2, day) - 2) % perYear + 1;
            SocialState.Day = day;
            SocialPerson mom = SocialState.ByOrigin(SocialOrigin.Family);
            bool reminded = false;
            bool business = SocialPlaces.BusinessHeldDays(day) >= 0;   // nobody wishes for the tour of a business that is not there
            ISocialLaw law = SocialLinks.Law;
            int bar = CircleBar();
            int tierToday = SocialPassionRules.TierOf(SaveGameManager.Current != null ? SaveGameManager.Current.Money : 0f);
            for (int i = 0; i < SocialState.Count; i++)
            {
                SocialPerson p = SocialState.Get(i);
                if (p == null || !p.Met)
                {
                    continue;
                }
                if (p.AfterDay > 0 && day > p.AfterDay + 1)
                {
                    p.AfterDay = 0;   // (an outing nobody could text about the day after: let go)
                }
                DailyPassion(p, day, tierToday);
                // Mostly fine, now and then rough or grand; a birthday is a good day.
                float roll = Random.value;
                p.Mood = roll < 0.08f ? -2 : roll < 0.25f ? -1 : roll < 0.65f ? 0 : roll < 0.9f ? 1 : 2;
                if (p.Birthday == today)
                {
                    p.Mood = 2;
                }
                if (day - p.WantsDay >= 3)
                {
                    PlanKind wants = p.Wants;
                    float best = 0f;
                    for (int k = 0; k <= (int)PlanKind.Business; k++)
                    {
                        var kind = (PlanKind)k;
                        if (kind == p.Wants || p.Stage < SocialCatalogue.Outing(kind).Needs || !SocialAskRules.MayWish(k, business))
                        {
                            continue;
                        }
                        float score = SocialRules.Liking(p, kind) * Random.Range(0.6f, 1.4f);
                        if (score > best)
                        {
                            best = score;
                            wants = kind;
                        }
                    }
                    p.Wants = wants;
                    p.WantsDay = day;
                }

                if (Settings.SocialRelationships)
                {
                    if (SocialRules.Decay(p, day))
                    {
                        SocialLife.Restage(p);
                    }
                    if (!p.Drifted && !p.IsFamily && p.Stage == SocialStage.Acquaintance && p.Familiarity < SocialRules.DriftFamiliarity && day - p.LastContactDay > 10)
                    {
                        bool told = SocialRules.InCircle(p, day, bar);   // somebody the player hardly knew goes without a notice
                        p.Drifted = true;
                        if (told)
                        {
                            SocialLife.Toast(NotificationType.Info, "reallife_social_drifted", SocialLife.Data(p), 9f);
                        }
                        Logger?.Info("Social: " + p.Name + " has drifted away" + (told ? "." : ", quietly (not one of the closest)."));
                    }
                    else if (!p.Drifted && p.Stage >= SocialStage.Friend && day - p.LastContactDay == SocialRules.Grace(p) + 2)
                    {
                        SocialLife.SendText(p, SocialLines.Pick(SocialCatalogue.TextDrift), SocialLife.Data(p));
                    }
                    if (p.Birthday == yesterday && day > 1 && p.MetDay < day - 1 && p.Stage >= SocialStage.Friend && p.BirthdayYear != (day - 2) / perYear)
                    {
                        p.BirthdayYear = (day - 2) / perYear;
                        SocialLife.Change(p, 0f, SocialRules.BirthdayMissed, 0f);
                        SocialLife.SendText(p, SocialLines.Pick(SocialCatalogue.TextBirthdayMissed), SocialLife.Data(p));
                    }
                    if (p.Debt > 0 && day - p.DebtDay > SocialRules.RepayDays)
                    {
                        p.DebtDay = day;
                        SocialLife.Remember(p, MemoryCode.NotRepaid);
                        SocialLife.Change(p, 0f, -2f, SocialRules.NotRepaidTrust);
                        SocialLife.SendText(p, SocialLines.Pick(SocialCatalogue.TextDebt), SocialLife.Data(p, "amount", SocialLife.Money(p.Debt)), true, true);
                    }
                    // People who like things done properly think less of somebody with a record, until it is lived down.
                    if (law != null && law.HasRecord && law.Reputation < 60 && (p.Has(SocialTrait.Punctual) || p.Has(SocialTrait.Careful) || p.Has(SocialTrait.Reliable)))
                    {
                        SocialLife.Change(p, 0f, 0f, -0.3f);
                    }
                }

                LoanStep loanStep = SocialRules.Loan(p.Loan, p.LoanDue, day);
                if (loanStep == LoanStep.Due)
                {
                    bool repays = p.Has(SocialTrait.Reliable) || p.Remembers(MemoryCode.NotRepaid) == false && Random.value < (p.Has(SocialTrait.Flaky) ? 0.55f : 0.9f);
                    if (repays)
                    {
                        Dictionary<string, string> data = SocialLife.Data(p, "amount", SocialLife.Money(p.Loan));
                        SocialLife.Give(p.Loan, "reallife_transaction_social_loan_back");
                        SocialLife.SendText(p, SocialLines.Pick(SocialCatalogue.TextLoanBack), data, true, true);
                        p.Loan = 0;
                    }
                    else
                    {
                        // An excuse and a few more days; at their end they pay or it is written off (below).
                        Dictionary<string, string> data = SocialLife.Data(p, "amount", SocialLife.Money(p.Loan));
                        SocialLife.SendText(p, SocialLines.Pick(SocialCatalogue.TextLoanExcuse), data, true, true);
                        p.LoanDue = SocialRules.GraceUntil(day);
                    }
                }
                else if (loanStep == LoanStep.GraceOver)
                {
                    bool repays = !p.Has(SocialTrait.Flaky) || Random.value < 0.5f;
                    Dictionary<string, string> data = SocialLife.Data(p, "amount", SocialLife.Money(p.Loan));
                    if (repays)
                    {
                        SocialLife.Give(p.Loan, "reallife_transaction_social_loan_back");
                        SocialLife.SendText(p, SocialLines.Pick(SocialCatalogue.TextLoanBack), data, true, true);
                    }
                    else
                    {
                        SocialLife.Remember(p, MemoryCode.NotRepaid);
                        SocialLife.Toast(NotificationType.Warning, "reallife_social_loan_written_off", data, 9f);
                    }
                    p.Loan = 0;
                }

                // Their birthday today (they say so), or a friend's tomorrow (Mom says so).
                if (Settings.SocialContact && p.Birthday == today && p.BirthdayYear != (day - 1) / perYear && SocialRules.InCircle(p, day, bar))
                {
                    SocialLife.SendText(p, SocialLines.Pick(SocialCatalogue.TextBirthdayOwn), SocialLife.Data(p), true);
                }
                else if (Settings.SocialContact && !reminded && mom != null && p != mom && p.Stage >= SocialStage.Friend && p.Birthday == today % perYear + 1)
                {
                    reminded = true;
                    SocialLife.SendText(mom, SocialLines.Pick(SocialCatalogue.TextBirthdayMom), SocialLife.Data(p));
                }
                if (p.MovedIn)
                {
                    ModState.AddModifier(ModState.Family, 24);
                }
            }

            float money = SaveGameManager.Current != null ? SaveGameManager.Current.Money : 0f;
            int tier = 0;
            while (tier < WealthTiers.Length && money >= WealthTiers[tier])
            {
                tier++;
            }
            if (tier > SocialState.WealthTier && Settings.SocialContact)
            {
                SocialPerson who = Contactor(SocialLife.Hour);
                if (who != null && who.Stage >= SocialStage.Friend)
                {
                    bool sour = who.Has(SocialTrait.Envious);
                    if (SocialLife.SendText(who, SocialLines.Pick(sour ? SocialCatalogue.TextRichSour : SocialCatalogue.TextRichKind), SocialLife.Data(who)))
                    {
                        SocialLife.Change(who, 0f, sour ? -1f : 1f, 0f);
                    }
                }
            }
            SocialState.WealthTier = tier;
            try
            {
                SocialLinks.DayDone?.Invoke();
            }
            catch (System.Exception e)
            {
                Logger?.Error(e);   // the round stands whatever the networking life made of it
            }
        }
    }
}

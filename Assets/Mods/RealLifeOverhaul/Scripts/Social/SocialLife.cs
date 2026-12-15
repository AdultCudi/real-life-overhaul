using System;
using System.Collections.Generic;
using BAModAPI;
using BigAmbitions.DayNightCycle;
using Entities;
using Extensions;
using Helpers;
using Localizor;
using UI.Notification;
using UnityEngine;
using Random = UnityEngine.Random;

namespace RealLifeOverhaul
{
    /// <summary>What the Law feature tells the social life, through <see cref="SocialLinks.Law"/>.</summary>
    public interface ISocialLaw
    {
        bool HasRecord { get; }

        /// <summary>The player's standing, 0 (notorious) to 100 (spotless).</summary>
        int Reputation { get; }
    }

    /// <summary>What the Home and health feature is told, through <see cref="SocialLinks.Wellbeing"/>.</summary>
    public interface ISocialWellbeing
    {
        /// <summary>Stress down (negative) or up, in that feature's units of 0 to 100.</summary>
        void Stress(float change);

        void Ate();

        /// <summary>The player's fitness, 0 to 100; -1 when it is not known (home life or the fitness option is off): a passion then reads nothing of it.</summary>
        int FitnessLevel { get; }

        /// <summary>How the player's meals have been lately: 0 poor, 1 fair, 2 good; -1 when not known.</summary>
        int DietBand { get; }
    }

    /// <summary>Fills in what a neighbouring feature knows of the player (<see cref="SocialLinks.FillFacts"/>).</summary>
    public delegate void SocialFactsFill(ref SocialFacts facts);

    /// <summary>The social life's neighbours, set by Wiring. Each is null while nobody fills it in, and is then not asked.</summary>
    public static class SocialLinks
    {
        public static ISocialLaw Law;
        public static ISocialWellbeing Wellbeing;

        /// <summary>Who the player is with has changed: for the family life.</summary>
        public static Action PartnerChanged;

        /// <summary>An outing went to its end, with whom and what it was: for Flare.</summary>
        public static Action<SocialPerson, PlanKind> OutingDone;

        /// <summary>RLO Texts: true when it holds a text for the model's words, to send it itself through the last argument.</summary>
        public static Func<SocialPerson, string, Dictionary<string, string>, Action<string, Dictionary<string, string>>, bool> HoldText;

        /// <summary>
        /// Leisure's sights: how many are known (none before they are found, or with Leisure off), and whether a point is at a pleasant one.
        /// Null without Leisure: a walk is then set anywhere.
        /// </summary>
        public static Func<int> SightCount;
        public static Func<Vector3, bool> NearSight;

        /// <summary>RLO Texts: the player walks up to somebody they meet (who, the outing, the place, minutes late).</summary>
        public static Action<SocialPerson, PlanKind, string, int> GuessGreeting;

        /// <summary>RLO Texts: the greeting guessed, taken at the click; null for the written line.</summary>
        public static Func<SocialPerson, string> TakeGreeting;

        /// <summary>RLO Texts: null when it can answer a person's call in their own words now (a call's composer); otherwise why not.</summary>
        public static Func<SocialPerson, string> ComposerWhyNot;

        /// <summary>RLO Texts: the player's typed words as they may be shown and sent (TextCheck.Typed); null for nothing left.</summary>
        public static Func<string, string> CleanTyped;

        /// <summary>RLO Texts: asks for a person's answer to the player's typed words on a call (see <see cref="SocialAnswerAsk"/>).</summary>
        public static SocialAnswerAsk AnswerTyped;

        /// <summary>Roommates: whether the person in this slot lives with the player, or is asked to move in. They stay while so.</summary>
        public static Func<int, bool> LivesWith;

        /// <summary>Flare: whether the person in this slot is one of its influencers, whose account Flare keeps. They stay while so.</summary>
        public static Func<int, bool> OnFlare;

        /// <summary>Flare: the player lost touch with the person in this slot; its posts, tags and follows let them go, before somebody new takes the slot.</summary>
        public static Action<int> FlareForget;

        /// <summary>RLO Texts: the player lost touch with the person in this slot; what they remembered of the player goes with them.</summary>
        public static Action<int> TextsForget;

        /// <summary>The networking life: the player lost touch with the person in this slot; the position they held goes with them.</summary>
        public static Action<int> NetworkForget;

        /// <summary>Parties: the player lost touch with the person in this slot; their invitations and what parties gave them go with them.</summary>
        public static Action<int> PartiesForget;

        /// <summary>Wealth: the player lost touch with the person in this slot; the gifts, the paid plans and the night they knew of go with them.</summary>
        public static Action<int> WealthForget;

        /// <summary>The networking life: somebody has just been met, and who brought them along (null for nobody).</summary>
        public static Action<SocialPerson, SocialPerson> Met;

        /// <summary>The networking life: the day's round is done, so a favour that is ready may be texted about.</summary>
        public static Action DayDone;

        /// <summary>
        /// The networking life: what is said of the work of somebody about to be met, brought by the second (or nobody), by
        /// the one who brought them (true) or by themselves (false); null when there is nothing to say.
        /// </summary>
        public static Func<SocialPerson, SocialPerson, bool, string> Position;

        /// <summary>
        /// What other features say of the player when an outing is judged by a person's passion (SocialPassionRules): fitness and diet from
        /// Home, net worth from the books, what was given to charity this month from Giving, and whether a work uniform is on. Filled in by
        /// Wiring/TraitLinks, asked once an outing; null while nobody fills it, and then those facts are not known.
        /// </summary>
        public static SocialFactsFill FillFacts;

        /// <summary>
        /// Law, Standing and Flare: what the city could have heard of the player, read when somebody is met (SocialImpression). Null while nobody
        /// fills it in: a newcomer's, which moves nothing.
        /// </summary>
        public static Func<SocialRepute> Repute;

        public const string WordsKey = SocialFollowRules.WordsKey;   // RLO Texts' line for a model's words: "{text}"
    }

    /// <summary>
    /// Asks RLO Texts for a person's answer to the call's last lines, the player's typed words last. True: <paramref name="done"/>
    /// comes once, later, on the game's thread, with the words (or null) and how they came (or why not); false: not asked, and why.
    /// </summary>
    public delegate bool SocialAnswerAsk(SocialPerson person, IReadOnlyList<SocialCallLine> lines, Func<bool> wanted, Action<string, string> done, out string why);

    /// <summary>What happens between the player and a person, with its effects in the game. The phone, scenes and director go through here.</summary>
    public static class SocialLife
    {
        public const int QuietFrom = 22;   // hour from which no text is sent...
        public const int QuietTo = 8;      // ...until this one

        public static IModLogger Logger;

        public static int Day => TimeHelper.CurrentDay;
        public static int Hour => TimeHelper.CurrentHour;
        public static float Now => TimeHelper.NowInMinutes();
        public static bool Weekend(int day)
        {
            DayOfWeekOrdered weekday = TimeHelper.GetDayOfWeek(Mathf.Max(1, day));
            return weekday == DayOfWeekOrdered.Saturday || weekday == DayOfWeekOrdered.Sunday;
        }

        /// <summary>
        /// Who the player is interested in (<see cref="RomanceRules"/>): the option of that name. Asking it also hands the rules the two age
        /// options (<see cref="ApplyWindow"/>), because everything that judges somebody's age asks for the wish beside the player's age, so
        /// a value moved by a preset or a reset is never stale. A few field reads.
        /// </summary>
        public static int Interest
        {
            get
            {
                ApplyWindow();
                return Settings.FamilyInterest;
            }
        }

        /// <summary>
        /// The options "Partners younger than you, at most" and "Partners older than you, at most" given to <see cref="RomanceRules"/>, which keeps each
        /// between 2 and 25 years, and the pace of a relationship ("Days a stage of a relationship takes, at most") given to <see cref="SocialRules"/>.
        /// </summary>
        public static void ApplyWindow()
        {
            RomanceRules.Window(Settings.RomanceYounger, Settings.RomanceOlder);
            SocialRules.StagePace(Settings.RomanceStageDays);
        }

        /// <summary>
        /// The played character's age in whole years, as the game counts it; 0 when the game does not say, which rules nobody out
        /// for their age. A few field reads, asked on a press or when a page is drawn, never per frame.
        /// </summary>
        public static int PlayerYears()
        {
            try
            {
                CharacterData data = PlayerHelper.CharacterData;
                return data != null ? TimeHelper.GetYearsByDays(data.ageInDays) : 0;
            }
            catch (Exception)
            {
                return 0;   // the city is not up yet, or the game has no player to ask
            }
        }

        /// <summary>Whether a romance with them is possible for the player now (<see cref="SocialRules.Romantic"/>, at their age and wish).</summary>
        public static bool Romantic(SocialPerson person)
        {
            return person != null && person.Compatible && SocialRules.Romantic(person, Interest, PlayerYears(), Day, SocialPlaces.DaysPerYear);
        }

        public static string T(string key)
        {
            return JobKeys.Fill(key.GetLocalization());
        }

        /// <summary>A line with its placeholders filled in. Builds a string: for when something changes, never per frame.</summary>
        public static string T(string key, Dictionary<string, string> data)
        {
            return Filled(JobKeys.Fill(key.GetLocalization()), data);
        }

        /// <summary>A prompt's words without the leading "{key}" and its colon in the language's own form, which the game's panel writes on its button.</summary>
        public static string Say(string key, Dictionary<string, string> data)
        {
            return Capital(Filled(PromptWords.WithoutKey(key.GetLocalization()), data));
        }

        private static string Filled(string text, Dictionary<string, string> data)
        {
            if (data != null && text.IndexOf('{') >= 0)
            {
                foreach (KeyValuePair<string, string> pair in data)
                {
                    text = text.Replace("{" + pair.Key + "}", pair.Value ?? string.Empty);
                }
            }
            return text;
        }

        public static string First(SocialPerson person)
        {
            int space = person.Name.IndexOf(' ');
            return space > 0 ? person.Name.Substring(0, space) : person.Name;
        }

        /// <summary>{name}, {first}, {job}, {district}: a new dictionary each time, as the game keeps what it is given.</summary>
        public static Dictionary<string, string> Data(SocialPerson person)
        {
            return new Dictionary<string, string>(8)
            {
                { "name", person.Name },
                { "first", First(person) },
                { "job", SocialCatalogue.Jobs[Mathf.Clamp(person.Job, 0, SocialCatalogue.Jobs.Length - 1)].GetLocalization() },
                { "district", SocialPlaces.District(person.District) }
            };
        }

        /// <summary>A person's values with the plan's for RLO Texts' card, each with "t_" before it so that no written line uses them.</summary>
        public static Dictionary<string, string> PlanData(SocialPerson person, SocialPlan plan, float waited)
        {
            Dictionary<string, string> data = Data(person);
            int minute = Mathf.FloorToInt(plan.Time) % 1440;
            data["t_place"] = plan.Place ?? string.Empty;
            data["t_time"] = (minute / 60).ToString("00") + ":" + (minute % 60).ToString("00");
            data["t_kind"] = plan.Kind.ToString();
            if (waited > 0f)
            {
                data["t_waited"] = (Mathf.RoundToInt(waited / 5f) * 5).ToString();
            }
            return data;
        }

        public static Dictionary<string, string> Data(SocialPerson person, string name, string value)
        {
            Dictionary<string, string> data = Data(person);
            data[name] = value ?? string.Empty;
            return data;
        }

        /// <summary>For a title made from words written small ("coffee with Dana").</summary>
        public static string Capital(string text)
        {
            return string.IsNullOrEmpty(text) || !char.IsLower(text[0]) ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);
        }

        public static string Money(float amount)
        {
            return amount.ToCurrencyFormat();
        }

        /// <summary>A time as it is said: "15:00" today, "tomorrow 10:00", else the weekday.</summary>
        public static string Clock(float minutes)
        {
            var stamp = new Timestamp(minutes);
            string time = stamp.Hour.GetFormattedTime(0f, true);
            int days = stamp.Day - Day;
            if (days <= 0)
            {
                return time;
            }
            return days == 1
                ? T("reallife_social_time_tomorrow").Replace("{time}", time)
                : TimeHelper.GetDayOfWeek(stamp.Day).GetLocalization() + " " + time;
        }

        public static string StageName(SocialPerson person)
        {
            if (person.IsFamily)
            {
                return T(SocialCatalogue.StageFamily);
            }
            if (person.Drifted)
            {
                return T(SocialCatalogue.StageDrifted);
            }
            string stage = T(SocialCatalogue.StageNames[(int)person.Stage]);
            return person.MovedIn ? stage + T(SocialCatalogue.StageLivesWith) : stage;
        }

        public static string MoodName(SocialPerson person)
        {
            return T(SocialCatalogue.MoodNames[Mathf.Clamp(person.Mood + 2, 0, 4)]);
        }

        /// <summary>The last thing they said, kept for the People page.</summary>
        public static void Said(SocialPerson person, string key, Dictionary<string, string> data)
        {
            if (person != null && key != null)
            {
                person.LastSaid = T(key, data);
            }
        }

        public static void Toast(NotificationType type, string key, Dictionary<string, string> data, float seconds = 8f)
        {
            Notifications.Show(type, key, data, seconds);
        }

        /// <summary>A notice that does something when clicked (a guarded action, made once); never kept in the save.</summary>
        public static void Toast(NotificationType type, string key, Dictionary<string, string> data, float seconds, Action onClick)
        {
            Notifications.Show(type, key, data, seconds, null, onClick, true, false);
        }

        /// <summary>A word was had: neglect counts from today, and somebody who had drifted is back.</summary>
        public static void Contacted(SocialPerson person)
        {
            person.LastContactDay = Day;
            if (person.Drifted)
            {
                person.Drifted = false;
                Logger?.Info("Social: " + person.Name + " is back in touch.");
            }
        }

        /// <summary>
        /// A figure as the relationships option lets it stand: frozen, nothing is lost and what is earned is still earned. Code that
        /// changes figures through SocialRules.Change, to skip Restage, passes them through here, or the freeze does not reach it.
        /// </summary>
        public static float Kept(float amount)
        {
            return !Settings.SocialRelationships && amount < 0f ? 0f : amount;
        }

        public static void Change(SocialPerson person, float familiarity, float affection, float trust)
        {
            SocialRules.Change(person, Kept(familiarity), Kept(affection), Kept(trust));
            Restage(person);
        }

        public static void Remember(SocialPerson person, MemoryCode code)
        {
            person.Remember(code, Day);
        }

        /// <summary>
        /// A quarrel mended: the stood-up, rude or unrepaid-loan memories of the last <paramref name="days"/> days are taken off, so the person no longer keeps away for them (a
        /// party's quarrel check reads the same memories). A break-up is not a quarrel a gift mends and stays.
        /// </summary>
        public static void Forgive(SocialPerson person, int day, int days)
        {
            for (int i = person.Memories.Count - 1; i >= 0; i--)
            {
                MemoryCode code = person.Memories[i].Code;
                if ((code == MemoryCode.StoodUp || code == MemoryCode.Rude || code == MemoryCode.NotRepaid) && day - person.Memories[i].Day <= days)
                {
                    person.Memories.RemoveAt(i);
                }
            }
        }

        public static void Restage(SocialPerson person)
        {
            if (!person.Met)
            {
                return;
            }
            if (SocialRules.BrokenUp(person))
            {
                BreakUp(person);
                return;
            }
            SocialStage earned = SocialRules.Earned(person, Day);
            if (earned == person.Stage)
            {
                return;
            }
            bool up = earned > person.Stage;
            person.Stage = earned;
            person.StageDay = Day;
            Dictionary<string, string> data = Data(person, "stage", StageName(person));
            Toast(up ? NotificationType.Success : NotificationType.Warning, up ? "reallife_social_stage_up" : "reallife_social_stage_down", data, 10f);
            if (up)
            {
                ModState.AddModifier(ModState.Social);
            }
            Logger?.Info("Social: " + person.Name + " is now " + earned + " (familiarity " + person.Familiarity.ToString("F0") + ", affection "
                         + person.Affection.ToString("F0") + ", trust " + person.Trust.ToString("F0") + ", shared " + person.Shared + ").");
        }

        /// <summary>A stage asked for and agreed to (dating, partner) rather than earned by the figures.</summary>
        public static void SetStage(SocialPerson person, SocialStage stage)
        {
            person.Stage = stage;
            person.StageDay = Day;
            person.Dates = 0;
            Toast(NotificationType.Success, "reallife_social_stage_up", Data(person, "stage", StageName(person)), 10f);
            ModState.AddModifier(ModState.MoodUpBig);
            Logger?.Info("Social: " + person.Name + " is now " + stage + ".");
            TellPartnerChanged();
        }

        private static void TellPartnerChanged()
        {
            try
            {
                SocialLinks.PartnerChanged?.Invoke();
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        public static void BreakUp(SocialPerson person)
        {
            if (!person.Together)
            {
                return;
            }
            person.Stage = SocialStage.Acquaintance;
            person.StageDay = Day;
            person.MovedIn = false;
            person.Dates = 0;
            Remember(person, MemoryCode.BreakUp);
            SendText(person, SocialLines.Pick(SocialCatalogue.TextBreakUp), Data(person), true, true);
            Toast(NotificationType.Error, "reallife_social_broke_up", Data(person), 12f);
            ModState.AddModifier(ModState.MoodDownBig);
            TellPartnerChanged();
            LoveHooks.Changed();
            if (SocialState.Plan.Active && SocialState.Plan.Person == person.Index)
            {
                SocialState.Plan.Clear();
            }
            Logger?.Info("Social: " + person.Name + " ended it (affection " + person.Affection.ToString("F0") + ", trust " + person.Trust.ToString("F0") + ").");
        }

        /// <summary>
        /// Numbers swapped: an acquaintance from now, in the phone. <paramref name="by"/>: who brought them along, or null. <paramref name="standing"/>: the
        /// answers right at the quiz their friends gave the player, for the first standing it earns (-1 when there was none). Every way of meeting comes
        /// through here, so the first figures and the first impression (<see cref="SocialImpression"/>) are one rule for all of them.
        /// </summary>
        public static void Meet(SocialPerson person, bool warm, SocialPerson by = null, int standing = -1)
        {
            if (person.Met)
            {
                return;
            }
            person.Met = true;
            person.MetDay = Day;
            person.Stage = SocialStage.Acquaintance;
            person.StageDay = Day;
            int impression = FirstImpression();
            SocialImpression.Start(warm, person.Origin, impression, standing, out float familiarity, out float affection, out float trust);
            person.Familiarity = familiarity;
            person.Affection = affection;
            person.Trust = trust;
            person.InterestSeed = person.Seed;   // their things are theirs from here, whatever look they are given later
            person.LastContactDay = Day;
            Remember(person, MemoryCode.Met);
            SocialState.LastMeetDay = Day;
            SocialPhone.Add(person, true);
            Toast(NotificationType.Success, "reallife_social_met", Data(person), 10f);
            if (impression != 0)
            {
                Dictionary<string, string> data = Data(person, "trust", (impression > 0 ? "+" : string.Empty) + impression);
                Toast(NotificationType.Info, SocialFollowRules.Line(impression > 0 ? SocialInterests.NameGood : SocialInterests.NameBad, Day, person.Seed), data, 9f);
            }
            ModState.AddModifier(ModState.Social);
            Logger?.Info("Social: met " + person.Name + " (" + person.Origin + "), traits " + person.Traits
                         + (impression != 0 ? ", first impression " + (impression > 0 ? "+" : string.Empty) + impression + " trust" : string.Empty)
                         + (Romantic(person) ? ", a romance is possible" : person.Compatible ? ", open to a romance but not with this player (their sex or age)" : string.Empty) + ".");
            try
            {
                SocialLinks.Met?.Invoke(person, by);
            }
            catch (Exception e)
            {
                Logger?.Error(e);   // the meeting stands whatever the networking life made of it
            }
        }

        /// <summary>
        /// The trust points a person newly met starts with for what they could have heard of the player (<see cref="SocialImpression.Of"/>), 0 with
        /// 'First impressions follow your name' off or with nothing to ask. Read once, when somebody is met.
        /// </summary>
        public static int FirstImpression()
        {
            if (!Settings.FirstImpressions || SocialLinks.Repute == null)
            {
                return 0;
            }
            try
            {
                SocialRepute repute = SocialLinks.Repute();
                return SocialImpression.Of(in repute);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                return 0;
            }
        }

        public static bool CanAfford(int amount)
        {
            return SaveGameManager.Current != null && SaveGameManager.Current.Money >= amount;
        }

        /// <summary>Through the game's own transaction. False, and nothing taken, if the player has not got it.</summary>
        public static bool Pay(int amount, string transactionKey)
        {
            if (amount <= 0)
            {
                return true;
            }
            if (!CanAfford(amount))
            {
                return false;
            }
            return RealLifeOverhaul.Economy.BizBooks.Book(-amount, new TransactionInfo(transactionKey), null, null, force: false, showNotification: false);
        }

        public static void Give(int amount, string transactionKey)
        {
            if (amount > 0)
            {
                RealLifeOverhaul.Economy.BizBooks.Book(amount, new TransactionInfo(transactionKey), null, null, force: true);
            }
        }

        /// <summary>The switch, the day's cap and the quiet hours.</summary>
        public static bool MayText()
        {
            if (!Settings.Social || !Settings.SocialTexts)
            {
                return false;
            }
            int hour = Hour;
            if (hour >= QuietFrom || hour < QuietTo)
            {
                return false;
            }
            NewTextDay();
            return SocialState.TextsToday < Mathf.Clamp(Settings.SocialTextsMax, 1, 6);
        }

        private static void NewTextDay()
        {
            if (SocialState.TextsDay != Day)
            {
                SocialState.TextsDay = Day;
                SocialState.TextsToday = 0;
            }
        }

        /// <summary>
        /// Refused by <see cref="MayText"/> and once they texted today, unless <paramref name="must"/>; with texts off, a notification.
        /// Mom's own are also held to <see cref="MomContact"/> (her option, and one contact a day from every feature) unless
        /// <paramref name="reply"/>: a text that answers what the player did or agreed to (a plan, a favour, a loan) is never held back.
        /// </summary>
        public static bool SendText(SocialPerson person, string key, Dictionary<string, string> data, bool must = false, bool reply = false)
        {
            if (person == null || key == null || !person.Met || !SocialState.Loaded)
            {
                return false;
            }
            bool momStarts = person.IsFamily && !reply;
            if (momStarts && !MomContact.MayOn(Day))
            {
                return false;
            }
            try
            {
                // Nobody sends the line they sent last: another of its pool goes instead, or nothing (SocialAskRules.Next).
                key = SocialLines.After(person.LastLine, key, must);
                if (key == null)
                {
                    return false;
                }
                if (must && (!Settings.Social || !Settings.SocialTexts))
                {
                    person.LastLine = key;
                    if (momStarts)
                    {
                        MomContact.Note(Day);
                    }
                    Said(person, key, data);
                    Toast(NotificationType.Info, key, data, 10f);
                    return true;
                }
                if (!must && (!MayText() || person.LastTextDay == Day))
                {
                    return false;
                }
                Contact contact = SocialPhone.ContactOf(person);
                if (contact == null)
                {
                    return false;
                }
                if (SocialLinks.HoldText == null || !SocialLinks.HoldText(person, key, data, (k, d) => Deliver(person, contact, k, d, must)))
                {
                    contact.SendMessage(new TextMessage(key, data), notify: true, sendNotificationInstantly: must);
                }
                NewTextDay();
                SocialState.TextsToday++;
                person.LastTextDay = Day;
                person.LastLine = key;
                if (momStarts)
                {
                    MomContact.Note(Day);
                }
                Said(person, key, data);
                return true;
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                return false;
            }
        }

        private static void Deliver(SocialPerson person, Contact contact, string key, Dictionary<string, string> data, bool must)
        {
            try
            {
                contact.SendMessage(new TextMessage(key, data), notify: true, sendNotificationInstantly: must);
                Said(person, key, data);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        /// <summary>Agrees a time and a place. False, with a reason's locale key, if a plan is on already or the place is no use.</summary>
        public static bool MakePlan(SocialPerson person, PlanKind kind, float time, in Venue venue, bool theirIdea, out string reason)
        {
            reason = null;
            SocialPlan plan = SocialState.Plan;
            if (plan.Active)
            {
                reason = "reallife_social_plan_already";
                return false;
            }
            if (!venue.Valid)
            {
                reason = "reallife_social_plan_nowhere";
                return false;
            }
            plan.Clear();
            plan.Person = person.Index;
            plan.Kind = kind;
            plan.Time = time;
            plan.Street = venue.Street;
            plan.Number = venue.Number;
            plan.Place = venue.Name;
            plan.X = venue.Front.x;
            plan.Y = venue.Front.y;
            plan.Z = venue.Front.z;
            plan.TheirIdea = theirIdea;
            plan.Arrives = time + SocialRules.ArrivalOffset(person, Random.value);
            if (kind == PlanKind.Lift || kind == PlanKind.Moving)
            {
                plan.Arrives = Mathf.Min(plan.Arrives, time - 2f);   // it is their errand: they are there
            }
            Contacted(person);
            float offset = plan.Arrives - time;
            Logger?.Info("Social: plan made with " + person.Name + ": " + kind + " at " + venue.Name + ", " + Clock(time) + ", "
                         + (time - Now).ToString("F0") + " min from now (they will get there " + Mathf.Abs(offset).ToString("F0") + " min "
                         + (offset < 0f ? "before" : "after") + " that time).");
            return true;
        }

        /// <summary>A small cost, a bigger one at short notice.</summary>
        public static void CancelByPlayer()
        {
            SocialPlan plan = SocialState.Plan;
            SocialPerson person = SocialState.Get(plan.Person);
            if (!plan.Active || person == null)
            {
                plan.Clear();
                return;
            }
            bool shortNotice = plan.Time - Now < 60f;
            float minds = SocialPassionRules.PlanMinds(person);   // a career focused person moves plans for work too
            Change(person, 0f, (shortNotice ? SocialRules.CancelledAffection : -1f) * minds, (shortNotice ? SocialRules.CancelledTrust : -1f) * minds);
            Logger?.Info("Social: the player called off " + plan.Kind + " with " + person.Name + (shortNotice ? " at short notice." : "."));
            plan.Clear();
        }

        /// <summary>The player never came to the plan.</summary>
        public static void StoodUp()
        {
            SocialPlan plan = SocialState.Plan;
            SocialPerson person = SocialState.Get(plan.Person);
            Dictionary<string, string> data = person != null ? PlanData(person, plan, Mathf.Max(0f, Now - plan.Time)) : null;   // before the plan is cleared
            plan.Clear();
            if (person == null)
            {
                return;
            }
            float weight = (person.Has(SocialTrait.Punctual) ? 1.4f : person.Has(SocialTrait.Late) ? 0.7f : 1f) * SocialPassionRules.PlanMinds(person);
            Change(person, 0f, SocialRules.StoodUpAffection * weight, SocialRules.StoodUpTrust * weight);
            Remember(person, MemoryCode.StoodUp);
            SendText(person, SocialLines.Pick(SocialCatalogue.TextStoodUp), data, true, true);
            ModState.AddModifier(ModState.MoodDown);
            Logger?.Info("Social: the player stood " + person.Name + " up.");
        }

        /// <summary>The next whole hour from a time at which an outing can be agreed with somebody; negative if none within two days (SocialRules.FirstSlot).</summary>
        public static float NextSlot(SocialPerson person, PlanKind kind, float from, bool ignoreWork = false)
        {
            return SocialRules.FirstSlot(person, SocialCatalogue.Outing(kind), from, WeekendOf, ignoreWork);
        }

        private static readonly Func<int, bool> WeekendOf = Weekend;   // (made once: NextSlot allocates nothing)

        /// <summary>
        /// A place and an hour for an outing, found together: their first free hour at which one of the places nearby is open
        /// for the whole outing, trying up to <see cref="SocialRules.OpenTries"/> of their free hours in turn, and another
        /// place nearby when the nearest is shut then. What is put forward is then never shut when they get there, bar what
        /// cannot be known ahead. On a step of a call, never per frame.
        /// </summary>
        public static PlanFind PlaceAndHour(SocialPerson person, PlanKind kind, Vector3 around, float minDistance, float maxDistance, float from,
            out Venue venue, out float time, bool ignoreWork = false)
        {
            venue = default;
            time = NextSlot(person, kind, from, ignoreWork);
            if (time < 0f)
            {
                return PlanFind.NoHour;
            }
            for (int i = 0; i < SocialRules.OpenTries && time >= 0f; i++)
            {
                if (SocialPlaces.Find(kind, around, minDistance, maxDistance, out venue, null, time))
                {
                    return PlanFind.Found;
                }
                if (i == 0 && !SocialPlaces.Find(kind, around, minDistance, maxDistance, out _))
                {
                    return PlanFind.NoPlace;   // (none of the kind at all: no later hour would find one)
                }
                time = NextSlot(person, kind, time + 60f, ignoreWork);
            }
            venue = default;
            time = -1f;
            return PlanFind.Shut;
        }

        /// <summary>Their next free hour from a time at which a place already chosen is open for the whole outing; negative if none (<see cref="PlaceAndHour"/>).</summary>
        public static float NextOpenSlot(SocialPerson person, PlanKind kind, in Venue venue, float from, bool ignoreWork = false)
        {
            float time = NextSlot(person, kind, from, ignoreWork);
            for (int i = 0; i < SocialRules.OpenTries && time >= 0f; i++)
            {
                if (SocialPlaces.OpenFor(venue, kind, time))
                {
                    return time;
                }
                time = NextSlot(person, kind, time + 60f, ignoreWork);
            }
            return -1f;
        }
    }

    /// <summary>What looking for a place and an hour for an outing found (<see cref="SocialLife.PlaceAndHour"/>).</summary>
    public enum PlanFind
    {
        Found,     // a place open for the whole outing, at one of their free hours
        NoPlace,   // no place of the kind nearby at all
        NoHour,    // no free hour of theirs in the days looked at
        Shut       // places nearby, but none open at any of the free hours tried
    }
}

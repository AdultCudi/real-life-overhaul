using System;
using System.Collections.Generic;
using System.Globalization;
using Localizor;
using RealLifeOverhaul.Careers;
using RealLifeOverhaul.DaySeries;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Tech;
using UI.Notification;

namespace RealLifeOverhaul.Ui
{
    using Candidate = RealLifeOverhaul.Careers.Candidate;
    using Contract = RealLifeOverhaul.Careers.Contract;
    using Job = RealLifeOverhaul.Careers.Job;
    using Profession = RealLifeOverhaul.Careers.Profession;

    /// <summary>
    /// Reads the Career app's facts from the careers' own records and carries each button to the director that already owns it, as the old
    /// app did: the same methods, the same refusals as notices, the same questions in the game's own box (GameConfirm). Read when the day
    /// series, the hour or a button moves the generation, or the player's choice changes; nothing a frame. The Show the desk and Show on map
    /// buttons only locate; nothing here starts a shift, as the desk does that.
    /// </summary>
    public sealed partial class CareerLive : IWorkSource
    {
        public static readonly CareerLive Instance = new CareerLive();

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private int _local;
        private int _wanted = -1, _pickId = -1, _pickTab = -1;
        private CareerFacts _facts = new CareerFacts();
        private int _readGeneration = -1, _readTab = -1;
        // by the post's address and by the home the distance is from (never by post number, which a loaded save issues again)
        private readonly Dictionary<long, int> _metres = new Dictionary<long, int>(64);

        private CareerLive() { }

        public static UtilitiesWords Words() => new UtilitiesWords(UiText.Words, v => FinanceText.Money(v), () => Inv);
        private static UtilitiesWords W => Words();

        public string Id => "career";
        public string Title => W.T("reallife_career_app", "Career");
        public UiIcon Icon => UiIcon.Briefcase;
        public bool Across => false;
        public string T(string key, string english) => UiText.Words(key, english);

        public int Generation
        {
            get
            {
                GameInstance save = SaveGameManager.Current;
                return DaySeriesDirector.Generation + _local + GameUi.PhoneApp.OpenCount + (save != null ? save.Day * 24 + save.Hour : 0);   // the app opened is read afresh, not at the next hour
            }
        }

        /// <summary>A notice asked for a tab: the screen shows it the next time it reads.</summary>
        public static void Want(int tab)
        {
            Instance._wanted = tab;
            Instance._local++;
        }

        /// <summary>
        /// A notice or a button of the old app's numbering asked for a tab with a row picked: the tab is mapped by what it is, and the row the pick
        /// names (a profession, a post, an application) is the one the page opens on.
        /// </summary>
        public static void WantOld(int oldTab, string pick)
        {
            int tab = WorkRoutes.CareerTabOfPick(oldTab, pick);
            if (tab < 0)
            {
                return;
            }
            Instance._pickId = Math.Max(WorkRoutes.PickId(pick, "prof:"), Math.Max(WorkRoutes.PickId(pick, "post:"), WorkRoutes.PickId(pick, "app:")));
            Instance._pickTab = tab;
            Want(tab);
        }

        public int TakeWanted()
        {
            int tab = _wanted;
            _wanted = -1;
            return tab;
        }

        // The row a request named, found by its id in the list of the tab it was asked on; taken once.
        private void ApplyPick(WorkView view)
        {
            int id = _pickId, tab = _pickTab;
            _pickId = _pickTab = -1;
            if (id < 0 || tab != view.Tab || !_facts.Ready)
            {
                return;
            }
            WorkTab list = tab == WorkRoutes.Professions ? _facts.Professions : tab == WorkRoutes.Jobs ? _facts.Jobs : tab == WorkRoutes.Applications ? _facts.Applications : null;
            for (int i = 0; list != null && i < list.Rows.Count; i++)
            {
                if (list.Rows[i].Id == id)
                {
                    view.Row = i;
                    return;
                }
            }
        }

        public UiNavEntry[] Nav(WorkView view)
        {
            Read();
            return CareerPages.Nav(_facts, W);
        }

        public WorkPage Page(WorkView view)
        {
            if (view.Tab != _readTab)
            {
                _readTab = view.Tab;
                _readGeneration = -1;   // a tab opened is read afresh, whatever the hour
            }
            Read();
            CareersDirector d = CareersDirector.Instance;
            GameInstance save = SaveGameManager.Current;
            ApplyPick(view);
            if (_facts.Ready && d != null && save != null)
            {
                // the tabs that hold choices the player steps are built for the view
                ChooseBoard(view);
                _facts.Management = ManagementTab(d, view, save.Day);
                _facts.Own = OwnTab(d, d.Work, d.Study, view, save.Day);
                _facts.Cv = CvTab(d, d.Work, d.Study);
            }
            return CareerPages.Build(_facts, view, W);
        }

        // ------------------------------------------------------------------------------------------------- reading

        private void Read()
        {
            int generation = Generation;
            if (_readGeneration == generation)
            {
                return;
            }
            _readGeneration = generation;
            _facts = new CareerFacts();
            CareersDirector d = CareersDirector.Instance;
            GameInstance save = SaveGameManager.Current;
            WorkFile w = d != null ? d.Work : null;
            StudyFile study = d != null ? d.Study : null;
            _facts.Ready = d != null && d.WorkRunning && save != null && w != null && study != null;
            if (!_facts.Ready)
            {
                return;
            }
            UtilitiesWords words = W;
            _facts.Jobs = CareerPages.JobsShell(words);
            _facts.Applications = CareerPages.ApplicationsShell(words);
            _facts.Professions = CareerPages.ProfessionsShell(words);
            _facts.Player = RealLifeOverhaul.Rivals.RivalGame.PlayerName();
            _facts.Day = CareersText.Day(save.Day);
            ReadJob(d, w, save.Day);
            ReadOpenings(d, w, study, save.Day);
            ReadApplications(w, save.Day);
            ReadProfessions(w, study);
            if (CareersGame.InsideType(HiringCatalogue.AgencyType))
            {
                _facts.Jobs.Acts.Add(Act(CareerAct.Register, 0, words.T("reallife_career_button_register", "Register with the recruitment office"), UiButtonKind.Primary, UiIcon.IdBadge));
            }
            if (_facts.Job == null)
            {
                FirstStep(d, w, save.Day);
                BestFor(words);
                NewPlayerFoot(words, study);
            }
        }

        private void ReadJob(CareersDirector d, WorkFile w, int day)
        {
            Job j = w.Job;
            if (j == null)
            {
                if (w.Retired > 0)
                {
                    _facts.Laid = W.T("reallife_career_job_retired", "You have retired.");
                }
                return;
            }
            Profession p = j.Def;
            var cj = new CareerJob
            {
                Title = d.JobTitle(j), Employer = CareersText.Employer(j.Post.Employer), Pay = W.F("reallife_career_row_rate", "{rate} an hour",
                    "rate", CareersText.Rate(Prices.At(j.Pay))),
                Hours = CareersText.Week(p), Months = Math.Max(0, (day - j.Hired) / 30).ToString(Inv) + " " + W.T("reallife_work_months", "months"),
                NextTitle = W.T("reallife_work_next_shift", "Next shift"), NextLine = CareersText.Week(p), Desk = d.DeskToday(j) ?? W.F("reallife_work_desk_short",
                    "Your desk is at {employer}.", "employer", CareersText.Employer(j.Post.Employer)),
                Leaving = j.NoticeEnd > 0,
                ShiftTicks = new[] { UiClock.Hour(p.Hour % 24), UiClock.Hour((p.Hour + p.Hours / 2) % 24), UiClock.Hour((p.Hour + p.Hours) % 24) },
                Progress = j.Due > 0 ? Math.Min(100, j.Worked * 100 / Math.Max(1, j.Due)) : -1
            };
            cj.Status = j.NoticeEnd > 0 ? W.T("reallife_ibox_chip_leaving", "Leaving") : j.Late == 0
                && j.Absent == 0 ? W.T("reallife_work_status_on_time", "On time") : W.T("reallife_work_status_late", "Late shifts");
            cj.StatusTone = j.NoticeEnd > 0 || j.Late > 0 ? UiRole.Warn : UiRole.Ok;
            cj.NextNote = WorkGame.Address(j.Post.Street, j.Post.Number);
            Standing s = d.StandingNow();
            if (s.Measured)
            {
                cj.Punctuality = s.Punctuality;
                cj.Reliability = s.Reliability;
                cj.Teamwork = s.Teamwork;
            }
            cj.Performance = s.Performance;
            for (int r = 0; r < p.Ranks.Length; r++)
            {
                cj.Rungs.Add(new CareerRung { Title = CareersText.Title(p.Id, r), Pay = CareersText.Rate(Prices.At(p.Ranks[r].Pay)),
                    State = r < j.Post.Rank ? 0 : r == j.Post.Rank ? 1 : 2 });
            }
            NextRungNeeds(d, w.Job, cj, p, day);
            int weekMinutes = j.WeekOf == ProRules.WeekOf(day) ? j.WeekMinutes : 0;
            int contract = 0;
            for (int bit = 0; bit < 7; bit++)
            {
                contract += (p.Days >> bit & 1) * p.Hours;
            }
            cj.WeekHours = (weekMinutes / 60).ToString(Inv) + " / " + contract.ToString(Inv);
            cj.WeekPay = CareersText.Cents((long)Prices.At(j.Pay) * weekMinutes / 60);
            StandingFile f = d.Standing;
            if (f != null)
            {
                for (int i = 0; i < f.Shifts.Count; i++)
                {
                    ShiftRecord sr = f.Shifts[i];
                    cj.Shifts.Add(new CareerShift { Day = CareersText.Day(sr.Day), Hours = (sr.Minutes / 60f).ToString("0.#", Inv) + "h",
                        Score = sr.Score, Pay = CareersText.Money(sr.Pay) });
                }
                for (int i = 0; i < f.Peers.Count; i++)
                {
                    Peer c = f.Peers[i];
                    cj.Peers.Add(new CareerPeer { Name = c.Name, Role = CareersText.Title(p.Id, Math.Min(p.Ranks.Length - 1, c.Rank)),
                        Score = c.Score, Team = c.Teamwork, Hue = UiColour.HueOf(c.Name),
                        Tag = c.Role == (int)PeerRole.UpForPost ? W.T("reallife_work_rival_for_post", "Rival for the post")
                            : c.Role == (int)PeerRole.Lead ? W.T("reallife_work_your_lead_chip", "Your lead") : null,
                        Tone = c.Role == (int)PeerRole.UpForPost ? UiRole.Warn : UiRole.Accent });
                    if (c.Role == (int)PeerRole.UpForPost)
                    {
                        cj.RivalName = c.Name;
                        cj.Theirs = Slice(c.Ring, c.Count);
                    }
                }
                cj.Mine = Slice(f.Ring, f.Count);
            }
            cj.CanAsk = day - j.AskDay >= LifeRules.AskGapDays && j.NoticeEnd <= 0;
            cj.AskWhy = cj.CanAsk ? null : W.T("reallife_work_why_rise", "You asked for a rise not long ago.");
            ReadLife(j, w, day, cj);
            ReadJobActs(d, w, cj, day);
            _facts.Job = cj;
        }

        // What the job lets the player see of the working life: the next review, the boss, overtime, burnout and the pension.
        private void ReadLife(Job j, WorkFile w, int day, CareerJob cj)
        {
            UtilitiesWords words = W;
            cj.Life.Add(new KeyValuePair<string, string>(words.T("reallife_career_col_mode", "Worked"), WorkWayWords(words, j.Work)));
            cj.Life.Add(new KeyValuePair<string, string>(words.T("reallife_ibox_next_review", "Next review"), CareersText.Day(j.ReviewDay + LifeRules.ReviewEvery(GameCalendar.DaysPerYear))));
            cj.Life.Add(new KeyValuePair<string, string>(words.T("reallife_ibox_boss", "Boss"), CareersText.Boss((BossKind)j.Boss)));
            cj.Life.Add(new KeyValuePair<string, string>(words.T("reallife_ibox_overtime", "Overtime since the review"), CareersText.Minutes(j.Overtime)));
            cj.Life.Add(new KeyValuePair<string, string>(words.T("reallife_life_sum_pension", "Pension pot"), CareersText.Cents(w.Pension)));
            var file = new List<KeyValuePair<string, string>>(8);
            CareersDirector.Instance?.DutyLines(file);   // an officer's file: arrests, tickets, commendations
            for (int i = 0; i < file.Count; i++)
            {
                cj.Life.Add(new KeyValuePair<string, string>(words.T(file[i].Key, FileWords(file[i].Key)), file[i].Value));
            }
            file.Clear();
            CareersDirector.Instance?.DutyCaseLines(file);   // a detective's open cases, as final words
            for (int i = 0; i < file.Count; i++)
            {
                cj.Life.Add(file[i]);
            }
            cj.Burnout = Math.Max(0, Math.Min(100, j.Burnout / 10));
        }

        // The officer's file's labels in English, for the words the locale has not got yet.
        private static string FileWords(string key)
        {
            switch (key)
            {
                case "reallife_police_file_arrests": return "Arrests";
                case "reallife_police_file_tickets": return "Tickets written";
                case "reallife_police_file_commendations": return "Commendations";
                case "reallife_police_file_aid": return "First aid given";
                case "reallife_police_file_hurt": return "Injuries on duty";
                case "reallife_police_file_backed_off": return "Backed off";
                case "reallife_police_file_struck": return "People hit by your vehicle on duty";
                case "reallife_police_file_weight": return "Review points from commendations and hits";
                default: return "Shift rating";
            }
        }

        // What the next rung asks, from the profession's own ranks: the days at this one, the skills, a qualification and a review's rating.
        private void NextRungNeeds(CareersDirector d, Job job, CareerJob cj, Profession p, int day)
        {
            int next = job.Post.Rank + 1;
            if (next >= p.Ranks.Length)
            {
                return;
            }
            ProRank r = p.Ranks[next];
            cj.NextRung = CareersText.Title(p.Id, next);
            int need = LifeRules.Paced(r.Days, GameCalendar.DaysPerYear), had = day - job.RankDay;
            cj.Needs.Add(new CareerNeed { Words = W.F("reallife_work_need_days", "{n} days in this role", "n", need.ToString(Inv)),
                Met = had >= need, Have = W.F("reallife_work_you_have", "you have {n}", "n", Math.Max(0, had).ToString(Inv)) });
            int points = ProRules.Points(d.Study, p, next), asked = ProRules.Need(d.Study, p, next);
            cj.Needs.Add(new CareerNeed { Words = W.F("reallife_work_need_skill_points", "Skills at {n} points", "n", asked.ToString(Inv)),
                Met = points >= asked, Have = W.F("reallife_work_you_have", "you have {n}", "n", points.ToString(Inv)) });
            if (r.Quals.Length > 0)
            {
                bool held = false;
                for (int i = 0; i < r.Quals.Length; i++)
                {
                    held |= d.Study.Holds(r.Quals[i]);
                }
                cj.Needs.Add(new CareerNeed { Words = CareersText.Course(r.Quals[0]), Met = held });
            }
            cj.Needs.Add(new CareerNeed { Words = W.F("reallife_work_need_rating", "A review rating of {n}", "n",
                LifeRules.PromoteRating.ToString(Inv)), Met = job.Rating >= LifeRules.PromoteRating,
                Have = job.Rating > 0 ? W.F("reallife_work_you_have", "you have {n}", "n", job.Rating.ToString(Inv)) : null });
        }

        private static int[] Slice(int[] ring, int count)
        {
            var a = new int[Math.Max(0, Math.Min(count, ring.Length))];
            Array.Copy(ring, a, a.Length);
            return a;
        }

        // ------------------------------------------------------------------------------------------------- Jobs

        /// <summary>
        /// The post's distance from home, kept by the post's own street and number with the home's key: the distance depends on nothing else, and a post's number
        /// restarts with each save, so it cannot name the post. A failed lookup (-1) is not kept, as the city may not have the door yet.
        /// </summary>
        private int MetresOf(Opening o)
        {
            if (string.IsNullOrEmpty(o.Street))
            {
                return -1;
            }
            long key = ((long)unchecked(o.Street.GetHashCode() * 397 + o.Number) << 32) | (uint)WorkGame.HomeKey();
            if (!_metres.TryGetValue(key, out int metres))
            {
                metres = WorkGame.MetresFromHome(o.Street, o.Number);
                if (metres >= 0)
                {
                    if (_metres.Count > 256)
                    {
                        _metres.Clear();
                    }
                    _metres[key] = metres;
                }
            }
            return metres;
        }

        private void ReadOpenings(CareersDirector d, WorkFile w, StudyFile study, int day)
        {
            UtilitiesWords words = W;
            WorkTab tab = _facts.Jobs;
            Candidate template = d.Template();
            int mine = w.Job != null ? Prices.At(w.Job.Pay) : 0;
            var others = new List<Peer>(StandingRules.OthersPerPostMost);
            for (int i = 0; i < w.Openings.Count; i++)
            {
                Opening o = w.Openings[i];
                Profession p = o.Def;
                if (p == null || !o.Open(day))
                {
                    continue;
                }
                bool qualified = ProRules.Qualified(study, p, o.Rank), eligible = qualified && d.OpenToMe(o, template), applied = w.Applied(o) != null;
                bool remote = o.Work == (int)WorkMode.Remote;
                bool open = PostFilterRules.Open(remote, !remote && WorkGame.ShutNow(o.Street, o.Number));
                bool near = PostFilterRules.Near(MetresOf(o), remote);
                int pay = Prices.At(o.Pay);
                int against = mine > 0 ? (int)Math.Round((pay - mine) * 100.0 / mine) : 0;
                WorkSection needs = NeedsOf(d, study, o, p, qualified, eligible, w, day);
                int openNeeds = 0;
                for (int n = 0; n < needs.Checks.Count; n++)
                {
                    openNeeds += needs.Checks[n].Met ? 0 : 1;
                }
                string status = applied ? words.T("reallife_career_kind_applied", "Applied") : eligible ? words.T("reallife_work_you_qualify", "You qualify") : qualified
                    ? words.F("reallife_work_needs_n_more", "Needs {n} more", "n", Math.Max(1, openNeeds).ToString(Inv)) : words.T("reallife_work_needs_licence", "Needs a licence");
                // (the chip counts the open lines of the detail)
                UiRole tone = applied || eligible ? UiRole.Ok : UiRole.Warn;
                string employer = CareersText.Employer(o.Employer), where = WorkGame.Address(o.Street, o.Number), title = CareersText.Title(o.Prof, o.Rank);
                var r = new WorkRow
                {
                    Id = o.Id, Order = pay, Icon = WorkGlyphs.Profession(o.Prof), Name = title, Sub = employer, HeadSub = where, Chip = employer, ChipTone = UiRole.Accent, Status = status,
                    Tone = tone,
                    Cells = new[] { null, where, CareersText.HourSpan(p), CareersText.Rate(pay), mine > 0 ? WorkBuilder.Percent(against) : string.Empty, status },
                    Values = new[] { 0, 0, 0, 0, against < 0 ? -1 : against > 0 ? 1 : 0, 0 },
                    Tones = new[] { UiRole.None, UiRole.None, UiRole.None, UiRole.None, UiRole.None, tone },
                    Mask = (open ? 1 : 0) | (eligible ? 2 : 0) | (near ? 4 : 0)
                };
                r.Figures.Add(new KeyValuePair<string, string>(words.T("reallife_career_col_pay", "Pay"), words.F("reallife_career_row_rate", "{rate} an hour", "rate", CareersText.Rate(pay))));
                r.Figures.Add(new KeyValuePair<string, string>(words.T("reallife_work_col_hours", "Hours"), CareersText.HourSpan(p)));
                r.Sections.Add(needs);
                var shift = new WorkSection { Part = WorkPart.Pairs, Title = words.T("reallife_work_the_shift", "The shift") };
                shift.Pairs.Add(new KeyValuePair<string, string>(words.T("reallife_work_shift_days", "Days"), CareersText.DaySpan(p.Days)));
                shift.Pairs.Add(new KeyValuePair<string, string>(words.T("reallife_career_col_mode", "Worked"), WorkWayWords(words, o.Work)));
                r.Sections.Add(shift);
                // where the post leads: the next rungs of its profession and what they pay (the ranks' own rates at today's prices)
                var nextTitles = new List<string>(2);
                var nextRates = new List<string>(2);
                for (int rank = o.Rank + 1; rank < p.Ranks.Length && rank <= o.Rank + 2; rank++)
                {
                    nextTitles.Add(CareersText.Title(o.Prof, rank));
                    nextRates.Add(words.F("reallife_career_row_rate", "{rate} an hour", "rate", CareersText.Rate(Prices.At(p.Ranks[rank].Pay))));
                }
                CareerPages.PostWorthSections(words, r, mine > 0 ? CareersText.Rate(mine) : null, against, nextTitles.ToArray(), nextRates.ToArray());
                d.AlsoApplied(o, others);
                if (others.Count > 0)
                {
                    var also = new WorkSection { Part = WorkPart.People, Title = words.T("reallife_work_also_applied", "Also applied"),
                        Note = words.F("reallife_work_n_people", "{n} people", "n", others.Count.ToString(Inv)) };
                    for (int k = 0; k < others.Count; k++)
                    {
                        also.People.Add(new WorkPerson { Name = others[k].Name, Role = CareersText.Title(o.Prof,
                            others[k].Rank) + ", " + words.F("reallife_work_performance_n", "performance {n}", "n", others[k].Score.ToString(Inv)),
                            Right = CareersText.Day(others[k].Day), Ring = UiRole.Ok });
                    }
                    r.Sections.Add(also);
                    r.HintLead = words.T("reallife_work_still_apply", "You can still apply.");
                    r.Hint = words.F("reallife_work_weighs_all",
                        "The employer weighs your record, and {name} has applied too. When you get the job, start each shift at your desk.", "name", others[0].Name);
                }
                string cannot = applied || (qualified && eligible) ? null : d.ApplyWhy(o, template);   // what is not held or too low, with the figures and what raises it
                string why = applied ? words.T("reallife_work_why_applied", "You have applied for that already.") : cannot != null ? CareersText.T(cannot) : null;
                r.Acts.Add(new WorkAct { Kind = (int)CareerAct.Apply, Arg = o.Id, Label = words.T("reallife_career_button_apply", "Apply"),
                    Style = UiButtonKind.Primary, Icon = UiIcon.Check, Why = why });
                r.Acts.Add(new WorkAct { Kind = (int)CareerAct.ShowPost, Arg = o.Id, Label = words.T("reallife_career_button_map", "Show on map"),
                    Style = UiButtonKind.Secondary, Icon = UiIcon.Locate, Opens = true });
                tab.Rows.Add(r);
            }
        }

        // Where the post is worked, as the old page's "Worked" row says it (the keys written whole, so the key list holds them).
        private static string WorkWayWords(UtilitiesWords words, int mode)
        {
            return mode == (int)WorkMode.Remote ? words.T("reallife_work_mode_remote", "From home")
                : mode == (int)WorkMode.Hybrid ? words.T("reallife_work_mode_hybrid", "Hybrid") : words.T("reallife_work_mode_onsite", "At the workplace");
        }

        // What a post asks as check lines: the qualification, the skill points, the employer's own wish and, for a step up at the player's own employer, the
        // performance the promotion goes by (the standing with colleagues counts through the review's score).
        private WorkSection NeedsOf(CareersDirector d, StudyFile study, Opening o, Profession p, bool qualified, bool eligible, WorkFile w, int day)
        {
            UtilitiesWords words = W;
            var sec = new WorkSection { Part = WorkPart.Checks, Title = words.T("reallife_work_what_it_needs", "What it needs") };
            ProRank rank = p.Ranks[Math.Max(0, Math.Min(p.Ranks.Length - 1, o.Rank))];
            if (rank.Quals.Length > 0)
            {
                bool held = false;
                for (int i = 0; i < rank.Quals.Length; i++)
                {
                    held |= study.Holds(rank.Quals[i]);
                }
                sec.Checks.Add(new WorkNeed { Words = CareersText.Course(rank.Quals[0]), Met = held });
            }
            int points = ProRules.Points(study, p, o.Rank), asked = ProRules.Need(study, p, o.Rank);
            sec.Checks.Add(new WorkNeed { Words = words.F("reallife_work_need_skill_points", "Skills at {n} points", "n", asked.ToString(Inv)), Met = points >= asked,
                Have = points >= asked ? null : words.F("reallife_work_you_have", "you have {n}", "n", points.ToString(Inv)) });
            sec.Checks.Add(new WorkNeed { Words = words.T("reallife_work_need_takes_you", "The employer takes people like you"), Met = eligible });
            Job job = w.Job;
            if (job != null && job.Post.Employer == o.Employer && o.Prof == job.Post.Prof && o.Rank > job.Post.Rank)
            {
                // a step up where the player works: the review's own bar for a promotion (the standing with colleagues counts through the review's score)
                Standing s = d.StandingNow();
                int bar = LifeRules.RatingFrom[LifeRules.PromoteRating - 1];
                sec.Checks.Add(new WorkNeed { Words = words.F("reallife_work_need_performance", "Performance {n}", "n", bar.ToString(Inv)), Met = s.Performance >= bar,
                    Have = s.Performance >= bar ? null : words.F("reallife_work_you_have", "you have {n}", "n", s.Performance.ToString(Inv)) });
            }
            int met = 0;
            for (int i = 0; i < sec.Checks.Count; i++)
            {
                met += sec.Checks[i].Met ? 1 : 0;
            }
            sec.Note = words.F("reallife_work_needs_met", "{met} of {all} met", "met", met.ToString(Inv), "all", sec.Checks.Count.ToString(Inv));
            return sec;
        }

        // What fills a new player's page: what an employer sees in them, and the courses that open a door.
        private void NewPlayerFoot(UtilitiesWords words, StudyFile study)
        {
            int best = 0;
            for (int s = 0; s < Skills.Count; s++)
            {
                best = Math.Max(best, StudyRules.Points(study, s));
            }
            int held = 0;
            for (int i = 0; i < study.Results.Count; i++)
            {
                held += study.Results[i].Stage == (int)EnrolStage.Passed ? 1 : 0;
            }
            var courses = new List<string>(3);
            var opens = new List<string>(3);
            for (int i = 0; i < ProCatalogue.All.Length && courses.Count < 3; i++)
            {
                Profession p = ProCatalogue.All[i];
                if (!ProRules.Qualified(study, p, 0) && p.Ranks[0].Quals.Length > 0)
                {
                    courses.Add(CareersText.Course(p.Ranks[0].Quals[0]));
                    opens.Add(CareersText.Title(p.Id, 0));
                }
            }
            CareerPages.NewPlayerBands(words, _facts, Math.Min(100, best), held, study.Courses.Count, _facts.ApplicationsWaiting, courses.ToArray(), opens.ToArray());
            WorkFile wf = study.Work;
            int today = SaveGameManager.Current.Day;
            bool paid = wf.BenefitUntil >= today && wf.BenefitWeek > 0;   // the day it runs to is still paid (CareersDirector.Life pays while BenefitUntil >= day), as the old page says
            var icons = new List<UiIcon>(2);
            var titles = new List<string>(2);
            var hints = new List<string>(2);
            var notes = new List<string>(2);
            for (int i = wf.History.Count - 1; i >= 0 && titles.Count < 2; i--)
            {
                Spell s = wf.History[i];
                icons.Add(WorkGlyphs.Profession(s.Prof));
                titles.Add(CareersText.Title(s.Prof, s.Top));
                hints.Add(CareersText.Employer(s.Employer));
                notes.Add(CareersText.Leaving(s.Leaving));
            }
            CareerPages.NewPlayerSupport(words, _facts, paid ? CareersText.Money(Prices.At(wf.BenefitWeek)) : null, paid ? CareersText.Day(wf.BenefitUntil) : null,
                wf.AgencyUntil > today ? CareersText.Day(wf.AgencyUntil) : null, icons.ToArray(), titles.ToArray(), hints.ToArray(), notes.ToArray());
            var quals = new List<CareerSpell>(2);
            ReadQualifications(study, quals, 2);
            var underIcons = new List<UiIcon>(2);
            var underNames = new List<string>(2);
            var underHints = new List<string>(2);
            var underValues = new List<string>(2);
            ReadCoursesUnderWay(words, study, underIcons, underNames, underHints, underValues, 2);
            CareerPages.NewPlayerHolds(words, _facts, quals, underIcons.ToArray(), underNames.ToArray(), underHints.ToArray(), underValues.ToArray());
        }

        // The vacancies a player with no job could go for first: the ones they qualify for, best pay first.
        private void BestFor(UtilitiesWords words)
        {
            var rows = new List<WorkRow>(_facts.Jobs.Rows);
            WorkBuilder.BestPaid(rows, 2);   // the ones they qualify for, best pay first by the opening's own figure
            for (int i = 0; i < rows.Count && i < 5; i++)
            {
                WorkRow r = rows[i];
                _facts.Best.Add(new WorkRow { Id = r.Id, Icon = r.Icon, Name = r.Name, Sub = r.Sub + ", " + r.Cells[1], Price = r.Cells[3] + "/h", Status = r.Cells[5], Tone = UiRole.Ok });
            }
        }

        // ------------------------------------------------------------------------------------------------- Applications, Professions

        private void ReadApplications(WorkFile w, int day)
        {
            UtilitiesWords words = W;
            WorkTab tab = _facts.Applications;
            CareersDirector director = CareersDirector.Instance;
            var others = new List<Peer>(StandingRules.OthersPerPostMost);
            for (int i = w.Applications.Count - 1; i >= 0; i--)
            {
                Careers.Application a = w.Applications[i];
                string title = CareersText.Title(a.Post.Prof, a.Post.Rank), employer = CareersText.Employer(a.Post.Employer), step = CareersText.Step(a.At);
                UiRole tone = a.Stage == (int)ApplyStep.Offered || a.Stage == (int)ApplyStep.Interview ? UiRole.Ok : a.Live ? UiRole.Accent : UiRole.Warn;
                var r = new WorkRow { Id = a.Post.Id, Icon = WorkGlyphs.Profession(a.Post.Prof), Name = title, Sub = employer, Chip = step, ChipTone = tone, Status = step, Tone = tone,
                    Cells = new[] { null, CareersText.Day(a.Day), a.Live ? CareersText.Day(a.Answer) : W.T("reallife_work_answer_closed", "Closed"), step },
                    Tones = new[] { UiRole.None, UiRole.None, UiRole.None, tone } };
                var steps = new WorkSection { Part = WorkPart.Checks, Title = words.T("reallife_work_where_it_stands", "Where it stands") };
                steps.Checks.Add(new WorkNeed { Words = words.F("reallife_work_sent_on", "Sent on {day}", "day", CareersText.Day(a.Day)), Met = true });
                bool interviewed = ProRules.Interviewed(a);
                steps.Checks.Add(new WorkNeed { Words = words.T("reallife_work_step_interview", "Interview"), Met = interviewed, Pending = true,
                    Have = a.At == ApplyStep.Interview ? CareersText.Day(a.InterviewDay) : null });
                bool offered = ProRules.WasOffered(a);
                steps.Checks.Add(new WorkNeed { Words = words.T("reallife_work_step_offer", "Offer"), Met = offered, Pending = true,
                    Have = a.At == ApplyStep.Offered ? CareersText.Rate(Prices.At(a.Offer)) : null });
                steps.Checks.Add(new WorkNeed { Words = words.T("reallife_work_step_start_desk", "Start at your desk"), Met = a.At == ApplyStep.Accepted, Pending = true });
                r.Sections.Add(steps);
                // the post as it was when the player applied, and who else applied for it: what the employer weighs the player's record against
                var terms = new WorkSection { Part = WorkPart.Pairs, Title = words.T("reallife_work_the_post", "The post") };
                string postRate = words.F("reallife_career_row_rate", "{rate} an hour", "rate", CareersText.Rate(Prices.At(a.Post.Pay)));
                terms.Pairs.Add(new KeyValuePair<string, string>(words.T("reallife_career_col_pay", "Pay"), postRate));
                if (a.Post.Def != null)
                {
                    terms.Pairs.Add(new KeyValuePair<string, string>(words.T("reallife_work_col_hours", "Hours"), CareersText.HourSpan(a.Post.Def)));
                }
                terms.Pairs.Add(new KeyValuePair<string, string>(words.T("reallife_career_col_mode", "Worked"), WorkWayWords(words, a.Post.Work)));
                terms.Pairs.Add(new KeyValuePair<string, string>(words.T("reallife_work_applied", "Applied"), CareersText.Day(a.Day)));
                if (a.Live)
                {
                    terms.Pairs.Add(new KeyValuePair<string, string>(words.T("reallife_work_answer_by", "Answer by"), CareersText.Day(a.Answer)));
                }
                r.Sections.Add(terms);
                int mine = w.Job != null ? Prices.At(w.Job.Pay) : 0, pay = Prices.At(a.Post.Pay);
                var nextTitles = new List<string>(2);
                var nextRates = new List<string>(2);
                for (int rank = a.Post.Rank + 1; a.Post.Def != null && rank < a.Post.Def.Ranks.Length && rank <= a.Post.Rank + 2; rank++)
                {
                    nextTitles.Add(CareersText.Title(a.Post.Prof, rank));
                    nextRates.Add(words.F("reallife_career_row_rate", "{rate} an hour", "rate", CareersText.Rate(Prices.At(a.Post.Def.Ranks[rank].Pay))));
                }
                CareerPages.PostWorthSections(words, r, mine > 0 ? CareersText.Rate(mine) : null, mine > 0 ? (int)Math.Round((pay - mine) * 100.0 / mine) : 0,
                    nextTitles.ToArray(), nextRates.ToArray());
                if (a.Live && director != null && director.AlsoApplied(a.Post, others) > 0)
                {
                    var also = new WorkSection { Part = WorkPart.People, Title = words.T("reallife_work_also_applied", "Also applied"),
                        Note = words.F("reallife_work_n_people", "{n} people", "n", others.Count.ToString(Inv)) };
                    for (int k = 0; k < others.Count; k++)
                    {
                        also.People.Add(new WorkPerson { Name = others[k].Name, Role = CareersText.Title(a.Post.Prof, others[k].Rank) + ", " + words.F("reallife_work_performance_n",
                            "performance {n}", "n", others[k].Score.ToString(Inv)), Right = CareersText.Day(others[k].Day), Ring = UiRole.Ok });
                    }
                    r.Sections.Add(also);
                }
                switch (a.At)
                {
                    case ApplyStep.Sent:
                        r.Acts.Add(Act(CareerAct.Withdraw, a.Post.Id, words.T("reallife_career_button_withdraw", "Withdraw"), UiButtonKind.Destructive, UiIcon.Close));
                        break;
                    case ApplyStep.Interview:
                    {
                        // where it is held, the early-arrival note, and why it cannot be attended yet: the button is dimmed with that reason
                        var venue = new WorkSection { Part = WorkPart.Pairs, Title = words.T("reallife_work_the_interview", "The interview") };
                        venue.Pairs.Add(new KeyValuePair<string, string>(words.T("reallife_career_col_day", "Day"), words.F("reallife_campus_row_next", "{day}, {hour}",
                            "day", CareersText.Day(a.InterviewDay), "hour", CareersText.Hour(a.InterviewHour))));
                        venue.Pairs.Add(new KeyValuePair<string, string>(words.T("reallife_career_col_where", "Where"), director != null ? director.InterviewPlace(a) : string.Empty));
                        r.Sections.Add(venue);
                        r.Sections.Add(new WorkSection { Part = WorkPart.Note, Text = words.T("reallife_ibox_interview_early", "Be there half an hour before.") });
                        string why = director != null ? director.CanInterview(a, out int _) : null;
                        r.Acts.Add(Act(CareerAct.Interview, a.Post.Id, words.T("reallife_career_button_interview", "Attend the interview"), UiButtonKind.Primary, UiIcon.Check, false,
                            why != null ? CareersText.T(why) : null));
                        r.Acts.Add(Act(CareerAct.Withdraw, a.Post.Id, words.T("reallife_career_button_withdraw", "Withdraw"), UiButtonKind.Destructive, UiIcon.Close));
                        break;
                    }
                    case ApplyStep.Offered:
                        r.Acts.Add(Act(CareerAct.Accept, a.Post.Id, words.T("reallife_career_button_accept", "Accept"), UiButtonKind.Primary, UiIcon.Check));
                        if (a.Asks < ProRules.AsksMost)
                        {
                            r.Acts.Add(Act(CareerAct.AskSmall, a.Post.Id, words.T("reallife_career_button_ask_small", "Ask for 5% more"), UiButtonKind.Secondary, UiIcon.TrendUp));
                            r.Acts.Add(Act(CareerAct.AskLarge, a.Post.Id, words.T("reallife_career_button_ask_large", "Ask for 10% more"), UiButtonKind.Secondary, UiIcon.TrendUp));
                        }
                        r.Acts.Add(Act(CareerAct.Decline, a.Post.Id, words.T("reallife_career_button_decline", "Turn it down"), UiButtonKind.Destructive, UiIcon.Close));
                        break;
                }
                r.Acts.Add(Act(CareerAct.ShowPost, a.Post.Id, words.T("reallife_career_button_map", "Show on map"), UiButtonKind.Secondary, UiIcon.Locate, true));
                tab.Rows.Add(r);
                _facts.ApplicationsWaiting += a.Live ? 1 : 0;
            }
            ApplicationsFoot(w, tab);
        }

        // The Applications list's figures and its foot: what is due, who else applied for those posts, and the record the employers weigh.
        private void ApplicationsFoot(WorkFile w, WorkTab tab)
        {
            UtilitiesWords words = W;
            CareersDirector d = CareersDirector.Instance;
            int waiting = 0, interviews = 0, offers = 0;
            var days = new List<int>(3);
            var whens = new List<string>(3);
            var kinds = new List<int>(3);
            var posts = new List<string>(3);
            for (int i = w.Applications.Count - 1; i >= 0; i--)
            {
                Careers.Application a = w.Applications[i];
                if (!a.Live)
                {
                    continue;
                }
                bool interview = a.At == ApplyStep.Interview, offer = a.At == ApplyStep.Offered;
                waiting += a.At == ApplyStep.Sent ? 1 : 0;
                interviews += interview ? 1 : 0;
                offers += offer ? 1 : 0;
                int day = interview ? a.InterviewDay : a.Answer;
                days.Add(day);
                whens.Add(CareersText.Day(day));
                kinds.Add(interview ? 1 : offer ? 2 : 0);
                posts.Add(CareersText.Title(a.Post.Prof, a.Post.Rank) + ", " + CareersText.Employer(a.Post.Employer));
            }
            tab.Stats.Add(new KeyValuePair<string, string>(words.T("reallife_work_stat_waiting_answer", "Waiting for an answer"), waiting.ToString(Inv)));
            tab.Stats.Add(new KeyValuePair<string, string>(words.T("reallife_work_stat_interviews", "Interviews"), interviews.ToString(Inv)));
            tab.Stats.Add(new KeyValuePair<string, string>(words.T("reallife_work_stat_offers", "Offers"), offers.ToString(Inv)));
            int[] record = { -1, -1, -1, -1 };
            if (w.Job != null)
            {
                Standing s = d.StandingNow();
                if (s.Measured)
                {
                    record = new[] { s.Performance, s.Punctuality, s.Teamwork, s.Reliability };
                }
            }
            CareerPages.ApplicationsBands(words, tab, days.ToArray(), whens.ToArray(), kinds.ToArray(), posts.ToArray(), record);
        }

        private static WorkAct Act(CareerAct act, int arg, string label, UiButtonKind style, UiIcon icon, bool opens = false, string why = null)
        {
            return new WorkAct { Kind = (int)act, Arg = arg, Label = label, Style = style, Icon = icon, Opens = opens, Why = why };
        }

        private void ReadProfessions(WorkFile w, StudyFile study)
        {
            UtilitiesWords words = W;
            WorkTab tab = _facts.Professions;
            Job job = w.Job;
            for (int i = 0; i < ProCatalogue.All.Length; i++)
            {
                Profession p = ProCatalogue.All[i];
                int open = 0;
                for (int k = 0; k < w.Openings.Count; k++)
                {
                    open += w.Openings[k].Prof == p.Id && w.Openings[k].Open(SaveGameManager.Current.Day) ? 1 : 0;
                }
                bool ready = ProRules.Qualified(study, p, 0);
                string status = ready ? words.T("reallife_work_open_to_you", "Open to you") : words.T("reallife_work_needs_course", "Needs a course");
                int pay = Prices.At(p.Ranks[0].Pay);
                var r = new WorkRow { Id = p.Id, Icon = WorkGlyphs.Profession(p.Id), Name = CareersText.ProName(p.Id),
                    Sub = words.F("reallife_work_first_post", "First post: {post}", "post", CareersText.Title(p.Id, 0)),
                    Cells = new[] { null, CareersText.HourSpan(p), CareersText.Rate(pay), open.ToString(Inv), status }, Values = new[] { 0, 0, 0, Math.Min(100, open * 14), 0 },
                    Status = status, Tone = ready ? UiRole.Ok : UiRole.Warn, Chip = status, ChipTone = ready ? UiRole.Ok : UiRole.Warn };
                var ladder = new WorkSection { Part = WorkPart.Pairs, Title = words.T("reallife_work_the_ladder", "The ladder") };
                for (int rank = 0; rank < p.Ranks.Length; rank++)
                {
                    bool here = job != null && job.Post.Prof == p.Id && job.Post.Rank == rank;
                    ladder.Pairs.Add(new KeyValuePair<string, string>(CareersText.Title(p.Id, rank) + (here ? " (" + words.T("reallife_work_rung_you", "You") + ")" : string.Empty),
                        CareersText.Rate(Prices.At(p.Ranks[rank].Pay))));
                }
                r.Sections.Add(ladder);
                ProRank first = p.Ranks[0];
                var needs = new WorkSection { Part = WorkPart.Checks, Title = words.T("reallife_work_to_start", "To start") };
                if (first.Quals.Length == 0)
                {
                    needs.Checks.Add(new WorkNeed { Words = words.T("reallife_work_no_qualification", "No qualification is asked"), Met = true });
                }
                else
                {
                    bool held = false;
                    for (int q = 0; q < first.Quals.Length; q++)
                    {
                        held |= study.Holds(first.Quals[q]);
                    }
                    needs.Checks.Add(new WorkNeed { Words = CareersText.Course(first.Quals[0]), Met = held });
                }
                r.Sections.Add(needs);
                r.Sections.Add(HiringNow(w, p, open, words));
                r.Acts.Add(new WorkAct { Kind = WorkKinds.GoTab, Arg = CareerPages.Jobs, Label = words.T("reallife_career_button_vacancies",
                    "Vacancies"), Style = UiButtonKind.Primary, Icon = UiIcon.Search, Opens = true });
                r.Acts.Add(Act(CareerAct.OpenCampus, p.Id, words.T("reallife_career_button_see_courses", "See the courses"), UiButtonKind.Secondary, UiIcon.Books, true));
                tab.Rows.Add(r);
            }
            ProfessionsFoot(words, study, tab);
            ReadBoards(tab);
        }

        // The posts open now in one profession, each with its employer, its rung and its pay: as many rows as the count says (the list is never shorter than the number over it).
        private static WorkSection HiringNow(WorkFile w, Profession p, int open, UtilitiesWords words)
        {
            var hiring = new WorkSection { Part = WorkPart.People, Title = words.T("reallife_work_hiring_now", "Hiring now"), Note = open.ToString(Inv) };
            int day = SaveGameManager.Current.Day;
            for (int k = 0; k < w.Openings.Count && hiring.People.Count < HiringRows; k++)
            {
                Opening o = w.Openings[k];
                if (o.Prof == p.Id && o.Open(day))
                {
                    hiring.People.Add(new WorkPerson { Name = CareersText.Employer(o.Employer), Role = CareersText.Title(o.Prof, o.Rank),
                        Right = CareersText.Rate(Prices.At(o.Pay)), Icon = UiIcon.Store });
                }
            }
            if (open > hiring.People.Count)
            {
                // the count over the list is the real number of open posts; the posts past the rows shown are on the Jobs tab
                hiring.People.Add(new WorkPerson { Name = words.F("reallife_work_and_more_posts", "and {n} more", "n", (open - hiring.People.Count).ToString(Inv)),
                    Role = words.T("reallife_work_more_on_jobs", "All of them are on the Jobs tab."), Icon = UiIcon.Search });
            }
            return hiring;
        }

        private const int HiringRows = 6;

        // For a player with no job, what to do first, as the old Start tab said it under its list: the vacancies already open to them, else the course or post that is the first step.
        private void FirstStep(CareersDirector d, WorkFile w, int day)
        {
            Candidate template = d.Template();
            int open = 0;
            for (int i = 0; i < w.Openings.Count; i++)
            {
                open += w.Openings[i].Def != null && w.Openings[i].Open(day) && d.OpenToMe(w.Openings[i], template) ? 1 : 0;
            }
            _facts.Professions.NoteText = open > 0 ? CareersText.T("reallife_career_start_apply", "count", open.ToString(Inv))
                : CareersText.T("reallife_career_start_first", "step",
                    d.FirstStep(template, out int prof, out int course) ? d.FirstStepLine(prof, course) : CareersText.T("reallife_career_step_none"));
            _facts.Professions.NoteLead = W.T("reallife_work_first_step_lead", "Where to start.");
        }

        // The Professions list's figures and its foot: the posts open, the professions open to the player, the starting pay, the best paid posts they could take, and the courses a door away.
        private void ProfessionsFoot(UtilitiesWords words, StudyFile study, WorkTab tab)
        {
            int posts = 0, openTo = 0, least = int.MaxValue, most = 0;
            for (int i = 0; i < tab.Rows.Count; i++)
            {
                WorkRow r = tab.Rows[i];
                posts += int.TryParse(r.Cells[3], out int n) ? n : 0;
                openTo += r.Tone == UiRole.Ok ? 1 : 0;
                Profession p = ProCatalogue.Find(r.Id);
                least = Math.Min(least, Prices.At(p.Ranks[0].Pay));
                most = Math.Max(most, Prices.At(p.Ranks[0].Pay));
            }
            tab.Stats.Add(new KeyValuePair<string, string>(words.T("reallife_work_stat_open_posts", "Open posts"), posts.ToString(Inv)));
            tab.Stats.Add(new KeyValuePair<string, string>(words.T("reallife_work_stat_open_to_you", "Open to you"), openTo.ToString(Inv)));
            if (tab.Rows.Count > 0)
            {
                tab.Stats.Add(new KeyValuePair<string, string>(words.T("reallife_work_stat_pay_range", "Starting pay"),
                    words.F("reallife_career_row_hours", "{from} to {to}", "from", CareersText.Rate(least), "to", CareersText.Rate(most))));
            }
            var best = new List<WorkRow>(_facts.Jobs.Rows);
            WorkBuilder.BestPaid(best, 2);
            int shown = Math.Min(4, best.Count);   // four tiles fill the foot of a list of eight or so rows
            var posts3 = new string[shown];
            var employers = new string[shown];
            var pays = new string[shown];
            var icons = new UiIcon[shown];
            for (int i = 0; i < shown; i++)
            {
                posts3[i] = best[i].Name;
                employers[i] = best[i].Sub;
                pays[i] = best[i].Cells[3];
                icons[i] = best[i].Icon;
            }
            var courses = new List<string>(4);
            var opens = new List<string>(4);
            for (int i = 0; i < ProCatalogue.All.Length && courses.Count < 4; i++)
            {
                Profession p = ProCatalogue.All[i];
                if (!ProRules.Qualified(study, p, 0) && p.Ranks[0].Quals.Length > 0)
                {
                    courses.Add(CareersText.Course(p.Ranks[0].Quals[0]));
                    opens.Add(CareersText.Title(p.Id, 0));
                }
            }
            CareerPages.ProfessionsBands(words, tab, posts3, employers, pays, icons, courses.ToArray(), opens.ToArray());
            CareerPages.ProfessionsBands(words, _facts.Jobs, posts3, employers, pays, icons, courses.ToArray(), opens.ToArray());   // a short, filtered list of jobs keeps them under it
        }

        // ------------------------------------------------------------------------------------------------- doing

        public bool Do(WorkDo act, WorkView view)
        {
            CareersDirector d = CareersDirector.Instance;
            if (d == null)
            {
                return false;
            }
            try
            {
                bool done = Carry((CareerAct)act.Kind, act.Arg, d, view);
                if (done)
                {
                    _local++;
                }
                return done;
            }
            catch (Exception e)
            {
                CareersDirector.Logger?.Warn("Career (kit): " + (CareerAct)act.Kind + " failed: " + e.Message);
                return false;
            }
        }

        private bool Carry(CareerAct act, int arg, CareersDirector d, WorkView view)
        {
            WorkFile w = d.Work;
            switch (act)
            {
                case CareerAct.Apply: return Said(d.Apply(arg), d);
                case CareerAct.Interview: return Said(d.Interview(arg), d);
                case CareerAct.Withdraw:
                case CareerAct.Decline: return Said(d.Decline(arg), d);
                case CareerAct.Accept: return Said(d.Accept(arg), d);
                case CareerAct.AskSmall: return Said(d.Ask(arg, ProRules.AskSmallBp), d);
                case CareerAct.AskLarge: return Said(d.Ask(arg, ProRules.AskLargeBp), d);
                case CareerAct.AskRise: return Said(d.AskRise(), d);
                case CareerAct.TakeContract: return Said(d.TakeContract(arg), d);
                case CareerAct.DropContract: return Said(d.DropContract(arg), d);
                case CareerAct.WorkContract: return Said(d.WorkContract(arg), d);
                case CareerAct.TaskYes: return Said(d.LadderAnswer(arg, Verdict.Yes, -1), d);
                case CareerAct.TaskNo: return Said(d.LadderAnswer(arg, Verdict.No, -1), d);
                case CareerAct.TaskUp: return Said(d.LadderAnswer(arg, Verdict.Up, -1), d);
                case CareerAct.ShowPost:
                {
                    Opening o = w != null ? w.OpeningOf(arg) : null;
                    Careers.Application a = w != null ? w.ApplicationOf(arg) : null;
                    return Said(d.ShowPost(o ?? (a != null ? a.Post : null)), d);
                }
                case CareerAct.ShowDesk: return Said(d.ShowWork(), d);
                case CareerAct.ShowBoard: return ShowBoardNow(d, view);
                case CareerAct.Register: return Said(d.Register(), d);
                case CareerAct.StartWork: return Said(d.StartWorkDay(), d);
                case CareerAct.WorkLate: return Said(d.WorkLate(), d);
                case CareerAct.OpenCampus: d.OpenCampus(CareersDirector.TabCourses, null); return true;
                case CareerAct.Resign:
                    GameConfirm.Show("reallife_career_confirm_resign_title".Localize(new { employer = w != null
                        && w.Job != null ? CareersText.Employer(w.Job.Post.Employer) : string.Empty }),
                        "reallife_career_confirm_resign_body".Localize(new { days = w != null && w.Job != null ? ProRules.NoticeDays(w.Job.Rank,
                            w.Job.Post.Rank).ToString() : "0" }),
                        () => Said(d.Resign(), d), null, null, null, true, true);
                    return true;
                default: return CarryMore(act, arg, d, view);
            }
        }

        // A refusal said as the old app said it: a notice with its reason.
        private bool Said(string why, CareersDirector d)
        {
            if (why == null)
            {
                return true;
            }
            CareersDirector.Say(NotificationType.Error, why);
            return false;
        }
    }
}

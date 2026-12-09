using System;
using System.Collections.Generic;
using System.Globalization;
using Entities;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The hiring part: the labour market, the player's ads, applicants and searches, and the recruitment office's extra candidates.
    /// Each game day, before the people's.
    /// </summary>
    public sealed partial class TechDirector
    {
        public const int TabJobs = 1, TabApplicants = 2, TabMarket = 3, TabSearch = 4;

        private readonly List<string> _districts = new List<string>(16);
        private readonly List<string> _rivals = new List<string>(24);
        private readonly List<MarketNote> _notes = new List<MarketNote>(8);
        private readonly List<RecruitmentCampaign> _campaigns = new List<RecruitmentCampaign>(4);
        private readonly List<EmployeeInstance> _candidates = new List<EmployeeInstance>(16);
        private HiringFile _hiring;
        private bool _hiringOn;
        private HiringRules.RateOf _rate;
        private InterviewMeeting _interview;

        /// <summary>The labour market and the player's hiring; null while the part is off.</summary>
        public HiringFile Hiring => _hiringOn ? _hiring : null;

        /// <summary>The player has taken a rival's post (Careers): the first such ad is filled. True if there was one.</summary>
        internal bool FillRivalAd(string rival, int family, int level)
        {
            if (!_hiringOn || _hiring == null)
            {
                return false;
            }
            for (int i = 0; i < _hiring.RivalAds.Count; i++)
            {
                RivalAd ad = _hiring.RivalAds[i];
                if (ad.Rival == rival && ad.Family == family && ad.Level == level)
                {
                    _hiring.RivalAds.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        private void StartHiring()
        {
            GameInstance save = Save;
            HiringFile file = HiringStore.Load(save.modData, out int version);
            bool fresh = file == null;
            if (fresh)
            {
                file = new HiringFile { Seed = new System.Random().Next(1, int.MaxValue), FirstDay = save.Day };
            }
            _hiring = file;
            _hiringOn = true;
            CatchUpMoves(MoveRules.PartHiring);
            CatchUpMoves(MoveRules.PartCampaigns);
            FollowMoves();
            _rate = (role, points) => TalentGame.GameRate(role.GameSkill, points);
            HiringGame.Districts(_districts);
            HiringGame.Rivals(_rivals);
            if (_interview == null)
            {
                _interview = new InterviewMeeting(this);
            }
            if (fresh)
            {
                _hiring.People = HiringPeople();
                HiringRules.Day(_hiring, save.Day, HiringGame.Cycle, HiringGame.Summer(save.Day), _rivals, _rate, _districts, null);
                NameSeekers();
            }
            Logger?.Info("Tech: the labour market " + (fresh ? "opened for this save" : "loaded (version " + version + ")") + " on day " + save.Day + ": "
                         + HiringRules.Open(_hiring) + " seeker(s), " + _hiring.Ads.Count + " ad(s) of the player's, " + _hiring.RivalAds.Count + " of rivals, "
                         + _hiring.Applicants.Count + " applicant(s).");
        }

        private void StopHiring(bool keep)
        {
            if (!_hiringOn)
            {
                return;
            }
            if (keep && Save != null && _hiring != null)
            {
                WriteHiring(Save.modData);
            }
            _interview?.End();
            _hiringOn = false;
        }

        private void WriteHiring(Dictionary<string, string> data)
        {
            if (_hiring != null && data != null)
            {
                data[HiringStore.Key] = HiringStore.Write(_hiring);
            }
        }

        // The professions' jobseekers among the city's people against the anchor day's (the living population); 0 for none.
        private static int HiringPeople()
        {
            return TechBridges.Seekers != null ? Math.Max(0, TechBridges.Seekers()) : 0;
        }

        private void NameSeekers()
        {
            HashSet<string> names = null;
            for (int i = 0; i < _hiring.Seekers.Count; i++)
            {
                if (string.IsNullOrEmpty(_hiring.Seekers[i].P.Name))
                {
                    HiringGame.Name(_hiring.Seekers[i], names ?? (names = NameSet()));   // one list for the whole batch; each name goes into it
                }
            }
        }

        private void HiringDay(int day)
        {
            if (_hiring.LastDay >= day)
            {
                return;
            }
            float started = Time.realtimeSinceStartup;
            _notes.Clear();
            int esteem = TechBridges.HiringEsteem();   // as an employer, with their best office's
            _hiring.People = HiringPeople();
            HiringRules.Day(_hiring, day, HiringGame.Cycle, HiringGame.Summer(day), _rivals, _rate, _districts, _notes);
            int delivered = 0;
            for (int i = 0; i < _hiring.Ads.Count; i++)
            {
                JobAd ad = _hiring.Ads[i];
                if (ad.CrewSearch && ad.Came == 0 && day >= ad.Due)
                {
                    int found = HiringRules.DeliverCrew(_hiring, ad, day, _rate, HiringRules.Shortage(_hiring, TalentCatalogue.Role(ad.Role).Family, day), _districts);
                    delivered += found;
                    BuildingRegistration centre = TalentGame.Find(ad.Place);
                    Tell(NotificationType.Success, "reallife_crew_note_found", Data("count", found.ToString(), "role", TechText.Role(ad.Role),
                        "centre", centre != null ? TalentGame.NameOf(centre) : ad.Place), TabApplicants, null);
                }
                else if (ad.Search && ad.Came == 0 && day >= ad.Due)
                {
                    delivered += HiringRules.Deliver(_hiring, ad, day, _rate, HiringRules.Shortage(_hiring, TalentCatalogue.Role(ad.Role).Family, day), _districts);
                    Tell(NotificationType.Success, "reallife_hire_note_search", Data("role", TechText.Role(ad.Role), "count", HiringCatalogue.SearchCandidates.ToString()), TabApplicants, null);
                }
            }
            int came = HiringRules.Apply(_hiring, day, esteem);
            NameSeekers();
            if (came > 0)
            {
                Tell(NotificationType.Info, "reallife_hire_note_applied", Data("count", came.ToString()), TabApplicants, null);
            }
            HiringRules.Answers(_hiring, day, esteem, f => HiringRules.Shortage(_hiring, f, day), _notes);
            for (int i = 0; i < _notes.Count; i++)
            {
                Said(_notes[i]);
            }
            int startedHires = Starts(day);
            int bonus = Office(day);
            Files(day);
            for (int i = _hiring.Ads.Count - 1; i >= 0; i--)
            {
                JobAd ad = _hiring.Ads[i];
                if (day > ad.To + HiringCatalogue.ApplicantDays && !AnyLive(ad.Id))
                {
                    _hiring.Ads.RemoveAt(i);
                }
            }
            for (int i = _hiring.Applicants.Count - 1; i >= 0; i--)
            {
                Applicant a = _hiring.Applicants[i];
                if (!a.Live && day > a.Day + 30)
                {
                    _hiring.Applicants.RemoveAt(i);
                }
            }
            _hiring.LastDay = day;
            if (Verbose)
            {
                Logger?.Info("Tech check (labour market, day " + day + "): " + HiringRules.Open(_hiring) + " seeker(s) of "
                             + HiringRules.Target(HiringGame.Cycle, HiringGame.Summer(day)) + " wanted, " + _hiring.RivalAds.Count + " rival ad(s), " + came + " application(s), "
                             + _notes.Count + " answer(s) and withdrawal(s), " + startedHires + " start(s), " + delivered + " from searches, " + bonus + " extra from the recruitment office; "
                             + ((Time.realtimeSinceStartup - started) * 1000f).ToString("0.0", CultureInfo.InvariantCulture) + " ms: PASS");
            }
        }

        private bool AnyLive(int ad)
        {
            for (int i = 0; i < _hiring.Applicants.Count; i++)
            {
                if (_hiring.Applicants[i].Ad == ad && _hiring.Applicants[i].Live)
                {
                    return true;
                }
            }
            return false;
        }

        private void Said(MarketNote note)
        {
            Applicant a = _hiring.ApplicantOf(note.Applicant);
            Seeker s = a != null ? _hiring.SeekerOf(a.Seeker) : null;
            if (a == null || s == null)
            {
                return;
            }
            string row = RolesApp.ApplicantRow + a.Id;
            switch (note.Kind)
            {
                case HiringRules.WithdrewNote:
                    string employer = s.Employer.Length > 0 ? s.Employer : TechText.T("reallife_talent_rival_default");
                    Tell(NotificationType.Warning, "reallife_hire_note_withdrew", Data("name", s.P.Name, "employer", employer), TabApplicants, row);
                    break;
                case HiringRules.LapsedNote:
                    Tell(NotificationType.Info, "reallife_hire_note_counter_lapsed", Data("name", s.P.Name), TabApplicants, row);
                    break;
                case HiringRules.AnsweredNote:
                    if (a.At == ApplyStage.Accepted)
                    {
                        Tell(NotificationType.Success, "reallife_hire_note_accepted", Data("name", s.P.Name, "day", a.Start.ToString()), TabApplicants, row);
                    }
                    else if (a.At == ApplyStage.Countered)
                    {
                        Tell(NotificationType.Warning, a.RivalBid > 0 ? "reallife_hire_note_rival_bid" : "reallife_hire_note_countered",
                            Data("name", s.P.Name, "amount", TechText.Rate(a.Counter)), TabApplicants, row);
                    }
                    else
                    {
                        Tell(NotificationType.Warning, "reallife_hire_note_declined", Data("name", s.P.Name), TabApplicants, row);
                    }
                    break;
            }
        }

        // Accepted applicants whose first day has come start: as the game's employee, or on the mod's payroll for a role the
        // game has not or a job done from home. A search's fee is settled.
        private int Starts(int day)
        {
            int n = 0;
            for (int i = 0; i < _hiring.Applicants.Count; i++)
            {
                Applicant a = _hiring.Applicants[i];
                if (a.Stage != (int)ApplyStage.Accepted || day < a.Start)
                {
                    continue;
                }
                Seeker s = _hiring.SeekerOf(a.Seeker);
                JobAd ad = _hiring.AdOf(a.Ad);
                BuildingRegistration at = ad != null ? TalentGame.Find(ad.Place) : null;
                if (s == null || ad == null || at == null)
                {
                    a.Stage = (int)ApplyStage.Withdrawn;   // the business is no longer the player's
                    if (s != null)
                    {
                        Tell(NotificationType.Warning, "reallife_hire_note_start_lost", Data("name", s.P.Name, "day", a.Start.ToString()), TabApplicants,
                            RolesApp.ApplicantRow + a.Id);
                    }
                    Logger?.Info("Tech: " + (s != null ? s.P.Name : "an applicant") + " was to start on day " + a.Start + " but "
                                 + (at == null ? "the business is no longer the player's" : "the ad is gone") + ".");
                    continue;
                }
                // Where the game has no shifts (a warehouse: a data centre) it has no desk to seat its own employee at: only the crew who look
                // after racks start there, on the payroll. Anyone else accepted for it (an offer made before this rule) is not hired to a door
                // they could never work at: the applicant withdraws and the player is told to post the job at a firm's office.
                bool shifts = TalentGame.Shifts(at);
                if (!HiringRules.Seats(shifts, s.P.Def))
                {
                    a.Stage = (int)ApplyStage.Withdrawn;
                    Tell(NotificationType.Warning, "reallife_hire_note_start_nowhere", Data("name", s.P.Name, "business", TalentGame.NameOf(at), "role", TechText.Role(s.P.Role)),
                        TabApplicants, RolesApp.ApplicantRow + a.Id);
                    Logger?.Warn("Tech: " + s.P.Name + " (" + s.P.Def.Key + ") was to start at " + TalentGame.NameOf(at)
                                 + ", which has no desks or shifts for the game's employee; the applicant has withdrawn.");
                    continue;
                }
                bool payroll = HiringRules.OnPayroll(s.P.Def, ad.Work, ad.CrewSearch, shifts);
                bool ok, seating = false;
                if (payroll)
                {
                    ok = StartPayroll(s, ad, a, day);
                }
                else
                {
                    EmployeeInstance candidate = HiringGame.Candidate(s, at, null);
                    ok = candidate != null && HiringGame.Hire(candidate, a.Offer);
                    if (candidate != null && !ok)
                    {
                        HiringGame.Discard(candidate);   // not left waiting in the staff app, to be hired a second time or to expire there
                    }
                    if (ok)
                    {
                        File(HiringGame.Id(candidate), s.P, day, ad.Work, true);   // a hire's role is never dropped for want of room
                        HiringGame.Arrived(candidate, at, s.P.Name, day);
                        seating = SeatsNew(candidate, at);   // the hour's pass gives them a desk and shifts; the note below says so
                    }
                }
                if (!ok)
                {
                    if (day >= a.Start + HiringCatalogue.StartTries)
                    {
                        a.Stage = (int)ApplyStage.Withdrawn;   // said, not tried for ever in silence
                        Tell(NotificationType.Warning, "reallife_hire_note_start_failed", Data("name", s.P.Name, "business", TalentGame.NameOf(at)), TabApplicants,
                            RolesApp.ApplicantRow + a.Id);
                        Logger?.Info("Tech: " + s.P.Name + " could not start at " + TalentGame.NameOf(at) + " in " + HiringCatalogue.StartTries + " day(s); the applicant has withdrawn.");
                    }
                    continue;   // tried again tomorrow
                }
                if (ad.CrewSearch)
                {
                    ad.Hired++;
                    PayCrewFee(ad, at);
                }
                else if (ad.Search && ad.FeePaid < ad.Fee)
                {
                    TalentGame.Cost(ad.Fee - ad.FeePaid, HiringGame.SearchKey, at, TalentGame.NameOf(at), false, true);
                    ad.FeePaid = ad.Fee;
                }
                a.Stage = (int)ApplyStage.Started;
                s.Taken = true;
                n++;
                Tell(NotificationType.Success, payroll ? "reallife_hire_note_started_payroll" : seating ? "reallife_hire_note_started_seat" : "reallife_hire_note_started",
                    Data("name", s.P.Name, "business", TalentGame.NameOf(at), "role", TechText.Role(s.P.Role)), TabTeam, null);
            }
            return n;
        }

        private bool StartPayroll(Seeker s, JobAd ad, Applicant a, int day)
        {
            if (_talent == null || _talent.PayrollCount() >= TalentStore.PayrollMost)
            {
                return false;   // the mod's own payroll is full: no other file counts, so the game's employees, however many, never fill it
            }
            Profile p = Copy(s.P);
            p.Id = "pro:" + _talent.NextPro++;
            p.Main = s.P.Main;
            p.Name = s.P.Name;
            p.Wage = Math.Max(a.Offer, TalentCatalogue.RateLeast);
            p.Place = ad.Place;
            p.Work = ad.Work;
            p.Joined = day;
            p.LevelDay = day;
            p.ReviewDay = TalentRules.FirstReview(day, Year);
            p.Morale = TalentCatalogue.Clamp(550 + s.Fit / 4, 0, 1000);
            _talent.People.Add(p);
            return true;
        }

        private static Profile Copy(Profile from)
        {
            return new Profile
            {
                Role = from.Role, Level = from.Level, A = from.A, B = from.B, Main = from.Main, YearsDays = from.YearsDays, School = from.School, Certs = from.Certs,
                Record = from.Record, Female = from.Female, Age = from.Age, Name = from.Name
            };
        }

        /// <summary>
        /// A file made ahead for a candidate of the game's: the people part takes it when they are hired. It is the only thing that carries the role a hire
        /// was made for (a data engineer hired for an AI lab is a programmer to the game), so the file of a hire is always kept: where the files of the
        /// office's waiting candidates fill the table the oldest of them is let go to make room (<paramref name="hire"/>), and those candidates, hired
        /// later, are given a role as any employee of the game's is. A file for a candidate only waiting is not made over the bound.
        /// </summary>
        private void File(string candidateId, Profile from, int day, int work, bool hire = false)
        {
            if (string.IsNullOrEmpty(candidateId) || _hiring.CandidateOf(candidateId) != null)
            {
                return;
            }
            if (_hiring.Candidates.Count >= HiringCatalogue.CandidatesMost)
            {
                if (!hire)
                {
                    return;
                }
                _hiring.Candidates.RemoveAt(0);   // the oldest: files are added in the order they are made
            }
            Profile p = Copy(from);
            p.Id = candidateId;
            p.Work = TalentCatalogue.Clamp(work, 0, 1);
            _hiring.Candidates.Add(new CandidateFile { Id = candidateId, P = p, Day = day });
        }

        /// <summary>The file made ahead for a candidate of the game's who is now an employee; null if there is none.</summary>
        internal Profile Ahead(string employeeId)
        {
            if (!_hiringOn || _hiring == null)
            {
                return null;
            }
            CandidateFile c = _hiring.CandidateOf(employeeId);
            if (c == null)
            {
                return null;
            }
            _hiring.Candidates.Remove(c);
            return c.P;
        }

        // The recruitment office: each campaign for a professional skill brings extra seekers (HiringRules.OfficeBonus) for
        // the roles the business wants, a share each day it runs.
        private int Office(int day)
        {
            HiringGame.Campaigns(_campaigns);
            int made = 0;
            for (int i = 0; i < _campaigns.Count; i++)
            {
                RecruitmentCampaign game = _campaigns[i];
                string key = HiringGame.KeyOf(game);
                OfficeCampaign c = null;
                for (int k = 0; k < _hiring.Campaigns.Count && c == null; k++)
                {
                    c = _hiring.Campaigns[k].Key == key ? _hiring.Campaigns[k] : null;
                }
                if (c == null)
                {
                    HiringGame.Days(game, out int from, out int to);
                    c = new OfficeCampaign
                    {
                        Key = key, Place = HiringGame.Place(game.businessAddress), Agency = HiringGame.Place(game.agencyAddress),
                        Skill = game.skillRequirement.skillName, From = Math.Max(day, from), To = Math.Max(day, to), Planned = HiringRules.OfficeBonus(game.amountOfCandidates)
                    };
                    if (_hiring.Campaigns.Count >= 16)
                    {
                        _hiring.Campaigns.RemoveAt(0);
                    }
                    _hiring.Campaigns.Add(c);
                    Tell(NotificationType.Info, "reallife_hire_note_office", Data("count", c.Planned.ToString()), TabTeam, null);
                }
                if (day < c.From || c.Delivered >= c.Planned)
                {
                    continue;
                }
                BuildingRegistration business = TalentGame.Find(c.Place);
                if (business == null)
                {
                    continue;
                }
                int wantedCount = WantedRoles(TalentGame.TypeOf(business), _wanted);
                int left = c.Planned - c.Delivered, daysLeft = Math.Max(1, c.To - day + 1);
                int today = (left + daysLeft - 1) / daysLeft;
                for (int k = 0; k < today; k++)
                {
                    Seeker s = HiringRules.ForOffice(_hiring, c.Skill, _wanted, wantedCount);
                    if (s == null)
                    {
                        int role = TalentRules.Pick(c.Skill, _wanted, wantedCount, _hiring.Seed, _hiring.NextId);
                        if (role < 0)
                        {
                            break;
                        }
                        s = HiringRules.NewSeeker(_hiring.Seed, _hiring.Next(), day, false, role, -1, _rate, 1000, _districts.Count > 0 ? _districts[0] : string.Empty);
                        s.P.Main = Math.Max(s.P.Main, HiringCatalogue.OfficeSkillFloor * 1000);
                        HiringGame.Name(s, NameSet());
                    }
                    EmployeeInstance candidate = HiringGame.Candidate(s, business, game.agencyAddress);
                    if (candidate == null)
                    {
                        break;
                    }
                    File(HiringGame.Id(candidate), s.P, day, (int)Arrangement.OnSite);
                    s.Taken = true;
                    c.Delivered++;
                    made++;
                }
            }
            for (int k = _hiring.Campaigns.Count - 1; k >= 0; k--)
            {
                if (day > _hiring.Campaigns[k].To + 7)
                {
                    _hiring.Campaigns.RemoveAt(k);
                }
            }
            return made;
        }

        // A file made ahead for each of the office's own candidates; files older than ten days are dropped.
        private void Files(int day)
        {
            HiringGame.OfficeCandidates(_candidates);
            for (int i = 0; i < _candidates.Count; i++)
            {
                EmployeeInstance e = _candidates[i];
                if (_hiring.CandidateOf(e.id) != null)
                {
                    continue;
                }
                string skill = TalentGame.Skill(e);
                int main = TalentGame.MainPoints(e);
                BuildingRegistration at = TalentGame.Business(e);
                int wantedCount = WantedRoles(TalentGame.TypeOf(at), _wanted);
                int n = TechRandom.Of(e.id);
                int role = TalentRules.Pick(skill, _wanted, wantedCount, _hiring.Seed, n);
                if (role < 0)
                {
                    continue;
                }
                Profile p = TalentRules.Make(_hiring.Seed, n, role, TalentRules.LevelFor(main, TalentCatalogue.Role(role)), day);
                p.A = TalentCatalogue.Clamp(main + TechRandom.Range(_hiring.Seed, n, 81, 0, -6, 10), 1, 100) * 1000;
                p.B = TalentCatalogue.Clamp(main + TechRandom.Range(_hiring.Seed, n, 82, 0, -10, 6), 1, 100) * 1000;
                p.Record = false;
                File(e.id, p, day, (int)Arrangement.OnSite);
            }
            for (int i = _hiring.Candidates.Count - 1; i >= 0; i--)
            {
                if (day - _hiring.Candidates[i].Day > 10)
                {
                    _hiring.Candidates.RemoveAt(i);
                }
            }
        }

        /// <summary>The going rate for a role at a level, cents an hour: the game's wage at the middle of the level's band, by the shortage.</summary>
        internal int GoingFor(int role, int level)
        {
            RoleDef r = TalentCatalogue.Role(role);
            level = TalentCatalogue.Clamp(level, r.LeastLevel, r.MostLevel);
            int mid = (TalentCatalogue.LevelSkillLeast[level] + TalentCatalogue.LevelSkillMost[level]) / 2;
            int shortage = _hiringOn ? HiringRules.Shortage(_hiring, r.Family, Save != null ? Save.Day : 0) : 1000;
            return TalentRules.Going(TalentGame.GameRate(r.GameSkill, mid), r, shortage, 0);
        }

        /// <summary>The text told when a job is posted or a search briefed for a role the place cannot seat (a data engineer at a data centre).</summary>
        internal const string SeatRefusal = "reallife_hire_no_seat";

        /// <summary>The text told when an ad is posted at the most ads open at once; the page's button shows it, and <see cref="PostAd"/> goes by the same count.</summary>
        internal const string AdsMostRefusal = "reallife_hire_ads_most";

        /// <summary>The text told when a search firm is briefed at the most senior searches open at once; the page's button shows it, and <see cref="StartSearch"/> goes by the same count.</summary>
        internal const string SearchesMostRefusal = "reallife_hire_searches_most";

        /// <summary>Ads on the board that still run: what the most open at once (<see cref="HiringCatalogue.AdsMost"/>) counts.</summary>
        internal int AdsOpen()
        {
            int open = 0;
            for (int i = 0; _hiringOn && Save != null && i < _hiring.Ads.Count; i++)
            {
                open += !_hiring.Ads[i].Search && _hiring.Ads[i].To > Save.Day ? 1 : 0;
            }
            return open;
        }

        /// <summary>Senior searches waiting to deliver or with candidates still in play: what the most open at once (<see cref="HiringCatalogue.SearchesMost"/>) counts.</summary>
        internal int SearchesOpen()
        {
            int open = 0;
            for (int i = 0; _hiringOn && i < _hiring.Ads.Count; i++)
            {
                JobAd ad = _hiring.Ads[i];
                open += ad.Search && !ad.CrewSearch && (ad.Came == 0 || AnyLive(ad.Id)) ? 1 : 0;
            }
            return open;
        }

        /// <summary>Why no ad can be posted now, a text's key, or null: the board holds as many as it takes.
        /// Said by the page's button (its Why); <see cref="PostAd"/> goes by the same count.</summary>
        internal string AdRefusal() => AdsOpen() >= HiringCatalogue.AdsMost ? AdsMostRefusal : null;

        /// <summary>Why no search firm can be briefed now, a text's key, or null: as many senior searches are open as
        /// are taken. Said by the page's button (its Why); <see cref="StartSearch"/> goes by the same count.</summary>
        internal string SearchRefusal() => SearchesOpen() >= HiringCatalogue.SearchesMost ? SearchesMostRefusal : null;

        /// <summary>True if the business at a place key can seat the role: a data centre has no desks, so only its rack crew; any other business any role.</summary>
        internal bool CanSeat(string place, int role) => HiringRules.Seats(TalentGame.Shifts(TalentGame.Find(place)), TalentCatalogue.Role(role));

        /// <summary>An ad posted on the jobs board, paid now by the business. False if there is no room or the cash does not cover it.</summary>
        internal bool PostAd(string place, int role, int level, int payLeast, int payMost, int minSkill, int work, int days, bool boost, int posts = 1)
        {
            if (!_hiringOn || Save == null)
            {
                return false;
            }
            BuildingRegistration at = TalentGame.Find(place);
            RoleDef r = TalentCatalogue.Role(role);
            if (AdRefusal() != null || at == null)   // silent: the page's button says why (its Why) and the firm manager tries again later
            {
                return false;
            }
            if (!HiringRules.Seats(TalentGame.Shifts(at), r))
            {
                Notifications.ShowError(SeatRefusal);
                return false;
            }
            if (work == (int)Arrangement.Remote && !r.Remote)
            {
                work = (int)Arrangement.Hybrid;
            }
            int cost = Prices.At(HiringRules.AdCost(days, boost));
            if (!HiringGame.Pay(cost * 100, HiringGame.AdKey, at, TalentGame.NameOf(at)))
            {
                Notifications.ShowInsufficientMoney();
                return false;
            }
            _hiring.Ads.Add(new JobAd
            {
                Id = _hiring.Next(), Place = place, Role = r.Id, Level = TalentCatalogue.Clamp(level, r.LeastLevel, r.MostLevel), PayLeast = payLeast,
                PayMost = Math.Max(payLeast, payMost), MinSkill = minSkill, Work = work, From = Save.Day, To = Save.Day + days, Boost = boost,
                Posts = TalentCatalogue.Clamp(posts, 1, HireOffers.PostsMost)
            });
            Changed();
            return true;
        }

        /// <summary>An ad taken down early: nobody new applies; who has applied stays.</summary>
        internal void CloseAd(int id)
        {
            JobAd ad = _hiringOn ? _hiring.AdOf(id) : null;
            if (ad != null && Save != null && ad.To > Save.Day)
            {
                ad.To = Save.Day;
                Changed();
            }
        }

        internal Applicant ApplicantOf(int id) => _hiringOn ? _hiring.ApplicantOf(id) : null;

        internal void Shortlist(int id, bool keep)
        {
            Applicant a = ApplicantOf(id);
            if (a != null && a.Live && a.Stage < (int)ApplyStage.Offered)
            {
                a.Stage = keep ? Math.Max(a.Stage, (int)ApplyStage.Shortlisted) : (int)ApplyStage.Rejected;
                Changed();
            }
        }

        /// <summary>References asked for (they say how the CV holds up) or a background check run (a past conviction shows), paid now.</summary>
        internal bool Check(int id, bool background)
        {
            Applicant a = ApplicantOf(id);
            JobAd ad = a != null ? _hiring.AdOf(a.Ad) : null;
            BuildingRegistration at = ad != null ? TalentGame.Find(ad.Place) : null;
            if (a == null || at == null || !a.Live || (background ? a.Background : a.Refs))
            {
                return false;
            }
            int cost = Prices.At(background ? HiringCatalogue.BackgroundCost : HiringCatalogue.ReferencesCost);
            if (!HiringGame.Pay(cost * 100, HiringGame.ChecksKey, at, TalentGame.NameOf(at)))
            {
                Notifications.ShowInsufficientMoney();
                return false;
            }
            if (background)
            {
                a.Background = true;
            }
            else
            {
                a.Refs = true;
            }
            Changed();
            return true;
        }

        internal bool Interview(int id)
        {
            Applicant a = ApplicantOf(id);
            Seeker s = a != null ? _hiring.SeekerOf(a.Seeker) : null;
            if (a == null || s == null || !a.Live || a.Stage >= (int)ApplyStage.Offered || _interview == null || _interview.Active)
            {
                return false;
            }
            return _interview.Begin(a, s, _hiring.AdOf(a.Ad));
        }

        /// <summary>An offer made at a pay; they answer the next day. False, and nothing changed, when one cannot be made (it is made already, answered or over).</summary>
        internal bool MakeOffer(int id, int cents)
        {
            Applicant a = ApplicantOf(id);
            Seeker s = a != null ? _hiring.SeekerOf(a.Seeker) : null;
            if (a == null || s == null || !a.Live || a.Stage >= (int)ApplyStage.Offered || Save == null || cents <= 0)
            {
                return false;
            }
            HiringRules.Offer(a, cents, Save.Day);
            // The offer is not the hire: the answer comes the next day, and a press that shows nothing reads as a button that did nothing.
            Tell(NotificationType.Info, "reallife_hire_note_offered", Data("name", s.P.Name, "amount", TechText.Rate(cents)), TabApplicants, RolesApp.ApplicantRow + a.Id);
            Changed();
            return true;
        }

        /// <summary>Their counter taken: the offer is raised to it and they accept at once.</summary>
        internal void TakeCounter(int id)
        {
            Applicant a = ApplicantOf(id);
            Seeker s = a != null ? _hiring.SeekerOf(a.Seeker) : null;
            if (a == null || s == null || a.Stage != (int)ApplyStage.Countered || Save == null)
            {
                return;
            }
            a.Offer = a.Counter;
            a.Stage = (int)ApplyStage.Accepted;
            a.Start = Save.Day + (s.Employed ? Math.Max(HiringCatalogue.StartLeast, s.Notice) : HiringCatalogue.StartLeast);
            Tell(NotificationType.Success, "reallife_hire_note_accepted", Data("name", s.P.Name, "day", a.Start.ToString()), TabApplicants, RolesApp.ApplicantRow + a.Id);
            Changed();
        }

        /// <summary>Why an accepted applicant's notice cannot be bought out now, a text's key, or null when it can.</summary>
        internal string BuyoutRefusal(Applicant a, Seeker s)
        {
            if (!_hiringOn || Save == null)
            {
                return "reallife_hire_buyout_off";
            }
            switch (HiringRules.CanBuyOut(a, s, Save.Day))
            {
                case HiringRules.Buyable: return null;
                case HiringRules.BuyoutNotEmployed: return "reallife_hire_buyout_not_employed";
                default: return "reallife_hire_buyout_soon";
            }
        }

        /// <summary>
        /// An accepted hire's notice bought out: their employer is paid by the business they join (refused whole if its cash does not cover
        /// it) and they start tomorrow. The price is worked out again here, never taken from the page: a day that passed while the question
        /// was open saves a day less and costs less, never more. False, with the reason told, when it cannot be done.
        /// </summary>
        internal bool BuyOutNotice(int id)
        {
            Applicant a = ApplicantOf(id);
            Seeker s = a != null ? _hiring.SeekerOf(a.Seeker) : null;
            string refusal = BuyoutRefusal(a, s);
            if (refusal != null)
            {
                Notifications.Show(NotificationType.Error, refusal, Data("name", s != null ? s.P.Name : "-", "day", a != null ? a.Start.ToString() : "-"), 6f);
                return false;
            }
            JobAd ad = _hiring.AdOf(a.Ad);
            BuildingRegistration at = ad != null ? TalentGame.Find(ad.Place) : null;
            if (at == null)
            {
                Notifications.Show(NotificationType.Error, "reallife_hire_buyout_gone", Data("name", s.P.Name), 6f);   // the business is no longer the player's: the start will say so
                return false;
            }
            int day = Save.Day, before = a.Start;
            int price = HiringRules.BuyoutQuote(a, s, day);
            if (!HiringGame.Pay(price, HiringGame.BuyoutKey, at, s.P.Name))
            {
                Notifications.Show(NotificationType.Error, "reallife_hire_buyout_short", Data("name", s.P.Name, "amount", TechText.Cents(price), "business", TalentGame.NameOf(at)), 6f);
                return false;
            }
            HiringRules.BuyOut(a, s, day);
            Tell(NotificationType.Success, "reallife_hire_note_buyout", Data("name", s.P.Name, "amount", TechText.Cents(price), "day", a.Start.ToString()), TabApplicants,
                RolesApp.ApplicantRow + a.Id);
            BuyoutCheck(s.P.Name, day, before, a.Start, HiringRules.BuyoutStart(day), price, a.Offer);
            Changed();
            return true;
        }

        // One line a buy out, the player's or a rival's: the days the notice was cut by, the price booked against the rule's price for
        // those days at the pay, and the day it now ends against the day wanted.
        private void BuyoutCheck(string who, int day, int end, int now, int wanted, int price, int centsHour)
        {
            if (!Verbose)
            {
                return;
            }
            int saved = HiringRules.BuyoutDays(end, now), rule = HiringRules.BuyoutPrice(saved, centsHour);
            bool ok = saved > 0 && now == wanted && price == rule;
            Logger?.Info("Tech check (notice buy out, " + who + ", day " + day + "): " + saved + " day(s) saved, day " + end + " to day " + now + " (" + wanted + " wanted), "
                         + price + " cents booked against " + rule + " by the rule at " + centsHour + " cents an hour: " + (ok ? "PASS" : "FAIL"));
        }

        internal void WalkAway(int id)
        {
            Applicant a = ApplicantOf(id);
            if (a != null && a.Live && a.Stage != (int)ApplyStage.Accepted)
            {
                a.Stage = (int)ApplyStage.Rejected;
                Changed();
            }
        }

        /// <summary>A search firm briefed for a senior role: a third of the fee now, the rest on a hire. False without room or cash.</summary>
        internal bool StartSearch(string place, int role, int level)
        {
            if (!_hiringOn || Save == null)
            {
                return false;
            }
            BuildingRegistration at = TalentGame.Find(place);
            RoleDef r = TalentCatalogue.Role(role);
            level = TalentCatalogue.Clamp(Math.Max(level, HiringCatalogue.SearchLeastLevel), r.LeastLevel, r.MostLevel);
            if (SearchRefusal() != null || at == null || level < HiringCatalogue.SearchLeastLevel)   // silent: the page's button says why (its Why)
            {
                return false;
            }
            if (!HiringRules.Seats(TalentGame.Shifts(at), r))
            {
                Notifications.ShowError(SeatRefusal);   // a search firm's data engineer would reach a data centre with no desk to sit at
                return false;
            }
            SearchQuote(role, level, out int fee, out int retainer);
            if (!HiringGame.Pay(retainer, HiringGame.SearchKey, at, TalentGame.NameOf(at)))
            {
                Notifications.ShowInsufficientMoney();
                return false;
            }
            int day = Save.Day;
            _hiring.Ads.Add(new JobAd
            {
                Id = _hiring.Next(), Place = place, Role = r.Id, Level = level, PayLeast = 0, PayMost = 0, Work = (int)Arrangement.OnSite, From = day,
                To = day + HiringCatalogue.ApplicantDays, Search = true, Fee = fee, FeePaid = retainer,
                Due = day + TechRandom.Range(_hiring.Seed, _hiring.NextId, 43, 0, HiringCatalogue.SearchDaysLeast, HiringCatalogue.SearchDaysMost)
            });
            Changed();
            return true;
        }

        /// <summary>What a search for a role at a level would cost: the fee and the retainer, cents.</summary>
        internal void SearchQuote(int role, int level, out int fee, out int retainer)
        {
            fee = HiringRules.SearchFee(GoingFor(role, Math.Max(level, HiringCatalogue.SearchLeastLevel)) * (10000 + HiringCatalogue.EmployedPremiumBp) / 10000);
            retainer = HiringRules.Retainer(fee);
        }

        /// <summary>Crew searches waiting to deliver or with candidates still in play, beside the senior searches.</summary>
        internal int CrewSearchesOpen()
        {
            int open = 0;
            for (int i = 0; _hiringOn && i < _hiring.Ads.Count; i++)
            {
                JobAd ad = _hiring.Ads[i];
                open += ad.CrewSearch && (ad.Came == 0 || AnyLive(ad.Id)) ? 1 : 0;
            }
            return open;
        }

        /// <summary>Why a data centre's crew cannot be briefed now, a text's key, or null: headquarters to brief it, room among the searches, a centre that is the player's.</summary>
        internal string CrewRefusal(string centre)
        {
            if (!_hiringOn || Save == null)
            {
                return "reallife_crew_off";
            }
            if (CentreOf(centre) == null || TalentGame.Find(centre) == null)
            {
                return "reallife_crew_no_centre";
            }
            if (HiringGame.Headquarters() == null)
            {
                return "reallife_crew_no_hq";
            }
            return CrewSearchesOpen() >= HiringCatalogue.CrewSearchesMost ? "reallife_crew_most" : null;
        }

        /// <summary>
        /// A search firm briefed from headquarters for a data centre's crew: technicians or network engineers, junior to staff level,
        /// so many of them. A third of the fee now, at headquarters; a share on each hire, who starts at that centre. False without
        /// headquarters, room or cash, with the reason told.
        /// </summary>
        internal bool StartCrewSearch(string centre, int role, int level, int count)
        {
            string refusal = CrewRefusal(centre);
            if (refusal != null)
            {
                Notifications.ShowError(refusal);
                return false;
            }
            role = HiringRules.CrewRole(role) ? role : TalentCatalogue.Technician;
            level = HiringRules.CrewLevel(role, level);
            count = TalentCatalogue.Clamp(count, 1, HiringCatalogue.CrewMost);
            BuildingRegistration hq = HiringGame.Headquarters();
            CrewQuote(role, level, count, out int fee, out int retainer, out _);
            if (!HiringGame.Pay(retainer, HiringGame.SearchKey, hq, TalentGame.NameOf(hq)))
            {
                Notifications.ShowInsufficientMoney();
                return false;
            }
            int day = Save.Day;
            _hiring.Ads.Add(new JobAd
            {
                Id = _hiring.Next(), Place = centre, Role = role, Level = level, Work = (int)Arrangement.OnSite, From = day, To = day + HiringCatalogue.ApplicantDays,
                Search = true, Fee = fee, FeePaid = retainer, Crew = count,
                Due = day + TechRandom.Range(_hiring.Seed, _hiring.NextId, 45, 0, HiringCatalogue.CrewDaysLeast, HiringCatalogue.CrewDaysMost)
            });
            Logger?.Info("Tech: headquarters at " + TalentGame.NameOf(hq) + " briefed a search firm for " + count + " " + TalentCatalogue.Role(role).Key + "(s) at level " + level
                         + " for the data centre at " + centre + ": fee " + fee + " cents, " + retainer + " now.");
            Changed();
            ChangedTech();
            return true;
        }

        /// <summary>What a crew search would cost, cents: the whole fee, the retainer and the fee a hire.</summary>
        internal void CrewQuote(int role, int level, int count, out int fee, out int retainer, out int each)
        {
            level = HiringRules.CrewLevel(role, level);
            each = HiringRules.CrewFeeEach(GoingFor(role, level), level);
            fee = (int)System.Math.Min(int.MaxValue, (long)each * TalentCatalogue.Clamp(count, 1, HiringCatalogue.CrewMost));
            retainer = HiringRules.CrewRetainer(fee);
        }

        // A crew hire's share of the fee, taken whatever the cash (as the senior search's rest is): at headquarters, at the centre if there is none now.
        private void PayCrewFee(JobAd ad, BuildingRegistration centre)
        {
            int due = HiringRules.CrewDue(ad);
            if (due <= 0)
            {
                return;
            }
            BuildingRegistration hq = HiringGame.Headquarters() ?? centre;
            TalentGame.Cost(due, HiringGame.SearchKey, hq, TalentGame.NameOf(hq), false, true);
            ad.FeePaid += due;
        }

        /// <summary>
        /// Why a search cannot be rushed now, a text's key, or null when it can: the option or the hiring switched off, its candidates already in,
        /// or its candidates due tomorrow with no day left to save.
        /// </summary>
        internal string RushRefusal(JobAd ad)
        {
            if (!_hiringOn || Save == null || !Settings.TechSearchRush)
            {
                return "reallife_hire_rush_off";
            }
            switch (HiringRules.CanRush(ad, Save.Day))
            {
                case HiringRules.Rushable: return null;
                case HiringRules.RushTooSoon: return "reallife_hire_rush_soon";
                default: return "reallife_hire_rush_delivered";
            }
        }

        /// <summary>
        /// A search rushed: its candidates are brought forward to tomorrow, and the business it is for (headquarters, for a crew) pays the firm a share
        /// of the fee for each day saved, refused whole if its cash does not cover it. The price is worked out again here, never taken from the page: a
        /// day that passed while the question was open saves a day less and costs less, never more. False, with the reason told, when it cannot be done.
        /// </summary>
        internal bool RushSearch(int id)
        {
            JobAd ad = _hiringOn && _hiring != null ? _hiring.AdOf(id) : null;
            string role = ad != null ? TechText.Role(ad.Role) : "-";
            string refusal = RushRefusal(ad);
            if (refusal != null)
            {
                Notifications.Show(NotificationType.Error, refusal, Data("role", role), 6f);
                return false;
            }
            BuildingRegistration centre = TalentGame.Find(ad.Place);
            BuildingRegistration at = ad.CrewSearch ? (HiringGame.Headquarters() ?? centre) : centre;
            if (at == null)
            {
                Notifications.Show(NotificationType.Error, "reallife_hire_rush_gone", Data("role", role), 6f);   // the business is no longer the player's
                return false;
            }
            int day = Save.Day, was = ad.Due;
            int price = HiringRules.RushQuote(ad, day);
            if (!HiringGame.Pay(price, HiringGame.RushKey, at, role))
            {
                Notifications.Show(NotificationType.Error, "reallife_hire_rush_short", Data("role", role, "amount", TechText.Cents(price), "business", TalentGame.NameOf(at)), 6f);
                return false;
            }
            HiringRules.Rush(ad, day);
            Tell(NotificationType.Success, "reallife_hire_note_rush", Data("role", role, "amount", TechText.Cents(price), "day", ad.Due.ToString()), TabSearch, null);
            RushCheck(role, day, was, ad.Due, HiringRules.RushDelivery(day), price, ad.Fee);
            Changed();
            return true;
        }

        // One line a rush: the days the search was brought forward by, the price booked against the rule's price for those days at its fee, and the
        // day its candidates now come against the day wanted.
        private void RushCheck(string role, int day, int was, int now, int wanted, int price, int fee)
        {
            if (!Verbose)
            {
                return;
            }
            int saved = HiringRules.RushDays(was, now), rule = HiringRules.RushPrice(fee, saved);
            bool ok = saved > 0 && now == wanted && price == rule;
            Logger?.Info("Tech check (search rush, " + role + ", day " + day + "): " + saved + " day(s) saved, day " + was + " to day " + now + " (" + wanted + " wanted), "
                         + price + " cents booked against " + rule + " by the rule at a fee of " + fee + " cents: " + (ok ? "PASS" : "FAIL"));
        }

        internal int ShortageOf(Family family) => _hiringOn && Save != null ? HiringRules.Shortage(_hiring, family, Save.Day) : 1000;
    }
}

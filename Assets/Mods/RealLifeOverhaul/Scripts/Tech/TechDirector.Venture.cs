using System;
using System.Collections.Generic;
using System.Globalization;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The venture part: the city's startups and venture firms, the player as an investor, and the player's firms raising. Each
    /// game day, after the firms'.
    /// </summary>
    public sealed partial class TechDirector
    {
        public const int TabStartups = 3, TabFunding = 4;

        private readonly List<VentureNote> _ventureNotes = new List<VentureNote>(8);
        private VentureFile _venture;
        private bool _ventureOn;
        private VentureMeeting _pitch;

        /// <summary>The venture part's file; null while it is off.</summary>
        public VentureFile Ventures => _ventureOn ? _venture : null;

        /// <summary>The AI wave today, thousandths.</summary>
        public int HypeNow => _venture != null && Save != null ? VentureRules.Hype(_venture.Seed, Save.Day, Year) : 1000;

        public bool FundOpen => _ventureOn && _venture.Fund.Open;

        public long FundCash => _ventureOn ? Level(_venture.Fund.Cash) : 0;

        /// <summary>An amount written at the start's prices, at today's.</summary>
        internal long Level(long cents) => cents * Prices.Level / 1000;

        private void StartVenture()
        {
            GameInstance save = Save;
            VentureFile file = VentureStore.Load(save.modData, out int version);
            bool fresh = file == null;
            if (fresh)
            {
                file = new VentureFile { Seed = new System.Random().Next(1, int.MaxValue), FirstDay = save.Day };
            }
            _venture = file;
            _ventureOn = true;
            LoadTerms();
            CatchUpMoves(MoveRules.PartVenture);
            FollowMoves();
            NoteOptions();
            StartMoney();
            StartFounding();
            StartExitStock();
            StartRivalry();
            if (_pitch == null)
            {
                _pitch = new VentureMeeting(this);
            }
            if (fresh)
            {
                int hype = VentureRules.Hype(file.Seed, save.Day, Year);
                HashSet<string> names = NameSet();
                for (int i = 0; i < 6; i++)
                {
                    Startup s = VentureRules.Born(file, save.Day - i * 20, hype);
                    s.Founder = VentureGame.Founder(names);
                    file.Startups.Add(s);
                }
            }
            StartExits();
            StartGains();
            CatchUpMoves(MoveRules.PartExits);   // every file that keeps a firm under its building's place is loaded now: the moves they missed are followed
            CatchUpMoves(MoveRules.PartTerms);
            Logger?.Info("Tech: startups " + (fresh ? "opened for this save" : "loaded (version " + version + ")") + " on day " + save.Day + ": " + _venture.Startups.Count + " startup(s), "
                         + _venture.Caps.Count + " firm(s) of the player's with investors.");
        }

        private void StopVenture(bool keep)
        {
            if (!_ventureOn)
            {
                return;
            }
            if (keep && Save != null && _venture != null)
            {
                WriteVenture(Save.modData);
            }
            _pitch?.End();
            StopExitStock(keep);
            StopRivalry();
            StopFounding();
            StopExits(keep);
            StopGains(keep);
            StopMoney();
            _ventureOn = false;
        }

        private void WriteVenture(Dictionary<string, string> data)
        {
            if (_venture != null && data != null)
            {
                data[VentureStore.Key] = VentureStore.Write(_venture);
                WriteTerms(data);
                WriteFounding(data);
                WriteExitStock(data);
                WriteExits(data);
                WriteGains(data);
                WriteRivalry(data);
            }
        }

        private void VentureDay(int day)
        {
            if (_venture.LastDay >= day)
            {
                return;
            }
            float started = Time.realtimeSinceStartup;
            int cycle = HiringGame.Cycle, hype = VentureRules.Hype(_venture.Seed, day, Year), mood = VentureRules.Mood(cycle);
            _ventureNotes.Clear();
            int alive = 0;
            for (int i = 0; i < _venture.Startups.Count; i++)
            {
                alive += _venture.Startups[i].Alive ? 1 : 0;
            }
            if (alive < VentureCatalogue.StartupsMost && TechRandom.Mille(_venture.Seed, day, 3) < VentureCatalogue.BirthChance * mood / 1000)
            {
                Startup s = VentureRules.Born(_venture, day, hype);
                s.Founder = VentureGame.Founder(NameSet());
                _venture.Startups.Add(s);
                if (s.Sector == (int)Venture.Ai)
                {
                    Story("reallife_tech_news_ai_founded", "name", s.Name, "founder", s.Founder);
                }
            }
            bool canPay = VentureGame.Cash >= Level(VentureCatalogue.TicketLeast) || FundCash >= Level(VentureCatalogue.TicketLeast);
            for (int i = 0; i < _venture.Startups.Count; i++)
            {
                if (RivalryBridges.HeldNow(_venture.Startups[i].Id) && VentureRules.HeldWhole(_venture.Startups[i]))
                {
                    VentureRules.HeldDay(_venture.Startups[i], cycle, hype);   // the player's own: it grows and is never raised for, sold, listed or failed
                    continue;
                }
                VentureRules.Day(_venture, _venture.Startups[i], day, cycle, hype, canPay, _ventureNotes);
            }
            for (int i = 0; i < _ventureNotes.Count; i++)
            {
                Heard(_ventureNotes[i], day);
            }
            for (int i = _venture.Startups.Count - 1; i >= 0; i--)
            {
                Startup s = _venture.Startups[i];
                if (!s.Alive && day - s.LastRound > 60)
                {
                    _venture.Startups.RemoveAt(i);
                }
                else if (s.Ask != null && day > s.Ask.Lapse)
                {
                    s.Ask = null;
                }
            }
            CapsDay(day, mood);
            ExitsDay(day);
            ExitStockDay(day);   // after the day's listing, sale or wind down, so the stock and the cap table are brought together once
            FoundingDay(day);
            RivalryDay(day);
            _venture.LastDay = day;
            if (Verbose)
            {
                Logger?.Info("Tech check (startups, day " + day + "): " + _venture.Startups.Count + " startup(s), mood " + mood + ", the AI wave " + hype + ", "
                             + _ventureNotes.Count + " event(s), " + _venture.Caps.Count + " firm(s) of the player's with investors; "
                             + ((Time.realtimeSinceStartup - started) * 1000f).ToString("0.0", CultureInfo.InvariantCulture) + " ms: PASS");
            }
        }

        // What a startup's day did, for the player and the paper; a sale's money paid out to the player's lines.
        private void Heard(VentureNote n, int day)
        {
            Startup s = _venture.StartupOf(n.Startup);
            if (s == null)
            {
                return;
            }
            string row = TechApp.StartupRow + s.Id;
            bool mine = Holds(s);
            switch (n.Kind)
            {
                case VentureRules.NoteRaised:
                    if (mine || n.Amount >= 500000000)
                    {
                        Story("reallife_tech_news_raised", "name", s.Name, "amount", TechText.Cents(Level(n.Amount)));
                    }
                    if (mine)
                    {
                        TellTech(NotificationType.Info, "reallife_vc_note_raised",
                            Data("name", s.Name, "amount", TechText.Cents(Level(n.Amount)), "stage", TechText.RoundName((RoundStage)s.Stage)), TabStartups, row);
                    }
                    break;
                case VentureRules.NoteDown:
                    if (mine)
                    {
                        TellTech(NotificationType.Warning, "reallife_vc_note_down", Data("name", s.Name), TabStartups, row);
                    }
                    break;
                case VentureRules.NotePitch:
                    TellTech(NotificationType.Info, "reallife_vc_note_pitch", Data("name", s.Name, "founder", s.Founder, "amount", TechText.Cents(Level(n.Amount))), TabStartups, row);
                    break;
                case VentureRules.NoteFollowOn:
                    TellTech(NotificationType.Info, "reallife_vc_note_follow_on", Data("name", s.Name, "amount", TechText.Cents(Level(VentureRules.FollowOnAmount(s)))), TabStartups, row);
                    break;
                case VentureRules.NoteFailed:
                case VentureRules.NoteAcquired:
                case VentureRules.NoteAcquihire:
                    long price = SalePrice(s);   // before the payout, which clears every holder's line
                    PayOut(s);
                    if (n.Kind == VentureRules.NoteAcquihire)
                    {
                        FounderTaken(s, day);
                    }
                    bool failed = n.Kind == VentureRules.NoteFailed;
                    Story(failed ? "reallife_tech_news_startup_failed" : "reallife_tech_news_startup_sold", "name", s.Name, "amount", TechText.Cents(Level(price)));
                    if (mine)
                    {
                        TellTech(failed ? NotificationType.Warning : NotificationType.Success, failed ? "reallife_vc_note_failed" : "reallife_vc_note_sold",
                            Data("name", s.Name, "amount", TechText.Cents(Level(n.Amount))), TabStartups, row);
                    }
                    break;
                case VentureRules.NoteListing:
                    PayOut(s);
                    StockCity(s);
                    Story("reallife_tech_news_listing", "name", s.Name, "amount", TechText.Cents(Level(s.Post)));
                    if (mine)
                    {
                        TellTech(NotificationType.Success, "reallife_vc_note_listed", Data("name", s.Name, "amount", TechText.Cents(Level(n.Amount))), TabStartups, row);
                    }
                    break;
            }
        }

        private static bool Holds(Startup s)
        {
            for (int i = 0; i < s.Holders.Count; i++)
            {
                if (s.Holders[i].Players)
                {
                    return true;
                }
            }
            return false;
        }

        private static long SalePrice(Startup s)
        {
            long t = 0;
            for (int i = 0; i < s.Holders.Count; i++)
            {
                t += s.Holders[i].Paid;
            }
            return t;
        }

        // A sale's money to the player: an angel's line to their cash, the fund's to the fund.
        private void PayOut(Startup s)
        {
            PayOutLines(s.Holders, s.Name);
        }

        // The lines of a cap table that were paid by a sale or a buy-out: an angel's to their cash, the fund's to the fund.
        private void PayOutLines(IList<Holder> holders, string name)
        {
            for (int i = 0; i < holders.Count; i++)
            {
                Holder h = holders[i];
                if (h.Paid <= 0)
                {
                    continue;
                }
                if (h.Kind == (int)HolderKind.Angel || h.Kind == (int)HolderKind.Player)
                {
                    VentureGame.Give(Level(h.Paid), VentureGame.ReturnKey, name);
                    GainNotice(name, ExitGains.ForStake(_gains, name, h.Paid, h.Invested, Save.Day, Prices.Level));
                }
                else if (h.Kind == (int)HolderKind.Fund)
                {
                    _venture.Fund.Cash += h.Paid;
                    _venture.Fund.Returned += h.Paid;
                }
                h.Paid = 0;
            }
        }

        /// <summary>A firm's recurring revenue a month, at today's prices, cents.</summary>
        internal long FirmMrr(string place)
        {
            if (!_firmsOn)
            {
                return 0;
            }
            long arr = FirmsRules.Arr(_firmsFile, place);
            Cap c = _ventureOn ? _venture.CapOf(place) : null;
            for (int i = 0; c != null && i < c.Sites.Count; i++)
            {
                arr += FirmsRules.Arr(_firmsFile, c.Sites[i]);   // the firms a board merger folded into its cap table earn for the same owners
            }
            return Level(arr / 12);
        }

        private void CapsDay(int day, int mood)
        {
            _winding.Clear();
            for (int i = 0; i < _venture.Caps.Count; i++)
            {
                Cap c = _venture.Caps[i];
                FirmPlace firm = FirmOf(c.Place);
                if (c.Sites.Count > 0 && !SitesDay(c, ref firm, day))
                {
                    continue;   // its own firm is gone and a firm folded into it stands: it waits a day, or for the market to move its stock, and is not wound down
                }
                if (firm == null)
                {
                    if (StartupMoney.Has(c) && _firmsOn && _firmsFile.FirmAt(c.Place) == null && GoneFor(c, day))
                    {
                        _winding.Add(c);
                    }
                    continue;
                }
                MoneyDay(c, firm, day);
                OptionsDay(c);
                for (int t = c.Sheets.Count - 1; t >= 0; t--)
                {
                    if (day > c.Sheets[t].Lapse)
                    {
                        c.Sheets.RemoveAt(t);
                    }
                }
                if (c.RaiseUntil > 0 && day > c.RaiseUntil && c.Sheets.Count == 0)
                {
                    c.RaiseUntil = 0;
                    TellTech(NotificationType.Info, "reallife_vc_note_raise_ended", Data("firm", firm.File.Name), TabFunding, TechApp.CapRow + c.Place);
                }
                else if (c.RaiseUntil > 0 && day <= c.RaiseUntil && c.Meetings < VentureCatalogue.VcMeetingsMost && TechRandom.Mille(_venture.Seed, day, 81, i) < 450)
                {
                    int vc = NextVc(c, day);
                    if (vc >= 0)
                    {
                        TellTech(NotificationType.Info, "reallife_vc_note_meet", Data("firm", firm.File.Name, "vc", VentureCatalogue.Firms[vc].Name), TabFunding, TechApp.CapRow + c.Place);
                    }
                }
                if (c.Bridge > 0)
                {
                    VentureGame.Pay(Level(VentureRules.BridgeInterest(c.Bridge)), VentureGame.InterestKey, firm.File.Name, firm.Reg, true);
                }
                int review = VentureRules.Review(c, FirmMrr(c.Place) * 1000 / Math.Max(1, Prices.Level), day);
                if (review == 1)
                {
                    TellTech(NotificationType.Success, "reallife_vc_note_target_met", Data("firm", firm.File.Name), TabFunding, TechApp.CapRow + c.Place);
                }
                else if (review == 2)
                {
                    TellTech(NotificationType.Warning, "reallife_vc_note_target_missed", Data("firm", firm.File.Name, "target", TechText.Cents(Level(c.TargetMrr))),
                        TabFunding, TechApp.CapRow + c.Place);
                }
                else if (review == 3)
                {
                    ReplaceChief(c, firm, day);
                }
            }
            for (int i = 0; i < _winding.Count; i++)
            {
                WindDown(_winding[i], string.IsNullOrEmpty(_winding[i].Acc.Name) ? Where(_winding[i].Place) : _winding[i].Acc.Name, day);
            }
            RefreshFloor(day);
        }

        /// <summary>A venture firm that leads at the firm's next stage and would meet it now; -1 for none.</summary>
        internal int NextVc(Cap c, int day)
        {
            int stage = Math.Max(0, c.Stage + 1);
            for (int k = 0; k < VentureCatalogue.FirmCount; k++)
            {
                int vc = (c.Meetings + k + TechRandom.Range(_venture.Seed, day, 82, 0, 0, VentureCatalogue.FirmCount - 1)) % VentureCatalogue.FirmCount;
                VcDef def = VentureCatalogue.Firms[vc];
                if (stage >= def.Least && stage <= def.Most && day >= _venture.ClosedUntil[vc] && !SheetFrom(c, vc))
                {
                    return vc;
                }
            }
            return -1;
        }

        private static bool SheetFrom(Cap c, int vc)
        {
            for (int i = 0; i < c.Sheets.Count; i++)
            {
                if (c.Sheets[i].Vc == vc)
                {
                    return true;
                }
            }
            return false;
        }

        // The board, with a majority, lays off the chief executive and puts one of its choosing on the payroll. With the
        // payroll full it can hire nobody: it keeps the one it has, warns, and replaces them at the next target missed.
        private void ReplaceChief(Cap c, FirmPlace firm, int day)
        {
            if (_talent.PayrollCount() >= TalentStore.PayrollMost)
            {
                VentureRules.ChiefKept(c);
                TellTech(NotificationType.Warning, "reallife_vc_note_target_missed", Data("firm", firm.File.Name, "target", TechText.Cents(Level(c.TargetMrr))),
                    TabFunding, TechApp.CapRow + c.Place);
                return;
            }
            string was = c.Ceo;
            if (!string.IsNullOrEmpty(was))
            {
                LetGo(was, false);
            }
            Profile chief = TalentRules.Make(_venture.Seed, day * 31 + 7, TalentCatalogue.ChiefExecutive, TalentCatalogue.Principal, day);
            chief.Id = "pro:" + _talent.NextPro++;
            chief.Name = VentureGame.Founder(NameSet());
            chief.Place = c.Place;
            chief.Work = (int)Arrangement.Hybrid;
            chief.Wage = TalentRules.Going(TalentGame.GameRate(TalentCatalogue.RateSkill, chief.Main / 1000), chief.Def, 1000, 0);
            chief.ReviewDay = TalentRules.FirstReview(day, Year);
            _talent.People.Add(chief);
            c.Ceo = chief.Id;
            TellTech(NotificationType.Error, string.IsNullOrEmpty(was) ? "reallife_vc_note_chief_appointed" : "reallife_vc_note_chief_replaced",
                Data("firm", firm.File.Name, "name", chief.Name), TabFunding, TechApp.CapRow + c.Place);
            Story("reallife_tech_news_chief", "firm", firm.File.Name, "name", chief.Name);
        }

        // Somebody at a place works for a cap table's firm: at its own place, or at a firm a merger of boards folded into it.
        private static bool OfCap(Cap c, string place) => place == c.Place || c.Sites.Contains(place);

        private int PeopleOf(Cap c)
        {
            int people = 0;
            for (int i = 0; i < _people.Count; i++)
            {
                people += OfCap(c, _people[i].File.Place) ? 1 : 0;
            }
            return people;
        }

        // What the player's people hold of the firm now, shares: its own staff, and who went on to another of the player's firms with the options it gave them.
        private long HeldIn(Cap c)
        {
            long held = 0L;
            for (int i = 0; i < _people.Count; i++)
            {
                held += StaffOptions.Of(_people[i].File, c.Place);
            }
            return held;
        }

        // A save from before the options were kept by their firm: what somebody holds is of the firm they work at, where that firm gave any.
        private void NoteOptions()
        {
            for (int i = 0; _talent != null && i < _talent.People.Count; i++)
            {
                Profile p = _talent.People[i];
                if (p.Options > 0 && p.Held == null)
                {
                    Cap c = JointCap(p.Place);
                    StaffOptions.Note(p, c != null && VentureRules.Unheld(c, 0L) > 0L ? c.Place : string.Empty);
                }
            }
        }

        // A cap table ends, sold or wound down: nobody holds options of it any more, wherever they work now. What they were worth was paid with the sale.
        private void EndCap(Cap c)
        {
            _venture.Caps.Remove(c);
            StaffOptions.End(_talent?.People, c.Place);
        }

        // Split evenly, each a little happier; what does not divide waits for the next split.
        private void GiveOptions(Cap c, long shares, int people)
        {
            long each = VentureRules.Split(shares, people, out long left);
            c.Unassigned = left;
            if (each <= 0L)
            {
                return;
            }
            for (int i = 0; i < _people.Count; i++)
            {
                Profile p = _people[i].File;
                if (OfCap(c, p.Place))
                {
                    StaffOptions.Give(p, c.Place, each);
                    p.Morale = Math.Min(1000, p.Morale + VentureCatalogue.OptionMorale);
                }
            }
        }

        // A cap not yet looked over counts what nobody holds as waiting, once.
        private void OptionsLook(Cap c)
        {
            if (c.OptionsChecked == 0)
            {
                c.OptionsChecked = 1;
                if (c.OptionsGranted > 0)
                {
                    c.Unassigned = Math.Max(c.Unassigned, VentureRules.Unheld(c, HeldIn(c)));
                }
            }
        }

        // Once a day: a cap not yet looked over counts what nobody holds as waiting, and options waiting go out once there
        // are enough for one each.
        private void OptionsDay(Cap c)
        {
            OptionsLook(c);
            int people = PeopleOf(c);
            if (people > 0 && c.Unassigned >= people)
            {
                FirmPlace firm = FirmOf(c.Place);
                long given = c.Unassigned;
                GiveOptions(c, given, people);
                Logger?.Info("Tech: share options waiting at " + (firm != null ? firm.File.Name : c.Place) + " went to its " + people + " professional(s): "
                             + (given - c.Unassigned) + " share(s), " + c.Unassigned + " left over.");
                ChangedTech();
            }
        }
    }
}

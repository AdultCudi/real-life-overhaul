using System;
using UI.Notification;

namespace RealLifeOverhaul.Tech
{
    /// <summary>What the player does in the venture part: backing startups, the fund, and raising money for their own firms.</summary>
    public sealed partial class TechDirector
    {
        /// <summary>The founders' pitch meeting for a startup that is raising.</summary>
        internal bool MeetFounders(int id)
        {
            Startup s = _ventureOn ? _venture.StartupOf(id) : null;
            if (s == null || !s.Alive || _pitch == null || _pitch.Active)
            {
                return false;
            }
            return _pitch.Founders(s);
        }

        /// <summary>A due diligence report bought on a startup: its true revenue and the founders' quality.</summary>
        internal bool Diligence(int id)
        {
            Startup s = _ventureOn ? _venture.StartupOf(id) : null;
            if (s == null || s.Diligence)
            {
                return false;
            }
            if (!VentureGame.Pay(Level(VentureCatalogue.DiligenceFee), VentureGame.DiligenceKey, s.Name))
            {
                Notifications.ShowInsufficientMoney();
                return false;
            }
            s.Diligence = true;
            s.Revealed |= 3;
            ChangedTech();
            return true;
        }

        /// <summary>The founders' ask taken up, as an angel (the player's cash) or from the fund.</summary>
        internal bool Back(int id, bool fund)
        {
            Startup s = _ventureOn ? _venture.StartupOf(id) : null;
            if (s == null || s.Ask == null || Save == null)
            {
                return false;
            }
            long amount = s.Ask.Amount;
            if (fund)
            {
                if (!_venture.Fund.Open || _venture.Fund.Cash < amount)
                {
                    Notifications.ShowInsufficientMoney();
                    return false;
                }
            }
            else if (!VentureGame.Pay(Level(amount), VentureGame.InvestKey, s.Name))
            {
                Notifications.ShowInsufficientMoney();
                return false;
            }
            if (!VentureRules.Invest(_venture, s, fund ? (int)HolderKind.Fund : (int)HolderKind.Angel, false, Save.Day, HiringGame.Cycle, HypeNow, null))
            {
                if (!fund)
                {
                    VentureGame.Give(Level(amount), VentureGame.ReturnKey, s.Name);   // the round could not close: the money comes back
                }
                return false;
            }
            if (fund)
            {
                _venture.Fund.Cash -= amount;
                _venture.Fund.Invested += amount;
            }
            TellTech(NotificationType.Success, "reallife_vc_note_backed", Data("name", s.Name, "amount", TechText.Cents(Level(amount))), TabStartups, TechApp.StartupRow + s.Id);
            ChangedTech();
            return true;
        }

        internal void Haggle(int id)
        {
            Startup s = _ventureOn ? _venture.StartupOf(id) : null;
            if (s == null || s.Ask == null || Save == null)
            {
                return;
            }
            bool yes = VentureRules.Haggle(_venture, s, HiringGame.Cycle, Save.Day);
            TellTech(yes ? NotificationType.Success : NotificationType.Info, yes ? "reallife_vc_note_haggle_yes" : "reallife_vc_note_haggle_no",
                Data("founder", s.Founder, "pre", TechText.Cents(Level(s.Ask.Pre))), TabStartups, TechApp.StartupRow + s.Id);
            ChangedTech();
        }

        internal void Pass(int id)
        {
            Startup s = _ventureOn ? _venture.StartupOf(id) : null;
            if (s != null)
            {
                s.Ask = null;
                ChangedTech();
            }
        }

        /// <summary>
        /// A follow-on taken, as an angel or from the fund: once a round, within its days, back to the share the player held before
        /// it (VentureRules.FollowOnOpen). A second press of the round is refused.
        /// </summary>
        internal bool FollowOn(int id, bool fund)
        {
            Startup s = _ventureOn ? _venture.StartupOf(id) : null;
            if (s == null || Save == null || !VentureRules.FollowOnOpen(s, Save.Day))
            {
                return false;
            }
            long amount = VentureRules.FollowOnAmount(s);
            if (fund)
            {
                if (_venture.Fund.Cash < amount)
                {
                    Notifications.ShowInsufficientMoney();
                    return false;
                }
                _venture.Fund.Cash -= amount;
                _venture.Fund.Invested += amount;
            }
            else if (!VentureGame.Pay(Level(amount), VentureGame.InvestKey, s.Name))
            {
                Notifications.ShowInsufficientMoney();
                return false;
            }
            VentureRules.TakeFollowOn(s, fund ? (int)HolderKind.Fund : (int)HolderKind.Angel, amount);   // cannot refuse: the amount is its own
            ChangedTech();
            return true;
        }

        /// <summary>The fund opened, or more of the player's money put in (cents at today's prices).</summary>
        internal bool FundIn(long cents)
        {
            if (!_ventureOn || cents <= 0 || !VentureGame.Pay(cents, VentureGame.FundKey, TechText.T("reallife_vc_fund_name")))
            {
                Notifications.ShowInsufficientMoney();
                return false;
            }
            long at = cents * 1000 / Math.Max(1, Prices.Level);
            _venture.Fund.Open = true;
            _venture.Fund.Committed += at;
            _venture.Fund.Cash += at;
            ChangedTech();
            return true;
        }

        /// <summary>The fund's cash not invested taken back by the player.</summary>
        internal void FundOut()
        {
            if (!_ventureOn || _venture.Fund.Cash <= 0)
            {
                return;
            }
            VentureGame.Give(Level(_venture.Fund.Cash), VentureGame.FundBackKey, TechText.T("reallife_vc_fund_name"));
            _venture.Fund.Committed = Math.Max(0, _venture.Fund.Committed - _venture.Fund.Cash);
            _venture.Fund.Cash = 0;
            ChangedTech();
        }

        internal Cap CapFor(string place, bool make)
        {
            if (!_ventureOn)
            {
                return null;
            }
            Cap c = _venture.CapOf(place);
            if (c == null && make && !Contracted(place))   // a firm a contract holds is its owner's: it raises nothing
            {
                c = VentureRules.NewCap(place);
                _venture.Caps.Add(c);
            }
            return c;
        }

        // A firm whose boards have agreed a merger waits for its shareholders' vote before anybody new joins its owners: they would be merged without a word. Said why.
        private static bool AgreedRefused(string place)
        {
            if (!TechBridges.MergerAgreedAt(place))
            {
                return false;
            }
            Notifications.ShowError("reallife_board_why_agreed");
            return true;
        }

        /// <summary>A raise started for a firm: venture firms ask to meet over the next days.</summary>
        internal bool StartRaise(string place)
        {
            FirmPlace firm = FirmOf(place);
            if (firm != null && ContractRefused(place, firm.File.Name))
            {
                return false;   // a round is the owner's to raise: a firm a contract holds raises nothing
            }
            if (AgreedRefused(place))
            {
                return false;
            }
            Cap c = firm != null ? CapFor(place, true) : null;
            if (c == null || Save == null || c.RaiseUntil > 0 || StockRaiseRefused(place, firm.File.Name))
            {
                return false;
            }
            c.RaiseUntil = Save.Day + VentureCatalogue.RaiseDays;
            c.Meetings = 0;
            c.Sheets.Clear();
            TellTech(NotificationType.Info, "reallife_vc_note_raise_started", Data("firm", firm.File.Name, "day", c.RaiseUntil.ToString()), TabFunding, TechApp.CapRow + place);
            ChangedTech();
            return true;
        }

        /// <summary>The player's pitch to the next venture firm that will meet the firm.</summary>
        internal bool MeetVc(string place)
        {
            FirmPlace firm = FirmOf(place);
            Cap c = CapFor(place, false);
            if (firm == null || c == null || c.RaiseUntil == 0 || Save == null || _pitch == null || _pitch.Active || c.Meetings >= VentureCatalogue.VcMeetingsMost)
            {
                return false;
            }
            int vc = NextVc(c, Save.Day);
            if (vc < 0)
            {
                Notifications.ShowError("reallife_vc_none_to_meet");
                return false;
            }
            long mrr = FirmMrr(place);
            long growth = c.LastMrr > 0 ? Math.Max(0, (mrr * 1000 / Math.Max(1, Prices.Level) - c.LastMrr) * 1000 / c.LastMrr) : 100;
            if (!_pitch.Player(place, vc, mrr, growth, firm.People))
            {
                return false;   // the meeting never opened: none of the raise's meetings is used
            }
            c.Meetings++;
            return true;
        }

        /// <summary>The term sheet a meeting earned, and the words for the meeting's last page.</summary>
        internal string VcSheet(string place, int vc, int score)
        {
            FirmPlace firm = FirmOf(place);
            Cap c = CapFor(place, false);
            if (firm == null || c == null || Save == null)
            {
                return string.Empty;
            }
            long arr = ArrNet(place);
            FoundedFirm founded = FoundingOf(place);   // fit and the articles price a raise; a firm not founded here is priced as it was
            long value = Math.Max(VentureCatalogue.FloorValue[0] * FoundRules.FitFactor(founded) / 1000, FirmsRules.Value(firm.File, arr, 500 + FoundRules.GrowthBp(founded)));
            value = value * FoundRules.ArticlesFactor(founded) / 1000 + SitesValue(place, false);   // a round is priced on the whole of what the cap table stands for
            long amount = Math.Max(VentureCatalogue.TicketLeast * 4, value / 4);
            TermSheet t = VentureRules.Sheet(vc, value, amount, score, VentureRules.Mood(HiringGame.Cycle), Save.Day);
            t.Board |= FoundRules.SeatAsked(founded);
            if (score < 350)
            {
                return TechText.T("reallife_vc_meet_no_sheet", "firm", VentureCatalogue.Firms[vc].Name);
            }
            t.T = TermsFor(c, firm, vc, Save.Day);
            c.Sheets.Add(t);
            TellTech(NotificationType.Success, "reallife_vc_note_sheet", Data("vc", VentureCatalogue.Firms[vc].Name, "amount", TechText.Cents(Level(t.Amount)), "pre", TechText.Cents(Level(t.Pre))),
                TabFunding, TechApp.CapRow + place);
            return TechText.Fill("reallife_vc_meet_sheet", "firm", VentureCatalogue.Firms[vc].Name, "amount", TechText.Cents(Level(t.Amount)), "pre", TechText.Cents(Level(t.Pre)),
                "share", TechText.Mille(t.EquityMille), "day", t.Lapse.ToString());
        }

        /// <summary>A venture firm that caught the player stretching the truth closes its door for a while.</summary>
        internal void VcCaught(string place, int vc)
        {
            if (_ventureOn && Save != null && vc >= 0 && vc < VentureCatalogue.FirmCount)
            {
                _venture.ClosedUntil[vc] = Save.Day + 60;
                TechBridges.Fame?.Invoke(3, -1);
            }
        }

        /// <summary>A term sheet taken: the money comes into the firm and the investor joins the cap table and the board.</summary>
        internal bool TakeSheet(string place, int index)
        {
            FirmPlace firm = FirmOf(place);
            Cap c = CapFor(place, false);
            if (firm == null || c == null || index < 0 || index >= c.Sheets.Count || Save == null)
            {
                return false;
            }
            if (HasStock(place))
            {
                c.Sheets.Clear();   // a firm whose shares trade closes no private round: the shares in issue are the stock's
                return false;
            }
            if (AgreedRefused(place))
            {
                return false;   // a raise from before this rule: its sheets stand until they lapse
            }
            TermSheet t = c.Sheets[index];
            long money = VentureRules.Accept(c, t, FirmMrr(place) * 1000 / Math.Max(1, Prices.Level), Save.Day);
            Grow(TalentCatalogue.Law, TermsCatalogue.GrowRead);
            VentureGame.Give(Level(money), VentureGame.RaiseKey, firm.File.Name, firm.Reg);
            c.Acc.Name = firm.File.Name;
            FoundingAccountOpened(c);
            RefreshFloor(Save.Day);   // the round is the investors', held in the player's wallet from now
            Story("reallife_tech_news_raised", "name", firm.File.Name, "amount", TechText.Cents(Level(money)));
            string lead = VentureCatalogue.Firms[TalentCatalogue.Clamp(t.Vc, 0, VentureCatalogue.FirmCount - 1)].Name;
            TellTech(NotificationType.Success, "reallife_vc_note_closed", Data("firm", firm.File.Name, "amount", TechText.Cents(Level(money)), "vc", lead), TabFunding, TechApp.CapRow + place);
            ChangedTech();
            return true;
        }

        /// <summary>A bridge loan from the last lead: six months of the firm's burn, owed until the next round converts it.</summary>
        internal bool TakeBridge(string place)
        {
            FirmPlace firm = FirmOf(place);
            Cap c = CapFor(place, false);
            if (firm == null || c == null || c.VcSeats == 0 || c.Bridge > 0 || Save == null)
            {
                return false;
            }
            long burn = Math.Max(0, -FirmProfit(firm)) * 1000 / Math.Max(1, Prices.Level);
            long loan = Math.Max(VentureCatalogue.TicketLeast, VentureRules.BridgeFor(burn));
            c.Bridge = loan;
            c.BridgeDay = Save.Day;
            StartupMoney.Inflow(c, loan, Save.Day);
            VentureGame.Give(Level(loan), VentureGame.BridgeKey, firm.File.Name, firm.Reg);
            RefreshFloor(Save.Day);
            ChangedTech();
            return true;
        }

        /// <summary>The firm's average day of profit over the last week, cents at today's prices (negative: its burn).</summary>
        internal long FirmProfit(FirmPlace firm)
        {
            try
            {
                return (long)(Economy.Books.AverageProfit(firm.Reg.Address, 7, out _) * 100f) + SitesProfit(firm.File.Place, 7, false);
            }
            catch (Exception)
            {
                return 0;
            }
        }

        /// <summary>Share options split among the firm's people with any still waiting; refused, with a warning, while nobody works there.</summary>
        internal bool GrantOptions(string place)
        {
            if (ContractRefused(place, null))
            {
                return false;
            }
            Cap c = CapFor(place, true);
            if (c == null || Save == null || c.OptionsGranted >= 150)
            {
                return false;
            }
            int people = PeopleOf(c);
            if (people == 0)
            {
                FirmPlace firm = FirmOf(place);
                TellTech(NotificationType.Warning, "reallife_vc_options_nobody", Data("firm", firm != null ? firm.File.Name : string.Empty), TabFunding, TechApp.CapRow + place);
                return false;
            }
            long shares = VentureRules.Grant(c, VentureCatalogue.OptionGrant);
            GiveOptions(c, shares + c.Unassigned, people);
            ChangedTech();
            return true;
        }

        internal void SetChief(string place, string id)
        {
            if (ContractRefused(place, null))
            {
                return;
            }
            Cap c = CapFor(place, true);
            if (c != null)
            {
                c.Ceo = id ?? string.Empty;
                ChangedTech();
            }
        }

        /// <summary>A listing asked for: the share issue feature takes it, or the player is told it is not open yet.</summary>
        internal void PrepareListing(string place)
        {
            FirmPlace firm = FirmOf(place);
            if (firm == null || ContractRefused(place, firm.File.Name))
            {
                return;
            }
            if (_exits != null)
            {
                OpenExits(place);   // the way to the market has a page of its own (bankers, roadshow, pricing, lock-up)
                return;
            }
            bool taken = TechBridges.Ipo != null && TechBridges.Ipo();
            Notifications.Show(taken ? NotificationType.Success : NotificationType.Info, taken ? "reallife_vc_note_listing_taken" : "reallife_vc_note_listing_closed",
                Data("firm", firm.File.Name), 8f, null, null, true, false);
        }
    }
}

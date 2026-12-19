using System;
using System.Collections.Generic;
using RealLifeOverhaul.GameUi;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Tech
{
    /// <summary>The Tech app on the phone, and what the player does with a firm's products and contracts there.</summary>
    public sealed partial class TechDirector
    {
        private PhoneApp _techApp;
        private TechApp _techView;
        private bool _techGaveUp;

        private static readonly string[] TechGlyphs = { "Icon-Laptop", "Icon-Building" };

        private void InstallTech()
        {
            if (!PhoneApp.PhoneUp)
            {
                return;   // the game's phone is not built yet: asked again next time, nothing made for it
            }
            var view = new TechApp(this);
            var def = new PhoneAppDef
            {
                Id = TechAppId,
                TitleKey = "reallife_tech_app",
                Icon = like => AppIconPainter.Paint(like, Glyph(TechGlyphs), new Color32(120, 120, 230, 255), new Color32(60, 50, 160, 255), 0.42f, "AppIcon-TechSector"),
                Build = view.Build,
                Opened = view.Opened,
                Closed = view.Closed,
                Kit = () => new RealLifeOverhaul.Ui.TechScreen(RealLifeOverhaul.Ui.TechLive.Instance),
                KitScreen = RealLifeOverhaul.Ui.TechScreen.ScreenId,
                KitIcon = RealLifeOverhaul.Ui.UiIcon.Monitor
            };
            _techApp = PhoneApp.Install(def, out bool tryAgain);
            if (_techApp == null)
            {
                _techGaveUp = !tryAgain;
                if (_techGaveUp)
                {
                    Logger?.Warn("Tech: the game's phone is not built as this version expects, so the Tech app is left off. "
                                 + "Firms still run each day and the notifications still say what needs an answer.");
                }
                return;
            }
            _techView = view;
            _firmPage = new StudioPageApp(this);   // a firm's whole page, opened from its page in this app
            _firmPage.Install();
            _techApp.SetWhy(TechWhyKeys, TechParts);
            PhoneApp.Wants[TechAppId] = RealLifeOverhaul.Ui.TechLive.WantFrom;   // a calendar entry opens the app on its tab and row
            RealLifeOverhaul.Ui.UiShell.Face(_techApp, def);   // the kit's face over the app, once its switch is on (Ui/Shell/UiShell.Tick); the old pages stay the way back
            TechBadge();
        }

        public void OpenTech(int tab, string pick)
        {
            if (_techApp != null && _techView != null)
            {
                RealLifeOverhaul.Ui.TechLive.Want(tab, pick);
                _techView.Want(tab, pick);
                _techApp.Open();
            }
        }

        internal bool TechOpened()
        {
            if (_broken || Save == null || !_firmsOn)
            {
                return false;
            }
            try
            {
                ReadFirmsNow();
                TechBadge();
                return true;
            }
            catch (Exception e)
            {
                Fault("opening the Tech app", e);
                return false;
            }
        }

        /// <summary>Offers and tenders waiting for an answer, and games ready to launch.</summary>
        internal int TechWaiting()
        {
            Array.Clear(_techParts, 0, _techParts.Length);
            TechParts(_techParts);
            return PhoneApp.Sum(_techParts);
        }

        private static readonly string[] TechWhyKeys = { "reallife_alert_tech_contracts", "reallife_alert_tech_products", "reallife_alert_tech_games" };
        private readonly int[] _techParts = new int[3];

        /// <summary>What the Tech badge is made of, for the badge and for the app button's tooltip: offers and tenders, products to launch, the studio's games.</summary>
        private void TechParts(int[] n)
        {
            if (!_firmsOn)
            {
                return;
            }
            for (int i = 0; i < _firmsFile.Contracts.Count; i++)
            {
                n[0] += _firmsFile.Contracts[i].Stage == (int)WorkStage.Offered || _firmsFile.Contracts[i].Stage == (int)WorkStage.Tender ? 1 : 0;
            }
            n[0] += SupportWaiting();   // a support contract an outside client offers waits for an answer as the other offers do
            for (int i = 0; i < _firmsFile.Products.Count; i++)
            {
                Product p = _firmsFile.Products[i];
                n[1] += FirmsRules.CanLaunch(p) && !(_studioOn && p.K == ProductKind.Game) ? 1 : 0;   // the studio counts its own games below
            }
            n[2] = StudioWaiting();
        }

        private void TechBadge()
        {
            if (_techApp != null)
            {
                _techApp.SetBadge(_techApp.Showing ? 0 : TechWaiting());
            }
        }

        /// <summary>Moves whenever the firms, products or contracts change, so the kit's Tech screen writes its page again.</summary>
        public int Revision { get; private set; }

        internal void ChangedTech()
        {
            Revision++;
            _techView?.Changed();
            _firmPage?.Changed();
            TechBadge();
        }

        /// <summary>A notification of the game's that opens the Tech app on a tab with a row picked.</summary>
        internal void TellTech(NotificationType type, string key, Dictionary<string, string> data, int tab, string pick)
        {
            Notifications.Show(type, key, data, 10f, null, Guard.Wrap(() => OpenTech(tab, pick)), true, false);
        }

        /// <summary>
        /// A product started at a firm, called what the player typed (cleaned; <paramref name="typed"/>) while no other product or
        /// rival bears it, else the name its page offered (<see cref="SuggestTitle"/> at the same <paramref name="turn"/>). With <paramref name="seek"/> (the page's "Look for a partner"
        /// answered yes) the partner that fits it best and can be asked is asked to the table, after the product exists (<see cref="PartnerSeek"/>).
        /// </summary>
        internal Product NewProduct(string place, ProductKind kind, Segment segment, int scope, string typed = null, int turn = 0, bool seek = false, bool wide = false)
        {
            FirmPlace firm = FirmOf(place);
            if (firm == null || !FirmsRules.Makes(firm.File.K, kind) || FirmsRules.Room(_firmsFile, place, _sectorOn) != FirmsRules.RoomYes || Save == null)
            {
                return null;   // the page does not offer the button then, and says which limit it is
            }
            FirmsRules.TrimWithdrawn(_firmsFile);
            int forced = NicheSegment(place, kind, out _);
            bool whole = wide && forced >= 0;   // the player chose the whole market over the firm's niche: the segment stays the one asked for
            if (forced >= 0 && !whole)
            {
                segment = (Segment)forced;   // made for the buyers of the niche the firm was founded in
            }
            string name = TitleRules.Clean(typed);
            if (name.Length == 0 || TitleSet(0, null).Contains(TitleRules.Key(name)))
            {
                name = SuggestTitle(kind, (int)segment, turn);
            }
            Product p = FirmsRules.NewProduct(_firmsFile, place, kind, segment, scope, name);
            p.Wide = whole;
            p.Launched = Save.Day;
            _firmsFile.Products.Add(p);
            ChangedTech();
            if (seek && PartnerSeekOffered(kind))
            {
                PartnerSeek(p);
            }
            return p;
        }

        internal void SetProduct(int id, int tier, int marketing, int share)
        {
            Product p = _firmsOn ? _firmsFile.ProductOf(id) : null;
            if (p == null)
            {
                return;
            }
            if (tier >= 0)
            {
                p.Tier = TalentCatalogue.Clamp(tier, 0, 2);
            }
            if (marketing >= 0)
            {
                p.Marketing = TalentCatalogue.Clamp(marketing, 0, FirmsCatalogue.MarketingDay.Length - 1);
            }
            if (share >= 0)
            {
                p.Share = TalentCatalogue.Clamp(share, 0, 100);
            }
            ChangedTech();
        }

        internal bool Launch(int id)
        {
            Product p = _firmsOn ? _firmsFile.ProductOf(id) : null;
            FirmPlace firm = p != null ? FirmOf(p.Place) : null;
            if (p == null || firm == null || Save == null)
            {
                return false;
            }
            if (StudioRuns(firm.File.K) && p.K == ProductKind.Game)
            {
                LaunchNow(_studio.GameOf(id), Save.Day);   // the studio's own launch: the critics, the reach and the window
                ChangedTech();
                return p.Stage == 1;
            }
            if (!FirmsRules.CanLaunch(p))
            {
                return false;
            }
            FirmsRules.Launch(p, Save.Day);
            TechBridges.Fame?.Invoke(0, 1);
            Story("reallife_tech_news_launch", "product", p.Name, "firm", firm.File.Name);
            TellTech(NotificationType.Success, "reallife_tech_note_launched", Data("product", p.Name), TabProducts, TechApp.ProductRow + p.Id);
            ChangedTech();
            return true;
        }

        internal void Withdraw(int id)
        {
            Product p = _firmsOn ? _firmsFile.ProductOf(id) : null;
            if (p != null && p.Stage < 2)
            {
                p.Stage = 2;
                p.Ended = Save != null ? Save.Day : 0;   // a licence's customers are remembered from this day (SectorRules.Former)
                WithdrawGame(id);
                FirmsRules.TrimWithdrawn(_firmsFile, p);
                ChangedTech();
            }
        }

        /// <summary>
        /// A withdrawn product taken out of the firms' list for good (a game's record with it): it sells nothing and builds nothing, so the list only keeps it
        /// for its history. The oldest of them go by themselves past <see cref="FirmsCatalogue.WithdrawnKept"/>; this is the player's way to clear one sooner.
        /// </summary>
        internal void Forget(int id)
        {
            Product p = _firmsOn ? _firmsFile.ProductOf(id) : null;
            if (p == null || p.Stage < 2)
            {
                return;
            }
            _firmsFile.Products.Remove(p);
            GameDev g = _studioOn ? _studio.GameOf(id) : null;
            if (g != null)
            {
                _studio.Games.Remove(g);
            }
            SyncProducts();
            ChangedTech();
        }

        internal void SetFocus(string place, int focus)
        {
            FirmPlace firm = FirmOf(place);
            if (firm != null)
            {
                firm.File.Focus = TalentCatalogue.Clamp(focus, 0, (int)Focus.Count - 1);
                ChangedTech();
            }
        }

        /// <summary>A year on the data protection register, paid now. False if the cash does not cover it.</summary>
        internal bool Register(string place)
        {
            FirmPlace firm = FirmOf(place);
            if (firm == null || Save == null)
            {
                return false;
            }
            long fee = (long)Prices.At(FirmsCatalogue.RegisterFee / 100) * 100;
            if (!FirmsGame.Pay(fee, FirmsGame.RegisterKey, firm.Reg, firm.File.Name))
            {
                Notifications.ShowInsufficientMoney();
                return false;
            }
            firm.File.RegisteredUntil = Math.Max(firm.File.RegisteredUntil, Save.Day) + GameCalendar.DaysPerYear;
            ChangedTech();
            return true;
        }

        /// <summary>An offer taken by the firm it was made to: under way from today, with a project's first share paid.</summary>
        internal bool TakeContract(int id)
        {
            Contract w = _firmsOn ? _firmsFile.ContractOf(id) : null;
            FirmPlace firm = w != null ? FirmOf(w.Place) : null;
            if (w == null || firm == null || w.Stage != (int)WorkStage.Offered || Save == null || NeedRefused(w, firm))
            {
                return false;
            }
            long upfront = FirmsRules.Take(w, firm.File.Place, Save.Day) * Prices.Level / 1000;
            SectorRules.Urgent(w, Save.Day);   // an attack is answered in days, not a week
            if (upfront > 0)
            {
                FirmsGame.Takings(upfront, firm.Reg, firm.File.Name, null);
                ChargeClient(w, firm, upfront, null);
            }
            TellIfNobody(w);
            ChangedTech();
            return true;
        }

        internal void DeclineContract(int id)
        {
            Contract w = _firmsOn ? _firmsFile.ContractOf(id) : null;
            if (w != null && (w.Stage == (int)WorkStage.Offered || w.Stage == (int)WorkStage.Tender))
            {
                w.Stage = (int)WorkStage.Declined;
                w.End = Save != null ? Save.Day : w.End;
                ChangedTech();
            }
        }

        /// <summary>A bid on the council's tender by one of the player's firms, at a share of the fair price.</summary>
        internal bool BidTender(int id, string place, int thousandths)
        {
            Contract t = _firmsOn ? _firmsFile.ContractOf(id) : null;
            FirmPlace firm = FirmOf(place);
            if (t == null || firm == null || t.Stage != (int)WorkStage.Tender || !FirmsRules.Takes(firm.File.K, t.K) || NeedRefused(t, firm))
            {
                return false;
            }
            t.Bid = FirmsRules.BidAt(t, thousandths);
            t.Place = place;
            t.Stage = (int)WorkStage.Bid;
            ChangedTech();
            return true;
        }

        /// <summary>A contract under way given up: no more is paid, and the firm's reputation suffers.</summary>
        internal void DropContract(int id)
        {
            Contract w = _firmsOn ? _firmsFile.ContractOf(id) : null;
            FirmPlace firm = w != null ? FirmOf(w.Place) : null;
            if (w != null && w.Stage == (int)WorkStage.Active)
            {
                w.Stage = (int)WorkStage.Failed;
                w.End = Save != null ? Save.Day : w.End;
                if (firm != null)
                {
                    firm.File.Reputation = Math.Max(0, firm.File.Reputation - 80);
                }
                ChangedTech();
            }
        }

        /// <summary>What decides whether a firm's people can work on a kind of contract (-1: any of its work), read now.</summary>
        internal FirmFacts FactsOf(FirmPlace firm, int kind)
        {
            if (firm == null || Save == null)
            {
                return default(FirmFacts);
            }
            FirmFacts facts = FirmsGame.Facts(firm.Reg, firm.File.K, kind, _people, firm.File.Place, Save.Day);
            OwnDeskRules.Count(ref facts, firm.OwnMinutes, firm.OwnRole, kind, firm.File.K);   // the owner at a desk yesterday worked too
            return facts;
        }

        /// <summary>The Utilities app on its internet page.</summary>
        internal bool OpenInternet() => TechBridges.Try(TechBridges.OpenInternet);

        internal bool OpenSchedule(FirmPlace firm) => firm != null && FirmsGame.OpenSchedule(firm.Reg);

        /// <summary>The Company app's rota for the firm.</summary>
        internal bool OpenRota(FirmPlace firm) => firm != null && TechBridges.RotaFor(firm.File.Place);
    }
}

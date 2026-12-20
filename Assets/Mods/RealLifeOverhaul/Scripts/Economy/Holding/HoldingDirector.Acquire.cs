using System;
using System.Collections.Generic;
using UI.Notification;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>
    /// Acquisitions: a rival's business bought through the game's own takeover and a startup of the city bought out whole, each kept apart or merged straight in; the race with the listed
    /// companies; the startups held outright and their monthly dividend. The group's rules are <see cref="HoldingRules"/>'s; what the rivals' lists and the venture part know comes
    /// through <see cref="HoldingBridges"/>. A press or a day does the work; nothing runs each frame.
    /// </summary>
    public sealed partial class HoldingDirector
    {
        private readonly List<HoldingRival> _rivalRows = new List<HoldingRival>(HoldingCatalogue.TargetsMost);
        private readonly List<HoldingStartup> _startupRows = new List<HoldingStartup>(HoldingCatalogue.TargetsMost);
        private readonly List<HoldingFirm> _firmRows = new List<HoldingFirm>(4);
        private readonly List<HoldingTarget> _offers = new List<HoldingTarget>(2 * HoldingCatalogue.TargetsMost);
        private bool _offersStale = true;
        private int _offersDay = -1;

        /// <summary>The rivals' businesses and the startups are read again the next time the Deals page is written (a day went by, the app opened, a paper was signed).</summary>
        internal void OffersStale() => _offersStale = true;

        // ------------------------------------------------------------------------------------------------- what is on offer

        private static HoldingRival SafeRival(string place, string rival, string business)
        {
            try
            {
                return HoldingBridges.RivalNow != null ? HoldingBridges.RivalNow(place, rival, business) : null;
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                return null;
            }
        }

        private static HoldingStartup SafeStartup(int id)
        {
            try
            {
                return HoldingBridges.StartupNow != null ? HoldingBridges.StartupNow(id) : null;
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                return null;
            }
        }

        /// <summary>Fills the Deals page's own rows: the rivals' businesses nearest the HQ and the cheapest startups, each priced now. Read once, then kept until <see cref="OffersStale"/>.</summary>
        private void BuildOffers(HoldingFacts f, int day)
        {
            if (!_offersStale && _offersDay == day)
            {
                f.Targets.AddRange(_offers);
                return;
            }
            _offers.Clear();
            _offersStale = false;
            _offersDay = day;
            HoldingFile g = _file;
            if (g == null || !g.Seated || HoldingGame.InSession)
            {
                return;
            }
            PurchaseWhy room = HoldingRules.PurchaseCheck(g, DraftKind.BuyBusiness, false, 0, day, false, out _);
            _rivalRows.Clear();
            try
            {
                HoldingBridges.RivalList?.Invoke(g.HqPlace, _rivalRows);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                _rivalRows.Clear();
            }
            for (int i = 0; i < _rivalRows.Count && i < HoldingCatalogue.TargetsMost; i++)
            {
                HoldingRival r = _rivalRows[i];
                long price = HoldingRules.BusinessPrice(r.Takeover, r.GrowthBp, r.Refund);
                PurchaseQuote q = HoldingRules.Quote(price, false, 0, HoldingGame.Level);
                _offers.Add(new HoldingTarget
                {
                    Kind = (int)DraftKind.BuyBusiness, Key = "b:" + r.Place, Name = r.Business, Where = r.Place, Ref = r.Rival, Seller = r.RivalName, Daily = r.Daily, GrowthBp = r.GrowthBp,
                    Assets = r.Takeover, Base = q.Base, Fee = q.Fee, Price = q.Total, Blocked = room != PurchaseWhy.Ok || r.Refused,
                    Why = room != PurchaseWhy.Ok ? HoldingText.T(BuyWhyKey(room)) : r.Refused ? HoldingText.T("reallife_hold_why_takeover") : string.Empty,
                    Detail = HoldingText.T("reallife_hold_target_business", "seller", r.RivalName, "daily", HoldingGame.Money(r.Daily), "growth", HoldingView.Signed(r.GrowthBp))
                });
            }
            PurchaseWhy held = HoldingRules.PurchaseCheck(g, DraftKind.BuyStartup, false, 0, day, false, out _);
            _startupRows.Clear();
            try
            {
                HoldingBridges.StartupList?.Invoke(_startupRows);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                _startupRows.Clear();
            }
            for (int i = 0; i < _startupRows.Count && i < HoldingCatalogue.TargetsMost; i++)
            {
                HoldingStartup s = _startupRows[i];
                PurchaseQuote q = HoldingRules.Quote(s.Price, false, 0, HoldingGame.Level);
                PurchaseWhy why = held == PurchaseWhy.HeldFull && FirstFirm(s.Market).Length > 0 ? PurchaseWhy.Ok : held;   // the most held: only one a firm can take in is still on offer
                _offers.Add(new HoldingTarget
                {
                    Kind = (int)DraftKind.BuyStartup, Key = "s:" + Num(s.Id), Name = s.Name, Ref = Num(s.Id),
                    Seller = s.Founder, Daily = s.Mrr, Assets = s.Cash, Base = q.Base, Fee = q.Fee, Back = s.Back, Multiple = s.Multiple, Extra = s.Stage + ", " + s.Field, Price = q.Total,
                    Blocked = why != PurchaseWhy.Ok, Why = why != PurchaseWhy.Ok ? HoldingText.T(BuyWhyKey(why)) : string.Empty,
                    Detail = HoldingText.T("reallife_hold_target_startup", "stage", s.Stage, "field", s.Field, "mrr", HoldingGame.Money(s.Mrr), "cash", HoldingGame.Money(s.Cash))
                });
            }
            f.Targets.AddRange(_offers);
        }

        private static string BuyWhyKey(PurchaseWhy why)
        {
            switch (why)
            {
                case PurchaseWhy.NotSeated:
                    return "reallife_hold_why_seat";
                case PurchaseWhy.Strained:
                    return "reallife_hold_why_strained";
                case PurchaseWhy.InSession:
                    return "reallife_hold_why_session";
                case PurchaseWhy.Full:
                    return "reallife_hold_buy_why_full";
                case PurchaseWhy.HeldFull:
                    return "reallife_hold_buy_why_held_full";
                default:
                    return "reallife_hold_why_ineligible";
            }
        }

        // ------------------------------------------------------------------------------------------------- the paper

        /// <summary>
        /// Drafts the purchase of a rival's business or a startup listed on the Deals page, kept apart (the joining is chosen on the paper). False, with a notice, when the group may not take it
        /// on now or what it is about is gone.
        /// </summary>
        public bool DraftPurchase(HoldingTarget t)
        {
            if (t == null || (t.Kind != (int)DraftKind.BuyBusiness && t.Kind != (int)DraftKind.BuyStartup) || !_running || _file == null || Save == null)
            {
                return false;
            }
            int day = Save.Day;
            ReadGame(day);
            Sync(day, false);
            DraftKind kind = (DraftKind)t.Kind;
            PurchaseWhy why = HoldingRules.PurchaseCheck(_file, kind, false, 0, day, HoldingGame.InSession, out _);
            string foldAt = string.Empty;
            if (why == PurchaseWhy.HeldFull && kind == DraftKind.BuyStartup)
            {
                // the most startups are held: it can still be bought out to be folded into a firm, which holds nothing, so the paper is made already folded into the first firm that can take it
                HoldingStartup first = SafeStartup(StartupIdOf(t));
                foldAt = first != null ? FirstFirm(first.Market) : string.Empty;
                why = foldAt.Length > 0 ? PurchaseWhy.Ok : why;
            }
            if (why != PurchaseWhy.Ok)
            {
                HoldingGame.Tell(NotificationType.Warning, BuyWhyKey(why), HoldingGame.Data("most", Num(HoldingCatalogue.HeldMost)));
                return false;
            }
            bool made;
            if (kind == DraftKind.BuyBusiness)
            {
                HoldingRival r = SafeRival(t.Where, t.Ref, t.Name);
                if (r == null)
                {
                    HoldingGame.Tell(NotificationType.Warning, "reallife_hold_buy_gone_business", HoldingGame.Data("name", t.Name));
                    OffersStale();
                    Changed();
                    return false;
                }
                if (r.Refused)
                {
                    HoldingGame.Tell(NotificationType.Warning, "reallife_hold_why_takeover", null);   // the game's own takeover would refuse it: no paper is made to wait for it
                    OffersStale();
                    Changed();
                    return false;
                }
                PurchaseQuote q = HoldingRules.Quote(HoldingRules.BusinessPrice(r.Takeover, r.GrowthBp, r.Refund), false, 0, HoldingGame.Level);
                made = PutDraft((int)kind, r.Place, HoldingText.T("reallife_hold_deal_label_business", "name", r.Business, "seller", r.RivalName), q.Total);
                if (made)
                {
                    _file.Draft.Seller = r.Rival;
                    _file.Draft.Business = r.Business;
                }
            }
            else
            {
                HoldingStartup s = SafeStartup(StartupIdOf(t));
                if (s == null)
                {
                    HoldingGame.Tell(NotificationType.Warning, "reallife_hold_buy_gone_startup", HoldingGame.Data("name", t.Name));
                    OffersStale();
                    Changed();
                    return false;
                }
                PurchaseQuote q = HoldingRules.Quote(s.Price, false, 0, HoldingGame.Level);
                made = PutDraft((int)kind, string.Empty, HoldingText.T("reallife_hold_deal_label_startup", "name", s.Name, "founder", s.Founder), q.Total, 0, s.Market);
                if (made)
                {
                    _file.Draft.StartupId = s.Id;
                    _file.Draft.Business = s.Name;
                    _file.Draft.Straight = foldAt.Length > 0;
                    _file.Draft.TechPlace = foldAt;
                }
            }
            if (made)
            {
                OffersStale();
            }
            return made;
        }

        private static int StartupIdOf(HoldingTarget t)
        {
            return int.TryParse(t.Ref, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int n) ? n : 0;
        }

        // The first of the player's tech firms with a live product in a market, by place; empty when there is none.
        private string FirstFirm(int market)
        {
            _firmRows.Clear();
            try
            {
                HoldingBridges.StartupFirms?.Invoke(market, _firmRows);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                _firmRows.Clear();
            }
            return _firmRows.Count > 0 ? _firmRows[0].Place : string.Empty;
        }

        /// <summary>The purchase on the paper priced now: false when what it is about is gone (the business is no longer the rival's, the startup was sold, failed or is held).</summary>
        private bool PurchaseNow(HoldingDraft d, out PurchaseQuote q)
        {
            q = default(PurchaseQuote);
            if (d.Kind == DraftKind.BuyBusiness)
            {
                HoldingRival r = SafeRival(d.Target, d.Seller, d.Business);
                bool straight = d.Straight && d.A > 0;
                if (r == null || (straight && (_file == null || _file.Entity(d.A) == null)))
                {
                    return false;
                }
                q = HoldingRules.Quote(HoldingRules.BusinessPrice(r.Takeover, r.GrowthBp, r.Refund), straight, straight ? CompanyValue(d.A) : 0, HoldingGame.Level);
                return true;
            }
            if (d.Kind == DraftKind.BuyStartup)
            {
                HoldingStartup s = SafeStartup(d.StartupId);
                if (s == null)
                {
                    return false;
                }
                q = HoldingRules.Quote(s.Price, false, 0, HoldingGame.Level);
                return true;
            }
            return false;
        }

        /// <summary>True while the game's own takeover would refuse the rival's business on the paper (an office business without its diploma, a rival landlord's building).</summary>
        private static bool TakeoverRefusedNow(HoldingDraft d)
        {
            HoldingRival r = d.Kind == DraftKind.BuyBusiness ? SafeRival(d.Target, d.Seller, d.Business) : null;
            return r != null && r.Refused;
        }

        /// <summary>False while a startup on the paper is to be folded into a firm that has no live product in the startup's market any more (the market is the paper's second number).</summary>
        private bool FoldStillOpen(HoldingDraft d)
        {
            if (d.Kind != DraftKind.BuyStartup || !d.Straight || d.TechPlace.Length == 0)
            {
                return true;
            }
            _firmRows.Clear();
            try
            {
                HoldingBridges.StartupFirms?.Invoke(d.B, _firmRows);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                _firmRows.Clear();
            }
            for (int i = 0; i < _firmRows.Count; i++)
            {
                if (string.Equals(_firmRows[i].Place, d.TechPlace, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsPurchase(HoldingDraft d) => d.Kind == DraftKind.BuyBusiness || d.Kind == DraftKind.BuyStartup;

        /// <summary>
        /// True while the rules still allow the purchase on the paper: the group seated and not strained, a place for the business or the startup, and the merger rules for one merged straight in.
        /// </summary>
        private bool PurchaseAllowed(HoldingDraft d)
        {
            if (_file == null || Save == null)
            {
                return false;
            }
            bool merged = d.Kind == DraftKind.BuyBusiness && d.Straight && d.A > 0;
            bool folded = d.Kind == DraftKind.BuyStartup && d.Straight && d.TechPlace.Length > 0;   // a startup folded into a firm adds nothing to the startups held
            if (HoldingRules.PurchaseCheck(_file, d.Kind, merged || folded, d.A, Save.Day, HoldingGame.InSession, out _) != PurchaseWhy.Ok)
            {
                return false;
            }
            return !merged || !InvestorsIn(d.A);
        }

        // ------------------------------------------------------------------------------------------------- keeping it apart or merging it in

        /// <summary>
        /// The ways the purchase on the paper can join: kept apart first, then each company a business could be merged straight into (with the merger rules' answer, for one that cannot), or
        /// each tech firm a startup could be folded into. Read on a page write; the firms of a market are asked of the venture part.
        /// </summary>
        private void BuildJoins(HoldingFacts f, HoldingDraft d)
        {
            f.Joins.Clear();
            f.Purchase = default(PurchaseQuote);
            if (!IsPurchase(d) || _file == null || Save == null)
            {
                return;
            }
            PurchaseNow(d, out f.Purchase);
            bool business = d.Kind == DraftKind.BuyBusiness;
            if (business && d.Straight)
            {
                // what the chosen company still owes on a merger of before is paid on with this one's integration, and the page says what will be paid a day
                long under = HoldingRules.IntegrationRest(_file, d.A, 0, Save.Day);
                f.Purchase.Integration += under;
                f.Purchase.Daily += HoldingRules.IntegrationDaily(under);
            }
            f.Joins.Add(new HoldingJoin
            {
                Kind = 0, Label = HoldingText.T(business ? "reallife_hold_join_apart_business" : "reallife_hold_join_apart_startup"), Chosen = business ? d.A == 0 : d.TechPlace.Length == 0
            });
            if (business)
            {
                long price = f.Purchase.Base;
                int culture = HoldingBizCulture(d.Target);
                for (int i = 0; i < _file.Concerns.Count; i++)
                {
                    HoldingEntity e = _file.Concerns[i];
                    MergeWhy why = HoldingRules.MergeInCheck(_file, e.Id, Save.Day, HoldingGame.InSession);
                    why = why == MergeWhy.Ok && InvestorsIn(e.Id) ? MergeWhy.Investors : why;
                    long value = CompanyValue(e.Id);
                    long daily = HoldingRules.IntegrationDaily(HoldingRules.IntegrationTotal(value, price)) + HoldingRules.IntegrationDaily(HoldingRules.IntegrationRest(_file, e.Id, 0, Save.Day));
                    f.Joins.Add(new HoldingJoin
                    {
                        Kind = 1, Entity = e.Id, Label = EntityName(e.Id), Why = why, Merge = HoldingRules.MergeFee(value, price, HoldingGame.Level), Daily = daily,
                        Distance = HoldingRules.DistanceTo(_file, e.Id, culture), Rest = HoldingRules.RestLeft(_file, e.Id, Save.Day), Chosen = d.A == e.Id
                    });
                }
            }
            else
            {
                _firmRows.Clear();
                try
                {
                    HoldingBridges.StartupFirms?.Invoke(d.B, _firmRows);
                }
                catch (Exception e)
                {
                    Logger?.Error(e);
                    _firmRows.Clear();
                }
                for (int i = 0; i < _firmRows.Count; i++)
                {
                    f.Joins.Add(new HoldingJoin { Kind = 2, Place = _firmRows[i].Place, Label = _firmRows[i].Name, Chosen = string.Equals(d.TechPlace, _firmRows[i].Place, StringComparison.Ordinal) });
                }
            }
        }

        // The culture of a business at a place the group does not hold yet: the Ventures sector of its type, as a rival's business reads it.
        private int HoldingBizCulture(string place)
        {
            HoldingRival r = SafeRival(place, _file != null ? _file.Draft.Seller : string.Empty, _file != null ? _file.Draft.Business : string.Empty);
            return r != null ? r.Culture : 0;
        }

        /// <summary>
        /// Presses on how the purchase on the paper joins: the next choice that can be made after the one now chosen (kept apart, then each company or firm in turn, then apart again). The price
        /// is made again for it. Says why in a notice when nothing but keeping it apart can be done.
        /// </summary>
        public bool CycleJoin()
        {
            if (!_running || _file == null || Save == null || !IsPurchase(_file.Draft))
            {
                return false;
            }
            ReadGame(Save.Day);
            HoldingDraft d = _file.Draft;
            var facts = new HoldingFacts();
            BuildJoins(facts, d);
            int at = 0;
            for (int i = 0; i < facts.Joins.Count; i++)
            {
                at = facts.Joins[i].Chosen ? i : at;
            }
            bool apartOk = HoldingRules.PurchaseCheck(_file, d.Kind, false, 0, Save.Day, HoldingGame.InSession, out _) != PurchaseWhy.HeldFull;   // at the most startups held one is only folded in
            HoldingJoin pick = null;
            for (int step = 1; step <= facts.Joins.Count && pick == null; step++)
            {
                HoldingJoin j = facts.Joins[(at + step) % facts.Joins.Count];
                pick = (j.Kind == 1 && j.Why != MergeWhy.Ok) || (j.Kind == 0 && !apartOk) ? null : j;
            }
            if (pick == null || ReferenceEquals(pick, facts.Joins[at]))
            {
                HoldingJoin blocked = null;
                for (int i = 0; i < facts.Joins.Count && blocked == null; i++)
                {
                    blocked = facts.Joins[i].Kind == 1 && facts.Joins[i].Why != MergeWhy.Ok ? facts.Joins[i] : null;
                }
                HoldingGame.Tell(NotificationType.Warning, blocked != null ? MergeWhyKey(blocked.Why) : "reallife_hold_join_none",
                    HoldingGame.Data("days", Num(blocked != null ? blocked.Rest : 0), "most", Num(HoldingCatalogue.EntityMost), "pool", Num(HoldingCatalogue.MergePooledDays)));
                return false;
            }
            d.A = d.Kind == DraftKind.BuyBusiness ? pick.Entity : 0;
            d.Straight = pick.Kind != 0;
            d.TechPlace = d.Kind == DraftKind.BuyStartup ? pick.Place ?? string.Empty : string.Empty;
            if (PurchaseNow(d, out PurchaseQuote q))
            {
                d.Price = q.Total;
            }
            HoldingGame.Tell(NotificationType.Info, "reallife_hold_join_set", HoldingGame.Data("how", pick.Label, "price", HoldingGame.Money(d.Price)));
            Changed();
            return true;
        }

        // ------------------------------------------------------------------------------------------------- the signing

        private HoldingSigned SignBuyBusiness(HoldingDraft d, long hallFee, bool hall, int day, out string[] pairs)
        {
            HoldingFile f = _file;
            pairs = new string[0];
            if (!PurchaseNow(d, out PurchaseQuote q))
            {
                return null;
            }
            HoldingRival r = SafeRival(d.Target, d.Seller, d.Business);
            bool bought;
            try
            {
                bought = r != null && HoldingBridges.RivalBuy != null && HoldingBridges.RivalBuy(d.Target, q.Base);   // the game's own checks and notice when it refuses; nothing is taken then
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                bought = false;
            }
            if (!bought)
            {
                return null;
            }
            string hq = HqNameOf(f.HqPlace);
            HoldingGame.Take(q.Fee, HoldingGame.DealKey, r.Business, f.HqPlace, true);
            HoldingGame.Take(hallFee, HoldingGame.HallKey, hq, f.HqPlace, true);
            ReadGame(day);   // the business is the player's now: its name and its type as the game has them
            HoldingBiz biz = BizAt(d.Target);
            string name = biz != null && biz.Name.Length > 0 ? biz.Name : r.Business;
            int culture = biz != null ? biz.Culture : r.Culture;
            bool straight = d.Straight && f.Entity(d.A) != null;
            int staff = 0, shops = 0, points = 0, members = 1;
            long daily = 0;
            string company = string.Empty;
            string key;
            if (straight)
            {
                company = EntityName(d.A);
                HoldingGame.Take(q.Merge, HoldingGame.MergeKey, name + " + " + company, f.HqPlace, true);
                MergeDone done = HoldingRules.MergeIn(f, d.A, d.Target, name, culture, day, q.Base, hall, q.Daily);
                straight = done.Members > 0;
                if (straight)
                {
                    points = done.Points;
                    daily = done.Daily;
                    members = done.Members;
                    staff = Lift(PlacesOf(d.A), -points, out shops);
                    f.Add(LogKind.BoughtMerged, day, name, q.Base, q.Fee + q.Merge);
                }
            }
            if (!straight)
            {
                if (f.Sub(d.Target) == null)
                {
                    HoldingRules.Register(f, d.Target, name, culture, day, q.Base, HowCame.Bought, true);
                }
                var one = new List<string>(1) { d.Target };
                staff = hall ? Lift(one, HoldingCatalogue.MoodTownHall, out shops) : 0;
                f.Add(LogKind.Bought, day, name, q.Base, q.Fee);
            }
            f.Add(LogKind.DraftSigned, day, d.Label, q.Total + hallFee);
            key = straight ? (hall ? "reallife_hold_sign_buy_merged_hall" : "reallife_hold_sign_buy_merged") : hall ? "reallife_hold_sign_buy_hall" : "reallife_hold_sign_buy";
            pairs = new[]
            {
                "name", name, "seller", r.RivalName, "price", HoldingGame.Money(q.Base), "fee", HoldingGame.Money(q.Fee), "merge", HoldingGame.Money(q.Merge), "hall", HoldingGame.Money(hallFee),
                "company", company, "daily", HoldingGame.Money(daily), "days", Num(HoldingCatalogue.IntegrationDays), "staff", Num(staff), "shops", Num(shops), "points", Num(points),
                "n", Num(members)
            };
            OffersStale();
            return new HoldingSigned { Key = key, Pairs = pairs, Cost = q.Total + hallFee };
        }

        private List<string> PlacesOf(int entity)
        {
            var places = new List<string>(4);
            for (int i = 0; _file != null && i < _file.Subs.Count; i++)
            {
                if (_file.Subs[i].Entity == entity)
                {
                    places.Add(_file.Subs[i].Place);
                }
            }
            return places;
        }

        private HoldingSigned SignBuyStartup(HoldingDraft d, long hallFee, bool hall, int day, out string[] pairs)
        {
            HoldingFile f = _file;
            pairs = new string[0];
            if (!PurchaseNow(d, out PurchaseQuote q))
            {
                return null;
            }
            HoldingStartup s = SafeStartup(d.StartupId);
            if (s == null || HoldingBridges.StartupBuy == null)
            {
                return null;
            }
            bool fold = d.Straight && d.TechPlace.Length > 0;
            if (!HoldingGame.Take(q.Base, HoldingGame.StartupKey, s.Name, f.HqPlace, false, false))
            {
                return null;
            }
            HoldingBought done = null;
            try
            {
                done = HoldingBridges.StartupBuy(s.Id, q.Base, fold ? d.TechPlace : string.Empty);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
            if (done == null)
            {
                HoldingGame.Give(q.Base, HoldingGame.StartupKey, s.Name, f.HqPlace);   // the startup could not be bought after all: the money comes back
                return null;
            }
            HoldingGame.Take(q.Fee, HoldingGame.DealKey, s.Name, f.HqPlace, true);
            HoldingGame.Take(hallFee, HoldingGame.HallKey, HqNameOf(f.HqPlace), f.HqPlace, true);
            long dividend = HoldingRules.HeldDividend(s.Mrr);
            int staff = 0, shops = 0;
            string firm = string.Empty;
            string key;
            if (fold)
            {
                for (int i = 0; i < _firmRows.Count; i++)
                {
                    firm = string.Equals(_firmRows[i].Place, d.TechPlace, StringComparison.Ordinal) ? _firmRows[i].Name : firm;
                }
                firm = firm.Length > 0 ? firm : HoldingGame.AddressWords(d.TechPlace);
                if (hall)
                {
                    staff = Lift(new List<string>(1) { d.TechPlace }, HoldingCatalogue.MoodTownHall, out shops);
                }
                f.Add(LogKind.StartupMerged, day, s.Name, q.Base, done.Moved);
                key = hall ? "reallife_hold_sign_startup_merged_hall" : "reallife_hold_sign_startup_merged";
            }
            else
            {
                HoldingRules.Hold(f, s.Id, s.Name, q.Base - done.Back, day);
                f.Add(LogKind.StartupHeld, day, s.Name, q.Base, dividend);
                key = done.Back > 0 ? "reallife_hold_sign_startup_held" : "reallife_hold_sign_startup_held_plain";   // no line of the player's own in it: nothing came back to say
            }
            f.Add(LogKind.DraftSigned, day, d.Label, q.Total + hallFee);
            pairs = new[]
            {
                "name", s.Name, "price", HoldingGame.Money(q.Base), "fee", HoldingGame.Money(q.Fee), "back", HoldingGame.Money(done.Back), "hall", HoldingGame.Money(hallFee),
                "dividend", HoldingGame.Money(dividend), "days", Num(HoldingCatalogue.HeldDividendDays), "firm", firm, "product", done.Product, "moved", Num(done.Moved),
                "customers", Num(s.Customers), "staff", Num(staff), "shops", Num(shops), "keep", Num(HoldingCatalogue.BoughtKeepMille / 10)
            };
            OffersStale();
            return new HoldingSigned { Key = key, Pairs = pairs, Cost = q.Total + hallFee };
        }

        // ------------------------------------------------------------------------------------------------- the race, and what is held

        /// <summary>
        /// A paper for a rival's business or a startup is dropped, with a notice, when what it is about has gone before it was signed: a rival's business taken by another rival or sold, a startup
        /// bought by a listed company, failed or listed. The city's own buyers roll as they always did; the paper locks nothing.
        /// </summary>
        private void RaceDay(int day)
        {
            HoldingFile f = _file;
            if (!IsPurchase(f.Draft) || PurchaseNow(f.Draft, out _))
            {
                return;
            }
            if (f.Draft.Kind == DraftKind.BuyStartup && !StartupsRun())
            {
                return;   // the venture part is off: it lists no startup, but none has been sold; the paper waits (its quote lapses as ever)
            }
            HoldingDraft d = f.Draft;
            string label = d.Label, who = string.Empty;
            bool startup = d.Kind == DraftKind.BuyStartup;
            if (startup)
            {
                try
                {
                    who = HoldingBridges.StartupBuyer != null ? HoldingBridges.StartupBuyer(d.StartupId) ?? string.Empty : string.Empty;
                }
                catch (Exception e)
                {
                    Logger?.Error(e);
                }
            }
            f.Add(LogKind.DraftRaced, day, d.Business.Length > 0 ? d.Business : label);
            string name = d.Business.Length > 0 ? d.Business : label;
            HoldingRules.Discard(d);
            OffersStale();
            HoldingGame.Tell(NotificationType.Warning, startup ? who.Length > 0 ? "reallife_hold_note_raced_startup" : "reallife_hold_note_raced_startup_unknown" : "reallife_hold_note_raced_business",
                HoldingGame.Data("name", name, "buyer", who), () => Open(TabDeals));
        }

        /// <summary>A day of the startups held outright: one that is gone is let go of, and one whose month is up pays its dividend, with one notice for the lot.</summary>
        private void HeldDay(int day)
        {
            HoldingFile f = _file;
            long total = 0;
            int paid = 0;
            string first = null;
            for (int i = f.Held.Count - 1; i >= 0; i--)
            {
                HeldStartup h = f.Held[i];
                long monthly = SafeMonthly(h.Id);
                if (HoldingRules.HeldIsPaused(monthly))
                {
                    continue;   // the venture part is off: nothing can be read, so nothing is let go of and no dividend is paid; the month's dividend is due the day it is back
                }
                if (HoldingRules.HeldIsGone(monthly))
                {
                    f.Add(LogKind.HeldGone, day, h.Name);
                    HoldingRules.Release(f, h.Id);
                    HoldingGame.Tell(NotificationType.Info, "reallife_hold_note_held_gone", HoldingGame.Data("name", h.Name), () => Open(TabDeals));
                    continue;
                }
                if (!HoldingRules.DividendDue(h, day))
                {
                    continue;
                }
                long money = HoldingRules.HeldDividend(monthly);
                h.LastDividend = day;
                if (money <= 0)
                {
                    continue;
                }
                try
                {
                    HoldingBridges.Dividend?.Invoke(h.Name, money);
                }
                catch (Exception e)
                {
                    Logger?.Error(e);
                    continue;
                }
                total += money;
                paid++;
                first = h.Name;
                f.Add(LogKind.Dividend, day, h.Name, money, monthly);
            }
            if (paid > 0)
            {
                HoldingGame.Tell(NotificationType.Success, paid == 1 ? "reallife_hold_note_dividend" : "reallife_hold_note_dividend_many",
                    HoldingGame.Data("name", first ?? "?", "amount", HoldingGame.Money(total), "n", Num(paid)), () => Open(TabDeals));
            }
        }

        private static bool StartupsRun()
        {
            try
            {
                return HoldingBridges.StartupsRun == null || HoldingBridges.StartupsRun();
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                return false;
            }
        }

        private static long SafeMonthly(int id)
        {
            try
            {
                return HoldingBridges.HeldMonthly != null ? HoldingBridges.HeldMonthly(id) : HoldingCatalogue.HeldPaused;
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                return HoldingCatalogue.HeldPaused;
            }
        }

        /// <summary>True while the startup with this id is held outright by the group (and the group runs): the city does not sell it and its own days keep it running.</summary>
        public static bool IsHeld(int id)
        {
            HoldingDirector d = Instance;
            return d != null && d._running && !d._broken && d._file != null && Settings.EconomyHolding && !GoingPublic.InSession && HoldingRules.HeldOf(d._file, id) != null;
        }

        /// <summary>Fills the held startups the Deals page lists, each with what it pays and when.</summary>
        private void BuildHeld(HoldingFacts f, int day)
        {
            f.HeldList.Clear();
            for (int i = 0; _file != null && i < _file.Held.Count; i++)
            {
                HeldStartup h = _file.Held[i];
                long monthly = SafeMonthly(h.Id);
                f.HeldList.Add(new HoldingHeldFacts
                {
                    Id = h.Id, Name = h.Name, Paid = h.Paid, Monthly = Math.Max(0, monthly), Dividend = HoldingRules.HeldDividend(monthly), In = HoldingRules.DividendIn(h, day),
                    Gone = HoldingRules.HeldIsGone(monthly)
                });
            }
        }

        // ------------------------------------------------------------------------------------------------- the tests

        /// <summary>Drafts the purchase of the first rival business on the Deals page now, to be signed at the HQ's desk.</summary>
        public void TestBuy()
        {
            TestPurchase("Holding buy", DraftKind.BuyBusiness, "reallife_hold_test_no_rival");
        }

        /// <summary>Drafts the purchase of the first startup on the Deals page now, to be signed at the HQ's desk.</summary>
        public void TestStartup()
        {
            TestPurchase("Holding startup", DraftKind.BuyStartup, "reallife_hold_test_no_startup");
        }

        private void TestPurchase(string test, DraftKind kind, string none)
        {
            if (!TestReady(test))
            {
                return;
            }
            TestGuard(test, () =>
            {
                if (_file == null || !_file.Seated)
                {
                    TestRefusals.TellKey(Logger, test, "reallife_hold_test_no_group");
                    return;
                }
                OffersStale();
                var facts = new HoldingFacts { WantDeals = true };
                BuildOffers(facts, Save.Day);
                HoldingTarget first = null;
                for (int i = 0; i < facts.Targets.Count && first == null; i++)
                {
                    first = facts.Targets[i].Kind == (int)kind ? facts.Targets[i] : null;
                }
                if (first == null)
                {
                    TestRefusals.TellKey(Logger, test, none);
                    return;
                }
                BeforeTest();
                if (!DraftPurchase(first))
                {
                    TestRefusals.TellKey(Logger, test, "reallife_hold_test_buy_refused");
                    return;
                }
                TestDone(HoldingText.T("reallife_hold_test_buy_drafted", "name", first.Name, "price", HoldingGame.Money(_file.Draft.Price)), TabDeals);
            });
        }

        /// <summary>Makes every held startup's dividend due today and pays it, as the day would a month after the last.</summary>
        public void TestDividend()
        {
            if (!TestReady("Holding dividend"))
            {
                return;
            }
            TestGuard("dividend", () =>
            {
                if (_file == null || _file.Held.Count == 0)
                {
                    TestRefusals.TellKey(Logger, "Holding dividend", "reallife_hold_test_no_held");
                    return;
                }
                BeforeTest();
                int day = Save.Day;
                for (int i = 0; i < _file.Held.Count; i++)
                {
                    _file.Held[i].LastDividend = day - HoldingCatalogue.HeldDividendDays;
                }
                HeldDay(day);
                TestDone(HoldingText.T("reallife_hold_test_dividend_done", "n", Num(_file.Held.Count)), TabDeals);
            });
        }
    }
}

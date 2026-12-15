using System;
using System.Collections.Generic;
using UI.Notification;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>
    /// The group's one paper: drafted in the app, signed at the HQ's desk. The incorporation and a new seat are signed here; a deal of another kind is signed by the feature that owns it.
    /// </summary>
    public sealed partial class HoldingDirector
    {

        // ------------------------------------------------------------------------------------------------- drafting

        /// <summary>
        /// Drafts the incorporation for the best HQ at today's fee. False, with the key of the reason, when the requirements are not met, the group is signed already or a Going Public session is on.
        /// </summary>
        public bool DraftIncorporate(out string why)
        {
            why = null;
            if (!_running || Save == null)
            {
                why = "reallife_hold_note_off";
                return false;
            }
            ReadGame(Save.Day);
            UnlockResult u = UnlockNow(out _, out _, out HoldingHq hq);
            if (!HoldingRules.NeedsFounding(_file))
            {
                why = "reallife_hold_note_signed_already";
            }
            else if (!HoldingGame.DesksOn)
            {
                why = "reallife_hold_why_desks";   // the paper is signed at the HQ's desk, which is there only while desk sessions run
            }
            else if (!u.Session)
            {
                why = "reallife_hold_why_session";
            }
            else if (!u.All || hq == null)
            {
                why = "reallife_hold_note_not_met";
            }
            if (why != null)
            {
                HoldingGame.Tell(NotificationType.Warning, why, null, () => Open(TabOverview));
                return false;
            }
            HoldingFile f = Make();
            HoldingRules.DraftIncorporate(f, hq.Place, hq.Name, Save.Day, HoldingGame.Level);
            f.Add(LogKind.DraftMade, Save.Day, hq.Name, f.Draft.Price);
            HoldingGame.Tell(NotificationType.Info, "reallife_hold_note_drafted", HoldingGame.Data("hq", hq.Name, "fee", HoldingGame.Money(f.Draft.Price), "days", Num(HoldingCatalogue.QuoteDays)),
                () => Open(TabDeals));
            Changed();
            return true;
        }

        /// <summary>Drafts a new seat for an unseated group, at the best other HQ of the player's: free. False, with the key of the reason, when there is none.</summary>
        public bool DraftReseat(out string why)
        {
            why = null;
            if (!_running || Save == null || _file == null || _file.State != GroupState.Unseated)
            {
                why = "reallife_hold_note_no_reseat";
                HoldingGame.Tell(NotificationType.Warning, why, null);
                return false;
            }
            if (!HoldingGame.DesksOn)
            {
                why = "reallife_hold_why_desks";
                HoldingGame.Tell(NotificationType.Warning, why, null);
                return false;
            }
            ReadGame(Save.Day);
            HoldingHq hq = BestHq();
            if (hq == null)
            {
                why = "reallife_hold_note_no_hq";
                HoldingGame.Tell(NotificationType.Warning, why, null);
                return false;
            }
            HoldingRules.DraftReseat(_file, hq.Place, hq.Name, Save.Day);
            _file.Add(LogKind.DraftMade, Save.Day, hq.Name, 0);
            HoldingGame.Tell(NotificationType.Info, "reallife_hold_note_drafted_reseat", HoldingGame.Data("hq", hq.Name, "days", Num(HoldingCatalogue.QuoteDays)), () => Open(TabDeals));
            Changed();
            return true;
        }

        /// <summary>
        /// A paper of another feature's kind put in the tray (a merger, a purchase, a deal a feature listed): the kind, what it is about, its name on the page, the price quoted today and
        /// the two numbers it keeps. False, with a notice, while the group is not seated, is strained or a shared session is on.
        /// </summary>
        public bool PutDraft(int kind, string target, string label, long price, int a = 0, int b = 0)
        {
            if (!_running || _file == null || Save == null || !_file.Seated || kind <= (int)DraftKind.Incorporate || kind == (int)DraftKind.Reseat
                || (kind > (int)DraftKind.BuyStartup && kind < HoldingCatalogue.ExtraKind))
            {
                return false;
            }
            string why = HoldingGame.InSession ? "reallife_hold_why_session" : !HoldingGame.DesksOn ? "reallife_hold_why_desks" : _file.Strained ? "reallife_hold_why_strained" : null;
            if (why != null)
            {
                HoldingGame.Tell(NotificationType.Warning, why, null);
                return false;
            }
            int day = Save.Day;
            HoldingRules.PutDraft(_file, kind, target, label, price, day, a, b);
            _file.Add(LogKind.DraftMade, day, label, price);
            HoldingGame.Tell(NotificationType.Info, "reallife_hold_note_drafted_deal", HoldingGame.Data("what", label, "price", HoldingGame.Money(price), "days", Num(HoldingCatalogue.QuoteDays)),
                () => Open(TabDeals));
            Changed();
            return true;
        }

        /// <summary>Takes the paper out of the tray.</summary>
        public void DiscardDraft()
        {
            if (_running && _file != null && _file.Draft.Any)
            {
                HoldingRules.Discard(_file.Draft);
                _skipRequirements = false;
                HoldingGame.Tell(NotificationType.Info, "reallife_hold_note_discarded", null);
                Changed();
            }
        }

        // ------------------------------------------------------------------------------------------------- what stands in the way

        /// <summary>The price the paper in the tray would have now, whole money; -1 when what it is about is gone.</summary>
        private long PriceNow(HoldingDraft d)
        {
            switch (d.Kind)
            {
                case DraftKind.Incorporate:
                    return HoldingRules.IncorporateFee(HoldingGame.Level);
                case DraftKind.Reseat:
                    return 0;
                case DraftKind.Merge:
                case DraftKind.Demerge:
                    return DealPriceNow(d);
                case DraftKind.BuyBusiness:
                case DraftKind.BuyStartup:
                    return PurchaseNow(d, out PurchaseQuote q) ? q.Total : -1;
                default:
                    try
                    {
                        return HoldingBridges.Requote != null ? HoldingBridges.Requote(d) : d.Price;
                    }
                    catch (Exception e)
                    {
                        Logger?.Error(e);
                        return d.Price;
                    }
            }
        }

        /// <summary>Why the paper in the tray cannot be signed now (None when it can), from the last read of the game.</summary>
        internal Refuse Evaluate(out long priceNow)
        {
            priceNow = 0;
            if (!_running || _file == null || Save == null)
            {
                return Refuse.NoDraft;
            }
            HoldingFile f = _file;
            priceNow = PriceNow(f.Draft);
            bool unlock = _skipRequirements || f.Draft.Kind != DraftKind.Incorporate || UnlockNow(out _, out _, out _).All;
            bool seat = f.Draft.Kind == DraftKind.Incorporate || f.Draft.Kind == DraftKind.Reseat;
            bool there = priceNow >= 0 && (!seat || BestHq() != null);
            Refuse r = HoldingRules.CanSign(f, Math.Max(0, priceNow), HoldingGame.Cash, unlock, there, Save.Day, HoldingGame.InSession);
            if (r == Refuse.None && !HoldingGame.DesksOn)
            {
                return Refuse.NoDesks;   // the paper is signed at a desk, which is there only while desk sessions run
            }
            if (r == Refuse.None && (f.Draft.Kind == DraftKind.Merge || f.Draft.Kind == DraftKind.Demerge) && !DealAllowed(f.Draft))
            {
                return Refuse.Ineligible;   // a rest, the pool or the size of the company has changed since the paper was drafted
            }
            if (r == Refuse.None && IsPurchase(f.Draft) && !PurchaseAllowed(f.Draft))
            {
                return Refuse.Ineligible;   // no room for it, or the company it was to be merged into has gone into a rest or is full
            }
            if (r == Refuse.None && TakeoverRefusedNow(f.Draft))
            {
                return Refuse.Takeover;   // the game's own takeover would refuse it, as the page says before any time is spent at the desk
            }
            if (r == Refuse.None && !FoldStillOpen(f.Draft))
            {
                return Refuse.Firm;   // the firm the startup was to be folded into has lost its live product in that market
            }
            return r;
        }

        // ------------------------------------------------------------------------------------------------- the desk

        /// <summary>Why the paper cannot be signed at the desk of an HQ now (a key), or null when it can be sat.</summary>
        internal string SignBlocked(string place)
        {
            if (!_running || _file == null || !_file.Draft.Any || Save == null)
            {
                return "reallife_hold_desk_sign_why_none";
            }
            HoldingFile f = _file;
            HoldingDraft d = f.Draft;
            if (HqAt(place) == null)
            {
                ReadGame(Save.Day);   // the office the player stands in may be one the last read did not know
            }
            if (HqAt(place) == null)
            {
                return "reallife_hold_desk_sign_why_seat";
            }
            if (d.Kind != DraftKind.Incorporate && d.Kind != DraftKind.Reseat && !string.Equals(place, f.HqPlace, StringComparison.Ordinal))
            {
                return "reallife_hold_desk_sign_why_seat";
            }
            if (d.Kind == DraftKind.Reseat && string.Equals(place, f.HqPlace, StringComparison.Ordinal))
            {
                return "reallife_hold_desk_sign_why_seat";
            }
            Refuse r = Evaluate(out _);
            switch (r)
            {
                case Refuse.None:
                case Refuse.PriceMoved:
                    return null;   // a price that moved is asked about in the session itself: the paper is made again there
                case Refuse.Lapsed:
                    return "reallife_hold_desk_sign_why_lapsed";
                case Refuse.NoCash:
                    return "reallife_hold_desk_sign_why_cash";
                case Refuse.Strained:
                    return "reallife_hold_desk_sign_why_strained";
                case Refuse.NotMet:
                    return "reallife_hold_desk_sign_why_not_met";
                case Refuse.Gone:
                    return "reallife_hold_desk_sign_why_gone";
                case Refuse.InSession:
                    return "reallife_hold_desk_sign_why_session";
                case Refuse.NotSeated:
                    return "reallife_hold_desk_sign_why_seat";
                case Refuse.Ineligible:
                    return "reallife_hold_desk_sign_why_ineligible";
                case Refuse.Takeover:
                    return "reallife_hold_desk_sign_why_takeover";
                case Refuse.Firm:
                    return "reallife_hold_desk_sign_why_firm";
                case Refuse.NoDesks:
                    return "reallife_hold_why_desks";
                default:
                    return "reallife_hold_desk_sign_why_none";
            }
        }

        /// <summary>
        /// Why the paper cannot be paid for with the town hall, said before the ninety minutes of it are spent (a key with no placeholder), or null: the price and the hall's fee together must
        /// be in the cash, which the desk's own page (<see cref="SignBlocked"/>) does not ask of the hall.
        /// </summary>
        internal string SignEarly(int choice)
        {
            if (choice != 1 || !_running || _file == null || !_file.Draft.Any || Save == null)
            {
                return null;
            }
            HoldingDraft d = _file.Draft;
            if (d.Kind == DraftKind.BuyStartup && !d.Straight)
            {
                return null;   // a startup held has no staff to tell: it has no town hall
            }
            long now = PriceNow(d);
            long hall = HoldingRules.TownHallFee(HoldingRules.HallBase(d.Kind, d.Price, now, HoldingRules.IncorporateFee(HoldingGame.Level)));
            return now >= 0 && HoldingGame.Cash < now + hall ? "reallife_hold_desk_sign_early_cash" : null;
        }

        /// <summary>
        /// The paper signed at the desk of the HQ at <paramref name="place"/>: 0 sign, 1 sign and hold a town hall, 2 not today. Done is false, with the notice's key, when nothing was signed.
        /// </summary>
        internal bool SignSession(string place, string name, int choice, out string key, out string[] pairs)
        {
            pairs = new string[0];
            key = "reallife_hold_desk_sign_why_none";
            if (!_running || _file == null || !_file.Draft.Any || Save == null)
            {
                return false;
            }
            if (choice >= 2)
            {
                key = "reallife_hold_sign_not_today";
                pairs = new[] { "what", HoldingView.DraftWhat(FactsOf(), HoldingText.Words) };
                return false;
            }
            string blocked = SignBlocked(place);
            if (blocked != null)
            {
                key = blocked;
                return false;
            }
            HoldingFile f = _file;
            HoldingDraft d = f.Draft;
            int day = Save.Day;
            Refuse r = Evaluate(out long now);
            if (r == Refuse.PriceMoved)
            {
                long was = d.Price;
                d.Price = Math.Max(0, now);
                d.QuoteDay = day;
                d.Expires = day + HoldingCatalogue.QuoteDays;
                key = "reallife_hold_sign_requoted";
                pairs = new[] { "was", HoldingGame.Money(was), "now", HoldingGame.Money(d.Price), "days", Num(HoldingCatalogue.QuoteDays) };
                Changed();
                return false;
            }
            if (r != Refuse.None)
            {
                key = "reallife_hold_sign_refused";
                return false;
            }
            bool hall = choice == 1 && !(d.Kind == DraftKind.BuyStartup && !d.Straight);   // a startup held has no staff to tell: nothing to hold a town hall for
            long hallFee = hall ? HoldingRules.TownHallFee(HoldingRules.HallBase(d.Kind, d.Price, now, HoldingRules.IncorporateFee(HoldingGame.Level))) : 0;   // on the price the page shows
            if (HoldingGame.Cash < now + hallFee)
            {
                key = "reallife_hold_desk_sign_why_cash";
                return false;
            }
            HoldingSigned signed;
            switch (d.Kind)
            {
                case DraftKind.Incorporate:
                    signed = SignIncorporate(place, now, hallFee, hall, day, out pairs);
                    break;
                case DraftKind.Reseat:
                    signed = SignReseat(place, hallFee, hall, day, out pairs);
                    break;
                case DraftKind.Merge:
                    signed = SignMerge(d, now, hallFee, hall, day, out pairs);
                    break;
                case DraftKind.Demerge:
                    signed = SignDemerge(d, now, hallFee, hall, day, out pairs);
                    break;
                case DraftKind.BuyBusiness:
                    signed = SignBuyBusiness(d, hallFee, hall, day, out pairs);
                    break;
                case DraftKind.BuyStartup:
                    signed = SignBuyStartup(d, hallFee, hall, day, out pairs);
                    break;
                default:
                    signed = SignOther(d, hall, day);
                    pairs = signed != null ? signed.Pairs : pairs;
                    break;
            }
            if (signed == null)
            {
                key = "reallife_hold_sign_refused";
                return false;
            }
            key = signed.Key;
            _skipRequirements = false;
            HoldingRules.Discard(f.Draft);
            Changed();
            return true;
        }

        private HoldingSigned SignIncorporate(string place, long fee, long hallFee, bool hall, int day, out string[] pairs)
        {
            HoldingFile f = _file;
            HoldingHq hq = HqAt(place);
            pairs = new string[0];
            if (hq == null)
            {
                return null;
            }
            HoldingRules.Seat(f, place, day);
            f.LastDay = day;
            HoldingGame.Take(fee, HoldingGame.RegisterKey, hq.Name, place, true);
            HoldingGame.Take(hallFee, HoldingGame.HallKey, hq.Name, place, true);
            f.Add(LogKind.Incorporated, day, hq.Name, fee);
            Sync(day, false);
            int shops = 0;
            int staff = hall ? Lift(HoldingCatalogue.MoodTownHall, out shops) : 0;
            long head = HoldingRules.HeadCost(f, day, HoldingGame.Level);
            pairs = new[]
            {
                "hq", hq.Name, "n", Num(f.Subs.Count), "fee", HoldingGame.Money(fee), "hall", HoldingGame.Money(hallFee), "head", HoldingGame.Money(head),
                "staff", Num(staff), "shops", Num(shops)
            };
            return new HoldingSigned { Key = hall ? "reallife_hold_sign_incorporate_hall" : "reallife_hold_sign_incorporate", Pairs = pairs, Cost = fee + hallFee };
        }

        private HoldingSigned SignReseat(string place, long hallFee, bool hall, int day, out string[] pairs)
        {
            HoldingFile f = _file;
            HoldingHq hq = HqAt(place);
            pairs = new string[0];
            if (hq == null)
            {
                return null;
            }
            HoldingRules.Seat(f, place, day);
            f.LastDay = day;
            f.HeadUnpaid = 0;
            HoldingGame.Take(hallFee, HoldingGame.HallKey, hq.Name, place, true);
            f.Add(LogKind.Reseated, day, hq.Name);
            Sync(day, false);
            int shops = 0;
            int staff = hall ? Lift(HoldingCatalogue.MoodTownHall, out shops) : 0;
            long head = HoldingRules.HeadCost(f, day, HoldingGame.Level);
            pairs = new[] { "hq", hq.Name, "head", HoldingGame.Money(head), "hall", HoldingGame.Money(hallFee), "staff", Num(staff), "shops", Num(shops) };
            return new HoldingSigned { Key = hall ? "reallife_hold_sign_reseat_hall" : "reallife_hold_sign_reseat", Pairs = pairs, Cost = hallFee };
        }

        // A deal of a kind the group does not sign itself: the feature that owns it signs it, after the group's own rules have been kept.
        private HoldingSigned SignOther(HoldingDraft d, bool hall, int day)
        {
            try
            {
                HoldingSigned signed = HoldingBridges.Sign != null ? HoldingBridges.Sign(d, hall) : null;
                if (signed != null)
                {
                    _file.Add(LogKind.DraftSigned, day, d.Label, signed.Cost);
                }
                return signed;
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                return null;
            }
        }

        /// <summary>The staff of every subsidiary feel their mood move by points (a town hall, a written note): how many were moved, at how many businesses.</summary>
        private int Lift(int points, out int shops)
        {
            shops = 0;
            int staff = 0;
            if (_file == null || points == 0 || HoldingBridges.Mood == null)
            {
                return 0;
            }
            for (int i = 0; i < _file.Subs.Count; i++)
            {
                int moved = 0;
                try
                {
                    moved = HoldingBridges.Mood(_file.Subs[i].Place, points);
                }
                catch (Exception e)
                {
                    Logger?.Error(e);
                }
                staff += moved;
                shops += moved > 0 ? 1 : 0;
            }
            return staff;
        }
    }
}

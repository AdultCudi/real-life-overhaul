using System;
using System.Collections.Generic;
using BigAmbitions.Items;
using Entities;
using Helpers;
using Localizor;
using UI.Smartphone.Apps.Contacts;
using UnityEngine;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The hold of the game's own delivery hour: the orders to the places with chosen days are held to the day's part, the game moves and charges the parts, and in the same
    /// tick every amount goes back and the counts of the week are put right. The game goes by two counts that only a Monday clears, a wholesaler's line's
    /// (DeliveryContractItem.amountOrderedThisWeek) and an importer's of each product (GameInstance.itemsOrderedThisWeekByImporter), and a whole order's Monday delivery is
    /// never left in either. So the parts are taken out of both and counted in the mod's own line of the save (<see cref="PartWeek"/>, <see cref="ImportTaken"/>), and the game's
    /// weekly limit, its lower one in a shortage and its large purchases go by the week's amount as they do for a whole order. What is decided is decided in
    /// DeliveryDayRules and ImportParts, which the offline checks run. Nothing per frame: one pass over the orders at 08:00, none while no place has chosen days.
    /// </summary>
    internal static partial class LogisticsGame
    {
        private struct HeldLine
        {
            public DeliveryContractItem Line;
            public int Amount, Part;   // its standing amount, and the part written for this hour's delivery
            public int Week, Last;     // its two counts before the delivery
        }

        private sealed class HeldOrder
        {
            public DeliveryContract Order;
            public string Place, Seller;
            public int First;             // the place of its first line among those held
            public int Next, On;          // the day it had, and the day its part is for
            public bool Apart;            // it comes in parts, counted apart from the game's counts
            public bool Urgent;           // it was marked urgent
            public bool Rest;             // ...and brings what the week still had to come
            public bool Nothing = true;   // every line was held to nothing
        }

        private struct HeldProduct
        {
            public ImportProduct Product;
            public int Amount, Part, Week;   // its amount, the one written for the delivery, and its count of the week before it
            public int Plan, Share;          // the order it is of, and the share of the importer's limit it has; -1 for none
            public bool Parts;               // it comes in parts
        }

        private sealed class HeldPlan
        {
            public ImportPartnership Order;
            public string Importer;
            public int Next, On, Came;   // the day it had, the day its parts are for, and the pieces they brought
            public bool Rest;            // an urgent order that brings what the week still had to come
        }

        private static readonly List<HeldLine> HeldLines = new List<HeldLine>(16);            // the wholesalers' lines whose amounts are held for this hour's delivery
        private static readonly List<HeldOrder> HeldOrders = new List<HeldOrder>(8);          // ...and their orders
        private static readonly List<HeldProduct> HeldProducts = new List<HeldProduct>(16);   // the importers' products, the same
        private static readonly List<HeldPlan> HeldPlans = new List<HeldPlan>(8);
        private static readonly List<ImportLine> ImportLines = new List<ImportLine>(32);      // the importers' orders as the rules read them, kept from hold to hold
        private static readonly List<ImportProduct> ImportGoods = new List<ImportProduct>(32);            // ...the product of each
        private static readonly List<ImportPartnership> ImportOrders = new List<ImportPartnership>(32);   // ...and its order
        private static readonly List<ImportShare> Shares = new List<ImportShare>(8);          // the importers' products that come in parts somewhere
        private static readonly List<Address> ShareAt = new List<Address>(8);                 // ...whose each is
        private static readonly List<ItemAmountTarget> ShareEntry = new List<ItemAmountTarget>(8);   // ...and the importer's count the day's parts were taken off, null for none
        private static ColdState _heldFor;   // the state the parts are counted in while orders are held; null while none are
        private static ColdState _after;     // ...once they are put back, until what follows the delivery is done (AfterOrders)
        private static int _heldDay, _heldWhich;

        public const int HoldDue = 0;      // a hold of the orders the game delivers this hour: those due today
        public const int HoldEvery = 1;    // ...of every order whatever its day: the test's dry run, put back at once
        public const int HoldMissed = 2;   // ...of the orders whose delivery hour went by undelivered, which the hour watch is about to bring

        /// <summary>
        /// Holds the orders to the places with chosen days to what comes now, before the game's own 08:00 deliveries (BusinessHelper.HandleWholesaleDeliveries,
        /// ImportPartnership.DoAllDeliveries): the amount set on an order is the week's, so each chosen day brings its part (<see cref="DeliveryDayRules.Part"/>), an
        /// order put off by a day every part it was due since (<see cref="DeliveryDayRules.Parts"/>), and an urgent one all that the week still has to come
        /// (<see cref="DeliveryDayRules.Rest"/>). The game then moves and charges that, and <see cref="ReleaseOrders"/> puts every amount back in the same tick.
        /// <paramref name="which"/> chooses the orders: <see cref="HoldDue"/> (the game's own hour), <see cref="HoldEvery"/> (the test's dry run) or
        /// <see cref="HoldMissed"/> (the hour watch is about to bring them). What the parts bring is counted in <paramref name="cold"/>. Returns the amounts held.
        /// </summary>
        public static int HoldOrders(Func<string, int, int> maskAt, int day, int hour, int which, ColdState cold)
        {
            ReleaseOrders();
            _after = null;
            ClearShares();
            GameInstance s = Save;
            if (s == null || cold == null)
            {
                return 0;
            }
            _heldFor = cold;
            _heldDay = day;
            _heldWhich = which;
            bool limits = s.gameVariables != null && !DeliveryHelper.AreWholesaleAndImportLimitsDisabled();
            HoldImports(s, maskAt, hour, limits);
            HoldContracts(s, maskAt, hour, limits);
            if (HeldLines.Count == 0 && HeldProducts.Count == 0 && Shares.Count == 0)
            {
                _heldFor = null;   // nothing to put back
            }
            return HeldLines.Count + HeldProducts.Count;
        }

        // Whether a hold takes an order by its day: see the three kinds of hold. An order missed is one the hour watch counts so (HourRules.Missed).
        private static bool Taken(int next, int day, int hour, int which) =>
            which == HoldEvery || (which == HoldDue ? next == day : next >= 1 && (next < day || (next == day && hour >= DeliveryDayRules.DeliveryHour)));

        // The day an order comes for: today, or the day one brought late was due, whose part it brings.
        private static int ComesFor(int next) => _heldWhich == HoldMissed ? next : _heldDay;

        // ---- the wholesalers

        // Their amounts: the week's, as the game would deliver it as a whole order (less in a shortage), split. One that comes whole is held within the weekly limit, for the game's own
        // cut of an amount after a delivery on any day but a Monday is undone with the hold (DeliveryDayRules.Within). A shortage begins on a Monday in this same hour, after the hold and before
        // the deliveries: that day's part is of the whole amount then, and the parts after it bring what the week's lower amount still has.
        private static void HoldContracts(GameInstance s, Func<string, int, int> maskAt, int hour, bool limits)
        {
            bool monday = DeliveryDayRules.Weekday(_heldDay) == 0;
            List<DeliveryContract> contracts = s.DeliveryContracts;
            for (int i = 0; contracts != null && i < contracts.Count; i++)
            {
                DeliveryContract c = contracts[i];
                bool taken = Enabled(c) && Taken(c.nextDeliveryDay, _heldDay, hour, _heldWhich);
                if (!taken && !Tomorrow(c))
                {
                    continue;
                }
                int on = taken ? ComesFor(c.nextDeliveryDay) : _heldDay, mask = Between(c, out string place, out string seller) ? maskAt(place, on) : 0;
                if (mask == 0)
                {
                    continue;   // no days chosen at its place: the game's own
                }
                LateOrder note = LateFor(c, _heldFor.Late);
                bool come = DeliveryDayRules.Come(note, on);
                if (!taken)
                {
                    if (DeliveryDayRules.PassedOver(c.repeatingOrder, c.isUrgentOrder, come, DeliveryDayRules.OwedFrom(note, _heldDay, _heldDay) < _heldDay, mask, c.nextDeliveryDay, _heldDay))
                    {
                        DeliveryDayRules.PutOff(_heldFor.Late, place, seller, _heldDay, c.nextDeliveryDay);   // today's part comes with it tomorrow
                    }
                    continue;
                }
                int from = _heldWhich == HoldEvery ? on : DeliveryDayRules.OwedFrom(note, c.nextDeliveryDay, on);   // an order put off brings the parts since it was first due
                OrderKind kind = DeliveryDayRules.KindOf(c.repeatingOrder, c.isUrgentOrder, come, from < on, mask, on);
                var h = new HeldOrder { Order = c, Place = place, Seller = seller, First = HeldLines.Count, Next = c.nextDeliveryDay, On = on, Urgent = c.isUrgentOrder };
                h.Apart = kind != OrderKind.Whole && DeliveryDayRules.InParts(mask);
                h.Rest = kind == OrderKind.Rest;
                HeldOrders.Add(h);   // before its lines, so a fault among them still has it put back
                BuildingRegistration shop = limits ? BuildingHelper.GetBuildingRegistration(c.wholesaleAddress) : null;
                for (int k = 0; k < c.items.Count; k++)
                {
                    DeliveryContractItem line = c.items[k];
                    if (line == null || line.amount <= 0)
                    {
                        continue;
                    }
                    Item item = limits ? line.ItemCached : null;
                    int week = item != null && shop != null ? DeliveryHelper.GetOrderAmount(line, item, shop) : line.amount;
                    int came = h.Apart && week < line.amount ? _heldFor.CameIn(place, seller, line.itemName, DeliveryDayRules.MondayOf(on)) : 0;
                    int part = DeliveryDayRules.Brings(kind, line.amount, week, came, maskAt, place, from, on);
                    if (!h.Apart)   // the parts are the week's own amount, with a late one last week's beside it: the game's count of what came on top says nothing about them
                    {
                        part = DeliveryDayRules.Within(part, item != null ? item.maxWholesaleOrderAmount : 0, line.amountOrderedThisWeek, monday);
                    }
                    // Held even where the part is the whole amount (a week of one day, a one-off order): the game's cut after the delivery is undone with it
                    HeldLines.Add(new HeldLine { Line = line, Amount = line.amount, Part = part, Week = line.amountOrderedThisWeek, Last = line.amountOrderedLastWeek });
                    line.amount = part;
                    h.Nothing &= part == 0;
                    if (h.Apart)
                    {
                        line.amountOrderedLastWeek = 0;   // what the delivery counts to either week is then what came (PartWeek.Settle)
                    }
                }
            }
        }

        // An urgent order for tomorrow, in the game's own hour: pressed this morning, it may have passed over a part of today's.
        private static bool Tomorrow(DeliveryContract c) => _heldWhich == HoldDue && Enabled(c) && c.isUrgentOrder && c.nextDeliveryDay == _heldDay + 1;

        private static bool Tomorrow(ImportPartnership p) => _heldWhich == HoldDue && Active(p) && p.isUrgentOrder && p.nextDeliveryDay == _heldDay + 1;

        // What is noted of an urgent order the game has dealt with: once the rest of the week has come it stands on the Monday after, and where the money did not cover it the game
        // brings it again tomorrow, with what it was to bring today.
        private static void Noted(string order, string seller, int was, int next, bool urgent, int came)
        {
            if (urgent)
            {
                DeliveryDayRules.PutOff(_heldFor.Late, order, seller, was, next);
            }
            else if (came > 0)
            {
                DeliveryDayRules.Forward(_heldFor.Late, order, seller, _heldDay, next);
            }
        }

        // The counts of the orders that came in parts, and the mark of the urgent ones.
        private static void SettleContracts()
        {
            for (int i = 0; i < HeldOrders.Count; i++)
            {
                HeldOrder h = HeldOrders[i];
                int end = i + 1 < HeldOrders.Count ? HeldOrders[i + 1].First : HeldLines.Count, came = 0;
                bool reached = h.Order.nextDeliveryDay != h.Next, first = false;   // the game and the hour watch move an order's day before anything of it comes
                PartWeek week = h.Apart && reached ? _heldFor.WeekFrom(h.Place, h.Seller, DeliveryDayRules.MondayOf(h.On), out first) : null;
                for (int k = h.First; h.Apart && k < end; k++)
                {
                    HeldLine l = HeldLines[k];
                    if (week == null)
                    {
                        l.Line.amountOrderedLastWeek += l.Last;   // not delivered: as it was
                        continue;
                    }
                    came += week.Settle(l.Line.itemName, first, DeliveryDayRules.MondayOf(_heldDay) >= h.Next, l.Week, l.Last,
                        ref l.Line.amountOrderedThisWeek, ref l.Line.amountOrderedLastWeek);
                }
                if (reached && h.Urgent && h.Nothing)
                {
                    h.Order.isUrgentOrder = false;   // the week's limit had nothing left for it; the game clears the mark only where something is to come, so next week's would come as urgent
                }
                else if (reached && h.Rest)
                {
                    Noted(h.Place, h.Seller, h.Next, h.Order.nextDeliveryDay, h.Order.isUrgentOrder, came);
                }
            }
        }

        // ---- the importers

        // Their products: ImportParts shares each importer's weekly limit and says what each line brings. The day's parts are taken off the importer's count for the delivery, so the
        // game, which would hold them to what its other orders left of the limit, brings them as they are.
        private static void HoldImports(GameInstance s, Func<string, int, int> maskAt, int hour, bool limits)
        {
            List<ImportPartnership> all = s.importPartnerships;
            bool monday = _heldWhich == HoldDue && DeliveryDayRules.Weekday(_heldDay) == 0, any = false;
            int from = _heldDay;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                ImportPartnership p = all[i];
                bool due = Active(p) && Taken(p.nextDeliveryDay, _heldDay, hour, _heldWhich), tomorrow = Tomorrow(p);
                if ((!due && !tomorrow && (!monday || !Active(p))) || !p.isRepeatingOrder || !Ahead(p, maskAt, due ? ComesFor(p.nextDeliveryDay) : _heldDay))
                {
                    continue;
                }
                LateOrder note = tomorrow ? LateFor(p, _heldFor.Late) : null;
                if (tomorrow && DeliveryDayRules.PassedOver(true, true, DeliveryDayRules.Come(note, _heldDay), DeliveryDayRules.OwedFrom(note, _heldDay, _heldDay) < _heldDay, MasksAhead[0],
                        p.nextDeliveryDay, _heldDay))
                {
                    DeliveryDayRules.PutOff(_heldFor.Late, p.id, Key(p.importAddress), _heldDay, p.nextDeliveryDay);   // the parts of today come with it tomorrow
                }
                any |= due || monday;   // on a Monday also where none of the parts come today: what the other orders take of the week's limit is noted then
                from = due ? Math.Min(from, ComesFor(p.nextDeliveryDay)) : from;
            }
            if (!any)
            {
                return;
            }
            int n = ReadImports(all, maskAt, hour);
            ImportParts.Find(ImportLines, n, Shares);
            for (int i = 0; i < Shares.Count; i++)
            {
                ImportShare share = Shares[i];
                Address importer = ImporterOf(share, n);
                ItemAmountTarget entry = CountOf(importer, share.Item, false);
                ShareAt.Add(importer);
                ShareEntry.Add(null);
                share.Most = limits ? MostOf(importer, share.Item) : int.MaxValue;
                share.Count = entry != null ? Math.Max(0, entry.targetAmount) : 0;
                share.Taken = monday ? share.Count : _heldFor.TakenOf(share.Importer, share.Item, DeliveryDayRules.MondayOf(from));
            }
            for (int i = 0; i < n; i++)
            {
                ImportLine l = ImportLines[i];
                if (l.Due && l.Target && ImportParts.Of(Shares, l.Importer, l.Item) != null)
                {
                    l.Lacks = ImportGoods[i].GetAmountToBuy(true);   // (counts the place's pallets, as the game's delivery does)
                }
            }
            ImportParts.Hold(ImportLines, n, Shares, monday);
            for (int i = 0; i < n; i++)
            {
                HoldImport(i);
            }
            for (int i = 0; i < Shares.Count && _heldWhich != HoldEvery; i++)
            {
                if (Shares[i].Off > 0 && Shares[i].Most != int.MaxValue)
                {
                    ShareEntry[i] = CountOf(ShareAt[i], Shares[i].Item, true);
                    ShareEntry[i].targetAmount -= Shares[i].Off;
                }
            }
        }

        // Every product with an amount of the orders that run, as the rules read it; the lines are kept for the next hold.
        private static int ReadImports(List<ImportPartnership> all, Func<string, int, int> maskAt, int hour)
        {
            ImportGoods.Clear();   // (a hold that held nothing is never released, so its lists are still full)
            ImportOrders.Clear();
            int n = 0;
            for (int i = 0; i < all.Count; i++)
            {
                ImportPartnership p = all[i];
                if (!Active(p))
                {
                    continue;
                }
                bool due = Taken(p.nextDeliveryDay, _heldDay, hour, _heldWhich);
                int on = due ? ComesFor(p.nextDeliveryDay) : _heldDay;
                string importer = Key(p.importAddress);
                LateOrder note = p.isRepeatingOrder && _heldWhich != HoldEvery ? LateFor(p, _heldFor.Late) : null;
                bool chosen = due && Standing(p) && Ahead(p, maskAt, on), come = DeliveryDayRules.Come(note, on);
                int owed = due ? DeliveryDayRules.OwedFrom(note, p.nextDeliveryDay, on) : on;
                for (int k = 0; k < p.products.Count; k++)
                {
                    ImportProduct product = p.products[k];
                    string place = product != null && product.amount > 0 ? PlaceOf(product) : null;
                    if (place == null)
                    {
                        continue;
                    }
                    if (n == ImportLines.Count)
                    {
                        ImportLines.Add(new ImportLine());
                    }
                    ImportLine l = ImportLines[n++];
                    l.Importer = importer;
                    l.Item = product.itemName;
                    l.Amount = product.amount;
                    l.Day = on;
                    l.Mask = DeliveryDayRules.MaskFor(maskAt(place, on));
                    l.Regular = p.isRepeatingOrder && !p.isTarget;
                    l.Due = due;
                    l.Urgent = p.isUrgentOrder;
                    l.Come = come;
                    l.Chosen = chosen;
                    l.Target = p.isTarget;
                    l.Lacks = 0;
                    l.Owed = l.Regular ? DeliveryDayRules.Owed(product.amount, maskAt, place, owed, on) : 0;
                    l.Arrived = l.InParts ? _heldFor.CameIn(p.id, importer, product.itemName, DeliveryDayRules.MondayOf(on)) : 0;
                    ImportGoods.Add(product);
                    ImportOrders.Add(p);
                }
            }
            return n;
        }

        // One line held to what it brings. In a session another player's order is never touched: it takes its share of the limit, and the game holds it to what is left.
        private static void HoldImport(int i)
        {
            ImportLine l = ImportLines[i];
            if (l.Brings < 0 || (!l.Parts && Another(ImportOrders[i])))
            {
                return;
            }
            ImportProduct product = ImportGoods[i];
            int amount = ImportParts.Written(l), share = -1;
            for (int k = 0; k < Shares.Count; k++)
            {
                share = Shares[k].Item == l.Item && Shares[k].Importer == l.Importer ? k : share;
            }
            if (HeldPlans.Count == 0 || !ReferenceEquals(HeldPlans[HeldPlans.Count - 1].Order, ImportOrders[i]))
            {
                HeldPlans.Add(new HeldPlan { Order = ImportOrders[i], Importer = l.Importer, Next = ImportOrders[i].nextDeliveryDay, On = l.Day });
            }
            if (l.Parts)
            {
                Shares[share].Off += l.Brings;
                HeldPlans[HeldPlans.Count - 1].Rest |= l.Urgent;
            }
            HeldProducts.Add(new HeldProduct
            {
                Product = product, Amount = product.amount, Part = amount, Week = product.amountOrderedThisWeek, Plan = HeldPlans.Count - 1, Share = share, Parts = l.Parts
            });
            product.amount = amount;
        }

        // What the parts brought, noted for their week and out of the importers' counts again. On a Monday the game has cleared them all at the end of its pass, so there is none to put right.
        private static void SettleImports()
        {
            for (int i = 0; i < HeldProducts.Count; i++)
            {
                HeldProduct h = HeldProducts[i];
                HeldPlan plan = HeldPlans[h.Plan];
                if (h.Share < 0 || plan.Order.nextDeliveryDay == plan.Next)
                {
                    continue;   // its product comes in parts nowhere, or its order was not delivered
                }
                ImportShare share = Shares[h.Share];
                share.Reached = true;
                if (h.Parts)
                {
                    int came = ImportParts.Came(h.Week, h.Product.amountOrderedThisWeek, h.Product.amountOrderedLastWeek, DeliveryDayRules.MondayOf(_heldDay) >= plan.Next);
                    share.Came += came;
                    plan.Came += came;
                    if (came > 0 && !string.IsNullOrEmpty(plan.Order.id))
                    {
                        _heldFor.WeekFrom(plan.Order.id, plan.Importer, DeliveryDayRules.MondayOf(plan.On), out bool _).Add(h.Product.itemName, came);
                    }
                }
            }
            for (int i = 0; i < ShareEntry.Count; i++)
            {
                ImportShare share = Shares[i];
                ItemAmountTarget entry = ShareEntry[i] != null || share.Came > 0 ? CountOf(ShareAt[i], share.Item, false) : null;
                if (entry == null || (ShareEntry[i] != null && !ReferenceEquals(entry, ShareEntry[i])))
                {
                    continue;
                }
                entry.targetAmount = ImportParts.CountAfter(entry.targetAmount, ShareEntry[i] != null ? share.Off : 0, share.Came);
                if (entry.targetAmount == 0)
                {
                    Save.itemsOrderedThisWeekByImporter[ShareAt[i]].Remove(entry);   // none is the same to the game, which makes one with the first delivery
                }
            }
            for (int i = 0; i < HeldPlans.Count; i++)
            {
                HeldPlan plan = HeldPlans[i];
                if (plan.Rest && plan.Order.nextDeliveryDay != plan.Next)
                {
                    Noted(plan.Order.id, plan.Importer, plan.Next, plan.Order.nextDeliveryDay, plan.Order.isUrgentOrder, plan.Came);
                }
            }
        }

        private static bool Active(ImportPartnership p) => p != null && p.isActive && p.products != null && p.importAddress != null;

        private static bool Another(ImportPartnership p) => GoingPublic.InSession && GoingPublic.Foreign(BuildingHelper.GetBuildingRegistration(p.headquartersAddress));

        private static Address ImporterOf(ImportShare share, int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (ImportLines[i].Item == share.Item && ImportLines[i].Importer == share.Importer)
                {
                    return ImportOrders[i].importAddress;
                }
            }
            return null;
        }

        // The game's count of an importer's deliveries of a product in the week (ImportPartnership.GetItemAmountOrderedThisWeek reads it); null where there is none, unless it is to be made.
        private static ItemAmountTarget CountOf(Address importer, string item, bool make)
        {
            GameInstance s = Save;
            if (s.itemsOrderedThisWeekByImporter == null)
            {
                if (!make)
                {
                    return null;
                }
                s.itemsOrderedThisWeekByImporter = new Dictionary<Address, List<ItemAmountTarget>>();
            }
            if (!s.itemsOrderedThisWeekByImporter.TryGetValue(importer, out List<ItemAmountTarget> counts) || counts == null)
            {
                if (!make)
                {
                    return null;
                }
                s.itemsOrderedThisWeekByImporter[importer] = counts = new List<ItemAmountTarget>();
            }
            for (int i = 0; i < counts.Count; i++)
            {
                if (counts[i] != null && counts[i].itemName == item)
                {
                    return counts[i];
                }
            }
            if (!make)
            {
                return null;
            }
            var entry = new ItemAmountTarget(item, 0);
            counts.Add(entry);
            return entry;
        }

        // An importer's weekly limit of a product by the game's own rule (ImportPartnership.DoDeliveries); int.MaxValue where it has none.
        private static int MostOf(Address importer, string item) => DeliveryHelper.ShouldLimitImporterMaxAmount(item, importer) ? LimitOf(item) : int.MaxValue;

        // ImportPartnership.GetMaxOrderAmountPerImporter, which is private.
        private static int LimitOf(string item)
        {
            Item kind = ItemsGetter.GetByName(item);
            int most = kind != null ? kind.maxOrderAmountPerImporter : 0;
            return ProductMarketHelper.IsProductInMarketEvent(item, MarketEventType.ProductShortage) ? Mathf.RoundToInt(most * DeliveryHelper.ProductShortageAmountMultiplier) : most;
        }

        // ---- and put back

        /// <summary>True while orders are held for a delivery.</summary>
        public static bool HoldingOrders => _heldFor != null;

        /// <summary>
        /// The standing amount of a wholesaler's line: the one it gets back after the delivery while it is held to a part, else its own. The hour watch keeps the same
        /// lines around a delivery on another day than a Monday and asks for it (HourWatch.Standing), whichever of the two holds comes first.
        /// </summary>
        public static int StandingOf(DeliveryContractItem line)
        {
            for (int i = 0; i < HeldLines.Count; i++)
            {
                if (ReferenceEquals(HeldLines[i].Line, line))
                {
                    return HeldLines[i].Amount;
                }
            }
            return line != null ? line.amount : 0;
        }

        /// <summary>
        /// Puts every held order's standing amount back, and the counts of the week right. An amount that is neither the hold's own nor the standing one (the player
        /// set another in the second the hold stood, when the game's own end of the hour did not come) is left as it is (<see cref="DeliveryDayRules.PutsBack"/>). Returns the
        /// amounts that stand again. <see cref="AfterOrders"/> does what follows a delivery.
        /// </summary>
        public static int ReleaseOrders()
        {
            if (_heldFor == null)
            {
                return 0;
            }
            int n = 0;
            for (int i = 0; i < HeldLines.Count; i++)
            {
                HeldLine l = HeldLines[i];
                if (DeliveryDayRules.PutsBack(l.Line.amount, l.Part, l.Amount, true))   // (the game cuts a wholesaler's amount after its delivery)
                {
                    l.Line.amount = l.Amount;
                    n++;
                }
            }
            for (int i = 0; i < HeldProducts.Count; i++)
            {
                HeldProduct h = HeldProducts[i];
                if (DeliveryDayRules.PutsBack(h.Product.amount, h.Part, h.Amount, false))
                {
                    h.Product.amount = h.Amount;
                    n++;
                }
            }
            try
            {
                SettleContracts();
                SettleImports();
                _after = _heldWhich == HoldDue && Shares.Count > 0 ? _heldFor : null;
            }
            finally
            {
                _heldFor = null;
                HeldLines.Clear();
                HeldOrders.Clear();
                HeldProducts.Clear();
                HeldPlans.Clear();
                ImportGoods.Clear();
                ImportOrders.Clear();
                if (_after == null)
                {
                    ClearShares();
                }
            }
            return n;
        }

        private static void ClearShares()
        {
            Shares.Clear();
            ShareAt.Clear();
            ShareEntry.Clear();
        }

        /// <summary>
        /// After the game's own pass over the importers, for the products that come in parts: on a Monday what their other orders took of the week's limit is noted for the parts
        /// still to come, and the game's two answers to a week's large order are given, which it cannot see in a part: the importer's message that the weekly limit was
        /// reached, and the large purchase that may bring a shortage the week after. On a Monday with the limit as that morning's new shortages leave it.
        /// </summary>
        public static void AfterOrders()
        {
            ColdState cold = _after;
            _after = null;
            if (cold == null)
            {
                return;
            }
            try
            {
                bool monday = DeliveryDayRules.Weekday(_heldDay) == 0, limits = Save.gameVariables != null && !DeliveryHelper.AreWholesaleAndImportLimitsDisabled();
                for (int i = 0; i < Shares.Count; i++)
                {
                    ImportShare share = Shares[i];
                    bool none = ProductMarketHelper.IsProductInMarketEvent(share.Item, MarketEventType.ProductBackorder, string.Empty);   // in a backorder nothing comes to anybody
                    int most = limits ? MostOf(ShareAt[i], share.Item) : int.MaxValue;
                    share.Short = !none && ImportParts.Tells(share, most, monday);
                    if (!monday)
                    {
                        continue;
                    }
                    cold.Take(share.Importer, share.Item, _heldDay, none || most == int.MaxValue ? 0 : share.Count + share.Others);
                    if (!none && share.Came > 0)
                    {
                        LargePurchase(share.Item, ImportParts.Week(share, most), ShareAt[i]);
                    }
                }
                TellLimits();
            }
            finally
            {
                ClearShares();
            }
        }

        // ImportPartnership.CreateLargePurchaseEvents' own body for a product, with the pieces of the whole week.
        private static void LargePurchase(string item, int pieces, Address importer)
        {
            if (DeliveryHelper.ShouldLimitImporterMaxAmount(item)
                && ImportParts.Large(pieces, LimitOf(item), ProductMarketHelper.ProductMarketSettings.percentageOrderedToConsiderALargePurchase)
                && !ProductMarketHelper.IsProductInMarketEvent(item, MarketEventType.LargePlayerPurchase))
            {
                ProductMarketHelper.CreateItemRelatedMarketEvent(MarketEventType.LargePlayerPurchase, item, null, importer);
            }
        }

        // The importer's own message, the game's text, once for all its products that were short (ImportPartnership.SendAmountExceededNotification).
        private static void TellLimits()
        {
            for (int i = 0; i < Shares.Count; i++)
            {
                if (!Shares[i].Short)
                {
                    continue;
                }
                string names = Shares[i].Item.GetLocalization();
                for (int k = i + 1; k < Shares.Count; k++)
                {
                    if (Shares[k].Short && Shares[k].Importer == Shares[i].Importer)
                    {
                        names += ", " + Shares[k].Item.GetLocalization();
                        Shares[k].Short = false;
                    }
                }
                Contact.GetContact(BuildingHelper.GetBuildingRegistration(ShareAt[i]), ContactCategoryName.ImportsAndGoods)
                    .SendMessage(new TextMessage("ba:messagetype_phone_import_partnership_delivery_weekly_limit_exceeded", new Dictionary<string, string> { { "products", names } }));
            }
        }

        // ---- the player's press for an urgent order

        /// <summary>
        /// Whether an urgent order for tomorrow brings more of a wholesaler's repeating order than its delivery due tomorrow does, at a place with chosen days, in any of its
        /// lines (<see cref="DeliveryDayRules.Sooner"/>).
        /// </summary>
        public static bool Sooner(DeliveryContract c, Func<string, int, int> maskAt, List<LateOrder> late)
        {
            int tomorrow = Day + 1, mask = Standing(c) && c.nextDeliveryDay == tomorrow && Between(c, out string place, out string _) ? maskAt(place, tomorrow) : 0;
            if (mask == 0)
            {
                return false;
            }
            LateOrder note = LateFor(c, late);
            bool come = DeliveryDayRules.Come(note, tomorrow), owes = DeliveryDayRules.OwedFrom(note, tomorrow, tomorrow) < tomorrow;
            for (int i = 0; i < c.items.Count; i++)
            {
                if (c.items[i] != null && DeliveryDayRules.Sooner(c.items[i].amount, mask, tomorrow, come, owes))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>The same of a repeating order with an importer, in any product of it, each by the days of its own place. An order set to a target brings no more for being urgent.</summary>
        public static bool Sooner(ImportPartnership p, Func<string, int, int> maskAt, List<LateOrder> late)
        {
            int tomorrow = Day + 1;
            if (!Standing(p) || p.isTarget || p.importAddress == null || p.nextDeliveryDay != tomorrow || !Ahead(p, maskAt, tomorrow))
            {
                return false;
            }
            LateOrder note = LateFor(p, late);
            bool come = DeliveryDayRules.Come(note, tomorrow), owes = DeliveryDayRules.OwedFrom(note, tomorrow, tomorrow) < tomorrow;
            for (int i = 0; i < p.products.Count; i++)
            {
                string place = PlaceOf(p.products[i]);
                if (place != null && DeliveryDayRules.Sooner(p.products[i].amount, DeliveryDayRules.MaskFor(maskAt(place, tomorrow)), tomorrow, come, owes))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// A press on the game's own button for an urgent order while a part of the order is due tomorrow. The game looks at the order's day alone: tomorrow, and it refuses;
        /// any other, and it asks its question. So the day after tomorrow stands on the order for the length of the press, and its own day is back before anything else of the game
        /// runs. The answer to the question writes tomorrow and the mark itself (BizManContractSettings.MakeUrgentOrder, PurchasingAgentPlanUI.MakeUrgentOrder).
        /// </summary>
        public static bool PressUrgent(DeliveryContract c, Func<bool> press)
        {
            int next = c.nextDeliveryDay;
            c.nextDeliveryDay = next + 1;
            try
            {
                return press();
            }
            finally
            {
                c.nextDeliveryDay = next;
            }
        }

        public static bool PressUrgent(ImportPartnership p, Func<bool> press)
        {
            int next = p.nextDeliveryDay;
            p.nextDeliveryDay = next + 1;
            try
            {
                return press();
            }
            finally
            {
                p.nextDeliveryDay = next;
            }
        }

        // ---- an older save

        /// <summary>
        /// A save made before version 1.0.54 has this week's parts in the game's own counts (<see cref="ColdState.Mixed"/>). Once, as the save is loaded, what came of them is noted for
        /// their week, no more than was due, and an importer's count loses what the product's own count has of a repeating order in parts (the Monday's part is in neither:
        /// the game had counted it to the week before, as the hour watch had a wholesaler's). Returns the counts put right.
        /// </summary>
        public static int TakeApart(Func<string, int, int> maskAt, int day, int hour, ColdState cold)
        {
            GameInstance s = Save;
            int n = 0, monday = HourRules.LatestMonday(day, hour), last = hour >= DeliveryDayRules.DeliveryHour ? day : day - 1;
            List<ImportPartnership> partnerships = s != null ? s.importPartnerships : null;
            for (int i = 0; partnerships != null && i < partnerships.Count; i++)
            {
                ImportPartnership p = partnerships[i];
                for (int k = 0; Active(p) && p.isRepeatingOrder && !p.isTarget && k < p.products.Count; k++)
                {
                    ImportProduct product = p.products[k];
                    string place = PlaceOf(product);
                    if (place == null || monday < 1 || !DeliveryDayRules.InParts(maskAt(place, last)))
                    {
                        continue;
                    }
                    ItemAmountTarget entry = CountOf(p.importAddress, product.itemName, false);
                    if (entry != null && entry.targetAmount > 0)
                    {
                        entry.targetAmount -= Math.Min(entry.targetAmount, product.amountOrderedThisWeek);
                        n++;
                    }
                    int came = Math.Min(product.amountOrderedLastWeek + product.amountOrderedThisWeek, DeliveryDayRules.Parts(product.amount, maskAt, place, monday, last));
                    if (came > 0 && !string.IsNullOrEmpty(p.id))
                    {
                        cold.WeekFrom(p.id, Key(p.importAddress), monday, out bool _).Add(product.itemName, came);
                    }
                }
            }
            List<DeliveryContract> contracts = s != null ? s.DeliveryContracts : null;
            for (int i = 0; contracts != null && i < contracts.Count && monday >= 1; i++)
            {
                DeliveryContract c = contracts[i];
                if (!Enabled(c) || !c.repeatingOrder || !Between(c, out string at, out string seller) || !DeliveryDayRules.InParts(maskAt(at, last)))
                {
                    continue;
                }
                for (int k = 0; k < c.items.Count; k++)
                {
                    DeliveryContractItem line = c.items[k];
                    int came = line != null ? Math.Min(line.amountOrderedLastWeek, DeliveryDayRules.Parts(line.amount, maskAt, at, monday, last)) : 0;
                    if (came > 0)
                    {
                        cold.WeekFrom(at, seller, monday, out bool _).Add(line.itemName, came);
                        n++;
                    }
                }
            }
            return n;
        }
    }
}

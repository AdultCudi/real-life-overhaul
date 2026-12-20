using System;
using System.Collections.Generic;
using RealLifeOverhaul.Economy.Dealership;
using SupplierEngine = RealLifeOverhaul.Suppliers.SupplierEngine;
using SupplierRules = RealLifeOverhaul.Suppliers.SupplierRules;

// Money and goods lost or had for nothing in the older businesses, each reproduced here:
//   1. a Car Showroom with fixed prices: a buyer waiting, or out on a test drive, was held to any asking price set after their offer;
//   2. the trade auction: a bid in a lot's last hour was never answered, and the trade paid more for the car at once than the lot had cost;
//   3. suppliers: a business shut down in BizMan, or left behind by a move, kept its contracts, and a whole delivery was charged every week.
internal static partial class Program
{
    private static void OlderBusiness()
    {
        OlderBizPrice();
        OlderBizAuction();
        OlderBizSuppliers();
    }

    // ------------------------------------------------------------------------------------------------- 1: the price a buyer agreed to

    private static void OlderBizPrice()
    {
        // A car worth 20,000. An ordinary offer of 19,000 waits; the price goes just under it, fixed prices are switched on (the offer
        // reaches the price, so it stays), and the price goes to the top.
        var y = BizYard("Ob~1", 2, 1000);
        StockCar car = y.Cars[0], other = y.Cars[1];
        y.Deals.Add(new DealerOffer { Id = 1, Car = car.Id, Customer = "Waiting", Offer = 19000, Ceiling = 19500, Expires = 500 });
        y.Deals.Add(new DealerOffer { Id = 2, Car = other.Id, Customer = "Other", Offer = other.Asking, Ceiling = other.Asking, Expires = 500 });
        bool haggling = DealerRules.Reprice(y, car, 28000) == null && car.Asking == 28000 && y.Deals.Count == 2 && DealerRules.Price(y, y.Deal(1), car) == 19000;
        DealerRules.Reprice(y, car, 18800);
        y.Fixed = true;
        bool stays = DealerRules.Withdraw(y) == 0 && DealerRules.Reprice(y, car, 19000) == null && y.Deals.Count == 2;
        Check(haggling && stays, "older business: a price changed while haggling, or at fixed prices to no more than the buyer offered, leaves the buyer waiting");
        DealerOffer gone = DealerRules.Reprice(y, car, 28000);
        Check(gone != null && gone.Id == 1 && car.Asking == 28000 && y.Deal(1) == null && y.Deal(2) != null,
            "older business: at fixed prices a price raised over what a waiting buyer offered lets that buyer go, so none is sold a car at 140% of its worth; the other cars' buyers stay");

        // A buyer out on the test drive they asked for, at a showroom already on fixed prices.
        var s = new DealerState { Seed = 4 };
        var drives = BizYard("Ob~2", 1, 1000);
        drives.Fixed = true;
        StockCar driven = drives.Cars[0];
        var driver = new DealerOffer { Id = 3, Car = driven.Id, Customer = "Driver", WantsDrive = true, Expires = 500 };
        DealerRules.AtAsking(driver, driven);
        drives.Deals.Add(driver);
        DealerRules.TestDrive(driver, driven, 199, s.Seed);
        DealerOffer left = DealerRules.Reprice(drives, driven, 28000);
        DealerRules.Hour(s, drives, new YardHour(), 200, 8, new List<int> { 20000 }, 5000, BizModels, DealerColours, 1000);
        Check(left == driver && drives.Deals.Count == 0 && driven.OutUntil == -1,
            "older business: a price raised while a buyer is out on the test drive lets them go too, and the car comes back at its hour");

        // However else a price came to stand over an offer (a save of an older build among them), the hour lets the buyer go before the staff close.
        var late = BizYard("Ob~3", 3, 1000);
        late.Fixed = true;
        late.Rep = 300;
        int[] offers = { 19000, 21000, 22000 };
        for (int c = 0; c < offers.Length; c++)
        {
            late.Deals.Add(new DealerOffer { Id = 10 + c, Car = late.Cars[c].Id, Customer = "Late", Offer = offers[c], Ceiling = offers[c], Expires = 500 });
        }
        DealerRules.Hour(s, late, new YardHour(), 200, 8, new List<int> { 20000, 20000, 20000 }, 5000, BizModels, DealerColours, 1000);
        var open = BizYard("Ob~4", 1, 1000);
        open.Deals.Add(new DealerOffer { Id = 20, Car = open.Cars[0].Id, Customer = "Haggler", Offer = 19000, Ceiling = 19500, Expires = 500 });
        DealerRules.Hour(s, open, new YardHour(), 200, 8, new List<int> { 20000 }, 5000, BizModels, DealerColours, 1000);
        Check(late.Deal(10) == null && late.Deal(11) != null && late.Deal(12) != null && late.Rep == 300 && open.Deal(20) != null,
            "older business: an offer left below a fixed price in any other way goes with the hour, before the staff could close it, at no loss of reputation; a haggler's offer stands");

        string actions = EconomySource(@"Dealer\DealerDirector.Actions.cs"), reprice = MemberText(actions, "private void Reprice(");
        Check(MemberText(actions, "public void Ask(").Contains("Reprice(yard, c, asking);")
              && MemberText(actions, "public bool Prepare(").Contains("Reprice(yard, c, DealerRules.Asking(Worth(c, Prices.Level)));")
              && reprice.Contains("DealerRules.Reprice(y, c, asking)") && reprice.Contains("\"reallife_dealer_note_walked\"") && Occurs(actions, ".Asking = ") == 1,
            "older business: the price set on the Stock tab and the price that follows a car prepared both go by that rule, and a notice says who went (only a car's arrival sets its price itself)");
    }

    // ------------------------------------------------------------------------------------------------- 2: the last bid at the trade auction

    private const int OlderBizSales = 100;

    private static void OlderBizAuction()
    {
        int lots = OlderBizSales * DealerCatalogue.AuctionLots;
        OlderBizBids(0, out int bids, out int answered, out int won, out int gains);
        Check(bids == lots && answered + won == bids && answered > 0, "older business: a bid made in a lot's last hour is answered before the hammer (" + answered + " of " + bids + ")");
        Check(gains == 0, "older business: no lot is won for less, with the fee, than the trade pays for the car at once (" + gains + " of " + won + " won)");
        OlderBizBids(800, out bids, out answered, out won, out gains);
        Check(bids == lots && gains == 0 && answered * 5 > bids && won * 5 > bids,
            "older business: a last bid that leaves no such gain is outbid in some sales and wins in others (" + answered + " and " + won + " of " + bids + ")");
        OlderBizBids(1100, out bids, out answered, out won, out gains);
        Check(bids == lots && won == bids, "older business: a last bid over what the room goes to always wins (" + won + " of " + bids + ")");

        // A lot the player leads, as a save may hold it already: nothing is added to it, its hour stays, and it is answered once, at that hour or at the first hour looked at after a time away.
        var s = new DealerState { Seed = 9 };
        DealerRules.OpenSale(s, 30 * 24 + 9, BizModels, DealerColours, 1000);
        DealerListing lot = s.Market[0];
        int ends = lot.Ends;
        bool led = DealerRules.Bid(lot, DealerRules.WorthOf(lot, BizModels, 1000), ends - 1);
        DealerState back = DealerStore.Read(DealerStore.Write(s), out int _);
        DealerListing kept = back.Listing(lot.Id);
        int atEnd = DealerRules.RoomHour(s, ends, BizModels, 1000), hammer = lot.Asking, again = DealerRules.RoomHour(s, ends + 1, BizModels, 1000);
        int late = DealerRules.RoomHour(back, ends + 40, BizModels, 1000);
        Check(led && atEnd == 1 && again == 0 && lot.Leader > 0 && lot.Asking == hammer && lot.Ends == ends && late == 1 && kept != null && kept.Leader > 0 && kept.Ends == ends,
            "older business: the room answers the player's last bid once, at the hour the lot was to end, in a sale that was already running in a save too");

        string auction = MemberText(EconomySource(@"Dealer\DealerDirector.Actions.cs"), "private void Auction(");
        Check(InOrder(auction, "DealerRules.RoomHour(_state, now, _models, level)", "DealerRules.KnockedDown(_state, now, _down);", "l.Gone = true;", "if (l.Leader != 0)"),
            "older business: the showroom's hour asks the room before the lots of the hour are knocked down, and settles each of them in the same step");
    }

    // Sales played as DealerDirector.Auction plays them (the room's pass, then the lots of the hour settled), the player bidding on every lot in its last hour once the room has had that hour's pass:
    // the least the lot allows, or this share of its worth where that is more. A gain is a lot won for less, with the fee, than the trade pays for the car.
    private static void OlderBizBids(int share, out int bids, out int answered, out int won, out int gains)
    {
        bids = answered = won = gains = 0;
        var down = new List<DealerListing>();
        for (int seed = 1; seed <= OlderBizSales; seed++)
        {
            var s = new DealerState { Seed = seed };
            int open = 30 * 24 + 9;
            DealerRules.OpenSale(s, open, BizModels, DealerColours, 1000);
            for (int now = open + 1; now <= open + 6; now++)
            {
                DealerRules.RoomHour(s, now, BizModels, 1000);
                DealerRules.KnockedDown(s, now, down);
                for (int i = 0; i < down.Count; i++)
                {
                    DealerListing l = down[i];
                    l.Gone = true;
                    int cost = l.Asking + DealerRules.BuyersFee(l.Asking, DealerCatalogue.BuyersFeeLeast);
                    answered += l.Leader != 0 ? 1 : 0;
                    won += l.Leader == 0 ? 1 : 0;
                    gains += l.Leader == 0 && cost < DealerRules.TradePrice(DealerRules.WorthOf(l, BizModels, 1000)) ? 1 : 0;
                }
                for (int i = 0; i < s.Market.Count; i++)
                {
                    DealerListing l = s.Market[i];
                    int worth = DealerRules.WorthOf(l, BizModels, 1000), least = DealerRules.NextBid(l, worth), amount = DealerCatalogue.Named(DealerCatalogue.Share(worth, share));
                    bids += now == l.Ends - 1 && DealerRules.BidAt(l, worth, now, Math.Max(least, amount)) ? 1 : 0;
                }
            }
        }
    }

    // ------------------------------------------------------------------------------------------------- 3: suppliers' contracts with a business shut down

    private static void OlderBizSuppliers()
    {
        Check(SupplierRules.Vacant("ba:businesstype_empty") && !SupplierRules.Vacant("ba:businesstype_warehouse") && !SupplierRules.Vacant("ba:businesstype_bookstore")
              && !SupplierRules.Vacant(null) && !SupplierRules.Vacant(string.Empty),
            "older business: only the type the game gives an empty place says there is no business in it; a working warehouse, a shop and a place without any type are judged as before");
        string own = MemberText(ModSource(@"Suppliers\SupplierGame.cs"), "private static bool Own("), look = MemberText(ModSource(@"Suppliers\SupplierDirector.cs"), "private void Look(");
        Check(InOrder(own, "reg.RentedByPlayer", "&& !SupplierRules.Vacant(reg.businessTypeName)", "&& (IsWarehouse(reg) ||"),
            "older business: a supplier's place must have a business in it, a warehouse as well as a shop, so one shut down in BizMan loses its contracts at the next day's pass");

        // The moving company leaves an empty building behind. A contract that went along runs on at the new place; a move onto another business of the player's leaves it behind, and it ends once.
        const string there = "Elm%20Street~4";
        var w = new SupplyWorld();
        var s = CalmState();
        var along = SupplierEngine.Sign(s, w, 1, SupplyShop, "Shop", 8, 2, out _);
        s.Moved(SupplyShop, there, false);
        w.Shut.Add(SupplyShop);
        w.DayNow++;
        SupplierEngine.Day(s, w);
        var w2 = new SupplyWorld();
        var s2 = CalmState();
        var behind = SupplierEngine.Sign(s2, w2, 1, SupplyShop, "Shop", 8, 2, out _);
        s2.Moved(SupplyShop, there, true);
        w2.Shut.Add(SupplyShop);
        w2.DayNow++;
        SupplierEngine.Day(s2, w2);
        long settled = w2.CashCents;
        RunTo(s2, w2, w2.DayNow + 21);
        Check(along.Running && along.Place == there && !behind.Running && behind.Place == SupplyShop && w2.CashCents == settled,
            "older business: a contract that moved with its business runs on, and one left at the building it moved out of ends with the day's pass and is charged no more");
        Check(InOrder(look, "BusinessMoves.Settle();", "CatchUp(day);", "DayPass(day);", "BusinessMoves.Settle();", "SupplierEngine.Hour(_state, _world);"),
            "older business: a move is followed before the day's pass, as before the hour's deliveries, or the contracts would end at the building the business has just left");
    }
}

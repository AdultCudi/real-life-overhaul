using System;
using System.Collections.Generic;
using RealLifeOverhaul.Economy.Dealership;

// Money and goods lost or had for nothing in the older businesses, each reproduced here:
//   1. a Car Showroom with fixed prices: a buyer waiting, or out on a test drive, was held to any asking price set after their offer.
internal static partial class Program
{
    private static void OlderBusiness()
    {
        OlderBizPrice();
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
}

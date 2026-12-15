using System.Collections.Generic;
using UI.Notification;

namespace RealLifeOverhaul.Economy.Dealership
{
    public sealed partial class DealerDirector
    {
        /// <summary>
        /// "Order work for a new showroom car": the first new car on today's market gets a full random build kept as the custom shop's order, and is bought with it at the first showroom
        /// with room, as the Buy button would. The check says whether the money left was the car and the work together, whether the car (or the delivery) carries the work, and whether
        /// the build is written to the car's own. This buys a car, as the other tests of the dealership do.
        /// </summary>
        public void TestWorkOrder()
        {
            const string test = "Dealership work order";
            if (!TestReady(test))
            {
                return;
            }
            TestGuard(test, () =>
            {
                if (!DealerGame.WorkOn)
                {
                    TestRefusals.Tell(Logger, test, TestRefusal.FeatureOff, 0, "the option \"Order custom shop work with a car\" or the Garage is off");
                    return;
                }
                DealerListing pick = null;
                for (int i = 0; i < _state.Market.Count && pick == null; i++)
                {
                    DealerListing l = _state.Market[i];
                    pick = !l.Gone && l.Kind == ListingKind.Wholesale && DealerGame.WorkOffered(l.Type) ? l : null;
                }
                DealerYard y = pick != null ? Room(null, out DealerRefusal _) : null;
                if (pick == null || y == null)
                {
                    Notifications.ShowError(pick == null ? "reallife_carsup_test_none" : "reallife_dealer_no_room");
                    Logger?.Info("Dealership check (test, work with a new car): " + (pick == null ? "no new car the shop works on is listed today" : "no showroom has a free place") + ".");
                    return;
                }
                BeforeTest();
                int price = NewPrice(pick, y);
                int list = DealerGame.KeepRandomWork(pick, price);
                int cost = WorkFor(pick, y, out GarageBuild build, out int shown);
                if (list <= 0 || cost <= 0 || shown != list || build == null)
                {
                    Logger?.Info("Dealership check (test, work with a new car): the order could not be kept (shop price " + list + ", showroom price " + cost + "): FAIL.");
                    return;
                }
                int cash = DealerGame.Cash, ways = _state.Deliveries.Count, cars = y.Cars.Count;
                bool done = Buy(pick.Id, y.Place, price, true);
                bool right = done && cash - DealerGame.Cash == price + cost;
                string what;
                if (right && _state.Deliveries.Count == ways + 1)
                {
                    DealerDelivery q = _state.Deliveries[ways];
                    right = q.Work == list && q.Cost == price + cost && !string.IsNullOrEmpty(q.Build)
                            && DealerRules.PackBuild(q.Build).IndexOf(';') < 0   // as the save keeps the line
                            && GarageBuild.Read(DealerRules.UnpackBuild(DealerRules.PackBuild(q.Build))).Write() == q.Build;
                    what = "on its way with the work in its line (" + q.Work + ", " + q.Cost + ")";
                }
                else if (right && y.Cars.Count == cars + 1)
                {
                    StockCar car = y.Cars[y.Cars.Count - 1];
                    GarageBuild on = DealerGame.BuildOf(car.VehicleId);
                    right = car.Work == list && car.Cost == price + cost && on != null && on.Spent == list;
                    what = "on the lot with the work (" + car.Work + ", cost " + car.Cost + ", build " + (on != null ? "[" + on.Write() + "]" : "missing") + ")";
                }
                else
                {
                    right = false;
                    what = done ? "bought, but neither a car nor a delivery came of it" : "not bought";
                }
                Logger?.Info("Dealership check (test, work with a new car): " + pick.Type + " at " + price + " with work " + cost + " (shop price " + list + "), cash " + cash
                             + " to " + DealerGame.Cash + ", " + what + ": " + (right ? "PASS" : done ? "FAIL" : "not bought") + ".");
                Notifications.Show(right ? NotificationType.Success : NotificationType.Warning, right ? "reallife_dealwork_test_showroom_done" : "reallife_dealwork_test_showroom_fail",
                    new Dictionary<string, string>(2) { { "car", DealerGame.CarName(pick.Type) }, { "work", DealerText.Money(cost) } }, 9f);
            });
        }
    }
}

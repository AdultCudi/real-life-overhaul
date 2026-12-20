using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy.Dealership
{
    /// <summary>What a dealership's hour has to go on, as DealerGame reads it from the game.</summary>
    public struct YardHour
    {
        public bool Open;                   // open now by its opening hours, and not closed for anything
        public float ShopCustomers;         // the customers an hour the game's own count gives a shop of this building (its capacity)
        public int Promotion;               // the building's promotion as the game and the mod's features have written it (0 to 100)
        public float BaseMultiplier;        // the game's own base for the promotion (gameVariables.baseCustomerPromotionMultiplier)
        public int Satisfaction;            // the game's customer satisfaction of the building (0 to 100; 50 is even)
        public int Staff;                   // salespeople on shift there now
        public int Skill;                   // their average customer service skill (0 to 100)
        public int Buyers;                  // thousandths of the anchor day's car buyers among the city's people (the living population: replacing a car or buying a first); 0 is read as 1000
    }

    /// <summary>What an hour of a dealership came to.</summary>
    public struct DealerHour
    {
        public int Visitors, Served, Lost, Offers;
    }

    public static partial class DealerRules
    {
        /// <summary>
        /// Thousandths of a visitor in an hour: the game's count for a shop of the building (capacity x (base + 0.75 x promotion
        /// / 100), as CustomerEntriesCalculator), the dealership's share, by hour, cars to show and satisfaction.
        /// </summary>
        public static long VisitorThousandths(in YardHour h, int hour, int cars)
        {
            if (!h.Open || h.ShopCustomers <= 0f || cars <= 0)
            {
                return 0;
            }
            double shop = h.ShopCustomers * (h.BaseMultiplier + 0.75 * DealerCatalogue.Clamp(h.Promotion, 0, 100) / 100.0);
            int pull = Math.Min(1000, DealerCatalogue.StockPullLeast + (cars - 1) * DealerCatalogue.StockPullCar);
            int satisfaction = 1000 + (DealerCatalogue.Clamp(h.Satisfaction, 0, 100) - 50) * DealerCatalogue.SatisfactionWeight / 50;
            double v = shop * DealerCatalogue.VisitorShare * DealerCatalogue.HourWeight[DealerCatalogue.Clamp(hour, 0, 23)] / 1000.0 * pull / 1000.0 * satisfaction / 1000.0;
            return (long)Math.Round(v, MidpointRounding.AwayFromZero);
        }

        /// <summary>Whole visitors this hour, with the thousandths left over carried to the next.</summary>
        public static int Visitors(in YardHour h, int hour, int cars, ref int carry)
        {
            long t = VisitorThousandths(h, hour, cars) + Math.Max(0, carry);
            int whole = (int)Math.Min(1000, t / 1000);
            carry = (int)(t - whole * 1000L);
            if (!h.Open)
            {
                carry = 0;
            }
            return whole;
        }

        /// <summary>How many visitors are looked after: <see cref="DealerCatalogue.ServePerStaff"/> an hour for each salesperson on shift.</summary>
        public static int Served(int visitors, int staff)
        {
            return Math.Max(0, Math.Min(visitors, staff * DealerCatalogue.ServePerStaff));
        }

        /// <summary>How a car's asking price against its worth draws buyers (thousandths).</summary>
        public static int PriceDraw(int asking, int worth)
        {
            if (worth <= 0)
            {
                return 0;
            }
            return Line(DealerCatalogue.PriceAt, DealerCatalogue.PriceDraw, (int)Math.Min(5000L, asking * 1000L / worth));
        }

        /// <summary>How a car's days on the lot draw buyers (thousandths): a new arrival is looked at, a car that has stood long less.</summary>
        public static int AgeDraw(int days)
        {
            return Line(DealerCatalogue.AgeAt, DealerCatalogue.AgeDraw, Math.Max(0, days));
        }

        /// <summary>The chance a visitor who is looked after makes an offer on a car (thousandths).</summary>
        public static int OfferChance(int asking, int worth, int days, int skill)
        {
            return OfferChance(asking, worth, days, skill, 1000, 1000);
        }

        /// <summary>The same for a car of this condition, with the <paramref name="lift"/> of an event, the featured kind and the reputation.</summary>
        public static int OfferChance(int asking, int worth, int days, int skill, int condition, int lift)
        {
            int skillFactor = DealerCatalogue.SkillLeast + (DealerCatalogue.SkillMost - DealerCatalogue.SkillLeast) * DealerCatalogue.Clamp(skill, 0, 100) / 100;
            long c = (long)DealerCatalogue.OfferChance * PriceDraw(asking, worth) / 1000 * AgeDraw(days) / 1000 * skillFactor / 1000;
            c = c * ConditionDraw(condition) / 1000 * Math.Max(0, lift) / 1000;
            return (int)Math.Min(900, c);
        }

        /// <summary>
        /// The offer chance at a showroom with fixed prices: only <see cref="DealerCatalogue.FixedOffers"/> of the buyers who would
        /// make an offer still do, as the rest came to bargain. The price's own draw (<see cref="PriceDraw"/>) still counts in full.
        /// </summary>
        public static int FixedChance(int chance, bool fixedPrices)
        {
            return fixedPrices ? (int)((long)Math.Max(0, chance) * DealerCatalogue.FixedOffers / 1000) : chance;
        }

        /// <summary>
        /// A buyer at a showroom with fixed prices: they offer the asking price and go no higher. A bargain hunter does not make
        /// such an offer (<see cref="FixedChance"/>), so one drawn buys as an ordinary buyer.
        /// </summary>
        public static void AtAsking(DealerOffer d, StockCar car)
        {
            d.Offer = car.Asking;
            d.Ceiling = car.Asking;
            d.Profile = Math.Max(1, d.Profile);
        }

        /// <summary>The price a deal closes at: the car's asking price as it stands at a showroom with fixed prices, otherwise the buyer's offer.</summary>
        public static int Price(DealerYard y, DealerOffer d, StockCar car)
        {
            return y.Fixed ? car.Asking : d.Offer;
        }

        /// <summary>Whether the staff close a deal on their own: with fixed prices as soon as no test drive is owed, otherwise from their floor.</summary>
        public static bool StaffClose(DealerYard y, DealerOffer d, StockCar car)
        {
            return y.Fixed ? d.Stage == OfferStage.Open && (!d.WantsDrive || d.Drove) : StaffClose(d, car, y.StaffFloor);
        }

        /// <summary>
        /// Fixed prices switched on: the offers waiting below the asking price are withdrawn, as those buyers came to bargain (no
        /// reputation lost; the showroom changed its terms, not they). Returns how many went.
        /// </summary>
        public static int Withdraw(DealerYard y)
        {
            int gone = 0;
            for (int i = y.Deals.Count - 1; i >= 0; i--)
            {
                StockCar car = y.Car(y.Deals[i].Car);
                if (car != null && y.Deals[i].Offer < car.Asking)
                {
                    y.Deals.RemoveAt(i);
                    gone++;
                }
            }
            return gone;
        }

        /// <summary>
        /// A car on the lot gets another asking price, set by the player or after work on it. With fixed prices a deal closes at the
        /// price as it stands (<see cref="Price"/>), so a buyer who agreed to less, waiting or out on a test drive, goes rather than
        /// being held to the new price (no reputation lost, as in <see cref="Withdraw"/>). Returns the offer that went; null if none.
        /// </summary>
        public static DealerOffer Reprice(DealerYard y, StockCar car, int asking)
        {
            car.Asking = asking;
            DealerOffer gone = null;
            for (int i = y.Deals.Count - 1; y.Fixed && i >= 0; i--)
            {
                if (y.Deals[i].Car == car.Id && y.Deals[i].Offer < asking)
                {
                    gone = y.Deals[i];
                    y.Deals.RemoveAt(i);
                }
            }
            return gone;
        }

        /// <summary>The car a visitor looks at, weighted by its draw; none out, in the workshop or with an offer waiting. -1 if none.</summary>
        public static int LookAt(DealerYard y, int now, int day, IList<int> worths, int featured, ref DealerDice dice)
        {
            long total = 0;
            for (int c = 0; c < y.Cars.Count; c++)
            {
                total += Draw(y, c, now, day, worths, featured);
            }
            if (total <= 0)
            {
                return -1;
            }
            long at = (long)(dice.Next() % (ulong)total);
            for (int c = 0; c < y.Cars.Count; c++)
            {
                at -= Draw(y, c, now, day, worths, featured);
                if (at < 0)
                {
                    return c;
                }
            }
            return -1;
        }

        private static long Draw(DealerYard y, int c, int now, int day, IList<int> worths, int featured)
        {
            StockCar car = y.Cars[c];
            if (car.OutUntil > now || car.ShopUntil > now || HasDeal(y, car.Id))
            {
                return 0;
            }
            long draw = 1L + (long)PriceDraw(car.Asking, worths[c]) * AgeDraw(day - car.Bought) / 1000 * ConditionDraw(car.Condition) / 1000;
            return IsFeatured(featured, c) ? draw * DealerCatalogue.FeaturedDraw / 1000 : draw;
        }

        private static bool IsFeatured(int featured, int c)
        {
            return c < 31 && (featured & (1 << c)) != 0;
        }

        public static bool HasDeal(DealerYard y, int car)
        {
            for (int d = 0; d < y.Deals.Count; d++)
            {
                if (y.Deals[d].Car == car)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>A buyer's offer: who, their first offer and ceiling, and whether they want a test drive, finance, a warranty or a part exchange.</summary>
        public static DealerOffer Offer(int id, StockCar car, int now, int skill, bool warranty, int financeLeastAtPrices, IList<MarketModel> models,
            IList<string> colours, int level, ref DealerDice dice)
        {
            return Offer(id, car, now, skill, warranty, financeLeastAtPrices, models, colours, level, OfferMood.Plain, ref dice);
        }

        /// <summary>The same, with what the showroom's event and reputation make of the buyer (<see cref="Mood"/>), extras included.</summary>
        public static DealerOffer Offer(int id, StockCar car, int now, int skill, bool warranty, int financeLeastAtPrices, IList<MarketModel> models, IList<string> colours, int level,
            in OfferMood mood, ref DealerDice dice)
        {
            int profile = dice.Pick(DealerCatalogue.ProfileShare);
            int offerShare = dice.Range(DealerCatalogue.OfferLeast[profile], DealerCatalogue.OfferMost[profile]) + DealerCatalogue.SkillOffer * DealerCatalogue.Clamp(skill, 0, 100) / 100 + mood.First;
            int reach = dice.Range(DealerCatalogue.ReachLeast[profile], DealerCatalogue.ReachMost[profile]);
            var d = new DealerOffer
            {
                Id = id, Car = car.Id, Customer = CustomerName(ref dice), Profile = profile, Made = now, Expires = now + DealerCatalogue.DealHours,
                Offer = DealerCatalogue.Named(DealerCatalogue.Share(car.Asking, Math.Min(1000, offerShare))),
                Ceiling = DealerCatalogue.Named(DealerCatalogue.Share(car.Asking, Math.Min(DealerCatalogue.CeilingMost, offerShare + reach))),
                WantsDrive = dice.Chance(DealerCatalogue.TestDriveChance + mood.Drive), Lift = Math.Max(0, mood.Accept)
            };
            d.Ceiling = Math.Max(d.Offer, d.Ceiling);
            if (car.Asking >= financeLeastAtPrices && dice.Chance(DealerCatalogue.FinanceWant))
            {
                d.WantsFinance = true;
                d.Score = dice.Range(DealerCatalogue.ScoreLeast, DealerCatalogue.ScoreMost);
                d.Deposit = DealerCatalogue.DepositLeast + dice.Range(0, (DealerCatalogue.DepositMost - DealerCatalogue.DepositLeast) / DealerCatalogue.DepositStep) * DealerCatalogue.DepositStep;
                d.Term = ProductCatalogue.CarTermLeast + dice.Range(0, (ProductCatalogue.CarTermMost - ProductCatalogue.CarTermLeast) / ProductCatalogue.CarTermStep) * ProductCatalogue.CarTermStep;
            }
            for (int t = DealerCatalogue.Tiers - 1; warranty && t >= 0 && d.Tier < 0; t--)
            {
                if (dice.Chance(DealerCatalogue.TierTakeUp[t] + (profile == 2 ? 50 : 0) + mood.TakeUp))
                {
                    d.Tier = t;
                }
            }
            if (models != null && models.Count > 0 && dice.Chance(DealerCatalogue.TradeInChance + mood.TradeIn))
            {
                MarketModel m = models[dice.Range(0, models.Count - 1)];
                DealerListing own = Used(0, m, colours, level, ref dice);
                int worth = Worth(m.Price, level, own.Km, own.Condition);
                int allowance = DealerCatalogue.Named(DealerCatalogue.Share(worth, dice.Range(DealerCatalogue.AllowanceLeast, DealerCatalogue.AllowanceMost) + mood.Allowance));
                if (worth > 0 && allowance <= DealerCatalogue.Share(d.Offer, DealerCatalogue.TradeInMost))
                {
                    d.TradeType = own.Type;
                    d.TradeColour = own.Colour;
                    d.TradeKm = own.Km;
                    d.TradeCondition = own.Condition;
                    d.TradeAllowance = allowance;
                }
            }
            d.Extras = DrawExtras(profile, mood, ref dice);
            return d;
        }

        /// <summary>True when the staff may close the deal on their own: the offer reaches their floor and no test drive is owed.</summary>
        public static bool StaffClose(DealerOffer d, StockCar car, int staffFloor)
        {
            return d.Stage == OfferStage.Open && (!d.WantsDrive || d.Drove) && d.Offer >= DealerCatalogue.Share(car.Asking, staffFloor);
        }

        /// <summary>The chance a counter is taken: certain at their offer, falling to AcceptAtCeiling at their ceiling, none above it.</summary>
        public static int AcceptChance(DealerOffer d, int counter)
        {
            if (counter <= d.Offer)
            {
                return 1000;
            }
            if (counter > d.Ceiling)
            {
                return 0;
            }
            int span = Math.Max(1, d.Ceiling - d.Offer);
            int chance = 1000 - (int)((1000L - DealerCatalogue.AcceptAtCeiling) * (counter - d.Offer) / span);
            return Math.Min(1000, chance + (d.Drove ? DealerCatalogue.TestDriveLift : 0) + Math.Max(0, d.Lift));
        }

        /// <summary>The prices the player may counter with: from the buyer's offer to the asking price, in up to eleven steps.</summary>
        public static int CounterSteps(DealerOffer d, int asking)
        {
            int gap = Math.Max(0, asking - d.Offer);
            return Math.Max(1, Math.Min(11, gap / DealerCatalogue.Round + 1));
        }

        public static int CounterAt(DealerOffer d, int asking, int step)
        {
            int steps = CounterSteps(d, asking);
            if (steps <= 1)
            {
                return asking;
            }
            int s = DealerCatalogue.Clamp(step, 0, steps - 1);
            return DealerCatalogue.Named(d.Offer + (int)((long)(asking - d.Offer) * s / (steps - 1)));
        }

        /// <summary>The player counters: true if taken; after CountersMost refusals the buyer goes. The same counter always gets the same answer.</summary>
        public static bool Counter(DealerOffer d, int counter, int seed, out bool gone)
        {
            var dice = new DealerDice(seed, d.Id, d.Counters, counter);
            d.Counters++;
            if (dice.Chance(AcceptChance(d, counter)))
            {
                d.Offer = counter;
                gone = false;
                return true;
            }
            gone = d.Counters >= DealerCatalogue.CountersMost;
            if (!gone)
            {
                // They come up a little towards the counter, never past their ceiling.
                d.Offer = DealerCatalogue.Named(Math.Min(d.Ceiling, d.Offer + (counter - d.Offer) / 3));
            }
            return false;
        }

        /// <summary>A test drive: the buyer takes the car out for an hour. Kilometres go on, and now and then a mark.</summary>
        public static void TestDrive(DealerOffer d, StockCar car, int now, int seed)
        {
            var dice = new DealerDice(seed, d.Id, 41);
            d.Stage = OfferStage.Driving;
            d.Drove = true;
            car.OutUntil = now + DealerCatalogue.TestDriveHours;
            car.Km += dice.Range(DealerCatalogue.TestDriveKmLeast, DealerCatalogue.TestDriveKmMost);
            if (dice.Chance(DealerCatalogue.TestDriveWearChance))
            {
                car.Condition = Math.Max(0, car.Condition - DealerCatalogue.TestDriveWear);
            }
            d.Expires = Math.Max(d.Expires, now + DealerCatalogue.TestDriveHours + DealerCatalogue.DealHours / 2);
        }

        /// <summary>
        /// An hour of a showroom: lapsed offers off, test drives back, visitors, those served and their offers, all in the day's book.
        /// <paramref name="worths"/> follow the lot's cars in order.
        /// </summary>
        public static DealerHour Hour(DealerState s, DealerYard y, in YardHour h, int now, int day, IList<int> worths, int financeLeastAtPrices,
            IList<MarketModel> models, IList<string> colours, int level)
        {
            var r = new DealerHour();
            OfferMood mood = Mood(y, day);
            if (y.Fixed)
            {
                Withdraw(y);   // an offer left below a price raised in any other way, or by an older save: the staff, who close after this, would take the price as it stands
            }
            for (int i = y.Deals.Count - 1; i >= 0; i--)
            {
                DealerOffer d = y.Deals[i];
                StockCar car = y.Car(d.Car);
                if (car == null || now >= d.Expires)
                {
                    if (car != null)
                    {
                        Repute(y, -DealerCatalogue.RepLapsed);   // a buyer left without an answer
                    }
                    y.Deals.RemoveAt(i);
                    continue;
                }
                if (d.Stage == OfferStage.Driving && car.OutUntil <= now)
                {
                    d.Stage = OfferStage.Open;
                }
            }
            for (int c = 0; c < y.Cars.Count; c++)
            {
                if (y.Cars[c].OutUntil >= 0 && y.Cars[c].OutUntil <= now)
                {
                    y.Cars[c].OutUntil = -1;
                }
            }
            int carry = y.VisitorCarry;
            YardHour lifted = h;
            lifted.Promotion = Lifted(h.Promotion, mood.Promotion);
            r.Visitors = Visitors(lifted, now % 24, y.Cars.Count, ref carry);
            y.VisitorCarry = carry;
            r.Served = Served(r.Visitors, h.Staff);
            r.Lost = r.Visitors - r.Served;
            int featured = FeaturedCars(y, models, mood.Featured);
            var dice = new DealerDice(s.Seed, now, Hash(y.Place), 53);
            for (int v = 0; v < r.Served && y.Deals.Count < DealerCatalogue.DealsMost; v++)
            {
                int c = LookAt(y, now, day, worths, featured, ref dice);
                if (c < 0)
                {
                    break;
                }
                StockCar car = y.Cars[c];
                int looks = ViewRules.Look(car);
                int lift = IsFeatured(featured, c) ? (int)((long)mood.Convert * DealerCatalogue.FeaturedOffer / 1000) : mood.Convert;
                lift = (int)Math.Min(int.MaxValue, (long)lift * (h.Buyers > 0 ? h.Buyers : 1000) / 1000);   // beyond the visitors, the city's buyers by income and the age of their cars
                int rival;
                int work = WorkWorth(car.Work, car.Km, car.Condition);   // custom work fitted with the car is in its worth and its asking price...
                // ...a buyer compares the plain car with the other dealers' price for the model
                int compare = RivalRules.Compare(PlainAsking(car.Asking, worths[c] - work, work), RivalRules.Cheapest(s, car.Type, out rival));
                int chance = (int)((long)FixedChance(OfferChance(car.Asking, worths[c], day - car.Bought, h.Skill, car.Condition, lift), y.Fixed) * compare / 1000);
                if (!dice.Chance(chance))
                {
                    continue;
                }
                DealerOffer offer = Offer(s.Next(), car, now, h.Skill, y.Warranty, financeLeastAtPrices, models, colours, level, mood, ref dice);
                offer.Looks = Math.Max(1, Math.Min(looks, ViewRules.LooksBeforeOffer(car, s.Seed, day, offer.Id)));
                if (y.Fixed)
                {
                    AtAsking(offer, car);
                }
                y.Deals.Add(offer);
                r.Offers++;
            }
            if (y.Today.Day < day)
            {
                CloseDay(s, y, day);   // a day left open over a time off goes into the reports, not away
            }
            y.Today.Visitors += r.Visitors;
            y.Today.Served += r.Served;
            y.Today.Lost += r.Lost;
            y.Today.Offers += r.Offers;
            return r;
        }

        /// <summary>Whether it is time to tell of offers waiting again; <paramref name="told"/> is int.MinValue while never told.</summary>
        public static bool TellDue(int now, int told)
        {
            return (long)now - told >= DealerCatalogue.TellEvery;   // as a long: an int would run over from int.MinValue
        }

        /// <summary>A text's number that is the same in every run (a string's own hash is not).</summary>
        public static int Hash(string text)
        {
            unchecked
            {
                int h = 17;
                for (int i = 0; text != null && i < text.Length; i++)
                {
                    h = h * 31 + text[i];
                }
                return h & 0x7FFFFFFF;
            }
        }

        /// <summary>A showroom's day closed: read off as it stands (<see cref="Snapshot"/>) and kept first among its days.</summary>
        public static void CloseDay(DealerState s, DealerYard y, int day)
        {
            if (y.Today.Day < 0 || y.Today.Day >= day)
            {
                if (y.Today.Day != day)
                {
                    y.Today.Clear(day);
                }
                return;
            }
            Snapshot(s, y, y.Today.Day, y.Today);
            for (int i = y.Past.Length - 1; i > 0; i--)
            {
                y.Past[i].CopyFrom(y.Past[i - 1]);
            }
            y.Past[0].CopyFrom(y.Today);
            y.Today.Clear(day);
            ViewRules.NewDay(y);
        }
    }
}

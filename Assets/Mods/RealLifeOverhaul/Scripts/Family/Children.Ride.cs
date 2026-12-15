using System.Collections.Generic;
using System.Globalization;
using BigAmbitions.DayNightCycle;
using Entities;
using Helpers;
using RealLifeOverhaul.GameUi;
using UnityEngine;
using Random = UnityEngine.Random;

namespace RealLifeOverhaul.Family
{
    /// <summary>
    /// How each child of school age gets to school (SchoolRideRules): the player's own run, the private driver the player pays for, or
    /// the city bus. A school morning's pass, the dialog that chooses, the bus fare for the weekly bill, the lines told. COST: none per
    /// frame; the morning's pass runs once a game day (the hour pass), the rest when a dialog, a page or the weekly bill is built.
    /// </summary>
    internal static partial class Children
    {
        private static readonly string[] FellDriver =
        {
            "reallife_family_ride_fell_driver_1", "reallife_family_ride_fell_driver_2", "reallife_family_ride_fell_driver_3", "reallife_family_ride_fell_driver_4"
        };
        private static readonly string[] FellBus =
        {
            "reallife_family_ride_fell_bus_1", "reallife_family_ride_fell_bus_2", "reallife_family_ride_fell_bus_3", "reallife_family_ride_fell_bus_4"
        };
        private static readonly string[] WeekDriver =
        {
            "reallife_family_ride_week_driver_1", "reallife_family_ride_week_driver_2", "reallife_family_ride_week_driver_3", "reallife_family_ride_week_driver_4"
        };
        private static readonly string[] WeekBus =
        {
            "reallife_family_ride_week_bus_1", "reallife_family_ride_week_bus_2", "reallife_family_ride_week_bus_3", "reallife_family_ride_week_bus_4"
        };
        private const string WeekDriverPart = "reallife_family_ride_week_driver_part", WeekBusPart = "reallife_family_ride_week_bus_part";
        private static int _lastFellDriver = -1, _lastFellBus = -1, _lastWeekDriver = -1, _lastWeekBus = -1;
        private static bool _lapse;   // the test that makes the driver's contract read as not running, for one morning

        /// <summary>A child of school age the school run is about: at home, at school, and not yet grown.</summary>
        internal static bool Schooled(ChildRecord c)
        {
            return c != null && !c.Grown && !c.Away && c.School > 0;
        }

        /// <summary>What the child goes by, the player's choice as stored.</summary>
        internal static Ride RideOf(ChildRecord c)
        {
            return SchoolRideRules.Of(c.Ride);
        }

        /// <summary>What applies today: the choice, or the player's own run when the choice cannot run (no paid contract, no stop near the home, too young). Off with the option.</summary>
        internal static Ride EffectiveRide(ChildRecord c)
        {
            Ride choice = RideOf(c);
            if (!Settings.FamilySchoolRide || choice == Ride.You)
            {
                return Ride.You;
            }
            bool contract = choice == Ride.Driver && !_lapse && SchoolRideGame.DriverPaid();
            bool stop = choice == Ride.Bus && c.Age >= SchoolRideRules.BusFrom && SchoolRideGame.StopNearHome(out float _);
            return SchoolRideRules.Effective(choice, c.Age, contract, stop);
        }

        public static string RideName(Ride ride)
        {
            switch (ride)
            {
                case Ride.Driver: return "reallife_family_ride_driver";
                case Ride.Bus: return "reallife_family_ride_bus";
                default: return "reallife_family_ride_you";
            }
        }

        /// <summary>
        /// A weekday morning's school run, once a day from the hour pass. The player's own run is asked for as it always was (a roll,
        /// the first child under twelve who goes that way); a child on the driver or the bus gets no errand and is a little closer to
        /// the player for it; a choice that cannot run falls back to the player's own run, and is told once a week. With the option
        /// off it is exactly the old run for every child.
        /// </summary>
        internal static void RunMorning(FamilySave s, int day, int hour)
        {
            bool asked = Random.value < SchoolRideRules.YouChance;
            bool errand = false, told = false;
            for (int i = 0; i < s.Children.Count; i++)
            {
                ChildRecord c = s.Children[i];
                if (!Schooled(c))
                {
                    continue;
                }
                Ride today = EffectiveRide(c);
                if (today != Ride.You)
                {
                    c.Closeness = Mathf.Min(100f, c.Closeness + SchoolRideRules.Closeness(today));
                    c.RideKept++;
                    continue;
                }
                if (Settings.FamilySchoolRide && RideOf(c) != Ride.You && !told)
                {
                    told = TellFell(s, c, day);
                }
                if (asked && !errand && !SchoolRideRules.GoesAlone(c.Age))
                {
                    AtSchool(Errands.Add(Errands.SchoolRun, day, hour, 10, i), c);
                    errand = true;
                }
            }
        }

        // The choice could not run today: said once, never twice in a week.
        private static bool TellFell(FamilySave s, ChildRecord c, int day)
        {
            if (!SchoolRideRules.TellToday(day, s.LastRideTold))
            {
                return true;
            }
            bool driver = RideOf(c) == Ride.Driver;
            if (!driver && c.Age >= SchoolRideRules.BusFrom && SchoolRideGame.Pending)
            {
                return false;   // the bus network's stops are not laid out yet: that is no reason to say there is no stop
            }
            s.LastRideTold = day;
            string key = SchoolRideRules.GoesAlone(c.Age) ? (driver ? "reallife_family_ride_fell_old_driver" : "reallife_family_ride_fell_old_bus")   // no run is asked of the player at this age
                : driver ? FamilyText.Pick(FellDriver, ref _lastFellDriver)
                : !Settings.Buses ? "reallife_family_ride_fell_bus_off" : FamilyText.Pick(FellBus, ref _lastFellBus);
            FamilyText.Message(FamilyPhone.FamilyContact, key, Args.Us.Kid(c.Name));
            if (Meta.Dev.Verbose)
            {
                FamilyDirector.Logger?.Info("Family check (school ride): " + c.Name + " by " + (driver ? "driver" : "bus") + " fell back to the player, "
                    + (driver ? "no paid contract" : !Settings.Buses ? "city buses switched off" : c.Age < SchoolRideRules.BusFrom ? "too young" : "no stop near the home") + ": PASS.");
            }
            return true;
        }

        /// <summary>
        /// Once a week with the bill: a word about the week from the driver and one from the bus, each naming every child who went that way. It says "all week" only
        /// when each of them was taken every school morning of it (RideKept); else it says part of the week. The bus word's figure is what the bill took.
        /// </summary>
        private static void RideWeek(FamilySave s)
        {
            var driver = new List<string>(FamilyBalance.MaxChildren);
            var bus = new List<string>(FamilyBalance.MaxChildren);
            bool driverWhole = true, busWhole = true;
            int fares = 0;
            for (int i = 0; i < s.Children.Count; i++)
            {
                ChildRecord c = s.Children[i];
                if (!Schooled(c))
                {
                    continue;
                }
                Ride today = EffectiveRide(c);
                if (today == Ride.Driver)
                {
                    driver.Add(c.Name);
                    driverWhole &= SchoolRideRules.RanWholeWeek(c.RideKept);
                }
                if (today == Ride.Bus)
                {
                    bus.Add(c.Name);
                    busWhole &= SchoolRideRules.RanWholeWeek(c.RideKept);
                    fares += RideFare(c, ShareOf(c), true);
                }
            }
            if (driver.Count > 0)
            {
                FamilyText.Message(FamilyPhone.FamilyContact, driverWhole ? FamilyText.Pick(WeekDriver, ref _lastWeekDriver) : WeekDriverPart,
                    Args.Us.Kid(Outings.Listed(driver)));
            }
            if (bus.Count > 0)
            {
                FamilyText.Message(FamilyPhone.FamilyContact, busWhole ? FamilyText.Pick(WeekBus, ref _lastWeekBus) : WeekBusPart, Args.Us.Kid(Outings.Listed(bus)).Cost(fares));
            }
        }

        /// <summary>
        /// The bus fares for a child by the bus, at the parent's share: for the school figure of the weekly bill. With <paramref name="ran"/> (the bill itself and the weekly word) only the
        /// mornings the bus really took the child (RideKept), else a full week (the calendar's forecast).
        /// </summary>
        private static int RideFare(ChildRecord c, float share, bool ran = false)
        {
            if (c.School <= 0 || EffectiveRide(c) != Ride.Bus)
            {
                return 0;
            }
            return ran ? SchoolRideRules.KeptFare(FamilyBalance.BusFarePerDay, share, c.RideKept) : SchoolRideRules.WeekFare(FamilyBalance.BusFarePerDay, share);
        }

        /// <summary>The Family page's line about how a child gets to school; null for a child who is not at school or with the option off.</summary>
        internal static string RideLine(ChildRecord c)
        {
            if (!Settings.FamilySchoolRide || !Schooled(c) || c.Age >= FamilyBalance.GrownUp)
            {
                return null;
            }
            Ride choice = RideOf(c);
            Ride today = EffectiveRide(c);
            Args a = Args.Us.Kid(c.Name).With(FamilyText.T(RideName(choice))).Count(SchoolRideRules.RunYears);
            bool alone = SchoolRideRules.GoesAlone(c.Age);   // from twelve there is no school run for the player to take
            if (today == choice)
            {
                return FamilyText.T(alone && choice == Ride.You ? "reallife_family_page_ride_old" : "reallife_family_page_ride", a);
            }
            return FamilyText.T(alone ? "reallife_family_page_ride_fell_old" : "reallife_family_page_ride_fell", a);
        }

        /// <summary>One offer of the school run's choice: what it is, what it needs and costs; the player chooses it or sees the next.</summary>
        public static DialogEntry RideStep(int child, Ride ride)
        {
            FamilySave s = FamilyState.S;
            if (child < 0 || child >= s.Children.Count)
            {
                return FamilyTalk.Close("reallife_family_menu_nothing");
            }
            ChildRecord c = s.Children[child];
            bool contract = ride == Ride.Driver && SchoolRideGame.DriverPaid();
            bool stop = false;
            float metres = -1f;
            if (ride == Ride.Bus && c.Age >= SchoolRideRules.BusFrom)
            {
                stop = SchoolRideGame.StopNearHome(out metres);
                if (Meta.Dev.Verbose)
                {
                    FamilyDirector.Logger?.Info("Family check (school ride): bus stop " + (stop ? Mathf.RoundToInt(metres).ToString(CultureInfo.InvariantCulture) + " m from the home: PASS."
                        : "none within " + SchoolRideRules.NearMetres.ToString("0", CultureInfo.InvariantCulture) + " m of the home: not offered."));
                }
            }
            bool allowed = SchoolRideRules.Allowed(ride, c.Age, contract, stop);
            Args a = Args.Us.Kid(c.Name).Cost(FamilyBalance.BusFarePerDay).Count(ride == Ride.You ? SchoolRideRules.RunYears : SchoolRideRules.BusFrom);
            Ride after = SchoolRideRules.Next(ride);
            if (!allowed)
            {
                string why = ride == Ride.Driver ? "reallife_family_ride_offer_driver_no"
                    : SchoolRideRules.BusRefusalKey(c.Age, Settings.Buses, SchoolRideGame.Pending, SchoolRideGame.HomeInHamptons());
                return FamilyTalk.Either(FamilyText.Say(why, a), "reallife_family_plan_other", () => RideStep(child, after),
                    "reallife_family_menu_back", () => FamilyPhone.FamilyMenu(0));
            }
            string key = ride == Ride.Driver ? "reallife_family_ride_offer_driver"
                : ride == Ride.Bus ? (ShareOf(c) < 1f ? "reallife_family_ride_offer_bus_shared" : "reallife_family_ride_offer_bus")   // a shared child: the fare is not all the player's
                : SchoolRideRules.GoesAlone(c.Age) ? "reallife_family_ride_offer_you_old" : "reallife_family_ride_offer_you";
            DialogEntry offer = FamilyTalk.Either(FamilyText.Say(key, a), "reallife_family_plan_choose", () =>
            {
                c.Ride = (int)ride;
                c.RideKept = 0;   // the mornings so far were another way
                return FamilyTalk.Close("reallife_family_ride_set", Args.Us.Kid(c.Name).With(FamilyText.T(RideName(ride))));
            }, "reallife_family_plan_other", () => RideStep(child, after));
            return ride == Ride.Bus
                // the week's fares for one child, at the part of them the player pays (what the weekly bill takes)
                ? offer.Pays(DialogButton.Confirm, "reallife_ui_dialog_cost_week", "amount",
                    FamilyText.Money(SchoolRideRules.WeekFare(FamilyBalance.BusFarePerDay, ShareOf(c))))
                : offer;
        }

        // ---------------------------------------------------------------- the tests (FamilyDirector.RideTests)

        /// <summary>The oldest child the school run is about, or null.</summary>
        internal static ChildRecord OldestSchooled()
        {
            ChildRecord best = null;
            FamilySave s = FamilyState.S;
            for (int i = 0; i < s.Children.Count; i++)
            {
                if (Schooled(s.Children[i]) && (best == null || s.Children[i].Age > best.Age))
                {
                    best = s.Children[i];
                }
            }
            return best;
        }

        /// <summary>A morning's pass now, whatever the day and hour, with the driver's contract read as not running when <paramref name="lapse"/>.</summary>
        internal static void TestMorning(bool lapse)
        {
            FamilySave s = FamilyState.S;
            _lapse = lapse;
            try
            {
                if (lapse)
                {
                    s.LastRideTold = 0;
                }
                RunMorning(s, TimeHelper.CurrentDay, TimeHelper.CurrentHour);
            }
            finally
            {
                _lapse = false;
            }
        }
    }
}

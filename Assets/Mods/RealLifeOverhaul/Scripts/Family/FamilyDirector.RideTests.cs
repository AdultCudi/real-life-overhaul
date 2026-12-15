using UI.Notification;

namespace RealLifeOverhaul.Family
{
    /// <summary>FamilyDirector's part for the options page's school run test buttons: each works when pressed or says why not in a notice.</summary>
    public sealed partial class FamilyDirector
    {
        // The oldest child at school, or why there is none.
        private ChildRecord RideChild(string test)
        {
            if (!Settings.FamilySchoolRide)
            {
                Refuse(test, "reallife_family_ride_off");
                return null;
            }
            ChildRecord c = Children.OldestSchooled();
            if (c == null)
            {
                Refuse(test, "reallife_family_ride_no_child");
            }
            return c;
        }

        /// <summary>The oldest child at school is handed to the private driver, when the player has a paid contract.</summary>
        public void TestRideDriver()
        {
            if (!TestReady("School run driver", false, false))
            {
                return;
            }
            Guarded(() =>
            {
                ChildRecord c = RideChild("School run driver");
                if (c == null)
                {
                    return;
                }
                if (!SchoolRideGame.DriverPaid())
                {
                    Refuse("School run driver", "reallife_family_ride_no_driver");
                    return;
                }
                c.Ride = (int)Ride.Driver;
                FamilyText.Toast(NotificationType.Info, "reallife_family_ride_set", Args.Us.Kid(c.Name).With(FamilyText.T(Children.RideName(Ride.Driver))));
            });
        }

        /// <summary>A school morning's pass now, whatever the day and the hour: the errand, or the driver's and the bus's closeness.</summary>
        public void TestRideMorning()
        {
            if (!TestReady("School run morning", false, false))
            {
                return;
            }
            Guarded(() =>
            {
                if (RideChild("School run morning") == null)
                {
                    return;
                }
                Children.TestMorning(false);
                FamilyText.Toast(NotificationType.Info, "reallife_family_test_ride_morning_done", Args.Us);
            });
        }

        /// <summary>The driver's contract read as lapsed for one morning: the oldest child, on the driver, falls back to the player and it is said.</summary>
        public void TestRideLapse()
        {
            if (!TestReady("School run lapse", false, false))
            {
                return;
            }
            Guarded(() =>
            {
                ChildRecord c = RideChild("School run lapse");
                if (c == null)
                {
                    return;
                }
                c.Ride = (int)Ride.Driver;
                Children.TestMorning(true);
                FamilyText.Toast(NotificationType.Info, "reallife_family_test_ride_lapse_done", Args.Us.Kid(c.Name));
            });
        }
    }
}

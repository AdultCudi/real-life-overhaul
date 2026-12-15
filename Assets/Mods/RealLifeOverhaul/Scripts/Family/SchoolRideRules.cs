using System;

namespace RealLifeOverhaul.Family
{
    /// <summary>How a child gets to school.</summary>
    public enum Ride { You = 0, Driver = 1, Bus = 2 }

    /// <summary>
    /// How a child of the family gets to school on a weekday morning: the player takes them (as the school run always was), the
    /// private driver the player pays for takes them, or the city bus. What each one needs, what it falls back to when it cannot
    /// run that morning, what it costs and how much closer it keeps the child. Game-free (EconomyCheck, SchoolRideChecks.cs).
    /// COST: a little arithmetic, in the morning's hour pass and when a dialog or page is built.
    /// </summary>
    public static class SchoolRideRules
    {
        public const int BusFrom = 9;               // years: the age a child may go by bus alone
        public const int FareDays = 5;              // school days a week, what the bus is charged for
        public const float NearMetres = 350f;       // a bus stop this close to the home (as the crow flies) makes the bus a choice
        public const float DriverCloseness = 0.4f;  // a school day the driver took them
        public const float BusCloseness = 0.2f;     // a school day the bus took them
        public const float YouChance = 0.35f;       // of the weekday mornings the player is asked to take a child (the school run as it was)
        public const float YouCloseness = 3f;       // when the player does take them
        public const float YouRunsUntil = 12f;      // years: the player's own run is for the younger children
        public const int MorningFrom = 7;           // hours: the school run's morning
        public const int MorningTo = 9;
        public const int RunYears = (int)YouRunsUntil;   // as a whole number of years, for the texts
        public const int Choices = 3;
        public const float UnknownMetres = -2f;     // the bus network's answer while its stops are not laid out yet: not an answer, never kept

        /// <summary>Whether the distance the bus network gave is an answer to keep for the day: none (-1) and a metre figure are; the network not being laid out yet is not.</summary>
        public static bool Remember(float metres)
        {
            return metres > UnknownMetres + 0.5f;
        }

        /// <summary>Whether a child of this age goes to school alone: from <see cref="YouRunsUntil"/> the player is never asked to take them, so "with you" runs nothing.</summary>
        public static bool GoesAlone(float age)
        {
            return age >= YouRunsUntil;
        }

        /// <summary>Whether a choice ran every school morning of the week it is told for (the weekly word says "all week" only then).</summary>
        public static bool RanWholeWeek(int kept)
        {
            return kept >= FareDays;
        }

        /// <summary>The choice as stored, kept inside the three; an old save's missing figure, or an edited one, is the player's own run.</summary>
        public static Ride Of(int stored)
        {
            return stored >= 0 && stored < Choices ? (Ride)stored : Ride.You;
        }

        /// <summary>Whether a choice can run: the player always can; the driver needs a paid contract; the bus needs the age and a stop near the home.</summary>
        public static bool Allowed(Ride choice, float age, bool contractOk, bool stopNear)
        {
            switch (choice)
            {
                case Ride.Driver: return contractOk;
                case Ride.Bus: return age >= BusFrom && stopNear;
                default: return true;
            }
        }

        /// <summary>
        /// Why the bus is refused, as the text key of the offer: too young, the city buses switched off in the options, the bus network's stops not laid
        /// out yet, or no stop near the home. Each says what is really wrong, so that the player is never told to move house for the first three. A home in the
        /// Hamptons has its own word: the city's bus network joins the game's subway stations and the Hamptons have none, so no move within the district helps.
        /// </summary>
        public static string BusRefusalKey(float age, bool busesOn, bool stopsPending, bool homeInHamptons = false)
        {
            return age < BusFrom ? "reallife_family_ride_offer_bus_young"
                : !busesOn ? "reallife_family_ride_offer_bus_off"
                : stopsPending ? "reallife_family_ride_offer_bus_wait"
                : homeInHamptons ? "reallife_family_ride_offer_bus_hamptons" : "reallife_family_ride_offer_bus_far";
        }

        /// <summary>What applies this morning: the choice when it can run, else the player's own run. The stored choice is never changed by this.</summary>
        public static Ride Effective(Ride choice, float age, bool contractOk, bool stopNear)
        {
            return Allowed(choice, age, contractOk, stopNear) ? choice : Ride.You;
        }

        /// <summary>The choice after this one in the dialog's list, all three in turn so that the player sees what each needs.</summary>
        public static Ride Next(Ride current)
        {
            return (Ride)(((int)current + 1) % Choices);
        }

        /// <summary>A school day's closeness for the child: nothing for the player's own run (it is the errand's three), a little for the other two.</summary>
        public static float Closeness(Ride effective)
        {
            return effective == Ride.Driver ? DriverCloseness : effective == Ride.Bus ? BusCloseness : 0f;
        }

        /// <summary>A week of closeness by choice, at the player's own run's chance of being asked for: how the three compare.</summary>
        public static float WeekCloseness(Ride effective)
        {
            return effective == Ride.You ? YouChance * YouCloseness * FareDays : Closeness(effective) * FareDays;
        }

        /// <summary>A week of the bus fare for one child, in money: the day's fare for the school days, times the parent's share.</summary>
        public static int WeekFare(int farePerDay, float share)
        {
            return (int)Math.Round(Math.Max(0, farePerDay) * (double)FareDays * Math.Max(0f, share));
        }

        /// <summary>The bus fare for the school mornings the bus really took a child (<paramref name="kept"/>, at most a week's), at the parent's share: what the weekly bill takes.</summary>
        public static int KeptFare(int farePerDay, float share, int kept)
        {
            return (int)Math.Round(Math.Max(0, farePerDay) * (double)Math.Max(0, Math.Min(FareDays, kept)) * Math.Max(0f, share));
        }

        /// <summary>Whether this morning is the school run's: a weekday, in its hours.</summary>
        public static bool Morning(bool weekend, int hour)
        {
            return !weekend && hour >= MorningFrom && hour < MorningTo;
        }

        /// <summary>A line about a fallback is told again after this many days at the soonest.</summary>
        public const int TellEveryDays = 7;

        /// <summary>Whether a fallback is told today: never twice in a week.</summary>
        public static bool TellToday(int day, int lastTold)
        {
            return lastTold <= 0 || day - lastTold >= TellEveryDays;
        }
    }
}

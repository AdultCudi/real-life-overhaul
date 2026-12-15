using System;
using System.Collections.Generic;

namespace RealLifeOverhaul
{
    /// <summary>Hygiene, stress and clean clothes, for a room of quality 0 (hostel) to 3 (luxury).</summary>
    public interface ITravelHome
    {
        bool Freshen(int quality);

        bool Laundry(int quality);

        bool Rest(int hours, int quality);

        bool Holiday(int days);

        /// <summary>Days in a row of high stress; -1 if not tracked (travel then counts its own days without a break).</summary>
        int HighStressDays { get; }

        /// <summary>Whether the player has a bed of their own tonight; null if not known (travel then looks for a rented apartment).</summary>
        bool? HasBed { get; }
    }

    /// <summary>Somebody who can come along on a trip.</summary>
    public struct TravelCompanion
    {
        public string Id;      // the social feature's own id for them
        public string Name;    // already localised
        public int Adults;     // a family's grown people besides the player (the partner); 0 for one companion
        public int Kids;       // a family's children who come; 0 for one companion
        public string KidNames; // their names, joined by commas
        public bool IsFamily => Adults + Kids > 0;
    }

    /// <summary>The player's family: the partner and the children at home, who may come on a holiday.</summary>
    public interface ITravelFamily
    {
        /// <summary>Whether family life has people to take: the partner's name (null with none) and the children's names added to the list (cleared first). False for nobody.</summary>
        bool Members(out string partner, List<string> children);

        /// <summary>The family came back from a holiday of this many days: time well spent, by family life's own rules for it. Those who are no longer family are left out.</summary>
        void TripTogether(bool partner, List<string> children, int days);

        /// <summary>
        /// How many dated promises of the family (a wedding, a dinner, an appointment) fall in a trip that leaves on this day and lasts so many days:
        /// the agent says so before the ticket is paid.
        /// </summary>
        int PlansBetween(int fromDay, int days);

        /// <summary>How many parties the player has booked (and not held) in those days, and the money paid for them, which a party missed loses.</summary>
        int PartiesBetween(int fromDay, int days, out int paid);

        /// <summary>How many calls a client waits for after a hack at the firm's desk have their last day in those days: unanswered, the client's claim chance stays whole.</summary>
        int CallsBetween(int fromDay, int days);
    }

    /// <summary>Friends and partner.</summary>
    public interface ITravelSocial
    {
        /// <summary>Fills the list with who would come on a trip now, the partner first; empty for nobody.</summary>
        void Companions(List<TravelCompanion> into);

        void TripTogether(string companionId, int days);

        /// <summary>Souvenirs brought home to give away. Returns how many were taken as gifts; the rest are kept.</summary>
        int Souvenirs(int count);

        bool TableBooked(string hotelName);

        /// <summary>Locale keys of what was missed while away (dates, calls), or null.</summary>
        List<string> MissedWhileAway(int fromDay, int toDay);
    }

    /// <summary>Bail, probation, court dates.</summary>
    public interface ITravelJustice
    {
        /// <summary>Whether the player may leave town for this many days; if not, the locale key of the agent's reason.</summary>
        bool MayLeaveTown(int days, out string reasonKey);

        /// <summary>Settles anything due while the player was away. Returns locale keys to show, or null.</summary>
        List<string> MissedWhileAway(int fromDay, int toDay);
    }

    /// <summary>Getting about: coaches and cars on call.</summary>
    public interface ITravelTransport
    {
        /// <summary>A coach seat to the Hamptons and back, if the transport feature runs one; its price joins the package.</summary>
        bool CoachToHamptons(out int price);

        bool RideCoachToHamptons();

        bool CallCar(UnityEngine.Vector3 door);
    }

    /// <summary>Things to do on a real holiday.</summary>
    public interface ITravelLeisure
    {
        bool PlayGolf();

        bool DinnerOut(UnityEngine.Vector3 near);

        /// <summary>Hotel demand today: 1 on an ordinary day, 1.5 with a festival in town. Above 1 rooms are scarcer and dearer.</summary>
        float DemandToday { get; }
    }

    /// <summary>
    /// Travel's doors to other features, set by Wiring; null means the default. A door's bool method returns true when its
    /// feature handled the matter, and false lets travel apply its own effect.
    /// </summary>
    public static class TravelBridges
    {
        private static readonly DefaultBridge Fallback = new DefaultBridge();
        private static ITravelHome _home;
        private static ITravelSocial _social;
        private static ITravelJustice _justice;
        private static ITravelTransport _transport;
        private static ITravelLeisure _leisure;
        private static ITravelFamily _family;

        public static ITravelHome Home { get => _home ?? Fallback; set => _home = value; }
        public static ITravelSocial Social { get => _social ?? Fallback; set => _social = value; }
        public static ITravelJustice Justice { get => _justice ?? Fallback; set => _justice = value; }
        public static ITravelTransport Transport { get => _transport ?? Fallback; set => _transport = value; }
        public static ITravelLeisure Leisure { get => _leisure ?? Fallback; set => _leisure = value; }
        public static ITravelFamily Family { get => _family ?? Fallback; set => _family = value; }

        /// <summary>True while the social feature holds its door: travel then leaves gifts and companions to it.</summary>
        public static bool HasSocial => _social != null;

        public static bool HasTransport => _transport != null;

        public static bool HasLeisure => _leisure != null;

        /// <summary>True once City Utilities has chosen or is off; hotels choose after it, so every machine agrees.</summary>
        public static Func<bool> UtilitiesPicked;

        /// <summary>Called as the city unloads: whoever held a door is gone with it.</summary>
        public static void Reset()
        {
            _home = null;
            _social = null;
            _justice = null;
            _transport = null;
            _leisure = null;
            _family = null;
            UtilitiesPicked = null;
        }

        // Nothing handled, so the caller applies its own effect; the one companion is the mod's Friend contact.
        private sealed class DefaultBridge : ITravelHome, ITravelSocial, ITravelJustice, ITravelTransport, ITravelLeisure, ITravelFamily
        {
            public bool Freshen(int quality) => false;
            public bool Laundry(int quality) => false;
            public bool Rest(int hours, int quality) => false;
            public bool Holiday(int days) => false;
            public int HighStressDays => -1;
            public bool? HasBed => null;

            public void Companions(List<TravelCompanion> into)
            {
                if (PhoneContacts.Friend != null)
                {
                    into.Add(new TravelCompanion { Id = "reallife-friend", Name = TravelText.T("reallife-friend") });
                }
            }

            public void TripTogether(string companionId, int days)
            {
                ModState.AddModifier(ModState.Social, 24);
            }

            public int Souvenirs(int count) => 0;
            public bool TableBooked(string hotelName) => false;
            List<string> ITravelSocial.MissedWhileAway(int fromDay, int toDay) => null;

            public bool MayLeaveTown(int days, out string reasonKey)
            {
                reasonKey = null;
                return true;
            }

            List<string> ITravelJustice.MissedWhileAway(int fromDay, int toDay) => null;

            public bool CoachToHamptons(out int price)
            {
                price = 0;
                return false;
            }

            public bool RideCoachToHamptons() => false;
            public bool CallCar(UnityEngine.Vector3 door) => false;
            public bool PlayGolf() => false;
            public bool DinnerOut(UnityEngine.Vector3 near) => false;
            public float DemandToday => 1f;

            public bool Members(out string partner, List<string> children)
            {
                partner = null;
                children.Clear();
                return false;
            }

            public void TripTogether(bool partner, List<string> children, int days)
            {
            }

            public int PlansBetween(int fromDay, int days) => 0;

            public int PartiesBetween(int fromDay, int days, out int paid)
            {
                paid = 0;
                return 0;
            }

            public int CallsBetween(int fromDay, int days) => 0;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Reflection;
using BAModAPI;
using Entities;
using Helpers;
using RealLifeOverhaul.Economy;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The one hook for a business that the game's moving company moved to another building (MovingServiceHelper.MoveBusiness with BizManTransfer:
    /// the name, type, staff and settings go, the building's
    /// own things stay). Every feature that keeps records under a business's place has them follow here (<see cref="PlaceRemap"/>); records of the
    /// building itself (a home's policy, a meter, a lease, a
    /// stop's stock, a board outside a shop, a flat) are not touched. Moves booked with a moving company are looked at once a game hour (from <see
    /// cref="FoundingWatch"/>): a booking seen, then gone with
    /// the business's name now at the new building and none at the old, is a move made. The tech sector, which reads the game's messages for older moves too, calls <see cref="Moved"/> as well.
    /// COST: one pass over the booked moves an hour; a move itself walks the features' records once. Nothing per frame.
    /// </summary>
    public static class BusinessMoves
    {
        public static IModLogger Logger;

        private struct Booked
        {
            public Address From, To;
            public string FromPlace, ToPlace, Name;
            public bool Replaces;
        }

        private static int _hourKey = -1;
        private static readonly List<Booked> Seen = new List<Booked>(4);
        private static readonly List<Booked> Now = new List<Booked>(4);

        /// <summary>The directors whose records are a business's, with the fields of theirs that hold them (the building's own are left out on purpose).</summary>
        private static IEnumerable<(string Feature, object Director, string[] Fields)> Features()
        {
            yield return ("brands", Economy.Brands.BrandsDirector.Instance, new[] { "_state" });
            yield return ("company", CompanyDirector.Instance, new[] { "_state", "_hier", "_mgr" });
            yield return ("dealer", Economy.Dealership.DealerDirector.Instance, new[] { "_state", "_supply" });
            yield return ("online", OnlineDirector.Instance, new[] { "_state" });
            yield return ("services", ServicesDirector.Instance, new[] { "_state" });
            yield return ("ventures", Economy.Ventures.VenturesDirector.Instance, new[] { "_file" });
            yield return ("loyalty", Loyalty.LoyaltyDirector.Instance, new[] { "_state" });
            yield return ("parties", Parties.PartyDirector.Instance, new[] { "_file" });
            yield return ("rivals", Rivals.RivalDirector.Instance, new[] { "_file" });
            yield return ("sessions", Sessions.SessionDirector.Instance, new[] { "_file" });
            yield return ("fame", Fame.FameDirector.Instance, new[] { "_file" });
            yield return ("flare", Flare.FlareDirector.Instance, new[] { "_file", "_city" });
            yield return ("suppliers", Suppliers.SupplierDirector.Instance, new[] { "_state" });
            yield return ("schemes", Schemes.SchemeDirector.Instance, new[] { "_state" });
        }

        /// <summary>
        /// A business moved from one place to another: every feature's records of it follow. <paramref name="replaced"/> when a business of the
        /// player's stood at the new building (its records there are the
        /// replaced business's and go). Returns how many records were given the new place. Faults in one feature leave the others whole.
        /// </summary>
        public static int Moved(string from, string to, bool replaced)
        {
            if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to) || from == to)
            {
                return 0;
            }
            int total = 0;
            foreach ((string feature, object director, string[] fields) in Features())
            {
                try
                {
                    total += Follow(feature, director, fields, from, to, replaced);
                }
                catch (Exception e)
                {
                    Logger?.Error(e);
                }
            }
            try
            {
                total += BusinessState.Moved(from, to, replaced);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
            if (total > 0)
            {
                Logger?.Info("Business moves: " + from + " moved to " + to + (replaced ? " over another business of the player's" : string.Empty) + "; " + total
                             + " record(s) of the features followed.");
            }
            return total;
        }

        private static int Follow(string feature, object director, string[] fields, string from, string to, bool replaced)
        {
            if (director == null)
            {
                return 0;
            }
            int n = 0;
            for (int i = 0; i < fields.Length; i++)
            {
                FieldInfo f = director.GetType().GetField(fields[i], BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                object root = f != null ? f.GetValue(director) : null;
                n += PlaceRemap.Apply(root, from, to, replaced).Renamed;
            }
            return n;
        }

        // ---------------------------------------------------------------- the moves booked, seen once an hour

        /// <summary>Looks at the moves booked with the moving companies: those seen last hour and gone now, with their business at the new building, are followed. Once a game hour.</summary>
        public static void Watch()
        {
            GameInstance save = SaveGameManager.Current;
            if (save == null || save.Day * 24 + save.Hour == _hourKey)
            {
                return;   // the timer asks each second: the bookings are looked at once a game hour
            }
            _hourKey = save.Day * 24 + save.Hour;
            List<MovingServiceContract> booked = save != null ? save.movingServiceContracts : null;
            Now.Clear();
            for (int i = 0; booked != null && i < booked.Count; i++)
            {
                MovingServiceContract c = booked[i];
                if (c == null || c.originMovingAddress == null || c.destinationMovingAddress == null || !c.transferBizManSettings)
                {
                    continue;
                }
                BuildingRegistration origin = BuildingHelper.GetBuildingRegistration(c.originMovingAddress), to = BuildingHelper.GetBuildingRegistration(c.destinationMovingAddress);
                if (origin == null || to == null || !GoingPublic.Mine(origin) || !GoingPublic.Mine(to) || string.IsNullOrEmpty(origin.BusinessName))
                {
                    continue;
                }
                Now.Add(new Booked
                {
                    From = c.originMovingAddress, To = c.destinationMovingAddress, FromPlace = BranchGame.Place(origin), ToPlace = BranchGame.Place(to), Name = origin.BusinessName,
                    Replaces = !string.IsNullOrEmpty(to.BusinessName) && to.HasEstablishedBusiness
                });
            }
            for (int i = 0; i < Seen.Count; i++)
            {
                Booked s = Seen[i];
                if (Contains(Now, s))
                {
                    continue;   // still booked
                }
                BuildingRegistration origin = BuildingHelper.GetBuildingRegistration(s.From), to = BuildingHelper.GetBuildingRegistration(s.To);
                if (origin != null && to != null && to.BusinessName == s.Name && string.IsNullOrEmpty(origin.BusinessName))
                {
                    Moved(s.FromPlace, s.ToPlace, s.Replaces);
                }
            }
            Seen.Clear();
            Seen.AddRange(Now);
        }

        private static bool Contains(List<Booked> list, Booked b)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].FromPlace == b.FromPlace && list[i].ToPlace == b.ToPlace)
                {
                    return true;
                }
            }
            return false;
        }
    }
}

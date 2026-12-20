using System;
using System.Collections.Generic;
using BAModAPI;
using Entities;
using Helpers;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The one hook for a business the game's moving company moved to another building (MovingServiceHelper.MoveBusiness with BizManTransfer: the name, type, staff and settings go; the building's own
    /// things stay). Each feature that keeps records under a business's place has a typed <c>Moved(from, to, replaced)</c> in its own state class,
    /// naming each record it moves (business pressure, loyalty,
    /// sessions, company events, brands, suppliers, schemes, the company's files, policies and managers, delivery days); this class calls them directly and nothing else.
    /// A feature whose records cannot be moved
    /// soundly is left out (docs/features/startup-exits.md). The tech sector and the markets follow a move by their own rules (Tech/Firms/MoveRules, Markets).
    /// How a move is learned, once: a move booked with a moving company is seen in the bookings (<see cref="Watch"/>, once a second from <see cref="FoundingWatch"/>, and at the start of every pass of
    /// a feature that lets go of a business's records when the business is gone: <see cref="Settle"/>). When the booking is gone, with the game's own "move done" message naming both buildings and the
    /// business (the one the tech sector reads: <see cref="MovesGame.Moves"/>) or the business's name at the new building and none at the old, the move is made and the features follow it once.
    /// COST: a pass over the few booked moves when asked, a walk of the messages only when a booking has gone. Nothing per frame.
    /// </summary>
    public static class BusinessMoves
    {
        public static IModLogger Logger;

        private struct Booked
        {
            public string FromPlace, ToPlace, Name;
            public Address From, To;
            public bool Replaces;
        }

        private static readonly List<Booked> Seen = new List<Booked>(4);
        private static readonly List<Booked> Now = new List<Booked>(4);
        private static readonly List<MoveSeen> Told = new List<MoveSeen>(4);
        private static readonly List<string> Asked = new List<string>(4);
        private static GameInstance _of;

        /// <summary>
        /// A business moved from one place to another: each feature's records of it follow. <paramref name="replaced"/> when a business of the
        /// player's stood at the new building: each feature says what
        /// it does with that business's records there (they stay as they stand). Calling it again for the same move changes nothing. Returns the records moved.
        /// </summary>
        public static int Moved(string from, string to, bool replaced)
        {
            if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to) || from == to)
            {
                return 0;
            }
            int total = Follow("pressure", () => BusinessState.Moved(from, to, replaced))
                        + Follow("loyalty", () => Loyalty.LoyaltyDirector.Instance?.BusinessMoved(from, to, replaced) ?? 0)
                        + Follow("sessions", () => Sessions.SessionDirector.Instance?.BusinessMoved(from, to, replaced) ?? 0)
                        + Follow("parties", () => Parties.PartyDirector.Instance?.BusinessMoved(from, to, replaced) ?? 0)
                        + Follow("brands", () => Economy.Brands.BrandsDirector.Instance?.BusinessMoved(from, to, replaced) ?? 0)
                        + Follow("holding", () => Economy.Holding.HoldingDirector.Instance?.BusinessMoved(from, to, replaced) ?? 0)
                        + Follow("suppliers", () => Suppliers.SupplierDirector.Instance?.BusinessMoved(from, to, replaced) ?? 0)
                        + Follow("schemes", () => Schemes.SchemeDirector.Instance?.BusinessMoved(from, to, replaced) ?? 0)
                        + Follow("universities", () => Universities.UniversityDirector.Instance?.BusinessMoved(from, to, replaced) ?? 0)
                        + Follow("company", () => CompanyDirector.Instance?.BusinessMoved(from, to, replaced) ?? 0)
                        + Follow("delivery days", () => LogisticsDirector.Instance?.BusinessMoved(from, to, replaced) ?? 0);
            Logger?.Info("Business moves: " + from + " moved to " + to + (replaced ? " over another business of the player's" : string.Empty) + "; " + total + " record(s) of the features followed.");
            return total;
        }

        // A fault in one feature leaves the others whole.
        private static int Follow(string feature, Func<int> moved)
        {
            try
            {
                return moved();
            }
            catch (Exception e)
            {
                Logger?.Warn("Business moves: " + feature + " could not follow the move: " + e.Message);
                return 0;
            }
        }

        /// <summary>A pass of a feature that lets go of the records of a business that is gone asks first, so a move made this very hour is followed
        /// before the records are looked for at the old place.</summary>
        public static void Settle() => Watch();

        /// <summary>Looks at the moves booked with the moving companies; a booking seen before and gone now is a move made if the business stands at
        /// the new building. Cheap enough for every second.</summary>
        public static void Watch()
        {
            GameInstance save = SaveGameManager.Current;
            if (save == null)
            {
                return;
            }
            if (!ReferenceEquals(_of, save))
            {
                _of = save;
                Seen.Clear();   // a new save: nothing seen of it yet
            }
            List<MovingServiceContract> booked = save.movingServiceContracts;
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
                    Replaces = to.HasEstablishedBusiness && !string.IsNullOrEmpty(to.BusinessName)
                });
            }
            bool gone = false;
            for (int i = 0; i < Seen.Count && !gone; i++)
            {
                gone = !Has(Now, Seen[i]);
            }
            if (gone)
            {
                Made();
            }
            Seen.Clear();
            Seen.AddRange(Now);
        }

        // The bookings seen and gone: each whose business now stands at the new building is a move made.
        private static void Made()
        {
            Asked.Clear();
            for (int i = 0; i < Seen.Count; i++)
            {
                Asked.Add(Seen[i].FromPlace);
            }
            MovesGame.Moves(Told, Asked);
            for (int i = 0; i < Seen.Count; i++)
            {
                Booked s = Seen[i];
                if (Has(Now, s))
                {
                    continue;
                }
                BuildingRegistration origin = BuildingHelper.GetBuildingRegistration(s.From), to = BuildingHelper.GetBuildingRegistration(s.To);
                bool stands = origin != null && to != null && to.BusinessName == s.Name && string.IsNullOrEmpty(origin.BusinessName);
                bool told = false;
                for (int k = 0; k < Told.Count && !told; k++)
                {
                    told = Told[k].From == s.FromPlace && Told[k].To == s.ToPlace && Told[k].Name == s.Name;
                }
                if (stands || (told && to != null && to.BusinessName == s.Name))
                {
                    Moved(s.FromPlace, s.ToPlace, s.Replaces);
                }
            }
        }

        private static bool Has(List<Booked> list, Booked b)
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

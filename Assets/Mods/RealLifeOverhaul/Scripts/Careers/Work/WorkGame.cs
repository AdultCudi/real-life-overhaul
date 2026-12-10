using System;
using System.Collections.Generic;
using BigAmbitions.DayNightCycle;
using BigAmbitions.Rivals;
using Buildings;
using Helpers;
using RealLifeOverhaul.Tech;
using UnityEngine;

namespace RealLifeOverhaul.Careers
{
    /// <summary>What the working life reads of the city: its employers, a rival's name and whether the player is at work; lists made once a game day.</summary>
    internal static class WorkGame
    {
        private const string Office = "ba:buildingtype_office";
        private const float Reach = 35f;   // metres from the door that count as at work

        private static readonly List<EmployerRef> Public = new List<EmployerRef>(8);
        private static CityManager _publicOf;
        private static readonly Dictionary<string, Vector3> Doors = new Dictionary<string, Vector3>(8);

        private static GameInstance Save => SaveGameManager.Current;

        /// <summary>The city's businesses that employ a profession, not the player's own: one pass over the save's buildings; the same objects refilled each day.</summary>
        public static void Employers(List<EmployerRef> into, List<EmployerRef> offices)
        {
            into.Clear();
            offices.Clear();
            _made = 0;
            List<BuildingRegistration> all = Save != null ? Save.BuildingRegistrations : null;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                BuildingRegistration reg = all[i];
                if (reg == null || !reg.HasValidAddress || reg.RentedByPlayer || !GameRegistrations.Found(reg) || GameDlc.Gated(reg))
                {
                    continue;   // (the player's own, and in a session another player's, which Going Public shows as rented by the player: never an employer)
                }
                string type = reg.businessTypeName ?? string.Empty;
                // Every office of the city, in the save's order: a cap here once kept the first 64, Manhattan's alone, so no
                // office further down the list (Uptown's, appended after the game's own) was ever a firm's.
                bool office = SafeType(reg) == Office;
                if (office)
                {
                    offices.Add(Ref(reg, EmployerKind.TechFirm));
                }
                if (!reg.HasEstablishedBusiness || type.Length == 0 || type == "ba:businesstype_empty" || !ProCatalogue.AnyEmploys(type))
                {
                    continue;
                }
                into.Add(Ref(reg, string.IsNullOrEmpty(reg.businessOwnerRivalId) ? EmployerKind.City : EmployerKind.Rival));
            }
        }

        /// <summary>
        /// The employer at an address as <see cref="Employers"/> would list it (a new object, kept by the caller), or null where
        /// no business that employs a profession stands, or the business is the player's (in a session, another player's).
        /// One pass over the save's buildings: for a test, never a frame.
        /// </summary>
        public static EmployerRef EmployerAt(string street, int number)
        {
            List<BuildingRegistration> all = Save != null ? Save.BuildingRegistrations : null;
            for (int i = 0; all != null && !string.IsNullOrEmpty(street) && i < all.Count; i++)
            {
                BuildingRegistration reg = all[i];
                if (reg == null || reg.StreetName != street || reg.StreetNumber != number)
                {
                    continue;
                }
                string type = reg.businessTypeName ?? string.Empty;
                if (reg.RentedByPlayer || !reg.HasEstablishedBusiness || !ProCatalogue.AnyEmploys(type) || GameDlc.Gated(reg))
                {
                    return null;
                }
                bool rival = !string.IsNullOrEmpty(reg.businessOwnerRivalId);
                return new EmployerRef
                {
                    Name = TalentGame.NameOf(reg), Street = street, Number = number, Type = type, Rival = rival ? reg.businessOwnerRivalId : string.Empty,
                    Kind = rival ? EmployerKind.Rival : EmployerKind.City, Professions = ProCatalogue.EmployedBy(type)
                };
            }
            return null;
        }

        /// <summary>
        /// What the city says of the premises at an address now (<see cref="ClosureRules.Employs"/> judges the post by it), found in the
        /// save's own list because the game's lookup (BuildingHelper.GetBuildingRegistration) makes a registration for a building that
        /// has none and throws for one that is gone. False where nothing can be told yet: no save, no city, no registrations, or a
        /// registration whose building the city does not have now (a district of the mod's own not standing at this load). A pass over the
        /// save's registrations, asked once a game hour for each post.
        /// </summary>
        public static bool PremisesAt(string street, int number, out Premises at)
        {
            at = new Premises { Name = string.Empty, Rival = string.Empty };
            List<BuildingRegistration> all = Save != null ? Save.BuildingRegistrations : null;
            if (all == null || all.Count == 0 || string.IsNullOrEmpty(street) || InstanceBehavior<CityManager>.Instance == null)
            {
                return false;
            }
            if (TestShut != null && TestShut.Street == street && TestShut.Number == number)
            {
                at.Stands = true;   // a test's closed business (Options > Tests): the building stands and no business trades in it
                return true;
            }
            for (int i = 0; i < all.Count; i++)
            {
                BuildingRegistration reg = all[i];
                if (reg == null || reg.StreetNumber != number || reg.StreetName != street)
                {
                    continue;
                }
                if (!GameRegistrations.Found(reg))
                {
                    return false;
                }
                string type = reg.businessTypeName ?? string.Empty;
                at.Stands = true;
                at.Trades = !reg.RentedByPlayer && reg.HasEstablishedBusiness && type.Length > 0 && type != "ba:businesstype_empty";
                at.Name = at.Trades ? TalentGame.NameOf(reg) : string.Empty;
                at.Rival = at.Trades ? reg.businessOwnerRivalId ?? string.Empty : string.Empty;
                return true;
            }
            at.Stands = BuildingHelper.GetBuilding(new Address(street, number)) != null;   // no registration: it stands only if the city still has the building (a demolition lets its records go)
            return true;
        }

        /// <summary>
        /// The day the game recorded a business closing (a market event of its own, kept some two months) whose business is the one
        /// named, inside the days given; -1 for none. Names match the business's, or the rival's for a post the jobs board offered.
        /// One walk over a short list, at a load.
        /// </summary>
        public static int ClosedOn(string name, int from, int to)
        {
            List<Entities.MarketEvent> events = Save != null ? Save.marketEvents : null;
            int found = -1;
            for (int i = 0; events != null && !string.IsNullOrEmpty(name) && i < events.Count; i++)
            {
                Entities.MarketEvent e = events[i];
                if (e != null && e.type == Entities.MarketEventType.BusinessClosed && e.startDay >= from && e.startDay <= to && (e.businessName == name || e.rivalName == name))
                {
                    found = Math.Max(found, e.startDay);
                }
            }
            return found;
        }

        /// <summary>A place a test has closed in the Careers tests (Options > Tests): <see cref="PremisesAt"/> reads it as shut. Null for none.</summary>
        public static EmployerRef TestShut;

        private static string SafeType(BuildingRegistration reg)
        {
            try
            {
                return GameRegistrations.BuildingType(reg) ?? string.Empty;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        private static readonly List<EmployerRef> Made = new List<EmployerRef>(256);   // the employers of the last call, used again by the next
        private static int _made;

        private static EmployerRef Ref(BuildingRegistration reg, EmployerKind kind)
        {
            if (_made == Made.Count)
            {
                Made.Add(new EmployerRef());
            }
            EmployerRef e = Made[_made++];
            e.Name = TalentGame.NameOf(reg);
            e.Street = reg.StreetName ?? string.Empty;
            e.Number = reg.StreetNumber;
            e.Type = reg.businessTypeName ?? string.Empty;
            e.Rival = kind == EmployerKind.Rival ? reg.businessOwnerRivalId ?? string.Empty : string.Empty;
            e.Kind = kind;
            e.Professions = ProCatalogue.EmployedBy(e.Type);
            return e;
        }

        /// <summary>The public sector's buildings: each hospital and clinic, the school and the council's offices. One walk over the city's buildings, once a city.</summary>
        public static IReadOnlyList<EmployerRef> PublicPlaces()
        {
            CityManager city = InstanceBehavior<CityManager>.Instance;
            if (ReferenceEquals(city, _publicOf))
            {
                return Public;
            }
            _publicOf = city;
            Public.Clear();
            Doors.Clear();
            CityBuildingController[] all = GameDlc.Open(city);
            for (int i = 0; all != null && i < all.Length && Public.Count < 8; i++)
            {
                Building b = all[i] != null ? all[i].building : null;
                string type = b != null && b.SpecialService != null ? b.SpecialService.businessTypeName : null;
                if (type == ProCatalogue.HospitalType || type == ProCatalogue.ClinicType || type == ProCatalogue.SchoolType || type == ProCatalogue.CityHallType)
                {
                    Public.Add(new EmployerRef { Street = b.Address.streetName, Number = b.Address.streetNumber, Type = type, Kind = EmployerKind.Public });
                }
            }
            return Public;
        }

        /// <summary>The public building a profession works at (one of them, by the roll), or null.</summary>
        public static EmployerRef PublicFor(Profession p, int roll)
        {
            if (p.Place == Workplace.Precinct)
            {
                return PrecinctFor(roll);
            }
            IReadOnlyList<EmployerRef> places = PublicPlaces();
            int count = 0;
            for (int i = 0; i < places.Count; i++)
            {
                count += Fits(p, places[i].Type) ? 1 : 0;
            }
            if (count == 0)
            {
                return null;
            }
            int pick = (roll & int.MaxValue) % count;
            for (int i = 0; i < places.Count; i++)
            {
                if (Fits(p, places[i].Type) && pick-- == 0)
                {
                    return places[i];
                }
            }
            return null;
        }

        private static readonly List<PrecinctView> Precincts = new List<PrecinctView>(8);

        /// <summary>
        /// One of the city's police precincts (Law, asked each time: they are chosen once the player is out of doors, so a list kept at a load could be
        /// empty for good), by the roll; null while there are none. Few and cheap: it is asked when a vacancy is made.
        /// </summary>
        private static EmployerRef PrecinctFor(int roll)
        {
            Precincts.Clear();
            try
            {
                CareersBridges.Precincts?.Invoke(Precincts);
            }
            catch (Exception)
            {
                Precincts.Clear();
            }
            if (Precincts.Count == 0)
            {
                return null;
            }
            PrecinctView at = Precincts[(roll & int.MaxValue) % Precincts.Count];
            return string.IsNullOrEmpty(at.Street) ? null : new EmployerRef { Name = at.Name, Street = at.Street, Number = at.Number, Type = string.Empty, Kind = EmployerKind.Public };
        }

        private static bool Fits(Profession p, string type)
        {
            switch (p.Place)
            {
                case Workplace.Hospital: return type == ProCatalogue.HospitalType || type == ProCatalogue.ClinicType;
                case Workplace.School: return type == ProCatalogue.SchoolType;
                case Workplace.CityHall: return type == ProCatalogue.CityHallType;
                default: return false;
            }
        }

        public static string RivalName(string id)
        {
            try
            {
                RivalData r = string.IsNullOrEmpty(id) ? null : RivalsHelper.GetRivalData(id);
                return r != null && !string.IsNullOrEmpty(r.rivalName) ? r.rivalName : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>A rival's takings over the last week, whole money (the game's own figure); 0 if it cannot be told.</summary>
        public static float RivalWeekly(string id)
        {
            try
            {
                RivalData r = string.IsNullOrEmpty(id) ? null : RivalsHelper.GetRivalData(id);
                return r != null && r.ownedRetailOfficeBusinesses != null ? Mathf.Max(0f, r.WeeklyIncome) : 0f;
            }
            catch (Exception)
            {
                return 0f;
            }
        }

        /// <summary>
        /// The address the game writes for a place; in a district of the mod's own (Uptown), its name after it, as the game
        /// names its districts (by the district's id in the locales), since the mod's streets do not say which district they
        /// are in. A dictionary look in the game's buildings.
        /// </summary>
        public static string Address(string street, int number)
        {
            string at = CivicCity.AddressText(street, number);
            string district = ModDistrict(street, number);
            return district == null ? at : CareersText.T(DistrictKey, "address", at, "district", district);
        }

        private const string DistrictKey = "reallife_work_place_district";   // "{address}, {district}"

        // The name of the mod's own district a place of the mod's streets stands in, or null (the game's own places read as before).
        private static string ModDistrict(string street, int number)
        {
            if (!DistrictSave.DistrictSaveRules.IsModId(street))
            {
                return null;
            }
            try
            {
                Building b = BuildingHelper.GetBuilding(new Address(street, number));
                string district = b != null ? b.Neighbourhood : null;
                return DistrictSave.DistrictSaveRules.IsModId(district) ? CareersText.T(district) : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// The week's opening hours of the place at an address, into seven masks, Monday first (OpenHoursRules): the game's own
        /// schedule, which its door keeps (BuildingHelper.CanEnterBuilding). False where the door is not the schedule's: no
        /// address, a building the mod holds (walked into as the mod's own), or no hours kept for it. Asked once a day for each post.
        /// </summary>
        public static bool OpenWeek(string street, int number, int[] into)
        {
            for (int i = 0; i < 7; i++)
            {
                into[i] = 0;
            }
            try
            {
                BuildingRegistration reg = Registration(street, number);
                List<ScheduleDay> days = reg != null ? reg.scheduleDays : null;
                for (int w = 0; days != null && w < 7; w++)
                {
                    DayOfWeekOrdered weekday = TimeHelper.GetDayOfWeek(w + 1);   // day 1 of a game is a Monday
                    for (int d = 0; d < days.Count; d++)
                    {
                        ScheduleDay s = days[d];
                        if (s == null || s.day != weekday || !s.isOpen || s.openingHourSlots == null)
                        {
                            continue;
                        }
                        for (int h = 0; h < 24; h++)
                        {
                            into[w] |= s.IsOpenAtHour(h) ? 1 << h : 0;
                        }
                    }
                }
            }
            catch (Exception)
            {
                for (int i = 0; i < 7; i++)
                {
                    into[i] = 0;   // a building the game has no data for: its hours are not known
                }
            }
            return OpenHoursRules.Known(into);
        }

        /// <summary>True if the game has the place at an address shut now, a temporary closing included, where its door keeps hours (<see cref="OpenWeek"/>).</summary>
        public static bool ShutNow(string street, int number)
        {
            try
            {
                BuildingRegistration reg = Registration(street, number);
                return reg != null && reg.scheduleDays != null && !BusinessHelper.IsBusinessOpen(reg);
            }
            catch (Exception)
            {
                return false;
            }
        }

        // The registration whose schedule a post's door keeps; null for none, or a building the mod holds.
        private static BuildingRegistration Registration(string street, int number)
        {
            if (string.IsNullOrEmpty(street) || SpecialBuildings.Filed(street, number))
            {
                return null;
            }
            BuildingRegistration reg = BuildingHelper.GetBuildingRegistration(new Address(street, number));
            return reg != null && !reg.RentedByPlayer ? reg : null;
        }

        /// <summary>True if the player is at work: inside the post's building or by its door (any hospital or the school for a post without an address).</summary>
        public static bool AtWork(Profession p, Opening post)
        {
            try
            {
                if (p.Place == Workplace.Precinct && AtAPrecinct())
                {
                    return true;   // the service is one: a patrol begins at any of its stations
                }
                if (string.IsNullOrEmpty(post.Street))
                {
                    return p.Place == Workplace.Hospital ? CareersGame.InHospital() : p.Place == Workplace.School && CareersGame.InSchool();
                }
                return CareersGame.InsideAt(post.Street, post.Number) || Near(post.Street, post.Number);
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Inside or by the door of any of the city's police stations; a handful, asked when a page is read or a shift begun.
        private static bool AtAPrecinct()
        {
            Precincts.Clear();
            CareersBridges.Precincts?.Invoke(Precincts);
            for (int i = 0; i < Precincts.Count; i++)
            {
                if (CareersGame.InsideAt(Precincts[i].Street, Precincts[i].Number) || Near(Precincts[i].Street, Precincts[i].Number))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool Near(string street, int number)
        {
            PlayerController player = PlayerHelper.PlayerController;
            if (player == null || BuildingManager.IsInsideBuilding || string.IsNullOrEmpty(street))
            {
                return false;
            }
            if (!DoorOf(street, number, out Vector3 door))
            {
                return false;
            }
            Vector3 off = door - player.transform.position;
            off.y = 0f;
            return off.sqrMagnitude <= Reach * Reach;
        }

        // A building's door front, kept by address (the jobs board's posts, a few dozen), the whole list dropped when it grows past a city's worth.
        private static bool DoorOf(string street, int number, out Vector3 door)
        {
            string key = street + "#" + number;
            if (!Doors.TryGetValue(key, out door))
            {
                CityBuildingController building = CivicCity.Find(street, number);
                if (building == null || !JobSpots.Front(building, out door))
                {
                    door = new Vector3(float.NaN, 0f, 0f);
                }
                if (Doors.Count > DoorsMost)
                {
                    Doors.Clear();
                }
                Doors[key] = door;
            }
            return !float.IsNaN(door.x);
        }

        private const int DoorsMost = 128;

        /// <summary>
        /// True if the player can walk to a building's door front from their first home's (else from where they stand), by the test every place picked for the player passes
        /// (<see cref="StreetReach.ForPlayer"/>): not behind the invisible walls of a closed street end or the city's edge. A building with no door front on the pavement, or a start that
        /// cannot be judged, passes: nothing is refused on a guess. Asked when a day's contract is offered, for a few clients at most, never per frame.
        /// </summary>
        public static bool Reachable(string street, int number)
        {
            try
            {
                if (!DoorOf(street, number, out Vector3 there))
                {
                    return true;
                }
                Vector3 from = StartOfWalk();
                using (StreetReach.ForPlayer())
                {
                    return StreetReach.Walkable(from, there);
                }
            }
            catch (Exception)
            {
                return true;
            }
        }

        // The first home's door front (the same on every day's roll, wherever the player happens to be), else the player's own place; zero where neither is known.
        private static Vector3 StartOfWalk()
        {
            RealLifeOverhaul.Household.HouseholdGame.Homes(HomesNow);
            if (HomesNow.Count > 0 && DoorOf(HomesNow[0].StreetName, HomesNow[0].StreetNumber, out Vector3 home))
            {
                return home;
            }
            PlayerController player = PlayerHelper.PlayerController;
            return player != null ? player.transform.position : Vector3.zero;
        }
        private static readonly List<BuildingRegistration> HomesNow = new List<BuildingRegistration>(4);

        /// <summary>
        /// Metres on the flat between the player's first home's door and a building's door, as the crow flies; -1 where the player has no home or
        /// either door has no place in the city. Read for the posts of the jobs board when the Career page is read (never per frame).
        /// </summary>
        public static int HomeKey()
        {
            try
            {
                RealLifeOverhaul.Household.HouseholdGame.Homes(HomesNow);
                return HomesNow.Count == 0 ? 0 : unchecked((HomesNow[0].StreetName ?? string.Empty).GetHashCode() * 397 + HomesNow[0].StreetNumber);
            }
            catch (Exception)
            {
                return 0;
            }
        }

        public static int MetresFromHome(string street, int number)
        {
            try
            {
                RealLifeOverhaul.Household.HouseholdGame.Homes(HomesNow);
                if (HomesNow.Count == 0 || string.IsNullOrEmpty(street) || !DoorOf(HomesNow[0].StreetName, HomesNow[0].StreetNumber, out Vector3 home) || !DoorOf(street, number, out Vector3 there))
                {
                    return -1;
                }
                Vector3 off = there - home;
                off.y = 0f;
                return (int)off.magnitude;
            }
            catch (Exception)
            {
                return -1;
            }
        }
    }
}

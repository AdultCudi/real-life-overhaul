using System;
using System.Collections.Generic;
using BAModAPI;
using Dialogs;
using Entities;
using Helpers;
using UI;
using UI.Notification;
using UnityEngine;
using Random = UnityEngine.Random;

namespace RealLifeOverhaul
{
    /// <summary>Holidays from the game's travel agencies: the Hamptons weekend in the world, other trips in cards.</summary>
    public sealed partial class Holidays
    {
        private const string AgencyType = "ba:businesstype_travelagency";
        private const string EmptyType = "ba:businesstype_empty";
        private const float DoorReach = 3.6f;   // metres

        private readonly TravelDirector _director;
        private bool _auto;
        private readonly List<Vector3> _agencyDoors = new List<Vector3>(8);
        private readonly List<BuildingRegistration> _agencies = new List<BuildingRegistration>(8);
        private int _agencyDay = -1;
        private bool _skipping;
        private bool _departPending;
        private string _cancelLine;     // the notice of a trip that fell through, while it is shown
        private readonly List<string> _kids = new List<string>(4);   // the children a family trip would take, as the family bridge listed them
        public const string FamilyId = "reallife-family";            // the companion that is the family

        public Holidays(TravelDirector director)
        {
            _director = director;
        }

        public bool Busy => _skipping;

        public BuildingRegistration AgencyInReach { get; private set; }

        public int AgencyCount => _agencies.Count;

        public Vector3 AgencyDoor { get; private set; }

        public void FindAgencies()
        {
            _agencyDay = TimeHelper.CurrentDay;
            _agencies.Clear();
            _agencyDoors.Clear();
            CityManager city = InstanceBehavior<CityManager>.Instance;
            List<BuildingRegistration> all = SaveGameManager.Current != null ? SaveGameManager.Current.BuildingRegistrations : null;
            if (city == null || all == null)
            {
                return;
            }
            for (int i = 0; i < all.Count; i++)
            {
                BuildingRegistration registration = all[i];
                if (registration == null || registration.businessTypeName != AgencyType || !registration.HasValidAddress)
                {
                    continue;
                }
                CityBuildingController building = city.FindCityBuildingController(new Address(registration.StreetName, registration.StreetNumber));
                if (Hotels.Door(building, out Vector3 door))
                {
                    _agencies.Add(registration);
                    _agencyDoors.Add(door);
                }
            }
        }

        public void Tick(Vector3 player)
        {
            if (_agencyDay != TimeHelper.CurrentDay)
            {
                FindAgencies();
            }
            BuildingRegistration reach = null;
            Vector3 door = default(Vector3);
            for (int i = 0; i < _agencyDoors.Count; i++)
            {
                Vector3 offset = _agencyDoors[i] - player;
                if (Mathf.Abs(offset.y) < 2.5f && CitySpots.Flat(offset) < DoorReach * DoorReach)
                {
                    reach = _agencies[i];
                    door = _agencyDoors[i];
                }
            }
            AgencyInReach = reach;
            AgencyDoor = door;
        }

        public void Away()
        {
            AgencyInReach = null;
        }

        public void OpenAgent(BuildingRegistration agency)
        {
            if (agency != null && !BusinessHelper.IsBusinessOpen(agency))
            {
                TravelText.Toast(NotificationType.Info, TravelText.T("reallife_travel_agency_closed"), 6f);
                return;
            }
            if (!TravelState.AgencyVisited)
            {
                TravelState.AgencyVisited = true;
                TravelPhone.Setup();   // the agency is a phone contact from now on
            }
            TravelAgentDialog.Host = this;
            var dialogType = (CallDialogType)ModEnumHash.GetSafeHash("reallife_travelagent_calldialogtype");
            CallDialogFactory.RegisterDialog(dialogType, Guard.Maker(() => new TravelAgentDialog()));
            InstanceBehavior<UIs>.Instance.playerHUD.dialogUI.ShowDialog(dialogType, NavigationBlocker.SpecialEmployeeDialog);
        }

        public void Companions(List<TravelCompanion> into)
        {
            into.Clear();
            try
            {
                TravelBridges.Social.Companions(into);
            }
            catch (Exception e)
            {
                _director.Fault(e);
                into.Clear();
            }
            AddFamily(into);
        }

        /// <summary>The family as one more way to travel: the partner and the children at home, a price for each head. Nothing while family life has nobody to take or extras are off.</summary>
        private void AddFamily(List<TravelCompanion> into)
        {
            if (!Settings.TravelExtras)
            {
                return;
            }
            try
            {
                _kids.Clear();
                if (!TravelBridges.Family.Members(out string partner, _kids) || (partner == null && _kids.Count == 0))
                {
                    return;
                }
                int kids = Mathf.Min(_kids.Count, TravelState.MostKids);
                for (int i = 0; i < kids; i++)
                {
                    _kids[i] = TravelState.KidName(_kids[i]);
                }
                into.Add(new TravelCompanion
                {
                    Id = FamilyId, Name = partner ?? _kids[0], Adults = partner != null ? 1 : 0, Kids = kids,
                    KidNames = string.Join(",", _kids.GetRange(0, kids).ToArray())
                });
            }
            catch (Exception e)
            {
                _director.Fault(e);
            }
        }

        public int Price(Trip trip, bool first, bool companion, bool insured, bool coach)
        {
            return Price(trip, first, companion ? new TravelCompanion { Id = "one", Adults = 1 } : (TravelCompanion?)null, insured, coach);
        }

        /// <summary>The ticket's price for the player alone or with one companion, or with a family a head at a time (see <see cref="TravelCatalogue"/>).</summary>
        public int Price(Trip trip, bool first, TravelCompanion? who, bool insured, bool coach)
        {
            return Price(trip, TimeHelper.CurrentDay, first, who, insured, coach);
        }

        /// <summary>The same for a trip that leaves on another day: the season of that day sets the fare, so a flight booked into the peak is dear.</summary>
        public int Price(Trip trip, int day, bool first, TravelCompanion? who, bool insured, bool coach)
        {
            int seat = 0;
            if (coach && trip.Kind == TripKind.Real && CottagesUsable)   // the coach goes to the cottages: with no room to use, the card trip has no seat to sell
            {
                TravelBridges.Transport.CoachToHamptons(out seat);
            }
            int adults = who.HasValue ? (who.Value.IsFamily ? who.Value.Adults : 1) : 0, kids = who.HasValue ? who.Value.Kids : 0;
            return TravelCatalogue.TripPrice(trip, day, first, adults, kids, insured, seat);
        }

        /// <summary>What leaving the player's businesses would mean, from the game's accounts: the agent warns, never refuses.</summary>
        public string AbsenceWarning(int days)
        {
            try
            {
                int count = 0, alerts = 0;
                float profit = 0f, rent = 0f;
                List<BuildingRegistration> all = SaveGameManager.Current.BuildingRegistrations;
                for (int i = 0; all != null && i < all.Count; i++)
                {
                    BuildingRegistration registration = all[i];
                    if (registration == null || !GoingPublic.Mine(registration) || !GameRegistrations.Found(registration))
                    {
                        continue;
                    }
                    rent += registration.RentPerDay;
                    if (registration.businessTypeName == EmptyType || string.IsNullOrEmpty(registration.BusinessName))
                    {
                        continue;
                    }
                    count++;
                    profit += registration.GetAvgDailyIncome(7);
                    alerts += GameRegistrations.Alerts(registration);
                }
                if (count == 0)
                {
                    return rent > 0f
                        ? TravelText.T("reallife_travel_absence_rent", "rent", TravelText.Money(rent), "days", TravelText.Number(days))
                        : TravelText.T("reallife_travel_absence_none");
                }
                return TravelText.T(alerts > 0 || profit < 0f ? "reallife_travel_absence_trouble" : "reallife_travel_absence",
                    "count", TravelText.Number(count), "profit", TravelText.Money(profit), "alerts", TravelText.Number(alerts), "rent", TravelText.Money(rent))
                       .Replace("{days}", TravelText.Number(days));
            }
            catch (Exception e)
            {
                _director.Fault(e);
                return TravelText.T("reallife_travel_absence_none");
            }
        }

        /// <summary>
        /// One sentence, a space first, when the family has dated promises (a wedding, a dinner out, an appointment) in the days a trip that sets off on <paramref name="fromDay"/> would keep the
        /// player away; empty when there are none. The agent only says so: the player may go on or pick another day.
        /// </summary>
        public string PlansWarning(int fromDay, int days)
        {
            try
            {
                int count = TravelBridges.Family.PlansBetween(fromDay, days);
                string line = count > 0 ? " " + TravelText.T("reallife_travel_absence_family", "count", TravelText.Number(count)) : string.Empty;
                int parties = TravelBridges.Family.PartiesBetween(fromDay, days, out int paid);
                line = parties > 0 ? line + " " + TravelText.T("reallife_travel_absence_party", "count", TravelText.Number(parties), "paid", TravelText.Money(paid)) : line;
                int calls = TravelBridges.Family.CallsBetween(fromDay, days);
                return calls > 0 ? line + " " + TravelText.T("reallife_travel_absence_calls", "count", TravelText.Number(calls)) : line;
            }
            catch (Exception e)
            {
                _director.Fault(e);
                return string.Empty;
            }
        }

        /// <param name="flightDay">The day of the flight booked with the ticket, or 0 for a ticket with none (priced at today's season).</param>
        /// <param name="flightMinute">The minute of that day it leaves.</param>
        public bool Buy(Trip trip, bool first, TravelCompanion? companion, bool insured, out string failKey, int flightDay = 0, int flightMinute = 0)
        {
            failKey = null;
            if (TravelState.HasTicket || TravelState.Away)
            {
                failKey = "reallife_travel_agent_has_ticket";
                return false;
            }
            if (!TravelBridges.Justice.MayLeaveTown(trip.Days, out string reason))
            {
                failKey = reason ?? "reallife_travel_agent_may_not_leave";
                return false;
            }
            if (flightDay > 0 && (!Gated(trip) || !FlightRules.Bookable(flightDay, flightMinute, TimeHelper.CurrentDay, MinuteOfDay)))
            {
                failKey = "reallife_travel_flight_gone";   // the clock moved on while the page was open, or the flights were switched off
                return false;
            }
            bool coach = trip.Kind == TripKind.Real && CottagesUsable && TravelBridges.Transport.CoachToHamptons(out _);
            int price = Price(trip, flightDay > 0 ? flightDay : TimeHelper.CurrentDay, first, companion, insured, coach);
            if (!TravelEffects.Pay(price, "reallife_transaction_holiday"))
            {
                failKey = "reallife_travel_agent_no_money";
                return false;
            }
            TravelState.ClearTicket();
            TravelState.TicketId = trip.Id;
            TravelState.TicketFirst = first;
            TravelState.TicketInsured = insured;
            TravelState.TicketCoach = coach;
            TravelState.TicketPaid = price;
            TravelState.TicketDay = TimeHelper.CurrentDay;
            if (flightDay > 0)
            {
                PutFlight(flightDay, flightMinute);
            }
            if (companion.HasValue)
            {
                TravelState.CompanionId = companion.Value.Id;
                TravelState.CompanionName = companion.Value.Name;
                TravelState.KinAdults = companion.Value.IsFamily ? Mathf.Min(companion.Value.Adults, 1) : 0;
                TravelState.KinKids = companion.Value.IsFamily && companion.Value.Kids > 0 ? companion.Value.KidNames : null;
            }
            if (trip.Kind == TripKind.Business)
            {
                TravelState.FairOpen = false;
            }
            _director.Log("Travel: bought " + trip.Id + (first ? " first class" : " economy") + (insured ? ", insured" : "")
                          + WithWords(companion) + " for " + price + (flightDay > 0 ? ", flight on day " + flightDay + " at " + TravelText.Clock(flightMinute) : "") + ".");
            return true;
        }

        // Who came along, for the log.
        private static string WithWords(TravelCompanion? companion)
        {
            if (!companion.HasValue)
            {
                return string.Empty;
            }
            return companion.Value.IsFamily ? ", with the family (" + companion.Value.Adults + " grown, " + companion.Value.Kids + " children)" : ", with a companion";
        }

        /// <summary>Hands a ticket back for all of it if insured, else the share given. Returns the amount.</summary>
        public int CancelTicket(float uninsuredShare)
        {
            if (!TravelState.HasTicket || TravelState.Away)
            {
                return 0;
            }
            int refund = Mathf.RoundToInt(TravelState.TicketPaid * (TravelState.TicketInsured ? 1f : uninsuredShare));
            TravelEffects.Settle(refund, "reallife_transaction_holiday_refund");
            _director.Log("Travel: ticket for " + TravelState.TicketId + " handed back, " + refund + " refunded.");
            TravelState.ClearTicket();
            return refund;
        }

        public bool BuySuitcase()
        {
            if (TravelState.Suitcase || !TravelEffects.Pay(TravelCatalogue.SuitcasePrice, "reallife_transaction_luggage"))
            {
                return false;
            }
            TravelState.Suitcase = true;
            return true;
        }

        /// <summary>The player said "now" in a conversation: the trip begins when that conversation has closed.</summary>
        public void DepartSoon()
        {
            _departPending = true;
        }

        /// <summary>Four times a second: a departure asked for starts once no conversation or screen is open.</summary>
        public void TickPending()
        {
            if (!_departPending || DialogController.current != null || ThirdPersonCamera.IsUiOpen())
            {
                return;
            }
            _departPending = false;
            if (!Depart(out string why))
            {
                TravelText.Toast(NotificationType.Warning, why, 9f);
            }
        }

        /// <summary>Whether the Hamptons weekend is a room at the cottages: the Hotels option is on and the
        /// cottages stand. With it off the room cannot be reached, so the weekend is the card trip.</summary>
        public bool CottagesUsable => Settings.Hotels && _director.Hotels.ById(TravelCatalogue.HamptonsSlot) != null;

        /// <summary>Sets off on the held ticket. Unless <paramref name="sure"/>, the justice rule asked at
        /// purchase is asked again: a warrant, bail or court date can come within the ticket's days.</summary>
        public bool Depart(out string why, bool sure = false, bool atGate = false)
        {
            why = null;
            Trip trip = TravelState.HasTicket ? TravelCatalogue.TripById(TravelState.TicketId) : null;
            if (trip == null || TravelState.Away)
            {
                why = TravelText.T("reallife_travel_depart_no_ticket");
                return false;
            }
            if (GoingPublic.ClockShared)
            {
                why = TravelText.T("reallife_gp_travel_depart");   // days away cannot pass for one player of a Going Public session
                return false;
            }
            if (!Settings.Holidays)
            {
                why = TravelText.T("reallife_travel_agent_off");   // a held ticket is kept: it is handed back or expires with its refund
                return false;
            }
            if (!sure && !TravelBridges.Justice.MayLeaveTown(trip.Days, out string reasonKey))
            {
                why = TravelText.T(reasonKey ?? "reallife_travel_agent_may_not_leave");
                return false;
            }
            HotelSite cottages = CottagesUsable ? _director.Hotels.ById(TravelCatalogue.HamptonsSlot) : null;
            if (trip.Kind == TripKind.Real && cottages != null)
            {
                return DepartForHamptons(trip, cottages, out why);
            }
            if (!sure && !atGate && Gated(trip))
            {
                // A trip that leaves from the airport or the harbour begins there, by the check-in at its door.
                why = TravelText.T(TravelState.HasFlight ? "reallife_travel_depart_at_gate" : "reallife_travel_depart_no_flight",
                    "trip", TravelText.T(trip.NameKey), "gate", TravelText.T(Terminals.NameKeyOf(trip.Gate)), "ring", TravelText.Ring());
                return false;
            }
            if (!_director.CanSeclude(out TestRefusal refusal))
            {
                why = TravelText.T(refusal == TestRefusal.Indoors ? "reallife_travel_depart_indoors" : "reallife_travel_depart_busy");
                return false;
            }
            // Now and then a trip falls through at the gate: what insurance is for.
            if (!sure && Random.value < TravelCatalogue.CancelChance)
            {
                string reason = TravelText.T(TravelText.Pick(TravelCatalogue.Cancellations));
                bool insured = TravelState.TicketInsured;
                int refund = CancelTicket(TravelCatalogue.UninsuredRefund);
                _cancelLine = reason + " " + TravelText.T(insured ? "reallife_travel_cancel_insured" : "reallife_travel_cancel_uninsured", "amount", TravelText.Money(refund));
                _director.Seclude(true);
                ShowCancel(trip);
                return true;
            }
            TravelState.Away = true;
            if (atGate)
            {
                TravelState.FlightStage = FlightRules.StageCheckedIn;   // checked in: nothing more is sent, and no flight is missed
            }
            TravelState.AwayStep = 0;
            TravelState.AwayStartDay = TimeHelper.CurrentDay;
            TravelState.AwayMoneyAtStart = WholeMoney.Round(SaveGameManager.Current.Money);   // saturating: a purse past an int is not a cast (Core/WholeMoney)
            TravelState.AwaySpent = TravelState.AwayRelaxed = TravelState.AwaySouvenirs = 0;
            _director.Seclude(true);
            if (Settings.HolidayRest)
            {
                TravelEffects.RestNeeds();   // the holiday begins rested, washed and fed
            }
            _director.Log("Travel: set off on " + trip.Id + " (" + trip.Days + " days)" + (atGate ? " from the " + trip.Gate + ", checked in" : "") + ".");
            ShowStep();
            return true;
        }

        // The real one: the room at the cottages is theirs from tonight, and they go there themselves.
        private bool DepartForHamptons(Trip trip, HotelSite cottages, out string why)
        {
            why = null;
            if (TravelState.HasRoom)
            {
                why = TravelText.T("reallife_travel_depart_has_room");
                return false;
            }
            RoomType room = TravelCatalogue.Rooms(HotelTier.Cottage)[TravelState.TicketFirst ? 1 : 0];
            _director.Stay.BookPackage(cottages, room, trip.Days);
            _director.Mark(cottages, 60f * 30f);
            bool rode = TravelState.TicketCoach && TravelBridges.Transport.RideCoachToHamptons();
            // The ticket becomes the stay: who came along and what was paid are kept until the weekend is over.
            TravelState.TicketDay = TimeHelper.CurrentDay;
            TravelText.Toast(NotificationType.Success, TravelText.T(rode ? "reallife_travel_hamptons_coach" : "reallife_travel_hamptons_go", "hotel", cottages.Name,
                "day", TravelEffects.DayName(TravelState.CheckoutDay)), 14f);
            _director.Log("Travel: the Hamptons weekend began; the cottages are booked for " + trip.Days + " night(s).");
            return true;
        }

        /// <summary>The cottage room was given up: with a night slept there it was a holiday.</summary>
        public void WeekendOver(int nightsSlept)
        {
            Trip trip = TravelCatalogue.TripById("hamptons");
            if (TravelState.TicketId != trip.Id)
            {
                return;
            }
            if (nightsSlept > 0)
            {
                int hours = 36 + 12 * nightsSlept + (TravelState.TicketFirst ? 12 : 0);
                TakeBreak(nightsSlept, hours, false);
                TravelState.AddPast(trip.Id, TravelState.TicketDay, trip.Days);
                TravelText.Toast(NotificationType.Success, TravelText.T(trip.ReturnKey), 12f);
            }
            else
            {
                int back = TravelState.TicketInsured ? Mathf.RoundToInt(TravelState.TicketPaid * 0.5f) : 0;
                TravelEffects.Settle(back, "reallife_transaction_holiday_refund");
                TravelText.Toast(NotificationType.Warning,
                    TravelText.T(back > 0 ? "reallife_travel_hamptons_missed_insured" : "reallife_travel_hamptons_missed", "amount", TravelText.Money(back)), 12f);
            }
            TravelState.ClearTicket();
        }

        /// <summary>Once a game day: the ticket's date, the trade fair's invitation, and how long it has been since a break.</summary>
        public void DayTick(int day)
        {
            if (TravelState.HasTicket && !TravelState.Away && !TravelState.Package
                && day > FlightRules.ExpiryDay(TravelState.TicketDay, TravelState.FlightDay, TravelCatalogue.TicketDays))
            {
                Trip expired = TravelCatalogue.TripById(TravelState.TicketId);
                int refund = CancelTicket(TravelCatalogue.ExpiredRefund);
                TravelText.Toast(NotificationType.Warning, TravelText.T("reallife_travel_ticket_expired", "trip", TravelText.T(expired.NameKey), "amount", TravelText.Money(refund)), 12f);
            }
            if (TravelState.FairOpen && day - TravelState.FairDay > 5)
            {
                TravelState.FairOpen = false;
            }
            if (Settings.Holidays && Settings.TravelExtras && !TravelState.FairOpen && !TravelState.HasTicket && day - TravelState.FairDay >= TravelCatalogue.TradeFairEveryDays
                && day >= 10 && OwnsBusiness())
            {
                TravelState.FairOpen = true;
                TravelState.FairDay = day;
                TravelText.Toast(NotificationType.Info, TravelText.T("reallife_travel_fair_invite"), 12f);
            }
            if (TravelState.StreakDay != day)
            {
                TravelState.StreakDay = day;
                // Only a day with work counts towards the grind: a business to run, or a shift worked today or the day before (its day is saved with the jobs, so another save
                // or a restart does not change it, and a shift worked long ago counts for nothing).
                if (!TravelState.Away && (OwnsBusiness() || (JobState.Loaded && JobState.WorkedWithin(day, TravelCatalogue.WorkedDays))))
                {
                    TravelState.Streak++;
                }
            }
            if (!Settings.Holidays)
            {
                return;
            }
            int level = TravelBridges.Home.HighStressDays;
            if (level < 0)
            {
                level = TravelState.Streak;
            }
            if (level >= TravelCatalogue.BurnoutWarnDays && !TravelState.Warned)
            {
                TravelState.Warned = true;
                string nudge = TravelText.Pick(TravelCatalogue.BurnoutNudges);
                if (PhoneContacts.Friend != null)
                {
                    PhoneContacts.Friend.SendMessage(new TextMessage(nudge, null, false, true), notify: true, sendNotificationInstantly: true);
                }
                else
                {
                    TravelText.Toast(NotificationType.Info, TravelText.T(nudge), 10f);
                }
            }
            if (level >= TravelCatalogue.BurnoutDays && !TravelState.BurntOut)
            {
                TravelState.BurntOut = true;
                TravelText.Toast(NotificationType.Warning, TravelText.T("reallife_travel_burnout_doctor"), 12f);
            }
            if (level < TravelCatalogue.BurnoutWarnDays && (TravelState.BurntOut || TravelState.Warned))
            {
                TravelState.BurntOut = false;
                TravelState.Warned = false;
                ModState.RemoveModifier(TravelEffects.Burnout);
            }
        }

        /// <summary>Once an hour: burnt out, work weighs a little more until a break is taken (a mild mood, kept topped up).</summary>
        public void HourTick()
        {
            if (TravelState.BurntOut && Settings.Holidays && !TravelState.Away)
            {
                ModState.AddModifier(TravelEffects.Burnout, 6);
            }
        }

        private static bool OwnsBusiness()
        {
            List<BuildingRegistration> all = SaveGameManager.Current.BuildingRegistrations;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                if (all[i] != null && GoingPublic.Mine(all[i]) && all[i].businessTypeName != EmptyType && !string.IsNullOrEmpty(all[i].BusinessName))
                {
                    return true;
                }
            }
            return false;
        }
    }
}

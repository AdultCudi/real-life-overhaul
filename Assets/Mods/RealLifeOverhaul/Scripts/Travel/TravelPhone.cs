using System;
using System.Text;
using BAModAPI;
using Dialogs;
using Entities;
using Localizor;
using UI.Smartphone.Apps.Contacts;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>Travel's phone contacts: Trips, and the agency once one has been visited or if the city has none.</summary>
    public static class TravelPhone
    {
        public const string TripsId = "reallife-trips";
        public const string AgentId = "reallife-travel";

        /// <summary>The travel agent's contact once it is registered this session, who texts the flight's messages; null before the first visit to an agency.</summary>
        public static Contact Agent { get; private set; }

        /// <summary>Whether there is a contact to ring about a ticket. With phone contacts off, or no agency visited yet, the only way to move or choose a flight is the agency's door.</summary>
        public static bool CanRing => Agent != null && Settings.PhoneContacts && Settings.Holidays;

        public static void Setup()
        {
            Agent = null;   // found again below: another save has its own contacts
            if (!Settings.PhoneContacts || (!Settings.Hotels && !Settings.Holidays))
            {
                return;
            }
            TravelDirector director = TravelDirector.Instance;
            try
            {
                ContactPictures.Add(TripsId);
                Register(TripsId, "reallife_contact_trips_desc", "reallife_trips_calldialogtype", () => new TripsDialog(), "reallife_text_trips_welcome");
                bool noAgency = director != null && director.Holidays.AgencyCount == 0;
                if (Settings.Holidays && (TravelState.AgencyVisited || noAgency))
                {
                    ContactPictures.Add(AgentId);
                    TravelAgentDialog.Host = director != null ? director.Holidays : null;
                    Agent = Register(AgentId, "reallife_contact_travel_desc", "reallife_travelagent_calldialogtype", () => new TravelAgentDialog(), "reallife_text_travel_welcome");
                }
            }
            catch (Exception e)
            {
                TravelDirector.Logger?.Error(e);
                TravelDirector.Logger?.Warn("Travel: the phone contacts could not be added; hotels and agencies still work at their doors.");
            }
        }

        private static Contact Register(string id, string descriptionKey, string dialogTypeName, Func<Dialog> dialog, string welcomeKey)
        {
            Contact contact = Contact.GetContact(id, ContactCategoryName.General, descriptionKey, null, false, true);
            var dialogType = (CallDialogType)ModEnumHash.GetSafeHash(dialogTypeName);
            contact.callDialogTypeOverride = dialogType;   // the game does not save it: set on every load
            CallDialogFactory.RegisterDialog(dialogType, Guard.Maker(dialog));
            if (contact.messagesQueue == null || contact.messagesQueue.Count == 0)
            {
                contact.SendMessage(new TextMessage(welcomeKey), notify: false);
            }
            return contact;
        }
    }

    /// <summary>The Trips page: what is booked now, past trips and loyalty, the way to the nearest hotel, a ticket used.</summary>
    public sealed class TripsDialog : Dialog
    {
        public TripsDialog()
        {
            npcNameKey = TravelPhone.TripsId;
            DialogController.current.ShowEntry(Guard.Entry(Now()));
        }

        private static DialogEntry Say(string text)
        {
            return PhoneContacts.Closing("reallife_travel_say", new { text });
        }

        private static DialogEntry Now()
        {
            var text = new StringBuilder(400);
            if (TravelState.HasRoom)
            {
                HotelSlot hotel = TravelCatalogue.Hotel(TravelState.HotelId);
                RoomType room = TravelCatalogue.Room(TravelState.RoomId);
                text.Append(TravelText.T("reallife_travel_trips_room", "hotel", TravelText.T(hotel.NameKey), "room", TravelText.T(room.NameKey),
                    "nights", TravelText.Number(HotelStay.NightsLeft()), "day", TravelEffects.DayName(TravelState.CheckoutDay)).Replace("{time}", TravelText.Hour(HotelStay.CheckoutHour)));
                if (TravelState.Owed > 0)
                {
                    text.Append(' ').Append(TravelText.T("reallife_travel_trips_owed", "amount", TravelText.Money(TravelState.Owed)));
                }
            }
            else
            {
                text.Append(TravelText.T("reallife_travel_trips_no_room"));
            }
            text.Append(' ');
            Trip trip = TravelState.HasTicket ? TravelCatalogue.TripById(TravelState.TicketId) : null;
            TravelDirector flights = TravelDirector.Instance;
            bool gated = trip != null && flights != null && !TravelState.Away && flights.Holidays.Gated(trip);   // it leaves from the airport or the harbour, not from where the player stands
            bool usable = trip != null && !TravelState.Away && !TravelState.Package && Settings.Holidays && !gated;   // Depart refuses with trips off: a held ticket is only handed back
            bool way = gated && TravelState.HasFlight && !TravelState.FlightMissed;
            if (trip != null)
            {
                int left = Mathf.Max(FlightRules.ExpiryDay(TravelState.TicketDay, TravelState.FlightDay, TravelCatalogue.TicketDays) - TimeHelper.CurrentDay, 0);
                text.Append(TravelState.Package
                    ? TravelText.T("reallife_travel_trips_weekend")
                    : TravelText.T("reallife_travel_trips_ticket", "trip", TravelText.T(trip.NameKey), "days", TravelText.Number(left)));
                if (gated)
                {
                    text.Append(' ').Append(FlightLine(trip));
                }
                if (TravelState.CompanionName != null)
                {
                    text.Append(' ').Append(TravelText.T(Holidays.SideKey(), "name", TravelState.CompanionName));
                }
            }
            else
            {
                text.Append(TravelText.T(TravelState.FairOpen ? "reallife_travel_trips_fair" : "reallife_travel_trips_no_ticket"));
            }
            if (TravelState.BurntOut)
            {
                text.Append(' ').Append(TravelText.T("reallife_travel_trips_burnout"));
            }
            var entry = new DialogEntry
            {
                messageData = "reallife_travel_say".Localize(new { text = text.ToString() }),
                OnCancel = PhoneContacts.HangUp
            };
            if (usable)
            {
                entry.ConfirmTextOverride = "reallife_travel_agent_go_now".Localize();
                entry.OnConfirm = () =>
                {
                    TravelDirector.Instance?.Holidays.DepartSoon();
                    return Say(TravelText.T("reallife_travel_agent_going"));
                };
                entry.SecondOptionTextOverride = "reallife_travel_trips_more";
                entry.OnSecondOption = Record;
            }
            else if (way)
            {
                entry.ConfirmTextOverride = "reallife_travel_trips_gate_way".Localize();
                entry.OnConfirm = () => Say(flights.PointToGate());
                entry.SecondOptionTextOverride = "reallife_travel_trips_more";
                entry.OnSecondOption = Record;
            }
            else
            {
                entry.ConfirmTextOverride = "reallife_travel_trips_more".Localize();
                entry.OnConfirm = Record;
                entry.SecondOptionTextOverride = "reallife_travel_trips_nearest";
                entry.OnSecondOption = Nearest;
            }
            return entry;
        }

        // The flight on the held ticket, or the word that it needs one.
        private static string FlightLine(Trip trip)
        {
            string gate = TravelText.T(Terminals.NameKeyOf(trip.Gate));
            if (!TravelState.HasFlight)
            {
                return TravelText.T("reallife_travel_trips_flight_none", "gate", gate, "ring", TravelText.Ring());
            }
            int flight = Holidays.FlightAbs;
            string when = TravelText.When(TravelState.FlightDay, TravelState.FlightMinute);
            return TravelState.FlightMissed
                ? TravelText.T("reallife_travel_trips_flight_missed", "when", when, "gate", gate, "ring", TravelText.Ring())
                : TravelText.T("reallife_travel_trips_flight", "when", when, "gate", gate, "open", TravelText.Clock(FlightRules.OpensAt(flight)),
                    "close", TravelText.Clock(FlightRules.ClosesAt(flight)));
        }

        // Past trips, newest first, and the loyalty card.
        private static DialogEntry Record()
        {
            var text = new StringBuilder(500);
            if (TravelState.Past.Count == 0)
            {
                text.Append(TravelText.T("reallife_travel_trips_past_none"));
            }
            else
            {
                text.Append(TravelText.T("reallife_travel_trips_past", "count", TravelText.Number(TravelState.TripsTaken)));
                for (int i = TravelState.Past.Count - 1; i >= 0 && i >= TravelState.Past.Count - 6; i--)
                {
                    string[] parts = TravelState.Past[i].Split(':');
                    Trip trip = parts.Length == 3 ? TravelCatalogue.TripById(parts[0]) : null;
                    if (trip != null)
                    {
                        text.Append(' ').Append(TravelText.T("reallife_travel_trips_past_line", "trip", TravelText.T(trip.NameKey), "day", parts[1], "days", parts[2]));
                    }
                }
            }
            text.Append(' ').Append(TravelText.T("reallife_travel_trips_loyalty", "stamps", TravelText.Number(TravelState.Stamps),
                "need", TravelText.Number(TravelCatalogue.StampsForFreeNight), "free", TravelText.Number(TravelState.FreeNights), "nights", TravelText.Number(TravelState.NightsEver)));
            if (TravelState.Souvenirs > 0)
            {
                text.Append(' ').Append(TravelText.T("reallife_travel_trips_souvenirs", "count", TravelText.Number(TravelState.Souvenirs)));
            }
            text.Append(' ').Append(TravelText.T(TravelState.Suitcase ? "reallife_travel_trips_suitcase" : "reallife_travel_trips_no_suitcase"));
            return new DialogEntry
            {
                messageData = "reallife_travel_say".Localize(new { text = text.ToString() }),
                ConfirmTextOverride = "reallife_travel_trips_nearest".Localize(),
                OnConfirm = Nearest,
                SecondOptionTextOverride = "reallife_travel_trips_back",
                OnSecondOption = Now,
                OnCancel = PhoneContacts.HangUp
            };
        }

        // The player's own hotel if they have a room, else the nearest.
        private static DialogEntry Nearest()
        {
            TravelDirector director = TravelDirector.Instance;
            return Say(director != null ? director.PointToHotel() : TravelText.T("reallife_travel_trips_no_hotel"));
        }
    }
}

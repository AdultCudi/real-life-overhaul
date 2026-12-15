using System;
using Dialogs;
using Entities;
using Localizor;
using RealLifeOverhaul.GameUi;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>How a flight is being picked: for a new ticket, to move a held flight, or to give a held ticket its first flight.</summary>
    public enum FlightMode { Book, Change, Choose }

    /// <summary>
    /// The travel agent's pages for flights: the day, the hour, the confirmation, and the held ticket's own page (change the flight,
    /// choose one, hand it back). All of it is the game's dialogue, the same entries on both interfaces. A page is built when it is
    /// shown, a few strings; nothing runs between.
    /// </summary>
    public sealed partial class TravelAgentDialog
    {
        private static readonly int[] DayList = new int[FlightRules.DayChoices.Length];
        private static readonly int[] TimeList = new int[8];

        /// <summary>What the pages carry from one to the next: the trip and how it was bought.</summary>
        private sealed class FlightPick
        {
            public readonly Trip Trip;
            public readonly bool First;
            public readonly TravelCompanion? Companion;
            public readonly bool Insured;
            public readonly FlightMode Mode;

            public FlightPick(Trip trip, bool first, TravelCompanion? companion, bool insured, FlightMode mode)
            {
                Trip = trip;
                First = first;
                Companion = companion;
                Insured = insured;
                Mode = mode;
            }
        }

        private static string GateName(Trip trip) => TravelText.T(Terminals.NameKeyOf(trip.Gate));

        // What a gated trip costs on the cheapest of the days that can be booked: its fare follows the season of the day it flies, so before a day is
        // picked the agent quotes this and says so. With no day left to book it is today's price.
        private static int LowestFare(Trip trip, bool first, TravelCompanion? companion, bool insured)
        {
            int count = FlightRules.Days(TimeHelper.CurrentDay, Holidays.MinuteOfDay, trip.Departures, DayList);
            int best = count > 0 ? int.MaxValue : Host.Price(trip, first, companion, insured, true);
            for (int i = 0; i < count; i++)
            {
                best = Mathf.Min(best, Host.Price(trip, DayList[i], first, companion, insured, true));
            }
            return best;
        }

        // The season of a day in the agent's words, as the trips' own pitch has it.
        private static string SeasonWords(Trip trip, int day)
        {
            TravelSeason season = TravelCatalogue.Season(day);
            return season == trip.Peak ? " " + TravelText.T("reallife_travel_flight_peak") : season == trip.Low ? " " + TravelText.T("reallife_travel_flight_low") : string.Empty;
        }

        // The day page: one day at a time with the fare of that day (or the fee to move to it), "That day" goes on, "Another day" cycles.
        private static DialogEntry DayPage(FlightPick pick, int index)
        {
            Trip trip = pick.Trip;
            int count = FlightRules.Days(TimeHelper.CurrentDay, Holidays.MinuteOfDay, trip.Departures, DayList);
            if (count == 0)
            {
                return Say(TravelText.T("reallife_travel_flight_none_left"));
            }
            index = ((index % count) + count) % count;
            int day = DayList[index];
            string line;
            if (pick.Mode == FlightMode.Book)
            {
                int price = Host.Price(trip, day, pick.First, pick.Companion, pick.Insured, true);
                line = TravelText.T("reallife_travel_flight_day_book", "day", TravelText.DayLabel(day), "trip", TravelText.T(trip.NameKey), "price", TravelText.Money(price)) + SeasonWords(trip, day);
            }
            else if (pick.Mode == FlightMode.Change)
            {
                int fee = Host.ChangeQuote(day, 0, out _);
                line = TravelText.T(fee > 0 ? "reallife_travel_flight_day_change" : "reallife_travel_flight_day_change_free", "day", TravelText.DayLabel(day), "trip", TravelText.T(trip.NameKey),
                    "fee", TravelText.Money(fee)) + SeasonWords(trip, day);
            }
            else
            {
                int rise = Host.ChooseQuote(day);
                string key = rise > 0 ? "reallife_travel_flight_day_choose_rise" : "reallife_travel_flight_day_choose";
                line = TravelText.T(key, "day", TravelText.DayLabel(day), "trip", TravelText.T(trip.NameKey), "fee", TravelText.Money(rise)) + (rise > 0 ? SeasonWords(trip, day) : string.Empty);
            }
            line += Host.PlansWarning(day, trip.Days);   // the days the trip would keep the player away, against the family's dated promises
            return new DialogEntry
            {
                messageData = "reallife_travel_say".Localize(new { text = line }),
                ConfirmTextOverride = "reallife_travel_agent_that_day".Localize(),
                OnConfirm = () => TimePage(pick, day, index, 0),
                SecondOptionTextOverride = "reallife_travel_agent_other_day",
                OnSecondOption = () => DayPage(pick, index + 1),
                OnCancel = Leave
            };
        }

        // The hour page: that day's flights one at a time with the gate and when check-in opens and closes; "Another time" cycles, and past the last it is the next day.
        private static DialogEntry TimePage(FlightPick pick, int day, int dayIndex, int index)
        {
            Trip trip = pick.Trip;
            int count = FlightRules.Flights(day, TimeHelper.CurrentDay, Holidays.MinuteOfDay, trip.Departures, TimeList);
            if (count == 0)
            {
                return DayPage(pick, dayIndex + 1);   // the clock moved on and that day has none left
            }
            index = ((index % count) + count) % count;
            int minute = TimeList[index];
            int flight = FlightRules.Abs(day, minute);
            string line = TravelText.T("reallife_travel_flight_time", "trip", TravelText.T(trip.NameKey), "when", TravelText.When(day, minute), "gate", GateName(trip),
                "open", TravelText.Clock(FlightRules.OpensAt(flight)), "close", TravelText.Clock(FlightRules.ClosesAt(flight)));
            bool last = index + 1 >= count;
            var entry = new DialogEntry
            {
                messageData = "reallife_travel_say".Localize(new { text = line }),
                SecondOptionTextOverride = last ? "reallife_travel_agent_other_day" : "reallife_travel_agent_other_time",
                OnSecondOption = () => last ? DayPage(pick, dayIndex + 1) : TimePage(pick, day, dayIndex, index + 1),
                OnCancel = Leave
            };
            if (pick.Mode == FlightMode.Book)
            {
                int price = Host.Price(trip, day, pick.First, pick.Companion, pick.Insured, true);
                entry.ConfirmTextOverride = "reallife_travel_agent_book".Localize(new { price = TravelText.Money(price) });
                entry.OnConfirm = () => BookFlight(pick, day, minute);
                return entry.Pays(DialogButton.Confirm, "reallife_ui_dialog_cost_now", "amount", TravelText.Money(price));
            }
            if (pick.Mode == FlightMode.Change)
            {
                int fee = Host.ChangeQuote(day, minute, out _);
                entry.OnConfirm = () => ChangeTo(trip, day, minute);
                if (fee <= 0)
                {
                    entry.ConfirmTextOverride = "reallife_travel_agent_change_free".Localize();
                    return entry;
                }
                entry.ConfirmTextOverride = "reallife_travel_agent_change_for".Localize(new { price = TravelText.Money(fee) });
                return entry.Pays(DialogButton.Confirm, "reallife_ui_dialog_cost_now", "amount", TravelText.Money(fee));
            }
            entry.OnConfirm = () => ChooseThis(trip, day, minute);
            int dearer = Host.ChooseQuote(day);
            if (dearer <= 0)
            {
                entry.ConfirmTextOverride = "reallife_travel_agent_that_one".Localize();
                return entry;
            }
            entry.ConfirmTextOverride = "reallife_travel_agent_choose_for".Localize(new { price = TravelText.Money(dearer) });
            return entry.Pays(DialogButton.Confirm, "reallife_ui_dialog_cost_now", "amount", TravelText.Money(dearer));
        }

        private static DialogEntry BookFlight(FlightPick pick, int day, int minute)
        {
            Trip trip = pick.Trip;
            if (!Host.Buy(trip, pick.First, pick.Companion, pick.Insured, out string failKey, day, minute))
            {
                return Say(TravelText.T(failKey ?? "reallife_travel_agent_off"));
            }
            return Booked(trip, "reallife_travel_agent_booked_flight");
        }

        private static DialogEntry ChangeTo(Trip trip, int day, int minute)
        {
            int fee = Host.ChangeQuote(day, minute, out _);
            if (!Host.ChangeFlight(day, minute, out string failKey))
            {
                return Say(TravelText.T(failKey ?? "reallife_travel_agent_off"));
            }
            return Booked(trip, fee > 0 ? "reallife_travel_agent_changed" : "reallife_travel_agent_changed_free");
        }

        private static DialogEntry ChooseThis(Trip trip, int day, int minute)
        {
            if (!Host.ChooseFlight(day, minute, out string failKey))
            {
                return Say(TravelText.T(failKey ?? "reallife_travel_agent_off"));
            }
            return Booked(trip, "reallife_travel_agent_chosen");
        }

        // The confirmation: the day, the hour, the gate, when check-in opens and closes, and that a message comes when it is time.
        private static DialogEntry Booked(Trip trip, string key)
        {
            int flight = Holidays.FlightAbs;
            string text = TravelText.T(key, "trip", TravelText.T(trip.NameKey), "when", TravelText.When(TravelState.FlightDay, TravelState.FlightMinute), "gate", GateName(trip),
                "open", TravelText.Clock(FlightRules.OpensAt(flight)), "close", TravelText.Clock(FlightRules.ClosesAt(flight)));
            return new DialogEntry
            {
                messageData = "reallife_travel_say".Localize(new { text }),
                ConfirmTextOverride = "reallife_travel_trips_gate_way".Localize(),
                OnConfirm = () => Say(TravelDirector.Instance != null ? TravelDirector.Instance.PointToGate() : TravelText.T("reallife_travel_gate_unknown")),
                OnCancel = Leave
            };
        }

        // A held ticket that leaves from a gate: its flight, a missed one, or the want of one.
        private static DialogEntry GateTicket(Trip trip)
        {
            int left = Mathf.Max(FlightRules.ExpiryDay(TravelState.TicketDay, TravelState.FlightDay, TravelCatalogue.TicketDays) - TimeHelper.CurrentDay, 0);
            int refund = Mathf.RoundToInt(TravelState.TicketPaid * (TravelState.TicketInsured ? 1f : TravelCatalogue.ExpiredRefund));
            string name = TravelText.T(trip.NameKey), gate = GateName(trip);
            string text;
            FlightMode mode = FlightMode.Change;
            if (!TravelState.HasFlight)
            {
                mode = FlightMode.Choose;
                text = TravelText.T("reallife_travel_agent_ticket_choose", "trip", name, "gate", gate, "days", TravelText.Number(left));
            }
            else
            {
                int flight = Holidays.FlightAbs;
                string when = TravelText.When(TravelState.FlightDay, TravelState.FlightMinute);
                if (TravelState.FlightMissed)
                {
                    int fee = FlightRules.ChangeFee(TravelState.TicketPaid, TravelState.TicketInsured, false, 0);
                    text = TravelText.T("reallife_travel_agent_ticket_missed", "trip", name, "when", when, "fee", TravelText.Money(fee), "days", TravelText.Number(left));
                }
                else
                {
                    text = TravelText.T("reallife_travel_agent_ticket_flight", "trip", name, "when", when, "gate", gate, "open", TravelText.Clock(FlightRules.OpensAt(flight)),
                        "close", TravelText.Clock(FlightRules.ClosesAt(flight)));
                    text += " " + TravelText.T("reallife_travel_agent_ticket_back", "amount", TravelText.Money(refund));
                }
            }
            var pick = new FlightPick(trip, TravelState.TicketFirst, null, TravelState.TicketInsured, mode);
            return new DialogEntry
            {
                messageData = "reallife_travel_say".Localize(new { text }),
                ConfirmTextOverride = (mode == FlightMode.Choose ? "reallife_travel_agent_choose" : "reallife_travel_agent_change").Localize(),
                OnConfirm = () => DayPage(pick, 0),
                SecondOptionTextOverride = "reallife_travel_agent_hand_back",
                OnSecondOption = () =>
                {
                    int back = Host.CancelTicket(TravelCatalogue.ExpiredRefund);
                    return Say(TravelText.T("reallife_travel_agent_handed_back", "amount", TravelText.Money(back)));
                },
                OnCancel = Leave
            };
        }
    }
}

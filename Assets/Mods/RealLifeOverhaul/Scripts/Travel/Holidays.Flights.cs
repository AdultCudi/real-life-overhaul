using System;
using System.Collections;
using System.Collections.Generic;
using BigAmbitions.DayNightCycle;
using Entities;
using Helpers;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// Flights: a trip is booked for a day and an hour, the player is told when to go, and the trip begins at the airport's or the
    /// harbour's door by the check-in there. The rules are <see cref="FlightRules"/>'s; this is what the game is told and asked.
    /// Idle cost: with no flight held <see cref="FlightTick"/> is one comparison; with one it is a few integer operations four
    /// times a second. Messages are sent once each (<see cref="TravelState.FlightStage"/>), never per frame.
    /// </summary>
    public sealed partial class Holidays
    {
        public const float MarkSeconds = 600f;            // real seconds a marker asked for ("Show me the way") stays
        private readonly List<string> _fareKids = new List<string>(4);

        // The four ways each stage's message is told, whole keys: one is picked by the flight itself.
        private static readonly string[] HeadKeys =
        {
            "reallife_travel_flight_head_1", "reallife_travel_flight_head_2", "reallife_travel_flight_head_3", "reallife_travel_flight_head_4"
        };

        private static readonly string[] LastKeys =
        {
            "reallife_travel_flight_last_1", "reallife_travel_flight_last_2", "reallife_travel_flight_last_3", "reallife_travel_flight_last_4"
        };

        private static readonly string[] MissedKeys =
        {
            "reallife_travel_flight_missed_1", "reallife_travel_flight_missed_2", "reallife_travel_flight_missed_3", "reallife_travel_flight_missed_4"
        };

        /// <summary>Whether flights run: trips and the option are on and the clock is the player's own (a shared clock lets no days pass).</summary>
        public bool FlightsLive => Settings.Holidays && Settings.HolidayFlights && !GoingPublic.ClockShared;

        /// <summary>Whether this trip leaves from a gate now: flights run and the game's airport or harbour was found. Else it sets off from wherever the player stands.</summary>
        public bool Gated(Trip trip) => trip != null && trip.Gate != TripGate.None && FlightsLive && Terminals.Of(trip.Gate) != null;

        public static int MinuteOfDay => (int)GameCalendar.Clock % FlightRules.DayMinutes;

        public static int FlightAbs => FlightRules.Abs(TravelState.FlightDay, TravelState.FlightMinute);

        /// <summary>True from the check-in until the trip ends: the trip began at its gate and the player has not moved.</summary>
        private static bool AtGate(Trip trip) => trip.Gate != TripGate.None && TravelState.FlightStage == FlightRules.StageCheckedIn;

        /// <summary>Game minutes between now and the flight for a trip checked in at its gate; 0 when it leaves now or has left.</summary>
        private int BoardingWait()
        {
            Trip trip = TravelState.HasTicket ? TravelCatalogue.TripById(TravelState.TicketId) : null;
            return trip != null && TravelState.HasFlight && AtGate(trip) ? Mathf.Max(FlightAbs - (int)GameCalendar.Clock, 0) : 0;
        }

        // The wait for boarding: the game's time machine takes the clock to the flight's minute, then the trip's first day.
        private IEnumerator BoardRoutine()
        {
            _skipping = true;
            var goal = new Timestamp(TravelState.FlightDay, TravelState.FlightMinute / 60, TravelState.FlightMinute % 60);
            yield return _director.Skip(goal, "reallife_travel_tm_flight", true);
            _skipping = false;
            if (!TravelState.Away)
            {
                yield break;   // cut short meanwhile
            }
            TravelState.AwayStep = 1;
            ShowStep();
        }

        /// <summary>Puts a flight on the ticket just made or moved: the head message is not sent for a booking made inside its window.</summary>
        private static void PutFlight(int day, int minute)
        {
            TravelState.FlightDay = day;
            TravelState.FlightMinute = minute;
            TravelState.FlightMissed = false;
            TravelState.FlightChanges = 0;
            TravelState.FlightStage = FlightRules.StageAtBooking(FlightRules.Abs(day, minute), (int)GameCalendar.Clock);
        }

        /// <summary>What the held ticket costs for a flight on that day, with the people on it, at today's prices.</summary>
        public int TicketFare(int day)
        {
            Trip trip = TravelState.HasTicket ? TravelCatalogue.TripById(TravelState.TicketId) : null;
            if (trip == null)
            {
                return 0;
            }
            bool family = TravelState.CompanionId == FamilyId;
            int adults = family ? TravelState.KinAdults : TravelState.CompanionId != null ? 1 : 0;
            int kids = family ? TravelState.KidList(_fareKids) : 0;
            return TravelCatalogue.TripPrice(trip, day, TravelState.TicketFirst, adults, kids, TravelState.TicketInsured, 0);
        }

        /// <summary>What moving the held flight to another costs: the fee, and the rise in the fare inside it.</summary>
        public int ChangeQuote(int day, int minute, out int rise)
        {
            rise = FlightRules.FareRise(TicketFare(day), TicketFare(TravelState.FlightDay));
            bool early = FlightRules.ChangeIsEarly(FlightAbs, (int)GameCalendar.Clock, TravelState.FlightMissed);
            return FlightRules.ChangeFee(TravelState.TicketPaid, TravelState.TicketInsured, early, rise);
        }

        /// <summary>
        /// What giving a ticket with no flight one on that day costs: the rise in the fare from the day the ticket was bought for to the flight's day
        /// (the fare is that of the season of the day), at today's prices, and nothing when the new day's fare is the same or lower: a fall is never refunded.
        /// </summary>
        public int ChooseQuote(int day)
        {
            return TravelState.TicketDay > 0 ? FlightRules.FareRise(TicketFare(day), TicketFare(TravelState.TicketDay)) : 0;
        }

        /// <summary>A ticket with no flight (bought before flights, or with them off) is given one, once, for the rise in the fare if its day is dearer.</summary>
        public bool ChooseFlight(int day, int minute, out string failKey)
        {
            failKey = null;
            Trip trip = TravelState.HasTicket ? TravelCatalogue.TripById(TravelState.TicketId) : null;
            if (trip == null || TravelState.HasFlight || TravelState.Away || !Gated(trip) || !FlightRules.Bookable(day, minute, TimeHelper.CurrentDay, MinuteOfDay))
            {
                failKey = "reallife_travel_flight_gone";
                return false;
            }
            int rise = ChooseQuote(day);
            if (rise > 0 && !TravelEffects.Pay(rise, "reallife_transaction_holiday_change"))
            {
                failKey = "reallife_travel_agent_no_money";
                return false;
            }
            TravelState.TicketPaid += rise;   // the fare is now the dearer one: it is what a refund is a share of
            PutFlight(day, minute);
            _director.Log("Travel: a flight was chosen for " + trip.Id + " on day " + day + " at " + TravelText.Clock(minute) + " (fare rise " + rise + ").");
            return true;
        }

        /// <summary>Moves the held flight for its fee. False, with the text to say, when it cannot be.</summary>
        public bool ChangeFlight(int day, int minute, out string failKey)
        {
            failKey = null;
            Trip trip = TravelState.HasTicket ? TravelCatalogue.TripById(TravelState.TicketId) : null;
            if (trip == null || !TravelState.HasFlight || TravelState.Away || !Gated(trip) || !FlightRules.Bookable(day, minute, TimeHelper.CurrentDay, MinuteOfDay))
            {
                failKey = "reallife_travel_flight_gone";
                return false;
            }
            int fee = ChangeQuote(day, minute, out int rise);
            if (!TravelEffects.Pay(fee, "reallife_transaction_holiday_change"))
            {
                failKey = "reallife_travel_agent_no_money";
                return false;
            }
            int changes = TravelState.FlightChanges + 1;
            TravelState.TicketPaid += rise;   // the fare is now the dearer one: it is what a refund is a share of
            PutFlight(day, minute);
            TravelState.FlightChanges = changes;
            _director.Log("Travel: the flight for " + trip.Id + " was moved to day " + day + " at " + TravelText.Clock(minute) + " for " + fee + " (fare rise " + rise + ").");
            return true;
        }

        /// <summary>Four times a second: the message of the stage the clock has reached, once. With no flight held, one comparison.</summary>
        public void FlightTick()
        {
            if (TravelState.FlightDay <= 0 || TravelState.Away || !FlightsLive)
            {
                return;
            }
            int now = (int)GameCalendar.Clock;
            int stage = FlightRules.NextStage(FlightAbs, now, TravelState.FlightStage, false);
            if (stage == FlightRules.StageNone)
            {
                return;
            }
            Trip trip = TravelState.HasTicket ? TravelCatalogue.TripById(TravelState.TicketId) : null;
            Terminal gate = trip != null ? Terminals.Of(trip.Gate) : null;
            if (gate == null)
            {
                return;
            }
            TravelState.FlightStage = stage;   // once: a skip past two stages sends only the later
            Announce(trip, gate, stage);
        }

        private void Announce(Trip trip, Terminal gate, int stage)
        {
            int flight = FlightAbs;
            Vector3 player = PlayerHelper.PlayerController != null ? PlayerHelper.PlayerController.transform.position : gate.Door;
            var data = new Dictionary<string, string>(8)
            {
                { "trip", TravelText.T(trip.NameKey) },
                { "gate", TravelText.T(gate.NameKey) },
                { "when", TravelText.When(TravelState.FlightDay, TravelState.FlightMinute) },
                { "open", TravelText.Clock(FlightRules.OpensAt(flight)) },
                { "close", TravelText.Clock(FlightRules.ClosesAt(flight)) },
                { "metres", TravelText.Number(Terminals.Metres(gate, player)) },
                { "fee", TravelText.Money(FlightRules.ChangeFee(TravelState.TicketPaid, TravelState.TicketInsured, false, 0)) },   // before any rise in the fare of the day picked: the texts say so
                { "ring", TravelText.RingMe() }
            };
            if (stage == FlightRules.StageHead)
            {
                Deliver(FlightText(HeadKeys, flight, stage), data, NotificationType.Info);
            }
            else if (stage == FlightRules.StageLastCall)
            {
                if (Terminals.InReach != null && Terminals.InReach.Gate == gate.Gate)
                {
                    _director.Log("Travel: last call for " + trip.Id + ": the player is at the " + gate.Gate + " already, nothing is said.");
                    return;
                }
                Deliver(FlightText(LastKeys, flight, stage), data, NotificationType.Warning);
            }
            else
            {
                TravelState.FlightMissed = true;
                Deliver(FlightText(MissedKeys, flight, stage), data, NotificationType.Warning);
            }
            if (Meta.Dev.Verbose)
            {
                _director.Log("Travel check (flight): " + trip.Id + " on day " + TravelState.FlightDay + " at " + TravelText.Clock(TravelState.FlightMinute) + ", stage " + stage
                              + " sent at " + TravelText.Clock(MinuteOfDay) + "; head " + TravelText.Clock(FlightRules.HeadAt(flight))
                              + ", last call " + TravelText.Clock(flight - FlightRules.LastCall)
                              + ", check-in " + data["open"] + " to " + data["close"] + ": PASS.");
            }
        }

        // One of the variants of a message, picked by the flight itself so the same flight is told the same on every machine.
        private static string FlightText(string[] keys, int flight, int stage)
        {
            return keys[FlightRules.Variant(flight, stage, keys.Length)];
        }

        // The travel agent's text on the phone when the agent is a contact, else a notification: either way once.
        private void Deliver(string key, Dictionary<string, string> data, NotificationType type)
        {
            Contact agent = Settings.PhoneContacts ? TravelPhone.Agent : null;   // a contact switched off in the options is not one the player can see
            if (agent != null)
            {
                try
                {
                    agent.SendMessage(new TextMessage(key, data), notify: true, sendNotificationInstantly: true);
                    return;
                }
                catch (Exception e)
                {
                    _director.Fault(e);
                }
            }
            string text = TravelText.T(key);
            foreach (KeyValuePair<string, string> pair in data)
            {
                text = text.Replace("{" + pair.Key + "}", pair.Value);
            }
            TravelText.Toast(type, text, 14f);
        }

        /// <summary>The check-in at a terminal's door: refused with the reason in words, or the trip begins there.</summary>
        public bool CheckIn(Terminal terminal, out string why)
        {
            why = null;
            Trip trip = TravelState.HasTicket ? TravelCatalogue.TripById(TravelState.TicketId) : null;
            if (trip == null || terminal == null || trip.Gate != terminal.Gate || !Gated(trip) || !TravelState.HasFlight)
            {
                why = TravelText.T("reallife_travel_checkin_none");
                return false;
            }
            int flight = FlightAbs;
            FlightWindow window = FlightRules.Window(flight, (int)GameCalendar.Clock);
            if (TravelState.FlightMissed || window == FlightWindow.Closed)
            {
                why = TravelText.T("reallife_travel_checkin_closed", "trip", TravelText.T(trip.NameKey), "ring", TravelText.Ring());
                return false;
            }
            if (window == FlightWindow.Early)
            {
                why = TravelText.T("reallife_travel_checkin_early", "time", TravelText.Clock(FlightRules.OpensAt(flight)));
                return false;
            }
            bool began = Depart(out why, false, true);
            if (began && Meta.Dev.Verbose)
            {
                _director.Log("Travel check (check-in): " + trip.Id + " at the " + terminal.Gate + ", " + (flight - (int)GameCalendar.Clock) + " minutes before it leaves, window open: PASS.");
            }
            return began;
        }

        /// <summary>The terminal the guider should lead to now, or null: when asked for (for ten minutes), or for a held flight from its head message until check-in closes.</summary>
        public Terminal MarkWanted(bool asked)
        {
            Trip trip = TravelState.HasTicket && !TravelState.Away ? TravelCatalogue.TripById(TravelState.TicketId) : null;
            if (trip == null || !Gated(trip))
            {
                return null;
            }
            Terminal terminal = Terminals.Of(trip.Gate);
            if (asked || !TravelState.HasFlight)
            {
                return asked ? terminal : null;
            }
            if (TravelState.FlightMissed || TravelState.FlightStage >= FlightRules.StageMissed)
            {
                return null;
            }
            int now = (int)GameCalendar.Clock;
            return now >= FlightRules.HeadAt(FlightAbs) && now < FlightRules.ClosesAt(FlightAbs) ? terminal : null;
        }
    }
}

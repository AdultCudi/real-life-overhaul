using System;
using Helpers;
using RealLifeOverhaul.GameUi;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The airport's and the harbour's door: the game's panel at the terminal with the flight and its check-in, the button that
    /// begins the trip, and the marker that leads there. Idle cost: nothing a frame; the panel's lines are written only when what
    /// they say changes (a flight, its check-in opening or closing), and the marker works once a second only while one is wanted.
    /// </summary>
    public sealed partial class TravelDirector
    {
        private const string ButtonCheckIn = "reallife_travel_button_checkin";

        private Action _onGate;
        private GuideMark _gateMark;
        private float _gateUntil;       // unscaled time until which a marker asked for ("Show me the way") stays
        private int _doorGate;          // what the terminal's panel said last, as one number

        // Called once from Awake: the button, the marker, and the find of the game's terminals behind the loading screen.
        private void AwakeGate()
        {
            Terminals.Logger = Logger;
            Terminals.Reset();
            _onGate = _door.Press(GateClicked);
            _gateMark = new GuideMark("travel flights").Keep(this).While(GateMarkWanted);
            ScenePrewarm.Add("travel: the game's airport and harbour found", Terminals.Resolve);
        }

        private void GateEnds()
        {
            _gateMark?.Hide();
            Terminals.Reset();
        }

        // What the terminal's panel would say, as one number: it changes when the flight, its window or its missing does.
        private int GateKey()
        {
            if (!TravelState.HasFlight)
            {
                return TravelState.HasTicket ? 1 : 0;
            }
            int window = (int)FlightRules.Window(Holidays.FlightAbs, (int)GameCalendar.Clock);
            return 2 + window + (TravelState.FlightMissed ? 4 : 0) + Holidays.FlightAbs * 8;
        }

        private static string NameOf(Terminal terminal) => terminal.Name ?? (terminal.Name = TravelText.T(terminal.NameKey));

        // The terminal's lines and its one button, on the interact key while check-in is open.
        private void WriteGate()
        {
            Terminal at = Terminals.InReach;
            WorldPanel panel = _door.Panel;
            Trip trip = TravelState.HasTicket ? TravelCatalogue.TripById(TravelState.TicketId) : null;
            string title = NameOf(at);
            bool gated = trip != null && Holidays.Gated(trip);
            if (!gated || trip.Gate != at.Gate)
            {
                string line = gated ? TravelText.T("reallife_travel_door_gate_other", "trip", TravelText.T(trip.NameKey), "gate", TravelText.T(Terminals.NameKeyOf(trip.Gate)))
                    : TravelText.T("reallife_travel_door_gate_none");
                panel.Lines(title, line, null, WorldPanel.White());
                panel.Buttons(null, null, false, null, null, false);
                return;
            }
            if (!TravelState.HasFlight)
            {
                panel.Lines(title, TravelText.T("reallife_travel_door_gate_noflight", "trip", TravelText.T(trip.NameKey), "ring", TravelText.Ring()), null, WorldPanel.White());
                panel.Buttons(null, null, false, null, null, false);
                return;
            }
            int flight = Holidays.FlightAbs;
            FlightWindow window = FlightRules.Window(flight, (int)GameCalendar.Clock);
            bool open = window == FlightWindow.Open && !TravelState.FlightMissed;
            string status;
            Color32 colour;
            if (TravelState.FlightMissed)
            {
                status = TravelText.T("reallife_travel_door_gate_missed", "ring", TravelText.Ring());
                colour = WorldPanel.Red();
            }
            else if (window == FlightWindow.Early)
            {
                status = TravelText.T("reallife_travel_door_gate_early", "time", TravelText.Clock(FlightRules.OpensAt(flight)));
                colour = WorldPanel.Yellow();
            }
            else if (open)
            {
                status = TravelText.T("reallife_travel_door_gate_open", "time", TravelText.Clock(FlightRules.ClosesAt(flight)));
                colour = WorldPanel.Green();
            }
            else
            {
                status = TravelText.T("reallife_travel_door_gate_closed");
                colour = WorldPanel.Red();
            }
            panel.Lines(title, TravelText.T("reallife_travel_door_gate_flight", "trip", TravelText.T(trip.NameKey), "when", TravelText.When(TravelState.FlightDay, TravelState.FlightMinute)),
                status, colour);
            panel.Buttons(ButtonCheckIn, _onGate, open, null, null, false);
        }

        // Check-in, on the interact key: the trip begins here, or the reason it cannot is said.
        private void GateClicked()
        {
            try
            {
                Terminal terminal = Terminals.InReach;
                if (!Free(out GameManager gm) || terminal == null)
                {
                    return;
                }
                if (!Holidays.CheckIn(terminal, out string why))
                {
                    TravelText.Toast(UI.Notification.NotificationType.Warning, why ?? TravelText.T("reallife_travel_depart_busy"), 9f);
                    return;
                }
                HidePrompt("the player checked in");
                _gateMark.Hide();
            }
            catch (Exception e)
            {
                Fault(e);
            }
        }

        private bool GateMarkWanted() => Holidays.MarkWanted(Time.unscaledTime < _gateUntil) != null;

        // Once a second: the guider leads to the terminal from the head message until check-in closes, or for ten minutes when asked.
        private void GateMarkTick(bool street)
        {
            Terminal terminal = street ? Holidays.MarkWanted(Time.unscaledTime < _gateUntil) : null;
            if (terminal == null || Terminals.InReach == terminal)
            {
                _gateMark.Hide();
                return;
            }
            _gateMark.Show(terminal.Door, NameOf(terminal));   // two compares when nothing changed
        }

        /// <summary>Marks the terminal the held ticket leaves from (the airport with none) and says how far it is, for the Trips page and the booking.</summary>
        public string PointToGate()
        {
            PlayerController player = PlayerHelper.PlayerController;
            Trip trip = TravelState.HasTicket ? TravelCatalogue.TripById(TravelState.TicketId) : null;
            Terminal terminal = trip != null && trip.Gate != TripGate.None ? Terminals.Of(trip.Gate) : Terminals.Airport;
            if (player == null || terminal == null || !Settings.HolidayFlights)
            {
                return TravelText.T("reallife_travel_gate_unknown");
            }
            Unmark();   // the hotel marker steps aside: one place at a time
            _gateUntil = Time.unscaledTime + Holidays.MarkSeconds;
            return TravelText.T("reallife_travel_gate_way", "gate", NameOf(terminal), "metres", TravelText.Number(Terminals.Metres(terminal, player.transform.position)));
        }
    }
}

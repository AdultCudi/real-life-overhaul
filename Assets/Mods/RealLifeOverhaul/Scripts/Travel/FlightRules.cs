using System;

namespace RealLifeOverhaul
{
    /// <summary>Where a trip leaves from: nowhere in particular (the Hamptons weekend, by road), the airport, or the harbour.</summary>
    public enum TripGate { None = 0, Airport = 1, Harbour = 2 }

    /// <summary>Where a flight stands against the clock: check-in not open yet, open, or closed.</summary>
    public enum FlightWindow { Early = 0, Open = 1, Closed = 2 }

    /// <summary>
    /// The rules of a flight, game-free: when check-in opens and closes, when the player is told, what a missed flight and a
    /// change cost, and how long a ticket with a flight lasts. Every time is in absolute game minutes (day times 1440 plus the
    /// minute of the day, <see cref="Abs"/>), never a minute of the day modulo anything, so a flight early in the morning opens
    /// its check-in the evening before without a special case. Pure functions on numbers: no allocation, no game type, the same
    /// answer on every machine. COST: a few integer operations a call; called four times a second only while a flight is held.
    /// </summary>
    public static class FlightRules
    {
        public const int DayMinutes = 1440;
        public const int CheckInOpens = 150;     // minutes before departure: the queue at the one door needs the time
        public const int CheckInCloses = 30;     // minutes before departure: the gate closes, and boarding is the wait that follows
        public const int HeadLead = 240;         // minutes before departure the player is first told: a cab from the far districts is about 105 minutes, so this leaves a margin
        public const int LastCall = 60;          // minutes before departure: one hour left, half of it before check-in closes
        public const int Notice = 210;           // minutes: a flight can be booked only while its check-in has at least 180 minutes left to close
        public const int BookAhead = 14;         // days from today at most: "in advance"
        public const int MissedGraceDays = 3;    // days a ticket is kept after its flight, counted from the flight (a ticket with no flight keeps its seven days)
        public const int ChangeNotice = 360;     // minutes: a flight changed with more than this left is changed "early"
        public const float ChangeEarly = 0.10f;       // of the fare paid, to move a flight more than six hours ahead
        public const float ChangeLate = 0.25f;        // of the fare paid, to move it later than that, or after a miss
        public const float ChangeLateInsured = 0.10f; // an insured ticket moves early for nothing and late for this share
        public const int QuietFrom = 23;         // hour: no prompt from here ...
        public const int QuietUntil = 6;         // ... to here (the prompt waits for the evening before)
        public const int EveningHour = 21;       // hour of the evening before at which a night's prompt is sent instead

        // The stages a flight's messages go through, saved as TravelState.FlightStage.
        public const int StageNone = 0;
        public const int StageHead = 1;          // told: go to the gate
        public const int StageLastCall = 2;      // told: an hour left
        public const int StageMissed = 3;        // check-in closed with nobody checked in
        public const int StageCheckedIn = 9;     // checked in: the trip began, nothing more is sent

        /// <summary>Metres from the player at the gate within which one of their cars counts as left at the terminal (the game's car parks lie 80 to 220 m from the airport's own spot).</summary>
        public const float CarLeftWithin = 150f;

        /// <summary>True when a car of the player's standing this far from them at the gate is one the departure card says a word about.</summary>
        public static bool CarLeft(float metres) => metres >= 0f && metres <= CarLeftWithin;

        /// <summary>The days from today a flight can be booked on, in the order the agent offers them.</summary>
        public static readonly int[] DayChoices = { 0, 1, 2, 3, 5, 7, 10, 14 };

        public static int Abs(int day, int minuteOfDay) => day * DayMinutes + minuteOfDay;

        public static int OpensAt(int flight) => flight - CheckInOpens;

        public static int ClosesAt(int flight) => flight - CheckInCloses;

        public static int FloorDay(int minutes) => minutes >= 0 ? minutes / DayMinutes : -((-minutes + DayMinutes - 1) / DayMinutes);

        /// <summary>Early before check-in opens, Open until it closes (at the closing minute it is closed), Closed after.</summary>
        public static FlightWindow Window(int flight, int now)
        {
            return now < OpensAt(flight) ? FlightWindow.Early : now < ClosesAt(flight) ? FlightWindow.Open : FlightWindow.Closed;
        }

        /// <summary>When the player is first told: <see cref="HeadLead"/> before the flight, but never in the small hours: then at the evening hour before.</summary>
        public static int HeadAt(int flight)
        {
            int at = flight - HeadLead;
            int day = FloorDay(at);
            int hour = (at - day * DayMinutes) / 60;
            if (hour >= QuietFrom)
            {
                return Abs(day, EveningHour * 60);
            }
            return hour < QuietUntil ? Abs(day - 1, EveningHour * 60) : at;
        }

        /// <summary>The stage that fires now, or <see cref="StageNone"/>. After a long skip only the highest stage that is due fires, once: never the earlier ones as well.</summary>
        /// <param name="sent">The stage last sent (<see cref="StageNone"/> for none); a checked-in or missed flight sends nothing more.</param>
        /// <param name="paused">A shared clock (Going Public): nothing is sent, nothing is missed.</param>
        public static int NextStage(int flight, int now, int sent, bool paused)
        {
            if (paused || sent >= StageMissed)
            {
                return StageNone;
            }
            if (now >= ClosesAt(flight))
            {
                return StageMissed;
            }
            if (sent < StageLastCall && now >= flight - LastCall)
            {
                return StageLastCall;
            }
            return sent < StageHead && now >= HeadAt(flight) ? StageHead : StageNone;
        }

        /// <summary>The clock time the next stage is due at, or int.MaxValue when none is left.</summary>
        public static int NextStageAt(int flight, int sent)
        {
            if (sent >= StageMissed)
            {
                return int.MaxValue;
            }
            return sent < StageHead ? HeadAt(flight) : sent < StageLastCall ? flight - LastCall : ClosesAt(flight);
        }

        /// <summary>The stage a new booking starts at: one made inside the head window never sends the head (the confirmation said it all).</summary>
        public static int StageAtBooking(int flight, int now) => now >= HeadAt(flight) ? StageHead : StageNone;

        /// <summary>
        /// Whether a night's sleep in a hotel room would end after check-in for this flight has closed: the flight's check-in is still to come (not closed at <paramref name="now"/>)
        /// and the next wake-up call, at <paramref name="wakeHour"/> today or tomorrow, rings later than it closes. A flight a day or more beyond the call is no worry.
        /// </summary>
        public static bool CallTooLate(int flight, int now, int wakeHour)
        {
            int day = FloorDay(now);
            int wake = (now - day * DayMinutes >= wakeHour * 60 ? day + 1 : day) * DayMinutes + wakeHour * 60;
            return now < ClosesAt(flight) && wake > ClosesAt(flight);
        }

        /// <summary>Whether a flight can be booked at this moment: at least <see cref="Notice"/> minutes away and no more than <see cref="BookAhead"/> days ahead.</summary>
        public static bool Bookable(int flightDay, int flightMinute, int today, int nowMinuteOfDay)
        {
            return Abs(flightDay, flightMinute) - Abs(today, nowMinuteOfDay) >= Notice && flightDay - today <= BookAhead;
        }

        /// <summary>The days from today (in <see cref="DayChoices"/> order) with at least one flight to book; returns how many were put in <paramref name="into"/>.</summary>
        public static int Days(int today, int nowMinuteOfDay, int[] departureHours, int[] into)
        {
            int count = 0;
            for (int i = 0; i < DayChoices.Length && count < into.Length; i++)
            {
                if (Flights(today + DayChoices[i], today, nowMinuteOfDay, departureHours, null) > 0)
                {
                    into[count++] = today + DayChoices[i];
                }
            }
            return count;
        }

        /// <summary>That day's bookable flights as minutes of the day, in time order; returns how many (<paramref name="into"/> may be null to count).</summary>
        public static int Flights(int day, int today, int nowMinuteOfDay, int[] departureHours, int[] into)
        {
            int count = 0;
            for (int i = 0; departureHours != null && i < departureHours.Length; i++)
            {
                if (Bookable(day, departureHours[i] * 60, today, nowMinuteOfDay))
                {
                    if (into != null && count < into.Length)
                    {
                        into[count] = departureHours[i] * 60;
                    }
                    count++;
                }
            }
            return into != null ? Math.Min(count, into.Length) : count;
        }

        /// <summary>Whether a flight changed now is changed early: more than <see cref="ChangeNotice"/> minutes ahead and not already missed.</summary>
        public static bool ChangeIsEarly(int flight, int now, bool missed) => !missed && flight - now > ChangeNotice;

        /// <summary>
        /// What moving a flight costs: a share of the fare paid, to ten dollars as the fare is, plus any rise in the fare between the old
        /// day and the new (a fall is never refunded). Insured: nothing early, a tenth late.
        /// </summary>
        public static int ChangeFee(int paid, bool insured, bool early, int fareRise)
        {
            float share = insured ? (early ? 0f : ChangeLateInsured) : (early ? ChangeEarly : ChangeLate);
            int fee = (int)Math.Round(Math.Max(paid, 0) * share / 10.0) * 10;
            return fee + Math.Max(fareRise, 0);
        }

        /// <summary>What a dearer day adds: the fare of the new day less the fare of the old, never below nothing (a fall is never refunded).</summary>
        public static int FareRise(int newFare, int oldFare) => Math.Max(newFare - oldFare, 0);

        /// <summary>Which of <paramref name="count"/> variants of a line a flight and stage are told in: a hash of the two, the same on every machine and every run.</summary>
        public static int Variant(int flight, int stage, int count)
        {
            uint hash = (uint)flight * 2654435761u + (uint)stage * 40503u + 12345u;
            hash ^= hash >> 15;
            hash *= 2246822519u;
            hash ^= hash >> 13;
            return count <= 1 ? 0 : (int)(hash % (uint)count);
        }

        /// <summary>The last day a ticket is good: three days after its flight, or <paramref name="ticketDays"/> after it was bought when it has none. Expired when today is later.</summary>
        public static int ExpiryDay(int ticketDay, int flightDay, int ticketDays) => flightDay > 0 ? flightDay + MissedGraceDays : ticketDay + ticketDays;
    }
}

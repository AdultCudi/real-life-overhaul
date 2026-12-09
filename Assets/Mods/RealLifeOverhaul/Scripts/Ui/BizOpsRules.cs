using System;
using System.Globalization;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// BizMan's operations on the kit, their rules game-free and checked offline: where a shift dragged onto a lane lands
    /// among the shifts already there, by the game's own rule for its drag (WorkShiftDrag.AdjustHoursForOverlap), how far a
    /// shift's end may be pulled before it meets another (WorkShiftHelper.CalculateHandleRange), the day's opening hours by
    /// the hour from its slots, the hour a lane offers for a new shift (where the game shows its add mark), and the words of
    /// the opening hours. Every sum is the game's, copied whole, so the kit's drag and the game's agree to the hour; the edit
    /// itself always goes through the game's ScheduleHelper. Also the figures the pages show beside the game's own: pieces a
    /// day from the game's week, how long a stock lasts in tints, how often a machine makes one, a free window and the hours
    /// a person has left. Cost: a few sums a call, at a press or a layout only.
    /// </summary>
    public static class BizOpsRules
    {
        public const int Hours = 24;   // the game's schedule runs a day of 24 hours
        public const int LastsShort = 3, LastsLow = 5;   // days of stock: under the first in the danger's colour, under the second the warning's
        public const int LaneSearchFrom = 8;   // stations from which the lanes' search shows with nothing typed in it: more than a board holds at 1080

        /// <summary>
        /// How far a table moves for a wheel's push of <paramref name="by"/> px (a notch is <see cref="UiTokens.S16"/>): a row a notch, whatever the row's height. A table keeps
        /// its offset to whole rows, so a push shorter than half a row would otherwise never move it and one of several rows would jump past the next.
        /// </summary>
        public static float TableStep(float by, float rowHeight) => by / UiTokens.S16 * rowHeight;

        /// <summary>
        /// Whether a part's page lays the scrolling form (the model's FormClip, FormList and FormListRight): the managers, the factory, the warehouse's drivers and its stock.
        /// Only those pages set the ids each layout, so the wheel and the pad's reveal on any other part must not test them: a stale id would take the notch from the part's own scroller.
        /// </summary>
        public static bool ScrollsForm(BizManPart part) => part == BizManPart.Managers || part == BizManPart.Factory || part == BizManPart.Drivers || part == BizManPart.Stock;

        /// <summary>Tenths of a piece a day from a count over the game's week of seven days, rounded half up; 0 for none.</summary>
        public static int TenthsADay(int week) => week <= 0 ? 0 : (int)((week * 20L + 7) / 14);

        /// <summary>A figure in tenths as the pages show it: one decimal under ten ("2.4", "3"), whole from there ("12").</summary>
        public static string Tenths(int tenths)
        {
            if (tenths <= 0)
            {
                return "0";
            }
            if (tenths >= 100)
            {
                return ((tenths + 5) / 10).ToString(CultureInfo.InvariantCulture);
            }
            return (tenths / 10).ToString(CultureInfo.InvariantCulture) + (tenths % 10 != 0 ? "." + (tenths % 10).ToString(CultureInfo.InvariantCulture) : string.Empty);
        }

        /// <summary>A count over the game's week as pieces a day, in figures (see <see cref="Tenths"/>).</summary>
        public static string PerDay(int week) => Tenths(TenthsADay(week));

        /// <summary>
        /// The tint of how long a stock lasts, by the game's days until empty (-1 for none left, int.MaxValue for never): none
        /// left or under three days in the danger's colour, under five the warning's, else none.
        /// </summary>
        public static UiRole LastsTone(int days)
        {
            if (days == int.MaxValue)
            {
                return UiRole.None;
            }
            return days < LastsShort ? UiRole.DangerText : days < LastsLow ? UiRole.WarnText : UiRole.None;
        }

        /// <summary>
        /// The rival shop whose crew the schedule names: the nearest of those with a crew (staff above 0), by their distances in
        /// metres; -1 for none. The game keeps a rival shop's head count (its AI employees) and no rota by the hour, so the line says
        /// how many staff the rival keeps, never who is in at the busy hour.
        /// </summary>
        public static int NearestCrew(float[] metres, int[] staff, int count)
        {
            int best = -1;
            for (int i = 0; i < count; i++)
            {
                if (staff[i] > 0 && metres[i] >= 0f && (best < 0 || metres[i] < metres[best]))
                {
                    best = i;
                }
            }
            return best;
        }

        /// <summary>
        /// Whether a route's last run was at the game's fixed nightly hour: only a run of today, on a route Send now was not used on today,
        /// can be told so (the record holds the day only, and Send now's own record keeps today alone).
        /// </summary>
        public static bool RunHourKnown(int lastRunDay, int today, bool sentNowToday) => lastRunDay >= 0 && lastRunDay >= today && !sentNowToday;

        public const int TodayFrom = 6;   // the hour a table's day is counted from: "made since 06:00"

        /// <summary>
        /// The hours a machine has worked today from <see cref="TodayFrom"/>: each whole hour before <paramref name="hourNow"/> that somebody
        /// stood at it by the shift (worked[hour]), and the hour now when it is running. The game keeps no count of what a table made, so
        /// the page says "about": a past hour is counted by the table's worker, not by what was on the shelves then.
        /// </summary>
        public static int TodayHours(bool[] worked, int hourNow, bool runningNow)
        {
            int hours = 0;
            for (int h = TodayFrom; h < hourNow && h < Hours && worked != null && h < worked.Length; h++)
            {
                hours += worked[h] ? 1 : 0;
            }
            return hours + (runningNow && hourNow >= TodayFrom ? 1 : 0);
        }

        /// <summary>The pieces a machine made in some hours at so many an hour.</summary>
        public static int TodayMade(int hours, int perHour) => Math.Max(0, hours) * Math.Max(0, perHour);

        /// <summary>Money of some pieces at a price each, whole money; 0 for none.</summary>
        public static long TodayWorth(int pieces, float each) => pieces <= 0 || each <= 0f ? 0L : (long)Math.Round(pieces * (double)each, MidpointRounding.AwayFromZero);

        /// <summary>Tenths of a second (of the game's clock) a machine takes for one piece at so many an hour, rounded; 0 for none.</summary>
        public static int TenthsEach(int perHour) => perHour <= 0 ? 0 : (36000 + perHour / 2) / perHour;

        /// <summary>
        /// The hours a person is free around an hour of a day, by the hours of their shifts that day (the others' ends not
        /// counted): from the end of the last shift before it, or midnight, to the start of the next, or the day's end.
        /// False where a shift holds the hour itself.
        /// </summary>
        public static bool FreeWindow(int[] starts, int[] ends, int count, int hour, out int from, out int to)
        {
            from = 0;
            to = Hours;
            for (int i = 0; i < count; i++)
            {
                if (hour >= starts[i] && hour < ends[i])
                {
                    from = to = hour;
                    return false;
                }
                if (ends[i] <= hour)
                {
                    from = Math.Max(from, ends[i]);
                }
                else if (starts[i] > hour)
                {
                    to = Math.Min(to, starts[i]);
                }
            }
            return true;
        }

        /// <summary>The hours a person may still work this week under the most their demand allows; -1 where it sets no most.</summary>
        public static int HoursLeft(int most, int assigned) => most <= 0 ? -1 : Math.Max(0, most - assigned);

        /// <summary>
        /// A shift moved to new hours on a lane, moved off the shifts it would overlap there and the person's own shifts, as
        /// the game's drag does (WorkShiftDrag.AdjustHoursForOverlap): its start moves past one it starts inside, its end back
        /// to one it ends inside, and one it covers whole cuts it on the side the pointer let go of. The others are given by
        /// their hours, the moved shift itself left out. A start at or past the end means it does not fit.
        /// </summary>
        public static void MoveOff(int[] starts, int[] ends, int count, int released, ref int start, ref int end)
        {
            for (int i = 0; i < count; i++)
            {
                int s = starts[i], e = ends[i];
                if (In(s, e, start))
                {
                    start = e;
                }
                if (In(s, e, end))
                {
                    end = s;
                }
                int first = FirstOverlap(s, e, start, end);
                if (first != -1)
                {
                    int last = LastOverlap(s, e, start, end);
                    if (released < s)
                    {
                        end = first;
                    }
                    else
                    {
                        start = last + 1;
                    }
                }
            }
        }

        /// <summary>
        /// How far a shift's start (or end) may be pulled, as the game's handle allows (WorkShiftHelper.CalculateHandleRange):
        /// a start no earlier than the end of the nearest shift before it and at least an hour before its own end; an end no
        /// later than the start of the nearest shift after it and at least an hour after its own start. The others include
        /// the lane's shifts and the person's, the shift itself among them as the game lists it.
        /// </summary>
        public static void HandleRange(bool start, int shiftStart, int shiftEnd, int[] starts, int[] ends, int count, out int lo, out int hi)
        {
            if (start)
            {
                lo = 0;
                for (int i = 0; i < count; i++)
                {
                    if (starts[i] != shiftStart && ends[i] <= shiftStart)
                    {
                        lo = Math.Max(lo, ends[i]);
                    }
                }
                hi = shiftEnd - 1;
                return;
            }
            hi = Hours;
            for (int i = 0; i < count; i++)
            {
                if (ends[i] != shiftEnd && starts[i] >= shiftEnd)
                {
                    hi = Math.Min(hi, starts[i]);
                }
            }
            lo = shiftStart + 1;
        }

        /// <summary>The day's opening hours by the hour, from its slots (start inclusive, end exclusive); all closed on a closed day.</summary>
        public static bool[] OpenHours(bool open, int[] slotStarts, int[] slotEnds, int count)
        {
            var hours = new bool[Hours];
            if (!open)
            {
                return hours;
            }
            for (int i = 0; i < count; i++)
            {
                for (int h = Math.Max(0, slotStarts[i]); h < Math.Min(Hours, slotEnds[i]); h++)
                {
                    hours[h] = true;
                }
            }
            return hours;
        }

        /// <summary>
        /// The hour a lane offers a new shift at, where the game shows its add mark (ScheduleCellView): a cleaning station's
        /// first free hour, otherwise the first hour that opens a stretch of opening hours and is free on the lane, or the
        /// first open hour after a shift ends; -1 when the lane has no such hour.
        /// </summary>
        public static int OfferHour(bool[] open, bool[] taken, bool cleaning)
        {
            for (int h = 0; h < Hours; h++)
            {
                bool free = !taken[h], after = h > 0 && taken[h - 1];
                if (cleaning ? free : free && open[h] && (h == 0 || !open[h - 1] || after))
                {
                    return h;
                }
            }
            return -1;
        }

        /// <summary>Whether a new shift may start at an hour on a lane: free there, and open (a cleaning station keeps every hour).</summary>
        public static bool CanStart(bool[] open, bool[] taken, bool cleaning, int hour) =>
            hour >= 0 && hour < Hours && !taken[hour] && (cleaning || open[hour]);

        /// <summary>The first and last of each run of open hours, for the words of the opening hours; returns how many runs.</summary>
        public static int Runs(bool[] open, int[] from, int[] to)
        {
            int n = 0;
            for (int h = 0; h < Hours && n < from.Length; h++)
            {
                if (open[h] && (h == 0 || !open[h - 1]))
                {
                    int e = h;
                    while (e < Hours && open[e])
                    {
                        e++;
                    }
                    from[n] = h;
                    to[n] = e;
                    n++;
                }
            }
            return n;
        }

        /// <summary>
        /// A factory's machines as a table: the workstation on its picture's tile with its machine's kind under it, what it
        /// makes (the column that takes the room left), who works it, the pieces it makes an hour, and its state as a chip.
        /// </summary>
        public static UiDataColumn[] MachineColumns(string station, string makes, string worker, string perHour, string state) => new[]
        {
            new UiDataColumn { Title = station, Kind = UiCellKind.Tile, Width = 192f },
            new UiDataColumn { Title = makes, Kind = UiCellKind.Text },
            new UiDataColumn { Title = worker, Kind = UiCellKind.Person, Width = 192f },
            new UiDataColumn { Title = perHour, Kind = UiCellKind.Figure, Width = 96f },
            new UiDataColumn { Title = state, Kind = UiCellKind.Chip, Width = 112f },
        };

        /// <summary>Each chip column as wide as its widest chip in this language (and its head), so no state is cut.</summary>
        public static void FitChips(UiDataTableModel t)
        {
            for (int c = 0; c < t.Columns.Length; c++)
            {
                ref UiDataColumn col = ref t.Columns[c];
                if (col.Kind != UiCellKind.Chip)
                {
                    continue;
                }
                float most = col.Width;
                for (int r = 0; r < t.RowCount && r < t.Rows.Length; r++)
                {
                    string words = t.Rows[r].Cells != null && c < t.Rows[r].Cells.Length ? t.Rows[r].Cells[c] : null;
                    if (!string.IsNullOrEmpty(words))
                    {
                        most = Math.Max(most, UiDraw.Snap(UiTokens.S2 * 3f + UiTokens.StatusDot + UiTextRules.Width(words, UiStyle.SmallStrong) + UiTokens.S1));
                    }
                }
                col.Width = Math.Max(most, UiDraw.Snap(UiTextRules.Width(col.Title ?? string.Empty, UiStyle.SectionHeader) + UiTokens.S1));
            }
        }

        private static bool In(int s, int e, int hour) => hour >= s && hour < e;

        private static int FirstOverlap(int s, int e, int from, int to)
        {
            for (int h = from; h < to; h++)
            {
                if (In(s, e, h))
                {
                    return h;
                }
            }
            return -1;
        }

        private static int LastOverlap(int s, int e, int from, int to)
        {
            for (int h = to - 1; h >= from; h--)
            {
                if (In(s, e, h))
                {
                    return h;
                }
            }
            return -1;
        }
    }
}

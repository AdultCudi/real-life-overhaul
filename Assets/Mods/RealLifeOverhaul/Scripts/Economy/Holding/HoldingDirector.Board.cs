using System;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>The board's monthly meeting at the HQ's desk: the month's course and what is said to the staff.</summary>
    public sealed partial class HoldingDirector
    {

        /// <summary>Why the board cannot meet at the desk of an HQ now (a key), or null when it can.</summary>
        internal string BoardBlocked(string place)
        {
            if (!_running || _file == null || !_file.Signed || Save == null)
            {
                return "reallife_hold_desk_board_why_none";
            }
            HoldingFile f = _file;
            if (HoldingGame.InSession)
            {
                return "reallife_hold_desk_board_why_session";
            }
            if (f.State != GroupState.Seated || !string.Equals(place, f.HqPlace, StringComparison.Ordinal))
            {
                return "reallife_hold_desk_board_why_seat";
            }
            if (!HoldingRules.HasBoard(f))
            {
                return "reallife_hold_desk_board_why_one";
            }
            return HoldingRules.BoardDue(f, Save.Day) ? null : "reallife_hold_desk_board_why_early";
        }

        /// <summary>
        /// Why the board's choices cannot be paid for, said before the hour of the sitting is spent (a key with no placeholder), or null: the integrate course costs a share of the pooled takings,
        /// and cash short of it would only be found out when the sitting ended.
        /// </summary>
        internal string BoardEarly(int course)
        {
            if (!_running || _file == null || Save == null || course != 0)
            {
                return null;
            }
            long cost = HoldingRules.IntegrateCost(PooledTakings());
            return cost > HoldingGame.Cash ? "reallife_hold_desk_board_early_cash" : null;
        }

        /// <summary>The pooled members' last 30 days' takings, whole money.</summary>
        internal long PooledTakings()
        {
            long sum = 0;
            for (int i = 0; _file != null && i < _file.Subs.Count; i++)
            {
                sum += _file.Subs[i].InPool ? _file.Subs[i].Takings30 : 0;
            }
            return sum;
        }

        /// <summary>
        /// The board held at the desk: the course (0 integrate, 1 steady, 2 trim) and what is said to the staff (0 a town hall, 1 a written note, 2 nothing). False, with the notice's key,
        /// when nothing was done.
        /// </summary>
        internal bool BoardSession(string place, string name, int course, int care, out string key, out string[] pairs)
        {
            pairs = new string[0];
            string blocked = BoardBlocked(place);
            if (blocked != null)
            {
                key = blocked;
                return false;
            }
            HoldingFile f = _file;
            int day = Save.Day;
            Course c = course == 0 ? Course.Integrate : course == 2 ? Course.Trim : Course.Steady;
            Care k = care == 0 ? Care.TownHall : care == 1 ? Care.Note : Care.Nothing;
            long cost = c == Course.Integrate ? HoldingRules.IntegrateCost(PooledTakings()) : 0;
            if (cost > 0 && !HoldingGame.Take(cost, HoldingGame.BoardKey, HoldingGame.AddressWords(f.HqPlace), f.HqPlace, false))
            {
                key = "reallife_hold_board_cash";
                pairs = new[] { "amount", HoldingGame.Money(cost) };
                return false;
            }
            int points = HoldingRules.HoldBoard(f, c, k, day);
            int shops = 0;
            int staff = Lift(points, out shops);
            f.Add(LogKind.Board, day, string.Empty, (int)c, cost);
            int capture = HoldingRules.Capture(f, day);
            string careDone = HoldingText.T(k == Care.TownHall ? "reallife_hold_care_done_hall" : k == Care.Note ? "reallife_hold_care_done_note" : "reallife_hold_care_done_nothing",
                "staff", Num(staff), "shops", Num(shops), "points", Num(points));
            string paid = cost > 0 ? HoldingText.T("reallife_hold_board_paid", "amount", HoldingGame.Money(cost)) : string.Empty;
            pairs = new[]
            {
                "course", HoldingText.T(HoldingView.CourseKeys[(int)c]), "care", careDone, "paid", paid, "capture", HoldingView.Percent(capture), "days", Num(HoldingCatalogue.BoardEveryDays)
            };
            key = "reallife_hold_board_held";
            BuildAlerts(day);
            Changed();
            return true;
        }
    }
}

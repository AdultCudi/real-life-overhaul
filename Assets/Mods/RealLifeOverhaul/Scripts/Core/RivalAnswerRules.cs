namespace RealLifeOverhaul
{
    /// <summary>
    /// Who answers a rival's offer that the game itself made to one of the player's employees (EmployeeInstance.PoachByRival), and why it went unanswered when nobody did.
    /// The game gives three days to answer and then sends the employee to the rival, so an offer nobody answers in time is a person lost: the switch that matches offers
    /// by itself, the manager of the place on duty and the people chief each answer by their own limit, and what none of them may answer is the owner's. Game-free: EconomyCheck
    /// runs it. A few comparisons an hour for each open offer, which is nearly never one.
    /// </summary>
    public static class RivalAnswerRules
    {
        /// <summary>The share of the pay, per cent, the switch matches up to when the option that agrees raises is at 0: the switch on must never do nothing, which it did.</summary>
        public const int DefaultOfferLimit = 20;

        /// <summary>Who matched an offer.</summary>
        public enum By
        {
            Nobody = 0,    // nobody may: it waits for the owner's answer, and the game sends the person away when its days run out
            Auto = 1,      // the switch "Match rivals' offers automatically", within its limit
            Manager = 2,   // the manager of the place, on duty, within the pay band
            Chief = 3      // the people chief, once it has waited the policy's days, within the band and the room the approver has
        }

        /// <summary>Why an offer nobody matched went unmatched, for the notice and the report.</summary>
        public enum Why
        {
            None = 0,
            MatchOff = 1,    // the switch was off and no manager or chief was there to answer it
            OverLimit = 2,   // it asked more than every limit that could have matched it
            NobodyFree = 3   // somebody's limit covered it but they were off sick, on notice or not yet due under the policy's days
        }

        /// <summary>What is known of one offer and of who could answer it; every figure in one unit (pay now, and what the offer asks).</summary>
        public struct Desk
        {
            public bool AutoOn;            // the switch is on
            public bool AutoWithin;        // ...and the offer is within its limit
            public int Paid, Asked;        // the pay now and the pay the offer asks, in the unit the ceilings use
            public bool ManagerPost;       // the place has a manager whose work covers offers
            public bool ManagerFree;       // ...and who can decide now: on duty, the policy lets them
            public int ManagerCeiling;     // the most they match alone
            public string ManagerName;
            public bool ChiefPost;         // a people chief is in post and the policy lets them answer offers
            public bool ChiefDue;          // ...and the offer has waited the policy's days
            public int ChiefCeiling;       // the most they match
            public string ChiefName;
        }

        /// <summary>The limit the switch matches up to: the option when it is set, else <see cref="DefaultOfferLimit"/>. The switch on at 0 used to match nothing.</summary>
        public static int OfferLimit(int option, int most)
        {
            int limit = RivalMatchRules.Limit(option, most);
            return limit > 0 ? limit : System.Math.Min(DefaultOfferLimit, most);
        }

        /// <summary>
        /// The pay now and the pay an offer asks, in the Company's unit (hundredths an hour at today's prices, the raise on top: StaffFile.Paid = PaidWage.Cents(base, level, raise)),
        /// from the game's two wages in hundredths. Going is in that unit too, so ceilings compare with both.
        /// </summary>
        public static void Units(int baseWas, int baseAsked, int level, int raise, out int paid, out int asked)
        {
            paid = PaidWage.Cents(baseWas, level, raise);
            asked = PaidWage.Cents(baseAsked, level, raise);
        }

        /// <summary>Who matches the offer now, in the order the player would trust: the switch, the place's manager, the people chief.</summary>
        public static By Decide(in Desk d)
        {
            if (d.AutoOn && d.AutoWithin)
            {
                return By.Auto;
            }
            if (d.ManagerPost && d.ManagerFree && d.Asked <= d.ManagerCeiling)
            {
                return By.Manager;
            }
            if (d.ChiefPost && d.ChiefDue && d.Asked <= d.ChiefCeiling)
            {
                return By.Chief;
            }
            return By.Nobody;
        }

        /// <summary>Why <see cref="Decide"/> found nobody: the reason an employee is then lost to the offer is this one.</summary>
        public static Why WhyNot(in Desk d)
        {
            bool couldManager = d.ManagerPost && d.Asked <= d.ManagerCeiling, couldChief = d.ChiefPost && d.Asked <= d.ChiefCeiling;
            if ((couldManager && !d.ManagerFree) || (couldChief && !d.ChiefDue))
            {
                return Why.NobodyFree;
            }
            if (d.AutoOn || d.ManagerPost || d.ChiefPost)
            {
                return Why.OverLimit;
            }
            return Why.MatchOff;
        }

        /// <summary>The key of the words a reason is told in.</summary>
        public static string WhyKey(Why why)
        {
            switch (why)
            {
                case Why.OverLimit: return "reallife_rival_why_over";
                case Why.NobodyFree: return "reallife_rival_why_nobody";
                case Why.MatchOff: return "reallife_rival_why_off";
                default: return "reallife_rival_why_other";
            }
        }
    }

    /// <summary>
    /// The people lost to a rival's offer that nobody matched, counted by why and told once from the first hour of the day after, as <see cref="RivalMatchTally"/> tells the matches: a
    /// seven day absence leaves the whole week's to tell in one notice, none of it dropped. Game-free.
    /// </summary>
    public sealed class RivalLossTally
    {
        private int _day = -1;
        private readonly int[] _count = new int[4];
        private string _names = string.Empty;
        private int _named;

        public int Total => _count[1] + _count[2] + _count[3];

        /// <summary>Notes somebody lost on <paramref name="day"/> and why; the first few names are kept for the notice.</summary>
        public void Add(int day, RivalAnswerRules.Why why, string name)
        {
            _day = day;
            _count[(int)why & 3]++;
            if (_named < 3 && !string.IsNullOrEmpty(name))
            {
                _names += (_names.Length > 0 ? ", " : string.Empty) + name.Replace("|", string.Empty).Replace("~", string.Empty);
                _named++;
            }
        }

        /// <summary>The tally as a save keeps it ("v=1|day|other|off|over|nobody|names"); empty with nothing waiting to be told.</summary>
        public string Write()
        {
            if (Total + _count[0] == 0)
            {
                return string.Empty;
            }
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            return "v=1|" + _day.ToString(inv) + "|" + _count[0].ToString(inv) + "|" + _count[1].ToString(inv) + "|" + _count[2].ToString(inv) + "|" + _count[3].ToString(inv) + "|" + _names;
        }

        /// <summary>Takes the tally from a save's text, whatever was counted before it; a line that cannot be read leaves nothing waiting.</summary>
        public void Read(string text)
        {
            _day = -1;
            _names = string.Empty;
            _named = 0;
            System.Array.Clear(_count, 0, _count.Length);
            string[] x = (text ?? string.Empty).Split('|');
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            if (x.Length >= 7 && x[0] == "v=1" && int.TryParse(x[1], System.Globalization.NumberStyles.Integer, inv, out int day))
            {
                int[] n = new int[4];
                for (int i = 0; i < 4; i++)
                {
                    if (!int.TryParse(x[2 + i], System.Globalization.NumberStyles.Integer, inv, out n[i]) || n[i] < 0)
                    {
                        return;
                    }
                }
                _day = day;
                for (int i = 0; i < 4; i++)
                {
                    _count[i] = n[i];
                }
                _names = x[6];
                _named = _names.Length > 0 ? _names.Split(',').Length : 0;
            }
        }

        /// <summary>True, with what to say, once only: from the first hour of the day after the last loss, or any later day.</summary>
        public bool Take(int day, int hour, out int over, out int nobody, out int off, out string names)
        {
            over = nobody = off = 0;
            names = string.Empty;
            int total = Total + _count[0];
            if (total == 0 || (day == _day && hour < 1))
            {
                return false;
            }
            over = _count[(int)RivalAnswerRules.Why.OverLimit];
            nobody = _count[(int)RivalAnswerRules.Why.NobodyFree];
            off = _count[(int)RivalAnswerRules.Why.MatchOff] + _count[0];
            names = _names;
            System.Array.Clear(_count, 0, _count.Length);
            _names = string.Empty;
            _named = 0;
            return true;
        }
    }

    /// <summary>
    /// The offers nobody matched yet, kept from hour to hour so that one that runs out can be counted as lost, with the reason it was left. Game-free: the game's pass feeds it what it
    /// sees each hour, and EconomyCheck feeds it the same. Never saved: it is rebuilt from the game's own fields in the next hour of a loaded save.
    /// </summary>
    public sealed class RivalOfferLedger
    {
        /// <summary>The days the game gives an offer when its own field cannot be read.</summary>
        public const int UnknownDeadline = 3;

        /// <summary>One lost person, as the ledger hands them back.</summary>
        public struct Lost
        {
            public string Id, Name, Rival;
            public RivalAnswerRules.Why Why;
        }

        private sealed class Waiting
        {
            public string Name, Rival;
            public int OfferDay, Deadline;
            public RivalAnswerRules.Why Why;
        }

        private readonly System.Collections.Generic.Dictionary<string, Waiting> _open = new System.Collections.Generic.Dictionary<string, Waiting>(8);
        private readonly System.Collections.Generic.Dictionary<string, (RivalAnswerRules.Why Why, int Day)> _gone = new System.Collections.Generic.Dictionary<string, (RivalAnswerRules.Why, int)>(8);
        private readonly System.Collections.Generic.List<string> _ended = new System.Collections.Generic.List<string>(4);

        public int Count => _open.Count;
        public int Remembered => _gone.Count;

        public void Clear()
        {
            _open.Clear();
            _gone.Clear();
        }

        /// <summary>An offer nobody may match this hour. True the first time it is seen.</summary>
        public bool Track(string id, string name, string rival, int offerDay, int deadline, RivalAnswerRules.Why why)
        {
            bool first = !_open.TryGetValue(id, out Waiting w);
            if (first)
            {
                w = new Waiting { Name = name ?? string.Empty, Rival = rival ?? string.Empty };
                _open[id] = w;
            }
            w.Why = why;
            w.OfferDay = offerDay;
            w.Deadline = deadline;
            return first;
        }

        /// <summary>An offer that was matched: it is no longer waiting.</summary>
        public void Matched(string id)
        {
            _open.Remove(id);
        }

        /// <summary>The reason somebody who has just left was lost to an offer nobody matched; None for anybody else. Kept three days for the firms' reports.</summary>
        public RivalAnswerRules.Why ReasonOf(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return RivalAnswerRules.Why.None;
            }
            if (_gone.TryGetValue(id, out var gone))
            {
                return gone.Why;
            }
            return _open.TryGetValue(id, out Waiting w) ? w.Why : RivalAnswerRules.Why.None;
        }

        /// <summary>
        /// The hour's end: every waiting offer not seen open this hour is closed. Its days having run out and the person not being the player's any more, it is lost, counted in
        /// <paramref name="losses"/> and handed to <paramref name="told"/>; matched by the player's own press (they stay) or declined by them before the days ran out, it is let go.
        /// </summary>
        public int Close(System.Collections.Generic.HashSet<string> seen, System.Func<string, bool> stillHere, int day, RivalLossTally losses, System.Action<Lost> told)
        {
            int lost = 0;
            _ended.Clear();
            foreach (System.Collections.Generic.KeyValuePair<string, Waiting> pair in _open)
            {
                if (!seen.Contains(pair.Key))
                {
                    _ended.Add(pair.Key);
                }
            }
            for (int i = 0; i < _ended.Count; i++)
            {
                Waiting w = _open[_ended[i]];
                _open.Remove(_ended[i]);
                bool expired = w.OfferDay >= 0 && day > w.OfferDay + (w.Deadline > 0 ? w.Deadline : UnknownDeadline);
                if (!expired || stillHere(_ended[i]))
                {
                    continue;
                }
                losses.Add(day, w.Why, w.Name);
                _gone[_ended[i]] = (w.Why, day);
                lost++;
                told?.Invoke(new Lost { Id = _ended[i], Name = w.Name, Rival = w.Rival, Why = w.Why });
            }
            _ended.Clear();
            foreach (System.Collections.Generic.KeyValuePair<string, (RivalAnswerRules.Why Why, int Day)> pair in _gone)
            {
                if (day - pair.Value.Day > 3)
                {
                    _ended.Add(pair.Key);
                }
            }
            for (int i = 0; i < _ended.Count; i++)
            {
                _gone.Remove(_ended[i]);
            }
            _ended.Clear();
            return lost;
        }
    }
}

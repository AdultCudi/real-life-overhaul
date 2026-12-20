using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RealLifeOverhaul.Markets
{
    /// <summary>
    /// The market's journal, kept outside the save in a file per playthrough (MarketTapeFile), so the market is proof against
    /// loading: a day's secret is written here when first reached, never into the save, so a replayed day gives the same
    /// prices. After a load nothing is traded until the market is past the frontier. Plain lines, read once at load.
    ///     T1 id                   the header
    ///     D day secret            a day's secret, hexadecimal
    ///     V day n,n,n,...         the city on that day (MarketEnv in a fixed order)
    ///     E day phase kind a b    something that happened, applied after that phase
    ///     F day phase             the frontier; the last of these counts
    /// Each line of the compacted whole is kept as made, in its place (the days in order, the events as they came), so a
    /// save hands the writer the lines as they stand (<see cref="Lines"/>) instead of writing every day again; the text is
    /// the same as <see cref="Whole"/>'s to the byte. Cost: a line made once when its day or event is added, a save one
    /// array of the lines.
    /// </summary>
    public sealed class MarketTape
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private readonly Dictionary<int, ulong> _secrets = new Dictionary<int, ulong>(64);
        private readonly Dictionary<int, MarketEnv> _envs = new Dictionary<int, MarketEnv>(64);
        private readonly List<MarketEvent> _events = new List<MarketEvent>(32);
        private readonly HashSet<int> _traded = new HashSet<int>();   // days on which a player's trade is an event (a Going Public session)
        private readonly StringBuilder _pending = new StringBuilder(256);
        private readonly StringBuilder _whole = new StringBuilder(4096);   // the whole tape as written at a save, kept for the next
        private readonly List<int> _days = new List<int>(64);              // its days in order
        private readonly StringBuilder _line = new StringBuilder(256);     // one line being made
        private readonly List<int> _secretDays = new List<int>(64);        // the whole's lines as they stand: the secrets' days in order...
        private readonly List<string> _secretLines = new List<string>(64);
        private readonly List<int> _envDays = new List<int>(64);           // ...the city's days in order...
        private readonly List<string> _envLines = new List<string>(64);
        private readonly List<string> _eventLines = new List<string>(32);  // ...and the events in the order they came, as _events

        public ulong Id { get; private set; }
        public int FrontierDay { get; private set; }
        public int FrontierPhase { get; private set; }
        public long Frontier => MarketState.Time(FrontierDay, FrontierPhase);
        public int Days => _secrets.Count;

        /// <summary>Counts every change to the tape and every line given to its file: unchanged since a save, the file is still that save's whole.</summary>
        public long Changes { get; private set; }

        /// <summary>Lines written since the last <see cref="TakePending"/>, to be appended to the file.</summary>
        public bool HasPending => _pending.Length > 0;

        public MarketTape(ulong id)
        {
            Id = id;
        }

        public bool Secret(int day, out ulong secret)
        {
            return _secrets.TryGetValue(day, out secret);
        }

        public void AddSecret(int day, ulong secret)
        {
            if (_secrets.ContainsKey(day))
            {
                return;
            }
            _secrets[day] = secret;
            KeepSecret(day, secret);
        }

        public bool Env(int day, out MarketEnv env)
        {
            return _envs.TryGetValue(day, out env);
        }

        public void AddEnv(int day, in MarketEnv env)
        {
            if (_envs.ContainsKey(day))
            {
                return;
            }
            _envs[day] = env;
            KeepEnv(day, env);
        }

        /// <summary>The events recorded for a moment, applied after the phase, into a list.</summary>
        public void EventsAt(int day, int phase, List<MarketEvent> into)
        {
            for (int i = 0; i < _events.Count; i++)
            {
                if (_events[i].Day == day && _events[i].Phase == phase)
                {
                    into.Add(_events[i]);
                }
            }
        }

        /// <summary>True for a day played in a Going Public session with a trade in it: its trades' moves are the tape's.</summary>
        public bool Traded(int day)
        {
            return _traded.Contains(day);
        }

        /// <summary>A day's secret from the host's tape, which a guest follows, in place of whatever was here.</summary>
        public void SetSecret(int day, ulong secret)
        {
            if (_secrets.TryGetValue(day, out ulong had) && had == secret)
            {
                return;
            }
            _secrets[day] = secret;
            KeepSecret(day, secret);
        }

        public void SetEnv(int day, in MarketEnv env)
        {
            _envs[day] = env;
            KeepEnv(day, env);
        }

        /// <summary>
        /// Every event from a moment on, forgotten: what a guest played alone after it last followed is not the host's. The furthest moment comes back with them, as the host tells how far it
        /// is now: what a copy knew beyond that is of days the guest played alone, or of a run the host has left by a load.
        /// </summary>
        public void Forget(long from)
        {
            if (Frontier > from)
            {
                FrontierDay = (int)(from / 100);
                FrontierPhase = (int)(from % 100);
            }
            _events.RemoveAll(e => MarketState.Time(e.Day, e.Phase) >= from);
            _traded.Clear();
            for (int i = 0; i < _events.Count; i++)
            {
                if (_events[i].Kind == MarketInputs.EventTrade)
                {
                    _traded.Add(_events[i].Day);
                }
            }
            KeepEventLines();
            Changes++;
        }

        /// <summary>
        /// What the player's own company booked from a moment on (<see cref="MarketEvent.Books"/>), forgotten: a save is loaded, and the run that sold a business or paid for an audit after that
        /// moment is left behind. Played again its price would be shared out of cash nobody paid in, and once more when the business is sold in this run. A walk over the events, once at a load.
        /// </summary>
        public void ForgetBooks(long from)
        {
            if (_events.RemoveAll(e => e.Books && MarketState.Time(e.Day, e.Phase) >= from) > 0)
            {
                KeepEventLines();
                Changes++;
            }
        }

        /// <summary>
        /// The tape from a day on, as file lines: what a guest needs to play the host's market from that day. Its furthest moment is the host's own, <paramref name="now"/>: a host that plays
        /// days again after a load puts its own companies' days right as it comes to them, and a guest ahead of it would play them as they were.
        /// </summary>
        public string From(int day, long now = long.MaxValue)
        {
            var t = new StringBuilder(256);
            var days = new List<int>(_secrets.Keys);
            days.Sort();
            for (int i = 0; i < days.Count; i++)
            {
                if (days[i] >= day)
                {
                    AppendSecret(t, days[i], _secrets[days[i]]);
                }
            }
            foreach (KeyValuePair<int, MarketEnv> env in _envs)
            {
                if (env.Key >= day)
                {
                    AppendEnv(t, env.Key, env.Value);
                }
            }
            for (int i = 0; i < _events.Count; i++)
            {
                MarketEvent e = _events[i];
                if (e.Day >= day)
                {
                    AppendEvent(t, e);
                }
            }
            long until = Math.Min(now, Frontier);
            t.Append("F ").Append((until / 100).ToString(Inv)).Append(' ').Append((until % 100).ToString(Inv)).Append('\n');
            return t.ToString();
        }

        public void AddEvent(in MarketEvent e)
        {
            _events.Add(e);
            if (e.Kind == MarketInputs.EventTrade)
            {
                _traded.Add(e.Day);
            }
            _line.Length = 0;
            AppendEvent(_line, e);
            string line = _line.ToString();
            _eventLines.Add(line);
            _pending.Append(line);
            Changes++;
        }

        /// <summary>Only ever forwards.</summary>
        public void Reach(int day, int phase, bool write)
        {
            if (MarketState.Time(day, phase) <= Frontier)
            {
                return;
            }
            FrontierDay = day;
            FrontierPhase = phase;
            Changes++;
            if (write)
            {
                WriteFrontier();
            }
        }

        public void WriteFrontier()
        {
            AppendFrontier(_pending);
            Changes++;
        }

        public string TakePending()
        {
            string text = _pending.ToString();
            _pending.Length = 0;
            return text;
        }

        /// <summary>The whole tape as a file, compacted.</summary>
        public string Whole()
        {
            StringBuilder t = _whole;
            t.Length = 0;
            t.Append("T1 ").Append(Id.ToString("X16", Inv)).Append('\n');
            List<int> days = _days;
            days.Clear();
            days.AddRange(_secrets.Keys);
            days.Sort();
            for (int i = 0; i < days.Count; i++)
            {
                AppendSecret(t, days[i], _secrets[days[i]]);
            }
            List<int> envDays = _days;
            envDays.Clear();
            envDays.AddRange(_envs.Keys);
            envDays.Sort();
            for (int i = 0; i < envDays.Count; i++)
            {
                AppendEnv(t, envDays[i], _envs[envDays[i]]);
            }
            for (int i = 0; i < _events.Count; i++)
            {
                MarketEvent e = _events[i];
                AppendEvent(t, e);
            }
            AppendFrontier(t);
            _pending.Length = 0;
            return t.ToString();
        }

        /// <summary>
        /// The whole tape as a file, as <see cref="Whole"/> writes it to the byte, in the lines kept as they were made: the
        /// header, the secrets and the city by day, the events, the frontier. What is pending is in it, as in the whole.
        /// </summary>
        public string[] Lines()
        {
            var lines = new string[2 + _secretLines.Count + _envLines.Count + _eventLines.Count];
            int at = 0;
            _line.Length = 0;
            lines[at++] = _line.Append("T1 ").Append(Id.ToString("X16", Inv)).Append('\n').ToString();
            _secretLines.CopyTo(lines, at);
            at += _secretLines.Count;
            _envLines.CopyTo(lines, at);
            at += _envLines.Count;
            _eventLines.CopyTo(lines, at);
            at += _eventLines.Count;
            _line.Length = 0;
            AppendFrontier(_line);
            lines[at] = _line.ToString();
            _pending.Length = 0;
            return lines;
        }

        // A day's secret's line, kept in its day's place and given to the file.
        private void KeepSecret(int day, ulong secret)
        {
            _line.Length = 0;
            AppendSecret(_line, day, secret);
            string line = _line.ToString();
            Place(_secretDays, _secretLines, day, line);
            _pending.Append(line);
            Changes++;
        }

        private void KeepEnv(int day, in MarketEnv env)
        {
            _line.Length = 0;
            AppendEnv(_line, day, env);
            string line = _line.ToString();
            Place(_envDays, _envLines, day, line);
            _pending.Append(line);
            Changes++;
        }

        // A day's line in its place: in place of the day's line there, or put in among the days in order (at the end, as a rule).
        private static void Place(List<int> days, List<string> lines, int day, string line)
        {
            int at = days.Count == 0 || days[days.Count - 1] < day ? ~days.Count : days.BinarySearch(day);
            if (at >= 0)
            {
                lines[at] = line;
                return;
            }
            days.Insert(~at, day);
            lines.Insert(~at, line);
        }

        // The events' lines made again from the events: after some are forgotten.
        private void KeepEventLines()
        {
            _eventLines.Clear();
            for (int i = 0; i < _events.Count; i++)
            {
                _line.Length = 0;
                AppendEvent(_line, _events[i]);
                _eventLines.Add(_line.ToString());
            }
        }

        // Every kept line made from what was read: once, at a load.
        private void KeepAllLines()
        {
            _secretDays.Clear();
            _secretLines.Clear();
            _secretDays.AddRange(_secrets.Keys);
            _secretDays.Sort();
            for (int i = 0; i < _secretDays.Count; i++)
            {
                _line.Length = 0;
                AppendSecret(_line, _secretDays[i], _secrets[_secretDays[i]]);
                _secretLines.Add(_line.ToString());
            }
            _envDays.Clear();
            _envLines.Clear();
            _envDays.AddRange(_envs.Keys);
            _envDays.Sort();
            for (int i = 0; i < _envDays.Count; i++)
            {
                _line.Length = 0;
                AppendEnv(_line, _envDays[i], _envs[_envDays[i]]);
                _envLines.Add(_line.ToString());
            }
            KeepEventLines();
        }

        /// <summary>A tape read back from its file; a tape of another id, or none, is an empty tape of this id.</summary>
        public static MarketTape Read(ulong id, string text)
        {
            var tape = new MarketTape(id);
            if (string.IsNullOrEmpty(text))
            {
                return tape;
            }
            string[] lines = text.Split('\n');
            bool ours = false;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length < 3)
                {
                    continue;
                }
                string[] f = line.Split(' ');
                try
                {
                    switch (f[0])
                    {
                        case "T1":
                            ours = f.Length > 1 && ulong.TryParse(f[1], NumberStyles.HexNumber, Inv, out ulong had) && had == id;
                            break;
                        case "D":
                            if (ours && f.Length > 2 && int.TryParse(f[1], NumberStyles.Integer, Inv, out int day) && ulong.TryParse(f[2], NumberStyles.HexNumber, Inv, out ulong secret)
                                && !tape._secrets.ContainsKey(day))
                            {
                                tape._secrets[day] = secret;
                            }
                            break;
                        case "V":
                            if (ours && f.Length > 2 && int.TryParse(f[1], NumberStyles.Integer, Inv, out int envDay) && !tape._envs.ContainsKey(envDay)
                                && ReadEnv(f[2], out MarketEnv env))
                            {
                                tape._envs[envDay] = env;
                            }
                            break;
                        case "E":
                            if (ours && f.Length > 5)
                            {
                                var e = new MarketEvent { Day = Int(f[1]), Phase = Int(f[2]), Kind = Int(f[3]), A = Int(f[4]), B = Int(f[5]) };
                                tape._events.Add(e);
                                if (e.Kind == MarketInputs.EventTrade)
                                {
                                    tape._traded.Add(e.Day);
                                }
                            }
                            break;
                        case "F":
                            if (ours && f.Length > 2)
                            {
                                int fd = Int(f[1]), fp = Int(f[2]);
                                if (MarketState.Time(fd, fp) > tape.Frontier && fp >= 0 && fp <= MarketCatalogue.PhaseClose)
                                {
                                    tape.FrontierDay = fd;
                                    tape.FrontierPhase = fp;
                                }
                            }
                            break;
                    }
                }
                catch (Exception)
                {
                    // a damaged line is passed over
                }
            }
            tape.KeepAllLines();
            return tape;
        }

        private static void AppendSecret(StringBuilder t, int day, ulong secret)
        {
            t.Append("D ").Append(day.ToString(Inv)).Append(' ').Append(secret.ToString("X16", Inv)).Append('\n');
        }

        private static void AppendEnv(StringBuilder t, int day, in MarketEnv env)
        {
            t.Append("V ").Append(day.ToString(Inv)).Append(' ');
            WriteEnv(t, env);
            t.Append('\n');
        }

        private static void AppendEvent(StringBuilder t, in MarketEvent e)
        {
            t.Append("E ").Append(e.Day.ToString(Inv)).Append(' ').Append(e.Phase.ToString(Inv)).Append(' ').Append(e.Kind.ToString(Inv)).Append(' ')
                .Append(e.A.ToString(Inv)).Append(' ').Append(e.B.ToString(Inv)).Append('\n');
        }

        private void AppendFrontier(StringBuilder t)
        {
            t.Append("F ").Append(FrontierDay.ToString(Inv)).Append(' ').Append(FrontierPhase.ToString(Inv)).Append('\n');
        }

        private static int Int(string text)
        {
            return int.TryParse(text, NumberStyles.Integer, Inv, out int value) ? value : 0;
        }

        public static void WriteEnv(StringBuilder t, in MarketEnv e)
        {
            t.Append(e.Cycle.ToString(Inv)).Append(',').Append(e.RateBp.ToString(Inv)).Append(',').Append(e.RateNextBp.ToString(Inv)).Append(',').Append(e.InflationBp.ToString(Inv))
                .Append(',').Append(e.PriceLevel.ToString(Inv)).Append(',').Append(e.DistrictIncome.ToString(Inv)).Append(',').Append(e.Levers.ToString(Inv)).Append(',')
                .Append(e.Campaign.ToString(Inv)).Append(',').Append(e.Elections.ToString(Inv)).Append(',').Append(e.Sky.ToString(Inv)).Append(',').Append(e.Spell.ToString(Inv))
                .Append(',').Append(e.Event.ToString(Inv)).Append(',').Append(e.Crimes.ToString(Inv)).Append(',').Append(e.BreakIns.ToString(Inv)).Append(',')
                .Append(e.Fires.ToString(Inv)).Append(',').Append(e.Accidents.ToString(Inv)).Append(',').Append(e.RivalMood.ToString(Inv));
            for (int k = 0; k < MarketEnv.SupplyKinds; k++)
            {
                t.Append(',').Append((e.Supply != null && k < e.Supply.Length ? e.Supply[k] : 1000).ToString(Inv));
            }
            int trades = e.TradeOf != null && e.TradeSales != null ? Math.Min(e.Trades, Math.Min(e.TradeOf.Length, e.TradeSales.Length)) : 0;
            t.Append(',').Append(trades.ToString(Inv));
            for (int i = 0; i < trades; i++)
            {
                t.Append(',').Append(e.TradeOf[i].ToString(Inv)).Append(',').Append(e.TradeSales[i].ToString(Inv));
            }
            // A player's own company's day, only while there is one; a day without is written as before.
            int firms = e.Firms > 0 && e.FirmStock != null && e.FirmRev != null && e.FirmProfit != null && e.FirmDebt != null
                ? Math.Min(Math.Min(e.Firms, MarketEnv.FirmsMost), Math.Min(Math.Min(e.FirmStock.Length, e.FirmRev.Length), Math.Min(e.FirmProfit.Length, e.FirmDebt.Length))) : 0;
            if (e.OwnDays > 0 || e.OwnStanding >= 0 || e.OwnDebt != 0 || e.OwnPress != 0 || e.OwnScandal != 0 || firms > 0)
            {
                t.Append(',').Append(e.OwnFrom.ToString(Inv)).Append(',').Append(e.OwnDays.ToString(Inv)).Append(',').Append(e.OwnRev.ToString(Inv)).Append(',')
                    .Append(e.OwnProfit.ToString(Inv)).Append(',').Append(e.OwnStanding.ToString(Inv)).Append(',').Append(e.OwnPress.ToString(Inv)).Append(',')
                    .Append(e.OwnScandal.ToString(Inv)).Append(',').Append(e.OwnDebt.ToString(Inv));
            }
            // The firms that listed on their own, after those eight columns (always there when these are): their count and window, then a stock, its takings, profit and debt each.
            if (firms > 0)
            {
                t.Append(',').Append(firms.ToString(Inv)).Append(',').Append(e.FirmFrom.ToString(Inv)).Append(',').Append(e.FirmDays.ToString(Inv));
                for (int i = 0; i < firms; i++)
                {
                    t.Append(',').Append(e.FirmStock[i].ToString(Inv)).Append(',').Append(e.FirmRev[i].ToString(Inv)).Append(',').Append(e.FirmProfit[i].ToString(Inv)).Append(',')
                        .Append(e.FirmDebt[i].ToString(Inv));
                }
            }
        }

        public static bool ReadEnv(string text, out MarketEnv e)
        {
            e = MarketEnv.Quiet();
            string[] f = text.Split(',');
            if (f.Length < 17 + MarketEnv.SupplyKinds + 1)
            {
                return false;
            }
            e.Cycle = Clamp(Int(f[0]), 0, 3);
            e.RateBp = Clamp(Int(f[1]), -500, 3000);
            e.RateNextBp = Clamp(Int(f[2]), -300, 300);
            e.InflationBp = Clamp(Int(f[3]), -500, 3000);
            e.PriceLevel = Clamp(Int(f[4]), 100, 10000);
            e.DistrictIncome = Clamp(Int(f[5]), 300, 3000);
            e.Levers = Math.Max(0, Int(f[6]));
            e.Campaign = Int(f[7]) != 0 ? 1 : 0;
            e.Elections = Math.Max(0, Int(f[8]));
            e.Sky = Clamp(Int(f[9]), 0, 2);
            e.Spell = Clamp(Int(f[10]), 0, 3);
            e.Event = Clamp(Int(f[11]), 0, 7);
            e.Crimes = Clamp(Int(f[12]), 0, 1000);
            e.BreakIns = Clamp(Int(f[13]), 0, 1000);
            e.Fires = Clamp(Int(f[14]), 0, 1000);
            e.Accidents = Clamp(Int(f[15]), 0, 1000);
            e.RivalMood = Clamp(Int(f[16]), 0, 1000);
            for (int k = 0; k < MarketEnv.SupplyKinds; k++)
            {
                e.Supply[k] = Clamp(Int(f[17 + k]), 300, 3000);
            }
            int at = 17 + MarketEnv.SupplyKinds;
            int trades = Clamp(Int(f[at]), 0, MarketEnv.TradesMost);
            e.Trades = 0;
            for (int i = 0; i < trades && at + 2 + i * 2 < f.Length; i++)
            {
                e.TradeOf[i] = Int(f[at + 1 + i * 2]);
                e.TradeSales[i] = Math.Max(0, Int(f[at + 2 + i * 2]));
                e.Trades++;
            }
            int own = at + 1 + trades * 2;
            if (own + 7 < f.Length)
            {
                e.OwnFrom = Int(f[own]);
                e.OwnDays = Clamp(Int(f[own + 1]), 0, 400);
                e.OwnRev = Math.Max(0L, Long(f[own + 2]));
                e.OwnProfit = Long(f[own + 3]);
                e.OwnStanding = Clamp(Int(f[own + 4]), -1, 100);
                e.OwnPress = Clamp(Int(f[own + 5]), -10000, 10000);
                e.OwnScandal = Clamp(Int(f[own + 6]), 0, 10);
                e.OwnDebt = Math.Max(0L, Long(f[own + 7]));
                int firm = own + 8;
                int firms = firm + 2 < f.Length ? Clamp(Int(f[firm]), 0, MarketEnv.FirmsMost) : 0;
                if (firms > 0 && firm + 3 + firms * 4 <= f.Length)
                {
                    e.FirmFrom = Int(f[firm + 1]);
                    e.FirmDays = Clamp(Int(f[firm + 2]), 0, 400);
                    e.FirmStock = new int[firms];
                    e.FirmRev = new long[firms];
                    e.FirmProfit = new long[firms];
                    e.FirmDebt = new long[firms];
                    for (int i = 0; i < firms; i++)
                    {
                        int column = firm + 3 + i * 4;
                        e.FirmStock[i] = Int(f[column]);
                        e.FirmRev[i] = Math.Max(0L, Long(f[column + 1]));
                        e.FirmProfit[i] = Long(f[column + 2]);
                        e.FirmDebt[i] = Math.Max(0L, Long(f[column + 3]));
                    }
                    e.Firms = firms;
                }
            }
            return true;
        }

        private static long Long(string text)
        {
            return long.TryParse(text, NumberStyles.Integer, Inv, out long value) ? value : 0L;
        }

        private static int Clamp(int value, int least, int most)
        {
            return value < least ? least : value > most ? most : value;
        }
    }
}

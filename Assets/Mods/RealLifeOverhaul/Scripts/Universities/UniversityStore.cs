using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RealLifeOverhaul.Universities
{
    /// <summary>
    /// The universities' line in the save, game-free: one line under <see cref="Key"/>, "v=1^a:opened|last day^u:records^l:records^n:news", records divided by ';' and
    /// fields by '|' in the order <see cref="Write"/> joins them. A newer version adds fields at the end of a record or a part with a new letter:
    /// this reader skips what it does not know and bounds every figure. The player's universities (part u) are named by their academy's place key (street
    /// and number), never the building object; the city's own five (part l) by "#" and their number in the catalogue, the news the City Ledger may still print
    /// (part n) by day, kind, place and three figures. A record of the league's among the player's is passed over. A line with no part l is an older one: the
    /// league starts from the catalogue. COST: a parse at a load, a write at a save.
    /// </summary>
    public static class UniversityStore
    {
        public const string Key = "reallife:universities";
        public const string TestKey = "reallife:universities_before_tests";
        public const int Version = 1;

        // A university's record in version 1: the place and 28 figures (the last is what the last results day moved of integrity);
        // a 30th is its account (league only), a 31st and 32nd its rank and the league's size.
        private const int Fields = 29;
        internal const int FilesMost = 64;  // a damaged line may not make thousands; UniState.AddFile drops the oldest withdrawn file first, so every charter is kept
        public const int OfferedMost = 64; // the academies whose last charter notice day is kept (part o, appended in a later version; an older line has none)
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>The state of this save; a new one when it has none; null when its line cannot be read (it is then kept as it is).</summary>
        public static UniState Load(Dictionary<string, string> data, string key, out int version)
        {
            version = 0;
            if (data == null || !data.TryGetValue(key, out string text) || string.IsNullOrEmpty(text))
            {
                return new UniState();
            }
            return SaveLines.Checked(data, key, Read(text, out version), version, Version);
        }

        /// <summary>The line read; null when it is not a line of this store.</summary>
        public static UniState Read(string text, out int version)
        {
            version = 0;
            if (string.IsNullOrEmpty(text) || !text.StartsWith("v=", StringComparison.Ordinal))
            {
                return null;
            }
            string[] parts = text.Split('^');
            if (!int.TryParse(parts[0].Substring(2), NumberStyles.Integer, Inv, out version) || version < 1)
            {
                return null;
            }
            var state = new UniState();
            for (int p = 1; p < parts.Length; p++)
            {
                string part = parts[p];
                if (part.StartsWith("a:", StringComparison.Ordinal))
                {
                    string[] a = part.Substring(2).Split('|');
                    state.Opened = Whole(a, 0, 0, 0, int.MaxValue);
                    state.LastDay = Whole(a, 1, 0, 0, int.MaxValue);
                }
                else if (part.StartsWith("u:", StringComparison.Ordinal) && part.Length > 2)
                {
                    foreach (string record in part.Substring(2).Split(';'))
                    {
                        ReadFile(record, state);
                    }
                }
                else if (part.StartsWith("l:", StringComparison.Ordinal) && part.Length > 2)
                {
                    ReadLeague(part.Substring(2), state);
                }
                else if (part.StartsWith("o:", StringComparison.Ordinal) && part.Length > 2)
                {
                    foreach (string record in part.Substring(2).Split(';'))
                    {
                        string[] o = record.Split('|');
                        int day = Whole(o, 1, 0, 0, int.MaxValue);
                        if (o.Length >= 2 && o[0].Length > 0 && day > 0 && state.OfferToldDay.Count < OfferedMost)
                        {
                            state.OfferToldDay[o[0]] = day;
                        }
                    }
                }
                else if (part.StartsWith("n:", StringComparison.Ordinal) && part.Length > 2)
                {
                    foreach (string record in part.Substring(2).Split(';'))
                    {
                        ReadNews(record, state);
                    }
                }
            }
            return state;
        }

        // The league's records: each names its university by "#" and its number; a number repeated or out of range is passed over, one missing starts from the catalogue.
        private static void ReadLeague(string text, UniState state)
        {
            var league = new UniFile[UniversityLeague.Count];
            foreach (string record in text.Split(';'))
            {
                UniFile u = ReadRecord(record.Split('|'));
                int id = u != null ? UniversityLeague.IdOf(u.Place) : -1;
                if (id >= 0 && league[id] == null)
                {
                    league[id] = u;
                }
            }
            for (int i = 0; i < league.Length; i++)
            {
                league[i] = league[i] ?? UniversityLeague.Start(i);
            }
            state.League = league;
        }

        // One piece of news: day, kind, place and three figures; a short or unknown one is passed over, at most as many as the paper keeps.
        private static void ReadNews(string record, UniState state)
        {
            string[] f = record.Split('|');
            int kind = Whole(f, 1, 0, 0, 100), day = Whole(f, 0, 0, 0, int.MaxValue);
            if (f.Length < 6 || day < 1 || kind < UniversityLeague.NewsChartered || kind > UniversityLeague.NewsWithdrawn || state.News.Count >= UniversityLeague.NewsKeep)
            {
                return;
            }
            state.News.Add(new UniNews { Day = day, Kind = kind, Place = f[2], Value = Whole(f, 3, 0, -1000000, 1000000),
                Other = Whole(f, 4, 0, -1000000, 1000000), Count = Whole(f, 5, 0, -1000000, 1000000) });
        }

        // A player's university's record; a record of the league's ('#'), a short one or a repeated place is passed over.
        private static void ReadFile(string record, UniState state)
        {
            string[] f = record.Split('|');
            if (f.Length < Fields || f[0].Length == 0 || f[0][0] == '#' || state.Files.Count >= FilesMost || state.Find(f[0]) != null)
            {
                return;
            }
            state.Files.Add(ReadRecord(f));
        }

        // A university's record as its fields: every figure bounded; null when it is too short or has no place.
        private static UniFile ReadRecord(string[] f)
        {
            if (f.Length < Fields || f[0].Length == 0)
            {
                return null;
            }
            return new UniFile
            {
                Place = f[0],
                Chartered = Whole(f, 1, 0, 0, int.MaxValue),
                Focus = Whole(f, 2, (int)UniFocus.Teaching, 0, (int)UniFocus.Careers),
                Places = Whole(f, 3, UniversityRules.PlacesStart, 0, UniversityRules.PlacesMost),
                Students = Whole(f, 4, 0, 0, UniversityRules.PlacesMost),
                Waiting = Whole(f, 5, 0, 0, 100000),
                Fee = Whole(f, 6, UniversityRules.FairFee, UniversityRules.FeeLeast, UniversityRules.FeeMost),
                Staff = Whole(f, 7, 0, 0, 100000),
                Skill = Whole(f, 8, 0, 0, 100),
                Head = Whole(f, 9, 0, 0, 100),
                Scholar = Whole(f, 10, 0, 0, UniversityRules.ScholarMost),
                Marking = Whole(f, 11, (int)UniMarking.Fair, 0, (int)UniMarking.Generous),
                Name = Whole(f, 12, UniversityRules.StartName, 0, 1000),
                Results = Whole(f, 13, -1, -1, 100),
                Earned = Whole(f, 14, -1, -1, 100),
                Accreditation = Whole(f, 15, 0, 0, (int)UniAccreditation.Probation),
                Probation = Whole(f, 16, 0, 0, 10000),
                Lecture = Whole(f, 17, 0, 0, UniversityRules.LectureYearMost),
                BoardTerm = Whole(f, 18, -1, -1, int.MaxValue),
                Term = Whole(f, 19, -1, -1, int.MaxValue),
                Year = Whole(f, 20, 0, 0, int.MaxValue),
                ResultsOn = Whole(f, 21, 0, 0, int.MaxValue),
                GraduatedYear = Whole(f, 22, 0, 0, int.MaxValue),
                Audit = Whole(f, 23, 0, 0, int.MaxValue),
                Gone = Whole(f, 24, 0, 0, 100000),
                StandNeighbourhood = Whole(f, 25, 0, -UniversityRules.FameDayMost, UniversityRules.FameDayMost),
                StandCustomers = Whole(f, 26, 0, -UniversityRules.FameDayMost, UniversityRules.FameDayMost),
                StandPress = Whole(f, 27, 0, -1000, 1000),
                StandIntegrity = Whole(f, 28, 0, -UniversityRules.FameDayMost, UniversityRules.FameDayMost),
                Cash = Money(f, 29),
                Rank = Whole(f, 30, 0, 0, 1000),
                Rivals = Whole(f, 31, 0, 0, 1000)
            };
        }

        /// <summary>The line for the state.</summary>
        public static string Write(UniState state)
        {
            var t = new StringBuilder(400);
            t.Append("v=").Append(Version.ToString(Inv));
            t.Append("^a:").Append(state.Opened.ToString(Inv)).Append('|').Append(state.LastDay.ToString(Inv));
            if (state.Files.Count > 0)
            {
                t.Append("^u:");
                for (int i = 0; i < state.Files.Count && i < FilesMost; i++)
                {
                    t.Append(i > 0 ? ";" : string.Empty);
                    Record(t, state.Files[i]);
                }
            }
            if (state.League != null)
            {
                t.Append("^l:");
                for (int i = 0; i < UniversityLeague.Count; i++)
                {
                    t.Append(i > 0 ? ";" : string.Empty);
                    UniFile u = state.League[i] ?? UniversityLeague.Start(i);
                    u.Place = UniversityLeague.PlaceOf(i);
                    Record(t, u);
                }
            }
            if (state.News.Count > 0)
            {
                t.Append("^n:");
                for (int i = 0; i < state.News.Count && i < UniversityLeague.NewsKeep; i++)
                {
                    UniNews n = state.News[i];
                    t.Append(i > 0 ? ";" : string.Empty).Append(n.Day.ToString(Inv)).Append('|').Append(n.Kind.ToString(Inv)).Append('|').Append(Clean(n.Place)).Append('|')
                        .Append(n.Value.ToString(Inv)).Append('|').Append(n.Other.ToString(Inv)).Append('|').Append(n.Count.ToString(Inv));
                }
            }
            if (state.OfferToldDay.Count > 0)
            {
                t.Append("^o:");
                int written = 0;
                foreach (KeyValuePair<string, int> told in state.OfferToldDay)
                {
                    if (written >= OfferedMost)
                    {
                        break;
                    }
                    t.Append(written++ > 0 ? ";" : string.Empty).Append(Clean(told.Key)).Append('|').Append(told.Value.ToString(Inv));
                }
            }
            return t.ToString();
        }

        // One university's record: its place, the figures in order, integrity's, and its account.
        private static void Record(StringBuilder t, UniFile u)
        {
            t.Append(Clean(u.Place));
            Add(t, u.Chartered, u.Focus, u.Places, u.Students, u.Waiting, u.Fee, u.Staff, u.Skill, u.Head, u.Scholar, u.Marking, u.Name, u.Results, u.Earned, u.Accreditation,
                u.Probation, u.Lecture, u.BoardTerm, u.Term, u.Year, u.ResultsOn, u.GraduatedYear, u.Audit, u.Gone, u.StandNeighbourhood, u.StandCustomers, u.StandPress);
            t.Append('|').Append(u.StandIntegrity.ToString(Inv));   // field 28: what the last results day moved of integrity (the line's own spare until then)
            t.Append('|').Append(u.Cash.ToString(Inv)).Append('|').Append(u.Rank.ToString(Inv)).Append('|').Append(u.Rivals.ToString(Inv));
        }

        private static void Add(StringBuilder t, params int[] values)
        {
            for (int i = 0; i < values.Length; i++)
            {
                t.Append('|').Append(values[i].ToString(Inv));
            }
        }

        /// <summary>A place key as the line keeps it: the line's own separators left out.</summary>
        public static string Clean(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }
            var t = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c != ';' && c != '|' && c != '^')
                {
                    t.Append(c);
                }
            }
            return t.ToString();
        }

        // A whole account at the start's prices, bounded.
        private static long Money(string[] f, int at)
        {
            if (at >= f.Length || !long.TryParse(f[at], NumberStyles.Integer, Inv, out long v))
            {
                return 0;
            }
            return v < -UniversityLeague.CashLimit ? -UniversityLeague.CashLimit : v > UniversityLeague.CashLimit ? UniversityLeague.CashLimit : v;
        }

        private static int Whole(string[] f, int at, int otherwise, int least, int most)
        {
            if (at >= f.Length || !int.TryParse(f[at], NumberStyles.Integer, Inv, out int v))
            {
                return otherwise;
            }
            return v < least ? least : v > most ? most : v;
        }
    }
}

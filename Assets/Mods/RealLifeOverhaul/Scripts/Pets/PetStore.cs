using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RealLifeOverhaul.Pets
{
    /// <summary>
    /// The pets in the save: one line of modData under <see cref="Key"/>, game-free.
    ///
    ///     v=1^h:seed|lastDay|lastStamp|nextId|meals|due|dueDay|...^p:pet;pet^m:memory;memory^i:insurance^s:shows^c:counter^w:home^k:claim;claim
    ///
    /// Parts are divided by '^' and begin with a letter and a colon; records inside a part by ';', fields by '|', and a name is escaped so no name can break a record. Every
    /// field has its place for good: a pet's name is its 34th field and a memory's its 7th, so a newer version adds fields at the end of a record, or a part with a new letter,
    /// and this reader takes what it knows and puts every figure inside its bounds. A save from before the feature has no line at all. Every number is written and read in the
    /// invariant culture.
    /// </summary>
    public static class PetStore
    {
        public const string Key = "reallife:pets";
        public const int Version = 1;
        public const int PetFields = 35, NameAt = 33;   // a pet's fields as they are written, and the place of its name
        public const int PetLeast = 34;                 // ...and the fields of the first version, the least a pet is read from
        public const int PlaceMost = 96;

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static PetSave Load(Dictionary<string, string> data, out int version)
        {
            version = 0;
            if (data == null || !data.TryGetValue(Key, out string text) || string.IsNullOrEmpty(text))
            {
                return null;
            }
            return SaveLines.Checked(data, Key, Read(text, out version), version, Version);   // (a line that cannot be read is kept as it is: Core/SaveLines)
        }

        public static string Write(PetSave s)
        {
            var t = new StringBuilder(200 + s.Pets.Count * 130 + s.Memories.Count * 48 + s.Claims.Count * 32);
            t.Append("v=").Append(Version).Append("^h:");
            Join(t, s.Seed, s.LastDay, s.LastStamp, s.NextId, s.Meals, s.Due, s.DueDay, s.Told, s.RemarkDay, s.Metres, s.Lost, s.Deposit, s.Helpers, s.OfferWeek, s.OfferTaken,
                s.LandlordDay);
            if (s.Pets.Count > 0)
            {
                t.Append("^p:");
                for (int i = 0; i < s.Pets.Count; i++)
                {
                    PetRecord p = s.Pets[i];
                    t.Append(i > 0 ? ";" : string.Empty);
                    Join(t, p.Id, p.Kind, p.Male ? 1 : 0, p.Born, p.Adopted, p.LifeDays, p.TraitA, p.TraitB, p.Food, p.Fun, p.Coat, p.Mess, p.Health, p.Bond, p.Training, p.Ill, p.IllSince,
                        p.LastCheck, p.JabsUntil, p.LastFed, p.LastPlay, p.LastGroom, p.LastWalk, p.LastTouch, p.Walks, p.Metres, p.Toys, p.Ageless ? 1 : 0, p.Shows, p.Wins, p.Carer,
                        p.WarnedOld, p.Ate);
                    t.Append('|').Append(Uri.EscapeDataString(p.Name ?? string.Empty)).Append('|').Append(p.Stroked.ToString(Inv));
                }
            }
            if (s.Memories.Count > 0)
            {
                t.Append("^m:");
                for (int i = 0; i < s.Memories.Count; i++)
                {
                    PetMemory m = s.Memories[i];
                    t.Append(i > 0 ? ";" : string.Empty);
                    Join(t, m.Kind, m.Born, m.Died, m.Bond, m.Wins, m.Cause);
                    t.Append('|').Append(Uri.EscapeDataString(m.Name ?? string.Empty));
                }
            }
            t.Append("^i:");
            Join(t, s.Plan, s.PlanSince, s.PlanDue, s.PlanMissed, s.PlanYear, s.PlanPaid);
            t.Append("^s:");
            Join(t, s.ShowDay, s.ShowPet, s.ShowLast, s.Trophies, s.ShowPlace);
            t.Append("^c:");
            Join(t, s.CounterLevel, s.CounterDay);
            t.Append('|').Append(s.CounterTotal.ToString(Inv)).Append('|').Append(Uri.EscapeDataString(s.CounterPlace ?? string.Empty)).Append('|');
            Join(t, s.CounterGroomDay, s.CounterGrooms);
            if (!string.IsNullOrEmpty(s.HomePlace))
            {
                t.Append("^w:").Append(Uri.EscapeDataString(s.HomePlace));
            }
            if (s.Claims.Count > 0)
            {
                t.Append("^k:");
                for (int i = 0; i < s.Claims.Count; i++)
                {
                    PetClaim c = s.Claims[i];
                    t.Append(i > 0 ? ";" : string.Empty);
                    Join(t, c.Day, c.Bill, c.Paid);
                    t.Append('|').Append(Uri.EscapeDataString(c.Name ?? string.Empty));
                }
            }
            return t.ToString();
        }

        private static void Join(StringBuilder t, params int[] values)
        {
            for (int i = 0; i < values.Length; i++)
            {
                t.Append(i > 0 ? "|" : string.Empty).Append(values[i].ToString(Inv));
            }
        }

        /// <summary>Reads a line. Null for one that is not this feature's at all.</summary>
        public static PetSave Read(string text, out int version)
        {
            version = 0;
            if (string.IsNullOrEmpty(text) || !text.StartsWith("v=", StringComparison.Ordinal))
            {
                return null;
            }
            string[] parts = text.Split('^');
            if (!int.TryParse(parts[0].Substring(2), NumberStyles.Integer, Inv, out version))
            {
                return null;
            }
            var s = new PetSave();
            for (int i = 1; i < parts.Length; i++)
            {
                string part = parts[i];
                if (part.Length < 2 || part[1] != ':')
                {
                    continue;
                }
                string body = part.Substring(2);
                switch (part[0])
                {
                    case 'h':
                        Head(s, body);
                        break;
                    case 'p':
                        Pets(s, body);
                        break;
                    case 'm':
                        Memories(s, body);
                        break;
                    case 'i':
                        Insurance(s, body);
                        break;
                    case 's':
                        Shows(s, body);
                        break;
                    case 'c':
                        Counter(s, body);
                        break;
                    case 'w':
                        s.HomePlace = Words(body, PlaceMost);
                        break;
                    case 'k':
                        Claims(s, body);
                        break;
                }
            }
            if (s.ShowPet != 0 && s.Find(s.ShowPet) == null)
            {
                s.ShowDay = s.ShowPet = 0;   // the dog entered is no longer in the line
            }
            return s;
        }

        private static int N(string[] f, int i, int fallback = 0, int least = int.MinValue, int most = int.MaxValue)
        {
            if (i >= f.Length || !int.TryParse(f[i], NumberStyles.Integer, Inv, out int v))
            {
                return fallback;
            }
            return Math.Max(least, Math.Min(most, v));
        }

        private static void Head(PetSave s, string body)
        {
            string[] f = body.Split('|');
            s.Seed = N(f, 0);
            s.LastDay = N(f, 1, 0, 0);
            s.LastStamp = N(f, 2, 0, 0);
            s.NextId = N(f, 3, 1, 1);
            s.Meals = N(f, 4, 0, 0, PetCatalogue.MealsMost);
            s.Due = N(f, 5, 0, 0, PetCatalogue.MealsMost);
            s.DueDay = N(f, 6, 0, 0);
            s.Told = N(f, 7, 0, 0);
            s.RemarkDay = N(f, 8, 0, 0);
            s.Metres = N(f, 9, 0, 0);
            s.Lost = N(f, 10, 0, 0);
            s.Deposit = N(f, 11, 0, 0, 1000000);
            s.Helpers = N(f, 12, PetRules.HelpAll, 0, PetRules.HelpAll);
            s.OfferWeek = N(f, 13, 0, 0);
            s.OfferTaken = N(f, 14, 0, 0, 0xFFFF);
            s.LandlordDay = N(f, 15, 0, 0);
        }

        private static void Pets(PetSave s, string body)
        {
            string[] records = body.Split(';');
            for (int r = 0; r < records.Length && s.Pets.Count < PetCatalogue.MostPets; r++)
            {
                string[] f = records[r].Split('|');
                if (f.Length < PetLeast)
                {
                    continue;
                }
                var p = new PetRecord
                {
                    Id = N(f, 0, 0, 1),
                    Kind = N(f, 1, 0, 0, PetCatalogue.KindCount - 1),
                    Male = N(f, 2) == 1,
                    Born = N(f, 3, 0, -1000000),
                    Adopted = N(f, 4, 0, 0),
                    LifeDays = N(f, 5, 365, 30, 1000000),
                    TraitA = N(f, 6, 0, 0, PetCatalogue.Traits.Length - 1),
                    TraitB = N(f, 7, 1, 0, PetCatalogue.Traits.Length - 1),
                    Food = N(f, 8, 100, 0, 100),
                    Fun = N(f, 9, 80, 0, 100),
                    Coat = N(f, 10, 90, 0, 100),
                    Mess = N(f, 11, 0, 0, 100),
                    Health = N(f, 12, 100, 0, 100),
                    Bond = N(f, 13, 0, 0, PetCatalogue.BondMax),
                    Training = N(f, 14, 0, 0, PetCatalogue.TrainMax),
                    Ill = N(f, 15, 0, 0, 2),
                    IllSince = N(f, 16, 0, 0),
                    LastCheck = N(f, 17, 0, 0),
                    JabsUntil = N(f, 18, 0, 0),
                    LastFed = N(f, 19, 0, 0),
                    LastPlay = N(f, 20, 0, 0),
                    LastGroom = N(f, 21, 0, 0),
                    LastWalk = N(f, 22, 0, 0),
                    LastTouch = N(f, 23, 0, 0),
                    Walks = N(f, 24, 0, 0),
                    Metres = N(f, 25, 0, 0),
                    Toys = N(f, 26, 0, 0, 3),
                    Ageless = N(f, 27) == 1,
                    Shows = N(f, 28, 0, 0),
                    Wins = N(f, 29, 0, 0),
                    Carer = N(f, 30, 0, 0, 4),
                    WarnedOld = N(f, 31, 0, 0, 2),
                    Ate = N(f, 32, 0, 0),
                    Name = Words(f[NameAt], PetRules.NameMost),
                    Stroked = N(f, NameAt + 1, 0, 0)
                };
                if (p.TraitB == p.TraitA)
                {
                    p.TraitB = (p.TraitA + 1) % PetCatalogue.Traits.Length;
                }
                if (s.Find(p.Id) == null)
                {
                    s.Pets.Add(p);
                    s.NextId = Math.Max(s.NextId, p.Id + 1);
                }
            }
        }

        private static void Memories(PetSave s, string body)
        {
            string[] records = body.Split(';');
            for (int r = 0; r < records.Length && s.Memories.Count < PetRules.MemoriesKept; r++)
            {
                string[] f = records[r].Split('|');
                if (f.Length < 7)
                {
                    continue;
                }
                s.Memories.Add(new PetMemory
                {
                    Kind = N(f, 0, 0, 0, PetCatalogue.KindCount - 1), Born = N(f, 1, 0, -1000000), Died = N(f, 2, 0, 0), Bond = N(f, 3, 0, 0, PetCatalogue.BondMax),
                    Wins = N(f, 4, 0, 0), Cause = N(f, 5, 0, 0, 2), Name = Words(f[6], PetRules.NameMost)
                });
            }
        }

        private static void Insurance(PetSave s, string body)
        {
            string[] f = body.Split('|');
            s.Plan = N(f, 0, 0, 0, PetCatalogue.PlanFull);
            s.PlanSince = N(f, 1, 0, 0);
            s.PlanDue = N(f, 2, 0, 0);
            s.PlanMissed = N(f, 3, 0, 0, 100);
            s.PlanYear = N(f, 4, 0, 0);
            s.PlanPaid = N(f, 5, 0, 0, 100000000);
        }

        private static void Shows(PetSave s, string body)
        {
            string[] f = body.Split('|');
            s.ShowDay = N(f, 0, 0, 0);
            s.ShowPet = N(f, 1, 0, 0);
            s.ShowLast = N(f, 2, 0, 0);
            s.Trophies = N(f, 3, 0, 0);
            s.ShowPlace = N(f, 4, 0, 0, 100);
        }

        private static void Counter(PetSave s, string body)
        {
            string[] f = body.Split('|');
            s.CounterLevel = N(f, 0, 0, 0, PetCatalogue.CounterLevels);
            s.CounterDay = N(f, 1, 0, 0);
            s.CounterTotal = f.Length > 2 && long.TryParse(f[2], NumberStyles.Integer, Inv, out long total) ? Math.Max(-1000000000L, Math.Min(1000000000000L, total)) : 0L;
            s.CounterPlace = f.Length > 3 ? Words(f[3], PlaceMost) : string.Empty;
            s.CounterGroomDay = N(f, 4, 0, 0);
            s.CounterGrooms = N(f, 5, 0, 0, PetCatalogue.CounterGroomsADay);
            if (s.CounterLevel == 0 || s.CounterPlace.Length == 0)
            {
                s.CounterPlace = string.Empty;
                s.CounterLevel = 0;
            }
        }

        private static void Claims(PetSave s, string body)
        {
            string[] records = body.Split(';');
            for (int r = 0; r < records.Length && s.Claims.Count < PetCatalogue.ClaimsKept; r++)
            {
                string[] f = records[r].Split('|');
                if (f.Length < 4)
                {
                    continue;
                }
                s.Claims.Add(new PetClaim { Day = N(f, 0, 0, 0), Bill = N(f, 1, 0, 0, 100000000), Paid = N(f, 2, 0, 0, 100000000), Name = Words(f[3], PetRules.NameMost) });
            }
        }

        // A text as it was written, never longer than its field allows; empty for one that cannot be read.
        private static string Words(string text, int most)
        {
            try
            {
                string words = Uri.UnescapeDataString(text ?? string.Empty);
                return words.Length > most ? words.Substring(0, most) : words;
            }
            catch (UriFormatException)
            {
                return string.Empty;
            }
        }
    }
}

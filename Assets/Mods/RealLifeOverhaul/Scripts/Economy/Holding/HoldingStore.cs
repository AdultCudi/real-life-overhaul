using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>
    /// The group in the save: one line of the save's modData, under <see cref="HoldingCatalogue.Key"/>. Game-free.
    ///
    ///     v=1^h:...^s:...^e:...^d:...^p:...^k:...^l:...
    ///
    /// Parts are divided by '^' and begin with a letter and a colon; records inside a part by ';', fields by '|'.
    ///   h  the header: seed|HQ place|day signed (-1 a draft only)|state|unseated from|course|course until|next board|last board|days under zero|days at or over zero|
    ///      days the head cost was unpaid|pool total|next number|strained|care|care until|last day run|day the head cost was last settled
    ///   s  the subsidiaries: place|company|in the pool|since|rest until|culture|joined|value at joining|how it came|switch asked for
    ///   e  the companies: id|name|created|members (places, divided by ',')|clash until|clash steps|integration ends|last merger|demerger rest|town hall|clash distance|integration a day
    ///   d  the draft: kind|a|b|target|price|quote day|expires|straight in|tech firm|startup|rival|label|extra
    ///   p  the pool's ring: index of today|thirty daily results divided by ','
    ///   k  the startups held outright: id|paid|day|last dividend|name
    ///   l  the log: day|kind|name|a|b
    ///   b  the boards' talks (stage D; absent with none): id|a|b|firm that runs it|firm that joins|premium|cash|seat|staff|lines|opened|expires|opinion|sittings|next|state|vote day|last result|
    ///      last kind|last who|last want|last day
    ///      (a company's record in e carries the day its talks rest to at its end)
    ///
    /// A newer version adds fields at the end of a record, or parts with a new letter: this reader skips what it does not know, so a later save still loads. A figure out of bounds
    /// is put inside them. The line is written only while the group is signed or a draft of it stands. <see cref="HoldingCatalogue.TestKey"/> holds the line as it was before the
    /// first test tool changed it.
    /// </summary>
    public static class HoldingStore
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>
        /// Puts the group's line into the save's data while it is worth one (signed, or a paper stands), and takes it out when a record that was kept has nothing left to keep (a paper discarded, a
        /// group put back by a test: <paramref name="lineGone"/>), so that an old line cannot come back on the next load. With no record read or made at all, a line that cannot be read is left
        /// as it is. True while a line stands for it.
        /// </summary>
        public static bool Keep(Dictionary<string, string> data, string key, HoldingFile f, bool lineGone)
        {
            if (data == null)
            {
                return false;
            }
            if (HoldingRules.WorthKeeping(f))
            {
                data[key] = Write(f);
                return true;
            }
            if (f != null || lineGone)
            {
                data.Remove(key);
            }
            return false;
        }

        /// <summary>The group of this save; null if the save has none or its line cannot be read.</summary>
        public static HoldingFile Load(Dictionary<string, string> data, string key, out int version)
        {
            version = 0;
            if (data == null || !data.TryGetValue(key, out string text) || string.IsNullOrEmpty(text))
            {
                return null;
            }
            return SaveLines.Checked(data, key, Read(text, out version), version, HoldingCatalogue.Version);   // a line that cannot be read is kept as it is
        }

        public static string Write(HoldingFile f)
        {
            var t = new StringBuilder(512 + f.Subs.Count * 80 + f.Concerns.Count * 120 + f.Log.Count * 60);
            t.Append("v=").Append(HoldingCatalogue.Version).Append("^h:");
            t.Append(f.Seed.ToString(Inv)).Append('|').Append(Clean(f.HqPlace)).Append('|');
            Join(t, f.Incorporated, (int)f.State, f.UnseatedFrom, (int)f.Course, f.CourseUntil, f.NextBoard, f.LastBoard, f.NegDays, f.CalmDays, f.HeadUnpaid);
            t.Append('|').Append(f.Pool30().ToString(Inv)).Append('|');
            Join(t, f.NextId, f.Strained ? 1 : 0, (int)f.Care, f.CareUntil, f.LastDay, f.HeadPaidDay);
            t.Append("^s:");
            for (int i = 0; i < f.Subs.Count && i < HoldingCatalogue.SubsMost; i++)
            {
                HoldingSub s = f.Subs[i];
                t.Append(i > 0 ? ";" : string.Empty).Append(Clean(s.Place)).Append('|');
                Join(t, s.Entity, s.InPool ? 1 : 0, s.PoolSince, s.RestUntil, s.Culture, s.Joined);
                t.Append('|').Append(s.Value.ToString(Inv)).Append('|');
                Join(t, (int)s.Came, s.Pending);
            }
            t.Append("^e:");
            for (int i = 0; i < f.Concerns.Count && i < HoldingCatalogue.SubsMost; i++)
            {
                HoldingEntity e = f.Concerns[i];
                t.Append(i > 0 ? ";" : string.Empty);
                Join(t, e.Id);
                t.Append('|').Append(Clean(e.Name)).Append('|');
                Join(t, e.Created);
                t.Append('|');
                for (int m = 0; m < e.Members.Count && m < HoldingCatalogue.EntityMost; m++)
                {
                    t.Append(m > 0 ? "," : string.Empty).Append(Clean(e.Members[m]).Replace(',', ' '));
                }
                t.Append('|');
                Join(t, e.ClashUntil, e.ClashSteps, e.IntegrationEnd, e.LastMerge, e.DemergeRest, e.TownHall ? 1 : 0, e.ClashDistance);
                t.Append('|').Append(e.IntegrationDay.ToString(Inv)).Append('|').Append(e.TalksRest.ToString(Inv)).Append(e.Joined ? "|1" : string.Empty);
            }
            t.Append("^d:");
            HoldingDraft d = f.Draft;
            if (d.Any)
            {
                Join(t, (int)d.Kind, d.A, d.B);
                t.Append('|').Append(Clean(d.Target)).Append('|').Append(d.Price.ToString(Inv)).Append('|');
                Join(t, d.QuoteDay, d.Expires, d.Straight ? 1 : 0);
                t.Append('|').Append(Clean(d.TechPlace)).Append('|');
                Join(t, d.StartupId, d.RivalId);
                t.Append('|').Append(Clean(d.Label)).Append('|');
                Join(t, d.Extra);
                t.Append('|').Append(Clean(d.Seller)).Append('|').Append(Clean(d.Business));
            }
            t.Append("^p:").Append(f.RingAt.ToString(Inv)).Append('|');
            for (int i = 0; i < f.Ring.Length; i++)
            {
                t.Append(i > 0 ? "," : string.Empty).Append(f.Ring[i].ToString(Inv));
            }
            t.Append("^k:");
            for (int i = 0; i < f.Held.Count && i < HoldingCatalogue.HeldMost; i++)
            {
                HeldStartup h = f.Held[i];
                t.Append(i > 0 ? ";" : string.Empty);
                Join(t, h.Id);
                t.Append('|').Append(h.Paid.ToString(Inv)).Append('|');
                Join(t, h.Day, h.LastDividend);
                t.Append('|').Append(Clean(h.Name));
            }
            if (f.Talks != null)
            {
                BoardTalks k = f.Talks;
                t.Append("^b:");
                Join(t, k.Id, k.A, k.B);
                t.Append('|').Append(Clean(k.PlaceS)).Append('|').Append(Clean(k.PlaceO)).Append('|');
                Join(t, k.PremiumBp, k.CashBp, k.Seat ? 1 : 0, k.Staff, k.Lines, k.Opened, k.Expires, k.Opinion, k.Sittings, k.Next, (int)k.State, k.VoteDay,
                    (int)k.Last, k.LastKind, k.LastWho, k.LastWant, k.LastDay);
            }
            t.Append("^l:");
            for (int i = 0; i < f.Log.Count && i < HoldingCatalogue.LogMost; i++)
            {
                LogRow r = f.Log[i];
                t.Append(i > 0 ? ";" : string.Empty);
                Join(t, r.Day, (int)r.Kind);
                t.Append('|').Append(Clean(r.Name)).Append('|').Append(r.A.ToString(Inv)).Append('|').Append(r.B.ToString(Inv));
            }
            return t.ToString();
        }

        /// <summary>Reads a line. Null for one that is not this feature's at all.</summary>
        public static HoldingFile Read(string text, out int version)
        {
            version = 0;
            if (string.IsNullOrEmpty(text) || !text.StartsWith("v=", StringComparison.Ordinal))
            {
                return null;
            }
            try
            {
                string[] parts = text.Split('^');
                if (!int.TryParse(parts[0].Substring(2), NumberStyles.Integer, Inv, out version) || version < 1)
                {
                    return null;
                }
                var f = new HoldingFile();
                bool header = false;
                for (int p = 1; p < parts.Length; p++)
                {
                    string part = parts[p];
                    if (part.Length < 2 || part[1] != ':')
                    {
                        continue;
                    }
                    string body = part.Substring(2);
                    switch (part[0])
                    {
                        case 'h':
                            header = ReadHeader(f, body.Split('|'));
                            break;
                        case 's':
                            foreach (string record in Records(body))
                            {
                                ReadSub(f, record.Split('|'));
                            }
                            break;
                        case 'e':
                            foreach (string record in Records(body))
                            {
                                ReadEntity(f, record.Split('|'));
                            }
                            break;
                        case 'd':
                            if (body.Length > 0)
                            {
                                ReadDraft(f.Draft, body.Split('|'));
                            }
                            break;
                        case 'p':
                            ReadRing(f, body);
                            break;
                        case 'k':
                            foreach (string record in Records(body))
                            {
                                string[] c = record.Split('|');
                                int id = I(c, 0);
                                if (id > 0 && f.Held.Count < HoldingCatalogue.HeldMost)
                                {
                                    f.Held.Add(new HeldStartup
                                    {
                                        Id = id, Paid = Math.Max(0, L(c, 1)), Day = Math.Max(0, I(c, 2)), LastDividend = Math.Max(0, I(c, 3)), Name = c.Length > 4 ? c[4] : string.Empty
                                    });
                                }
                            }
                            break;
                        case 'b':
                            ReadTalks(f, body.Split('|'));
                            break;
                        case 'l':
                            foreach (string record in Records(body))
                            {
                                string[] c = record.Split('|');
                                int kind = I(c, 1, -1);
                                if (c.Length >= 3 && kind >= 0 && kind < (int)LogKind.Count && f.Log.Count < HoldingCatalogue.LogMost)
                                {
                                    f.Log.Add(new LogRow { Day = Math.Max(0, I(c, 0)), Kind = (LogKind)kind, Name = c[2], A = L(c, 3), B = L(c, 4) });
                                }
                            }
                            break;
                    }
                }
                if (!header)
                {
                    return null;
                }
                Repair(f);
                if (f.Talks != null && (f.Entity(f.Talks.A) == null || f.Entity(f.Talks.B) == null || f.Talks.A == f.Talks.B))
                {
                    f.Talks = null;   // the companies it was about are not there any more
                }
                return f;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static bool ReadHeader(HoldingFile f, string[] c)
        {
            if (c.Length < 12)
            {
                return false;
            }
            f.Seed = I(c, 0);
            f.HqPlace = c[1];
            f.Incorporated = Math.Max(-1, I(c, 2, -1));
            f.State = (GroupState)HoldingCatalogue.Clamp(I(c, 3), 0, (int)GroupState.Dissolved);
            f.UnseatedFrom = Math.Max(0, I(c, 4));
            f.Course = (Course)HoldingCatalogue.Clamp(I(c, 5), 0, (int)Course.Trim);
            f.CourseUntil = Math.Max(0, I(c, 6));
            f.NextBoard = Math.Max(0, I(c, 7));
            f.LastBoard = Math.Max(-1, I(c, 8, -1));
            f.NegDays = Math.Max(0, I(c, 9));
            f.CalmDays = Math.Max(0, I(c, 10));
            f.HeadUnpaid = Math.Max(0, I(c, 11));
            // c[12] is the pool total, kept for a reader of the line; the ring is the truth.
            f.NextId = Math.Max(1, I(c, 13, 1));
            f.Strained = I(c, 14) != 0;
            f.Care = (Care)HoldingCatalogue.Clamp(I(c, 15), 0, (int)Care.TownHall);
            f.CareUntil = Math.Max(0, I(c, 16));
            f.LastDay = Math.Max(0, I(c, 17));
            f.HeadPaidDay = Math.Max(-1, I(c, 18, -1));
            return true;
        }

        private static void ReadSub(HoldingFile f, string[] c)
        {
            if (c.Length < 6 || c[0].Length == 0 || f.Sub(c[0]) != null || f.Subs.Count >= HoldingCatalogue.SubsMost)
            {
                return;
            }
            f.Subs.Add(new HoldingSub
            {
                Place = c[0], Entity = Math.Max(0, I(c, 1)), InPool = I(c, 2) != 0, PoolSince = Math.Max(0, I(c, 3)), RestUntil = Math.Max(0, I(c, 4)),
                Culture = HoldingCatalogue.Clamp(I(c, 5), 0, 4), Joined = Math.Max(0, I(c, 6)), Value = Math.Max(0, L(c, 7)),
                Came = (HowCame)HoldingCatalogue.Clamp(I(c, 8), 0, (int)HowCame.BoughtMerged), Pending = HoldingCatalogue.Clamp(I(c, 9, -1), -1, 1)
            });
        }

        private static void ReadEntity(HoldingFile f, string[] c)
        {
            int id = I(c, 0);
            if (c.Length < 4 || id <= 0 || f.Entity(id) != null || f.Concerns.Count >= HoldingCatalogue.SubsMost)
            {
                return;
            }
            var e = new HoldingEntity
            {
                Id = id, Name = c[1], Created = Math.Max(0, I(c, 2)), ClashUntil = Math.Max(0, I(c, 4)), ClashSteps = Math.Max(0, I(c, 5)), IntegrationEnd = Math.Max(0, I(c, 6)),
                LastMerge = Math.Max(0, I(c, 7)), DemergeRest = Math.Max(0, I(c, 8)), TownHall = I(c, 9) != 0, ClashDistance = HoldingCatalogue.Clamp(I(c, 10), 0, 2),
                IntegrationDay = Math.Max(0, L(c, 11)), TalksRest = Math.Max(0, I(c, 12)), Joined = I(c, 13) == 1   // the last is written for a company that has it only
            };
            string[] members = c[3].Length == 0 ? Array.Empty<string>() : c[3].Split(',');
            for (int i = 0; i < members.Length && e.Members.Count < HoldingCatalogue.EntityMost; i++)
            {
                if (members[i].Length > 0)
                {
                    e.Members.Add(members[i]);
                }
            }
            f.Concerns.Add(e);
        }

        private static void ReadDraft(HoldingDraft d, string[] c)
        {
            int kind = I(c, 0);
            if (c.Length < 7 || kind <= 0 || (kind > (int)DraftKind.Reseat && kind < HoldingCatalogue.ExtraKind))
            {
                return;
            }
            d.Kind = (DraftKind)kind;
            d.A = I(c, 1);
            d.B = I(c, 2);
            d.Target = c[3];
            d.Price = Math.Max(0, L(c, 4));
            d.QuoteDay = Math.Max(0, I(c, 5));
            d.Expires = Math.Max(d.QuoteDay, I(c, 6));
            d.Straight = I(c, 7) != 0;
            d.TechPlace = c.Length > 8 ? c[8] : string.Empty;
            d.StartupId = Math.Max(0, I(c, 9));
            d.RivalId = Math.Max(0, I(c, 10));
            d.Label = c.Length > 11 ? c[11] : string.Empty;
            d.Extra = I(c, 12);
            d.Seller = c.Length > 13 ? c[13] : string.Empty;
            d.Business = c.Length > 14 ? c[14] : string.Empty;
        }

        private static void ReadTalks(HoldingFile f, string[] c)
        {
            int id = I(c, 0);
            if (c.Length < 5 || id <= 0 || c[3].Length == 0 || c[4].Length == 0)
            {
                return;
            }
            f.Talks = new BoardTalks
            {
                Id = id, A = I(c, 1), B = I(c, 2), PlaceS = c[3], PlaceO = c[4],
                PremiumBp = HoldingCatalogue.Clamp(I(c, 5), HoldingCatalogue.PremiumLeastBp, HoldingCatalogue.PremiumMostBp), CashBp = HoldingCatalogue.Clamp(I(c, 6), 0, HoldingCatalogue.CashMostBp),
                Seat = I(c, 7) != 0, Staff = HoldingCatalogue.Clamp(I(c, 8), 0, 1), Lines = HoldingCatalogue.Clamp(I(c, 9), 0, 1), Opened = Math.Max(0, I(c, 10)), Expires = Math.Max(0, I(c, 11)),
                Opinion = Math.Max(0, I(c, 12)), Sittings = HoldingCatalogue.Clamp(I(c, 13), 0, HoldingCatalogue.TalksSittingsMost), Next = Math.Max(0, I(c, 14)),
                State = (TalksState)HoldingCatalogue.Clamp(I(c, 15), 0, (int)TalksState.Notice), VoteDay = Math.Max(0, I(c, 16)),
                Last = (SittingResult)HoldingCatalogue.Clamp(I(c, 17), 0, (int)SittingResult.Adjourned), LastKind = Math.Max(0, I(c, 18)), LastWho = Math.Max(0, I(c, 19)),
                LastWant = HoldingCatalogue.Clamp(I(c, 20), -1, (int)BoardWant.Count - 1), LastDay = Math.Max(0, I(c, 21))
            };
            f.NextId = Math.Max(f.NextId, id + 1);
        }

        private static void ReadRing(HoldingFile f, string body)
        {
            string[] c = body.Split('|');
            f.RingAt = HoldingCatalogue.Clamp(I(c, 0), 0, f.Ring.Length - 1);
            string[] v = c.Length > 1 && c[1].Length > 0 ? c[1].Split(',') : Array.Empty<string>();
            for (int i = 0; i < f.Ring.Length && i < v.Length; i++)
            {
                f.Ring[i] = long.TryParse(v[i], NumberStyles.Integer, Inv, out long x) ? HoldingCatalogue.Clamp(x, -1000000000000L, 1000000000000L) : 0;
            }
        }

        // Every subsidiary has a company, every company has a name and members that exist; a company with no subsidiary is dropped.
        private static void Repair(HoldingFile f)
        {
            for (int i = 0; i < f.Subs.Count; i++)
            {
                HoldingSub s = f.Subs[i];
                if (s.Entity <= 0 || f.Entity(s.Entity) == null)
                {
                    HoldingEntity e = f.Entity(s.Entity > 0 ? s.Entity : 0);
                    if (e == null)
                    {
                        e = new HoldingEntity { Id = f.NextId++, Created = s.Joined };
                        e.Members.Add(s.Place);
                        f.Concerns.Add(e);
                    }
                    s.Entity = e.Id;
                }
                f.NextId = Math.Max(f.NextId, s.Entity + 1);
            }
            for (int i = f.Concerns.Count - 1; i >= 0; i--)
            {
                f.NextId = Math.Max(f.NextId, f.Concerns[i].Id + 1);
                if (f.MembersOf(f.Concerns[i].Id) == 0)
                {
                    f.Concerns.RemoveAt(i);
                    continue;
                }
                HoldingEntity e = f.Concerns[i];
                for (int m = e.Members.Count - 1; m >= 0; m--)
                {
                    HoldingSub s = f.Sub(e.Members[m]);
                    if (s == null || s.Entity != e.Id)
                    {
                        e.Members.RemoveAt(m);   // a member the subsidiaries do not agree with is let go: the subsidiaries are the truth
                    }
                }
                for (int k = 0; k < f.Subs.Count; k++)
                {
                    if (f.Subs[k].Entity == e.Id && !e.Members.Contains(f.Subs[k].Place))
                    {
                        e.Members.Add(f.Subs[k].Place);
                    }
                }
            }
        }

        private static string[] Records(string body)
        {
            return body.Length == 0 ? Array.Empty<string>() : body.Split(';');
        }

        private static void Join(StringBuilder t, params int[] values)
        {
            for (int i = 0; i < values.Length; i++)
            {
                t.Append(i > 0 ? "|" : string.Empty).Append(values[i].ToString(Inv));
            }
        }

        private static int I(string[] c, int at, int fallback = 0)
        {
            return at < c.Length && int.TryParse(c[at], NumberStyles.Integer, Inv, out int value) ? value : fallback;
        }

        private static long L(string[] c, int at)
        {
            return at < c.Length && long.TryParse(c[at], NumberStyles.Integer, Inv, out long value) ? value : 0;
        }

        /// <summary>A text with the line's dividers taken out.</summary>
        public static string Clean(string text)
        {
            return string.IsNullOrEmpty(text) ? string.Empty : text.Replace('|', ' ').Replace(';', ' ').Replace('^', ' ');
        }
    }
}

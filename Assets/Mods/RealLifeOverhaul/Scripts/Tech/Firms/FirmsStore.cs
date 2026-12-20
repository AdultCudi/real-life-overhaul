using System;
using System.Collections.Generic;
using System.Text;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The player's tech firms in the save: one line under <see cref="Key"/> in <see cref="TechWriter"/>'s format, a header
    /// (h) then firms (f), products (p) and contracts (c), each record's fields in the order <see cref="Write"/> writes them.
    /// </summary>
    public static class FirmsStore
    {
        public const string Key = "reallife:tech_firms";
        public const int Version = 1;

        public static FirmsFile Load(Dictionary<string, string> data, out int version) => TechLines.Load(data, Key, Version, Read, out version);

        public static string Write(FirmsFile f)
        {
            var w = new TechWriter(Version);
            w.Part('h').Record().Add(f.Seed).Add(f.FirstDay).Add(f.LastDay).Add(f.NextId).Add(f.LastTender).Add(f.GovHold);
            w.Part('f');
            var days = new StringBuilder(256);
            var selfDays = new StringBuilder(256);
            foreach (Firm m in f.Firms)
            {
                days.Length = 0;
                selfDays.Length = 0;
                for (int i = 0; i < m.Days.Length; i++)
                {
                    if (i > 0)
                    {
                        days.Append(',');
                        selfDays.Append(',');
                    }
                    days.Append(m.Days[i].ToString(System.Globalization.CultureInfo.InvariantCulture));
                    selfDays.Append(m.SelfDays[i].ToString(System.Globalization.CultureInfo.InvariantCulture));
                }
                w.Record().Place(m.Place).Add(m.Kind).Add(m.Founded).Add(m.Focus).Add(m.Debt).Add(m.Reputation).Add(m.RegisteredUntil).Add(m.Breaches).Add(m.Outages).Add(m.RnD).Add(m.ReliefDay)
                    .Add(m.Revenue30).Add(days.ToString()).Add(m.OwnDay).Add(m.OwnMinutes).Add(m.OwnPrevDay).Add(m.OwnPrevMinutes).Add(m.Prev30).Add(m.PrevDays)
                    .Add(selfDays.ToString()).Add(m.Self30).Add(m.SelfPrev30).Add(m.Assign).Add(m.Prev60).Add(m.Prev60Days).Add(m.Want).Add(AtWork(m.AtWork));
            }
            w.Part('p');
            foreach (Product p in f.Products)
            {
                w.Record().Add(p.Id).Place(p.Place).Add(p.Name).Add(p.Kind).Add(p.Segment).Add(p.Stage).Add(p.Features).Add(p.Progress).Add(p.Bugs).Add(p.Users).Add(p.Free).Add(p.Tier)
                    .Add(p.Marketing).Add(p.Share).Add(p.Launched).Add(p.Hype).Add(p.Scope).Add(p.Revenue).Add(p.RivalFeatures).Add(p.RivalTier).Add(p.LastRelease)
                    .Add(p.Carry).Add(p.Compute).Add(p.Train).Add(p.Moving).Add(p.Owe).Add(p.Ended).Add(p.Wide ? 1 : 0);
            }
            w.Part('c');
            foreach (Contract c in f.Contracts)
            {
                w.Record().Add(c.Id).Place(c.Place).Add(c.Kind).Add(c.Client).Place(c.OwnPlace).Add(c.Council).Add(c.Points).Add(c.Done).Add(c.Value).Add(c.Paid).Add(c.Start).Add(c.Due).Add(c.End)
                    .Add(c.Satisfaction).Add(c.Stage).Add(c.Bid).Add(c.Rivals).Add(c.LastBilled).Add(c.Told)
                    .Add(c.Deal).Add(c.Brief).Add(c.NeedSecurity).Add(c.NeedReliability).Add(c.Lag).Add(c.Owed).Add(c.PayDay).Add(c.CreepMille).Add(c.Changes).Add(c.Extra).Add(c.Fair);
            }
            return w.ToString();
        }

        // A team's last day at work and its week, one field with its numbers by commas; empty with no day counted.
        private static string AtWork(in TeamDays t)
        {
            if (t.Day <= 0)
            {
                return string.Empty;
            }
            var numbers = new[]
            {
                t.Day, t.Engineering, t.Design, t.Product, t.Testing, t.Faults, t.Lab, t.BuildAway, t.BuildOff, t.SupportDays, t.AgentDays, t.LeadDays, t.FixerDays, t.ManagerDays,
                t.AnswerAway, t.AnswerOff
            };
            return string.Join(",", Array.ConvertAll(numbers, n => n.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }

        private static TeamDays AtWork(string text)
        {
            string[] x = text.Split(',');
            int at = 0;
            const int Week = (1 << FirmsCatalogue.WeekDays) - 1;
            var t = new TeamDays { Day = Number(x, ref at) };
            if (t.Day <= 0)
            {
                return default(TeamDays);
            }
            t.Engineering = Number(x, ref at);
            t.Design = Number(x, ref at);
            t.Product = Number(x, ref at);
            t.Testing = Number(x, ref at);
            t.Faults = Number(x, ref at);
            t.Lab = at < x.Length && long.TryParse(x[at], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out long lab) ? Math.Max(0L, lab) : 0;
            at++;
            t.BuildAway = Number(x, ref at) & Week;
            t.BuildOff = Number(x, ref at) & Week;
            t.SupportDays = Number(x, ref at);
            t.AgentDays = Number(x, ref at);
            t.LeadDays = Number(x, ref at);
            t.FixerDays = Number(x, ref at);
            t.ManagerDays = Number(x, ref at);
            t.AnswerAway = Number(x, ref at) & Week;
            t.AnswerOff = Number(x, ref at) & Week;
            return t;
        }

        // The next of a field's numbers, never under nothing; 0 where it is cut off.
        private static int Number(string[] x, ref int at)
        {
            string text = at < x.Length ? x[at] : string.Empty;
            at++;
            return int.TryParse(text, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int n) ? Math.Max(0, n) : 0;
        }

        public static FirmsFile Read(string text, out int version)
        {
            var r = new TechReader(text);
            version = r.Version;
            var f = new FirmsFile();
            Fields h = r.One('h');
            f.Seed = h.Int(1);
            f.FirstDay = h.Int();
            f.LastDay = h.Int(-1);
            f.NextId = Math.Max(1, h.Int(1));
            f.LastTender = h.Int();
            f.GovHold = Math.Max(0, h.Int());   // appended last: a save from before the kinds of client holds no public work back
            foreach (Fields x in r.Records('f'))
            {
                var m = new Firm
                {
                    Place = x.Place(), Kind = TalentCatalogue.Clamp(x.Int(), 0, (int)FirmKind.Count - 1), Founded = x.Int(), Focus = x.Int(), Debt = x.Int(), Reputation = x.Int(500),
                    RegisteredUntil = x.Int(), Breaches = x.Int(), Outages = x.Int(), RnD = x.Long(), ReliefDay = x.Int(), Revenue30 = x.Long()
                };
                string[] days = x.Text().Split(',');
                for (int i = 0; i < m.Days.Length && i < days.Length; i++)
                {
                    m.Days[i] = long.TryParse(days[i], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out long v) ? v : 0;
                }
                // the owner's minutes at a desk, appended last: a save from before them has none, and reads as no day counted
                m.OwnDay = x.Int(-1);
                m.OwnMinutes = Math.Max(0, x.Int());
                m.OwnPrevDay = x.Int(-1);
                m.OwnPrevMinutes = Math.Max(0, x.Int());
                // the month before the ring, appended last: a save from before it has none, and the table says the firm is new until a month has gathered
                m.Prev30 = Math.Max(0, x.Long());
                m.PrevDays = Math.Max(0, Math.Min(TechStatusRules.ChangeFromDays, x.Int()));
                // what the player's own other businesses paid it, appended last: a save from before it has none, and counts all its takings as outside ones
                string[] selfDays = x.Text().Split(',');
                for (int i = 0; i < m.SelfDays.Length && i < selfDays.Length; i++)
                {
                    m.SelfDays[i] = long.TryParse(selfDays[i], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out long v) ? Math.Max(0, v) : 0;
                }
                m.Self30 = Math.Max(0, x.Long());
                m.SelfPrev30 = Math.Max(0, x.Long());
                m.Assign = x.Bool();   // appended last: a save from before it has no firm assigned by its manager
                m.Prev60 = Math.Max(0, x.Long());   // the third month, appended last: a save from before it has none, and counts no growth until a month of it has gathered
                m.Prev60Days = Math.Max(0, Math.Min(TechStatusRules.ThirdFromDays, x.Int()));
                m.Want = Math.Max(0, Math.Min(PlanRules.Most, x.Int()));   // appended last: a save from before the plan page has none, and the plan is for the team as it is
                m.AtWork = AtWork(x.Text());   // appended last: a save from before it has none, and every day is judged as it is until the first one at work is counted
                if (f.Firms.Count < FirmsCatalogue.FirmsMost)
                {
                    f.Firms.Add(m);
                }
            }
            foreach (Fields x in r.Records('p'))
            {
                var p = new Product
                {
                    Id = x.Int(), Place = x.Place(), Name = TitleRules.Clean(x.Text()), Kind = TalentCatalogue.Clamp(x.Int(), 0, (int)ProductKind.Count - 1),
                    Segment = TalentCatalogue.Clamp(x.Int(), 0, 2),
                    Stage = x.Int(), Features = x.Int(), Progress = x.Int(), Bugs = x.Int(), Users = x.Long(), Free = x.Long(), Tier = TalentCatalogue.Clamp(x.Int(1), 0, 2), Marketing = x.Int(),
                    Share = x.Int(100), Launched = x.Int(), Hype = x.Int(), Scope = x.Int(), Revenue = x.Long(), RivalFeatures = x.Int(), RivalTier = TalentCatalogue.Clamp(x.Int(1), 0, 2),
                    LastRelease = x.Int(), Carry = x.Long(), Compute = x.Long(), Train = x.Int(2),
                    Moving = Math.Max(0, x.Int()), Owe = Math.Max(0, x.Int()),   // the re-launch's two, then the day it was withdrawn: an older record has none
                    Ended = Math.Max(0, x.Int()),
                    Wide = x.Int() != 0   // the choice of the whole market over the firm's niche: an older record has none, and keeps its niche
                };
                if (f.Products.Count < FirmsCatalogue.ProductsRead)   // every record up to a sane size: the withdrawn are trimmed below, so a live one late in the list is not lost
                {
                    f.Products.Add(p);
                }
            }
            foreach (Fields x in r.Records('c'))
            {
                var c = new Contract
                {
                    Id = x.Int(), Place = x.Place(), Kind = TalentCatalogue.Clamp(x.Int(), 0, (int)WorkKind.Count - 1), Client = x.Text(), OwnPlace = x.Place(), Council = x.Bool(), Points = x.Int(),
                    Done = x.Int(), Value = x.Long(), Paid = x.Long(), Start = x.Int(), Due = x.Int(), End = x.Int(), Satisfaction = x.Int(700), Stage = x.Int(), Bid = x.Long(), Rivals = x.Int(),
                    LastBilled = x.Int(), Told = x.Int()
                };
                // who is asking and on what terms, appended last: a contract saved before the kinds has none of them and is a classic client's
                c.Deal = TalentCatalogue.Clamp(x.Int(), 0, (int)ClientKind.Count - 1);
                c.Brief = Math.Max(0, x.Int());
                c.NeedSecurity = TalentCatalogue.Clamp(x.Int(), 0, 1000);
                c.NeedReliability = TalentCatalogue.Clamp(x.Int(), 0, 1000);
                c.Lag = Math.Max(0, x.Int());
                c.Owed = Math.Max(0, x.Long());
                c.PayDay = Math.Max(0, x.Int());
                c.CreepMille = TalentCatalogue.Clamp(x.Int(), 0, 1000);
                c.Changes = Math.Max(0, x.Int());
                c.Extra = Math.Max(0, x.Int());
                c.Fair = Math.Max(0, x.Long());
                if (f.Contracts.Count < FirmsCatalogue.ContractsMost + FirmsCatalogue.OffersMost)
                {
                    f.Contracts.Add(c);
                }
            }
            FirmsRules.TrimWithdrawn(f);   // a list an older version let grow keeps its newest withdrawn products only (up to ProductsStored in all)
            return f;
        }
    }
}

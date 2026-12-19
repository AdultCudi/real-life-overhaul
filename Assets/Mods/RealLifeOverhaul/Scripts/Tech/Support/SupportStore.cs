using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// What the support companies keep in a save: one line under <see cref="Key"/> in <see cref="TechWriter"/>'s format, a header (h), the products' support (r), the companies' desks (f) and
    /// the outside contracts (c). A save from before it has no line and every product is supported as it was. New fields are appended to the end of a record, a field cut off reads as its
    /// default, and a line a newer version wrote that this cannot read is kept as it was read.
    /// </summary>
    public static class SupportStore
    {
        public const string Key = "reallife:tech_support";
        public const int Version = 1;

        public static SupportFile Load(Dictionary<string, string> data, out int version) => TechLines.Load(data, Key, Version, Read, out version);

        public static string Write(SupportFile f)
        {
            var w = new TechWriter(Version);
            w.Part('h').Record().Add(f.Seed).Add(f.LastDay).Add(f.NextId);
            w.Part('r');
            foreach (SupportRec r in f.Recs)
            {
                w.Record().Add(r.Product).Place(r.Place).Add(r.Level).Add(r.Only).Add(r.Sat).Add(r.Since).Add(r.Cover).Add(r.Told);
            }
            w.Part('f');
            foreach (SupportDesk d in f.Desks)
            {
                w.Record().Place(d.Place).Add(d.Policy).Add(d.Mode).Add(d.ModeUntil).Add(d.Reviewed).Add(d.In30);
                for (int k = 0; k < d.InDays.Length; k++)
                {
                    w.Add(d.InDays[k]);
                }
            }
            w.Part('c');
            foreach (SupportContract c in f.Contracts)
            {
                w.Record().Add(c.Id).Place(c.Place).Add(c.Kind).Add(c.Client).Add(c.Name).Add(c.Segment).Add(c.Size).Add(c.Customers).Add(c.Volume).Add(c.Level).Add(c.Stage).Add(c.Offered)
                    .Add(c.OfferEnd).Add(c.Start).Add(c.End).Add(c.Months).Add(c.Fee).Add(c.Owed).Add(c.LastBill).Add(c.Missed).Add(c.Told).Add(c.LostTo).Add(c.Earned).Add(c.Cover);
            }
            return w.ToString();
        }

        public static SupportFile Read(string text, out int version)
        {
            var r = new TechReader(text);
            version = r.Version;
            var f = new SupportFile();
            Fields h = r.One('h');
            f.Seed = h.Int();
            f.LastDay = h.Int(-1);
            f.NextId = Math.Max(1, h.Int(1));
            foreach (Fields x in r.Records('r'))
            {
                var rec = new SupportRec
                {
                    Product = x.Int(), Place = x.Place(), Level = TalentCatalogue.Clamp(x.Int(), 0, SupportCatalogue.Levels - 1), Only = x.Bool(),
                    Sat = TalentCatalogue.Clamp(x.Int(SupportCatalogue.SatStart), 0, 1000), Since = x.Int(), Cover = TalentCatalogue.Clamp(x.Int(1000), 0, 1000), Told = x.Bool()
                };
                if (rec.Product > 0 && f.RecOf(rec.Product) == null && f.Recs.Count < FirmsCatalogue.ProductsRead)
                {
                    f.Recs.Add(rec);
                }
            }
            foreach (Fields x in r.Records('f'))
            {
                var d = new SupportDesk
                {
                    Place = x.Place(), Policy = TalentCatalogue.Clamp(x.Int(), 0, SupportCatalogue.Policies - 1), Mode = TalentCatalogue.Clamp(x.Int(), 0, SupportCatalogue.Modes - 1),
                    ModeUntil = x.Int(), Reviewed = x.Int(-1000), In30 = Math.Max(0L, x.Long())
                };
                long sum = 0;
                for (int k = 0; k < d.InDays.Length; k++)
                {
                    d.InDays[k] = Math.Max(0L, x.Long());
                    sum += d.InDays[k];
                }
                d.In30 = sum;   // the sum of the days as read, whatever the line said: the ring and its total never part
                if (!string.IsNullOrEmpty(d.Place) && f.DeskAt(d.Place, false) == null && f.Desks.Count < FirmsCatalogue.FirmsMost)
                {
                    f.Desks.Add(d);
                }
            }
            var perFirm = new Dictionary<string, int>();
            foreach (Fields x in r.Records('c'))
            {
                var c = new SupportContract
                {
                    Id = x.Int(), Place = x.Place(), Kind = TalentCatalogue.Clamp(x.Int(), 0, 1), Client = x.Int(), Name = x.Text(), Segment = TalentCatalogue.Clamp(x.Int(), 0, 2),
                    Size = TalentCatalogue.Clamp(x.Int(), 0, 2), Customers = Math.Max(0, x.Int()), Volume = Math.Max(0, x.Int()),
                    Level = TalentCatalogue.Clamp(x.Int(), 0, SupportCatalogue.Levels - 1), Stage = TalentCatalogue.Clamp(x.Int(), 0, (int)SupportStage.Count - 1), Offered = x.Int(),
                    OfferEnd = x.Int(), Start = x.Int(), End = x.Int(), Months = Math.Max(1, x.Int(12)), Fee = Math.Max(0L, x.Long()), Owed = Math.Max(0L, x.Long()), LastBill = x.Int(),
                    Missed = Math.Max(0, x.Int()), Told = Math.Max(0, x.Int()), LostTo = TalentCatalogue.Clamp(x.Int(-1), -1, SupportCatalogue.RivalProviders.Length - 1),
                    Earned = Math.Max(0L, x.Long()), Cover = TalentCatalogue.Clamp(x.Int(1000), 0, 1000)
                };
                perFirm.TryGetValue(c.Place, out int atFirm);
                if (c.Id > 0 && f.ContractOf(c.Id) == null && atFirm < SupportCatalogue.RecordsMost * 2 && f.Contracts.Count < FirmsCatalogue.FirmsMost * SupportCatalogue.RecordsMost)
                {
                    perFirm[c.Place] = atFirm + 1;
                    f.Contracts.Add(c);
                    f.NextId = Math.Max(f.NextId, c.Id + 1);
                }
            }
            return f;
        }
    }
}

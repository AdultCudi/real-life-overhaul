using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// Partnerships in the save: one line under <see cref="PartnerCatalogue.Key"/> in <see cref="TechWriter"/>'s format, a header (h), the deals (d), the approaches to the desk (a), the
    /// refusals (c) and the log of ended deals (l). A save without the line loads with nothing in it, a record read with fields past the ones known keeps its known fields, a field
    /// appended later reads as its default in an older line, and an older RLO never reads the line. Game-free.
    /// </summary>
    public static class PartnerStore
    {
        public const string Key = PartnerCatalogue.Key;
        public const int Version = 1;

        public static PartnerFile Load(Dictionary<string, string> data, out int version) => TechLines.Load(data, Key, Version, Read, out version);

        public static string Write(PartnerFile file)
        {
            var w = new TechWriter(Version);
            w.Part('h').Record().Add(file.Seed).Add(file.NextId).Add(file.LastDay).Add(file.Since);
            w.Part('d');
            foreach (Partnership d in file.Deals)
            {
                w.Record().Add(d.Id).Place(d.Place).Add(d.ProductId).Add(d.Kind).Add(d.Who).Add(d.Called).Add(d.Start).Add(d.End).Add(d.Notice).Add(d.Help).Add(d.Brings).Add(d.Costs)
                    .Add(d.Advance).Add(d.Recouped).Add(d.Head).Add(d.Mine).Add(d.Theirs).Add(d.Paid).Add(d.Carried).Add(d.Low).Add(d.LastDay).Add(d.Term).Add(d.Named);
            }
            w.Part('a');
            foreach (PartnerApproach a in file.Approaches)
            {
                w.Record().Place(a.Place).Add(a.ProductId).Add(a.Kind).Add(a.Who).Add(a.Day);
            }
            w.Part('c');
            foreach (PartnerRefusal r in file.Refusals)
            {
                w.Record().Place(r.Place).Add(r.ProductId).Add(r.Kind).Add(r.Who).Add(r.Until);
            }
            w.Part('l');
            foreach (PartnerEnded e in file.Log)
            {
                w.Record().Add(e.Day).Place(e.Place).Add(e.Called).Add(e.Product).Add(e.Why).Add(e.Paid).Add(e.Carried);
            }
            return w.ToString();
        }

        public static PartnerFile Read(string text, out int version)
        {
            var r = new TechReader(text);
            version = r.Version;
            var file = new PartnerFile();
            Fields h = r.One('h');
            file.Seed = h.Int();
            file.NextId = Math.Max(1, h.Int(1));
            file.LastDay = h.Int(-1);
            file.Since = h.Int(-1);
            foreach (Fields x in r.Records('d'))
            {
                var d = new Partnership
                {
                    Id = x.Int(), Place = x.Place(), ProductId = x.Int(), Kind = Clamp(x.Int(), 0, 1), Who = Math.Max(0, x.Int()), Called = x.Text(), Start = x.Int(), End = x.Int(),
                    Notice = Math.Max(0, x.Int()), Help = Clamp(x.Int(PartnerCatalogue.DefaultHelp), 0, PartnerCatalogue.Terms - 1),
                    Brings = Clamp(x.Int(PartnerCatalogue.DefaultBrings), 0, PartnerCatalogue.Terms - 1), Costs = Clamp(x.Int(PartnerCatalogue.DefaultCosts), 0, PartnerCatalogue.Terms - 1),
                    Advance = Math.Max(0L, x.Long()), Recouped = Math.Max(0L, x.Long()), Head = Math.Max(0L, x.Long()), Mine = Math.Max(0L, x.Long()), Theirs = Math.Max(0L, x.Long()),
                    Paid = Math.Max(0L, x.Long()), Carried = Math.Max(0L, x.Long()), Low = Math.Max(0, x.Int()), LastDay = x.Int(-1),
                    Term = Clamp(x.Int(PartnerCatalogue.DefaultTerm), 0, PartnerCatalogue.Terms - 1), Named = x.Text()
                };
                if (d.Id > 0 && d.ProductId > 0 && file.DealOf(d.Id) == null && file.DealFor(d.ProductId) == null && file.Deals.Count < PartnerCatalogue.ProductsMost)
                {
                    d.Recouped = Math.Min(d.Recouped, d.Advance);
                    file.Deals.Add(d);
                    file.NextId = Math.Max(file.NextId, d.Id + 1);
                }
            }
            foreach (Fields x in r.Records('a'))
            {
                var a = new PartnerApproach { Place = x.Place(), ProductId = x.Int(), Kind = Clamp(x.Int(), 0, 1), Who = Math.Max(0, x.Int()), Day = x.Int() };
                if (a.ProductId > 0 && file.ApproachOf(a.Place) == null && file.Approaches.Count < PartnerCatalogue.ProductsMost)
                {
                    file.Approaches.Add(a);
                }
            }
            foreach (Fields x in r.Records('c'))
            {
                var c = new PartnerRefusal { Place = x.Place(), ProductId = x.Int(), Kind = Clamp(x.Int(), 0, 1), Who = Math.Max(0, x.Int()), Until = x.Int() };
                if (c.ProductId > 0 && file.RefusalOf(c.ProductId, c.Kind, c.Who) == null && file.Refusals.Count < PartnerCatalogue.ProductsMost)
                {
                    file.Refusals.Add(c);
                }
            }
            foreach (Fields x in r.Records('l'))
            {
                var e = new PartnerEnded
                {
                    Day = x.Int(), Place = x.Place(), Called = x.Text(), Product = x.Text(), Why = Clamp(x.Int(), 0, PartnerEnd.Count - 1),
                    Paid = Math.Max(0L, x.Long()), Carried = Math.Max(0L, x.Long())
                };
                if (file.Log.Count < PartnerCatalogue.LogMost)
                {
                    file.Log.Add(e);
                }
            }
            return file;
        }

        private static int Clamp(int value, int least, int most) => value < least ? least : value > most ? most : value;
    }
}

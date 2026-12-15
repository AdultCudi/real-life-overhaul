using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// What products at work for clients keep in a save: one line under <see cref="Key"/> in <see cref="TechWriter"/>'s format, a header (h) and the deals (d). A save from before it has no line and
    /// starts with nothing at work. New fields are appended to the end of a record, a field cut off reads as its default, and a line a newer version
    /// wrote that this cannot read is kept as it was read.
    /// </summary>
    public static class DeployStore
    {
        public const string Key = "reallife:tech_deploy";
        public const int Version = 1;

        public static DeployFile Load(Dictionary<string, string> data, out int version) => TechLines.Load(data, Key, Version, Read, out version);

        public static string Write(DeployFile f)
        {
            var w = new TechWriter(Version);
            w.Part('h').Record().Add(f.Seed).Add(f.LastDay).Add(f.NextId);
            w.Part('d');
            foreach (Deployment d in f.Deals)
            {
                w.Record().Add(d.Id).Place(d.Place).Add(d.ProductId).Add(d.Class).Add(d.Size).Add(d.Client).Place(d.ClientPlace).Add(d.ClientName).Add(d.Brief).Add(d.Stage).Add(d.Form)
                    .Add(d.Exclusive).Add(d.Pilot).Add(d.Offered).Add(d.OfferEnd).Add(d.Start).Add(d.End).Add(d.LastBilled).Add(d.Value).Add(d.Paid).Add(d.Owed).Add(d.PayDay).Add(d.Lag)
                    .Add(d.Perf).Add(d.PerfSum).Add(d.PerfDays).Add(d.Uplift).Add(d.Marks0.Accuracy).Add(d.Marks0.Reliability).Add(d.Marks0.Security).Add(d.Marks0.Price)
                    .Add(d.Attempts).Add(d.Repelled).Add(d.Incidents).Add(d.Contained).Add(d.Loss).Add(d.Claims).Add(d.Short).Add(d.Weak).Add(d.CallBy).Add(d.Claim).Add(d.LostTo).Add(d.Told)
                    .Add(d.Renews).Add(d.MonthSum).Add(d.MonthDays).Add(d.Bills).Add(d.Closed).Add(d.Perf0).Add(d.Gain).Add(d.Mood).Add(d.Fame)
                    .Add(d.CallLoss).Add(d.MonthTries).Add(d.MonthHits);
            }
            w.Part('m');
            foreach (Deployment d in f.Deals)
            {
                foreach (DeployMonth m in d.Months)
                {
                    w.Record().Add(d.Id).Add(m.Day).Add(m.Average).Add(m.Billed).Add(m.Tries).Add(m.Hits);
                }
            }
            return w.ToString();
        }

        public static DeployFile Read(string text, out int version)
        {
            var r = new TechReader(text);
            version = r.Version;
            var f = new DeployFile();
            Fields h = r.One('h');
            f.Seed = h.Int();
            f.LastDay = h.Int(-1);
            f.NextId = Math.Max(1, h.Int(1));
            var perFirm = new Dictionary<string, int>();   // the file is bound firm by firm (a sane size for a damaged line), never as a whole
            foreach (Fields x in r.Records('d'))
            {
                var d = new Deployment
                {
                    Id = x.Int(), Place = x.Place(), ProductId = x.Int(), Class = TalentCatalogue.Clamp(x.Int(), 0, (int)DeployClass.Count - 1),
                    Size = TalentCatalogue.Clamp(x.Int(), 0, (int)DeploySize.Count - 1), Client = x.Int(), ClientPlace = x.Place(), ClientName = x.Text(), Brief = x.Int(),
                    Stage = TalentCatalogue.Clamp(x.Int(), 0, (int)DeployStage.Count - 1), Form = TalentCatalogue.Clamp(x.Int(), 0, (int)DeployForm.Count - 1), Exclusive = x.Bool(),
                    Pilot = x.Bool(), Offered = x.Int(), OfferEnd = x.Int(), Start = x.Int(), End = x.Int(), LastBilled = x.Int(), Value = Math.Max(0L, x.Long()), Paid = Math.Max(0L, x.Long()),
                    Owed = Math.Max(0L, x.Long()), PayDay = x.Int(), Lag = Math.Max(0, x.Int()), Perf = TalentCatalogue.Clamp(x.Int(), 0, DeployCatalogue.PerfMost), PerfSum = Math.Max(0L, x.Long()),
                    PerfDays = Math.Max(0, x.Int())
                };
                d.Uplift = Math.Max(0, x.Int());
                d.Marks0 = new DeployMarks { Accuracy = Math.Max(0, x.Int()), Reliability = Math.Max(0, x.Int()), Security = Math.Max(0, x.Int()), Price = Math.Max(0, x.Int()) };
                d.Attempts = Math.Max(0, x.Int());
                d.Repelled = Math.Max(0, x.Int());
                d.Incidents = Math.Max(0, x.Int());
                d.Contained = Math.Max(0, x.Int());
                d.Loss = Math.Max(0L, x.Long());
                d.Claims = Math.Max(0, x.Int());
                d.Short = TalentCatalogue.Clamp(x.Int(), 0, DeployCatalogue.ShortMost);
                d.Weak = Math.Max(0, x.Int());
                d.CallBy = Math.Max(0, x.Int());
                d.Claim = Math.Max(0, x.Int());
                d.LostTo = x.Int(-1);
                d.Told = Math.Max(0, x.Int());
                d.Renews = Math.Max(0, x.Int());
                d.MonthSum = Math.Max(0L, x.Long());
                d.MonthDays = Math.Max(0, x.Int());
                d.Bills = Math.Max(0, x.Int());
                d.Closed = Math.Max(0, x.Int());
                d.Perf0 = TalentCatalogue.Clamp(x.Int(), 0, 2000);
                d.Gain = Math.Max(0L, x.Long());
                d.Mood = TalentCatalogue.Clamp(x.Int(), -DeployCatalogue.MoodMost, DeployCatalogue.MoodMost);
                d.Fame = TalentCatalogue.Clamp(x.Int(), -1000, 1000);
                d.CallLoss = Math.Max(0L, x.Long());
                d.MonthTries = Math.Max(0, x.Int());
                d.MonthHits = Math.Max(0, x.Int());
                perFirm.TryGetValue(d.Place, out int atFirm);
                if (d.Id > 0 && f.DealOf(d.Id) == null && atFirm < DeployCatalogue.Most * 2 && f.Deals.Count < FirmsCatalogue.FirmsMost * DeployCatalogue.Most * 2)
                {
                    perFirm[d.Place] = atFirm + 1;
                    f.Deals.Add(d);
                    f.NextId = Math.Max(f.NextId, d.Id + 1);
                }
            }
            foreach (Fields x in r.Records('m'))
            {
                Deployment d = f.DealOf(x.Int());
                if (d != null)
                {
                    d.AddMonth(new DeployMonth { Day = x.Int(), Average = Math.Max(0, x.Int()), Billed = Math.Max(0L, x.Long()), Tries = Math.Max(0, x.Int()), Hits = Math.Max(0, x.Int()) });
                }
            }
            return f;
        }
    }
}

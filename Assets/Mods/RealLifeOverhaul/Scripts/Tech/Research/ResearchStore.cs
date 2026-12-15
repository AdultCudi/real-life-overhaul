using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The tech firms' labs in the save: one line under <see cref="Key"/> in <see cref="TechWriter"/>'s format, a header (h), a lab for each firm (f), the technologies each owns (n) and
    /// the projects under way (j), each record's fields in the order <see cref="Write"/> writes them. New fields go at the end of a record; a record with fewer reads the rest as they
    /// start, and one with more is read as far as it is known. A save without the line loads empty, and an older RLO never reads it. The rivals' labs are one more field of their
    /// product's record in <c>reallife:tech_sector</c> (SectorStore), which the Going Public share carries as it carries the rest; the player's own labs never leave the machine.
    /// A record that cannot be true is let go or put right as it is read (a level past a technology's top is the top), so a damaged line never breaks a lab. Game-free.
    /// COST: the line written and read when the game saves and loads, a few thousand characters for the largest lab.
    /// </summary>
    public static class ResearchStore
    {
        public const string Key = "reallife:tech_research";
        public const int Version = 1;

        public static ResearchFile Load(Dictionary<string, string> data, out int version) => TechLines.Load(data, Key, Version, Read, out version);

        public static string Write(ResearchFile file)
        {
            var w = new TechWriter(Version);
            w.Part('h').Record().Add(file.LastDay).Add(file.Started).Add(file.FirstDay).Add(file.LabDay);
            w.Part('f');
            foreach (LabFirm lab in file.Labs)
            {
                w.Record().Place(lab.Place).Add(lab.Bank).Add(lab.Share).Add(lab.Heritage).Add(lab.Reviewed).Add(lab.Until).Add(lab.Steer).Add(lab.SteerUntil).Add(lab.Hard).Add(lab.HardUntil);
                for (int t = 0; t < lab.Spent.Length; t++)
                {
                    w.Add(lab.Spent[t]);
                }
                for (int t = 0; t < lab.Gen.Length; t++)
                {
                    w.Add(lab.Gen[t]);
                }
                w.Add(lab.Since).Add(lab.Frac).Add(lab.Carry).Add(lab.Publish).Add(lab.LastRp).Add(lab.Fresh);
            }
            w.Part('n');
            foreach (LabFirm lab in file.Labs)
            {
                foreach (OwnedNode n in lab.Nodes)
                {
                    w.Record().Place(lab.Place).Add(n.Id).Add(n.Level);
                }
            }
            w.Part('j');
            foreach (LabFirm lab in file.Labs)
            {
                foreach (ResearchProject p in lab.Projects)
                {
                    w.Record().Place(lab.Place).Add(p.Id).Add(p.From).Add(p.To).Add(p.Start).Add(p.Done).Add(p.Pace).Add(p.Rp).Add(p.Cents);
                }
            }
            w.Part('k');
            foreach (LabFirm lab in file.Labs)
            {
                if (lab.Told != 0 || lab.DueTold != 0 || lab.DriftTold != 0)
                {
                    w.Record().Place(lab.Place).Add(lab.Told).Add(lab.DueTold).Add(lab.DriftTold);
                }
            }
            w.Part('b');
            foreach (LabFirm lab in file.Labs)
            {
                if (lab.LabOwn != 0 || lab.LabOwnBefore != 0)
                {
                    w.Record().Place(lab.Place).Add(lab.LabOwn).Add(lab.LabOwnBefore);
                }
            }
            return w.ToString();
        }

        public static ResearchFile Read(string text, out int version)
        {
            var r = new TechReader(text);
            version = r.Version;
            var file = new ResearchFile();
            Fields h = r.One('h');
            file.LastDay = Math.Max(0, h.Int());
            file.Started = h.Bool();
            file.FirstDay = Math.Max(0, h.Int());
            file.LabDay = Math.Max(0, h.Int());
            int records = 0;
            foreach (Fields x in r.Records('f'))
            {
                var lab = new LabFirm
                {
                    Place = x.Place(), Bank = Math.Min(long.MaxValue / 4, Math.Max(0L, x.Long())), Share = Clamp(x.Int(), 0, ResearchCatalogue.ShareMost),
                    Heritage = x.Bool(), Reviewed = Math.Max(0, x.Int()),
                    Until = Math.Max(0, x.Int()), Steer = Clamp(x.Int(-1), -1, (int)ResearchBranch.Count - 1), SteerUntil = Math.Max(0, x.Int()),
                    Hard = Clamp(x.Int(), 0, ResearchCatalogue.Hards - 1), HardUntil = Math.Max(0, x.Int())
                };
                for (int t = 0; t < lab.Spent.Length; t++)
                {
                    lab.Spent[t] = Math.Min(ResearchCatalogue.GenerationMost * 100, Math.Max(0L, x.Long()));   // Learn times it by a thousand
                }
                for (int t = 0; t < lab.Gen.Length; t++)
                {
                    lab.Gen[t] = Clamp(x.Int(), 0, ResearchCatalogue.GensMost);
                }
                lab.Since = Math.Max(0, x.Int());
                lab.Frac = Clamp(x.Int(), 0, 999);
                lab.Carry = Clamp(x.Int(), 0, 999);
                lab.Publish = Clamp(x.Int(), 0, ResearchRules.PublishChoices - 1);
                lab.LastRp = Math.Min(ResearchCatalogue.GenerationMost * 2, Math.Max(0L, x.Long()));
                lab.Fresh = Clamp(x.Int(), 0, 1000000);
                if (lab.Place.Length > 0 && file.LabAt(lab.Place) == null && file.Labs.Count < ResearchCatalogue.FirmsMost && ++records <= ResearchCatalogue.Stored)
                {
                    file.Labs.Add(lab);
                }
            }
            foreach (Fields x in r.Records('n'))
            {
                LabFirm lab = file.LabAt(x.Place());
                ResearchNode node = ResearchCatalogue.ById(x.Int());
                int level = x.Int();
                if (lab != null && node != null && level > 0 && lab.LevelOf(node.Id) == 0 && ++records <= ResearchCatalogue.Stored)
                {
                    lab.SetLevel(node.Id, Math.Min(level, node.Levels));
                }
            }
            foreach (Fields x in r.Records('j'))
            {
                LabFirm lab = file.LabAt(x.Place());
                var p = new ResearchProject
                {
                    Id = x.Int(), From = Math.Max(0, x.Int()), To = Math.Max(0, x.Int()), Start = x.Int(), Done = x.Int(), Pace = Clamp(x.Int(), 0, ResearchCatalogue.Paces - 1),
                    Rp = Math.Max(0L, x.Long()), Cents = Math.Max(0L, x.Long())
                };
                if (lab != null && Known(p) && lab.ProjectOn(p.Id) == null && lab.Projects.Count < ResearchCatalogue.BenchesMost && ++records <= ResearchCatalogue.Stored)
                {
                    lab.Projects.Add(p);
                }
            }
            foreach (Fields x in r.Records('k'))
            {
                LabFirm lab = file.LabAt(x.Place());
                if (lab != null)
                {
                    lab.Told = Math.Max(0, x.Int());
                    lab.DueTold = Math.Max(0, x.Int());
                    lab.DriftTold = Math.Max(0, x.Int());
                }
            }
            foreach (Fields x in r.Records('b'))
            {
                LabFirm lab = file.LabAt(x.Place());
                if (lab != null)
                {
                    lab.LabOwn = Math.Min(LabOwnMost, Math.Max(0L, x.Long()));
                    lab.LabOwnBefore = Math.Min(LabOwnMost, Math.Max(0L, x.Long()));
                }
            }
            return file;
        }

        private const long LabOwnMost = 1000000000L;   // a lab's day of points in thousandths, far past any it can earn

        // A project of a technology the tables know, or of a tree's generation, with levels that go up and stay inside the technology's: the rest is put right or let go.
        private static bool Known(ResearchProject p)
        {
            if (ResearchCatalogue.IsGeneration(p.Id))
            {
                p.From = Math.Max(0, p.From);
                p.To = Math.Max(p.From + 1, p.To);
                return ResearchCatalogue.Stands(ResearchCatalogue.TreeOfNode(p.Id));
            }
            ResearchNode node = ResearchCatalogue.ById(p.Id);
            if (node == null)
            {
                return false;
            }
            p.To = Math.Max(1, Math.Min(node.Levels, p.To));
            p.From = Math.Max(0, Math.Min(p.To - 1, p.From));
            return true;
        }

        private static int Clamp(int value, int least, int most) => value < least ? least : value > most ? most : value;
    }
}

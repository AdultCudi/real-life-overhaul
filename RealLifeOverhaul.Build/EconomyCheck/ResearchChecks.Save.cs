using System;
using System.Collections.Generic;
using RealLifeOverhaul;
using RealLifeOverhaul.Tech;

// The labs in the save (the design's 4.12 check 9) and the review's rules (check 10): every field round trips, an older line and a damaged one load, and what cannot be true is let go or
// put right as it is read; a review lifts the lab, steers its days and pushes it as it says, and a manager's is worth their strength.
internal static partial class Program
{
    // A file with three labs that hold every field at a value it is not by default: a place with a '~' in it, a whole tree, projects on every bench, a generation, the header.
    private static ResearchFile ResearchRichFile()
    {
        var file = new ResearchFile { LastDay = 412, Started = true, FirstDay = 55 };
        for (int k = 0; k < 3; k++)
        {
            var lab = new LabFirm
            {
                Place = "Elm Street~" + (10 + k), Bank = 1234567890123L + k, Share = k + 1, Heritage = k % 2 == 0, Reviewed = 300 + k, Until = 314 + k, Steer = k, SteerUntil = 316 + k, Hard = k, HardUntil = 318 + k,
                Since = 100 + k, Frac = 250 + k, Carry = 700 + k, Publish = k % 3, LastRp = 4500L + k, Fresh = 2 + k
            };
            for (int t = 0; t < ResearchCatalogue.Trees; t++)
            {
                lab.Spent[t] = 5000L * (t + 1) + k;
                lab.Gen[t] = t + k;
            }
            file.Labs.Add(lab);
        }
        foreach (ResearchNode n in ResearchCatalogue.Nodes)
        {
            file.Labs[0].SetLevel(n.Id, n.Levels);
        }
        file.Labs[1].SetLevel(101, 2);
        file.Labs[1].SetLevel(105, 1);
        file.Labs[0].Projects.Clear();
        int[] ids = { 190, 290, 301, 401 };
        for (int i = 0; i < ids.Length; i++)
        {
            file.Labs[0].Projects.Add(new ResearchProject { Id = ids[i], From = i % 2, To = i % 2 + 1, Start = 400 + i, Done = 430 + i * 3, Pace = i % 3, Rp = 3900L + i, Cents = 5850000L + i });
        }
        file.Labs[1].Projects.Add(new ResearchProject { Id = 102, From = 0, To = 3, Start = 410, Done = 450, Pace = 1, Rp = 900, Cents = 1350000 });
        return file;
    }

    // The same two labs' every field set against another's, as a number of differences (0 when they are the same).
    private static int ResearchDifferences(ResearchFile a, ResearchFile b)
    {
        int d = a.LastDay != b.LastDay || a.Started != b.Started || a.FirstDay != b.FirstDay || a.Labs.Count != b.Labs.Count ? 1 : 0;
        for (int i = 0; d == 0 && i < a.Labs.Count; i++)
        {
            LabFirm x = a.Labs[i], y = b.Labs[i];
            d += x.Place != y.Place || x.Bank != y.Bank || x.Share != y.Share || x.Heritage != y.Heritage || x.Reviewed != y.Reviewed || x.Until != y.Until || x.Steer != y.Steer ? 1 : 0;
            d += x.SteerUntil != y.SteerUntil || x.Hard != y.Hard || x.HardUntil != y.HardUntil || x.Since != y.Since || x.Frac != y.Frac || x.Carry != y.Carry ? 1 : 0;
            d += x.Publish != y.Publish || x.LastRp != y.LastRp || x.Fresh != y.Fresh ? 1 : 0;
            for (int t = 0; t < x.Spent.Length; t++)
            {
                d += x.Spent[t] != y.Spent[t] || x.Gen[t] != y.Gen[t] ? 1 : 0;
            }
            d += x.Nodes.Count != y.Nodes.Count || x.Projects.Count != y.Projects.Count ? 1 : 0;
            for (int n = 0; n < x.Nodes.Count && n < y.Nodes.Count; n++)
            {
                d += x.Nodes[n].Id != y.Nodes[n].Id || x.Nodes[n].Level != y.Nodes[n].Level ? 1 : 0;
            }
            for (int p = 0; p < x.Projects.Count && p < y.Projects.Count; p++)
            {
                ResearchProject u = x.Projects[p], v = y.Projects[p];
                d += u.Id != v.Id || u.From != v.From || u.To != v.To || u.Start != v.Start || u.Done != v.Done || u.Pace != v.Pace || u.Rp != v.Rp || u.Cents != v.Cents ? 1 : 0;
            }
        }
        return d;
    }

    // A line's parts, taken apart and put together with a change to one part's records: (text, part letter, how each record changes).
    private static string ResearchEdit(string text, char part, Func<string, string> change)
    {
        string[] parts = text.Split('~');
        for (int i = 1; i < parts.Length; i++)
        {
            if (parts[i].Length >= 2 && parts[i][0] == part && parts[i][1] == ':')
            {
                string[] records = parts[i].Substring(2).Split(';');
                for (int r = 0; r < records.Length; r++)
                {
                    records[r] = records[r].Length > 0 ? change(records[r]) : records[r];
                }
                parts[i] = part + ":" + string.Join(";", records);
            }
        }
        return string.Join("~", parts);
    }

    private static void ResearchSaveChecks()
    {
        ResearchFile file = ResearchRichFile();
        string text = ResearchStore.Write(file);
        ResearchFile back = ResearchStore.Read(text, out int version);
        Check(version == 1 && ResearchDifferences(file, back) == 0 && ResearchStore.Write(back) == text && back.Labs[0].Place == "Elm Street~10" && back.Labs[0].Nodes.Count == ResearchCatalogue.Nodes.Length && back.Labs[0].Projects.Count == 4,
            "research save: every field of every lab, node and project, and the header, comes back as it went in, a place with a '~' too (" + text.Length + " characters, " + ResearchDifferences(file, back) + " differences)");
        // a save without the line loads empty; a damaged line is kept as it was; a newer version's is read as far as it can be
        var data = new Dictionary<string, string>();
        Check(ResearchStore.Load(data, out int none) == null && none == 0, "research save: a save with no line has no file, and the part starts with an empty one");
        data[ResearchStore.Key] = "this is not a line";
        Check(ResearchStore.Load(data, out _) == null && SaveLines.IsKept(data, ResearchStore.Key) && data[ResearchStore.Key] == "this is not a line",
            "research save: a line that cannot be read is kept exactly as it was, and the part starts afresh");
        data[ResearchStore.Key] = text;
        Check(ResearchDifferences(ResearchStore.Load(data, out int loaded), file) == 0 && loaded == 1, "research save: a line loads through the same door the director uses");
        string newer = "v=2" + text.Substring(text.IndexOf('~'));
        ResearchFile later = ResearchStore.Read(newer, out int laterVersion);
        Check(laterVersion == 2 && ResearchDifferences(later, file) == 0, "research save: a newer version's line is read as far as this one knows it");
        // an older line: records with fewer fields read the rest as they start; one with more is read as far as it is known; an unknown part is passed over
        ResearchFile fewer = ResearchStore.Read(ResearchEdit(text, 'f', r => string.Join("|", new List<string>(r.Split('|')).GetRange(0, 10))), out _);
        Check(fewer.Labs.Count == 3 && fewer.Labs[0].Bank == file.Labs[0].Bank && fewer.Labs[0].Steer == file.Labs[0].Steer && fewer.Labs[0].Spent[0] == 0 && fewer.Labs[0].Gen[1] == 0 && fewer.Labs[0].Since == 0
              && fewer.Labs[0].Frac == 0 && fewer.Labs[0].Carry == 0 && fewer.Labs[0].Nodes.Count == ResearchCatalogue.Nodes.Length,
            "research save: a lab's record from before its later fields was written reads them as they start and loses nothing it had");
        string more = ResearchEdit(ResearchEdit(ResearchEdit(text, 'f', r => r + "|77|88"), 'n', r => r + "|5"), 'j', r => r + "|9|9") + "~z:1|2|3;4|5";
        Check(ResearchDifferences(ResearchStore.Read(more, out _), file) == 0, "research save: records with more fields than this one knows, and a part it does not know, are read as far as they are known");
        // what cannot be true is let go or put right as it is read: a level past a technology's top is its top; a technology the tables do not know, a firm that is gone and a second record of
        // a technology are let go; a bench over four, a second project on one technology and one of a technology that is no technology are let go; a pace past the last is the last
        ResearchFile put = ResearchStore.Read(ResearchEdit(text, 'n', r => r.StartsWith("Elm Street%7E11|101|", StringComparison.Ordinal) ? "Elm Street%7E11|101|9" : r), out _);
        string extra = text.Replace("~j:", ";Elm Street%7E10|999|2;Elm Street%7E10|102|0;Gone Street%7E1|101|1;Elm Street%7E11|101|1~j:");
        ResearchFile cleaned = ResearchStore.Read(extra, out _);
        bool levels = put.Labs[1].LevelOf(101) == 3 && cleaned.Labs[0].Nodes.Count == ResearchCatalogue.Nodes.Length && cleaned.Labs[1].LevelOf(101) == 2 && cleaned.LabAt("Gone Street~1") == null && cleaned.Labs[0].LevelOf(999) == 0;
        string spare = text.Replace("~j:", "~j:Elm Street%7E10|102|0|1|1|1|0|1|1;Elm Street%7E10|103|0|1|1|1|0|1|1;Elm Street%7E10|499|0|1|1|1|0|1|1;Gone Street%7E1|102|0|1|1|1|0|1|1;");
        ResearchFile many = ResearchStore.Read(spare, out _);
        bool benches = many.Labs[0].Projects.Count == ResearchCatalogue.BenchesMost && many.LabAt("Gone Street~1") == null && many.Labs[0].ProjectOn(499) == null;
        string twice = text.Replace("~j:", "~j:Elm Street%7E10|190|0|1|1|9|0|1|1;");
        string bad = ResearchEdit(text, 'j', r => r.StartsWith("Elm Street%7E11|102|", StringComparison.Ordinal) ? "Elm Street%7E11|102|2|3|410|450|9|900|1350000" : r);
        ResearchProject clamped = ResearchStore.Read(bad, out _).Labs[1].ProjectOn(102);
        bool dup = ResearchStore.Read(twice, out _).Labs[0].Projects.Count == 4, pace = clamped != null && clamped.To == 3 && clamped.From < clamped.To && clamped.Pace == 2;
        Check(levels && benches && dup && pace,
            "research save: a level past a technology's top is its top, a technology or a firm the tables do not know is let go, a bench over four and a second project on one technology are let go, a pace past the last is the last"
            + " (levels " + levels + ", benches " + benches + ", second project " + dup + ", pace " + pace + ")");
        // forty firms whose labs own whole trees (60 technologies and 4 projects each, 2,600 records) all come back; a file past the most firms is cut at the most
        var many2 = new ResearchFile();
        for (int i = 0; i < 40; i++)
        {
            LabFirm rich = ResearchLab(100000, 101, 1);
            rich.Place = "P" + i;
            for (int n = 0; n < ResearchCatalogue.Nodes.Length; n++)
            {
                rich.SetLevel(ResearchCatalogue.Nodes[n].Id, 1);
            }
            for (int b = 0; b < ResearchCatalogue.BenchesMost; b++)
            {
                rich.Projects.Add(new ResearchProject { Id = ResearchCatalogue.Nodes[b].Id, From = 1, To = 2, Start = 1, Done = 9, Pace = 0, Rp = 10, Cents = 10 });
            }
            many2.Labs.Add(rich);
        }
        ResearchFile big = ResearchStore.Read(ResearchStore.Write(many2), out _);
        bool forty = big.Labs.Count == 40 && big.LabAt("P39") != null && big.LabAt("P39").Nodes.Count == ResearchCatalogue.Nodes.Length && big.LabAt("P39").Projects.Count == ResearchCatalogue.BenchesMost;
        var flood = new ResearchFile();
        for (int i = 0; i < ResearchCatalogue.FirmsMost + 20; i++)
        {
            flood.Labs.Add(new LabFirm { Place = "P" + i, Bank = 5 });
        }
        Check(forty && ResearchStore.Read(ResearchStore.Write(flood), out _).Labs.Count == ResearchCatalogue.FirmsMost && ResearchStore.Read("v=1~h:-5|1~f:", out _).LastDay == 0,
            "research save: forty labs of whole trees come back whole, no more labs than the firms' file keeps, and a header that cannot be true is put right (" + big.Labs.Count + " labs)");
        // a damaged line never breaks a lab: a generation, a bank, a last price and a spend too large to be true are put to a top that cannot overflow what is done with them
        var wildLab = new LabFirm { Place = "W", Bank = long.MaxValue, LastRp = long.MaxValue };
        wildLab.Spent[0] = long.MaxValue;
        wildLab.Gen[0] = 2000000000;
        var gens = new ResearchFile();
        gens.Labs.Add(wildLab);
        LabFirm genBack = ResearchStore.Read(ResearchStore.Write(gens), out _).Labs[0];
        bool tops = genBack.Bank <= long.MaxValue / 4 && genBack.LastRp <= ResearchCatalogue.GenerationMost * 2 && ResearchRules.PatentFee(genBack) > 0 && genBack.Spent[0] <= ResearchCatalogue.GenerationMost * 100;
        Check(tops && genBack.Gen[0] == ResearchCatalogue.GensMost && ResearchRules.EffectOf(genBack, 1).Pace >= 0 && ResearchRules.EffectOf(genBack, 1).Pace <= ResearchCatalogue.GenerationPace * ResearchCatalogue.GensMost + 100000,
            "research save: a damaged line's bank, last price and generation are put to a top, so a patent is never free by overflow and a pace never wraps negative");
        // the rivals' record: the lab is the 18th field, appended; a record from before reads it as none, and the first seventeen read as they did
        SectorFile sector = SectorFresh(5);
        for (int i = 0; i < sector.Rivals.Count; i++)
        {
            sector.Rivals[i].Lab = 1000L * (i * 777 - 400);
        }
        string line = SectorStore.Write(sector);
        SectorFile read = SectorStore.Read(line, out _);
        bool roundTrip = read.Rivals.Count == sector.Rivals.Count;
        for (int i = 0; roundTrip && i < sector.Rivals.Count; i++)
        {
            roundTrip &= read.Rivals[i].Lab == sector.Rivals[i].Lab && read.Rivals[i].Compute == sector.Rivals[i].Compute && read.Rivals[i].Customers == sector.Rivals[i].Customers && read.Rivals[i].Features == sector.Rivals[i].Features;
        }
        string old = ResearchEdit(line, 'r', r => r.Substring(0, r.LastIndexOf('|')));
        SectorFile oldRead = SectorStore.Read(old, out _);
        bool older = oldRead.Rivals.Count == sector.Rivals.Count;
        for (int i = 0; older && i < sector.Rivals.Count; i++)
        {
            older &= oldRead.Rivals[i].Lab == 0 && oldRead.Rivals[i].Compute == sector.Rivals[i].Compute && oldRead.Rivals[i].Name == sector.Rivals[i].Name && oldRead.Rivals[i].Peak == sector.Rivals[i].Peak;
        }
        string shared = SectorShare.Write(sector);
        bool fields = true;
        foreach (string record in ResearchRecords(shared, 'r'))
        {
            fields &= record.Split('|').Length == 18;
        }
        Check(roundTrip && older && fields && ResearchRecords(line, 'r').Length == sector.Rivals.Count, "research save: a rival's lab is the 18th field of its record, as the shared record carries it, and a record from before reads it as none with the first seventeen as they were");
    }

    private static string[] ResearchRecords(string text, char part)
    {
        foreach (string p in text.Split('~'))
        {
            if (p.Length >= 2 && p[0] == part && p[1] == ':')
            {
                return p.Substring(2).Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            }
        }
        return new string[0];
    }

    // ---------------------------------------------------------------- 10. the review's rules

    private static void ResearchReviewChecks()
    {
        var firm = new Firm { Place = "p", Debt = 100 };
        LabFirm lab = ResearchLab(0);
        lab.Since = 10;
        int moved = ResearchRules.Review(lab, firm, (int)ResearchBranch.Run, ResearchCatalogue.HardCrash, 100);
        Check(lab.Reviewed == 100 && lab.Until == 114 && lab.Steer == 1 && lab.SteerUntil == 114 && lab.Hard == 1 && lab.HardUntil == 114 && moved == 60 && firm.Debt == 160,
            "research review: a review lifts the lab for a fortnight, pushes a branch and a crash for as long, and leaves its debt on the firm (" + moved + " thousandths)");
        Check(ResearchRules.ReviewFactor(lab, 100) == 1150 && ResearchRules.ReviewFactor(lab, 113) == 1150 && ResearchRules.ReviewFactor(lab, 114) == 1000 && ResearchRules.ReviewFactor(lab, 127) == 1000
              && ResearchRules.ReviewFactor(lab, 128) == 900 && ResearchRules.Adrift(lab, 128) && !ResearchRules.Adrift(lab, 127) && !ResearchRules.Adrift(lab, 100)
              && ResearchRules.HardFactor(lab, 113) == 1300 && ResearchRules.HardFactor(lab, 114) == 1000,
            "research review: the lift is a sixth more for a fortnight, a lab left alone for four weeks drifts a tenth, and a crash earns a third more points for as long as it lasts");
        LabFirm never = ResearchLab(0);
        never.Since = 10;
        Check(ResearchRules.ReviewFactor(never, 37) == 1000 && ResearchRules.ReviewFactor(never, 38) == 900 && !ResearchRules.Adrift(null, 5) && ResearchRules.ReviewFactor(null, 5) == 1000,
            "research review: a lab never reviewed drifts four weeks after it first ran");
        var careful = new Firm { Debt = 20 };
        ResearchRules.Review(ResearchLab(0), careful, 0, ResearchCatalogue.HardCareful, 5);
        var crash = new Firm { Debt = 990 };
        LabFirm cl = ResearchLab(0);
        ResearchRules.Review(cl, crash, 0, ResearchCatalogue.HardCrash, 5);
        Check(careful.Debt == 0 && crash.Debt == 1000 && ResearchRules.HardFactor(cl, 6) == 1300 && ResearchCatalogue.HardPoints[ResearchCatalogue.HardCareful] == 900,
            "research review: being careful pays debt down and earns a tenth less, a crash adds debt and never past the top");
        // a manager's review is worth their strength: the window of the lift, the push and the branch
        LabFirm half = ResearchLab(0), none = ResearchLab(0), over = ResearchLab(0);
        ResearchRules.Review(half, firm, 0, 0, 50, 500);
        ResearchRules.Review(none, firm, 0, 0, 50, 0);
        ResearchRules.Review(over, firm, 0, 0, 50, 5000);
        Check(half.Until == 57 && none.Until == 50 && none.Reviewed == 50 && over.Until == 64 && ResearchRules.ReviewFactor(none, 50) == 1000 && ResearchRules.ReviewFactor(half, 56) == 1150 && ResearchRules.ReviewFactor(half, 57) == 1000,
            "research review: a manager's review lasts their strength's share of the fortnight, none at no strength, never more than a whole one");
        // the push shortens the days of its branch's projects begun while it lasts, and no other
        LabFirm steered = ResearchLab(100000);
        ResearchRules.Review(steered, firm, (int)ResearchBranch.Run, 0, 200);
        ResearchQuote run = ResearchRules.Quote(steered, 105, 1, 0, 205, 1, long.MaxValue / 8, 1000), build = ResearchRules.Quote(steered, 101, 1, 0, 205, 1, long.MaxValue / 8, 1000),
            after = ResearchRules.Quote(steered, 105, 1, 0, 214, 1, long.MaxValue / 8, 1000), rush = ResearchRules.Quote(steered, 105, 1, ResearchCatalogue.PaceRush, 205, 1, long.MaxValue / 8, 1000);
        Check(run.Days == 6 && build.Days == 7 && after.Days == 7 && rush.Days == 3 && run.Rp == build.Rp * 60 / 150 && ResearchRules.SteerCut(steered, ResearchCatalogue.ById(105), 205) == 150
              && ResearchRules.SteerCut(steered, ResearchCatalogue.ById(101), 205) == 0 && ResearchRules.SteerCut(steered, null, 205) == 0,
            "research review: a project of the branch the review pushed takes a sixth fewer days while that lasts and no other branch's does (" + run.Days + " days against " + build.Days + ")");
    }
}

using System;
using System.Collections.Generic;
using RealLifeOverhaul;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Interiors;
using RealLifeOverhaul.Utilities;

// A store's line it cannot read is kept in the save exactly as it was read (Core/SaveLines), whatever the feature writes
// there afresh; a line it reads, of a later version too, is the feature's to write.
internal static partial class Program
{
    private static void SaveLinesKept()
    {
        SaveLines.Told = null;
        string good = CityStore.Write(CityModel.Open(4242, 1));
        string later = good.Replace("v=" + CityStore.Version + "~", "v=" + (CityStore.Version + 1) + "~");
        var save = new Dictionary<string, string>
        {
            { CityStore.Key, "a line damaged beyond reading" },
            { UtilitiesStore.Key, "nonsense" },
        };
        CityState city = CityStore.Load(save, CityStore.Key, out int version);
        UtilitiesState utilities = UtilitiesStore.Load(save, out version);
        Check(city == null && utilities == null, "save lines: a damaged line gives no state (the feature starts afresh)");
        Check(SaveLines.IsKept(save, CityStore.Key) && SaveLines.IsKept(save, UtilitiesStore.Key), "save lines: the damaged lines are kept");

        // The features write their fresh state at the save; the kept lines go back as they were read.
        save[CityStore.Key] = good;
        save.Remove(UtilitiesStore.Key);
        SaveLines.PutBack(save);
        Check(save[CityStore.Key] == "a line damaged beyond reading" && save[UtilitiesStore.Key] == "nonsense", "save lines: a damaged line is never written over or removed");

        // Another save: a line of a later version is read as far as this version can, said, and the feature's to write.
        string told = null;
        SaveLines.Later = (key, versions) => told = key;
        var next = new Dictionary<string, string> { { CityStore.Key, later } };
        CityState read = CityStore.Load(next, CityStore.Key, out version);
        Check(read != null && version == CityStore.Version + 1 && !SaveLines.IsKept(next, CityStore.Key) && told == CityStore.Key,
            "save lines: a later version's line is read and said, not kept (the feature's progress is saved)");
        next[CityStore.Key] = CityStore.Write(read);
        Check(SaveLines.PutBack(next) == 0 && next[CityStore.Key] == CityStore.Write(read), "save lines: a later version's line is written by the feature");
        next["reallife:economy_estate"] = "damaged";
        SaveLines.Unreadable(next, "reallife:economy_estate", "it could not be read");
        Check(SaveLines.IsKept(next, "reallife:economy_estate") && !SaveLines.IsKept(save, CityStore.Key), "save lines: a save read later has its own kept lines");
        SaveLines.Later = null;

        // Interiors and decor (two lines of their own, main since 0.7.3): a line of a later shape, and rules that cannot be
        // read, are kept; the lines this version reads, of either version, are the feature's.
        var rooms = new Dictionary<string, string> { { InteriorStore.Key, "3|shop,1,2,3,4,5,6,7" }, { InteriorStore.RulesKey, "2,40" } };
        InteriorStore fresh = InteriorStore.Load(rooms);
        Check(fresh.Files.Count == 0 && fresh.RulesFrom == InteriorFile.Unset && SaveLines.IsKept(rooms, InteriorStore.Key) && SaveLines.IsKept(rooms, InteriorStore.RulesKey),
            "save lines: interiors' lines of a later shape are kept, and the feature starts afresh");
        rooms[InteriorStore.Key] = fresh.Write();
        rooms[InteriorStore.RulesKey] = "1,52";
        Check(SaveLines.PutBack(rooms) == 2 && rooms[InteriorStore.Key] == "3|shop,1,2,3,4,5,6,7" && rooms[InteriorStore.RulesKey] == "2,40", "save lines: interiors' kept lines go back as they were read");
        var known = new Dictionary<string, string> { { InteriorStore.Key, "2|shop,1,2,3,4,5,6" }, { InteriorStore.RulesKey, "1,40" } };
        InteriorStore read2 = InteriorStore.Load(known);
        Check(read2.Files.Count == 1 && read2.RulesFrom == 40 && !SaveLines.IsKept(known, InteriorStore.Key) && !SaveLines.IsKept(known, InteriorStore.RulesKey)
              && InteriorStore.Readable("1|shop,1,2,3,4,5") && InteriorStore.Readable(null) && !InteriorStore.Readable("damaged"),
            "save lines: interiors' lines this version reads are the feature's (either version), a damaged one is not");

        // A line this version reads is the feature's.
        var plain = new Dictionary<string, string> { { CityStore.Key, good } };
        Check(CityStore.Load(plain, CityStore.Key, out version) != null && !SaveLines.IsKept(plain, CityStore.Key), "save lines: a good line is not kept");
        plain[CityStore.Key] = "changed";
        Check(SaveLines.PutBack(plain) == 0 && plain[CityStore.Key] == "changed", "save lines: a good line is written as the feature writes it");
        SaveLines.Forget();
        SaveLinesStores();
        SaveLinesMarks();
    }

    // A record of a save line is told by its mark ("p", "g"). Two features that give their records the same mark in one line are joined without a word: the second
    // one's records go to the first one's reader. So in a run of else-ifs that compares one name with written marks, no mark may stand twice, and no save line's key twice.
    private static void SaveLinesMarks()
    {
        string root = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts"));
        var test = new System.Text.RegularExpressions.Regex("^(\\s*)(else )?if \\((\\w+(?:\\.\\w+)?) == (\"[^\"]*\"|'[^']*')\\)");
        var key = new System.Text.RegularExpressions.Regex("const string \\w*Key = \"(reallife:[^\"]+)\"");
        var twice = new List<string>();
        var keys = new Dictionary<string, string>(System.StringComparer.Ordinal);
        int files = 0, read = 0;
        foreach (string path in System.IO.Directory.GetFiles(root, "*.cs", System.IO.SearchOption.AllDirectories))
        {
            files++;
            var chains = new Dictionary<string, HashSet<string>>(System.StringComparer.Ordinal);
            string name = System.IO.Path.GetFileName(path);
            foreach (string line in System.IO.File.ReadLines(path))
            {
                System.Text.RegularExpressions.Match m = test.Match(line);
                if (m.Success)
                {
                    read++;
                    string chain = m.Groups[1].Value.Length + " " + m.Groups[3].Value;
                    if (!m.Groups[2].Success || !chains.TryGetValue(chain, out HashSet<string> marks))
                    {
                        chains[chain] = marks = new HashSet<string>(System.StringComparer.Ordinal);
                    }
                    if (!marks.Add(m.Groups[4].Value))
                    {
                        twice.Add(name + ": " + line.Trim());
                    }
                }
                System.Text.RegularExpressions.Match k = key.Match(line);
                if (k.Success)
                {
                    if (keys.TryGetValue(k.Groups[1].Value, out string at))
                    {
                        twice.Add(name + " and " + at + ": the key " + k.Groups[1].Value);
                    }
                    keys[k.Groups[1].Value] = name;
                }
            }
        }
        Check(files > 1000 && read > 100 && keys.Count > 20 && twice.Count == 0,
            "save lines: no reader is given the same mark twice and no two features write the same line (" + files + " sources, " + read + " tests of a mark, " + keys.Count + " lines"
            + (twice.Count > 0 ? "; twice: " + string.Join("; ", twice) : string.Empty) + ")");
    }

    // The job, career, justice and business stores: a line of another version, or one cut short, is kept as it was read and put back at the
    // save, and the feature starts afresh; a line they read is the feature's. (They once dropped it silently: Parse returned, nothing was kept.)
    private static void SaveLinesStores()
    {
        SaveLines.Told = null;
        SaveLines.Forget();
        var data = new Dictionary<string, string>();
        JobState.Load(data, 40);
        CareerState.Load(data);
        JusticeState.Load(data);
        BusinessState.Load(data, 40);
        JobState.Save(data);
        CareerState.Save(data);
        JusticeState.Save(data);
        BusinessState.Save(data);
        string jobs = data["reallife:jobs"], career = data["reallife:career"], justice = data[JusticeState.Key], business = data["reallife:business"];
        Check(!SaveLines.IsKept(data, "reallife:jobs") && !SaveLines.IsKept(data, "reallife:career") && !SaveLines.IsKept(data, JusticeState.Key) && !SaveLines.IsKept(data, "reallife:business"),
            "save lines: the job, career, justice and business lines this version wrote are read and not kept");

        string[] keys = { "reallife:jobs", "reallife:career", JusticeState.Key, "reallife:business" };
        string[] lines = { jobs, career, justice, business };
        var later = new Dictionary<string, string>();
        var told = new List<string>();
        SaveLines.Told = (key, why) => told.Add(key);
        for (int i = 0; i < keys.Length; i++)
        {
            later[keys[i]] = "2" + lines[i].Substring(1);   // the same line as a later version's: the first part is its version
        }
        JobState.Load(later, 40);
        CareerState.Load(later);
        JusticeState.Load(later);
        BusinessState.Load(later, 40);
        bool kept = true;
        for (int i = 0; i < keys.Length; i++)
        {
            kept &= SaveLines.IsKept(later, keys[i]);
        }
        Check(kept && told.Count == keys.Length, "save lines: a job, career, justice or business line of another version is kept and said, not dropped");
        JobState.Save(later);
        CareerState.Save(later);
        JusticeState.Save(later);
        BusinessState.Save(later);
        SaveLines.PutBack(later);
        bool back = true;
        for (int i = 0; i < keys.Length; i++)
        {
            back &= later[keys[i]] == "2" + lines[i].Substring(1);
        }
        Check(back, "save lines: those lines go back as they were read at the save, over what the feature wrote afresh");

        var cut = new Dictionary<string, string> { { "reallife:jobs", "1|x" }, { "reallife:career", "1|-|1,2" }, { "reallife:business", "1|1,2,3" } };
        told.Clear();
        JobState.Load(cut, 40);
        CareerState.Load(cut);
        BusinessState.Load(cut, 40);
        Check(told.Count == 3 && SaveLines.IsKept(cut, "reallife:jobs") && SaveLines.IsKept(cut, "reallife:career") && SaveLines.IsKept(cut, "reallife:business") && JobState.Day == 40,
            "save lines: a line cut short is kept as it was, and the job state starts from today");

        // A job this build has with numbers it cannot read is damage; one it does not have is dropped, as meant.
        string[] jobParts = jobs.Split('|');
        var damaged = new Dictionary<string, string> { { "reallife:jobs", jobs + "|nosuchjob:1,2,3,4,5,6" } };
        SaveLines.Forget();
        JobState.Load(damaged, 40);
        Check(!SaveLines.IsKept(damaged, "reallife:jobs"), "save lines: a job this build does not have is dropped from the line, as meant, and the line is not kept for it");
        if (jobParts.Length > 2)
        {
            string id = jobParts[2].Substring(0, jobParts[2].IndexOf(':'));
            var broken = new Dictionary<string, string> { { "reallife:jobs", jobs + "|" + id + ":1,2,x" } };
            JobState.Load(broken, 40);
            Check(SaveLines.IsKept(broken, "reallife:jobs"), "save lines: a job this build has with numbers it cannot read keeps the line");
        }
        SaveLines.Told = null;
        SaveLines.Forget();
        JobState.Load(null, 1);
        CareerState.Load(null);
        JusticeState.Load(null);
        BusinessState.Load(null, 1);
    }
}

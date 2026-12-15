using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Meta;

// A player found that "People at accidents and on the street" switched the police off the street too (the parked patrol car, the officer
// at a junction, the foot patrols), and that the patrol switch and the patrol slider were one option said twice. Now the street police
// follow Police, "Police on the streets" and "How often officers patrol" alone (People/PatrolOptionRules), the people option is for the
// characters at scenes, and the slider runs from 0 (no foot patrols near you) to 10, taking in the older switch's off as its 0. First the
// rules and the move of the older switch, then the sources that use them, the options page, the coupling kept out for good, and the texts.
internal static partial class Program
{
    private static void PatrolOption()
    {
        PatrolOptionRuleTable();
        PatrolOptionMove();
        PatrolOptionSources();
        PatrolOptionTree();
        PatrolOptionCoupling();
        PatrolOptionWords();
    }

    private const string PatrolOlder = "patrol_officers";
    private const string PatrolSlider = "patrol_frequency";

    // PlayerPrefs, as the game keeps it: a value by key, and nothing at all for a key never saved.
    private sealed class PretendPatrolPrefs : IPatrolStore
    {
        public readonly Dictionary<string, int> Kept = new Dictionary<string, int>(StringComparer.Ordinal);
        public int Writes;

        public bool Has(string id) => Kept.ContainsKey(id);

        public int Get(string id) => Kept.TryGetValue(id, out int value) ? value : 0;

        public void Set(string id, int value)
        {
            Kept[id] = value;
            Writes++;
        }

        public void Clear(string id)
        {
            Kept.Remove(id);
        }

        // What the options page and Settings.Load read: the saved value, else the shipped one.
        public int Slider(int shipped) => Kept.TryGetValue(PatrolSlider, out int value) ? value : shipped;
    }

    private static void PatrolOptionRuleTable()
    {
        // The street police ignore the people option by construction: it is no argument of any of their rules.
        bool streetOk = true, patrolOk = true, staysOk = true;
        for (int police = 0; police < 2; police++)
        {
            for (int presence = 0; presence <= 10; presence++)
            {
                streetOk &= PatrolOptionRules.StreetPoliceWanted(police == 1, presence) == (police == 1 && presence > 0);
                for (int frequency = 0; frequency <= 10; frequency++)
                {
                    patrolOk &= PatrolOptionRules.FootPatrolsWanted(police == 1, frequency, presence) == (police == 1 && frequency > 0 && presence > 0);
                    staysOk &= PatrolOptionRules.FootPatrolStays(police == 1, frequency, presence) == (police == 1 && frequency > 0 && presence > 0);
                }
            }
        }
        Check(streetOk, "patrol option: the parked car and the officer at a junction are wanted with Police on and Police on the streets above 0, and never otherwise");
        Check(patrolOk, "patrol option: a foot patrol is wanted with Police on, How often officers patrol above 0 and Police on the streets above 0, and never otherwise");
        Check(staysOk, "patrol option: a patrol under way stays while Police is on and both sliders are above 0: at 0 on either it is sent off");
        Check(PatrolOptionRules.StartChance(0, 5) == 0f && PatrolOptionRules.StartChance(3, 0) == 0f && PatrolOptionRules.StartChance(-1, 5) == 0f,
            "patrol option: the chance of a new foot patrol is 0 at a slider of 0 and at a presence of 0");
        Check(Math.Abs(PatrolOptionRules.StartChance(3, 5) - 3 * 0.016f * 5) < 1e-6f && Math.Abs(PatrolOptionRules.StartChance(10, 10) - 1.6f) < 1e-6f
              && PatrolOptionRules.StartChance(1, 1) < PatrolOptionRules.StartChance(2, 1) && PatrolOptionRules.StartChance(1, 1) < PatrolOptionRules.StartChance(1, 2),
            "patrol option: from 1 to 10 the chance is what it was (frequency x 0.016 x presence) and grows with both");

        bool crowdOk = true;
        for (int mask = 0; mask < 8; mask++)
        {
            bool people = (mask & 1) != 0, police = (mask & 2) != 0, presenceOn = (mask & 4) != 0;
            crowdOk &= PatrolOptionRules.OfficersMadeAhead(people, police, presenceOn ? 5 : 0) == (people || (police && presenceOn));
            crowdOk &= PatrolOptionRules.CrowdMadeAhead(people) == people;
        }
        bool dueOk = true;
        for (int mask = 0; mask < 16; mask++)
        {
            bool warmed = (mask & 1) != 0, people = (mask & 2) != 0, police = (mask & 4) != 0, presenceOn = (mask & 8) != 0;
            for (int have = 0; have <= 4; have++)
            {
                dueOk &= PatrolOptionRules.OfficersDueAfterLoad(warmed, people, police, presenceOn ? 5 : 0, have, 4) == (warmed && (people || (police && presenceOn)) && have < 4);
            }
        }
        Check(dueOk && PatrolOptionRules.OfficersDueAfterLoad(true, false, true, 5, 0, 4) && !PatrolOptionRules.OfficersDueAfterLoad(true, false, true, 5, 4, 4)
              && !PatrolOptionRules.OfficersDueAfterLoad(true, false, true, 0, 0, 4) && !PatrolOptionRules.OfficersDueAfterLoad(false, false, true, 5, 0, 4),
            "patrol option: officers the pool lacks are made after the load only once warmed, when the street police or people are wanted and fewer than the ready number are made");
        Check(crowdOk, "patrol option: the pool makes officers ahead for the people option or for the street police, and the civilians and paramedics for the people option alone");
        Check(PatrolOptionRules.FileSwitchedOff(0) && !PatrolOptionRules.FileSwitchedOff(1), "patrol option: an older settings file's patrol_officers=0 is the switch off, 1 is on");

        var watch = System.Diagnostics.Stopwatch.StartNew();
        int hits = 0;
        for (int i = 0; i < 300000; i++)
        {
            hits += PatrolOptionRules.FootPatrolsWanted((i & 1) != 0, i % 11, (i >> 1) % 11) ? 1 : 0;
            hits += PatrolOptionRules.StreetPoliceWanted((i & 2) != 0, i % 11) ? 1 : 0;
            hits += PatrolOptionRules.StartChance(i % 11, (i >> 2) % 11) > 0.5f ? 1 : 0;
        }
        watch.Stop();
        Check(hits > 0 && watch.Elapsed.TotalMilliseconds < 50.0, "patrol option: 900,000 asks of the rules take " + watch.Elapsed.TotalMilliseconds.ToString("F1") + " ms (under 50)");
    }

    // Settings.Load for the slider, as it is: the older switch is taken first, then the slider reads its saved value or keeps the shipped 3.
    private static int PatrolOptionLoad(PretendPatrolPrefs prefs)
    {
        PatrolOptionRules.TakeOlderSwitch(prefs);
        return prefs.Slider(3);
    }

    private static void PatrolOptionMove()
    {
        // (a) the switch was off: the slider is 0, written, and the key is gone.
        var off = new PretendPatrolPrefs();
        off.Kept[PatrolOlder] = 0;
        off.Kept[PatrolSlider] = 7;
        bool moved = PatrolOptionRules.TakeOlderSwitch(off);
        Check(moved && off.Kept.Count == 1 && off.Kept[PatrolSlider] == 0 && !off.Has(PatrolOlder), "patrol option: the switch off becomes the slider's 0, written, and the switch's key is deleted");

        // (b) on, with a frequency of 7: nothing changes but the key.
        var on = new PretendPatrolPrefs();
        on.Kept[PatrolOlder] = 1;
        on.Kept[PatrolSlider] = 7;
        Check(!PatrolOptionRules.TakeOlderSwitch(on) && on.Kept[PatrolSlider] == 7 && !on.Has(PatrolOlder) && on.Writes == 0,
            "patrol option: the switch on keeps the slider as the player had it, and only the key is deleted");

        // (c) on and no slider saved: nothing is written, the page's shipped 3 stands.
        var onDefault = new PretendPatrolPrefs();
        onDefault.Kept[PatrolOlder] = 1;
        Check(!PatrolOptionRules.TakeOlderSwitch(onDefault) && !onDefault.Has(PatrolSlider) && onDefault.Writes == 0 && onDefault.Slider(3) == 3,
            "patrol option: the switch on with no slider saved writes nothing, so the slider reads its default");

        // (d) no switch: nothing to take, whatever the slider holds.
        var plain = new PretendPatrolPrefs();
        plain.Kept[PatrolSlider] = 4;
        Check(!PatrolOptionRules.TakeOlderSwitch(plain) && plain.Kept[PatrolSlider] == 4 && plain.Writes == 0, "patrol option: no switch saved changes nothing");
        var fresh = new PretendPatrolPrefs();
        Check(!PatrolOptionRules.TakeOlderSwitch(fresh) && fresh.Kept.Count == 0 && fresh.Writes == 0 && PatrolOptionLoad(fresh) == 3,
            "patrol option: a new player has nothing written and the slider at its default 3");

        // (e) a second start does nothing more; the slider keeps its 0 and the page's reset (which deletes the slider's key) brings back 3 for good.
        int writes = off.Writes;
        bool again = PatrolOptionRules.TakeOlderSwitch(off);
        Check(!again && off.Writes == writes && off.Kept[PatrolSlider] == 0 && PatrolOptionLoad(off) == 0, "patrol option: taken once: a second start writes nothing and the slider still reads 0");
        off.Clear(PatrolSlider);
        Check(PatrolOptionLoad(off) == 3, "patrol option: after the page's reset the slider is at its default and the older switch does not come back");

        // The first slider value an older version could hold was 1, so no saved value clashes with the new 0: every saved 1 to 10 survives the move.
        bool kept = true;
        for (int value = 1; value <= 10; value++)
        {
            var one = new PretendPatrolPrefs();
            one.Kept[PatrolOlder] = 1;
            one.Kept[PatrolSlider] = value;
            kept &= PatrolOptionLoad(one) == value;
            var gone = new PretendPatrolPrefs();
            gone.Kept[PatrolOlder] = 0;
            gone.Kept[PatrolSlider] = value;
            kept &= PatrolOptionLoad(gone) == 0;
        }
        Check(kept, "patrol option: for every saved slider value from 1 to 10 the switch on keeps it and the switch off gives 0");
    }

    private static void PatrolOptionSources()
    {
        string patrol = ModSource(@"People\BeatPatrol.cs");
        string presence = ModSource(@"People\PolicePresence.cs");
        string pool = ModSource(@"People\ActorPool.cs");
        string settings = ModSource(@"Core\Settings.cs");
        string mod = ModSource(@"Core\RealLifeOverhaulMod.cs");
        string list = ModSource(@"Meta\FeatureList.cs");
        string presets = ModSource(@"Meta\Presets.cs");

        Check(!patrol.Contains("Settings.People") && !patrol.Contains("OfficersOnPatrol") && !presence.Contains("Settings.People"),
            "patrol option: the foot patrol and the parked car and junction officer never ask the people option");
        Check(patrol.Contains("PatrolOptionRules.FootPatrolsWanted(Settings.Police, Settings.PatrolFrequency, Settings.PolicePresence)")
              && patrol.Contains("Random.value < PatrolOptionRules.StartChance(Settings.PatrolFrequency, Settings.PolicePresence)")
              && patrol.Contains("!PatrolOptionRules.FootPatrolStays(Settings.Police, Settings.PatrolFrequency, Settings.PolicePresence)"),
            "patrol option: a patrol starts by the rules and is sent off by them the moment the slider is set to 0");
        Check(presence.Contains("private static bool Wanted => PatrolOptionRules.StreetPoliceWanted(Settings.Police, Settings.PolicePresence) && ModState.Loaded && TrafficTools.Ready;"),
            "patrol option: the parked car and the officer at a junction are wanted by Police and Police on the streets alone");

        Check(settings.Contains("internal const string PatrolOlderSwitch = PatrolOptionRules.OlderSwitch;") && PatrolOptionRules.OlderSwitch == "patrol_officers" && !settings.Contains("\"patrol_officers\""),
            "patrol option: the older switch's id is a const of Settings, so the options are brought over from a copy's id (OptionKeys.Known walks those) with the older switch among them");
        string prewarm = MemberText(pool, "public void Prewarm()");
        string uniformed = MemberText(pool, "private bool MakeUniformed()");
        string raised = MemberText(pool, "public void StreetPoliceChanged()");
        Check(prewarm.Contains("_warmed = true;") && raised.Contains("PatrolOptionRules.OfficersDueAfterLoad(_warmed, Settings.People, Settings.Police, Settings.PolicePresence")
              && raised.Contains("_uniformsDue = true;") && MemberText(pool, "public void CapsChanged()").Contains("StreetPoliceChanged();")
              && Regex.Matches(mod, @"ActorPool\.Instance\?\.StreetPoliceChanged\(\)").Count == 2,
            "patrol option: raising Police or Police on the streets in play has the pool make the officers the load did not, unseen and a look at a time");
        Check(prewarm.Contains("PatrolOptionRules.OfficersMadeAhead(Settings.People, Settings.Police, Settings.PolicePresence)") && prewarm.Contains("PatrolOptionRules.CrowdMadeAhead(Settings.People) && i < ReadyCivilians")
              && !prewarm.Contains("if (!Settings.People)"),
            "patrol option: the pool is warmed behind the loading screen for the street police too, and makes civilians ahead only for the people option");
        Check(uniformed.Contains("PatrolOptionRules.CrowdMadeAhead(Settings.People) && _actors.Count < MaxActors && Have(ActorLook.Paramedic) < ReadyParamedics")
              && uniformed.Contains("Make(ActorLook.Officer);"),
            "patrol option: the officers are made as before, and the paramedics only with the people option on");

        Check(!settings.Contains("OfficersOnPatrol") && !mod.Contains("OfficersOnPatrol") && !list.Contains("OfficersOnPatrol") && !settings.Contains("patrol_officers"),
            "patrol option: nothing of the older switch is left in the options, the page or the feature list");
        Check(settings.Contains("PatrolFrequency = 3;") && settings.Contains("PatrolFrequency = Int(modId, PatrolFrequencyId, PatrolFrequency);")
              && mod.Contains("AddSlider(Settings.PatrolFrequencyId, \"reallife_patrol_frequency\", 0, 10,"),
            "patrol option: the slider is saved as patrol_frequency, defaults to 3 as before and is added from 0 to 10");
        int move = settings.IndexOf("MovePatrol(modId);", StringComparison.Ordinal), read = settings.IndexOf("PatrolFrequency = Int(modId", StringComparison.Ordinal);
        string movePatrol = MemberText(settings, "private static void MovePatrol(string modId)");
        Check(move > 0 && move < read && movePatrol.Contains("PatrolOptionRules.TakeOlderSwitch(store)") && movePatrol.Contains("\"PASS\" : \"FAIL\""),
            "patrol option: the older switch is taken in before the slider is read, and the first start's result is PASS or FAIL");
        Check(patrol.Contains("\"Patrol option check (the older switch taken): \" + note") && patrol.Contains("if (Meta.Dev.Verbose)"),
            "patrol option: with diagnostics on, the beat patrol's first look writes the one self-check line");
        Check(list.Contains(".Owns(Settings.PeopleId, Settings.PoliceCapsId)") && list.Contains(".StandsAside(GoingPublic.TrafficSentence, Settings.PolicePresenceId, Settings.PatrolFrequencyId)")
              && list.Contains(".Preset(Settings.PatrolFrequencyId, 2, 4, 6)"),
            "patrol option: the people page owns the people option and the caps, the patrol options stand aside for shared traffic, the presets keep their numbers (none is 0)");
        Check(presets.Contains("id == PatrolOptionRules.OlderSwitch") && presets.Contains("PatrolOptionRules.FileSwitchedOff(value)") && presets.Contains("Put(patrol, 0, reload);"),
            "patrol option: a settings file an older version wrote, with patrol_officers=0, sets the slider to 0 on import whichever line for the slider it has");
    }

    private static void PatrolOptionTree()
    {
        TreeSection police = OptionsTree.SectionOf("police_presence");
        TreeRow presence = OptionsTree.Row("police_presence");
        TreeRow slider = OptionsTree.Row(PatrolSlider);
        Check(police != null && police.Id == "police" && police.Master == "police" && OptionsTree.SectionOf(PatrolSlider) == police,
            "patrol option: Police on the streets and How often officers patrol stand in the Police section, under its main switch");
        Check(presence != null && slider != null && presence.Needs.Length == 0 && slider.Needs.Length == 0 && !presence.Free && !slider.Free,
            "patrol option: neither row needs the people option or the older switch: with People off they stay live, and only Police greys them");
        Check(OptionsTree.Row(PatrolOlder) == null, "patrol option: the older switch has no row on the page");
        TreeSection accidents = OptionsTree.SectionOf("people");
        Check(accidents != null && accidents.Id == "accidents" && police != null && police.Rows.Count <= OptionsTree.MostRows,
            "patrol option: the people option stays in the accidents section, and the Police section is no more than " + OptionsTree.MostRows + " rows");
        Check(slider != null && slider.Words != null && slider.Words.Contains("patrol") && slider.Words.Contains("none") && slider.TipKey == "reallife_opt_tip_patrol_frequency",
            "patrol option: a search for patrol, foot or none finds the slider, and it has its sentence");
        bool noRowNeedsOlder = true;
        foreach (TreeGroup group in OptionsTree.Groups)
        {
            foreach (TreeSection section in group.Sections)
            {
                foreach (TreeRow row in section.Rows)
                {
                    foreach (string need in row.Needs)
                    {
                        noRowNeedsOlder &= need != PatrolOlder;
                    }
                }
            }
        }
        Check(noRowNeedsOlder, "patrol option: no row hangs on the older switch");
    }

    // The coupling must not come back: the street police are never gated by People, in any file, and the scene files that do ask it stay named.
    // The pool alone names both: it makes the officers ahead for either option (PatrolOptionRules.OfficersMadeAhead), which is no gate on the street police.
    private static void PatrolOptionCoupling()
    {
        string scripts = CopCapScripts();
        var coupled = new List<string>();
        var naming = new List<string>();
        var streetLine = new Regex(@"Settings\.People\b");
        var policeWord = new Regex(@"PolicePresence|PatrolFrequency|StreetPoliceWanted|FootPatrolsWanted|BeatPatrol");
        foreach (string path in Directory.Exists(scripts) ? Directory.GetFiles(scripts, "*.cs", SearchOption.AllDirectories) : new string[0])
        {
            string relative = path.Substring(scripts.Length + 1).Replace('\\', '/');
            string[] lines = File.ReadAllLines(path);
            for (int i = 0; i < lines.Length; i++)
            {
                if (!relative.StartsWith("People/ActorPool", StringComparison.Ordinal) && streetLine.IsMatch(lines[i]) && policeWord.IsMatch(lines[i]) && !lines[i].TrimStart().StartsWith("//", StringComparison.Ordinal))
                {
                    coupled.Add(relative + ":" + (i + 1));
                }
            }
            if (relative.StartsWith("People/", StringComparison.Ordinal) && Regex.IsMatch(File.ReadAllText(path), @"Settings\.People\b") && !relative.Contains("Accident")
                && !relative.StartsWith("People/ActorPool", StringComparison.Ordinal) && relative != "People/RoadsideStop.cs")
            {
                naming.Add(relative);
            }
        }
        Check(coupled.Count == 0, "patrol option: no line asks the people option together with Police on the streets, the patrol slider or the patrol rules (" + string.Join(", ", coupled) + ")");
        Check(naming.Count == 0, "patrol option: in the People folder only the scene files and the pool ask the people option (" + string.Join(", ", naming) + ")");
        string tree = ModSource(@"Meta\OptionsTree.cs");
        int at = tree.IndexOf("S(\"police\")", StringComparison.Ordinal);
        string policeRows = at < 0 ? string.Empty : tree.Substring(at, tree.IndexOf("S(\"offences\")", at, StringComparison.Ordinal) - at);
        Check(policeRows.Length > 0 && !policeRows.Contains("\"people\"") && !policeRows.Contains("patrol_officers"), "patrol option: the Police section's rows in the tree name neither People nor the older switch");
    }

    private static void PatrolOptionWords()
    {
        Dictionary<string, string>[] langs = LanguageWords(out string[] codes);
        if (!LanguagesRead("patrol option", langs, codes))
        {
            return;
        }
        string left = string.Empty;
        for (int l = 0; l < langs.Length; l++)
        {
            foreach (string gone in new[] { "reallife_patrol_officers", "reallife_opt_tip_patrol_officers" })
            {
                left += langs[l].ContainsKey(gone) ? " " + gone + " (" + codes[l] + ")" : string.Empty;
            }
        }
        Check(left.Length == 0, "patrol option: the older switch's texts are gone from every language:" + left);
        string stale = string.Empty;
        for (int l = 1; l < langs.Length; l++)
        {
            // A text of the slider that still says 1 to 10 is the old one: a language not yet translated has no key and reads English.
            stale += langs[l].TryGetValue("reallife_patrol_frequency", out string older) && Regex.IsMatch(older, @"\b1\D{1,8}10\b") ? " " + codes[l] : string.Empty;
        }
        Check(stale.Length == 0, "patrol option: no language still labels the slider 1 to 10 (a language waiting for its translation has no text and reads English):" + stale);
        Check(langs[0].TryGetValue("reallife_patrol_frequency", out string label) && label.EndsWith("(0 to 10)", StringComparison.Ordinal)
              && langs[0].TryGetValue("reallife_people", out string people) && people == "People at accidents and scenes",
            "patrol option: the slider's label says 0 to 10 and the people option says accidents and scenes, not the street");
        Check(langs[0].TryGetValue("reallife_opt_tip_patrol_frequency", out string tip) && tip.StartsWith("0 is no foot patrols", StringComparison.Ordinal)
              && langs[0].TryGetValue("reallife_opt_tip_people", out string peopleTip) && peopleTip.Contains("Police on the streets do not need it."),
            "patrol option: the sentences say what 0 does and that police on the street do not need People");
        Check(langs[0].TryGetValue("reallife_guide_people", out string guide) && guide.Contains("<b>People at accidents and scenes</b>") && guide.Contains("<b>How often officers patrol (0 to 10)</b>")
              && guide.Contains("Mods tab") && !guide.Contains("Officers on foot patrol near you") && !guide.Contains("on the street</b>"),
            "patrol option: the Guide page names the two options as they are, says the street police need no People, and says where the options are");
        string docs = ModSource(@"..\..\..\..\docs\features\street-scenes.md");
        Check(docs.Contains("What the people option gates") && docs.Contains("`PatrolOptionRules`"), "patrol option: the docs page says what the people option gates");
    }
}

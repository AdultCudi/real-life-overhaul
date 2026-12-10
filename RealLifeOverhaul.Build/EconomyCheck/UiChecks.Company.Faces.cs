using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using RealLifeOverhaul.Ui;

internal static partial class Program
{
    // Two people of one name in the Company app each keep their own face: the key is the name and the person's own id, every model that draws a portrait carries it, and every draw site
    // reads it before the name. Run with --ui-only company.
    private static void CompanyFaceKeyChecks()
    {
        string a = UiFaceRules.KeyOf("Ines Duarte", "e1"), b = UiFaceRules.KeyOf("Ines Duarte", "e2");
        Check(a != b && a != "Ines Duarte" && a == UiFaceRules.KeyOf("Ines Duarte", "e1"), "company faces: two people of one name get two keys, and one person the same key every time");
        Check(UiFaceRules.KeyOf("Ines Duarte", null) == "Ines Duarte" && UiFaceRules.KeyOf("Ines Duarte", string.Empty) == "Ines Duarte" && UiFaceRules.KeyOf(null, "e1") == null
            && UiFaceRules.KeyOf(a, "e1") != UiFaceRules.KeyOf("Ines Duarte", "e11"), "company faces: a person with no id is told by the name alone, and a name never runs into an id");

        // The facts of every state, each person given a key of their own, then laid out: a portrait of a keyed person is drawn by the key, never by the bare name two people share.
        UiWords en = UiWords("en");
        UiFrame frame = UiFrame.FullMenu(16f / 9f, "Company");
        int keyed = 0, bare = 0, states = 0, tree = 0, waiting = 0, rota = 0, tax = 0, rows = 0, cards = 0;
        foreach (string state in UiSamples.CompanyStates)
        {
            CompanyFacts facts = UiSamples.CompanyFactsOf(en, state);
            var names = new HashSet<string>(StringComparer.Ordinal);
            int[] counter = { 0 };
            FaceRekey(facts, counter, names, 0);
            if (counter[0] == 0)
            {
                continue;
            }
            states++;
            var scene = new UiScene();
            CompanyFace.Lay(scene, facts, UiSamples.CompanyViewOf(state), UiSamples.CompanyWordsOf(en), new CompanyLayout(), frame, true, UiDefaultKeys.Keyboard);
            int here = 0;
            for (int i = 0; i < scene.ItemCount; i++)
            {
                if (scene.Items[i].Kind != UiKind.Portrait)
                {
                    continue;
                }
                string text = scene.Items[i].Text ?? string.Empty;
                if (text.IndexOf(UiFaceRules.KeySeparator) >= 0)
                {
                    here++;
                }
                else if (names.Contains(text))
                {
                    bare++;
                    Check(false, "company faces: " + state + ": a portrait of \"" + text + "\" is drawn by the bare name, though the person has a key");
                }
            }
            keyed += here;
            tree += state.StartsWith("managers", StringComparison.Ordinal) ? here : 0;
            waiting += state.StartsWith("overview", StringComparison.Ordinal) ? here : 0;
            rota += state.StartsWith("rota", StringComparison.Ordinal) ? here : 0;
            tax += state.StartsWith("tax", StringComparison.Ordinal) ? here : 0;
            rows += state.StartsWith("staff", StringComparison.Ordinal) ? here : 0;
            cards += state.StartsWith("question", StringComparison.Ordinal) || state.EndsWith("_question", StringComparison.Ordinal) ? here : 0;
        }
        Check(bare == 0, "company faces: no person with a key is drawn by the bare name on any page of any state (the failures are said above)");
        Check(tree > 0 && waiting > 0 && rota > 0 && tax > 0 && rows > 0 && cards > 0,
            "company faces: the managers' tree and rows, the overview, the rota, the tax page, the staff rows and the question card each draw keyed portraits (tree " + tree + ", overview " + waiting
            + ", rota " + rota + ", tax " + tax + ", staff " + rows + ", question " + cards + ")");
        Console.WriteLine("    company faces: " + keyed + " keyed portraits drawn in " + states + " states");

        // Two managers of one name in the tree: two portraits, two keys.
        CompanyFacts two = UiSamples.CompanyFactsOf(en, "managers_big");
        int people = 0;
        for (int i = 0; i < two.Managers.Tree.Length; i++)
        {
            if (two.Managers.Tree[i].Kind == UiOrgKind.Person)
            {
                two.Managers.Tree[i].Name = "Ines Duarte";
                two.Managers.Tree[i].Face = UiFaceRules.KeyOf("Ines Duarte", "id" + people++);
            }
        }
        var drawn = new UiScene();
        CompanyFace.Lay(drawn, two, UiSamples.CompanyViewOf("managers_big"), UiSamples.CompanyWordsOf(en), new CompanyLayout(), frame, true, UiDefaultKeys.Keyboard);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        bool plain = false;
        for (int i = 0; i < drawn.ItemCount; i++)
        {
            if (drawn.Items[i].Kind == UiKind.Portrait)
            {
                seen.Add(drawn.Items[i].Text);
                plain |= drawn.Items[i].Text == "Ines Duarte";
            }
        }
        Check(people >= 2 && seen.Count >= 2 && !plain, "company faces: two managers of one name in the tree draw two faces of their own (" + people + " people, " + seen.Count + " keys)");

        // The source: every person the company reads is told once under their key, and the bare-name tell is gone.
        string live = CompanySources("CompanyLive*.cs");
        Check(!Regex.IsMatch(live, @"(?<![A-Za-z.])Face\(") && live.Contains("internal static string FaceKeyed(string name, string employeeId)")
            && live.Contains("FaceSources.Key(name, e)") && live.Contains("FaceSources.Employee(name, key, e)"),
            "company faces: the Company's people are told under their own key (FaceKeyed), not by the bare name they share");
        int unkeyed = 0;
        string[] lines = live.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            if (!Regex.IsMatch(lines[i], @"\bFace = true\b|\.Face = true;"))
            {
                continue;
            }
            bool has = false;
            for (int j = Math.Max(0, i - 3); j < Math.Min(lines.Length, i + 4); j++)
            {
                has |= lines[j].Contains("FaceName") || lines[j].Contains(".Face = FaceKeyed") || lines[j].Contains("FaceName = ");
            }
            if (!has && !lines[i].Contains("UiRole") && !lines[i].Contains("FaceSources.Player"))
            {
                unkeyed++;
                Console.WriteLine("    company faces: no key near: " + lines[i].Trim());
            }
        }
        Check(unkeyed == 0, "company faces: every row, card and item of the Company that draws a person's face carries the key it is told under");
        string sources = ModSource(@"Ui\Faces\FaceSources.cs"), schedule = ModSource(@"Ui\BizMan\Ops\BizManScreen.Schedule.cs");
        string hr = ModSource(@"Ui\BizMan\Ops\BizManScreen.Managers.cs"), card = ModSource(@"Ui\Overlays\OverlayCardsLive.Person.cs");
        string board = ModSource(@"Ui\UiBoard.cs"), panel = ModSource(@"Ui\UiInfoPanel.cs");
        Check(!sources.Contains("Employee(string shown, EmployeeInstance employee)") && sources.Contains("UiFaceRules.KeyOf(name, employee.id)"),
            "company faces: nobody can file a hired person's face under the bare name any more (the two-argument tell is gone, the key is the pure rule's)");
        Check(schedule.Contains("FaceSources.Key(name, e)") && schedule.Contains("Face = face") && hr.Contains("FaceSources.Key(e.employeeName, who)")
            && card.Contains("m.Face = FaceSources.Key(name, who)") && board.Contains("l.Face ?? l.Name") && board.Contains("shift.Face ?? shift.Name") && panel.Contains("m.Face ?? m.Name"),
            "company faces: the schedule board, BizMan's staff table and the employee card on the street tell their people under their own key too (the Company no longer tells them by name)");
        string draws = CompanySources("CompanyFace*.cs");
        Check(!Regex.IsMatch(draws, @"UiDraw\.Portrait\([^;]*, (row|m|pr|f)\.Name,") && !draws.Contains(", l.Manager, l.ManagerHue") && !draws.Contains(", t.LeadAsker ?? string.Empty, t.LeadHue"),
            "company faces: no draw site of the Company draws a keyed person by their bare name");
        // A manager the game no longer holds has no key: the rows and the card whose title is not the person's name fall back to the name, never to the title's words.
        string sub = CompanySources("CompanyLive.ManagersSub.cs");
        Check(sub.Contains("string key = FaceKeyed(m.Name, m.Id) ?? m.Name;") && sub.Contains("card.FaceName = FaceKeyed(now.Name, now.Id) ?? now.Name;") && !sub.Contains("string key = FaceKeyed(m.Name, m.Id);"),
            "company faces: a dashboard's question rows and the appoint card draw a manager the game no longer holds by their name, not by the question's words or the place");
    }

    // The sources of the Company's files by pattern, as one text.
    private static string CompanySources(string pattern)
    {
        string folder = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts\Ui\Company"));
        var all = new System.Text.StringBuilder();
        foreach (string file in System.IO.Directory.GetFiles(folder, pattern))
        {
            all.Append(System.IO.File.ReadAllText(file)).Append('\n');
        }
        return all.ToString();
    }

    // Gives every person a model of the Company holds a key of their own, as the live source does by the person's id: a pair of fields (Name and Face), a row's FaceName, a licence's manager, the
    // tax lead and a question's asker and subject. The names are kept in the set; the count says how many were keyed.
    private static void FaceRekey(object o, int[] counter, HashSet<string> names, int depth)
    {
        if (o == null || depth > 12)
        {
            return;
        }
        Type t = o.GetType();
        if (o is IEnumerable list && !(o is string))
        {
            if (o is Array array)
            {
                for (int i = 0; i < array.Length; i++)
                {
                    object element = array.GetValue(i);
                    if (element != null && element.GetType().IsValueType && !element.GetType().IsPrimitive && !element.GetType().IsEnum)
                    {
                        FaceRekey(element, counter, names, depth + 1);
                        array.SetValue(element, i);   // a struct was boxed: the copy that was keyed goes back
                    }
                    else if (element != null && !(element is string) && !element.GetType().IsPrimitive)
                    {
                        FaceRekey(element, counter, names, depth + 1);
                    }
                }
            }
            return;
        }
        if (t.IsPrimitive || t.IsEnum || o is string || t.Namespace != "RealLifeOverhaul.Ui")
        {
            return;
        }
        FieldInfo name = t.GetField("Name"), face = t.GetField("Face"), faceName = t.GetField("FaceName"), title = t.GetField("Title");
        if (name != null && face != null && face.FieldType == typeof(string) && name.GetValue(o) is string n && !string.IsNullOrEmpty(n) && t.Name != "CompanyItem" && t.Name != "CompanyRow")
        {
            face.SetValue(o, UiFaceRules.KeyOf(n, "id" + counter[0]++));
            names.Add(n);
        }
        if (faceName != null && t.GetField("Face") != null && t.GetField("Face").FieldType == typeof(bool) && t.GetField("Face").GetValue(o) is bool drawn && drawn)
        {
            string who = faceName.GetValue(o) as string ?? (title != null ? title.GetValue(o) as string : null) ?? (name != null ? name.GetValue(o) as string : null);
            if (!string.IsNullOrEmpty(who))
            {
                faceName.SetValue(o, UiFaceRules.KeyOf(who, "id" + counter[0]++));
                names.Add(who);
            }
        }
        foreach (string[] pair in new[] { new[] { "Manager", "ManagerFace" }, new[] { "LeadAsker", "LeadFace" }, new[] { "Asker", "AskerFace" }, new[] { "Subject", "SubjectFace" } })
        {
            FieldInfo who = t.GetField(pair[0]), key = t.GetField(pair[1]);
            if (who != null && key != null && who.GetValue(o) is string w && !string.IsNullOrEmpty(w))
            {
                key.SetValue(o, UiFaceRules.KeyOf(w, "id" + counter[0]++));
                names.Add(w);
            }
        }
        foreach (FieldInfo f in t.GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            object v = f.GetValue(o);
            if (v == null || v is string || f.FieldType.IsPrimitive || f.FieldType.IsEnum || v is Delegate)
            {
                continue;
            }
            FaceRekey(v, counter, names, depth + 1);
            if (f.FieldType.IsValueType)
            {
                f.SetValue(o, v);
            }
        }
    }
}

using System;
using RealLifeOverhaul;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Ui;

// The Company app's Rota page while a place's week is worked out again: every change of a plan has it worked out again, and the page used to give way to the empty "working"
// state for it (the hours stepper clicked, the page gone, then back a moment later). The page built before stands, with the plan's own figures read afresh and a quiet line;
// the empty state is for a place nothing was built for. And a place with no plan of its own gets one as its plan page opens, not after the first change of a figure.
internal static partial class Program
{
    private static void RotaFixKept()
    {
        // The kept pages: a view is served by a page that has what it needs, the day and each rung of the advice by their own.
        var kept = new CompanyRotaKept();
        var week = new CompanyRotaPlace { Id = "Elm~7", Name = "Elm" };
        var day = new CompanyRotaPlace { Id = "Elm~7", Name = "Elm day" };
        kept.Keep("Elm~7", CompanyView.SubMain, 0, week);
        Check(kept.Find("Elm~7", CompanyView.SubMain, 0) == week && kept.Find("Elm~7", CompanyView.SubEdit, 0) == week && kept.Find("Elm~7", CompanyView.SubMain, 5) == week,
            "rota kept: the page of the week also stands for the plan's own page");
        Check(kept.Find("Elm~7", CompanyView.SubDay, 0) == null && kept.Find("Elm~7", CompanyView.SubAdvice, 0) == null && kept.Find("Oak~2", CompanyView.SubMain, 0) == null
              && kept.Find(null, CompanyView.SubMain, 0) == null,
            "rota kept: a view the page was not built for, and a place nothing was built for, get no page");
        kept.Keep("Elm~7", CompanyView.SubDay, 0, day);
        Check(kept.Count == 1 && kept.Find("Elm~7", CompanyView.SubDay, 0) == day && kept.Find("Elm~7", CompanyView.SubMain, 0) == null,
            "rota kept: the last page built for a place is the one kept, one a place");
        kept.Keep("Elm~7", CompanyView.SubAdvice, 2, day);
        Check(kept.Find("Elm~7", CompanyView.SubAdvice, 2) == day && kept.Find("Elm~7", CompanyView.SubAdvice, 1) == null && kept.Find("Elm~7", CompanyView.SubAdvice, 0) == null,
            "rota kept: each rung of the advice has its own page");
        kept.Keep("Elm~7", CompanyView.SubMain, 0, null);
        kept.Keep(string.Empty, CompanyView.SubMain, 0, week);
        Check(kept.Count == 1, "rota kept: no page and no place keep nothing");
        kept.Forget("Elm~7");
        kept.Forget("nowhere");
        Check(kept.Count == 0 && kept.Find("Elm~7", CompanyView.SubAdvice, 2) == null, "rota kept: a place that cannot be planned lets its page go");
        kept.Keep("Elm~7", CompanyView.SubMain, 0, week);
        kept.Keep("Oak~2", CompanyView.SubMain, 0, week);
        kept.Prune(2);
        bool stays = kept.Count == 2;
        kept.Prune(1);
        Check(stays && kept.Count == 0, "rota kept: no more pages than places are kept");
        kept.Keep("Elm~7", CompanyView.SubMain, 0, week);
        kept.Clear();
        Check(kept.Count == 0, "rota kept: a page does not outlive the app's opening");

        // The page read: with no sheet, a place being worked out again keeps its page (plan form read afresh, the fill waiting), and only the others say "working" or why not.
        string live = ModSource(@"Ui\Company\CompanyLive.Rota.cs").Replace("\r\n", "\n");
        string facts = CompanyMethod(live, "private CompanyRotaPlace RotaPlaceFacts(");
        Check(InOrder(facts, "if (sheet == null)", "bool waiting = d.RotaWaiting(at)", "_rotaKept.Find(place, sub, arg)", "KeepPage(kept, p, place, plan, set, id, day, w)",
                "r.Edit = EditCard(d, place, plan, set, kept, w)", "return kept;", "if (!waiting)", "_rotaKept.Forget(place)", "p.RefusedCard = RefusedCard(at, p.Refused, null, w)"),
            "rota kept: with no week just now the page built before stands; a place that cannot be planned forgets it and says why");
        Check(InOrder(facts, "if (at.Type == RotaType.Warehouse || sheet.Stations.Count == 0)", "_rotaKept.Forget(place)", "p.Refused = ", "_rotaKept.Keep(place, sub, arg, p)", "return p;"),
            "rota kept: a page built whole is kept for the next read, and a place with no rota forgets its old one");
        Check(InOrder(CompanyMethod(live, "private void KeepPage("), "PlanForm(place, plan, set, id, kept, w)", "NeedsFacts(kept, plan, place, w)", "kept.Ahead = PlanAhead(set, plan, day, w)",
                "kept.Working = ", "kept.Fill.Disabled = true", "kept.Rungs[i].Use.Disabled = true", "kept.Look.Use.Disabled = true"),
            "rota kept: the kept page's plan form, needs and next plan are read from the plan itself, so a changed hours figure shows at once; every fill waits");
        string director = CompanySource("CompanyDirector.Rota.cs");
        string waiting = CompanyMethod(director, "internal bool RotaWaiting(");
        waiting = waiting.Substring(0, waiting.IndexOf(';') + 1);   // an expression body: the method ends at its stop
        Check(waiting.Contains("!RotaUnread(place.Place)") && waiting.Contains("!RotaFailed(place)") && waiting.Contains("RotaWorking(place.Place)"),
            "rota kept: a page is kept only for a week being worked out, never for one the planner could not read or failed on");
        Check(InOrder(live, "_rotaKept.Clear();", "_rotaKept.Prune(places.Count);") && ModSource(@"Ui\Company\CompanyLive.cs").Contains("Instance._rotaKept.Clear()"),
            "rota kept: the kept pages go when the tab is off and when the app opens, and no more are kept than there are places");

        // What is drawn: the page kept while the week is worked out again has the band's settings, the week and the quiet line; the empty state has none of them.
        CompanyWords words = UiSamples.CompanyWordsOf(UiWords("en"));
        string english = words.T("reallife_rota_working", "Working out the week."), hours = words.T("reallife_rota_most_hours", "Most hours each");
        string weekTitle = words.T("reallife_rota_the_week", "The week");
        UiScene shown = new UiScene();
        CompanyScreen on = CompanyScreenOf("rota_working", new CompanyRecorder(), shown);
        bool fillWaits = false;
        for (int i = 0; i < on.Layout.ActCount; i++)
        {
            fillWaits |= on.Layout.Acts[i].Act.Do == CompanyDo.RotaFill && on.Layout.Acts[i].Disabled;
        }
        Check(OpsSays(shown, english) && OpsSays(shown, hours) && OpsSays(shown, weekTitle) && fillWaits && on.Facts.Rota.Place.Refused == null && on.Facts.Rota.Place.RefusedCard == null,
            "rota kept: a page kept while the week is worked out again still draws the settings, the week and a quiet line, with the fill waiting");
        UiScene whole = new UiScene();
        CompanyScreenOf("rota_big", new CompanyRecorder(), whole);
        Check(!OpsSays(whole, english) && OpsSays(whole, hours), "rota kept: the page of a week that is there carries no quiet line");

        // The plan's own page of a place with no plan: its Edit makes the plan, then opens the page.
        string form = CompanyMethod(live, "private static void PlanForm(");
        Check(InOrder(form, "plan != null ? CompanyAct.Of(CompanyDo.Go, null, CompanyView.Rota, CompanyView.SubEdit) : CompanyAct.Of(CompanyDo.PlanEdit, place)", "p.Edit = Btn("),
            "rota plan: the Edit button of a place with no plan of its own makes its standard week first");
        var rec = new CompanyRecorder();
        CompanyScreen none = CompanyScreenOf("rota_noplan", rec, new UiScene());
        int edit = -1;
        for (int i = 0; i < none.Layout.ActCount; i++)
        {
            edit = none.Layout.Acts[i].Act.Do == CompanyDo.PlanEdit ? i : edit;
        }
        bool pressed = edit >= 0 && none.Press(CompanyFace.Act, edit);
        Check(edit >= 0 && pressed && rec.Done.Count == 1 && rec.Done[0].Do == CompanyDo.PlanEdit && none.View.Tab == CompanyView.Rota && none.View.Sub[CompanyView.Rota] == CompanyView.SubEdit,
            "rota plan: pressing Edit on a place with no plan reaches the source once and opens the plan's own page");
    }
}

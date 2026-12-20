using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using RealLifeOverhaul.Sessions;

// A player could not find the owner's desk at the HQ to sign the paper in the tray: the notice said "Your desk is marked" while the game's one
// destination marker was the player's own (the HQ as a destination), so no marker stood on the desk, and the click answered at the first free desk
// by id alone. Now the notice says marked only when the marker is on the desk, and with none the click is offered at every free desk (the session is
// still held at the one fixed desk). Read here from the sources, as the game cannot be run.
internal static partial class Program
{
    private static void HqDesk()
    {
        Check(SessionRules.SpreadClick(false, 3) && !SessionRules.SpreadClick(true, 3) && !SessionRules.SpreadClick(false, 1) && !SessionRules.SpreadClick(false, 0),
            "hq desk: the click is offered at every free desk only when the marker is not on the owner's desk and there are several");
        Check(SessionRules.DueNoteKey(true) == "reallife_session_note_desk" && SessionRules.DueNoteKey(false) == "reallife_session_note_desk_any",
            "hq desk: the notice says the desk is marked only when it is");

        string director = ModSource(@"Sessions\SessionDirector.Desk.cs"), game = ModSource(@"Sessions\SessionGame.cs");
        string told = MethodText(director, "private void DeskTold()");
        Check(told.Contains("bool shown = ") && told.Contains("SessionRules.SpreadClick(shown,") && told.Contains("SessionRules.DueNoteKey(shown)")
              && ComesBefore(told, "bool shown = ", "SessionRules.DueNoteKey(shown)") && !told.Contains("\"reallife_session_note_desk\""),
            "hq desk: whether the marker could show is known before the notice is chosen, and the notice never says marked on its own");
        string release = MethodText(director, "private void DeskRelease(string why)");
        Check(release.Contains("SessionGame.Spread = false;") && MethodText(director, "private void DeskWatch()").Contains("SessionGame.Spread = false;"),
            "hq desk: the wider click is taken off on leaving the office and on every new look for the desk");
        string offered = MethodText(game, "public static bool Offered(EntityController entity)");
        Check(offered.Contains("!Spread") && offered.Contains("Frees[i]") && game.Contains("|| Offered(entityController)") && Occurs(game, "Offered(entityController)") == 2
              && game.Contains("Frees.AddRange(Found);"),
            "hq desk: both of the game's asks (show and call to action) answer for a free desk of the office while the wider click is on");
        Check(MethodText(director, "private void DeskClicked()").Contains("OpenPanel(_desk)") && MethodText(director, "private bool OpenPanel(EmployeeStationController desk)").Contains("ReferenceEquals(desk, _desk)"),
            "hq desk: whichever desk is clicked, the session is held at the one fixed desk of the rule");

        bool all = true;
        foreach (string code in new[] { "en", "pt", "zh-cn" })
        {
            string path = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Locales", code + ".json"));
            var words = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path).TrimStart('\uFEFF'));
            all &= words.TryGetValue("reallife_session_note_desk_any", out string t) && t.Contains("{session}") && t.Contains("{business}") && t.Contains("{count}") && t.Length < 240 && !t.Contains('!')
                   && !t.Contains("—") && !t.Contains(" - ");
        }
        Check(all, "hq desk: the new notice is in en, pt and zh-cn with its three words, short, no dash and no exclamation mark");
    }
}

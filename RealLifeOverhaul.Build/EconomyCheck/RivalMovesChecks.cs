using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using RealLifeOverhaul.Rivals;

// Checks for the rivals' later kinds of move (a price rise, a borrowing, a block of shares): each kind has its own name and
// description on the rivals page and its own notice texts, every kind lands through the game, a rise runs its days and is
// felt while it runs, and a player's price cut keeps its lift whatever the rivals do.
internal static partial class Program
{
    private static void RivalMoves()
    {
        int kinds = (int)RivalMoveKind.Count;
        var names = new HashSet<string>(RivalCatalogue.MoveNames);
        var about = new HashSet<string>(RivalCatalogue.MoveAbout);
        Check(RivalCatalogue.MoveNames.Length == kinds && RivalCatalogue.MoveAbout.Length == kinds && RivalCatalogue.MoveDays.Length == kinds && names.Count == kinds && about.Count == kinds,
            "rivals moves: every kind of move has its own name and its own description for the rivals page, and its days (" + RivalCatalogue.MoveNames.Length + " names, " + RivalCatalogue.MoveAbout.Length + " descriptions, "
            + RivalCatalogue.MoveDays.Length + " day counts, " + kinds + " kinds), so no kind reads another's text through the clamp");

        string root = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts"));
        string text = System.IO.File.ReadAllText(System.IO.Path.Combine(root, @"Rivals\RivalText.cs"));
        string director = System.IO.File.ReadAllText(System.IO.Path.Combine(root, @"Rivals\RivalDirector.cs"));
        var short1 = new List<string>();
        foreach (string list in new[] { "WhatKeys", "CameKeys", "PaperCameKeys" })
        {
            int at = text.IndexOf("string[] " + list + " =", StringComparison.Ordinal);
            int end = at >= 0 ? text.IndexOf("};", at, StringComparison.Ordinal) : -1;
            int found = at >= 0 && end > at ? Regex.Matches(text.Substring(at, end - at), "\"reallife_rival_[a-z_]+\"").Count : -1;
            if (found != kinds)
            {
                short1.Add(list + " " + found);
            }
        }
        Check(short1.Count == 0, "rivals moves: the short phrase and both notices of a move have one text for each kind" + (short1.Count > 0 ? " (" + string.Join(", ", short1) + " of " + kinds + ")" : string.Empty));

        // Every kind comes through the game: a case of its own in Land, never the default that answers 'came to nothing'.
        int land = director.IndexOf("private bool Land(", StringComparison.Ordinal);
        int landEnd = director.IndexOf("private void Rents(", land + 1, StringComparison.Ordinal);
        string body = land >= 0 && landEnd > land ? director.Substring(land, landEnd - land) : string.Empty;
        var bare = new List<string>();
        for (int k = 0; k < kinds; k++)
        {
            string kind = ((RivalMoveKind)k).ToString();
            if (!body.Contains("case RivalMoveKind." + kind + ":"))
            {
                bare.Add(kind);
            }
        }
        Check(body.Length > 0 && bare.Count == 0, "rivals moves: every kind of move has its own case where it comes (" + (bare.Count > 0 ? "none for " + string.Join(", ", bare) : "all " + kinds) + "), so none is always reported as nothing of the player's");
        int settle = director.IndexOf("private void Settle(", StringComparison.Ordinal);
        int settleEnd = director.IndexOf("private bool Land(", settle + 1, StringComparison.Ordinal);
        string round = settle >= 0 && settleEnd > settle ? director.Substring(settle, settleEnd - settle) : string.Empty;
        Check(Regex.Matches(round, @"RivalMoveKind\.PriceRise[^{]*\{\s*WriteFootfall\(null\);").Count == 2,
            "rivals moves: a price rise's dip is written to every business of the player's when it comes and again when it has run its days");

        // A rise runs its days and is felt only while it runs; a borrowing and a block of shares are done the day they come.
        var f = new RivalFile();
        f.Moves.Add(new RivalMove { Id = 1, Kind = RivalMoveKind.PriceRise, State = RivalMoveState.Announced, Land = 10, Amount = RivalCatalogue.PriceRiseCustomers });
        f.Moves.Add(new RivalMove { Id = 2, Kind = RivalMoveKind.Borrowed, State = RivalMoveState.Announced, Land = 10, Amount = 100000 });
        f.Moves.Add(new RivalMove { Id = 3, Kind = RivalMoveKind.Shares, State = RivalMoveState.Announced, Land = 10, Amount = 100000 });
        int before = RivalRules.PriceWar(f);
        foreach (RivalMove m in f.Moves)
        {
            RivalRules.Landed(f, m, 10, true);
        }
        int running = RivalRules.PriceWar(f);
        RivalMove rise = f.Move(1);
        Check(before == 0 && running == -RivalCatalogue.PriceRiseCustomers && rise.State == RivalMoveState.Running && rise.End == 10 + RivalCatalogue.MoveDays[(int)RivalMoveKind.PriceRise]
              && f.Move(2).State == RivalMoveState.Over && f.Move(3).State == RivalMoveState.Over,
            "rivals moves: a price rise that comes runs its " + RivalCatalogue.MoveDays[(int)RivalMoveKind.PriceRise] + " days and costs the player " + RivalCatalogue.PriceRiseCustomers + " per cent of customers while it runs ("
            + running + "); a borrowing and a block of shares are over the day they come");
        for (int i = 4; i < 8; i++)
        {
            f.Moves.Add(new RivalMove { Id = i, Kind = RivalMoveKind.PriceRise, State = RivalMoveState.Running, Amount = RivalCatalogue.PriceRiseCustomers });
        }
        int capped = RivalRules.PriceWar(f);
        RivalRules.Ended(rise);
        foreach (RivalMove m in f.Moves)
        {
            RivalRules.Ended(m);
        }
        Check(capped == -RivalCatalogue.PriceWarMost && RivalRules.PriceWar(f) == 0 && RivalRules.PriceWar(null) == 0, "rivals moves: rises together never cost more than the most, and nothing is felt once they have run their days");
        var failed = new RivalMove { Id = 9, Kind = RivalMoveKind.PriceRise, State = RivalMoveState.Announced, Land = 10, Amount = RivalCatalogue.PriceRiseCustomers };
        f.Moves.Add(failed);
        RivalRules.Landed(f, failed, 10, false);
        Check(failed.State == RivalMoveState.Failed && RivalRules.PriceWar(f) == 0, "rivals moves: a rise that came to nothing is felt by nobody");

        // The player's own price cut keeps its lift whatever the rivals do: it is read before the rivals' state is looked at.
        int foot = director.IndexOf("public static int FootfallOf(", StringComparison.Ordinal);
        int footEnd = foot >= 0 ? director.IndexOf("public static int PremiumOf(", foot, StringComparison.Ordinal) : -1;
        string ask = foot >= 0 && footEnd > foot ? director.Substring(foot, footEnd - foot) : string.Empty;
        int cut = ask.IndexOf("DaySeriesRules.CutFootfall(", StringComparison.Ordinal), gate = ask.IndexOf("if (district == null)", StringComparison.Ordinal);
        Check(cut > 0 && gate > cut && ask.Contains("return cut;") && !ask.Contains("return 0;"),
            "rivals moves: a price cut's lift is read before the way out for no rivals or no district, so it holds with the rivals off, at rest, or a business with no district");
    }
}

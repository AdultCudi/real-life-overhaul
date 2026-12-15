using RealLifeOverhaul;
using RealLifeOverhaul.Tech;

// The Open Roles badge counts staff waiting for the player's answer (a rise asked for, a rival's offer, an open promotion) in every business.
// A promotion used to stay open for ever, so a player who would not promote anyone could never clear the number. Now an open promotion has a
// window, lapses once with a reason until the next review, and a request for a rise from a save with no end day gets one.
internal static partial class Program
{
    private static void RolesBadge48()
    {
        const int year = 365, main = 40, start = 400;
        Profile Ready() => new Profile { Id = "pro:1", Role = TalentCatalogue.ItSupport, Level = 0, LevelDay = 0, Rating = TalentCatalogue.PromoteRating, ReviewDay = 9999 };
        Profile p = Ready();
        Check(TalentRules.CanPromote(p, start, year, main) && TalentRules.Waits(p, start, year, main), "roles badge: an open promotion waits for an answer");
        Check(!TalentRules.Waits(new Profile { Id = "pro:2", Role = TalentCatalogue.ItSupport, Rating = 3 }, start, year, main), "roles badge: nobody waiting counts nothing");
        Check(TalentRules.Waits(new Profile { Id = "pro:3", RaiseAsk = 300, AskEnd = start + 3 }, start, year, main)
              && TalentRules.Waits(new Profile { Id = "pro:4", PoachBp = 500, PoachDay = start + 2 }, start, year, main), "roles badge: a rise asked and a rival's offer wait");
        Check(!TalentRules.Waits(new Profile { Id = "pro:5", PoachBp = 500, PoachDay = start - 1 }, start, year, main), "roles badge: a rival's offer past its day waits no more");
        // the window: starts the first day it is seen open, stands the whole window, lapses once
        bool early = TalentRules.Clock(p, start, year, main);
        Check(!early && p.PromoteEnd == start + TalentCatalogue.PromoteOpenDays && TalentRules.CanPromote(p, start + 5, year, main),
            "roles badge: the window starts when the promotion is first seen open");
        Check(!TalentRules.Clock(p, start + TalentCatalogue.PromoteOpenDays - 1, year, main) && TalentRules.Waits(p, start + 29, year, main), "roles badge: it waits through its window");
        Check(TalentRules.Clock(p, start + TalentCatalogue.PromoteOpenDays, year, main) && p.PromoteEnd == -1, "roles badge: it lapses on the last day, said once");
        Check(!TalentRules.Waits(p, start + 31, year, main) && !TalentRules.Clock(p, start + 31, year, main) && !TalentRules.CanPromote(p, start + 31, year, main) && p.PromoteEnd == -1,
            "roles badge: a lapsed promotion no longer counts, and is not said again");
        Check(TalentCatalogue.PromoteOpenDays > WageRules.PeriodDays, "roles badge: the window is longer than the rest after a rise, so it can always be taken up");
        // the next review that still earns it opens a new window
        TalentRules.Review(p, 7, start + 40, year, main);
        p.Rating = TalentCatalogue.PromoteRating;
        Check(p.PromoteEnd == 0 && TalentRules.CanPromote(p, start + 40, year, main), "roles badge: the next review opens the promotion again");
        // promoting, or a promotion that closes by itself, leaves no window behind
        Profile q = Ready();
        TalentRules.Clock(q, start, year, main);
        TalentRules.Promote(q, start + 1);
        Check(q.PromoteEnd == 0, "roles badge: a promotion given clears the window");
        Profile r = Ready();
        TalentRules.Clock(r, start, year, main);
        Check(!TalentRules.Clock(r, start + 1, year, 5) && r.PromoteEnd == 0, "roles badge: a promotion that closes by itself (the skill fell) is forgotten, not lapsed");
        // an old save has no end days
        Profile s = Ready();
        s.RaiseAsk = 300;
        s.AskEnd = 0;
        TalentRules.Clock(s, start, year, main);
        Check(s.AskEnd == start + TalentCatalogue.AskDays, "roles badge: a request from a save with no end day gets one, so it ends");
        TalentFile f = new TalentFile();
        f.People.Add(new Profile { Id = "pro:9", Role = TalentCatalogue.ItSupport, PromoteEnd = -1 });
        f.People.Add(new Profile { Id = "pro:8", Role = TalentCatalogue.ItSupport, PromoteEnd = 431 });
        TalentFile back = TalentStore.Read(TalentStore.Write(f), out _);
        Check(back.People.Count == 2 && back.People[0].PromoteEnd == -1 && back.People[1].PromoteEnd == 431, "roles badge: the window survives a save");
        string old = TalentStore.Write(f);
        Check(TalentStore.Read(old, out _).People.Count == 2, "roles badge: the file reads back");
    }
}

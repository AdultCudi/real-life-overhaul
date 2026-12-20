using System;
using System.Collections.Generic;
using RealLifeOverhaul.Markets;
using RealLifeOverhaul.Tech;

// Tech faults of the 29 Nov 2026 sweep. (1) A tech firm that listed on the stock market and was moved to another building by the moving company went off the market, kept the money its
// offer raised and lost the days of its lock-up: everything of the firm kept under its building's place (its way to the market, the record of its stock, the stock itself, its tax basis,
// competition, founding, studio, markets, manager and campaigns) did not follow the move. (2) Designers needed 2,000 for nine tenths of the appeal they can give. (3) A firm's manager with
// every duty on matched no rival's offer, never advertised again for a place its ad did not fill, and said nothing of why people left. Contracts: the points do reach them each day.
internal static partial class Program
{
    private const string T36From = "Harbour%20Road~12", T36To = "Lantern%20Street~40", T36Other = "Mill%20Lane~7";

    private static void Tech36()
    {
        Tech36Moves();
        Tech36Market();
        Tech36Restore();
        Tech36Terms();
        Tech36Designers();
        Tech36Manager();
        Tech36Contracts();
        Tech36Sources();
        Tech36Business();
    }

    // The files of a firm that listed, at the old building, all of them.
    private static MoveExtras T36Extras(out TalentFile talent, out HiringFile hiring)
    {
        var x = new MoveExtras
        {
            Exits = new ExitFile { Seed = 3 }, Stock = new StockFile(), Gains = new GainFile(), Rivalry = new RivalryFile(), Founded = new FoundedFile(), Studio = new StudioFile(), Sector = new SectorFile(),
            Partners = new PartnerFile()
        };
        FirmExit e = x.Exits.Exit(T36From, true);
        e.Stage = ListStage.Listed;
        e.ListDay = 100;
        e.LockTo = 280;
        x.Exits.Exit(T36Other, true).Stage = ListStage.Listed;
        x.Stock.Make(T36From).OpenDay = 101;
        x.Stock.Make(T36From).OpenDay = 150;
        x.Stock.Make(T36Other).OpenDay = 90;
        x.Gains.BasisOf(T36From, true).Used = 70;
        x.Rivalry.Recs.Add(new RivalryRec { Id = 1, CopyPlace = T36From });
        x.Rivalry.Seen.Add(new RivalrySeen { Place = T36From, Invested = 5 });
        x.Rivalry.Log.Add(new RivalryReaction { Place = T36From });
        var bake = new BakeOff { Id = 1, Place = T36From };
        bake.Entries.Add(new BakeEntry { Place = T36From });
        x.Rivalry.Bakes.Add(bake);
        x.Founded.Items.Add(new FoundedFirm { Place = T36From, Day = 40 });
        x.Studio.Games.Add(new GameDev { Id = 1, Place = T36From });
        x.Studio.Games.Add(new GameDev { Id = 2, Place = T36Other });
        x.Studio.Drafts.Add(new GameDraft { Place = T36From });
        x.Studio.Engines.Add(new StudioEngine { Place = T36From, Done = 9 });
        x.Studio.SnubUntil[T36From] = 300;
        x.Sector.Firms.Add(new SectorFirm { Place = T36From, LastOutage = 120 });
        x.Partners.Deals.Add(new Partnership { Id = 1, Place = T36From, ProductId = 1 });
        x.Partners.Deals.Add(new Partnership { Id = 2, Place = T36Other, ProductId = 2 });
        x.Partners.Approaches.Add(new PartnerApproach { Place = T36From, ProductId = 1 });
        x.Partners.Refusals.Add(new PartnerRefusal { Place = T36From, ProductId = 1, Until = 200 });
        x.Partners.Log.Add(new PartnerEnded { Place = T36From, Day = 90 });
        talent = new TalentFile { Seed = 3 };
        talent.Managers.Add(new ManagerPost { Place = T36From, Id = "pro:1" });
        talent.People.Add(new Profile { Id = "pro:1", Place = T36From });
        hiring = new HiringFile { Seed = 4 };
        hiring.Campaigns.Add(new OfficeCampaign { Key = "k", Place = T36From });
        return x;
    }

    private static void Tech36Moves()
    {
        MoveExtras x = T36Extras(out TalentFile t, out HiringFile h);
        MoveCount n = MoveRules.Follow(T36From, T36To, null, t, h, null, 120, x);
        Check(x.Exits.Exit(T36To, false) != null && x.Exits.Exit(T36To, false).Stage == ListStage.Listed && x.Exits.Exit(T36To, false).ListDay == 100 && x.Exits.Exit(T36To, false).LockTo == 280
              && x.Exits.Exit(T36From, false) == null && x.Exits.Exit(T36Other, false) != null,
            "tech36 moves: a firm that listed keeps its way to the market, its listing day and its lock-up at the new building, and nobody else's");
        Check(CountAt(x.Stock.Firms, s => s.Place, T36To) == 2 && CountAt(x.Stock.Firms, s => s.Place, T36From) == 0 && CountAt(x.Stock.Firms, s => s.Place, T36Other) == 1,
            "tech36 moves: every record of the firm's stock follows it, the older ones too");
        Check(x.Gains.BasisOf(T36To, false) != null && x.Gains.BasisOf(T36To, false).Used == 70 && x.Gains.BasisOf(T36From, false) == null, "tech36 moves: its tax basis follows");
        Check(x.Rivalry.Recs[0].CopyPlace == T36To && x.Rivalry.Seen[0].Place == T36To && x.Rivalry.Log[0].Place == T36To && x.Rivalry.Bakes[0].Place == T36To && x.Rivalry.Bakes[0].Entries[0].Place == T36To,
            "tech36 moves: what competition kept of it follows: the copying, what it was last seen as, the log and the bake off it won and entered");
        Check(x.Founded.Of(T36To) != null && x.Founded.Of(T36To).Day == 40 && x.Founded.Of(T36From) == null, "tech36 moves: the startup it was founded as follows");
        Check(x.Studio.Games[0].Place == T36To && x.Studio.Games[1].Place == T36Other && x.Studio.DraftAt(T36To) != null && x.Studio.EngineAt(T36To) != null && x.Studio.EngineAt(T36To).Done == 9
              && x.Studio.SnubUntil.ContainsKey(T36To) && !x.Studio.SnubUntil.ContainsKey(T36From),
            "tech36 moves: a studio's games, its draft, its engine and its standing with the rivals follow, and another studio's game stays");
        Check(x.Sector.FirmAt(T36To) != null && x.Sector.FirmAt(T36To).LastOutage == 120 && x.Sector.FirmAt(T36From) == null, "tech36 moves: what the markets keep of it follows");
        Check(x.Partners.Deals[0].Place == T36To && x.Partners.Deals[1].Place == T36Other && x.Partners.ApproachOf(T36To) != null && x.Partners.ApproachOf(T36From) == null
              && x.Partners.Refusals[0].Place == T36To && x.Partners.Log[0].Place == T36To && n.Partners == 4 && !x.Partners.HoldsPlace(T36From) && x.Partners.HoldsPlace(T36Other),
            "tech36 moves: a firm's partnerships follow it, its deals, the partner waiting at its desk, the refusals and the log, and another firm's deal stays (" + n.Partners + " records)");
        Check(t.ManagerAt(T36To) != null && t.ManagerAt(T36From) == null && h.Campaigns[0].Place == T36To && n.Managers == 1 && n.Campaigns == 1 && n.Exits == 1 && n.Stocks == 2 && n.Studios == 3,
            "tech36 moves: its named manager and the recruitment office's campaigns follow, and the counts say what went (" + n.Exits + " exit, " + n.Stocks + " stock records, " + n.Studios + " studio records)");

        // over another firm of the player's: the building's own records were the replaced firm's and go
        x = T36Extras(out t, out h);
        x.Exits.Exit(T36To, true).Stage = ListStage.Bankers;
        x.Stock.Make(T36To).OpenDay = 5;
        x.Founded.Items.Add(new FoundedFirm { Place = T36To, Day = 7 });
        x.Partners.Approaches.Add(new PartnerApproach { Place = T36To, ProductId = 9 });
        x.Partners.Deals.Add(new Partnership { Id = 3, Place = T36To, ProductId = 9 });
        n = new MoveCount();
        MoveRules.More(x, T36From, T36To, true, true, ref n);
        Check(x.Partners.ApproachOf(T36To) != null && x.Partners.ApproachOf(T36To).ProductId == 1 && x.Partners.Approaches.Count == 1 && x.Partners.DealFor(9) != null && x.Partners.DealFor(9).Place == T36To
              && x.Partners.DealFor(1).Place == T36To,
            "tech36 moves: moved over another firm, the replaced firm's waiting partner goes and the moved firm's takes its place, while the replaced firm's deal stays to end with its product");
        Check(x.Exits.Exit(T36To, false).Stage == ListStage.Listed && x.Stock.Firms.FindAll(s => s.OpenDay == 5).Count == 0 && x.Founded.Of(T36To).Day == 40 && n.Dropped >= 3,
            "tech36 moves: moved over another firm, the replaced firm's records at the building go and the moved firm's take their place");
        // a firm's record that did not go whole: what stands at the new building is kept
        x = T36Extras(out t, out h);
        x.Exits.Exit(T36To, true).Stage = ListStage.Bankers;
        n = new MoveCount();
        MoveRules.More(x, T36From, T36To, false, false, ref n);
        Check(x.Exits.Exit(T36To, false).Stage == ListStage.Bankers && x.Exits.Exit(T36From, false) != null, "tech36 moves: a record already at the new building of a firm that did not move whole is kept, the old one left as it was");
        // nothing off: a null part is not touched
        n = new MoveCount();
        MoveRules.More(new MoveExtras(), T36From, T36To, true, false, ref n);
        MoveRules.Follow(T36From, T36To, null, new TalentFile(), null, null, 1, null);
        Check(n.Total == 0, "tech36 moves: with the parts off, nothing is touched");
    }

    // The market's stock follows the move; one the sweep took after a move of an older version is listed again as it stood.
    private static void Tech36Market()
    {
        SxFirm f = SxMake(36001);
        Stock s = f.Stock;
        long shares = s.Shares, founder = s.Own.Founder, lockDay = s.Own.LockDay;
        int bars = s.Daily.Count;
        FirmMove first = f.Engine.MoveFirm(SxPlace, "Elm~4", f.Day);
        Check(first == FirmMove.Renamed && s.Own.Place == MarketStore.Clean("Elm~4") && s.Listed && f.Engine.FirmByPlace("Elm~4") == s && f.Engine.FirmByPlace(SxPlace) == null,
            "tech36 market: a listed stock names the firm's new place from the move on (" + first + ", " + s.Own.Place + ")");
        Check(s.Shares == shares && s.Own.Founder == founder && s.Own.LockDay == lockDay && s.Daily.Count == bars && f.Engine.SweepFirms(new[] { "Elm~4" }) == 0 && s.Listed,
            "tech36 market: it keeps its shares, the founder's, the lock-up and its price history, and the sweep of the tech sector's listed firms leaves it");
        Check(f.Engine.MoveFirm(SxPlace, "Elm~4", f.Day) == FirmMove.None && f.Engine.MoveFirm("Elm~4", "Elm~4", f.Day) == FirmMove.None, "tech36 market: asked again, or to move to where it is, it does nothing");

        // the report: moved, the sweep took the stock off the market, nothing paid
        SxFirm g = SxMake(36002);
        Stock gone = g.Stock;
        long lastPrice = gone.Last, goneFounder = gone.Own.Founder;
        SxRun(g, 3);
        int day = g.Engine.State.Day;
        Check(g.Engine.SweepFirms(new[] { "Elm~4" }) == 1 && !gone.Listed && gone.GoneCents == 0, "tech36 market: before the fix, the sweep after the move took the stock off the market, paying nothing (the report reproduced)");
        Check(g.Engine.MoveFirm(SxPlace, "Elm~4", day - 5) == FirmMove.Revived && gone.Listed && gone.Own.Place == MarketStore.Clean("Elm~4") && gone.Own.Founder == goneFounder && gone.Own.LockDay == g.Listing.LockDay
              && gone.Reason == GoneReason.None && gone.GoneDay == 0 && gone.Last > 0 && g.Engine.FirmByPlace("Elm~4") == gone && g.Engine.SweepFirms(new[] { "Elm~4" }) == 0 && gone.Listed,
            "tech36 market: that stock is listed again as it stood, on its old lock-up and shares, and the sweep leaves it (price " + lastPrice + " then " + gone.Last + ")");
        Check(g.Engine.MoveFirm(SxPlace, "Elm~4", day - 5) == FirmMove.None, "tech36 market: and is listed once");
        // a stock the sweep took for another reason, or before the move, is not given back
        SxFirm h = SxMake(36003);
        Stock early = h.Stock;
        SxRun(h, 3);
        h.Engine.SweepFirms(new string[0]);
        Check(h.Engine.MoveFirm(SxPlace, "Elm~4", h.Engine.State.Day + 1) == FirmMove.None && !early.Listed, "tech36 market: a stock that left before the move is not the move's: it stays off the market");
        SxFirm k = SxMake(36004);
        k.Engine.EndFirm(k.Stock.Id, GoneReason.Delisted, 700);
        Check(k.Engine.MoveFirm(SxPlace, "Elm~4", 0) == FirmMove.None && !k.Stock.Listed, "tech36 market: a stock paid out when it was wound down or sold is not listed again by a move");
        // a firm of another player, and a market followed from a host, are never touched
        SxFirm guest = SxMake(36005);
        guest.State.Following = true;
        Check(guest.Engine.MoveFirm(SxPlace, "Elm~4", 0) == FirmMove.None && guest.Stock.Own.Place == MarketStore.Clean(SxPlace), "tech36 market: a market followed from a host's is never changed by a move of this machine's");
    }

    // The tech sector's day: a firm whose business moved keeps its listing whole, and a save the sweep already hit gets its stock back.
    private static void Tech36Restore()
    {
        // the order of a day: the move followed first, then the stock follows the cap table, then the sweep of the places still listed
        SxFirm f = SxMake(36010);
        MoveExtras x = new MoveExtras { Exits = new ExitFile { Seed = 1 }, Stock = new StockFile() };
        x.Exits.Firms.Add(f.Exit);
        x.Stock.Make(SxPlace).OpenDay = f.Day;
        f.Exit.Place = SxPlace;
        var t = new TalentFile();
        var n = new MoveCount();
        int lockTo = f.Exit.LockTo;
        MoveRules.Follow(SxPlace, "Elm~4", null, t, null, null, f.Day + 2, x);
        MoveRules.Record(t, SxPlace, "Elm~4", f.Day + 2, 14, MoveRules.PartsAll, false, false);
        f.Engine.MoveFirm(SxPlace, "Elm~4", f.Day + 2);
        Check(f.Exit.Place == "Elm~4" && f.Exit.Listed && f.Exit.LockTo == lockTo && x.Stock.Of("Elm~4") != null && f.Stock.Own.Place == MarketStore.Clean("Elm~4") && f.Engine.SweepFirms(new[] { "Elm~4" }) == 0 && f.Stock.Listed,
            "tech36 restore: a listed firm that moved is still listed after the day's sweep, and its stock record and exit are the new building's");

        // a save already hit: the record of the move is there (parts 15, as an older version wrote it), the exit and the stock record stay at the old building, the market holds a stock gone for it
        SxFirm g = SxMake(36011);
        var ex = new MoveExtras { Exits = new ExitFile { Seed = 1 }, Stock = new StockFile(), Gains = new GainFile(), Rivalry = new RivalryFile(), Founded = new FoundedFile() };
        ex.Exits.Firms.Add(g.Exit);
        ex.Stock.Make(SxPlace).OpenDay = g.Day;
        var tal = new TalentFile();
        MoveRules.Record(tal, SxPlace, "Elm~4", g.Day, 14, MoveRules.PartsMain, true, false);   // the move, and the sweep of the same day that took the stock for a firm not listed
        g.Engine.SweepFirms(new[] { "Elm~4" });
        Check(!g.Stock.Listed, "tech36 restore: the save the sweep hit has its stock off the market, its exit and its stock record at the old building");
        var now = new List<BusinessNow> { new BusinessNow { Place = "Elm~4", Kind = 0, Name = "Nimbleloop" } };
        var c = new MoveCount();
        int followed = MoveRules.CatchUpMore(tal, MoveRules.PartExits, null, ex, now, ref c);
        Check(followed == 1 && g.Exit.Place == "Elm~4" && g.Exit.Listed && ex.Stock.Of("Elm~4") != null && (tal.Moves[0].Parts & MoveRules.PartExits) != 0,
            "tech36 restore: at load the move the exits missed is followed: the exit with its lock-up and the stock record go to the new building");
        Check(g.Engine.MoveFirm(SxPlace, "Elm~4", tal.Moves[0].Day) == FirmMove.Revived && g.Stock.Listed && g.Stock.Own.LockDay == g.Exit.LockTo,
            "tech36 restore: and the market lists the stock again on that lock-up (" + (g.Stock.Own.LockDay - g.Day) + " days from the listing, as the exit says)");
        c = new MoveCount();
        Check(MoveRules.CatchUpMore(tal, MoveRules.PartExits, null, ex, now, ref c) == 0 && c.Total == 0, "tech36 restore: and once");

        // guards: data is never taken from a business that stands at the old building, nor given to a building with no business
        var t2 = new TalentFile();
        MoveRules.Record(t2, T36From, T36To, 20, 13, MoveRules.PartsMain, true, false);
        MoveExtras guard = T36Extras(out _, out _);
        var standing = new List<BusinessNow> { new BusinessNow { Place = T36To, Kind = 0, Name = "N" }, new BusinessNow { Place = T36From, Kind = -1, Name = "Cafe" } };
        c = new MoveCount();
        Check(MoveRules.CatchUpMore(t2, MoveRules.PartExits, null, guard, standing, ref c) == 0 && guard.Exits.Exit(T36From, false) != null && (t2.Moves[0].Parts & MoveRules.PartExits) != 0,
            "tech36 restore: a business standing at the old building again keeps its records: nothing is taken from it");
        var t3 = new TalentFile();
        MoveRules.Record(t3, T36From, T36To, 20, 13, MoveRules.PartsMain, true, false);
        guard = T36Extras(out _, out _);
        c = new MoveCount();
        Check(MoveRules.CatchUpMore(t3, MoveRules.PartExits, null, guard, new List<BusinessNow>(), ref c) == 0 && guard.Exits.Exit(T36From, false) != null,
            "tech36 restore: nothing is given to a building with no business of the player's");
        // moved twice: through the middle building to where it stands
        var t4 = new TalentFile();
        MoveRules.Record(t4, T36From, T36To, 20, 13, MoveRules.PartsMain, true, false);
        MoveRules.Record(t4, T36To, T36Other, 30, 9, MoveRules.PartsMain, true, false);
        guard = T36Extras(out _, out _);
        c = new MoveCount();
        MoveRules.CatchUpMore(t4, MoveRules.PartExits, null, guard, new List<BusinessNow> { new BusinessNow { Place = T36Other, Kind = 0, Name = "N" } }, ref c);
        Check(guard.Exits.Exit(T36Other, false) != null && guard.Exits.Exit(T36From, false) == null && guard.Exits.Exit(T36To, false) == null && guard.Gains.BasisOf(T36Other, false) != null,
            "tech36 restore: a firm moved twice has its records followed through both moves");
        // the old four parts' bits are as before, and a record kept by an older version has none of the new ones
        var old = new TalentFile();
        MoveRules.Record(old, "a~1", "b~1", 5, 5, MoveRules.PartsMain, false, false);
        TalentFile back = TalentStore.Read(TalentStore.Write(old), out _);
        Check(MoveRules.PartsAll == 16383 && MoveRules.PartTerms == 8192 && (MoveRules.PartsAll & MoveRules.PartResearch) == MoveRules.PartResearch && (MoveRules.PartsAll & MoveRules.PartPartners) == MoveRules.PartPartners
              && (MoveRules.PartsAll & MoveRules.PartSupport) == MoveRules.PartSupport && MoveRules.PartSupport == 4096 && (back.Moves[0].Parts & MoveRules.PartPartners) == 0 && back.Moves.Count == 1
              && back.Moves[0].Parts == MoveRules.PartsMain
              && (back.Moves[0].Parts & (MoveRules.PartExits | MoveRules.PartStudio | MoveRules.PartSector | MoveRules.PartManagers | MoveRules.PartDeploy | MoveRules.PartResearch | MoveRules.PartSupport | MoveRules.PartTerms)) == 0,
            "tech36 restore: a move an older version followed carries the four parts' bits only, so each new part follows it once when it starts");
    }

    // A firm sold with the player staying as the boss is its buyer's and is found by its building. Moved, the contract lost it: after the next pay day it ended as gone and the firm was the player's
    // again, to be sold once more. The contract follows the firm now, a save of an older version the once, and with the startups off the firm is held where it went.
    private static void Tech36Terms()
    {
        var f = new TermFile { Seed = 7 };
        TermDeal old = HeldBoss(f), boss = HeldBoss(f), other = HeldBoss(f), slice = TermBegin(f, TermPlanOf(TermKind.Slice, 1), TermKind.Slice, 1);
        old.Place = boss.Place = slice.Place = T36From;
        other.Place = T36Other;
        old.State = TermState.Done;
        old.Handed = true;   // an earlier firm of that building, handed to its buyer long ago
        MoveCount n = MoveRules.Follow(T36From, T36To, null, new TalentFile(), null, null, 120, new MoveExtras { Terms = f });
        Check(f.BossOf(T36To) == boss && f.BossOf(T36From) == null && f.BossOf(T36Other) == other && n.Terms == 1 && n.Total == 1,
            "tech36 terms: a firm sold with the player staying as its boss is held by its contract at the new building, and nothing is held at the old one");
        Check(old.Place == T36From && slice.Place == T36From, "tech36 terms: a deal whose firm went to its buyer long ago stays as it was written");
        // over a firm that is on a contract too
        f = new TermFile { Seed = 7 };
        boss = HeldBoss(f);
        other = HeldBoss(f);
        boss.Place = T36From;
        other.Place = T36To;
        n = new MoveCount();
        MoveRules.More(new MoveExtras { Terms = f }, T36From, T36To, true, true, ref n);
        Check(f.BossOf(T36To) == boss && other.Place.Length == 0 && f.BossOf(string.Empty) == null && f.BossOf(null) == null && n.Terms == 1 && n.Dropped == 1,
            "tech36 terms: moved over another firm on a contract, the building is held by the moved firm's contract alone");
        var ev = new List<TermEvent>();
        SaleTermRules.Day(f, other, other.Day + 40, default(TermWorld), ev);
        Check(other.State == TermState.Gone && !other.Live && ev.Exists(e => e.Kind == TermEventKind.Gone) && SaleTermStore.Read(SaleTermStore.Write(f), out _).BossOf(T36To).Id == boss.Id,
            "tech36 terms: the contract of the firm it replaced ends as gone, as a closed firm's does, also after a save");
        // what stands at the new building and did not go is kept
        f = new TermFile { Seed = 7 };
        boss = HeldBoss(f);
        other = HeldBoss(f);
        boss.Place = T36From;
        other.Place = T36To;
        n = new MoveCount();
        MoveRules.More(new MoveExtras { Terms = f }, T36From, T36To, false, false, ref n);
        Check(f.BossOf(T36To) == other && f.BossOf(T36From) == boss && n.Total == 0, "tech36 terms: where the firm did not move whole, each contract stays with its building");
        // a save of the version before: the move is marked as followed by every part it knew, and the contract still names the old building
        var t = new TalentFile();
        MoveRules.Record(t, T36From, T36To, 110, 9, 8191, true, false);
        TalentFile back = TalentStore.Read(TalentStore.Write(t), out _);
        f = new TermFile { Seed = 7 };
        boss = HeldBoss(f);
        boss.Place = T36From;
        var now = new List<BusinessNow> { new BusinessNow { Place = T36To, Kind = 0, Name = "N" } };
        n = new MoveCount();
        Check(MoveRules.CatchUpMore(back, MoveRules.PartTerms, null, new MoveExtras { Terms = f }, now, ref n) == 1 && f.BossOf(T36To) == boss && (back.Moves[0].Parts & MoveRules.PartTerms) != 0,
            "tech36 terms: a contract an older version left at the old building is taken along at the next load");
        boss.Place = T36From;
        Check(MoveRules.CatchUpMore(back, MoveRules.PartTerms, null, new MoveExtras { Terms = f }, now, ref n) == 0 && boss.Place == T36From, "tech36 terms: and once");
        // the startups off: the contract is read from the save under the building it was written at
        t = new TalentFile();
        MoveRules.Record(t, T36From, T36To, 110, 9, MoveRules.PartsAll & ~MoveRules.PartTerms, true, false);
        MoveRules.Record(t, T36To, T36Other, 112, 9, MoveRules.PartsAll & ~MoveRules.PartTerms, true, false);
        Check(MoveRules.KeptAt(t, T36Other, MoveRules.PartTerms) == T36From && MoveRules.KeptAt(t, T36To, MoveRules.PartTerms) == null && MoveRules.KeptAt(t, T36From, MoveRules.PartTerms) == null
              && MoveRules.KeptAt(t, "Elm~1", MoveRules.PartTerms) == "Elm~1" && MoveRules.KeptAt(null, T36To, MoveRules.PartTerms) == T36To,
            "tech36 terms: with the startups off a moved firm is still found under the building its contract names, and a new business at that building is not taken for it");
        t.Moves[0].Parts |= MoveRules.PartTerms;
        t.Moves[1].Parts |= MoveRules.PartTerms;
        Check(MoveRules.KeptAt(t, T36Other, MoveRules.PartTerms) == T36Other, "tech36 terms: once the contracts followed the moves, they are found where the firm stands");
        string moves = ModSource(@"Tech\TechDirector.Moves.cs"), deal = ModSource(@"Tech\TechDirector.SaleTerms.cs");
        Check(moves.Contains("_ventureOn && _terms != null ? MoveRules.PartTerms : 0") && moves.Contains("Terms = (parts & MoveRules.PartTerms) != 0 && _ventureOn ? _terms : null")
              && ModSource(@"Tech\TechDirector.Venture.cs").Contains("CatchUpMoves(MoveRules.PartTerms);")
              && MemberText(deal, "internal bool ContractHolds(string place)").Contains("MoveRules.KeptAt(_talent, place, MoveRules.PartTerms)"),
            "tech36 terms: a move followed takes the contract along, the startups part follows the moves it missed when it starts, and the hold asks for the building the contract names");
    }

    // The designers' lift of appeal: old and new, for firms of the size that can afford a product.
    private static void Tech36Designers()
    {
        const int per = 8;   // a mid-level designer's points a day
        long[] sizes = { 5, 10, 25, 50, 121, 300, 1000 };
        bool shape = true, easier = true, diminishing = true;
        var report = new System.Text.StringBuilder();
        foreach (long engineers in sizes)
        {
            long e = engineers * per, oldHalf = e + 1, newHalf = SectorRules.DesignHalf(e);
            for (int pct = 10; pct <= 80; pct += 10)
            {
                int lift = pct * 10;
                long oldNeed = TeamNeedRules.AmountFor(lift, oldHalf, SectorCatalogue.DesignGain), newNeed = TeamNeedRules.AmountFor(lift, newHalf, SectorCatalogue.DesignGain);
                if (lift >= SectorCatalogue.DesignGain)
                {
                    shape &= oldNeed == -1 && newNeed == -1;   // no number of designers reaches the top: told as such
                    continue;
                }
                easier &= newNeed <= oldNeed && SectorRules.Lift(newNeed, newHalf, SectorCatalogue.DesignGain) >= lift && SectorRules.Lift(newNeed - 1, newHalf, SectorCatalogue.DesignGain) < lift;
                report.Append(engineers).Append(" engineers, +").Append(pct).Append("%: ").Append((oldNeed + per - 1) / per).Append(" designers then, ").Append((newNeed + per - 1) / per).Append(" now; ");
            }
            long a = 0;
            int prev = 0, step = int.MaxValue;
            for (int d = 1; d <= 400; d++)
            {
                a = d * per;
                int now = SectorRules.Lift(a, newHalf, SectorCatalogue.DesignGain);
                diminishing &= now >= prev && (step == int.MaxValue || now - prev <= step + 1);   // never less, and each designer adds no more than the one before (a thousandth's rounding aside)
                step = now - prev;
                prev = now;
            }
        }
        Check(shape && easier && diminishing, "tech36 designers: for firms of 5 to 1,000 engineers every lift from 10% to 30% takes no more designers than it did, the least number that gives it, with diminishing returns and no number reaching the top (" + report + ")");
        long lab = 1923;
        Check(SectorRules.DesignHalf(lab) == 57 && SectorRules.DesignLift(new Crew { Engineering = 1923, Design = 32 }) == SectorRules.Lift(32, 57, 400) && SectorRules.DesignLift(new Crew { Engineering = 1923, Design = 32 }) > 100
              && TeamNeedRules.AmountFor(360, SectorRules.DesignHalf(lab), 400) / per < 100 && TeamNeedRules.AmountFor(360, lab + 1, 400) / per > 2000,
            "tech36 designers: the thread's firm (121 engineers, 1,923 points, 4 designers) had a lift of " + SectorRules.Lift(32, lab + 1, 400) + " thousandths and needed " + TeamNeedRules.AmountFor(360, lab + 1, 400) / per
            + " designers for nine tenths; it now has " + SectorRules.DesignLift(new Crew { Engineering = 1923, Design = 32 }) + " and needs " + TeamNeedRules.AmountFor(360, SectorRules.DesignHalf(lab), 400) / per);
        Check(SectorRules.DesignHalf(0) == 1 && SectorRules.DesignHalf(40) == 41 && SectorRules.DesignHalf(80) == SectorCatalogue.DesignHalfLeast && SectorRules.DesignHalf(1600) == SectorCatalogue.DesignHalfLeast
              && SectorRules.DesignHalf(8000) == 240 && SectorRules.DesignLift(new Crew { Engineering = 0, Design = 0 }) == 0,
            "tech36 designers: a firm of a handful of engineers has the half-way amount it had, one of 10 or more has the floor of six designers, and a large one three hundredths of its engineers' points");
        // an existing product with no designers does not move; one with some moves up, never down
        bool never = true;
        for (int e = 0; e <= 20000; e += 500)
        {
            for (int d = 0; d <= 400; d += 8)
            {
                never &= SectorRules.DesignLift(new Crew { Engineering = e, Design = d }) >= SectorRules.Lift(d, e + 1, SectorCatalogue.DesignGain);
            }
            never &= SectorRules.DesignLift(new Crew { Engineering = e, Design = 0 }) == 0;
        }
        Check(never, "tech36 designers: no firm's appeal falls, and a product with no designers is where it was");
    }

    private static ManagerPost T36Post()
    {
        var p = new ManagerPost { Place = T36From, Id = "pro:1" };
        return p;
    }

    private static void Tech36Manager()
    {
        Check(FirmManagerRules.Match(TalentCatalogue.PoachPremiumBp, FirmManagerRules.OfferCeiling(0)) && !FirmManagerRules.Match(TalentCatalogue.PoachPremiumBp, FirmManagerRules.Ceiling(0))
              && FirmManagerRules.OfferCeiling(2500) == 2500 && FirmManagerRules.OfferCeiling(0) == TalentCatalogue.PoachPremiumBp,
            "tech36 manager: a rival's offer is always " + TalentCatalogue.PoachPremiumBp + " basis points over the pay, which the routine raise's ceiling (" + FirmManagerRules.Ceiling(0) + ") never matched: a manager with the raises duty now matches it, and the player's own higher limit still rules");
        var post = T36Post();
        Check(post.QuietWeek && post.WLeft == 0, "tech36 manager: a new post has a quiet week");
        post.LeftFor(LeaveKind.Poached);
        post.LeftFor(LeaveKind.BurntOut);
        post.LeftFor(LeaveKind.None);
        post.LeftFor(LeaveKind.Resigned);
        Check(post.WPoached == 1 && post.WBurnt == 1 && post.WQuit == 2 && post.WLeft == 4 && !post.QuietWeek, "tech36 manager: who left is counted under why, a rival's offer, burning out or resigning, and the week is no longer quiet");
        post.ClearWeek();
        Check(post.QuietWeek && post.WLeft == 0 && post.WGripes == 0, "tech36 manager: the week's counts clear with the week");
        // the save: the counts come back; a line from before has none
        var t = new TalentFile { Seed = 2 };
        t.People.Add(new Profile { Id = "pro:1", Place = T36From });
        post.Duties = FirmManagerCatalogue.DutyHire | FirmManagerCatalogue.DutyRaises;
        post.WQuit = 2;
        post.WPoached = 1;
        post.WBurnt = 3;
        post.WGripes = 4;
        post.WWhyOver = 5;
        post.WWhyNobody = 6;
        post.WWhyOff = 7;
        post.Vacancies.Add(new Vacancy { Role = 1, Level = 2, Day = 5 });
        post.Ads.Add(7);
        post.SetTarget(1, 2);
        t.Managers.Add(post);
        TalentFile back = TalentStore.Read(TalentStore.Write(t), out _);
        ManagerPost b = back.ManagerAt(T36From);
        Check(b != null && b.WQuit == 2 && b.WPoached == 1 && b.WBurnt == 3 && b.WGripes == 4 && b.WWhyOver == 5 && b.WWhyNobody == 6 && b.WWhyOff == 7 && b.Duties == post.Duties && b.Ads.Count == 1 && b.Ads[0] == 7 && b.Vacancies.Count == 1 && b.TargetOf(1) == 2,
            "tech36 manager: the week's leavers, the reasons a rival's offer went unmatched and open complaints are in the save, after everything an older version reads");
        string written = TalentStore.Write(t);
        string older = written.Replace("|2|1|3|4|5|6|7", string.Empty);
        ManagerPost o = TalentStore.Read(older, out _).ManagerAt(T36From);
        Check(o != null && o.WQuit == 0 && o.WGripes == 0 && o.WWhyOver == 0 && o.Ads.Count == 1 && o.TargetOf(1) == 2, "tech36 manager: a save from before has none of them and loads as it did");
        ManagerPost mid = TalentStore.Read(written.Replace("|2|1|3|4|5|6|7", "|2|1|3|4"), out _).ManagerAt(T36From);
        Check(mid != null && mid.WGripes == 4 && mid.WWhyOver == 0 && mid.WWhyNobody == 0 && mid.WWhyOff == 0 && mid.Ads.Count == 1, "tech36 manager: a save from before the reasons keeps the complaints and loads the reasons as none");
        // a place left unfilled when its ad runs out is still a vacancy: the rule keeps it for as long as a vacancy is fresh
        var v = new Vacancy { Role = 1, Level = 1, Day = 10 };
        Check(FirmManagerRules.Fresh(v, 10 + FirmManagerCatalogue.VacancyDays) && !FirmManagerRules.Fresh(v, 11 + FirmManagerCatalogue.VacancyDays), "tech36 manager: a vacancy stays for " + FirmManagerCatalogue.VacancyDays + " days");
        var fill = T36Post();
        for (int i = 0; i < FirmManagerCatalogue.VacanciesMost + 3; i++)
        {
            FirmManagerRules.Left(fill, i % 5, 1, i);
        }
        Check(fill.Vacancies.Count == FirmManagerCatalogue.VacanciesMost && fill.Vacancies[fill.Vacancies.Count - 1].Day == FirmManagerCatalogue.VacanciesMost + 2, "tech36 manager: the vacancies kept are the newest, at most " + FirmManagerCatalogue.VacanciesMost);
        Check(new Profile { Gripe = 0 }.Gripe == 0 && new Profile().Gripe == 0, "tech36 manager: a person with no complaint open has none");
    }

    // The contract's points reach it each day as the rules intend: a firm's engineers give the contract what it asks for first, and the products have the rest.
    private static void Tech36Contracts()
    {
        var firm = new Firm { Place = T36From, Reputation = 500 };
        var w = new Contract { Id = 1, Place = T36From, Kind = (int)WorkKind.Integration, Stage = (int)WorkStage.Active, Points = 6000, Value = 90000, Start = 0, Due = 30 };
        int engineering = 0, design = 0, web = 0, given = 0, days = 0, doneAt = -1, firstGive = 0;
        bool each = true, left = true;
        for (int day = 1; day <= 40 && w.Stage == (int)WorkStage.Active; day++)
        {
            engineering = 1400;
            design = web = 0;
            int need = FirmsRules.Need(w, day), give = FirmsRules.Give(w.K, need, ref engineering, ref design, ref web), before = w.Done;
            FirmsRules.Work(w, firm, give, day, null);
            each &= w.Done == Math.Min(w.Points, before + give) && give == Math.Min(need, 1400);
            left &= engineering == 1400 - give;
            firstGive = day == 1 ? give : firstGive;
            given += give;
            days++;
            doneAt = w.Stage == (int)WorkStage.Done ? day : doneAt;
        }
        Check(each && left && w.Stage == (int)WorkStage.Done && doneAt > 0 && doneAt <= w.Due && given == w.Points && firstGive == 249,
            "tech36 contracts: a project of 6,000 points due in 30 days asks " + firstGive + " on its first day (what is left over the days to its date, and a fifth more) of a firm with 1,400, is given exactly what it asks, is done on day " + doneAt + " before its date, and leaves "
            + (1400 - firstGive) + " points a day for the products: the points reach it each day, and it is paced to its date on purpose");
        var late = new Contract { Id = 2, Place = T36From, Kind = (int)WorkKind.Integration, Stage = (int)WorkStage.Active, Points = 6000, Value = 90000, Start = 0, Due = 3 };
        engineering = 1400;
        int rush = FirmsRules.Give(late.K, FirmsRules.Need(late, 2), ref engineering, ref design, ref web);
        Check(rush == 1400, "tech36 contracts: a project close to its date asks for all the firm has (1,400 of the 6,000 it still needs), so a slow contract is one with days in hand");
    }

    private static void Tech36Sources()
    {
        string moves = ModSource(@"Tech\TechDirector.Moves.cs");
        string follow = MemberText(moves, "private int FollowMoves()");
        Check(follow.Contains("MoveRules.Follow(from, to, firms, _talent, hiring, venture, Save.Day, MoveExtrasOf(parts))") && follow.IndexOf("StockFollowMove(from, to, move.Day, n.Closed > 0);", StringComparison.Ordinal) > follow.IndexOf("MoveRules.Record(", StringComparison.Ordinal),
            "tech36 sources: every move followed carries the exits, the stock, the studio and the rest along, and tells the market");
        Check(ModSource(@"Tech\TechDirector.Venture.cs").Contains("CatchUpMoves(MoveRules.PartExits);") && ModSource(@"Tech\TechDirector.Studio.cs").Contains("CatchUpMoves(MoveRules.PartStudio);")
              && ModSource(@"Tech\TechDirector.Sector.cs").Contains("CatchUpMoves(MoveRules.PartSector);") && ModSource(@"Tech\TechDirector.Partners.cs").Contains("CatchUpMoves(MoveRules.PartPartners);") && ModSource(@"Tech\TechDirector.People.cs").Contains("CatchUpMoves(MoveRules.PartManagers);")
              && ModSource(@"Tech\TechDirector.Hiring.cs").Contains("CatchUpMoves(MoveRules.PartCampaigns);"),
            "tech36 sources: each part follows the moves it missed when it starts");
        string day = MemberText(ModSource(@"Tech\TechDirector.ExitStock.cs"), "private void ExitStockDay(int day)");
        Check(day.IndexOf("StockFollowMoves(place)", StringComparison.Ordinal) > 0 && day.IndexOf("StockFollowMoves(place)", StringComparison.Ordinal) < day.IndexOf("if (info.Live)", StringComparison.Ordinal)
              && day.IndexOf("MovedSince(place, rec.OpenDay)", StringComparison.Ordinal) > 0 && day.IndexOf("StockBridges.Sweep", StringComparison.Ordinal) > day.IndexOf("StockFollowMoves(place)", StringComparison.Ordinal),
            "tech36 sources: the day looks for a moved firm's stock before it marks one gone, and before the sweep");
        string links = ModSource(@"Wiring\Wiring.ExitStockLinks.cs");
        Check(links.Contains("StockBridges.Move = Move;") && ModSource(@"Tech\Venture\StockBridges.cs").Contains("Move = null;"), "tech36 sources: the market's bridge for a move is connected and cleared with the others");
        Check(!moves.Contains("Update()") && !MemberText(ModSource(@"Tech\TechDirector.ExitStock.cs"), "private bool StockFollowMoves(string place)").Contains("Update"), "tech36 sources: nothing runs each frame");
        string manager = ModSource(@"Tech\TechDirector.Manager.cs");
        Check(manager.Contains("FirmManagerRules.Match(p.PoachBp, offerCeiling)") && manager.Contains("ManagerLeft(Profile p, LeaveKind why, int day)") && ModSource(@"Tech\TechDirector.People.cs").Contains("ManagerLeft(p, (LeaveKind)p.Leaving, day);"),
            "tech36 sources: the manager matches a rival's offer by its own ceiling, and hears of those who leave through the game's own resignations too");
        string old = ModSource(@"Tech\People\RolesApp.Moves.cs"), kit = ModSource(@"Ui\Work\RolesLive.Moves.cs");
        Check(old.Contains("ManagerLeftLine(post)") && kit.Contains("ManagerLeftLine(post)") && old.Contains("reallife_tech_mgr_gripe_names") && kit.Contains("reallife_tech_mgr_gripe_names")
              && old.Contains("\"reallife_tech_mgr_duty_balance_on\", \"reallife_tech_mgr_duty_balance_off\"") && kit.Contains("reallife_tech_mgr_duty_balance_on"),
            "tech36 sources: both interfaces say who left and why, and the duty switches say On or Off in words");
        Check(ModSource(@"Ui\Work\RolesLive.People.cs").Contains("\"Role kept by you: On\"") && ModSource(@"Tech\People\RolesApp.Team.cs").Contains("reallife_tech_pin_on"),
            "tech36 sources: the pin says On or Off on both interfaces");
        Tech36Words();
    }

    private static readonly string[] Tech36Keys =
    {
        "reallife_tech_mgr_week", "reallife_tech_mgr_left_line", "reallife_tech_mgr_gripe_names", "reallife_tech_mgr_ad_held", "reallife_tech_pin_on", "reallife_tech_pin_off",
        "reallife_tech_mgr_duty_balance_on", "reallife_tech_mgr_duty_balance_off", "reallife_tech_mgr_duty_hire_on", "reallife_tech_mgr_duty_hire_off", "reallife_tech_mgr_duty_raises_on",
        "reallife_tech_mgr_duty_raises_off", "reallife_tech_mgr_duty_watch_on", "reallife_tech_mgr_duty_watch_off"
    };

    private static void Tech36Words()
    {
        var langs = LanguageWords(out string[] codes);
        if (!LanguagesRead("tech36", langs, codes))
        {
            return;
        }
        var missing = new List<string>();
        foreach (string key in Tech36Keys)
        {
            if (!langs[0].ContainsKey(key))
            {
                missing.Add(key);
            }
        }
        Check(missing.Count == 0, "tech36 words: every text is in English (" + string.Join(", ", missing) + ")");
        bool plain = langs[0].TryGetValue("reallife_tech_pin_on", out string on) && langs[0].TryGetValue("reallife_tech_pin_off", out string off) && on.EndsWith("On", StringComparison.Ordinal) && off.EndsWith("Off", StringComparison.Ordinal);
        Check(plain, "tech36 words: the pin reads On or Off");
        bool week = langs[0].TryGetValue("reallife_tech_mgr_week", out string text) && text.Contains("{quit}") && text.Contains("{poached}") && text.Contains("{burnt}") && text.Contains("{gripes}") && text.Length <= 240;
        Check(week, "tech36 words: the week's notice says who left and why, and fits a notice");
        Check(WhatsNewHas(langs[0], "Fixed: a tech firm that listed on the stock market and was moved to another building") && WhatsNewHas(langs[0], "Fixed: designers needed thousands of people")
              && WhatsNewHas(langs[0], "Fixed: a firm's manager now matches a rival's offer") && WhatsNewHas(langs[0], "Fixed: Kept by you and the manager's duty switches now say On or Off"),
            "tech36 words: What's new says each fix");
    }
}

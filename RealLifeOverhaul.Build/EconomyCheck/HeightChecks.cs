using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Construction;
using RealLifeOverhaul.NewBuildings;
using RealLifeOverhaul.Uptown;

// Uptown's and Cedar Heights' height zones (a player, 23 Nov 2026: "a high-rise might stand right next to several low-rise buildings ...
// could you implement specific height restrictions for some areas, while allowing for super-tall skyscrapers in others?"), game-free,
// on the real plan and the game's own designs (Census/design-fronts-3682.json): the tier of every block (the tower's neighbourhood,
// Cedar Heights, the ring, no two blocks more than a tier apart), the storeys each tier gives the construction game, the look pick of
// the band under the caps (the same twice, in any order, the venues' declared looks kept, the lots all still built, the option off
// the pick of before), what the zones do to the tall next to the short, and the sources and texts of the option. Run alone with --heights.
internal static partial class Program
{
    // The fingerprint of the picks the look pick made on the real plan and the game's designs of Build 3682 before the zones (the option off
    // must make them again): every building's id with its look's name, every filler's look and place, as HeightFingerprint writes them.
    private const uint HeightGoldenOff = 0x4b4b7f6bu;

    private static void HeightChecks()
    {
        HeightTable();
        HeightLimits();
        List<FrontDesign> fixture = UptownPlaceFixture();
        if (fixture == null)
        {
            Check(false, "heights: the game's designs (" + DesignFronts + ") could not be read");
            return;
        }
        var designs = new List<DesignEntry>(fixture.Count);
        foreach (FrontDesign f in fixture)
        {
            designs.Add(f.Now);
        }
        HeightPicks(designs);
        HeightAreas(designs);
        HeightLooks();
        UptownFrontPlan(designs, true);   // every check of the filled band again, with the zones on: none over another, none outside its block, no gap, the looks that fill
        HeightSources();
        HeightTexts();
    }

    // ---------------------------------------------------------------- the table

    private static void HeightTable()
    {
        int blocks = 0, unknown = 0, apart = 0, cedarHigh = 0, ringHigh = 0;
        var grid = new StringBuilder();
        for (int row = LayoutRules.Rows + 1; row >= 1; row--)
        {
            grid.Append(row == LayoutRules.Rows + 1 ? "row 4" : "row " + row).Append(": ");
            for (int column = 0; column <= LayoutRules.Columns + 1; column++)
            {
                if (!HeightRules.Knows(row, column))
                {
                    grid.Append(column > 0 && column <= LayoutRules.Columns ? "?" : "-");
                    unknown += column >= 1 && column <= LayoutRules.Columns && row <= LayoutRules.Rows ? 1 : 0;
                    continue;
                }
                blocks++;
                int tier = HeightRules.Tier(row, column);
                grid.Append("LMHT"[tier]);
                cedarHigh += DistrictSplit.OfColumn(column) == DistrictSplit.CedarHeights && tier > HeightRules.CedarMost ? 1 : 0;
                ringHigh += LayoutRules.IsRing(row, column) && tier != HeightRules.Low ? 1 : 0;
                foreach (int[] n in new[] { new[] { row + 1, column }, new[] { row, column + 1 } })
                {
                    apart += HeightRules.Knows(n[0], n[1]) && Math.Abs(HeightRules.Tier(n[0], n[1]) - tier) > 1 ? 1 : 0;
                }
            }
            grid.Append(row > 1 ? " | " : string.Empty);
        }
        Check(unknown == 0 && blocks == LayoutRules.Rows * LayoutRules.Columns + LayoutRules.Columns + 2 * LayoutRules.Rows,
            "heights: every block of the band (3 rows of 18) and its ring (" + blocks + " blocks) has a tier");
        Check(apart == 0 && cedarHigh == 0 && ringHigh == 0,
            "heights: no block stands more than a tier above one it touches (" + apart + "), Cedar Heights is never above Mid (" + cedarHigh + "), the ring is Low (" + ringHigh + ")");
        Check(HeightRules.Tier(1, 11) == HeightRules.Tower && HeightRules.Tier(1, 12) == HeightRules.Tower && HeightRules.Tier(2, 11) == HeightRules.High && HeightRules.Tier(3, 11) == HeightRules.Mid
              && HeightRules.Tier(1, 1) == HeightRules.Low && HeightRules.Tier(1, 18) == HeightRules.Low && HeightRules.Tier(3, 18) == HeightRules.Low && HeightRules.Tier(1, 9) == HeightRules.Mid
              && HeightRules.Tier(1, 10) == HeightRules.High && HeightRules.Tier(1, 13) == HeightRules.High && HeightRules.Tier(1, 14) == HeightRules.Mid && HeightRules.Tier(4, 11) == HeightRules.Low,
            "heights: the tower's own blocks are Tower, one block out High, then Mid, then Low; Cedar Heights stops at Mid and Uptown's side of 5th Street steps down to meet it: " + grid);
        // The tier by distance from the tower point, as the plan's own grid has it (before Cedar Heights' cap and the step down).
        int far = 0;
        for (int row = 1; row <= LayoutRules.Rows; row++)
        {
            for (int column = 1; column <= LayoutRules.Columns; column++)
            {
                double away = Math.Sqrt(Math.Pow((column - HeightRules.TowerColumn) * LayoutRules.StreetPitch, 2) + Math.Pow((row - HeightRules.TowerRow) * LayoutRules.AvenuePitch, 2));
                int raw = away <= HeightRules.TowerWithin ? HeightRules.Tower : away <= HeightRules.HighWithin ? HeightRules.High : away <= HeightRules.MidWithin ? HeightRules.Mid : HeightRules.Low;
                far += HeightRules.Tier(row, column) > raw ? 1 : 0;
            }
        }
        Check(far == 0, "heights: no block is taller than its distance from the tower gives it (" + far + ")");
        // The caps and the storeys.
        bool caps = true, storeys = true;
        for (int t = 0; t < HeightRules.Tiers; t++)
        {
            caps &= t == 0 || HeightRules.Cap(t) > HeightRules.Cap(t - 1);
            storeys &= HeightRules.Storeys(t) == Math.Min(12, (int)Math.Floor(HeightRules.Cap(t) / 3.6f)) && HeightRules.Storeys(t) <= 12 && (t == 0 || HeightRules.Storeys(t) >= HeightRules.Storeys(t - 1));
        }
        Check(caps && storeys && HeightRules.Storeys(HeightRules.Low) == 5 && HeightRules.Storeys(HeightRules.Mid) == 9 && HeightRules.Storeys(HeightRules.High) == 12 && HeightRules.Storeys(HeightRules.Tower) == 12,
            "heights: the caps rise with the tiers (" + HeightRules.Cap(0).ToString("0.0", CultureInfo.InvariantCulture) + ", " + HeightRules.Cap(1) + ", " + HeightRules.Cap(2) + ", " + HeightRules.Cap(3)
            + " m) and each tier's storeys are its metres in storeys, never over twelve (5, 9, 12, 12)");
        Check(HeightRules.StoreyHeight == (float)BuildCatalogue.StoreyHeight && HeightRules.CodeMost == BuildCatalogue.UptownHeightLimit
              && PlansRules.Storeys(HeightRules.Cap(HeightRules.Low)) == HeightRules.Storeys(HeightRules.Low) && PlansRules.Storeys(HeightRules.Cap(HeightRules.Mid)) == HeightRules.Storeys(HeightRules.Mid),
            "heights: a storey is the construction game's 3.6 m, the code's most is its twelve, and the tallest design a Low or Mid block's looks keep to is the storeys that block allows");
        // The block of a point.
        int wrong = 0, checkedLots = 0;
        foreach (Lot l in LayoutRules.Lots)
        {
            checkedLots++;
            wrong += HeightRules.BlockAt(l.X, l.Z) != l.Block ? 1 : 0;
        }
        LayoutRules.Block(1, 11, out float bx0, out float bz0, out float bx1, out float bz1);
        LayoutRules.Block(3, 4, out float cx0, out float cz0, out float cx1, out float cz1);
        Check(wrong == 0 && HeightRules.BlockAt(-5000f, 0f) == 0 && HeightRules.BlockAt(0f, 0f) == 109 && HeightRules.BlockAt((bx0 + bx1) * 0.5f, (bz0 + bz1) * 0.5f) == 111 && HeightRules.BlockAt((cx0 + cx1) * 0.5f, (cz0 + cz1) * 0.5f) == 304
              && HeightRules.BlockAt((bx0 + bx1) * 0.5f, LayoutRules.AvenueZ(0) - 40f) == 111,
            "heights: the block of a point is the lot's own for each of the plan's " + checkedLots + " lots (" + wrong + " wrong), the avenue's south row has its block above it, none beyond the ring");
        // The soft cap.
        Check(HeightRules.Passes(0f) == 1 && HeightRules.Relax(0f, 0) == 0f && HeightRules.Passes(20f) == 5 && HeightRules.Relax(20f, 0) == 20f && HeightRules.Relax(20f, 1) == 25f && HeightRules.Relax(20f, 2) == 30f
              && HeightRules.Relax(20f, 3) == 40f && HeightRules.Relax(20f, 4) == 0f && HeightRules.CapOfBlock(0) == 0f && HeightRules.StoreysOfBlock(999) == 0 && HeightRules.CapOfBlock(111) == HeightRules.Cap(HeightRules.Tower),
            "heights: a pick with no cap makes one pass, with a cap five (the cap, a quarter more, half more, twice, none); a block the table does not know has no zone");
    }

    // ---------------------------------------------------------------- what the construction game allows

    private static void HeightLimits()
    {
        int code = BuildCatalogue.UptownHeightLimit;
        bool ok = true;
        for (int t = 0; t < HeightRules.Tiers; t++)
        {
            int zone = HeightRules.Storeys(t);
            ok &= PlansRules.HeightLimit("x", true, 0, zone) == Math.Min(code, zone) && PlansRules.HeightLimit("x", true, 1, zone) == Math.Min(code, zone)
                  && PlansRules.HeightLimit("x", true, -1, zone) == Math.Min(CivicCatalogue.UptownStrictStoreys, zone);
        }
        Check(ok && PlansRules.HeightLimit("x", true, 0, 0) == PlansRules.HeightLimit("x", true, 0) && PlansRules.HeightLimit("x", true, -1, 0) == CivicCatalogue.UptownStrictStoreys,
            "heights: the construction game's limit on a lot is the lower of the building code and its block's zone; strict permits (" + CivicCatalogue.UptownStrictStoreys + ") still win, no zone is the code alone");
        Check(PlansRules.HeightLimit("ba:neighborhood_midtown", false, 0, 5) == PlansRules.HeightLimit("ba:neighborhood_midtown", false, 0) && PlansRules.HeightLimit(null, true, 0, 99) == code,
            "heights: the game's own districts are never touched by a zone, and a zone above the code lowers nothing");
        // A project's limit as the director reads it: a plan on a Low block (5 storeys) of 8 storeys is refused, one the council granted keeps its floors, another lot has the code's.
        int low = HeightRules.Storeys(HeightRules.Low);
        Check(PlansRules.HeightLimit("x", true, 0, low, false, 8) == low && PlansRules.HeightLimit("x", true, 0, low, true, 8) == 8 && PlansRules.HeightLimit("x", true, 0, 0, false, 8) == code
              && PlansRules.HeightLimit("x", true, 0, low, true, 20) == code && PlansRules.HeightLimit("x", true, -1, low, true, 8) == 8 && PlansRules.HeightLimit("x", true, -1, low, true, 10) == CivicCatalogue.UptownStrictStoreys,
            "heights: a plan on a Low block is held to " + low + " storeys, one the council granted keeps its floors up to the code's, and with no zone (the option off) the code's " + code);
        // Plans asked for, drawn or applied for before the zones keep their floors, so a project the player paid an architect and a fee for is not refused for a rule that did not
        // exist when it began; plans asked for since, and a design with no plans yet, are held to the zone. Granted plans always keep theirs.
        bool keeps = PlansRules.KeepsFloors(PlanningState.Submitted, true, true, 5) && PlansRules.KeepsFloors(PlanningState.None, true, true, 0) && PlansRules.KeepsFloors(PlanningState.None, true, false, 7)
                     && PlansRules.KeepsFloors(PlanningState.Refused, true, false, 0) && PlansRules.KeepsFloors(PlanningState.Granted, false, true, 5);
        bool held = !PlansRules.KeepsFloors(PlanningState.None, true, false, 0) && !PlansRules.KeepsFloors(PlanningState.Submitted, false, true, 5) && !PlansRules.KeepsFloors(PlanningState.None, false, true, 5)
                    && !PlansRules.KeepsFloors(PlanningState.Appealed, false, true, 5) && !PlansRules.KeepsFloors(PlanningState.None, false, false, 0);
        Check(keeps && held && PlansRules.HeightLimit("x", true, 0, low, PlansRules.KeepsFloors(PlanningState.Submitted, true, true, 5), 8) == 8
              && PlansRules.HeightLimit("x", true, 0, low, PlansRules.KeepsFloors(PlanningState.Submitted, false, true, 5), 8) == low,
            "heights: plans asked for, drawn or applied for before the zones keep their floors, plans asked for since and a design with no plans yet are held to the block's " + low);
        // The record of them in the save: a line from before the zones has none (every project in it is one of them), one written now lists the ones that are, and reads back as written.
        var before = new ProjectFile { Id = 4, Kind = ProjectKind.Plot, Lot = "lot", Storeys = 8, PlansDone = true, BeforeZones = true };
        var since = new ProjectFile { Id = 5, Kind = ProjectKind.Plot, Lot = "lot", Storeys = 8, PlansDone = true };
        var written = new BuildState();
        written.Projects.Add(before);
        written.Projects.Add(since);
        string line = BuildStore.Write(written);
        BuildState read = BuildStore.Read(line, out _);
        string old = Regex.Replace(line, @"\^n:z(\|[0-9]+)*", "^n:");   // (nothing else is in the part here, so the "z" record is all there is of it)
        BuildState oldRead = BuildStore.Read(old, out _);
        Check(read != null && read.ZonesRead && read.Project(4) != null && read.Project(4).BeforeZones && read.Project(5) != null && !read.Project(5).BeforeZones && line.Contains("^n:z|4"),
            "heights: the save lists the projects that were before the zones, and reads them back (" + (read == null ? "no state" : read.ZonesRead + " " + (read.Project(4)?.BeforeZones) + " " + (read.Project(5)?.BeforeZones)) + ", " + line.Length + " characters)");
        string again = read != null ? BuildStore.Write(read) : string.Empty;   // (the reader settles a hand-made record's engineer, so the second writing is the one to compare)
        BuildState read2 = BuildStore.Read(again, out _);
        Check(read2 != null && BuildStore.Write(read2) == again && again.EndsWith("^n:z|4", StringComparison.Ordinal) && read2.Project(4).BeforeZones && !read2.Project(5).BeforeZones,
            "heights: a save with the record of them is written as it was read");
        Check(old != line && oldRead != null && !oldRead.ZonesRead && oldRead.Project(4) != null && oldRead.Project(4).BeforeZones && oldRead.Project(5) != null && oldRead.Project(5).BeforeZones,
            "heights: a line from before the zones, which has no record of them, reads every project as one of them");
        Check(HeightRules.Low == 0 && HeightRules.Mid == 1 && ModSource(@"Construction\ConstructionDirector.City.cs").Contains("const int lowTier = 0, midTier = 1;")
              && ModSource(@"Construction\ConstructionDirector.Projects.cs").Contains("p.BeforeZones = false;   // plans asked for now are drawn for the height zones"),
            "heights: the council page's tiers are the zones' (Low 0, Mid 1), and plans asked for now are held to the zone");
        // A variance still lifts the limit: the plan's own floors, as the construction game reads it (Preview and LimitFor), and a plan over the zone asks for one by the floors it is over.
        Check(VarianceRules.Over(8, low) == 8 - low && VarianceRules.Over(low, low) == 0 && VarianceRules.Askable(VarianceRules.Over(8, low)) && ModSource(@"Construction\ConstructionDirector.Variance.cs").Contains("Math.Max(HeightLimitOf(p), p.Storeys)")
              && ModSource(@"Construction\ConstructionDirector.Variance.cs").Contains("VarianceRules.Over(p.Storeys, HeightLimitOf(p))") && ModSource(@"Construction\ConstructionDirector.City.cs").Contains("Zone(p.Lot).Storeys"),
            "heights: a council's variance still lifts a block's limit to the floors it allowed, and a plan over the zone asks for one by the floors it is over");
    }

    // ---------------------------------------------------------------- the look pick on the real plan

    // One run of the band's look pick: the buildings and fillers that stand, as pieces for the census, and the fingerprint of every pick.
    private sealed class HeightRun
    {
        public Dictionary<string, MadeSpec> Specs;
        public List<FrontFill> Fills = new List<FrontFill>();
        public List<FrontFill> South = new List<FrontFill>();
        public List<HeightPiece> Pieces = new List<HeightPiece>();
        public int Placed, Filled, Fronts, OverCap, Fixed;
        public uint Print;
        public List<string> Declared = new List<string>();
        public Dictionary<string, string> LookOf = new Dictionary<string, string>(StringComparer.Ordinal);
    }

    private static HeightRun HeightRunOf(List<BuildingsLot> plan, List<DesignEntry> designs, bool zones)
    {
        var run = new HeightRun { Specs = UptownFrontSpecs(plan) };
        foreach (KeyValuePair<string, MadeSpec> s in run.Specs)
        {
            if (!string.IsNullOrEmpty(s.Value.Design))
            {
                run.Declared.Add(s.Key + "=" + s.Value.Design);
            }
        }
        run.Declared.Sort(StringComparer.Ordinal);
        run.Placed = FrontageRules.Plan(plan, id => run.Specs.TryGetValue(id, out MadeSpec spec) ? spec : null, designs, run.Fills, out run.Filled, true, zones);
        SouthRules.Plan(designs, run.South, zones);
        var print = new StringBuilder(32768);
        var ids = new List<string>(run.Specs.Keys);
        ids.Sort(StringComparer.Ordinal);
        foreach (string id in ids)
        {
            MadeSpec s = run.Specs[id];
            int d = NewBuildingsRules.Pick(designs, s.Size, s.Type, s.Design, s.Lots[0].Width, s.Lots[0].Depth, s.Id);
            print.Append(id).Append('=').Append(s.Design).Append(';');
            run.LookOf[id] = s.Design;
            if (d >= 0)
            {
                run.Pieces.Add(HeightCensus.Of(s.Lots[0], HeightRules.Of(designs[d])));
            }
        }
        foreach (FrontFill f in run.Fills)
        {
            print.Append("f").Append(f.Back ? "b" : "f").Append(designs[f.Design].Name).Append('@').Append(f.Lot.X.ToString("0.0", CultureInfo.InvariantCulture)).Append(',')
                .Append(f.Lot.Z.ToString("0.0", CultureInfo.InvariantCulture)).Append(';');
            if (!f.Back)
            {
                run.Pieces.Add(HeightCensus.Of(f.Lot, HeightRules.Of(designs[f.Design])));
                run.Fronts++;
            }
        }
        foreach (FrontFill f in run.South)
        {
            print.Append("s").Append(designs[f.Design].Name).Append('@').Append(f.Lot.X.ToString("0.0", CultureInfo.InvariantCulture)).Append(';');
            run.Pieces.Add(HeightCensus.Of(f.Lot, HeightRules.Of(designs[f.Design])));
        }
        run.Print = NewBuildingsRules.Hash(print.ToString());
        return run;
    }

    private static void HeightPicks(List<DesignEntry> designs)
    {
        List<BuildingsLot> plan = UptownRealPlan();
        HeightRun off = HeightRunOf(plan, designs, false);
        HeightRun on = HeightRunOf(plan, designs, true);
        HeightRun again = HeightRunOf(plan, designs, true);
        Check(on.Print == again.Print && on.Placed == again.Placed && on.Fills.Count == again.Fills.Count && on.South.Count == again.South.Count,
            "heights: the zoned picks are the same twice (" + on.Print.ToString("x8") + "), as the pick before the zones is (it reads the lots in their order, which the plan fixes)");
        Check(off.Print == HeightGoldenOff && HeightFingerprintOk(off) && off.Placed == 539 && off.Filled == 491,
            "heights: with the option off the look pick is the one made before the zones, every look and filler of the " + off.Placed + " buildings (" + off.Print.ToString("x8") + " against " + HeightGoldenOff.ToString("x8") + ")");
        Check(on.Placed == off.Placed && on.South.Count > 0 && off.South.Count > 0 && (on.South.Count > 0) == (off.South.Count > 0),
            "heights: no lot is left unbuilt for want of a design under its cap (" + on.Placed + " of " + off.Placed + " buildings stand, the avenue's south row " + on.South.Count + " against " + off.South.Count + ")");
        // The venues' declared looks (two theatres, three cinemas) are the plan's own: no cap touches them.
        bool venues = on.Declared.Count > 0;
        foreach (string d in on.Declared)
        {
            string id = d.Substring(0, d.IndexOf('='));
            venues &= on.Specs[id].Design == d.Substring(d.IndexOf('=') + 1);
        }
        Check(venues && on.Declared.Count == off.Declared.Count, "heights: the " + on.Declared.Count + " venues keep their declared looks, whatever their block's cap");
        // The census.
        HeightReport before = HeightCensus.Count(off.Pieces, HeightCensus.JumpFactor), after = HeightCensus.Count(on.Pieces, HeightCensus.JumpFactor);
        Console.WriteLine("heights (zones off): " + before.Describe());
        Console.WriteLine("heights (zones on):  " + after.Describe());
        int total = 0, over = 0, beyond = 0, overOff = 0;
        for (int t = 0; t < HeightRules.Tiers; t++)
        {
            total += after.Count[t];
            over += after.Over[t];
            beyond += after.Beyond[t];
            overOff += before.Over[t];
        }
        Check(total > 500 && over * 100 <= total * 8 && over * 4 <= overOff && beyond * 100 <= total * 3,
            "heights: of " + total + " buildings and fillers on the street's front " + over + " are above their block's cap (" + overOff + " were before the zones), " + beyond + " above twice it, where no design is lower that fills the frontage");
        bool tiers = true;
        for (int t = 0; t < HeightRules.Tiers; t++)
        {
            tiers &= after.Count[t] > 0 && after.Tallest[t] <= before.Tallest[t] + 0.01f;
        }
        // (Only the venues' declared looks, the cinemas' theatre front of 116.9 m, stand beyond twice the cap of a Low or Mid block.)
        tiers &= after.Beyond[HeightRules.Low] + after.Beyond[HeightRules.Mid] <= on.Declared.Count;
        Check(tiers, "heights: every tier has buildings, and none of the Low and Mid blocks stands beyond twice its cap but a venue's declared look (" + (after.Beyond[HeightRules.Low] + after.Beyond[HeightRules.Mid]) + ")");
        Check(after.Pairs > 300 && before.Jumps >= 20 && after.Jumps * 2 <= before.Jumps,
            "heights: the buildings standing beside one more than " + HeightCensus.JumpFactor.ToString("0.0", CultureInfo.InvariantCulture) + " times as tall or short fall from " + before.Jumps + " of " + before.Pairs + " pairs to "
            + after.Jumps + " of " + after.Pairs);
        // No filler above its block's cap but where no design is lower: counted with the buildings above; the fillers' own share.
        int fillerOver = 0;
        foreach (FrontFill f in on.Fills)
        {
            fillerOver += HeightRules.Of(designs[f.Design]) > HeightRules.CapOfBlock(HeightRules.BlockAt(f.Lot.X, f.Lot.Z)) * 2f + 0.01f && HeightRules.CapOfBlock(HeightRules.BlockAt(f.Lot.X, f.Lot.Z)) > 0f ? 1 : 0;
        }
        Check(fillerOver * 50 <= on.Fills.Count, "heights: " + fillerOver + " of the " + on.Fills.Count + " fillers (beside buildings and behind them) are above twice their block's cap");
    }

    // The zones leave the streets whole: no wall without windows on a road, hardly more of them beside open lots and hardly more holes than the pick before them,
    // and what stands on a roof is no storey of the building under it.
    private static void HeightLooks()
    {
        LookWorld off = UptownLookWorld(true), on = UptownLookWorld(true, true);
        if (off == null || on == null)
        {
            Check(false, "heights: the game's designs (" + DesignFronts + ") could not be read for the look census");
            return;
        }
        LookReport before = LookCensus.Count(off.Pieces, off.Plan, id => off.Built.Contains(id)), after = LookCensus.Count(on.Pieces, on.Plan, id => on.Built.Contains(id));
        Console.WriteLine("heights, the look census (zones off): " + before.Describe());
        Console.WriteLine("heights, the look census (zones on):  " + after.Describe());
        Check(LookVerdict(after, true) == null && after.LeftBlankRoad == 0 && after.FlatRoadEnds == 0 && after.Buildings == before.Buildings,
            "heights: with the zones on the look census of the game's own test passes (" + (LookVerdict(after, true) ?? "no fault") + "): no end on a road shows a wall with no window");
        Check(after.LeftBlank <= before.LeftBlank + 55 && after.Gaps <= before.Gaps + 15 && after.YardsShown <= before.YardsShown + 5 && after.WidestGap < SpacesRules.SpaceWidth,
            "heights: " + after.LeftBlank + " ends beside open lots are left blank (" + before.LeftBlank + " with the zones off), " + after.Gaps + " gaps wider than a sliver (" + before.Gaps + "), "
            + after.YardsShown + " yards in view (" + before.YardsShown + ")");
        // The weights: a blank wall on a road is never left for want of a softer cap, one beside an open lot or a hole is worth a cap a quarter over and no more.
        Check(HeightRules.Softness(0) == 0f && HeightRules.BlankRoad > HeightRules.Softness(HeightRules.Passes(20f) - 1) && HeightRules.BlankEnd > HeightRules.Softness(1)
              && HeightRules.BlankEnd < HeightRules.Softness(2) && HeightRules.Hole > HeightRules.Softness(1) && HeightRules.Hole < HeightRules.Softness(2),
            "heights: a blank wall on a road weighs more than any cap, one beside an open lot and a hole more than a cap a quarter over and less than one half over");
        // A tank on the roof: the whole height takes it in, the zone does not.
        var tank = new DesignEntry { Name = "A test", Size = "ba:buildingsize_a" };
        NewBuildingsRules.Begin(tank, -5f, 5f, -8f, 8f, 18f);
        NewBuildingsRules.Part(tank, false, -2f, 2f, -2f, 2f, 18f, 24.5f);
        var low = new FrontageRules.Want { Cap = HeightRules.Cap(HeightRules.Low) };
        Check(tank.Height == 24.5f && HeightRules.Of(tank) == 18f && low.Takes(tank) && HeightRules.Of(new DesignEntry { Height = 30f }) == 30f && !low.Takes(new DesignEntry { Height = 30f }),
            "heights: a building of 18 m with a tank of 6.5 m on its roof stands in a Low block (" + HeightRules.Of(tank).ToString("0.0", CultureInfo.InvariantCulture) + " m there), and one that was never measured by its whole height");
        Check(ModSource(@"Uptown\LifeDirector.Heights.cs").Contains("HeightRules.Of(pieces[i].Design)") && ModSource(@"Uptown\SouthRules.cs").Contains("HeightRules.Of(designs[i]) <= cap"),
            "heights: the avenue's south row and the game's own test measure a building as the pick does");
    }

    // What a building holds is the same with the zones and without: its floor area is that of the look it wears with them off, whatever it wears now.
    private static void HeightAreas(List<DesignEntry> designs)
    {
        for (int i = 0; i < designs.Count; i++)
        {
            designs[i].Sqm = 1000 + i;   // a figure of each design's own, so an area says whose it is
        }
        List<BuildingsLot> plan = UptownRealPlan();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        HeightRun off = HeightRunOf(plan, designs, false);
        double offMs = watch.Elapsed.TotalMilliseconds;
        watch.Restart();
        HeightRun on = HeightRunOf(plan, designs, true);
        double onMs = watch.Elapsed.TotalMilliseconds;
        int other = 0, wrong = 0, structures = 0;
        string first = string.Empty;
        foreach (KeyValuePair<string, MadeSpec> pair in off.Specs)
        {
            MadeSpec a = pair.Value, b = on.Specs[pair.Key];
            other += a.Design != b.Design ? 1 : 0;
            structures += a.Size == b.Size && a.Version == b.Version && a.Type == b.Type ? 0 : 1;
            int before = HeightArea(a, designs), now = HeightArea(b, designs);
            if (before != now)
            {
                wrong++;
                first = first.Length == 0 ? pair.Key + ": " + before + " before, " + now + " now" : first;
            }
        }
        Check(other > 100 && wrong == 0 && structures == 0, "heights: of the " + off.Specs.Count + " buildings " + other + " wear another look in their zone, and every one keeps the floor area and the structure "
            + "it has with the option off (" + wrong + " areas, " + structures + " structures changed" + (first.Length > 0 ? "; " + first : string.Empty) + ")");
        Console.WriteLine("heights (the pick's time): " + offMs.ToString("0", CultureInfo.InvariantCulture) + " ms with the zones off, " + onMs.ToString("0", CultureInfo.InvariantCulture) + " ms with them on");
        // A building of the first day changed in use is recorded with its look by name: the record carries its floor area, so the next load's is the same.
        var record = new FinishedBuilding { Lot = "uptown_1_08_0003", Size = "ba:buildingsize_c", Version = 2, Type = "ba:buildingtype_office", Design = designs[0].Name, Settled = true, Sqm = 3120 };
        var state = new LifeState();
        state.Finished.Add(record);
        state.Finished.Add(new FinishedBuilding { Lot = "uptown_1_08_0004", Size = "ba:buildingsize_c", Version = 2, Type = "ba:buildingtype_office", Design = designs[0].Name, Settled = true, Look = "corner_a" });
        LifeState back = LifeStore.Read(LifeStore.Write(state), out int _);
        FinishedBuilding kept = back != null ? back.On(record.Lot) : null, plain = back != null ? back.On("uptown_1_08_0004") : null;
        MadeSpec load = kept != null ? StandRules.Spec(plan[0], kept, 31, null) : null;
        record.Storeys = 4;   // extended since: its storeys are its floor area
        MadeSpec extended = StandRules.Spec(plan[0], record, 31, null);
        Check(kept != null && kept.Sqm == 3120 && kept.Look == null && kept.Over == null && plain != null && plain.Sqm == 0 && plain.Look == "corner_a" && load != null && load.DesignArea && load.Area == 3120
              && !extended.DesignArea && extended.Area == 0 && extended.Floors == 4,
            "heights: a first day's building changed in use keeps its floor area in the save and at the next load, one extended has its storeys', and a record without one reads as before");
        LifeState older = LifeStore.Read("v=1^f:uptown_1_08_0003|ba:buildingsize_c|2|ba:buildingtype_office||0|0|0|3|1||", out int _), odd = LifeStore.Read("v=1^f:uptown_1_08_0003|ba:buildingsize_c|2|t||0|0|0|3|1|||-9", out int _);
        Check(older != null && older.Finished.Count == 1 && older.Finished[0].Sqm == 0 && odd != null && odd.Finished[0].Sqm == 0, "heights: a record with no floor area of its own, or a bad one, has its design's");
    }

    // The floor area a declaration's record gets, as the engine gives it (NewBuildingsDirector): its own, its design's, or 0 for its size's times its storeys.
    private static int HeightArea(MadeSpec s, List<DesignEntry> designs)
    {
        if (!s.DesignArea || s.Lots == null || s.Lots.Length == 0)
        {
            return 0;
        }
        int d = NewBuildingsRules.Pick(designs, s.Size, s.Type, s.Design, s.Lots[0].Width, s.Lots[0].Depth, s.Id);
        return s.Area > 0 ? s.Area : d >= 0 ? designs[d].Sqm : 0;
    }

    // The fingerprint holds the picks the option off makes: the same plan, the same count of fillers, nothing below the cap changed (a sanity read of the print's size).
    private static bool HeightFingerprintOk(HeightRun run)
    {
        return run.Specs.Count > 400 && run.Fills.Count > 100;
    }

    // ---------------------------------------------------------------- the sources and the texts

    private static void HeightSources()
    {
        string settings = ModSource(@"Core\Settings.cs");
        Check(settings.Contains("public const string UptownHeightsId = \"uptown_heights\";") && settings.Contains("public static bool UptownHeights = true;")
              && settings.Contains("UptownHeights = Bool(modId, UptownHeightsId, UptownHeights);"), "heights sources: their option is on by default and read");
        Check(ModSource(@"Meta\FeatureCities.cs").Contains("new Line(\"uptown_heights\", CityScope.NewYork,") && ModSource(@"Meta\OptionsTree.cs").Contains("S(\"uptown_heights\").For(\"uptown_heights\").Main(\"uptown_heights\")"),
            "heights sources: New York's in the city table, their own section of the options");
        string guide = ModSource(@"Uptown\HeightGuide.cs");
        Check(guide.Contains("new ToggleOption(Settings.UptownHeightsId, \"reallife_uptown_heights_enabled\", true, on => Settings.UptownHeights = on)") && guide.Contains(".Owns(Settings.UptownHeightsId)")
              && guide.Contains(".Check(\"reallife_uptown_heights_test_check\", LifeDirector.TestHeights, \"Uptown check (heights)\")"),
            "heights sources: the feature's entry holds the option and its test, written whole");
        string frontage = ModSource(@"Uptown\LifeDirector.Frontage.cs"), stand = ModSource(@"Uptown\LifeDirector.Stand.cs");
        Check(frontage.Contains("Settings.UptownHeights") && frontage.Contains("SouthRules.Plan(designs, Fills, zones)") && frontage.Contains("designs, Fills, out _, true, zones)") && stand.Contains("out _, true, Settings.UptownHeights)"),
            "heights sources: the load's pick, the avenue's south row and a stand's pick all take the option");
        string links = ModSource(@"Wiring\Wiring.ConstructionLinks.cs"), bridges = ModSource(@"Construction\ConstructionBridges.cs");
        Check(links.Contains("ConstructionBridges.LotZone = LotZone;") && links.Contains("ConstructionBridges.LotZone = null;") && links.Contains("Settings.UptownHeights ? UptownLots.Get(lot) : null")
              && bridges.Contains("LotZone = null;"), "heights sources: the zone reaches the construction game through its one bridge, read with the option and cleared with the rest");
        string spaces = ModSource(@"Construction\ConstructionDirector.Spaces.cs"), projects = ModSource(@"Construction\ConstructionDirector.Projects.cs");
        Check(MethodText(spaces, "private static void KeepFitting(").Contains("KeepUnderZone(site.Id, into);") && projects.Contains("limit = HeightLimitOf(p);")
              && !ModSource(@"Construction\ConstructionDirector.Extend.cs").Contains("RedevelopRules.ExtensionRoom(b.Storeys, UptownStoreys())"),
            "heights sources: the designs a lot is offered, the plans' limit and an extension's room all read the block's zone");
    }

    private static void HeightTexts()
    {
        Dictionary<string, string>[] words = LanguageWords(out string[] codes);
        if (!LanguagesRead("heights texts", words, codes))
        {
            return;
        }
        var keys = new SortedSet<string>();
        foreach (string file in new[] { @"Uptown\HeightGuide.cs", @"Uptown\HeightRules.cs", @"Uptown\LifeText.cs", @"Construction\ConstructionApp.Land.cs", @"Construction\ConstructionApp.Redevelop.cs",
                     @"Construction\BuildMode.Window.cs", @"Construction\Live\ConstructionLive.Redevelop.cs", @"Construction\ConstructionDirector.City.cs" })
        {
            foreach (Match m in Regex.Matches(ModSource(file), "\"(reallife_(?:uptown_heights|bld_zone|bld_row_zone|bld_value_zone|bld_sheet_zone|bld_extend_zone|guide_uptown_heights|meta_title_uptown_heights)[a-z0-9_]*)\""))
            {
                keys.Add(m.Groups[1].Value);
            }
        }
        keys.Add("reallife_opt_sec_uptown_heights");
        keys.Add("reallife_opt_tip_uptown_heights");
        Check(keys.Count >= 14, "heights texts: their keys are found: " + keys.Count);
        int missing = 0, styled = 0;
        foreach (string key in keys)
        {
            if (!words[0].TryGetValue(key, out string value) || value.Length == 0)
            {
                missing++;
                Check(false, "heights texts: " + key + " is in en.json");
                continue;
            }
            if (value.Contains('!') || value.Contains((char)0x2014) || value.Contains((char)0x2013) || value.Contains(" - ") || value.Contains(';'))
            {
                styled++;
                Check(false, "heights texts: " + key + " has no exclamation mark, dash or semicolon in en");
            }
        }
        Check(missing == 0 && styled == 0, "heights texts: every key of the height zones is in en.json, in the style");
        Check(words[0].TryGetValue("reallife_opt_tip_uptown_heights", out string tip) && tip.Length <= 190 && tip.Split(' ').Length <= 32
              && words[0].TryGetValue("reallife_uptown_heights_test_done", out string done) && done.Length <= 240 && words[0].TryGetValue("reallife_uptown_heights_test_wrong", out string wrong) && wrong.Length <= 240,
            "heights texts: the option's tip is 190 characters and 32 words at most, the test's notices 240");
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RealLifeOverhaul.Amenities;
using RealLifeOverhaul.Leisure;
using RealLifeOverhaul.Schools;

// Shoot hoops and the people at the amenities (a player, 24 Nov 2026, "basketball courts or parks"), game-free: where a player may shoot from (in front of a
// hoop, within range, not under it), the points and the zone by range, the chance of a basket by the press and the range (and that no one range is best for every
// player), the mood and the result bands, the same line for the same throw, the hoops of the amenities' courts and Birchwood's court facing each other with the
// free-throw spot inside the court, the hours and squares of the people at the amenities and the nearest few chosen, and over the sources the kind, its option,
// the bridges (default: not busy, nothing joined), the activity's ball and frame, the wiring, and the texts. Run alone with --hoops.
internal static partial class Program
{
    private static void HoopsChecks()
    {
        HoopRuleChecks();
        HoopCourtChecks();
        CrowdRuleChecks();
        HoopSourceChecks();
        HoopTextChecks();
    }

    // ---------------------------------------------------------------- the rules

    private static void HoopRuleChecks()
    {
        // Where the player stands: the hoop at the origin facing +z; the player's offset from the rim.
        Check(HoopsRules.Stand(0f, 4.6f, 0f, 1f) == HoopStand.Ok && HoopsRules.Stand(0f, 2.0f, 0f, 1f) == HoopStand.Ok && HoopsRules.Stand(0f, 7.5f, 0f, 1f) == HoopStand.Ok,
            "hoops: in front of the hoop from 2 m to 7.5 m is a place to shoot from (4.6 m, 2.0 m and 7.5 m exactly)");
        Check(HoopsRules.Stand(0f, 1.99f, 0f, 1f) == HoopStand.TooClose && HoopsRules.Stand(0.5f, 0.5f, 0f, 1f) == HoopStand.TooClose && HoopsRules.Stand(0f, 0f, 0f, 1f) == HoopStand.TooClose,
            "hoops: under the board (under 2 m, or on the spot) is too close");
        Check(HoopsRules.Stand(0f, 7.51f, 0f, 1f) == HoopStand.TooFar && HoopsRules.Stand(0f, 40f, 0f, 1f) == HoopStand.TooFar, "hoops: beyond 7.5 m is too far");
        Check(HoopsRules.Stand(0f, -4.6f, 0f, 1f) == HoopStand.Behind && HoopsRules.Stand(4.6f, 0f, 0f, 1f) == HoopStand.Behind && HoopsRules.Stand(4.6f, 0.1f, 0f, 1f) == HoopStand.Behind,
            "hoops: behind the hoop or at its side is not in front of it");
        float edge = (float)Math.Acos(HoopsRules.FrontCos);   // the widest angle off the hoop's facing that still counts
        Check(HoopsRules.Stand((float)Math.Sin(edge - 0.01) * 4f, (float)Math.Cos(edge - 0.01) * 4f, 0f, 1f) == HoopStand.Ok
              && HoopsRules.Stand((float)Math.Sin(edge + 0.01) * 4f, (float)Math.Cos(edge + 0.01) * 4f, 0f, 1f) == HoopStand.Behind
              && HoopsRules.Stand(0f, 4f, 0f, 0f) == HoopStand.Behind, "hoops: the front is a cone of about 70 degrees each side, and a hoop with no front is none to shoot at");
        double sixty = 60.0 * Math.PI / 180.0, eighty = 80.0 * Math.PI / 180.0;
        Check(HoopsRules.Stand((float)Math.Sin(sixty) * 4f, (float)Math.Cos(sixty) * 4f, 0f, 1f) == HoopStand.Ok && HoopsRules.Stand((float)Math.Sin(eighty) * 4f, (float)Math.Cos(eighty) * 4f, 0f, 1f) == HoopStand.Behind
              && HoopsRules.FrontCos > 0.3f && HoopsRules.FrontCos < 0.4f, "hoops: 60 degrees off the hoop's way is still in front of it and 80 degrees is not");
        Check(HoopsRules.Stand(4f, 4f, 1f, 1f) == HoopStand.Ok && HoopsRules.Stand(-4f, -4f, -2f, -2f) == HoopStand.Ok, "hoops: the way a hoop faces need not be a unit vector, or turned north");

        // Points by range.
        Check(HoopsRules.Points(2f) == 1 && HoopsRules.Points(3.99f) == 1 && HoopsRules.Points(4f) == 2 && HoopsRules.Points(5.99f) == 2 && HoopsRules.Points(6f) == 3 && HoopsRules.Points(7.5f) == 3,
            "hoops: a basket scores 1 under 4 m, 2 under 6 m and 3 from farther");
        Check(HoopsRules.MostPoints == HoopsRules.Throws * HoopsRules.Points(HoopsRules.FarthestStand) && HoopsRules.Throws == 10, "hoops: ten throws and thirty points at the most");

        // The meter's zone narrows with the range and widens after a run of baskets, never past its bounds.
        bool narrower = true;
        for (float d = 2f; d < 7.5f; d += 0.5f)
        {
            narrower &= HoopsRules.ZoneWidth(d + 0.5f, 0) <= HoopsRules.ZoneWidth(d, 0);
        }
        float w2 = HoopsRules.ZoneWidth(2f, 0), w75 = HoopsRules.ZoneWidth(7.5f, 0);
        Check(narrower && w2 <= 0.40f && w75 >= 0.16f && w2 > w75 && HoopsRules.ZoneWidth(5f, 3) > HoopsRules.ZoneWidth(5f, 2) && HoopsRules.ZoneWidth(5f, HoopsRules.StreakBonusAt - 1) == HoopsRules.ZoneWidth(5f, 0)
              && HoopsRules.ZoneWidth(0f, 9) <= 0.40f && HoopsRules.ZoneWidth(100f, 0) >= 0.16f, "hoops: the green narrows with every metre of range, widens after three baskets in a row and stays between 16 and 40 percent of the bar");
        Check(Math.Abs(HoopsRules.SweetWidth(0.30f) - 0.09f) < 0.0001f, "hoops: the sweet middle is a third of the green (0.3 of it)");

        // The chance of a basket: better the better the press, worse the farther, always between 3 and 95 percent.
        bool ordered = true, falling = true, bounded = true;
        for (float d = 2f; d <= 7.5f; d += 0.25f)
        {
            ordered &= HoopsRules.MakeChance(2, d) > HoopsRules.MakeChance(1, d) && HoopsRules.MakeChance(1, d) > HoopsRules.MakeChance(0, d);
            for (int q = 0; q <= 2; q++)
            {
                falling &= HoopsRules.MakeChance(q, d + 0.25f) <= HoopsRules.MakeChance(q, d);
                float c = HoopsRules.MakeChance(q, d);
                bounded &= c >= 0.03f && c <= 0.95f;
            }
        }
        Check(ordered && falling && bounded, "hoops: a sweet press beats a green one beats a miss at every range, and the chance only falls with range, within 3 and 95 percent");
        Check(HoopsRules.Makes(2, 4f, 0.0f) && !HoopsRules.Makes(2, 4f, 0.999f) && HoopsRules.Makes(2, 4f, HoopsRules.MakeChance(2, 4f) - 0.001f) && !HoopsRules.Makes(2, 4f, HoopsRules.MakeChance(2, 4f)),
            "hoops: a roll under the chance goes in and one at it or over does not");

        // No range is best for every player: a player who always finds the sweet spot does best from far, one who finds only the green from mid-range, and
        // one who presses at random from mid-range too, and never from under the basket.
        float[] ranges = { 3f, 5f, 7f };
        double[] sweet = new double[3], green = new double[3], random = new double[3];
        for (int i = 0; i < 3; i++)
        {
            float w = HoopsRules.ZoneWidth(ranges[i], 0);
            int points = HoopsRules.Points(ranges[i]);
            sweet[i] = points * HoopsRules.MakeChance(2, ranges[i]);
            green[i] = points * HoopsRules.MakeChance(1, ranges[i]);
            random[i] = points * (0.3 * w * HoopsRules.MakeChance(2, ranges[i]) + 0.7 * w * HoopsRules.MakeChance(1, ranges[i]) + (1 - w) * HoopsRules.MakeChance(0, ranges[i]));
        }
        Check(sweet[2] > sweet[1] && sweet[1] > sweet[0], "hoops: a player who always finds the sweet spot scores most from far (" + sweet[2].ToString("F2") + ", " + sweet[1].ToString("F2") + ", " + sweet[0].ToString("F2") + ")");
        Check(green[1] > green[0] && green[1] > green[2], "hoops: one who finds only the green scores most from mid-range (" + green[1].ToString("F2") + ")");
        Check(random[1] > random[0] && random[1] > random[2], "hoops: one who presses at random scores most from mid-range, not under the basket and not from far (" + random[1].ToString("F2") + ")");

        // The ball's flight takes longer and rises higher the farther it goes.
        Check(HoopsRules.Flight(2f) < HoopsRules.Flight(7.5f) && HoopsRules.Arch(2f) < HoopsRules.Arch(7.5f) && HoopsRules.Flight(2f) >= HoopsRules.FlightMin && HoopsRules.Flight(7.5f) < 1.3f
              && HoopsRules.Arch(7.5f) < 2.2f, "hoops: the flight is 0.85 to 1.2 s and the arch 1.2 to 1.9 m from the nearest to the farthest stand");

        // Mood and the result card's bands.
        Check(HoopsRules.Mood(0) == 0 && HoopsRules.Mood(2) == 0 && HoopsRules.Mood(3) == 1 && HoopsRules.Mood(6) == 1 && HoopsRules.Mood(7) == 2 && HoopsRules.Mood(10) == 2,
            "hoops: three baskets lift the mood, seven lift it a lot, fewer not at all");
        Check(HoopsRules.Band(0) == 0 && HoopsRules.Band(1) == 1 && HoopsRules.Band(2) == 1 && HoopsRules.Band(3) == 2 && HoopsRules.Band(5) == 2 && HoopsRules.Band(6) == 3 && HoopsRules.Band(8) == 3
              && HoopsRules.Band(9) == 4 && HoopsRules.Band(10) == 4 && HoopsRules.ResultBands == 5, "hoops: the result card has five bands, none, a few, fair, good and great, at 0, 1, 3, 6 and 9 baskets");
        Check(Math.Abs(HoopsRules.EnergyForGame() - 4f) < 0.001f, "hoops: a whole game costs four points of energy");

        // The same throw of the same game says the same line (a seeded pick that moves nobody else's), and every variant is reached.
        bool same = true, inRange = true;
        var seen = new HashSet<int>();
        var gamesSeen = new HashSet<int>();
        for (int game = 0; game < 6; game++)
        {
            for (int t = 1; t <= HoopsRules.Throws; t++)
            {
                int a = HoopsRules.Pick(HoopsRules.ThrowVariants, t, game, 1), b = HoopsRules.Pick(HoopsRules.ThrowVariants, t, game, 1);
                same &= a == b;
                inRange &= a >= 0 && a < HoopsRules.ThrowVariants;
                seen.Add(a);
                gamesSeen.Add(HoopsRules.Pick(HoopsRules.ThrowVariants, 3, game, 1));
            }
        }
        Check(same && inRange && seen.Count == HoopsRules.ThrowVariants && gamesSeen.Count >= 2 && HoopsRules.Pick(1, 5, 5, 5) == 0 && HoopsRules.Pick(0, 5, 5, 5) == 0,
            "hoops: a throw's line is the same each time it is asked and all " + HoopsRules.ThrowVariants + " lines of an outcome are said over a few games, one line is always the first");
        Check(Enumerable.Range(0, 20).Select(g => HoopsRules.Pick(HoopsRules.ThrowVariants, 4, g, 1)).Distinct().Count() > 1
              && Enumerable.Range(0, 20).Select(g => HoopsRules.Pick(HoopsRules.ThrowVariants, 4, g, 1) == HoopsRules.Pick(HoopsRules.ThrowVariants, 4, g, 2) ? 1 : 0).Sum() < 20,
            "hoops: the line varies from game to game and a made throw's line is not tied to a missed one's");

        // A whole game on fixed rolls: every press in the sweet spot and every roll 0.5 goes in all ten from 5 m (the chance is 0.85 and over), for twenty points.
        int made = 0, score = 0;
        for (int t = 0; t < HoopsRules.Throws; t++)
        {
            if (HoopsRules.Makes(2, 5f, 0.5f))
            {
                made++;
                score += HoopsRules.Points(5f);
            }
        }
        int madeFar = 0;
        for (int t = 0; t < HoopsRules.Throws; t++)
        {
            madeFar += HoopsRules.Makes(0, 7.5f, 0.5f) ? 1 : 0;
        }
        Check(made == 10 && score == 20 && madeFar == 0 && HoopsRules.Band(made) == 4 && HoopsRules.Mood(made) == 2 && HoopsRules.Band(madeFar) == 0,
            "hoops: ten sweet presses from 5 m are ten baskets and twenty points, a great game; ten wild ones from 7.5 m on the same rolls none");
        Check(HoopsRules.Flat(3f, 4f) == 5f && HoopsRules.TestStand > HoopsRules.NearestStand && HoopsRules.TestStand < HoopsRules.FarthestStand && HoopsRules.Points(HoopsRules.TestStand) == 2
              && HoopsRules.Stand(0f, HoopsRules.TestStand, 0f, 1f) == HoopStand.Ok && HoopsRules.OfferedWithin == HoopsRules.FarthestStand,
            "hoops: the test button's spot, 4.6 m in front, is a place to shoot from, a two-point one, and what is offered is what may start");
    }

    // ---------------------------------------------------------------- the courts' hoops

    private static void HoopCourtChecks()
    {
        // The amenities' courts: each hoop faces the other, and the free-throw spot the test button uses lies on the court between them.
        List<AmenityPlot> courts = AmenityRules.Plots.Where(p => p.Kind == AmenityKind.Court).ToList();
        int hoopsTotal = 0;
        bool face = true, spotOn = true, standOk = true;
        foreach (AmenityPlot plot in courts)
        {
            List<AmenityPiece> hoops = plot.Pieces.Where(p => p.Kind == AmenityPieceKind.Hoop).ToList();
            hoopsTotal += hoops.Count;
            for (int i = 0; i < hoops.Count && hoops.Count == 2; i++)
            {
                AmenityPiece h = hoops[i], other = hoops[1 - i];
                double yaw = h.Yaw * Math.PI / 180.0;
                float fx = (float)Math.Sin(yaw), fz = (float)Math.Cos(yaw);
                face &= fx * (other.X - h.X) + fz * (other.Z - h.Z) > 0f;
                float sx = h.X + fx * HoopsRules.TestStand, sz = h.Z + fz * HoopsRules.TestStand;
                spotOn &= Math.Abs(sx - (h.X + other.X) * 0.5f) < AmenityRules.CourtWidth * 0.5f && sz > Math.Min(h.Z, other.Z) && sz < Math.Max(h.Z, other.Z);
                standOk &= HoopsRules.Stand(sx - h.X, sz - h.Z, fx, fz) == HoopStand.Ok;
            }
        }
        Check(courts.Count == 4 && hoopsTotal == 8, "hoops: four courts on the open runs have two hoops each: " + courts.Count + " courts, " + hoopsTotal + " hoops");
        Check(face && spotOn && standOk, "hoops: at each court the two hoops face each other, and 4.6 m in front of either is on the court and a place to shoot from");

        // Birchwood's court as the campus lays it: the same.
        var pieces = new List<CampusPiece>();
        var runs = new List<CampusFence>();
        SchoolGrounds.Pieces(pieces, runs);
        List<CampusPiece> hs = pieces.Where(p => p.Kind == CampusPieceKind.Hoop).ToList();
        bool campusFace = hs.Count == 2, campusSpot = hs.Count == 2;
        for (int i = 0; i < hs.Count && hs.Count == 2; i++)
        {
            CampusPiece h = hs[i], other = hs[1 - i];
            double yaw = h.Yaw * Math.PI / 180.0;
            float fx = (float)Math.Sin(yaw), fz = (float)Math.Cos(yaw);
            campusFace &= fx * (other.X - h.X) + fz * (other.Z - h.Z) > 0f;
            float sx = h.X + fx * HoopsRules.TestStand, sz = h.Z + fz * HoopsRules.TestStand;
            campusSpot &= Math.Abs(sx - h.X) < SchoolGrounds.CourtWidth * 0.5f && sz > Math.Min(h.Z, other.Z) && sz < Math.Max(h.Z, other.Z)
                          && HoopsRules.Stand(sx - h.X, sz - h.Z, fx, fz) == HoopStand.Ok;
        }
        Check(hs.Count == 2 && campusFace && campusSpot, "hoops: Birchwood's court has two hoops facing each other and 4.6 m in front of either is on the court and a place to shoot from");
        Check(AmenityRules.CountOf(AmenityKind.Court) + 1 == 5, "hoops: five courts in the city in all, four on the open runs and Birchwood's");
    }

    // ---------------------------------------------------------------- the people at the amenities

    private static void CrowdRuleChecks()
    {
        IReadOnlyList<CrowdSquare> squares = AmenityCrowds.Squares;
        Check(squares.Count == 12 && squares.Count <= 31, "crowds: twelve squares have people (three plazas, four courts, five pocket greens), few enough for a mask: " + squares.Count);
        Check(squares.Count(s => s.Name.EndsWith(" plaza", StringComparison.Ordinal)) == 3 && squares.Count(s => s.Name.EndsWith(" court", StringComparison.Ordinal)) == 4
              && squares.Count(s => s.Name.EndsWith(" seat", StringComparison.Ordinal)) == 5 && squares.Select(s => s.Name).Distinct().Count() == squares.Count, "crowds: three plazas, four courts, five seats, each named once");
        bool inside = true, anchored = true, sized = true;
        foreach (CrowdSquare s in squares)
        {
            AmenityPlot plot = AmenityRules.Plots[s.Plot];
            inside &= s.X - s.Width * 0.5f >= plot.X0 && s.X + s.Width * 0.5f <= plot.X1 && s.Z - s.Depth * 0.5f >= plot.Z0 && s.Z + s.Depth * 0.5f <= plot.Z1;
            anchored &= s.Anchors.Length >= 1 && s.Anchors.All(a => plot.Pieces.Contains(a));
            sized &= s.Width >= 3f && s.Depth >= 3f && s.Width <= 22f && s.Depth <= 22f;
        }
        Check(inside && anchored && sized, "crowds: every square lies inside its plot, is made of that plot's own pieces and is between 3 and 22 m a side");
        // A court's people stand between the hoops, clear of each; a seat's between the two benches.
        CrowdSquare court = squares.First(s => s.Name.EndsWith(" court", StringComparison.Ordinal));
        List<AmenityPiece> ch = court.Anchors.Where(a => a.Kind == AmenityPieceKind.Hoop).ToList();
        Check(ch.Count == 2 && Math.Abs(court.X - ch[0].X) < 0.01f && Math.Abs(court.Z - (ch[0].Z + ch[1].Z) * 0.5f) < 0.01f && court.Depth > 4f
              && court.Depth <= Math.Abs(ch[0].Z - ch[1].Z) - 2f * (AmenityCrowds.CourtClear - 0.01f) && court.Width < AmenityRules.CourtWidth && court.Anchors.Length == 4,
            "crowds: the court's people stand between its hoops, clear of them and of the fence, and it needs the two hoops and both half courts");
        CrowdSquare seat = squares.First(s => s.Name.EndsWith(" seat", StringComparison.Ordinal));
        Check(seat.Anchors.Length == 2 && seat.Anchors.All(a => a.Kind == AmenityPieceKind.Bench) && Math.Abs(seat.X - seat.Anchors.Average(a => a.X)) < 0.01f, "crowds: a seat's people stand between its two benches");

        // The hours: from 16:00 on a school day and 9:00 at the weekend, to 21:00.
        Check(!AmenityCrowds.Open(1, 15) && AmenityCrowds.Open(1, 16) && AmenityCrowds.Open(1, 20) && !AmenityCrowds.Open(1, 21) && !AmenityCrowds.Open(3, 9) && !AmenityCrowds.Open(5, 12),
            "crowds: on a school day (day 1 a Monday) people come at 16:00 and are gone at 21:00, not in the morning");
        Check(!AmenityCrowds.Open(6, 8) && AmenityCrowds.Open(6, 9) && AmenityCrowds.Open(6, 14) && AmenityCrowds.Open(7, 9) && AmenityCrowds.Open(7, 20) && !AmenityCrowds.Open(7, 21) && !AmenityCrowds.Open(8, 9)
              && AmenityCrowds.Open(8, 16) && AmenityCrowds.Open(13, 10) && AmenityCrowds.Open(14, 10),
            "crowds: on Saturday and Sunday people come at 9:00 (and not on the Monday after), from week to week");
        Check(AmenityCrowds.Open(0, 17) && AmenityCrowds.Open(0, 9) && AmenityCrowds.Open(-1, 10) && !AmenityCrowds.Open(-2, 10) && AmenityCrowds.Open(-2, 17),
            "crowds: days before the first are still days of the week (day 0 a Sunday, day -1 a Saturday, day -2 a Friday)");

        // Which squares have people: nothing when closed, the nearest first, at most four, only near, only while the pieces stand.
        Func<AmenityPiece, bool> all = p => true;
        Check(AmenityCrowds.Choose(false, court.X, court.Z, all) == 0, "crowds: with the hours closed no square has people");
        int near = AmenityCrowds.Choose(true, court.X, court.Z, all);
        int courtBit = 1 << squares.ToList().IndexOf(court);
        int within = squares.Count(s => (s.X - court.X) * (s.X - court.X) + (s.Z - court.Z) * (s.Z - court.Z) < AmenityCrowds.Near * AmenityCrowds.Near);
        Check((near & courtBit) != 0 && BitCount(near) == Math.Min(AmenityCrowds.ZonesMost, within) && within >= 2,
            "crowds: standing at a court, that court has people and so have the nearest of the others, four squares at most (" + BitCount(near) + " of " + within + " within 220 m)");
        Check(AmenityCrowds.Choose(true, 100000f, 100000f, all) == 0 && AmenityCrowds.Choose(true, court.X + AmenityCrowds.Near + 1f, court.Z, p => squares.Any(s => s == court && s.Anchors.Contains(p))) == 0
              && AmenityCrowds.Choose(true, court.X + AmenityCrowds.Near - 1f, court.Z, p => squares.Any(s => s == court && s.Anchors.Contains(p))) == courtBit,
            "crowds: only squares within 220 m of the player have people");
        AmenityPiece hoop = court.Anchors.First(a => a.Kind == AmenityPieceKind.Hoop);
        int gone = AmenityCrowds.Choose(true, court.X, court.Z, p => !ReferenceEquals(p, hoop));
        Check((gone & courtBit) == 0 && AmenityCrowds.Stands(court, all) && !AmenityCrowds.Stands(court, p => !ReferenceEquals(p, hoop)) && AmenityCrowds.Choose(true, court.X, court.Z, p => false) == 0,
            "crowds: a court with one hoop given way has no people, and with nothing standing none has");
        Check(within < 4 || BitCount(near) == 4, "crowds: four squares have people at once when four are near");
        Check(AmenityCrowds.Choose(true, court.X, court.Z, all) == near && AmenityCrowds.ZonesMost == 4 && AmenityCrowds.Near == 220f, "crowds: the same player in the same place gets the same squares twice");

        // The game's zone puts a person only where its pedestrian mesh lies within 2 m of a point of the zone (decompiled AiSpawnerZone.GetPosition), and the mesh the mod grew held
        // no amenity ground: every square needs ground of its own over all of its bounds, inside its plot (the walkers' ground never reaches a plot's neighbours), 2 m or less
        // from any point the zone may pick.
        bool covered = true, within2 = true;
        foreach (CrowdSquare s in squares)
        {
            AmenityCrowds.Ground(s, out float gx0, out float gz0, out float gx1, out float gz1);
            AmenityPlot plot = AmenityRules.Plots[s.Plot];
            covered &= gx0 <= s.X - s.Width * 0.5f && gx1 >= s.X + s.Width * 0.5f && gz0 <= s.Z - s.Depth * 0.5f && gz1 >= s.Z + s.Depth * 0.5f;
            within2 &= gx0 >= plot.X0 - AmenityCrowds.GroundMargin && gx1 <= plot.X1 + AmenityCrowds.GroundMargin && gz0 >= plot.Z0 - AmenityCrowds.GroundMargin && gz1 <= plot.Z1 + AmenityCrowds.GroundMargin
                       && AmenityCrowds.GroundMargin < 2f;
        }
        Check(covered && within2, "crowds: every square has pedestrians' walking ground over all of its bounds and stays inside its plot (the game's zone finds people only within 2 m of that mesh)");
    }

    private static int BitCount(int v)
    {
        int n = 0;
        for (; v != 0; v &= v - 1)
        {
            n++;
        }
        return n;
    }

    // The Guide says Shoot hoops stays off while a school match is on the court. Where the campus has the one public answer (SchoolsDirector.FixtureAtCourt(x, z), the campus
    // branch's), Connect must join it to LeisureBridges.CourtBusy and Disconnect must let it go; where it has not, nothing is joined, so the bridge answers not busy. A merge that
    // brings the fixtures and forgets the join fails here.
    private static bool CourtBusyJoined(string links)
    {
        string dir = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts\Schools"));
        bool fixtures = System.IO.Directory.Exists(dir) && System.IO.Directory.GetFiles(dir, "*.cs").Any(f => System.IO.File.ReadAllText(f).Contains("public static bool FixtureAtCourt(float x, float z)"));
        if (!fixtures)
        {
            return !links.Contains("LeisureBridges.CourtBusy =");
        }
        return links.Contains("LeisureBridges.CourtBusy = SchoolsDirector.FixtureAtCourt;") && links.Contains("LeisureBridges.Reset();");
    }

    // ---------------------------------------------------------------- the sources

    private static void HoopSourceChecks()
    {
        string api = ModSource(@"Leisure\LeisureApi.cs"), director = ModSource(@"Leisure\LeisureDirector.cs"), offer = ModSource(@"Leisure\LeisureDirector.Offer.cs");
        string hoops = ModSource(@"Leisure\Activities\Hoops.cs"), bridges = ModSource(@"Leisure\LeisureBridges.cs"), props = ModSource(@"Leisure\LeisureProps.cs"), tests = ModSource(@"Leisure\LeisureDirector.Tests.cs");
        Check(api.Contains("Hoops = 17") && api.Contains("case LeisureKind.Hoops: return \"hoops\";") && director.Contains("case LeisureKind.Hoops: return Settings.LeisureHoops;")
              && director.Contains("case LeisureKind.Hoops: activity = new Hoops(); break;") && director.Contains("|| activity.Kind == LeisureKind.Hoops;"),
            "hoops sources: the kind is saved as 'hoops', gated by its option, started by the director and its best score kept");
        Check(offer.Contains("Settings.LeisureHoops && _stoodStill && Hoops.Nearest(position, _hoops, out CourtHoop hoop, out _)") && offer.Contains("!LeisureBridges.Busy(hoop.Rim)")
              && offer.Contains("SetOffer(LeisureKind.Hoops, hoop.Rim, \"hoops\");") && offer.Contains("case LeisureKind.Hoops: _offerText = JobText.T(\"reallife_leisure_offer_hoops\", \"throws\""),
            "hoops sources: the offer is made to a player standing still in front of a hoop whose court is not busy, by the very choice the start makes");
        string begin = MethodText(hoops, "public override bool Begin(float now, out string refusalKey)");
        Check(begin.Contains("Nearest(Ctx.Position, _near, out _hoop, out refusalKey)") && begin.Contains("LeisureBridges.Busy(_hoop.Rim)") && begin.Contains("reallife_leisure_hoops_busy")
              && begin.Contains("ClipLibrary.Has(ThrowClip)") && begin.Contains("LeisureProps.Has(BallProp)") && begin.Contains("Ctx.Body.Hold();") && begin.Contains("Ctx.Body.Face(_hoop.Rim);")
              && begin.Contains("Leash = LeisureReach.StandingLeash;") && begin.IndexOf("Ctx.Props.Take(BallProp)", StringComparison.Ordinal) < begin.IndexOf("Ctx.Body.Hold();", StringComparison.Ordinal),
            "hoops sources: a game starts only at a hoop in range with the clip and the ball, never on a court that is busy, and the ball is taken before the body is held");
        Check(hoops.Contains("ThrowClip = \"throw_ball\"") && hoops.Contains("BallProp = \"basketball\"") && hoops.Contains("Ctx.Body.PlayBare(ThrowClip") && hoops.Contains("clip.Mark(\"release\", 0.8f)")
              && hoops.Contains("Ctx.Props.Return(_ball);") && hoops.Contains("_ball.gameObject.SetActive(true);   // Return skips"), "hoops sources: the throw is the mod's throw_ball clip, the ball released at its mark and given back to the props on every way out");
        foreach (string name in new[] { "public override void Frame(float now, float delta)", "private void Carry(float seconds)", "private void Fly(float now)", "private void Drop(float now, float delta)" })
        {
            string text = MethodText(hoops, name);
            Check(text.Length > 40 && !text.Contains("T(\"") && !text.Contains(".ToString(") && !text.Contains("new List") && !text.Contains("new string") && !text.Contains("string.") && !text.Contains("Find")
                  && !text.Contains("GetComponent") && !text.Contains("Instantiate"), "hoops sources: " + name + " allocates and searches nothing");
        }
        string conclude = MethodText(hoops, "private void Conclude(float now)");
        Check(conclude.Contains("HoopsRules.Mood(_made)") && conclude.Contains("LeisureState.BestOf(\"hoops\")") && conclude.Contains("Score = _score;") && conclude.Contains("Ctx.Body.Rest(0.3f);"),
            "hoops sources: the game ends with the mood by baskets, the score recorded by the director against the best kept, the body at rest");
        Check(hoops.Contains("LeisureMoney.Tire(HoopsRules.EnergyPerThrow);") && !hoops.Contains("LeisureMoney.Charge") && !hoops.Contains("LeisureMoney.Give"), "hoops sources: a throw tires the player a little and costs nothing else, no money moves");
        Check(bridges.Contains("public static Func<float, float, bool> CourtBusy;") && bridges.Contains("Func<float, float, bool> ask = CourtBusy;")
              && Regex.IsMatch(MethodText(bridges, "internal static bool Busy(Vector3 rim)"), @"if \(ask == null\)\s*\{\s*return false;") && bridges.Contains("public static Func<Vector3, float, List<CourtHoop>, int> HoopsNear;") && bridges.Contains("CourtBusy = null;"),
            "hoops sources: 'this court is busy now' is a bridge answering not busy until it is joined, and nothing is offered until a source of hoops is joined");
        string links = ModSource(@"Wiring\Wiring.CourtLinks.cs"), wiring = ModSource(@"Wiring\Wiring.cs");
        Check(links.Contains("LeisureBridges.HoopsNear = HoopsNear;") && links.Contains("AmenityDirector.StandingHoops(Rims, Faces);") && links.Contains("SchoolsDirector.StandingHoops(Rims, Faces);")
              && links.Contains("LeisureBridges.Reset();") && CourtBusyJoined(links) && wiring.Contains("CourtLinks.Connect") && wiring.Contains("CourtLinks.Disconnect"),
            "hoops sources: the courts' hoops are those of the amenities and Birchwood's, wired in and out, and the busy bridge is joined to the school fixtures the moment they exist (left alone until then)");
        string schools = ModSource(@"Schools\SchoolsDirector.Court.cs"), game = ModSource(@"Amenities\AmenityGame.cs"), crowds = ModSource(@"Amenities\AmenityDirector.Crowds.cs");
        Check(schools.Contains("!Settings.Schools") && schools.Contains("director._campusStood") && schools.Contains("piece.TransformPoint(0f, SchoolGrounds.NetTop, SchoolGrounds.NetOut)")
              && game.Contains("t.TransformPoint(0f, RimUp, RimOut)") && game.Contains("s.Gone || s.Go == null || s.Piece.Kind != AmenityPieceKind.Hoop") && crowds.Contains("Settings.UptownAmenities ? AmenityGame.Hoops(rims, facings) : 0"),
            "hoops sources: a hoop is offered only while it stands (a court's given way with its land, the schools off, the campus not stood), its rim read from the game's own prefab");
        string campusGame = ModSource(@"Schools\SchoolsGame.cs"), standing = MethodText(schools, "public static int StandingHoops(List<Vector3> rims, List<Vector3> facings)");
        Check(schools.Contains("HoopName = SchoolsGame.RootName + \" \" + CampusPieceKind.Hoop;") && campusGame.Contains("internal const string RootName") && campusGame.Contains("GamePieces.Stand(template, parent, RootName + \" \" + p.Kind,")
              && MethodText(schools, "private void ReadHoops()").Contains("piece.name == HoopName") && !standing.Contains(".name") && standing.Contains("director.ReadHoops();") && standing.Contains("ReferenceEquals(director._hoopsOf, director._pieceRoot)"),
            "hoops sources: Birchwood's hoops are found by the campus's own piece name (its root's name and the kind), once for each campus that stands, never by reading a name on a second's look");
        Check(game.Contains("RimUp = 1.30f, RimOut = 0.54f") && ModSource(@"Schools\SchoolGrounds.cs").Contains("NetTop = 1.30f") && ModSource(@"Schools\SchoolGrounds.cs").Contains("NetOut = 0.54f"), "hoops sources: the amenities' rim is where the campus hangs its net");
        Check(props.Contains("case \"basketball\":") && props.Contains("Pivot: the middle of the ball") && System.IO.File.Exists(System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory,
                  @"..\..\..\..\..\PropAssets\models\basketball\basketball.glb"))), "hoops sources: the ball has its model in the second bundle and a plain stand-in of the same size");
        string sets = System.IO.File.ReadAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\PropAssets\contents\reallife_props_2.json")));
        Check(Regex.IsMatch(sets, "\"id\": \"basketball\"") && !System.IO.File.ReadAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\PropAssets\contents\reallife_props.json"))).Contains("\"id\": \"basketball\""),
            "hoops sources: the basketball is in the second bundle's contents list and not in the first's");
        string settings = ModSource(@"Core\Settings.cs"), mod = ModSource(@"Core\RealLifeOverhaulMod.cs");
        Check(settings.Contains("public const string LeisureHoopsId = \"leisure_hoops\";") && settings.Contains("public static bool LeisureHoops = true;")
              && settings.Contains("LeisureHoops = Bool(modId, LeisureHoopsId, LeisureHoops);") && mod.Contains("AddToggle(Settings.LeisureHoopsId, \"reallife_leisure_opt_hoops\"")
              && mod.Contains("\"reallife_leisure_test_hoops\", () => Leisure.LeisureDirector.Instance?.TestHoops()") && ModSource(@"Meta\OptionsTree.cs").Contains("\"leisure_fishing\", \"leisure_hoops\""),
            "hoops sources: the option is on by default, read, on the options page beside fishing, and its test button is there");
        Check(tests.Contains("public void TestHoops()") && tests.Contains("Hoops.Nearest(position, _hoops, out _, out _)") && tests.Contains("HoopsRules.TestStand") && tests.Contains("reallife_leisure_records_hoops"),
            "hoops sources: the test takes the player to the free-throw spot of the nearest hoop and the records card lists the best score");
        // The people: the director's second is one number compared; zones are made on a change only, behind the option.
        string look = MethodText(crowds, "private void Crowds()");
        Check(look.Contains("Settings.UptownAmenities") && look.Contains("if (key == _crowdKey)") && look.Contains("DropCrowds();") && look.Contains("AmenityCrowdGame.PlayerOutside(out float x, out float z)")
              && MethodText(ModSource(@"Amenities\AmenityDirector.cs"), "private void Update()").Contains("Crowds();") && ModSource(@"Amenities\AmenityDirector.cs").Contains("DropCrowds();")
              && ModSource(@"Amenities\AmenityCrowdGame.cs").Contains("PeopleGame.Zone(") && ModSource(@"Amenities\AmenityCrowdGame.cs").Contains("PeopleGame.Unzone(ref zone);"), "crowds sources: once a second the squares are chosen, the zones made afresh only when they change, all taken away with the option off and when the city goes");
        Check(!ModSource(@"Amenities\AmenityCrowds.cs").Contains("UnityEngine") && !crowds.Contains("GoingPublic") && !crowds.Contains("modData"), "crowds sources: the rules know no game, nothing is saved or sent");
        string npcPlan = MethodText(ModSource(@"Uptown\LayoutPlans.cs"), "public static GroundPlan NpcGround()"), playerPlan = MethodText(ModSource(@"Uptown\LayoutPlans.cs"), "public static GroundPlan PlayerGround()");
        string crowdGame = ModSource(@"Amenities\AmenityCrowdGame.cs"), amenityDirector = ModSource(@"Amenities\AmenityDirector.cs");
        string groundOf = MethodText(crowds, "public static void CrowdGround(List<GroundBox> into)");
        Check(npcPlan.Contains("CrowdGround?.Invoke(plan.Boxes);") && !playerPlan.Contains("CrowdGround") && amenityDirector.Contains("LayoutPlans.CrowdGround = CrowdGround;")
              && groundOf.Contains("Settings.UptownAmenities") && groundOf.Contains("AmenityCrowds.Stands(squares[i], AmenityGame.Stands)") && groundOf.Contains("AmenityCrowds.Ground(squares[i]"),
            "crowds sources: the squares of the pieces that stand are walking ground of the pedestrians' plan (option on only), and the player's plan is not changed by them");
        string crowdZone = MethodText(crowdGame, "public static StationaryAiSpawner Crowd(CrowdSquare square, out string why)");
        Check(crowdZone.Contains("NavMesh.SamplePosition(") && crowdZone.Contains("2f, NavMeshHelper.NpcNavMeshFilter") && crowdZone.IndexOf("NavMesh.SamplePosition(", StringComparison.Ordinal) < crowdZone.IndexOf("PeopleGame.Zone(", StringComparison.Ordinal),
            "crowds sources: a zone is made only where the game's pedestrian mesh lies within 2 m of the square, the reason said in the log otherwise");
        Check(Regex.IsMatch(MethodText(amenityDirector, "private void Update()"), @"enabled = AmenityGame\.Standing > 0;[^}]*\{\s*DropCrowds\(\);") && crowds.Contains("_saidNoPeople"),
            "crowds sources: the last piece going lets the zones go too, and a square without people is said once");
        string hoopTick = MethodText(hoops, "public override void Tick(float now)");
        Check(hoopTick.Contains("!HoopStands()") && hoopTick.Contains("Finish(false)") && hoopTick.Contains("Conclude(now)") && MethodText(hoops, "private bool HoopStands()").Contains("LeisureBridges.Hoops(_hoop.Rim"),
            "hoops sources: a game under way ends when the hoop it began at is no longer standing, with what was thrown");
        Check(Regex.IsMatch(director, @"PhotoMode\.Active\s*\|\|\s*UiOpen\(\) \|\| PoliceAttention\.IsBusy\)\s*\{\s*SetOffer\(LeisureKind\.None"),
            "hoops sources: no activity is offered while the police have business with the player (the press would answer not now)");
    }

    // ---------------------------------------------------------------- the texts

    private static void HoopTextChecks()
    {
        Dictionary<string, string>[] words = LanguageWords(out string[] codes);
        if (!LanguagesRead("hoops texts", words, codes))
        {
            return;
        }
        string hoops = ModSource(@"Leisure\Activities\Hoops.cs") + ModSource(@"Leisure\LeisureDirector.Offer.cs") + ModSource(@"Leisure\LeisureDirector.Tests.cs") + ModSource(@"Core\RealLifeOverhaulMod.cs")
                       + ModSource(@"Amenities\AmenityText.cs") + ModSource(@"Amenities\AmenityGuide.cs");
        Func<string, bool> mine = k => k.StartsWith("reallife_leisure_hoops_", StringComparison.Ordinal) || k.StartsWith("reallife_uptown_amenities_crowd_", StringComparison.Ordinal)
                                       || k == "reallife_leisure_opt_hoops" || k == "reallife_leisure_offer_hoops" || k == "reallife_leisure_test_hoops" || k == "reallife_leisure_records_hoops";
        var inSource = new SortedSet<string>(Regex.Matches(hoops, "\"(reallife_[a-z0-9_]*(?:hoops|crowd)[a-z0-9_]*)\"").Cast<Match>().Select(m => m.Groups[1].Value).Where(mine));
        var inEn = new SortedSet<string>(words[0].Keys.Where(mine));
        Check(inSource.Count >= 40 && inSource.All(inEn.Contains), "hoops texts: every key the sources write is in en.json (" + inSource.Count + "): " + string.Join(", ", inSource.Where(k => !inEn.Contains(k))));
        Check(inEn.All(inSource.Contains), "hoops texts: every hoops or crowd key of en.json is written whole in the sources: " + string.Join(", ", inEn.Where(k => !inSource.Contains(k))));
        int styled = 0;
        foreach (string key in inEn)
        {
            string value = words[0][key];
            if (value.Length == 0 || value.Contains('!') || value.Contains((char)0x2014) || value.Contains((char)0x2013) || value.Contains(" - ") || value.Contains(';'))
            {
                styled++;
                Check(false, "hoops texts: " + key + " is not empty and has no exclamation mark, dash or semicolon");
            }
        }
        Check(styled == 0, "hoops texts: all in the style");
        Check(inEn.Count == inSource.Count && words[0]["reallife_opt_tip_leisure_hoops"].Length <= 190 && words[0]["reallife_opt_tip_leisure_hoops"].Split(' ').Length <= 32
              && inEn.Where(k => k.Contains("_hoops_") || k.Contains("_crowd_")).All(k => words[0][k].Length <= 240), "hoops texts: the option's tip is 190 characters and 32 words at most, no line over 240");
        // Four lines for each outcome of a throw and two for each band of the card.
        Check(Enumerable.Range(1, 4).All(i => words[0].ContainsKey("reallife_leisure_hoops_swish_" + i) && words[0].ContainsKey("reallife_leisure_hoops_rattle_" + i)
                                              && words[0].ContainsKey("reallife_leisure_hoops_rim_" + i) && words[0].ContainsKey("reallife_leisure_hoops_air_" + i)) && HoopsRules.ThrowVariants == 4
              && Enumerable.Range(0, HoopsRules.ResultBands).All(b => words[0].ContainsKey("reallife_leisure_hoops_result_" + b + "_a") && words[0].ContainsKey("reallife_leisure_hoops_result_" + b + "_b")) && HoopsRules.ResultVariants == 2,
            "hoops texts: four lines for each outcome of a throw, two for each band of the result card");
        // Each of the four outcomes' four lines are different from each other.
        var lines = inEn.Where(k => k.Contains("_swish_") || k.Contains("_rattle_") || k.Contains("_rim_") || k.Contains("_air_") || k.Contains("_result_") && k.EndsWith("_a") || k.Contains("_result_") && k.EndsWith("_b")).Select(k => words[0][k]).ToList();
        Check(lines.Distinct().Count() == lines.Count, "hoops texts: no two of the throw lines and card lines are the same");
        // The guide's facts and the notices' names.
        string guide = words[0]["reallife_guide_leisure"], amn = words[0]["reallife_guide_uptown_amenities"];
        string[] facts = Regex.Matches(guide, "\\{(hoop_[a-z]+)\\}").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToArray();
        string life = ModSource(@"Meta\FeatureList.Life.cs"), entry = ModSource(@"Amenities\AmenityGuide.cs");
        string[] crowdFacts = Regex.Matches(amn, "\\{(amn_[a-z]+)\\}").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToArray();
        Check(facts.Length == 5 && facts.Contains("hoop_near") && facts.All(f => life.Contains(".Fact(\"" + f + "\"")) && crowdFacts.Contains("amn_weekday") && crowdFacts.Contains("amn_near") && crowdFacts.All(f => entry.Contains(".Fact(\"" + f + "\"")),
            "hoops texts: every fact the two Guide pages name is given by its entry (" + string.Join(", ", facts) + "; " + string.Join(", ", crowdFacts) + ")");
        Check(guide.Contains("<b>Call it a game</b>") && words[0]["reallife_leisure_hoops_stop"] == "Call it a game" && guide.Contains("holds you on the spot") && !guide.Contains("within {hoop_range} m"),
            "hoops texts: the Guide says how to stop a game (the panel's own button, by its text), that shooting holds the player, and the nearest and farthest stand");
        Check(guide.Contains("<b>Shoot hoops at the new courts</b>") && words[0]["reallife_leisure_opt_hoops"] == "Shoot hoops at the new courts" && amn.Contains("<b>Uptown: people at the parks and courts</b>")
              && words[0]["reallife_uptown_amenities_crowd_check"] == "Uptown: people at the parks and courts", "hoops texts: the Guide names the option and the test by the texts they have");
        Check(Regex.Matches(words[0]["reallife_leisure_hoops_ready"] + words[0]["reallife_leisure_hoops_status"] + words[0]["reallife_leisure_hoops_result"] + words[0]["reallife_leisure_offer_hoops"]
                            + words[0]["reallife_leisure_hoops_result_run"] + words[0]["reallife_leisure_hoops_result_before"] + words[0]["reallife_leisure_records_hoops"], "\\{([a-z]+)\\}").Cast<Match>()
                  .Select(m => m.Groups[1].Value).Distinct().OrderBy(n => n).SequenceEqual(new[] { "best", "key", "made", "metres", "most", "plays", "points", "run", "throw", "throws" }),
            "hoops texts: the names in curly brackets are those the activity fills");
    }
}

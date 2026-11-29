using System;
using System.Collections.Generic;
using RealLifeOverhaul;

// A business moved by the game's moving company takes its records in every feature along (Core/BusinessMoves.cs, Core/PlaceRemap.cs), and a contract's page says what it asks and got.
// Records as a feature of the mod keeps them: in the mod's own namespace, which is where the walk looks.
namespace RealLifeOverhaul
{
    public sealed class BmRecord
    {
        public string Place = string.Empty, Name = string.Empty;
        public int Value;
    }

    public struct BmEffect
    {
        public string Place;
        public int Percent;
    }

    public sealed class BmState
    {
        public readonly List<BmRecord> Files = new List<BmRecord>();
        public readonly List<BmEffect> Effects = new List<BmEffect>();
        public readonly Dictionary<string, BmRecord> ByPlace = new Dictionary<string, BmRecord>();
        public readonly Dictionary<string, int> Days = new Dictionary<string, int>();
        public string CopyPlace = string.Empty, Other = "kept";
        public BmRecord Inner = new BmRecord();
    }
}

internal static partial class Program
{
    private static BmState BmMake(string from, string other)
    {
        var s = new BmState { CopyPlace = from };
        s.Files.Add(new BmRecord { Place = from, Name = "moved", Value = 1 });
        s.Files.Add(new BmRecord { Place = other, Name = "elsewhere", Value = 2 });
        s.Effects.Add(new BmEffect { Place = from, Percent = 15 });
        s.Effects.Add(new BmEffect { Place = other, Percent = 5 });
        s.ByPlace[from] = s.Files[0];
        s.Days[from] = 9;
        s.Inner.Place = from;
        return s;
    }

    private static void Tech36Business()
    {
        BmState s = BmMake("A~1", "C~3");
        RemapCount n = PlaceRemap.Apply(s, "A~1", "B~2", false);
        Check(s.Files[0].Place == "B~2" && s.Files[0].Value == 1 && s.Files[1].Place == "C~3" && s.CopyPlace == "B~2" && s.Inner.Place == "B~2" && s.Other == "kept" && n.Renamed >= 5,
            "business moves: every record a feature keeps under the business's place follows it, nobody else's (" + n.Renamed + " changed)");
        Check(s.Effects[0].Place == "B~2" && s.Effects[0].Percent == 15 && s.Effects[1].Place == "C~3", "business moves: records that are structs follow too");
        Check(s.ByPlace.ContainsKey("B~2") && !s.ByPlace.ContainsKey("A~1") && s.Days["B~2"] == 9 && !s.Days.ContainsKey("A~1"), "business moves: a dictionary keyed by the place is keyed by the new one");

        // over another business of the player's: the replaced business's records at the building go
        BmState o = BmMake("A~1", "C~3");
        o.Files.Add(new BmRecord { Place = "B~2", Name = "replaced", Value = 3 });
        o.ByPlace["B~2"] = o.Files[2];
        RemapCount over = PlaceRemap.Apply(o, "A~1", "B~2", true);
        Check(o.Files.Count == 2 && o.Files[0].Name == "moved" && o.Files[0].Place == "B~2" && o.ByPlace["B~2"].Name == "moved" && over.Dropped >= 2, "business moves: moved over another business of the player's, that one's records go and the moved business's stay");
        BmState k = BmMake("A~1", "C~3");
        k.Files.Add(new BmRecord { Place = "B~2", Name = "there", Value = 3 });
        PlaceRemap.Apply(k, "A~1", "B~2", false);
        Check(k.Files.Count == 3, "business moves: with no business replaced, nothing at the new building is dropped");
        BmState same = BmMake("A~1", "C~3");
        Check(PlaceRemap.Apply(same, "A~1", "A~1", true).Renamed == 0 && PlaceRemap.Apply(null, "A~1", "B~2", false).Renamed == 0 && PlaceRemap.Apply(same, "", "B~2", false).Renamed == 0 && same.Files[0].Place == "A~1",
            "business moves: a move to the same place, a null state or an empty place changes nothing");
        BmState twice = BmMake("A~1", "C~3");
        PlaceRemap.Apply(twice, "A~1", "B~2", false);
        PlaceRemap.Apply(twice, "A~1", "B~2", false);
        Check(twice.Files.Count == 2 && twice.Files[0].Place == "B~2", "business moves: followed twice, it is followed once");
        Check(PlaceRemap.Apply(new List<BmRecord>(), "A~1", "B~2", true).Renamed == 0, "business moves: an empty feature is walked without fault");

        string moves = ModSource(@"Core\BusinessMoves.cs");
        Check(moves.Contains("\"brands\"") && moves.Contains("\"company\"") && moves.Contains("\"dealer\"") && moves.Contains("\"online\"") && moves.Contains("\"services\"") && moves.Contains("\"ventures\"")
              && moves.Contains("\"loyalty\"") && moves.Contains("\"parties\"") && moves.Contains("\"rivals\"") && moves.Contains("\"sessions\"") && moves.Contains("\"fame\"") && moves.Contains("\"flare\"")
              && moves.Contains("\"suppliers\"") && moves.Contains("\"schemes\"") && moves.Contains("BusinessState.Moved(from, to, replaced)"),
            "business moves sources: every feature that keeps a business's records is in the one hook");
        Check(!moves.Contains("\"_leases\"") && !moves.Contains("EstateDirector") && !moves.Contains("InsuranceDirector") && !moves.Contains("UtilitiesDirector"),
            "business moves sources: the building's own records (leases, flats, homes' policies, meters) are not moved with a business");
        Check(ModSource(@"Core\FoundingWatch.cs").Contains("BusinessMoves.Watch();") && moves.Contains("save.Day * 24 + save.Hour == _hourKey") && !moves.Contains("Update()"),
            "business moves sources: the bookings are looked at once a game hour, nothing each frame");
        string tech = ModSource(@"Tech\TechDirector.Moves.cs");
        Check(tech.Contains("BusinessMoves.Moved(from, to, n.Closed > 0);") && tech.Contains("MoveRules.PartBusiness") && ModSource(@"Tech\TechDirector.cs").Contains("CatchUpBusiness();"),
            "business moves sources: a move the tech sector follows takes the other features along, and its older records are caught up once a session");
        // a contract's line
        string pages = ModSource(@"Tech\Firms\TechApp.Pages.cs"), kit = ModSource(@"Ui\Tech\TechLive.Contracts.cs"), firms = ModSource(@"Tech\TechDirector.Firms.cs");
        Check(pages.Contains("TechText.ContractAsk(w, day)") && kit.Contains("TechText.ContractAsk(w,") && firms.Contains("w.Gave = give;") && !ModSource(@"Tech\Firms\FirmsStore.cs").Contains("Gave"),
            "contract ask sources: both interfaces say what a contract asks and got yesterday, from the day's real figures, with nothing new saved");
    }
}

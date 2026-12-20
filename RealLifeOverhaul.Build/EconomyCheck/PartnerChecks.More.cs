using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.Sessions;
using RealLifeOverhaul.Tech;

// Partnerships, second part: how a deal ends, the save's line and an old save, the exploits tried, and the director's wiring and texts read as text (--partners).
internal static partial class Program
{
    // ---------------------------------------------------------------- the end

    private static void PartnerEndChecks()
    {
        Partnership d = PartnerDeal(day: 100);
        Check(PartnerRules.EndWhy(d, 100, false, false) == PartnerEnd.None && PartnerRules.EndWhy(d, 459, false, false) == PartnerEnd.None, "partners: a deal that is within its term and in good standing does not end");
        Check(PartnerRules.EndWhy(d, 460, false, false) == PartnerEnd.Term && PartnerRules.EndWhy(d, 900, false, false) == PartnerEnd.Term, "partners: a deal ends on the last day of its term");
        Check(PartnerRules.EndWhy(d, 200, true, false) == PartnerEnd.Gone && PartnerRules.EndWhy(d, 200, false, true) == PartnerEnd.Partner, "partners: a product or firm gone ends it, so does a partner that is gone");
        Check(PartnerRules.EndWhy(null, 200, true, true) == PartnerEnd.None, "partners: no deal, no end");
        Check(PartnerRules.CallOff(d, 130) && d.Notice == 160 && !PartnerRules.CallOff(d, 140) && d.Notice == 160, "partners: a deal called off runs a notice of thirty days, and once");
        Check(PartnerRules.EndWhy(d, 159, false, false) == PartnerEnd.None && PartnerRules.EndWhy(d, 160, false, false) == PartnerEnd.Called, "partners: the notice ends it on its day, not before");
        Check(PartnerRules.LastDay(d) == 160 && PartnerRules.LastDay(PartnerDeal(day: 100)) == 460, "partners: the last day is the notice's or the term's, whichever comes first");
        Partnership late = PartnerDeal(day: 100);
        Check(!PartnerRules.CanCallOff(late, 431) && !PartnerRules.CallOff(late, 440) && late.Notice == 0 && PartnerRules.CanCallOff(late, 430) && PartnerRules.CanCallOff(late, 100) && !PartnerRules.CanCallOff(null, 100),
            "partners: in the last days of a term there is nothing to call off, for the term would run out before the notice, so none is taken (and the card offers none)");
        late.Notice = 470;   // a notice that would run past the term, as no call-off can now make one: the term ends it, and a deal run out
        Check(PartnerRules.EndWhy(late, 460, false, false) == PartnerEnd.Term && PartnerRules.LastDay(late) == 460 && PartnerRules.OwedAt(PartnerEnd.Term, late) == 0,
            "partners: a notice that would run past the term is over with the term, which is a deal run out");
        Partnership edge = PartnerDeal(day: 100);
        Check(PartnerRules.CallOff(edge, 430) && edge.Notice == 460 && PartnerRules.EndWhy(edge, 460, false, false) == PartnerEnd.Called, "partners: a notice that ends on the term's last day is a call-off, and owes what a call-off owes");
        Partnership low = PartnerDeal(day: 100);
        for (int i = 0; i < PartnerCatalogue.LowDays - 1; i++)
        {
            PartnerRules.Watch(low, 299);
        }
        bool before = PartnerRules.EndWhy(low, 150, false, false) == PartnerEnd.None;
        PartnerRules.Watch(low, 299);
        bool at = PartnerRules.EndWhy(low, 150, false, false) == PartnerEnd.Name;
        PartnerRules.Watch(low, 300);
        Check(before && at && low.Low == 0 && PartnerRules.EndWhy(low, 150, false, false) == PartnerEnd.None, "partners: a name under 300 for thirty days running ends it, and a day at 300 starts the count again");
        Partnership all = PartnerDeal(day: 100);
        all.Low = 99;
        PartnerRules.CallOff(all, 100);
        Check(PartnerRules.EndWhy(all, 900, true, true) == PartnerEnd.Gone && PartnerRules.EndWhy(all, 900, false, true) == PartnerEnd.Partner && PartnerRules.EndWhy(all, 900, false, false) == PartnerEnd.Called,
            "partners: when several reasons stand at once the deal ends once, by the first of them");
        // what the advance has not earned back
        Partnership paid = PartnerDeal(advance: 1000);
        paid.Recouped = 400;
        Check(paid.Owed == 600 && PartnerRules.OwedAt(PartnerEnd.Called, paid) == 600 && PartnerRules.OwedAt(PartnerEnd.Gone, paid) == 600, "partners: a player's end and a product or firm gone owe what the advance has not earned back");
        Check(PartnerRules.OwedAt(PartnerEnd.Term, paid) == 0 && PartnerRules.OwedAt(PartnerEnd.Partner, paid) == 0 && PartnerRules.OwedAt(PartnerEnd.Name, paid) == 0 && PartnerRules.OwedAt(PartnerEnd.None, paid) == 0
              && PartnerRules.OwedAt(PartnerEnd.Gone, null) == 0, "partners: a term run out, a partner gone and a name too low owe nothing");
        Check(PartnerRules.ForgivenAt(PartnerEnd.Term, paid) == 600 && PartnerRules.ForgivenAt(PartnerEnd.Partner, paid) == 600 && PartnerRules.ForgivenAt(PartnerEnd.Name, paid) == 600
              && PartnerRules.ForgivenAt(PartnerEnd.Called, paid) == 0 && PartnerRules.ForgivenAt(PartnerEnd.Gone, paid) == 0 && PartnerRules.ForgivenAt(PartnerEnd.None, paid) == 0,
            "partners: what a deal does not owe it lets go, and nothing is both owed and let go");
        paid.Recouped = 1000;
        Check(paid.Owed == 0 && PartnerRules.OwedAt(PartnerEnd.Called, paid) == 0, "partners: an advance earned back is owed no more");
        // told in its last days, once
        Partnership soon = PartnerDeal(day: 100);
        int told = 0;
        for (int day = 100; day < 500; day++)
        {
            told += PartnerRules.Expiring(soon, day) ? 1 : 0;
        }
        PartnerRules.CallOff(soon, 100);
        Check(told == 1 && PartnerRules.Expiring(PartnerDeal(day: 100), 430) && !PartnerRules.Expiring(soon, 430), "partners: the player is told once that a deal is running out, and not when it has been called off");
        // the days the part was off are given back
        var f = new PartnerFile { LastDay = 100 };
        Partnership running = PartnerDeal(day: 50);
        running.End = 400;
        running.Notice = 150;
        f.Deals.Add(running);
        f.Approaches.Add(new PartnerApproach { Place = "Firm~1", ProductId = 1, Day = 98 });
        f.Refusals.Add(new PartnerRefusal { Place = "Firm~1", ProductId = 1, Until = 130 });
        Check(f.Resume(101) == 0 && f.Resume(100) == 0 && running.End == 400, "partners: consecutive days give nothing back");
        Check(f.Resume(111) == 10 && running.End == 410 && running.Notice == 160 && f.Approaches[0].Day == 108 && f.Refusals[0].Until == 140, "partners: ten days off move every clock on by ten");
        Check(new PartnerFile().Resume(500) == 0 && new PartnerFile { LastDay = 500 }.Resume(100) == 0, "partners: a new file and a clock behind give nothing back");
    }

    // ---------------------------------------------------------------- the save

    private static PartnerFile PartnerFilled()
    {
        var f = new PartnerFile { Seed = 90125, NextId = 9, LastDay = 4321, Since = 100 };
        f.Deals.Add(new Partnership
        {
            Id = 7, Place = "Street~Name~12", ProductId = 33, Kind = PartnerKind.Startup, Who = 18, Called = "Helio Labs", Start = 4000, End = 4360, Notice = 4300, Help = 2, Brings = 2, Costs = 1,
            Advance = 11250000, Recouped = 3000000, Head = 156000, Mine = 9000000, Theirs = 7000001, Paid = 123456789012, Carried = 98, Low = 12, LastDay = 4321, Term = 2, Named = "Brightsheet"
        });
        f.Deals.Add(new Partnership { Id = 8, Place = "Other~1", ProductId = 34, Kind = PartnerKind.Company, Who = 6, Called = "Signpost Search", Start = 4100, End = 4460, Term = 1, Named = "Second" });
        f.Approaches.Add(new PartnerApproach { Place = "Street~Name~12", ProductId = 35, Kind = PartnerKind.Company, Who = 2, Day = 4320 });
        f.Refusals.Add(new PartnerRefusal { Place = "Other~1", ProductId = 36, Kind = PartnerKind.Startup, Who = 4, Until = 4350 });
        f.Say(new PartnerEnded { Day = 4200, Place = "Other~1", Called = "Abacus Lane Software", Product = "Old one", Why = PartnerEnd.Called, Paid = 5500, Carried = 700 });
        return f;
    }

    private static bool PartnerSameFields(object a, object b)
    {
        foreach (System.Reflection.FieldInfo field in a.GetType().GetFields())
        {
            if (field.FieldType.IsGenericType)
            {
                continue;   // the lists are compared by their items
            }
            if (!Equals(field.GetValue(a), field.GetValue(b)))
            {
                return false;
            }
        }
        return true;
    }

    private static void PartnerStoreChecks()
    {
        PartnerFile f = PartnerFilled();
        string line = PartnerStore.Write(f);
        PartnerFile g = PartnerStore.Read(line, out int version);
        bool same = version == PartnerStore.Version && PartnerSameFields(f, g) && g.Deals.Count == 2 && g.Approaches.Count == 1 && g.Refusals.Count == 1 && g.Log.Count == 1;
        for (int i = 0; same && i < f.Deals.Count; i++)
        {
            same &= PartnerSameFields(f.Deals[i], g.Deals[i]);
        }
        same = same && PartnerSameFields(f.Approaches[0], g.Approaches[0]) && PartnerSameFields(f.Refusals[0], g.Refusals[0]) && PartnerSameFields(f.Log[0], g.Log[0]);
        Check(same, "partners: every field of every record comes back from the save as it went in");
        Check(PartnerStore.Write(g) == line, "partners: a file written, read and written again is the same line");
        Check(PartnerStore.Write(f) == PartnerStore.Write(f), "partners: the same file writes the same line every time");
        // an old save has no line; a line nobody can read is kept
        var data = new Dictionary<string, string>();
        Check(PartnerStore.Load(data, out int none) == null && none == 0, "partners: a save with no line loads with nothing");
        data[PartnerStore.Key] = "garbage";
        PartnerFile bad = PartnerStore.Load(data, out _);
        Check(bad == null && data.ContainsKey(PartnerStore.Key) && data[PartnerStore.Key] == "garbage", "partners: a line that cannot be read is left in the save as it was");
        data[PartnerStore.Key] = line;
        Check(PartnerStore.Load(data, out _) != null, "partners: a line that can be read loads");
        // fields a later version appends are ignored; fields an earlier one lacked read as their defaults
        string longer = Regex.Replace(line, "(~d:[^~]*)", m => Regex.Replace(m.Value, ";", "|99|extra;")).Replace("~a:", "|9~a:");
        PartnerFile later = PartnerStore.Read(longer, out _);
        Check(later.Deals.Count == 2 && later.Deals[0].Called == "Helio Labs" && later.Deals[0].Named == "Brightsheet", "partners: a record with fields past the ones known still reads");
        string shortDeal = "v=1~h:5|3|50|10~d:4|Firm~1|12|0|2|Abacus|10|370|0|1|1|0|0|0|0|1000|2000|0|0|0|40";
        PartnerFile older = PartnerStore.Read(shortDeal.Replace("Firm~1", "Firm%7E1"), out _);
        Partnership oldDeal = older.Deals.Count == 1 ? older.Deals[0] : null;
        Check(oldDeal != null && oldDeal.Place == "Firm~1" && oldDeal.Term == PartnerCatalogue.DefaultTerm && oldDeal.Named == string.Empty && oldDeal.LastDay == 40 && older.Seed == 5 && older.NextId == 5,
            "partners: a record from before the term and the product's name were kept reads with the usual term and no name");
        Check(PartnerStore.Read("v=1~h:5", out _).Deals.Count == 0 && PartnerStore.Read("v=1", out _).NextId == 1 && PartnerStore.Read("v=1~z:1|2|3", out _).Deals.Count == 0, "partners: an empty line and an unknown part read as nothing");
        // hostile and doubled records
        string twice = "v=1~d:1|A%7E1|9|0|2|X|0|10|0|1|1|0|0|0|0|0|0|0|0|0|-1|1;2|B%7E1|9|0|2|Y|0|10|0|1|1|0|0|0|0|0|0|0|0|0|-1|1;1|C%7E1|10|0|2|Z|0|10|0|1|1|0|0|0|0|0|0|0|0|0|-1|1";
        PartnerFile dup = PartnerStore.Read(twice, out _);
        Check(dup.Deals.Count == 1 && dup.Deals[0].Called == "X" && dup.NextId == 2, "partners: two deals on one product, or one id twice, keep the first only");
        string wild = "v=1~d:3|A%7E1|9|7|-4|X|0|10|-5|9|-9|99|-5|900|-1|-1|-1|-1|-1|-3|-1|99";
        Partnership w = PartnerStore.Read(wild, out _).Deals.FirstOrDefault();
        Check(w != null && w.Kind == 1 && w.Who == 0 && w.Help == 2 && w.Brings == 0 && w.Costs == 2 && w.Advance == 0 && w.Recouped == 0 && w.Mine == 0 && w.Theirs == 0 && w.Low == 0 && w.Term == 2 && w.Notice == 0,
            "partners: numbers out of range in a saved record are brought into it");
        var many = new PartnerFile();
        for (int i = 1; i <= PartnerCatalogue.ProductsMost + 10; i++)
        {
            many.Deals.Add(new Partnership { Id = i, Place = "F~1", ProductId = i, Called = "P" });
        }
        Check(PartnerStore.Read(PartnerStore.Write(many), out _).Deals.Count == PartnerCatalogue.ProductsMost, "partners: a file with more deals than products can be is read back to the most");
        var logs = new PartnerFile();
        for (int i = 0; i < 30; i++)
        {
            logs.Say(new PartnerEnded { Day = i, Called = "P" + i });
        }
        Check(logs.Log.Count == PartnerCatalogue.LogMost && logs.Log[0].Day == 29 && PartnerStore.Read(PartnerStore.Write(logs), out _).Log.Count == PartnerCatalogue.LogMost, "partners: the log keeps the last twelve ends, the newest first");
        string names = PartnerStore.Write(new PartnerFile { Deals = { new Partnership { Id = 1, ProductId = 1, Place = "A~1", Called = "X|Y;Z~W" } } });
        Check(PartnerStore.Read(names, out _).Deals.Count == 1 && !names.Substring(names.IndexOf("~d:", StringComparison.Ordinal) + 3).Contains("Z~W"), "partners: a name with the line's dividers in it is cleaned, not broken");
    }

    // ---------------------------------------------------------------- what a player might try

    private static void PartnerExploitChecks()
    {
        // take an advance and close the firm, or sell it: the product or firm gone owes the whole of it back
        long advance = PartnerRules.AdvanceOf(40, PartnerCatalogue.BringsMoney, PartnerKind.Company);
        Partnership d = PartnerDeal(brings: PartnerCatalogue.BringsMoney, advance: advance);
        int why = PartnerRules.EndWhy(d, 120, true, false);
        Check(why == PartnerEnd.Gone && PartnerRules.OwedAt(why, d) == advance, "partners: an advance taken and the firm closed or sold is owed in full");
        // sign, end and sign again every thirty days: a fee each time and the advance back, so each round costs the fee
        long fee = PartnerRules.Fee(0), net = 0;
        for (int round = 0; round < 12; round++)
        {
            Partnership r = PartnerDeal(brings: PartnerCatalogue.BringsMoney, advance: advance, day: 100 + round * 30);
            net += advance - fee;
            PartnerRules.CallOff(r, 100 + round * 30);
            net -= PartnerRules.OwedAt(PartnerRules.EndWhy(r, r.Notice, false, false), r);
        }
        Check(net == -12 * fee, "partners: signing and ending again and again costs a fee a time and keeps no advance (" + net + ")");
        // a partner with nothing put in earns nothing, whatever the takings
        PartnerDay x = PartnerRules.Settle(PartnerRules.Share(1000000, 0, PartnerCatalogue.BringsReach, PartnerCatalogue.CostsThey), 1000, 9000000, 0, 0, 0);
        Check(x.Share == 0 && x.Paid == 0, "partners: a partner that has put no points in takes nothing, whatever it carries");
        // a startup brings no advance, so it cannot be paid out of the firm's account for nothing: its share is of the takings alone
        PartnerDay s = PartnerRules.Settle(PartnerRules.Share(100000, 100000, PartnerCatalogue.BringsReach, PartnerCatalogue.CostsEffort), PartnerRules.Carry(PartnerCatalogue.CostsEffort, 500), 100, 5000, 5000, 0);
        Check(s.Paid <= 100 * PartnerCatalogue.ShareMost / 1000 && s.Carried <= 10000, "partners: a share is never more than the takings it comes from, a carried cost never more than the costs");
        // a partner takes at most six tenths of what a product earns, over any deal
        var rnd = new Random(4);
        Partnership long400 = PartnerDeal(who: Signpost, costs: PartnerCatalogue.CostsThey, brings: PartnerCatalogue.BringsReach, help: PartnerCatalogue.HelpLead);
        long taken = 0, kept = 0;
        for (int day = 101; day < 700; day++)
        {
            int own = rnd.Next(1, 60);
            PartnerRules.Accrue(long400, day, own, PartnerRules.Points(PartnerRules.Cap(PartnerKind.Company, Signpost, 0), own, long400.Help));
            long takings = rnd.Next(0, 900000);
            PartnerDay y = PartnerRules.Settle(PartnerRules.Share(long400), 1000, takings, takings / 10, takings / 10, 0);
            taken += y.Share;
            kept += takings;
        }
        Check(taken * 1000 <= kept * 600 && taken > 0, "partners: the firm keeps at least two fifths of the takings over a whole deal, with the most generous terms");
        // two products and one partner, and the third a company cannot take
        var file = new PartnerFile();
        for (int p = 1; p <= 3; p++)
        {
            bool busy = PartnerRules.Busy(file, PartnerKind.Company, Signpost, null, null, out _);
            if (!busy)
            {
                file.Deals.Add(PartnerDeal(who: Signpost, productId: p));
                file.Deals[file.Deals.Count - 1].Id = p;
            }
        }
        Check(file.Deals.Count == PartnerCatalogue.SlotsCompany && PartnerCatalogue.SlotsCompany == 2, "partners: one partner cannot be signed on a third product while it has two");
        // the partner's points are the firm's own research and development cost in no way: the director's own sum reads the firm's points only
        string firms = ModSource(@"Tech\TechDirector.Firms.cs").Replace("\r\n", "\n");
        int rnd1 = firms.IndexOf("rndPoints += points;", StringComparison.Ordinal);
        string rndLine = rnd1 >= 0 ? firms.Substring(rnd1, 40) : string.Empty;
        Check(rnd1 >= 0 && !rndLine.Contains("Partner") && !Regex.IsMatch(firms, @"rndPoints\s*\+=\s*[^;]*Partner"), "partners: the research and development figure counts the firm's own points only");
    }

    // ---------------------------------------------------------------- the code, read as text

    private static string PartnerSource(string relative) => ModSource(relative).Replace("\r\n", "\n");

    private static void PartnerSourceChecks()
    {
        string[] files =
        {
            @"Tech\Partners\PartnerCatalogue.cs", @"Tech\Partners\PartnerFile.cs", @"Tech\Partners\PartnerRules.cs", @"Tech\Partners\PartnerRules.Pick.cs", @"Tech\Partners\PartnerStore.cs",
            @"Tech\Partners\PartnerText.cs", @"Tech\Partners\PartnerGame.cs", @"Tech\Partners\PartnerGuide.cs", @"Tech\TechDirector.Partners.cs", @"Tech\TechDirector.PartnerDesk.cs", @"Wiring\Wiring.PartnerLinks.cs"
        };
        bool present = true, noFrame = true;
        foreach (string file in files)
        {
            string text = PartnerSource(file);
            present &= text.Length > 200;
            noFrame &= !Regex.IsMatch(text, @"\b(Update|LateUpdate|FixedUpdate|OnGUI)\s*\(") && !text.Contains("Coroutine") && !text.Contains("FindObjectsBy") && !text.Contains("Physics.");
        }
        Check(present, "partners: every file of the part is where the checks look");
        Check(noFrame, "partners: nothing in the part is a frame callback, a coroutine, a search or a physics query");
        string rules = PartnerSource(@"Tech\Partners\PartnerRules.cs") + PartnerSource(@"Tech\Partners\PartnerRules.Pick.cs") + PartnerSource(@"Tech\Partners\PartnerFile.cs") + PartnerSource(@"Tech\Partners\PartnerStore.cs");
        Check(!rules.Contains("UnityEngine") && !rules.Contains("BuildingRegistration") && !rules.Contains("Notifications") && !rules.Contains("SaveGameManager"), "partners: the rules, the file and the store name no game type");
        string game = PartnerSource(@"Tech\Partners\PartnerGame.cs");
        Check(game.Contains("BizBooks.Book(") && game.Contains("FirmsGame.Cost(") && game.Contains("FirmsGame.Pay(") && !game.Contains("GameManager.ChangeMoney"), "partners: money is booked through the mod's own path only");

        string firmsText = PartnerSource(@"Tech\TechDirector.Firms.cs");
        int begin = firmsText.IndexOf("PartnersBegin(day);", StringComparison.Ordinal), market = firmsText.IndexOf("SectorDayBegin(day, cycle);", StringComparison.Ordinal);
        Check(begin > 0 && market > begin && firmsText.Contains("if (_partnersOn)") && firmsText.Contains("PartnersEnd(day);"), "partners: the day's deals end before the markets' pull is worked out, and the day is told after");
        int sold = firmsText.IndexOf("private void SectorSold(", StringComparison.Ordinal);
        Check(sold > 0 && firmsText.IndexOf("PartnerBooks(firm, p, r, level, Save.Day);", sold, StringComparison.Ordinal) > sold, "partners: a product that sold has its partner's share and costs booked after it");
        string sector = PartnerSource(@"Tech\TechDirector.Sector.cs");
        int give = sector.IndexOf("int give = held ?", StringComparison.Ordinal), build = sector.IndexOf("FirmsRules.Build(file, p, building, give", StringComparison.Ordinal);
        Check(give > 0 && build > give && sector.IndexOf("give += PartnerPoints(p, points, day, held);", give, StringComparison.Ordinal) is int at && at > give && at < build,
            "partners: a partner's points are added to the day's build after it is worked and before the product is built");
        Check(sector.Contains("SectorRules.Boost(sp, day) + PartnerBoost(p)"), "partners: a partner's sales are added to the product's awareness beside a launch's");
        int stop = sector.IndexOf("private void StopSector(bool keep)", StringComparison.Ordinal);
        Check(stop > 0 && sector.IndexOf("StopPartners(keep);", stop, StringComparison.Ordinal) is int sp && sp > stop && sp < sector.IndexOf("_sectorOn = false;", stop, StringComparison.Ordinal),
            "partners: the part stops before the sector it needs, its line saved first");
        string tech = PartnerSource(@"Tech\TechDirector.cs");
        Check(tech.Contains("bool partners = Settings.TechPartners && _sectorOn;") && tech.Contains("StartPartners();") && tech.Contains("StopPartners(true);") && tech.Contains("WritePartners(Save.modData);")
              && tech.Contains("_partners = null;"), "partners: the part starts and stops with its option and the sector, is saved with the rest and is forgotten with them");
        string director = PartnerSource(@"Tech\TechDirector.Partners.cs");
        Check(Regex.Matches(director, Regex.Escape("Partnership d = _partnersOn ? _partners.DealFor(p.Id) : null;")).Count == 4 && director.Contains("if (d == null)") && director.Contains("if (!_partnersOn)"),
            "partners: with the option off or no deal the points, the sales and the books are nothing");
        Check(Regex.Matches(director, @"new System\.Random\(\)").Count == 1 && director.Contains("Seed = new System.Random().Next(1, int.MaxValue)"), "partners: the only unseeded dice are the one that seeds a new file");
        Check(director.Contains("PartnerGame.Return(Level(owed), why == PartnerEnd.Gone ? null : firm != null ? firm.Reg : null, d.Called);"), "partners: a product or firm gone gives the advance back at no address, so closing a firm keeps no partner's money");
        string desk = PartnerSource(@"Tech\TechDirector.PartnerDesk.cs");
        int refused = desk.IndexOf("return PartnerRefused(", StringComparison.Ordinal), feeAt = desk.IndexOf("PartnerGame.Fee(", StringComparison.Ordinal), dealAt = desk.IndexOf("_partners.Deals.Add(d);", StringComparison.Ordinal);
        Check(refused > 0 && feeAt > refused && dealAt > feeAt, "partners: a partner that says no is paid nothing, and the fee is paid before the deal is made");
        Check(desk.Contains("PartnerRules.Yes(_partners.Seed, p.Id, partnerKey, day, odds)") && desk.Contains("d.End += PartnerRules.TermDays(terms.Term);") && desk.Contains("d.Advance += advance;"),
            "partners: the answer is one seeded roll, and a renewed deal keeps what its advance has not earned back");
        // the figures a card quotes are the ones the desk signs on, from the points the firm gives a product even before a day has run since a load (Product.Put is not saved)
        string page = PartnerSource(@"Tech\TechDirector.PartnerPage.cs");
        Check(desk.Contains("int own = PartnerOwn(firm, p);") && page.Contains("s.Own = PartnerOwn(firm, p);") && !desk.Contains("Math.Max(0, p.Put)") && !page.Contains("Math.Max(0, p.Put)")
              && director.Contains("private int PartnerOwn(FirmPlace firm, Product p)") && director.Contains("firm.DayOff ? p.Usual : p.Put;"), "partners: the card and the desk read the firm's points a day from one place, which answers before the first day of a loaded game");
        Check(desk.Contains("PartnerRules.AdvanceNow(own, terms.Brings, a.Kind, MonthOf(p), d != null ? d.Owed : 0)") && page.Contains("s.Month = p.K == ProductKind.Game ? 0 : MonthOf(p);")
              && desk.Contains("terms.Brings == PartnerCatalogue.BringsMoney && _partners.DealFor(p.Id) == null && MonthOf(p) <= 0") && desk.Contains("Pd + \"why_no_takings\""),
            "partners: the advance at the desk and on the card is paid against the product's takings, and money up front for one that takes nothing is refused with the reason");
        int askAt = director.IndexOf("internal int Ask(", StringComparison.Ordinal), newAt = director.IndexOf("a = new PartnerApproach { Place = place };", StringComparison.Ordinal);
        Check(askAt > 0 && director.IndexOf("return PartnerWhy.Waiting;", askAt, StringComparison.Ordinal) is int waitAt && waitAt > askAt && waitAt < newAt && PartnerWhy.Key(PartnerWhy.Waiting).EndsWith("why_waiting", StringComparison.Ordinal),
            "partners: asking a partner about a second product while the first waits at the desk is refused and told, not dropped without a word");
        int endAt = director.IndexOf("internal bool EndDeal(", StringComparison.Ordinal);
        Check(endAt > 0 && director.IndexOf("PartnerRules.CanCallOff(d, Save.Day)", endAt, StringComparison.Ordinal) is int lateAt && lateAt > endAt && lateAt < director.IndexOf("owed > VentureGame.Cash", endAt, StringComparison.Ordinal)
              && director.Contains("reallife_tech_partner_note_calloff_late"), "partners: a call-off that the term would pre-empt is told so before the cash is asked of the player");
        int seekAt = page.IndexOf("internal bool PartnerSeek(", StringComparison.Ordinal);
        Check(seekAt > 0 && page.IndexOf("PartnerRules.ProductWhy(_partners, SightOf(firm, p, Save.Day))", seekAt, StringComparison.Ordinal) > seekAt && page.IndexOf("reallife_tech_partner_note_seek_none", seekAt, StringComparison.Ordinal) > seekAt,
            "partners: looking for a partner for a product that cannot take one says so, and does not send the player to a page of partners to look at");
        Check(desk.Contains("PartnerText.RefusedKeys(PartnerRules.RefusedBy(terms, firm.File.Reputation, odds))"), "partners: a refusal's reason is named from the odds as well as the name and the ask");
        string wiring = PartnerSource(@"Wiring\Wiring.PartnerLinks.cs");
        Check(wiring.Contains("Delegable = false") && wiring.Contains("OwnDesk = true") && wiring.Contains("Steps = PartnerText.Steps()") && Regex.Matches(wiring, @"catch \(Exception e\)").Count >= 5
              && wiring.Contains("TechBridges.PartnerSessions = Hold;") && wiring.Contains("TechBridges.PartnerSessions = null;"), "partners: the talks are not delegable, held at the owner's own desk, every callback guarded");
        string links = PartnerSource(@"Wiring\Wiring.SectorLinks.cs");
        Check(links.Contains("PartnerLinks.Connect();") && links.Contains("PartnerLinks.Disconnect();"), "partners: the talks are connected and disconnected with the sector's sessions");
        string bridges = PartnerSource(@"Tech\TechBridges.cs");
        Check(bridges.Contains("public static Action<bool> PartnerSessions;") && bridges.Contains("PartnerSessions = null;") && bridges.Contains("PartnerSessions?.Invoke(on);"), "partners: the session's bridge is told, and cleared with the rest");
        // the session's definition is whole
        var def = new SessionDef { Id = "tech_partner", Types = new[] { "x" }, Apply = (a, c) => new SessionOutcome(), Steps = PartnerText.Steps(), EveryDays = 1, DesksLeast = 1, Delegable = false };
        Check(SessionRules.Whole(def) && def.Steps.Length == 4 && def.Steps.All(st => st.Choices.Length == 3 && st.Choices.All(c => c.Minutes >= 0)), "partners: the talks are four steps of three choices and the sessions' rules take them");
        Check(PartnerCatalogue.BaseMinutes + def.Steps.Sum(st => st.Choices.Max(c => c.Minutes)) == 120 && PartnerCatalogue.BaseMinutes + def.Steps.Sum(st => st.Choices.Min(c => c.Minutes)) == 30,
            "partners: a sitting takes from half an hour to two hours of the game's own time");
        // the books
        string[] keys = { "share", "fee", "advance", "costs", "return" };
        BizLine[] lines = { BizLine.Cost, BizLine.Cost, BizLine.Capital, BizLine.Takings, BizLine.Capital };
        for (int i = 0; i < keys.Length; i++)
        {
            string key = "reallife_transaction_tech_partner_" + keys[i];
            Check(BizLines.Of(key) == lines[i] && game.Contains("\"" + key + "\""), "partners: " + keys[i] + " is booked as " + lines[i] + " and the game file says so");
        }
        Check(PartnerSource(@"Tech\Firms\FirmsGame.cs").Contains("type == PartnerGame.CostsKey"), "partners: the costs a partner carries are counted with the tech sector's takings");
        string settings = PartnerSource(@"Core\Settings.cs") + PartnerSource(@"Core\RealLifeOverhaulMod.cs") + PartnerSource(@"Meta\OptionsTree.cs") + PartnerSource(@"Meta\FeatureList.cs") + PartnerSource(@"Meta\FeatureCities.cs");
        Check(settings.Contains("TechPartnersId = \"tech_partners\"") && settings.Contains("public static bool TechPartners = true;") && settings.Contains("TechPartners = Bool(modId, TechPartnersId, TechPartners);")
              && settings.Contains("AddToggle(Settings.TechPartnersId, \"reallife_tech_partners_enabled\"") && settings.Contains("S(\"partners\").For(\"tech_partners\").Opt(\"tech_partners\", \"living_firms\", \"living_desks\")")
              && settings.Contains("Tech.PartnerGuide.Register();") && settings.Contains("new Line(\"tech_partners\", CityScope.AnyCity"), "partners: the option is there, on by default, under the firms, in the Guide and in the cities' list");
    }

    // ---------------------------------------------------------------- the words

    private static void PartnerTextChecks()
    {
        string en = System.IO.File.ReadAllText(SourcePath(@"..\Locales\en.json"));
        var keys = new SortedSet<string>(StringComparer.Ordinal);
        foreach (string[] group in new[] { PartnerText.HelpKeys, PartnerText.BringsKeys, PartnerText.CostsKeys, PartnerText.TermKeys, PartnerText.StepKeys, PartnerText.MoodKeys, PartnerText.SignedKeys,
                                           PartnerText.RefusedNameKeys, PartnerText.RefusedAskKeys, PartnerText.RefusedLuckKeys, PartnerText.ExtraKeys, PartnerText.EndKeys.Skip(1).ToArray(), PartnerText.EndMoneyKeys.Skip(1).ToArray(), PartnerWhy.Keys })
        {
            foreach (string key in group)
            {
                keys.Add(key);
            }
        }
        foreach (string key in PartnerText.HelpKeys.Concat(PartnerText.BringsKeys).Concat(PartnerText.CostsKeys).Concat(PartnerText.TermKeys))
        {
            keys.Add(key + "_trade");
        }
        foreach (string file in new[] { @"Tech\TechDirector.Partners.cs", @"Tech\TechDirector.PartnerDesk.cs", @"Wiring\Wiring.PartnerLinks.cs", @"Tech\Partners\PartnerGame.cs", @"Tech\Partners\PartnerGuide.cs",
                                         @"Tech\Partners\PartnerCatalogue.cs", @"Tech\Partners\PartnerText.cs" })
        {
            string text = PartnerSource(file);
            foreach (Match m in Regex.Matches(text, "\"(reallife_(?:tech_partner|tech_desk_partner|transaction_tech_partner|tech_partners|guide_tech_partners|meta_title_tech_partners)[a-z0-9_]*)\""))
            {
                keys.Add(m.Groups[1].Value);
            }
            foreach (Match m in Regex.Matches(text, "\\bPd \\+ \"([a-z0-9_]+)\""))
            {
                keys.Add("reallife_tech_desk_partner_" + m.Groups[1].Value);
            }
        }
        foreach (string suffix in new[] { "share", "fee", "advance", "costs", "return" })
        {
            keys.Add("reallife_transaction_tech_partner_" + suffix + "_label");
        }
        foreach (string key in new[] { "reallife_opt_sec_partners", "reallife_opt_tip_tech_partners", "reallife_guide_tech_partners_about", "reallife_guide_tech_partners", "reallife_tech_partners_enabled",
                                       "reallife_tech_desk_partner_title", "reallife_tech_desk_partner_about", "reallife_tech_desk_partner_subject", "reallife_tech_partner_news_signed" })
        {
            keys.Add(key);
        }
        bool extras = true;
        for (int b = 0; b < PartnerCatalogue.Terms; b++)
        {
            extras &= keys.Contains(PartnerText.Extra(b, false)) && keys.Contains(PartnerText.Extra(b, true));
        }
        Check(extras && PartnerText.Extra(PartnerCatalogue.BringsReach, false) != PartnerText.Extra(PartnerCatalogue.BringsReach, true), "partners texts: every kind of signing has its own sentence, a startup's sales alone too");
        var missing = keys.Where(k => !en.Contains("\"" + k + "\":")).ToList();
        Check(missing.Count == 0 && keys.Count > 80, "partners texts: every key of the part (" + keys.Count + ") is in en.json (" + string.Join(", ", missing.Take(3)) + ")");
        var words = new Dictionary<string, string>();
        foreach (string key in keys)
        {
            Match m = Regex.Match(en, "\"" + Regex.Escape(key) + "\": (\"(?:[^\"\\\\]|\\\\.)*\")");
            if (m.Success)
            {
                words[key] = System.Text.Json.JsonSerializer.Deserialize<string>(m.Groups[1].Value);
            }
        }
        var bad = new List<string>();
        foreach (KeyValuePair<string, string> w in words)
        {
            string t = w.Value;
            if (t.Contains(" - ") || t.Contains('–') || t.Contains('—') || t.Contains('!') || t.Contains(';') || t.Contains("  "))
            {
                bad.Add(w.Key);
            }
        }
        Check(bad.Count == 0, "partners texts: no dash, exclamation mark, semicolon or double space in any of them (" + string.Join(", ", bad.Take(3)) + ")");
        var long240 = words.Where(w => (w.Key.Contains("_note_") || w.Key.Contains("_end_") || w.Key.Contains("_signed_") || w.Key.Contains("_refused_") || w.Key.Contains("_why_") || w.Key.Contains("_extra_")
                                         || w.Key.Contains("news_signed")) && w.Value.Length > 240).Select(w => w.Key).ToList();
        Check(long240.Count == 0, "partners texts: no notice is over 240 characters (" + string.Join(", ", long240.Take(3)) + ")");
        // the placeholders each text may hold are the ones its code gives it
        var allowed = new Dictionary<string, string[]>
        {
            { "reallife_tech_desk_partner_signed_", new[] { "partner", "firm", "product", "points", "extra" } },
            { "reallife_tech_desk_partner_refused_", new[] { "partner", "firm", "product", "days" } },
            { "reallife_tech_desk_partner_extra_", new[] { "amount" } },
            { "reallife_tech_desk_partner_why_", new[] { "partner", "amount", "firm", "product" } },
            { "reallife_tech_desk_partner_subject", new[] { "partner", "product" } },
            { "reallife_tech_partner_end_", new[] { "partner", "firm", "product", "amount" } },
            { "reallife_tech_partner_note_", new[] { "partner", "firm", "product", "days", "day", "amount" } },
            { "reallife_tech_partner_why_", new[] { "partner", "product", "day" } },
            { "reallife_tech_partner_news_", new[] { "name", "firm" } }
        };
        var strays = new List<string>();
        foreach (KeyValuePair<string, string> w in words)
        {
            KeyValuePair<string, string[]> rule = allowed.FirstOrDefault(a => w.Key.StartsWith(a.Key, StringComparison.Ordinal));
            if (rule.Key == null)
            {
                continue;
            }
            foreach (Match m in Regex.Matches(w.Value, @"\{([a-z]+)\}"))
            {
                if (!rule.Value.Contains(m.Groups[1].Value))
                {
                    strays.Add(w.Key + " {" + m.Groups[1].Value + "}");
                }
            }
        }
        Check(strays.Count == 0, "partners texts: every placeholder is one its code fills (" + string.Join(", ", strays.Take(3)) + ")");
        bool whole = PartnerText.SignedKeys.All(k => words[k].Contains("{partner}") && words[k].Contains("{product}") && words[k].Contains("{extra}") && words[k].Contains("{points}"))
                     && PartnerText.RefusedNameKeys.Concat(PartnerText.RefusedAskKeys).Concat(PartnerText.RefusedLuckKeys).All(k => words[k].Contains("{partner}") && words[k].Contains("{product}") && words[k].Contains("{days}"));
        Check(whole, "partners texts: a signing names the partner, the product and the points, a refusal the partner, the product and the days");
        Check(PartnerText.SignedKeys.Distinct().Count() == 4 && PartnerText.SignedKeys.Select(k => words[k]).Distinct().Count() == 4 && PartnerText.RefusedNameKeys.Select(k => words[k]).Distinct().Count() == 3
              && PartnerText.RefusedAskKeys.Select(k => words[k]).Distinct().Count() == 3 && PartnerText.RefusedLuckKeys.Select(k => words[k]).Distinct().Count() == 3, "partners texts: the lines the player sees more than once come in several words");
        bool picks = true;
        var seen = new HashSet<string>();
        for (int day = 0; day < 400; day++)
        {
            string k = PartnerText.Pick(PartnerText.SignedKeys, 7, 3, day);
            picks &= k == PartnerText.Pick(PartnerText.SignedKeys, 7, 3, day) && PartnerText.SignedKeys.Contains(k);
            seen.Add(k);
        }
        Check(picks && seen.Count == PartnerText.SignedKeys.Length, "partners texts: a line is picked by seed, product and day, the same every time, and all of them come up");
        for (int end = 1; end < PartnerEnd.Count; end++)
        {
            Check(PartnerText.EndKey(end, false).Length > 0 && PartnerText.EndKey(end, true).Length > 0 && PartnerText.EndKey(end, true) != PartnerText.EndKey(end, false)
                  && words[PartnerText.EndKey(end, true)].Contains("{amount}") && !words[PartnerText.EndKey(end, false)].Contains("{amount}"), "partners texts: end " + end + " has a line with a sum and a line without");
        }
        Check(PartnerText.EndKey(0, true) == string.Empty && PartnerText.EndKey(99, false) == string.Empty, "partners texts: no end, no line");
        string tip = words["reallife_opt_tip_tech_partners"];
        Check(tip.Length <= 190 && tip.Split(' ').Length <= 32, "partners texts: the option's tip is at most 32 words and 190 characters (" + tip.Split(' ').Length + ", " + tip.Length + ")");
        // the Guide page: every fact it names is filled by the part's guide, and every fact is used
        string guide = PartnerSource(@"Tech\Partners\PartnerGuide.cs");
        var named = new HashSet<string>(Regex.Matches(words["reallife_guide_tech_partners"], @"\{(partners_[a-z_]+)\}").Cast<Match>().Select(m => m.Groups[1].Value));
        var filled = new HashSet<string>(Regex.Matches(guide, "\\.Fact\\(\"(partners_[a-z_]+)\"").Cast<Match>().Select(m => m.Groups[1].Value));
        Check(named.Count > 10 && named.SetEquals(filled), "partners texts: the Guide page and the part's guide agree on their facts (" + string.Join(", ", named.Except(filled).Concat(filled.Except(named)).Take(3)) + ")");
        Check(Regex.Matches(words["reallife_guide_tech_partners"], "<b>([^<]+)</b>").Cast<Match>().All(m => en.Contains("\": \"" + m.Groups[1].Value + "\"")), "partners texts: every name the Guide page puts in bold is a text of the mod");
    }
}

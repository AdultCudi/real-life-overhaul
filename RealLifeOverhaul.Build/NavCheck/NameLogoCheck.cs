using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using RealLifeOverhaul;

// A logo for a name the game has none for (Core/NameLogoRules.cs, with Core/NameLogos.cs over the sources). The game shows its
// "not found" picture, a question mark on a white oval, on every billboard and sign of a business whose name is in none of its
// logo files, as the names the mod gives its shops and leases are: which businesses want a logo of the mod's making, how a name
// looks (the same every time, readable, one of the game's fonts and a usable shape), and over the sources that only such a
// name is drawn, as no player's business and into the game's temporary folder, that nothing of the game's registrations or files
// is written, that a stand-in left in the game's cache is taken out again, and that the billboards and signs are drawn again.
internal static partial class Program
{
    private static void NameLogos()
    {
        Check(NameLogoRules.Wants("Ridge Tobacco", "ba:businesstype_retail", false, false) && !NameLogoRules.Wants("Ridge Tobacco", "ba:businesstype_retail", true, false)
              && !NameLogoRules.Wants("Ridge Tobacco", "ba:businesstype_retail", false, true) && !NameLogoRules.Wants("", "ba:businesstype_retail", false, false)
              && !NameLogoRules.Wants("  ", "ba:businesstype_retail", false, false) && !NameLogoRules.Wants(null, "ba:businesstype_retail", false, false)
              && !NameLogoRules.Wants("Ridge Tobacco", NameLogoRules.NoBusiness, false, false),
            "logos: a named business that is not to let, empty or the player's wants a logo; the player's own is the game's to draw");
        var shapes = new List<string> { "notfound", "", "bank2", null, "school1", "lawfirm1" };
        string[] names = { "Ridge Tobacco", "The Cigar Box", "Elm Smoke Shop", "Hill and Pipe", "Grove Tobacconist", "Cedar Cigars", "Scoop Street", "Leaf and Kettle", "x" };
        bool same = true, usable = true, reads = true, looks = true;
        var picked = new HashSet<string>();
        var grounds = new HashSet<int>();
        foreach (string name in names)
        {
            FrontStyle a = NameLogoRules.Style(name, shapes);
            FrontStyle b = NameLogoRules.Style(name, new List<string>(shapes));
            same &= a.Shape == b.Shape && a.Font == b.Font && a.BackR == b.BackR && a.TextG == b.TextG && a.MarkB == b.MarkB;
            usable &= a.Shape == "bank2" || a.Shape == "school1" || a.Shape == "lawfirm1";
            reads &= Math.Abs(NameLogoRules.Light(a.BackR, a.BackG, a.BackB) - NameLogoRules.Light(a.TextR, a.TextG, a.TextB)) >= 0.4f
                     && Math.Abs(NameLogoRules.Light(a.BackR, a.BackG, a.BackB) - NameLogoRules.Light(a.MarkR, a.MarkG, a.MarkB)) >= 0.15f;
            looks &= a.Font == 0 || a.Font == 3 || a.Font == 4;
            picked.Add(a.Shape);
            grounds.Add((int)(a.BackR * 100) * 1000 + (int)(a.BackG * 100));
        }
        Check(same && usable && looks, "logos: a name's look is the same every time, with a usable shape (never the game's \"not found\" one) and one of the game's fonts");
        Check(reads, "logos: the lettering and the mark read against the ground, in every colour the palette gives a name");
        Check(picked.Count >= 2 && grounds.Count >= 4, "logos: the names the mod gives its shops do not all look alike");
        bool every = true;
        for (int look = 0; look < NameLogoRules.Looks; look++)
        {
            // every palette entry is reachable: some name hashes to it
            bool found = false;
            for (int n = 0; n < 4000 && !found; n++)
            {
                found = NameLogoRules.Hash("name " + n) % NameLogoRules.Looks == (uint)look;
            }
            every &= found;
        }
        Check(every, "logos: every look of the palette is given to some name");
        Check(NameLogoRules.Style("Ridge Tobacco", null).Shape == NameLogoRules.Fallback && NameLogoRules.Style("Ridge Tobacco", new List<string> { "notfound", "" }).Shape == NameLogoRules.Fallback
              && NameLogoRules.Style(null, shapes).Shape != null,
            "logos: with no usable shape the game's own headquarters shape is drawn, and no name is too odd to look");

        string core = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts\Core"));
        string logos = File.Exists(Path.Combine(core, "NameLogos.cs")) ? Code(File.ReadAllText(Path.Combine(core, "NameLogos.cs"))) : null;
        Check(logos != null, "logos: the source is where it was");
        if (logos == null)
        {
            return;
        }
        Check(Regex.IsMatch(logos, @"BusinessLogoGenerator\.Create\(\s*want\.Name\s*,\s*settings\s*,\s*want\.Path\s*,\s*false\s*,") && logos.Contains("Application.temporaryCachePath")
              && !Regex.IsMatch(logos, @"\b(GetPlayerBusinessLogoPath|PlayerPrefs|SaveHook|persistentDataPath|streamingAssetsPath)\b"),
            "logos: drawn as no player's business into the game's temporary folder, and nothing of the save, the player's logos or the game's own files is written");
        Check(!Regex.IsMatch(logos, @"\.(BusinessName|RentedByPlayer|AvailableForRent|businessTypeName|logoSettings|signAppearanceSettings)\s*=(?!=)"),
            "logos: no registration of the game's is ever written");
        Check(logos.Contains("NameLogoRules.Wants(") && logos.Contains("Seen.Add(") && logos.Contains("HasLogo(") && logos.Contains("IsValidAddressableKey"),
            "logos: only a name the game has no logo for, and each distinct name looked at once, is drawn");
        Check(Regex.IsMatch(logos, @"void Undo\(Want want\)[\s\S]*?_cache\.Remove\(key\)") && Regex.IsMatch(logos, @"void Forget\(\)[\s\S]*?Undo\(_making\)") && logos.Contains("GiveUp"),
            "logos: a stand-in the logo maker never replaced is taken out of the game's cache, when the logo is given up and when the city goes");
        Check(Regex.IsMatch(logos, @"void Redraw\([\s\S]*?UpdateBillboardsFromBusiness\(name\)[\s\S]*?FrontSigns\.Refresh\("),
            "logos: the billboards showing the business and the signs of its buildings are drawn again once the picture is in");
        string hostFile = Path.Combine(core, "SpecialNames.cs");
        string host = File.Exists(hostFile) ? Code(File.ReadAllText(hostFile)) : "";
        Check(host.Contains("NameLogos.Keep();") && host.Contains("NameLogos.Forget();"), "logos: kept once a second beside the fronts, and let go as the city goes");
    }
}

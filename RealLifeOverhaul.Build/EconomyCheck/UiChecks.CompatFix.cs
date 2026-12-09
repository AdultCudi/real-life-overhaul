using System;
using RealLifeOverhaul.Ui;

// The interface's compatibility and face fixes of review 45: an app another mod registered that the phone refused is not asked again every second, a
// foreign window's four lists leave together, the designer's hint panel is hidden only while the kit shows the designer, a rival's staff are read
// afresh each time the window opens, the dealer's search answers for the cars on their way, and a new save forgets every face told in the last.
// Run alone with --ui-compat; the whole kit's checks (--ui) run it too.
internal static partial class Program
{
    private static void UiCompatFixChecks()
    {
        string kit = ModSource(@"Ui\Compat\KitForOtherMods.cs"), pages = ModSource(@"Ui\Shell\ShellPages.cs"), windows = ModSource(@"Ui\Compat\UiForeignWindows.cs");
        Check(kit.Contains("out bool again") && kit.Contains("e.GaveUp = e.App == null && !again;") && kit.Contains("Apps[i].App == null && !Apps[i].GaveUp") && MethodText(kit, "internal static void Remove(").Contains("e.GaveUp = false;")
              && !kit.Contains("out bool _"),
            "compat: an app the phone refused for good is not put on again every second, and a new city or a switch back on asks once more");
        Check(pages.Contains("p.App == null && !p.GaveUp") && pages.Contains("p.GaveUp = p.App == null && !again;") && MethodText(pages, "private static void Take(").Contains("p.GaveUp = false;") && !pages.Contains("out bool _"),
            "compat: a page of the mod's own that the phone refused is not put on again every second either");
        string drop = MethodText(windows, "private static void Drop(int i)"), back = MethodText(windows, "private static void PutBack(int i)");
        Check(drop.Contains("Open.RemoveAt(i);") && drop.Contains("WasOverride.RemoveAt(i);") && drop.Contains("WasOrder.RemoveAt(i);") && drop.Contains("LiftedTo.RemoveAt(i);") && drop.Contains("PutBack(i);")
              && back.Contains("Open[i].sortingOrder == LiftedTo[i]") && MethodText(windows, "public static void Release()").Contains("PutBack(i);"),
            "compat: a foreign window that closes leaves all four lists, so the next one is never read against its order, and it is put back only while it still stands where it was lifted");

        string game = ModSource(@"Ui\Designer\DesignerGame.cs"), kits = ModSource(@"Ui\Designer\DesignerKits.cs"), host = ModSource(@"Ui\Host\UiGameHost.cs"), hints = ModSource(@"Ui\HudScreens\HudHints.cs");
        Check(!game.Contains("HudHints.Keep(true)") && kits.Contains("IUiGameShownTo") && kits.Contains("public void Shown(bool shown) => HudHints.Keep(shown);") && MethodText(host, "private void Shown(bool shown)").Contains("(_screen as IUiGameShownTo)?.Shown(shown);")
              && MethodText(hints, "public static void End()").Contains("_kept = false;"),
            "designer hints: the game's hint panel is hidden only while the kit shows the designer (it follows the host's shown state, whichever way that ends), never by the game's open event alone");

        string rival = ModSource(@"Ui\Employees\RivalStaffScreen.cs"), build = MethodText(rival, "private void Build()"), offered = MethodText(rival, "private void Offered(");
        Check(build.Contains("!ReferenceEquals(listed, _listed)") && build.Contains("_asks.Clear();") && build.Contains("_chosen = 0;") && build.Contains("_offerOf = null;") && build.Contains("_m.Table.Offset = 0f;")
              && offered.Contains("PaidWage.NowMoney(ask.Person.hourlyWage, ask.Person.id)") && !offered.Contains("Wage = e != null ? PaidWage"),
            "rival staff: each opening of the window reads its people afresh (the first row chosen, the table at its top) and the asking wage is read at today's prices, not those of the first sight");

        string stock = ModSource(@"Ui\Estate\DealerLive.Stock.cs");
        Check(stock.Contains("private static bool Matches(string type, string query)") && stock.Contains("shows &= Matches(car.Type, query);") && stock.Contains("if (!Matches(q.Type, query))"),
            "dealer stock: the search answers for a car on its way as for a car on a lot, so the count and the empty page are right");

        string sources = ModSource(@"Ui\Faces\FaceSources.cs"), faces = ModSource(@"Ui\UiFaces.cs"), told = ModSource(@"Ui\Faces\ContactFaces.cs"), pictures = ModSource(@"Phone\Contacts\ContactPictures.cs");
        string save = MethodText(sources, "internal static void NewSave()"), forgetAll = MethodText(sources, "internal static void Forget()");
        Check(save.Contains("Forget();") && forgetAll.Contains("UiFaces.Clear();") && forgetAll.Contains("ContactFaces.Forget();") && save.Contains("ContactPictures.Retell();") && !forgetAll.Contains("ContactPictures.Retell();") && told.Contains("FaceSources.NewSave();") && !told.Contains("SaveGameManager.Current")
              && MethodText(faces, "public static Sprite Of(").Contains("FaceSources.NewSave();") && MethodText(pictures, "internal static void Retell()").Contains("Tell(p);"),
            "faces: another save forgets every face told in the last (the sources, the facts, the round faces and the contacts told by name) and the mod's own people are told again");
        UiFaceBook.Clear();
        UiFaceBook.KnowGame("Ana Cole");
        UiFaceBook.KnowTraits("Ana Cole", true, 41);
        int before = UiFaceBook.Version;
        UiFaceBook.Clear();
        Check(!UiFaceBook.HasGame("Ana Cole") && !UiFaceBook.TryGet("Ana Cole", out UiFaceFacts gone) && !gone.HasTraits && UiFaceBook.Version != before,
            "faces: clearing the book forgets a name's game picture and traits, and screens shown are laid out again");
    }
}

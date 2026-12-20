using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using RealLifeOverhaul.Tech;

// The support companies' texts and sources: every text the feature names is in the three complete languages with the same {names}, and the sources hold what the rules promise (no
// frame cost, game-free rules, guarded wiring, the option, the Guide entry, both interfaces, the desk, the day's place).
internal static partial class Program
{
    private static readonly string[] SupSourceFiles =
    {
        @"Tech\Support\SupportBridges.cs", @"Tech\Support\SupportCatalogue.cs", @"Tech\Support\SupportFile.cs", @"Tech\Support\SupportGame.cs", @"Tech\Support\SupportGuide.cs",
        @"Tech\Support\SupportRules.cs", @"Tech\Support\SupportRules.Offers.cs", @"Tech\Support\SupportRules.Rivals.cs", @"Tech\Support\SupportStore.cs", @"Tech\Support\SupportCard.cs",
        @"Tech\Support\SupportRules.Plan.cs", @"Tech\Support\SupportPlanViews.cs",
        @"Tech\Support\TechApp.Support.cs", @"Tech\Support\TechDirector.Support.cs", @"Tech\Support\TechDirector.Support.Tests.cs", @"Tech\Support\TechDirector.SupportPage.cs",
        @"Ui\Tech\TechLive.Support.cs", @"Wiring\Wiring.SupportLinks.cs", @"Staffing\StaffTable.Support.cs"
    };

    // The pages of other parts that name a text of the support companies: the competitors' pages and the firm's page of the new interface.
    private static readonly string[] SupNamingFiles = { @"Tech\Firms\TechApp.Rivals.cs", @"Ui\Tech\TechLive.Contracts.cs", @"Ui\Tech\TechLive.FirmPage.cs" };

    // The texts a part of a key stands for: the levels, the customer types, the orders of answering, the team's weeks and the reasons a contract cannot be signed.
    private static readonly string[][] SupFamilies =
    {
        new[] { "reallife_sup_level_", "0", "1", "2" }, new[] { "reallife_sup_seg_", "0", "1", "2" },
        new[] { "reallife_sup_policy_", "0", "1", "2", "0_trade", "1_trade", "2_trade" }, new[] { "reallife_sup_mode_", "0", "1", "2", "0_trade", "1_trade", "2_trade" },
        new[] { "reallife_sup_why_", "none", "gone", "late", "full", "nobody" }
    };

    // The texts named by a rule elsewhere: the business type and the firm kind, the roles, the staff table's place, the transactions with their labels, the statement's rows, the option's
    // tip and section, and the Guide page.
    private static readonly string[] SupNamedElsewhere =
    {
        "reallife:businesstype_supportcompany", "reallife_tech_firm_support", "reallife_tech_mkt_roles_first_support", "reallife_tech_mkt_team_builders_support",
        "reallife_talent_role_support_agent", "reallife_talent_role_support_team_lead", "reallife_talent_role_support_engineer", "reallife_staff_place_support_company",
        "reallife_staff_about_support_company", "reallife_transaction_tech_support_fee", "reallife_transaction_tech_support_fee_label", "reallife_transaction_tech_support_recharge",
        "reallife_transaction_tech_support_recharge_label", "reallife_transaction_tech_support_charge", "reallife_transaction_tech_support_charge_label", "reallife_books_tech_support",
        "reallife_books_tech_support_recharge", "reallife_opt_tip_tech_support", "reallife_opt_sec_techsupport", "reallife_meta_title_tech_support", "reallife_guide_tech_support",
        "reallife_guide_tech_support_about"
    };

    // Every text key the support companies' sources name, the families written out.
    private static SortedSet<string> SupKeys()
    {
        var keys = new SortedSet<string>(StringComparer.Ordinal);
        foreach (string file in SupSourceFiles.Concat(SupNamingFiles))
        {
            foreach (Match m in Regex.Matches(ModSource(file), "\"(reallife_(?:sup|staff_sup)_[a-z0-9_]+)\""))
            {
                string key = m.Groups[1].Value;
                string[] family = Array.Find(SupFamilies, f => f[0] == key);
                if (family == null)
                {
                    keys.Add(key);
                    continue;
                }
                for (int i = 1; i < family.Length; i++)
                {
                    keys.Add(key + family[i]);
                }
            }
        }
        foreach (string key in ModSource(@"Core\RealLifeOverhaulMod.cs").Contains("\"reallife_sup_opt\"") ? new[] { "reallife_sup_opt" } : new string[0])
        {
            keys.Add(key);
        }
        foreach (string key in SupNamedElsewhere)
        {
            keys.Add(key);
        }
        return keys;
    }

    private static string SupNames(string text)
    {
        var names = new SortedSet<string>(StringComparer.Ordinal);
        foreach (Match m in Regex.Matches(text ?? string.Empty, @"\{([a-z_0-9]+)\}"))
        {
            names.Add(m.Groups[1].Value);
        }
        return string.Join(",", names);
    }

    private static void SupTexts()
    {
        SortedSet<string> keys = SupKeys();
        Dictionary<string, string> en = LocaleFile("en"), pt = LocaleFile("pt"), zh = LocaleFile("zh-cn");
        string lacking = string.Empty, names = string.Empty, style = string.Empty, same = string.Empty;
        foreach (string key in keys)
        {
            bool inEn = en.TryGetValue(key, out string english), inPt = pt.TryGetValue(key, out string portuguese), inZh = zh.TryGetValue(key, out string chinese);
            if (!inEn || !inPt || !inZh || string.IsNullOrWhiteSpace(english) || string.IsNullOrWhiteSpace(portuguese) || string.IsNullOrWhiteSpace(chinese))
            {
                lacking += (lacking.Length < 200 ? key + (inEn ? string.Empty : " en") + (inPt ? string.Empty : " pt") + (inZh ? string.Empty : " zh-cn") + "; " : string.Empty);
                continue;
            }
            if (SupNames(english) != SupNames(portuguese) || SupNames(english) != SupNames(chinese))
            {
                names += names.Length < 200 ? key + "; " : string.Empty;
            }
            bool guide = key == "reallife_guide_tech_support";
            if (english.Contains('!') || english.Contains('\u2014') || english.Contains('\u2013') || english.Contains(" - ") || (!guide && english.Contains("  ")))
            {
                style += style.Length < 200 ? key + "; " : string.Empty;
            }
            if (english.Length > 12 && !key.StartsWith("reallife:", StringComparison.Ordinal) && (english == portuguese || english == chinese))
            {
                same += same.Length < 200 ? key + "; " : string.Empty;
            }
        }
        Check(keys.Count >= 190 && lacking.Length == 0, "support texts: every text the feature names is in en, pt and zh-cn (" + keys.Count + " keys" + (lacking.Length > 0 ? "; lacking " + lacking : string.Empty) + ")");
        Check(names.Length == 0, "support texts: each text has the same {names} in the three languages" + (names.Length > 0 ? " (" + names + ")" : string.Empty));
        Check(style.Length == 0, "support texts: the English has no exclamation mark and no dash as punctuation" + (style.Length > 0 ? " (" + style + ")" : string.Empty));
        Check(same.Length == 0, "support texts: no sentence is left in English in another language" + (same.Length > 0 ? " (" + same + ")" : string.Empty));
        // nothing is left in the files that the feature does not name any more
        string unused = string.Empty;
        foreach (string key in en.Keys)
        {
            if ((key.StartsWith("reallife_sup_", StringComparison.Ordinal) || key.StartsWith("reallife_staff_sup_", StringComparison.Ordinal)) && !keys.Contains(key))
            {
                unused += unused.Length < 200 ? key + "; " : string.Empty;
            }
        }
        Check(unused.Length == 0, "support texts: no text of the feature is left that nothing names" + (unused.Length > 0 ? " (" + unused + ")" : string.Empty));
        // what the game shows in a notification is short enough for it
        string longOnes = string.Empty;
        foreach (string key in keys)
        {
            bool notice = key.StartsWith("reallife_sup_note_", StringComparison.Ordinal) || key.StartsWith("reallife_sup_test_", StringComparison.Ordinal)
                          || key.StartsWith("reallife_sup_why_", StringComparison.Ordinal) || key.StartsWith("reallife_sup_desk_", StringComparison.Ordinal);
            foreach (Dictionary<string, string> texts in new[] { en, pt, zh })
            {
                if (notice && texts.TryGetValue(key, out string said) && said.Length > 240)
                {
                    longOnes += longOnes.Length < 200 ? key + " (" + said.Length + "); " : string.Empty;
                }
            }
        }
        Check(longOnes.Length == 0, "support texts: a notice is at most 240 characters in each language" + (longOnes.Length > 0 ? ": " + longOnes : string.Empty));
        // the option's label fits the options page, and the business type is called the same wherever a text names it
        bool label = en.TryGetValue("reallife_sup_opt", out string option) && option.Length <= 60 && option.Split(' ').Length <= 9;
        Check(label, "support texts: the option's label is at most nine words and sixty characters");
        // the Guide page prints the catalogue's figures: every {name} in it is a fact the entry gives, in each language
        string guideSource = ModSource(@"Tech\Support\SupportGuide.cs");
        var facts = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match m in Regex.Matches(guideSource, "\\.Fact\\(\"([a-z_0-9]+)\""))
        {
            facts.Add(m.Groups[1].Value);
        }
        string unknown = string.Empty, idle = string.Empty;
        var used = new HashSet<string>(StringComparer.Ordinal);
        foreach (Dictionary<string, string> texts in new[] { en, pt, zh })
        {
            if (!texts.TryGetValue("reallife_guide_tech_support", out string page))
            {
                continue;
            }
            foreach (Match m in Regex.Matches(page, @"\{([a-z_0-9]+)\}"))
            {
                used.Add(m.Groups[1].Value);
                unknown += facts.Contains(m.Groups[1].Value) || unknown.Contains(m.Groups[1].Value) ? string.Empty : m.Groups[1].Value + " ";
            }
        }
        foreach (string fact in facts)
        {
            idle += used.Contains(fact) ? string.Empty : fact + " ";
        }
        Check(facts.Count >= 30 && unknown.Length == 0 && idle.Length == 0,
            "support texts: the Guide page's figures are the entry's facts, each used and none missing" + (unknown.Length > 0 ? " (no fact: " + unknown + ")" : string.Empty)
            + (idle.Length > 0 ? " (not used: " + idle + ")" : string.Empty));
    }

    // The sector's own page of a firm, which a support company has too where a page shows a firm of any kind: its team is its agents, and it is asked for nobody who builds.
    private static void SupSectorPage()
    {
        var fmt = new SectorWords();
        SectorFile world = SectorFresh(3);
        var ff = new FirmsFile { Seed = 3 };
        var with = new SectorPlace { Place = "s", Name = "Helpline", Kind = (int)FirmKind.Support, Crew = SupCrew(5, 1, 0, 1), Team = new SectorTeam { People = 7, Support = 6, Sellers = 1 } };
        var without = new SectorPlace { Place = "s", Name = "Helpline", Kind = (int)FirmKind.Support, Crew = SupCrew(0, 0, 0, 1), Team = new SectorTeam { People = 1, Sellers = 1 } };
        var nobody = new SectorPlace { Place = "s", Name = "Helpline", Kind = (int)FirmKind.Support, Crew = SupCrew(0), Team = new SectorTeam { People = 0 } };
        StudioScreen a = SectorViews.Firm(world, ff, with, 10, fmt), b = SectorViews.Firm(world, ff, without, 10, fmt), c = SectorViews.Firm(world, ff, nobody, 10, fmt);
        ViewLine team = null;
        int teamLines = 0, others = 0;
        foreach (ViewSection sec in a.Sections)
        {
            foreach (ViewLine line in sec.Lines)
            {
                bool mine = line.Key == "reallife_tech_mkt_team_builders_support";
                team = mine ? line : team;
                teamLines += sec.TitleKey == "reallife_tech_mkt_sec_team" ? 1 : 0;
                others += line.Key.StartsWith("reallife_tech_mkt_team_", StringComparison.Ordinal) && !mine ? 1 : 0;
            }
        }
        Check(team != null && team.Tone == ViewTone.Plain && Array.IndexOf(team.Pairs, "count") >= 0 && team.Pairs[Array.IndexOf(team.Pairs, "count") + 1] == "5" && teamLines == 1 && others == 0,
            "support pages: on the sector's page of a firm a support company's team is its agents alone (no line asks it for engineers, testers or sellers)");
        Check(a.Next.Key != "reallife_tech_mkt_next_hire_builder" && a.Next.Key != "reallife_tech_mkt_next_hire_first" && b.Next.Key == "reallife_tech_mkt_next_hire_builder"
              && c.Next.Key == "reallife_tech_mkt_next_hire_first" && b.Next.Tone == ViewTone.Bad && SectorViews.FirstRoles((int)FirmKind.Support) == "reallife_tech_mkt_roles_first_support",
            "support pages: that page says nobody does the firm's work only while no agent worked (" + a.Next.Key + "), and names the roles a support company hires first");
    }

    private static void SupSources()
    {
        string all = string.Concat(SupSourceFiles.Select(ModSource));
        Check(SupSourceFiles.All(f => ModSource(f).Length > 0) && !Regex.IsMatch(all, @"\b(void|IEnumerator)\s+(Update|LateUpdate|FixedUpdate|OnGUI)\s*\(") && !all.Contains("StartCoroutine")
              && !all.Contains("InvokeRepeating"), "support sources: nothing of the feature has an Update or a coroutine, so nothing runs a frame");
        string rules = ModSource(@"Tech\Support\SupportCatalogue.cs") + ModSource(@"Tech\Support\SupportFile.cs") + ModSource(@"Tech\Support\SupportRules.cs")
                       + ModSource(@"Tech\Support\SupportRules.Offers.cs") + ModSource(@"Tech\Support\SupportRules.Rivals.cs") + ModSource(@"Tech\Support\SupportStore.cs")
                       + ModSource(@"Tech\Support\SupportCard.cs") + ModSource(@"Tech\Support\SupportRules.Plan.cs") + ModSource(@"Tech\Support\SupportPlanViews.cs")
                       + ModSource(@"Staffing\StaffTable.Support.cs");
        Check(!rules.Contains("UnityEngine") && !rules.Contains("BuildingRegistration") && !rules.Contains("using UI.") && !rules.Contains("Settings.") && !rules.Contains("SaveGameManager")
              && !rules.Contains("DateTime") && !rules.Contains("System.Random") && !rules.Contains("using System.Linq"),
            "support sources: the rules, the catalogue, the store and the views know no Unity or game type, read no option, no clock and no dice of their own, and use no LINQ");
        // the desk sessions: each callback guarded, the review a manager can hold, the talks the owner's alone, both at the owner's own desk of a support company and taken out when the part stops
        string links = ModSource(@"Wiring\Wiring.SupportLinks.cs"), sector = ModSource(@"Wiring\Wiring.SectorLinks.cs");
        int callbacks = Regex.Matches(links, @"private static (string|int|SessionOutcome) (QueuePick|QueueBlocked|TalksBlocked|TalksRefuses|TalksPick|TalksSubject|QueueApply|TalksApply)\(").Count;
        Check(callbacks == 8 && Occurs(links, "catch (Exception e)") == 9 && Regex.Matches(links, @"Fault\(""SupportLinks\.").Count == 9 && Occurs(links, "OwnDesk = true") == 2
              && Occurs(links, "DesksLeast = 1") == 2 && links.Contains("Delegable = true") && links.Contains("Delegable = false")
              && links.Contains("private static readonly string[] Types = { TechTypes.SupportCompany };") && links.Contains("EveryDays = SupportCatalogue.BoostDays")
              && links.Contains("SessionRegistry.Remove(QueueId);") && links.Contains("SessionRegistry.Remove(TalksId);") && links.Contains("SupportBridges.Reset();")
              && sector.Contains("SupportLinks.Connect();") && sector.Contains("SupportLinks.Disconnect();"),
            "support sources: each session callback is guarded and calls the wiring's Fault; the weekly queue review can be held by a manager, the contract talks by the owner alone, both at "
            + "the owner's own desk of a support company, and both are taken out when the part stops");
        string team = ModSource(@"Wiring\Wiring.SessionLinks.cs");
        Check(team.Length > 0 && !team.Contains("SupportCompany") && ModSource(@"Wiring\Wiring.FlareSessionLinks.cs").Contains("TechTypes.SupportCompany")
              && ModSource(@"Wiring\Wiring.FamilyVisitLinks.cs").Contains("TechTypes.SupportCompany") && ModSource(@"Wiring\Wiring.BoardLinks.cs").Contains("TechTypes.SupportCompany")
              && ModSource(@"Wiring\Wiring.ExitLinks.cs").Contains("TechTypes.SupportCompany"),
            "support sources: the queue review is the support company's weekly team session (the product firms' weekly meeting is not held there), and the sessions of every office are");
        // the part: under its option and the firms part, saved with the rest, its day inside the firms' day before the products sell and before the rivals' own day
        string main = ModSource(@"Tech\TechDirector.cs"), firms = ModSource(@"Tech\TechDirector.Firms.cs"), director = ModSource(@"Tech\Support\TechDirector.Support.cs");
        int begin = firms.IndexOf("SupportBegin(day);", StringComparison.Ordinal), rivalsDay = firms.IndexOf("SectorDayBegin(day, cycle);", StringComparison.Ordinal),
            sell = firms.IndexOf("SupportHandled(p.Id));", StringComparison.Ordinal);
        Check(main.Contains("bool support = Settings.TechSupport && _firmsOn;") && main.Contains("StartSupport();") && main.Contains("StopSupport(true);")
              && main.Contains("WriteSupport(Save.modData);") && main.Contains("nameof(StartSupport)") && firms.Contains("StopSupport(keep);") && begin > 0 && begin < rivalsDay && rivalsDay < sell
              && Occurs(firms, "SupportBegin(day);") == 1 && director.Contains("HotSpots.Slot(\"Tech: day, support\")") && director.Contains("using var support = HotSpots.Time(HotDaySupport);")
              && director.Contains("if (!_supportOn || _support == null)"),
            "support sources: the part starts and stops with its option and the firms part, is saved with the rest, and its day runs once in the firms' day under a hot spot of its own, "
            + "before the rivals' day and before the products sell");
        string sectorDay = ModSource(@"Tech\TechDirector.Sector.cs");
        Check(firms.Contains("FirmsRules.Sell(_firmsFile, file, p, c, c.SupportDays, day, cycle, HostingRate(file.Place), SupportHandled(p.Id))")
              && sectorDay.Contains("SectorRules.Former(_firmsFile, p, day, _sector.YearDays), SupportHandled(p.Id));") && firms.Contains("&& !SupportOnly(p.Id) ? Math.Max(0, p.Share) : 0;")
              && firms.Contains("bool supportOnly = SupportOnly(p.Id);") && ModSource(@"Tech\TechDirector.Assign.cs").Contains("SupportNeed(pr)")
              && ModSource(@"Tech\TechDirector.SectorDesk.cs").Contains("SupportNeed(p)"),
            "support sources: both ways a product sells are handed its support, a product on support only is given no engineering time, and a maker's team is asked for no people "
            + "for a product a support company answers");
        string beginText = MemberText(director, "private void SupportBegin(int day)");
        int mend = beginText.IndexOf("SupportMend(day);", StringComparison.Ordinal), read = beginText.IndexOf("SupportProviders();", StringComparison.Ordinal),
            run = beginText.IndexOf("SupportRules.Day(_support, _firmsFile, _sectorOn ? _sector : null, _supProviders, day, _supDay);", StringComparison.Ordinal);
        Check(mend > 0 && mend < read && read < run && director.Contains("SupportRules.Calm(_sector);") && director.Contains("CatchUpMoves(MoveRules.PartSupport);")
              && MemberText(director, "private void StartSupport()").Contains("int mended = SupportMend(Save.Day);"),
            "support sources: the records are put right before the providers are read, at a load and each day, and the rivals' products are left as they were when the part stops");
        string forget = MemberText(director, "public void ForgetSupport()");
        string guide = ModSource(@"Tech\Support\SupportGuide.cs");
        Check(forget.Contains("StopSupport(false);") && forget.Contains("_support = null;") && forget.Contains("Save?.modData?.Remove(SupportStore.Key);") && forget.Contains("Fault(\"the save tools\", e);")
              && !forget.Contains("StopFirms") && !forget.Contains("StopAll") && guide.Contains(".ResetData(() => TechDirector.Instance?.ForgetSupport())") && !guide.Contains(".Cleanup("),
            "support sources: the save tools forget the support companies' own line alone, and take nothing else of the tech sector with it");
        // the option, its row on the options page, the tests, the feature list and the cities' line
        string settings = ModSource(@"Core\Settings.cs"), mod = ModSource(@"Core\RealLifeOverhaulMod.cs"), tree = ModSource(@"Meta\OptionsTree.cs"), list = ModSource(@"Meta\FeatureList.Economy.cs"),
            cities = ModSource(@"Meta\FeatureCities.cs");
        string[] tests = { "reallife_sup_test_hand", "reallife_sup_test_pool", "reallife_sup_test_offer", "reallife_sup_test_sign", "reallife_sup_test_money" };
        Check(settings.Contains("TechSupportId = \"tech_support\"") && settings.Contains("public static bool TechSupport = true;") && settings.Contains("TechSupport = Bool(modId, TechSupportId, TechSupport);")
              && mod.Contains(".AddToggle(Settings.TechSupportId, \"reallife_sup_opt\", Settings.TechSupport,") && mod.Contains("v => Settings.TechSupport = v)")
              && tree.Contains("S(\"techsupport\").For(\"tech_support\").Opt(\"tech_support\", \"tech_sector\")") && list.Contains("Tech.SupportGuide.Register();")
              && cities.Contains("new Line(\"tech_support\", CityScope.AnyCity,") && tests.All(t => mod.Contains(".AddButton(\"" + t + "\"") && guide.Contains("\"" + t + "\"")),
            "support sources: the option is on by default, read from the settings, a row of the options page and of the feature list, and every test is a button of both");
        Check(guide.Contains("Features.Add(\"tech_support\", \"reallife_meta_title_tech_support\")") && guide.Contains(".About(\"reallife_guide_tech_support_about\").Help(\"reallife_guide_tech_support\")")
              && guide.Contains(".Owns(Settings.TechSupportId)") && guide.Contains(".Data(SupportStore.Key)"), "support sources: the feature's entry owns its option, its save line and its Guide page");
        string testSource = ModSource(@"Tech\Support\TechDirector.Support.Tests.cs");
        Check(Regex.Matches(testSource, @"public void TestSupport(Hand|Pool|Offer|Sign|Money)\(\)").Count == 5 && Occurs(testSource, "if (!SupportTestReady())") == 5
              && testSource.Contains("Notifications.ShowError(\"reallife_sup_test_off\");") && testSource.Contains("\"reallife_sup_test_nofirm\"") && testSource.Contains("\"reallife_sup_test_noproduct\"")
              && testSource.Contains("\"reallife_sup_test_nooffer\"") && testSource.Contains("\"reallife_sup_test_nooffer_open\"") && testSource.Contains("\"reallife_sup_test_noday\""),
            "support sources: each of the five tests works when pressed or says why not");
        // both interfaces draw the director's one card, and every press is the director's
        string app = ModSource(@"Tech\Support\TechApp.Support.cs"), live = ModSource(@"Ui\Tech\TechLive.Support.cs"), page = ModSource(@"Tech\Support\TechDirector.SupportPage.cs");
        string appPages = ModSource(@"Tech\Firms\TechApp.Pages.cs"), liveFirm = ModSource(@"Ui\Tech\TechLive.FirmPage.cs"), liveProducts = ModSource(@"Ui\Tech\TechLive.Products.cs");
        Check(app.Contains("WriteSupportCard(box, _director.SupportProductCard(p));") && app.Contains("WriteSupportCard(box, _director.SupportFirmCard(place));")
              && app.Contains("WriteSupportCard(box, _director.SupportRivalsCard(place));") && live.Contains("SupportCardOf(_d.SupportProductCard(p))") && live.Contains("SupportCardOf(_d.SupportFirmCard(place))")
              && live.Contains("SupportCardOf(_d.SupportRivalsCard(place))") && Occurs(app, "_director.SupportAct(subject, act, ") == 3 && Occurs(live, "_d.SupportAct(subject, act, ") == 4
              && appPages.Contains("WriteSupportProduct(box, p);") && appPages.Contains("WriteSupportFirm(box, firm, day);") && liveProducts.Contains("SupportProductCard(p);")
              && liveFirm.Contains("SupportOverview();") && liveFirm.Contains("SupportSection(left, right, place);"),
            "support sources: the old interface and the new one draw the same card of a product, of a support company and of the city's providers, and every press is the director's one act");
        Check(FirmsCatalogue.MakesProducts[(int)FirmKind.Support] == 0 && Regex.IsMatch(liveFirm, @"if \(m\.K != FirmKind\.Support\)[^\r\n]*\s*\{\s*Add\(TechSection\.Products, ")
              && Occurs(liveFirm, "Add(TechSection.Products, ") == 1,
            "support sources: a support company's side list has no products page, since it makes none");
        Check(app.Contains("GameConfirm.Show(title, body,") && live.Contains("Ask(b.ConfirmTitle, b.ConfirmBody,") && page.Contains("Key = \"reallife_sup_button_end\", Act = SupportActs.End, Arg = pickRunning.Id, Danger = true,"),
            "support sources: ending a client's contract early asks first, on both interfaces");
        string drawn = app + live + ModSource(@"Tech\Support\SupportCard.cs");
        Check(!Regex.IsMatch(drawn, @"(?i)accent|spine|edge ?bar|stripe"), "support sources: no coloured bar is drawn along any edge");
        // a contract is signed at the desk while desk sessions run, and on the page only while they do not; the week's work the same
        string act = MemberText(page, "internal void SupportAct(string subject, int act, int arg)");
        Check(act.Contains("if (c == null || TechBridges.DesksNow())") && act.Contains("if (!TechBridges.DesksNow())") && page.Contains("card.Say(\"reallife_sup_firm_sign_desk\", ViewTone.Plain);")
              && page.Contains("return desks && offered > 0;") && director.Contains("SectorDo(SectorAct.Desk, place, 0);")
              && director.Contains("return SupportSign(c.Id, term, SupportRules.LevelStep(c.Level, step), out key, out pairs);")
              && act.Contains("SupportSign(arg, _supTermAt, SupportRules.LevelStep(c.Level, _supLevelAt), out string key, out string[] pairs)"),
            "support sources: with desk sessions a contract is signed and the week's work set at the firm's desk and the page shows the way there; without them the page's own choices make the same answer");
        // nothing of another player's is touched, and nothing goes over the network
        Check(director.Contains("FirmOf(p.Place) is FirmPlace f && f.File.K != FirmKind.Support") && !all.Contains("GoingPublic.Send") && !all.Contains("NetworkManager") && !all.Contains("Rpc(")
              && ModSource(@"Tech\Sector\SectorFile.cs").Contains("public int SupportMille = 1000;") && !ModSource(@"Tech\Sector\SectorStore.cs").Contains("SupportMille"),
            "support sources: a product is handed over only by the firm that makes it, one of the player's own; nothing of the part is sent to other players, and the rivals' figure is never saved");
        // a firm's move and its kind
        string moves = ModSource(@"Tech\Firms\MoveRules.More.cs"), moveDirector = ModSource(@"Tech\TechDirector.Moves.cs"), types = ModSource(@"Tech\Firms\TechTypes.cs");
        Check(moves.Contains("public SupportFile Support;") && moves.Contains("Support(x.Support, from, to, whole, replaced, ref n);") && moveDirector.Contains("MoveRules.PartSupport")
              && moveDirector.Contains("Support = (parts & MoveRules.PartSupport) != 0 && _supportOn ? _support : null") && types.Contains("SupportCompany"),
            "support sources: the records follow a support company when it moves, and its business type is one of the sector's");
        string start = ModSource(@"Tech\Firms\StartCards.cs"), badge = ModSource(@"Tech\TechDirector.FirmsApp.cs");
        Check(start.Contains("(kind == (int)FirmKind.Support && !Settings.TechSupport)") && badge.Contains("n[0] += SupportWaiting();")
              && director.Contains("TechBridges.TeamWeekAt(place, day, out output, out burnout);") && director.Contains("burnout += SupportRules.QueueBurnout(_support.DeskAt(place, false), day);")
              && main.Contains("TeamWeekOf"),
            "support sources: with the option off the start screen shows no card of the kind; an offer waiting counts on the Tech app's badge; a week on the queue reaches the people's day");
        // the checks themselves are in the suite
        string program = File.ReadAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\RealLifeOverhaul.Build\EconomyCheck\Program.cs")));
        Check(program.Contains("args[0] == \"--support\"") && program.Contains("        Support();   // the support companies"), "support sources: the checks run alone with --support and in the whole suite");
    }
}

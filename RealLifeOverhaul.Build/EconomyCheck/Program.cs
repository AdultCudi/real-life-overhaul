using System;
using System.Collections.Generic;
using RealLifeOverhaul.Economy;

// Checks for the economy's game-free parts. A check that fails prints one line; the last line is
// ALL CHECKS PASSED or the count that failed.
internal static partial class Program
{
    private static int _day;
    private static float _income;
    private static LegalStanding _legal;

    private static void Check(bool ok, string what)
    {
        bool told = !Counted(ok, what);   // counted there; a stopwatch that failed waits for a second look (Shared/SecondLook.cs)
        if (MemMode != 0)
        {
            _memWhat = what;
            if (_run % 100 == 0)
            {
                MemSample();
            }
        }
        if (told)
        {
            _counted++;
            Console.WriteLine("FAIL  " + what);
        }
    }

    /// <summary>One account with settable figures, standing in for the game's loans.</summary>
    private sealed class Account : ICreditAccount
    {
        public float Owed, Cap, Due;
        public string Key => "loans";
        public string NameKey => "name";
        public float Balance => Owed;
        public float Limit => Cap;
        public float PaymentDue => Due;
    }

    private static Account Begin(int day, CreditFile file = null)
    {
        CreditLedger.Close();
        _day = day;
        _income = 0f;
        _legal = default(LegalStanding);
        CreditLedger.Clock = () => _day;
        CreditLedger.Income = () => _income;
        CreditLedger.Legal = () => _legal;
        var account = new Account { Cap = 100000f };
        if (file == null)
        {
            file = new CreditFile();
            CreditScoring.Open(file, new List<LoanView>(), day);
        }
        CreditLedger.Open(file);
        CreditLedger.Register(account);
        CreditLedger.Refresh();
        return account;
    }

    private static int Score()
    {
        CreditLedger.Touch();
        return CreditLedger.Score.Value;
    }

    private static int Main(string[] args)
    {
        if (args.Length >= 1 && args[0] == "--companion")
        {
            CompanionChecks(args.Length == 2 ? args[1] : null);
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--roles-badge")
        {
            RolesBadge48();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--firstdays")
        {
            FirstDaysChecks();   // the first days' checks alone (FirstDaysChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--board-merger")
        {
            BoardMergerAll();   // the boards' talks: merging two cap tables, what the owners say, the sitting, the vote and the save alone (BoardMergerChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--joint-sale")
        {
            JointSaleAll();   // a firm that merged with others is sold with all of them: every one asked, handed over and paid for once, and the save in the middle alone (JointSaleChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--holding")
        {
            HoldingAll();   // the holding company's group, pool and head office alone (HoldingChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--district-tasks")
        {
            DistrictTaskChecks();   // the to-do tasks of the mod's districts put back at a load given a row in the objectives window, alone (DistrictTaskChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--hour-watch")
        {
            HourWatchChecks();   // the game's morning deliveries kept whole, alone (HourWatchChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--company")
        {
            CompanyAll();   // the Company app's new logic and its screens alone (CompanyRunChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 2 && args[0] == "--tycoon-sheet")
        {
            return TycoonSheet(args[1]);
        }
        if (args.Length == 1 && args[0] == "--tycoon-faces")
        {
            TycoonFaceChecks();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--tycoon-baseline")
        {
            Console.WriteLine("OthersHash " + OthersFaces() + "UL");
            return 0;
        }
        if (args.Length == 1 && args[0] == "--platform")
        {
            HostPlatform();   // the mod on a Mac: the log's place, the report's paths, the packs aside, a session's key, the bundles' check, the sources (PlatformChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--ui-shaders")
        {
            UiShaders();   // the shader the interface's text is drawn with on every system, and its check's line (UiShaderChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--fonts")
        {
            FontFallbacks();   // the fonts that draw what the interface's face lacks: the census of the game's fonts, the rules, every language's characters, the sources (FontFallbackChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--versions")
        {
            Versions();   // the version compare, order and key, and What's new's table alone (VersionChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--life-audit")
        {
            LifeAuditChecks();   // the Planner and the Calendar flows alone (LifeAuditChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--photos")
        {
            Photos();   // the Camera and the Gallery alone (PhotoChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--premises")
        {
            PremiseChecks();   // nothing told or asked without what it speaks of, no line twice running, sites on pavement only (PremiseChecks.cs)
            LineNeedRule();    // the rule its lines' needs go through (LineNeedChecks.cs)
            ChessFixes();      // the crossing test the chess scenes share (ChessFixChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--flare-msg")
        {
            FlareMsgChecks();   // Flare's messages in words and its contact faces (FlareMsgChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--flare-empty")
        {
            FlareEmptyChecks();   // Flare's empty home feed says what is true (FlareEmptyChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--flare-round")
        {
            FlareAuditChecks();   // the Flare audit fix's checks alone (FlareAuditChecks.cs, FlareRoundChecks.cs, FlareOrderChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--flare-moments")
        {
            Flare();   // Flare's rules and the life moments: engaged, married, a new job, a car, a diploma, and a business's first open hour (FlareChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--flare-life")
        {
            FlareLifeChecks();   // Flare's moments of life, the second round: the game's diplomas, moving in, a child, the friends' milestones (FlareLifeChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--exchange-house")
        {
            ExchangeHouseChecks();   // the Exchange House: its tower, the pick, the one decision, the desk's numbers, the prospectus draft, the layering and the texts (ExchangeHouseChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--campus-card")
        {
            CampusPageChecks();   // the university's card: the hours alone on its state line, and the run-by line (CampusPageChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--vehicle-panel")
        {
            ItemPanelKeysChecks(UiWords("en"));   // the driving card and where it stands, a hand truck's tiles, Take in manage cargo and a refused press's reason (UiChecks.World.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--ui-cleanup")
        {
            UiCleanupChecks();   // the dead dashboard page kind gone, every decision card's choices lifting (UiChecks.Lift.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--session-card")
        {
            SessionCard();   // the desk session's card: every state of a page, the card closing with the panel and on Esc, the two features at one desk, the keys, the clock (SessionCardChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--hq-desk")
        {
            HqDesk();   // the desk of an HQ: the click at every free desk and a notice that says marked only when it is (HqDeskChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length >= 1 && args[0] == "--hold-meeting")
        {
            HoldMeeting(args.Length == 2 && args[1] == "table");   // "Hold meeting" at the owner's desk: the sessions table, every state, a stuck save, the panel's redraw, the texts (HoldMeetingChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--charts")
        {
            ChartPlotChecks(false);   // every kind of chart with every hard case of values, and the report's EconoView page (UiChecks.ChartPlot.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--hair-fog")
        {
            HairFog();   // hair in a street lamp's haze: the order hair is drawn in against the glow, the option, the log line and the texts alone (HairFogChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--gig-pay")
        {
            GigPay();       // what gigs pay: the table by effort and skill, a day's tiredness, a first week, the earnings of three ways to play, a rota shift's whole wage for work done early (GigPayChecks.cs)
            CareerPay();    // ...and what the professions pay against them (CareerPayChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--small")
        {
            Small();   // sweep 52: the names file's folder and .json, the Open Roles request for a raise, the Campus cards and the careers' events (SmallChecks.cs and its partners)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--real-names")
        {
            RealNames();   // the player's own company names: the file's reading, dealing and limits, the book, the catalogues, the market with and without names, the sources and texts (RealNamesChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--gig-music")
        {
            GigMusic();   // the player's own gig music: the folder's files, limits, order, shuffle, fallback, fade and texts alone (GigMusicChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--ui-screens")
        {
            UiScreenChecks();   // the kit screens' layout checks alone: RLO_UI_ONLY=<screen id> keeps one screen
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--ui-press")
        {
            UiPressAll();   // every command a kit screen lays out is answered by its Press, no range takes another's number, a refused press is written and said (UiPressChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length >= 3 && args[0] == "--construction-debug")
        {
            ConstructionDebug(args[1], float.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture), args.Length > 3 ? args[3] : "en");
            return 0;
        }
        if (args.Length == 1 && args[0] == "--construction-new")
        {
            ConstructionNewChecks();   // the fit-out finish, the height variance, land auctions and offers, rival worth: each over 720 days game-free (ConstructionNewChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--construction-ui")
        {
            ConstructionKitChecks();   // the rules the screen stands on, then the screen
            Environment.SetEnvironmentVariable("RLO_UI_ONLY", "construction");   // the Construction screen's layouts and its presses alone (UiChecks.Construction.cs)
            UiScreenChecks();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--tooltips-ui")
        {
            TooltipChecks();   // the card's placing and words, the customers shared, the days of net worth and the live code's promises (TooltipChecks.cs), then the card's screen
            Environment.SetEnvironmentVariable("RLO_UI_ONLY", "tooltips");
            UiScreenChecks();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--designer-items")
        {
            DesignerItemChecks();   // the RLO fit-out tab, the facts on a tile and the old floor sold back (DesignerItemChecks.cs)
            Environment.SetEnvironmentVariable("RLO_UI_ONLY", "designer");
            UiScreenChecks();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--designer-ui")
        {
            DesignerKitAll();   // the interior designer on the kit: its pages, rules, places, requirements and wiring, then its screen in every state (UiChecks.Designer.cs)
            Environment.SetEnvironmentVariable("RLO_UI_ONLY", "designer");
            UiScreenChecks();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--buildmode-ui")
        {
            BuildModeChecks();   // the rules Build mode stands on, then the kit's face: its layers, designs, places and wiring, then its screen in every state (UiChecks.BuildMode.cs)
            BuildModeKitAll();
            Environment.SetEnvironmentVariable("RLO_UI_ONLY", "build_mode");
            UiScreenChecks();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--other-mods")
        {
            UiForeignChecks();   // another author's mod on the kit's screens (UiForeignChecks.cs) and the host's own rules, alone
            UiHostChecks();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--test-shops")
        {
            TestShopsAll();   // the test tool that takes businesses over (TestShopsChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--kit-lists")
        {
            KitListsAll();   // the kit's lists that ran past their room, a delivery's typed amount, the lowest price and the hire button (KitListsChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--ui27")
        {
            Ui27Checks();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--bizman-goods")
        {
            BizManGoodsAll();   // BizMan's Browse Store Inventory and Show employees on the kit, and the shift card's components (BizManGoodsChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--bizman-uniforms")
        {
            BizManUniformsAll();   // BizMan's settings page gives a role its uniform preset on the kit, the editor's name kept on every word (BizManUniformChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--kit-flare-needs")
        {
            KitFlareNeeds();   // Flare's rating and address on the kit, raw keys among words, the needs' bars' size and place (KitFlareNeedsChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--bizman-offer")
        {
            BizManOfferAll();   // BizMan's offers on the kit: the takeover, the building's offer, the house's, beside the lease (BizManOfferChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--biz-facts")
        {
            BizFactsAll();   // every fact of a business or a building on the kit, with its valuation and market value (BizFactsChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--start-biz")
        {
            StartBizAll();   // BizMan's Start a business page on the kit: the list and detail reachable, the game's facts, sharp pictures (StartBizChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--found-biz")
        {
            FoundBizAll();   // starting a business on the kit's page for every kind, the dispatch that hands it to the game, the open switch, a refused press said (FoundBizChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--logo-ui")
        {
            LogoUiAll();   // the logo editor of BizMan on the kit (LogoUiChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--lag-second")
        {
            LagSecond();   // the stutter every second: which stretch of the mod's clock the engine's frame time is, and the mod never driving the engine's clock (LagSecondChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--notice-mute")
        {
            NoticeMuting();   // the mod's notifications by kind: what a switch keeps from popping up, the gate in the maker's place, the list, the cost, the texts (NoticeMuteChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--selftest")
        {
            SelfTestAll();   // the in-game self-test: the plan's reading, the step table, the results file, and nothing running, read or made without the trigger file (SelfTestChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--board-places")
        {
            BoardPlaces();   // a help-wanted board kept where it was, a meeting place told by its address, nobody thrown down by a bicycle mounted (BoardPlaceChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--bike-lanes")
        {
            BikeLanes();   // a stand, a rack or a dock never in the lane to a repair bay, a pump, a display spot or a garage door (BikeLaneChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--bus-kerb")
        {
            BusKerb();   // no car but the player's stands in any bus stop: every place's zone, the game's cars gone at once and its lanes gated, every path of the mod asking one question (BusKerbChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--scooter-hold")
        {
            ScooterHold();   // a rented scooter not taken away by the game while the player is indoors for a class or a film (ScooterHoldChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--other-cars")
        {
            OtherCarsShowroom();   // the cars other mods brought, at the Car Showroom: what is a car, what fits a place, which are chosen, their plain names, the swaps put back (OtherCarChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--roof-cargo")
        {
            RoofCargo();   // roof boxes that add cargo room: a copy's name read as its model, which cars take boxes and where, the room, the build line, the price, the sources and the texts (RoofCargoChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--deal-work")
        {
            DealWork();   // work ordered with a car at the game's dealership: the rules' numbers, the sources, the option, both interfaces and the texts (DealWorkChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--mod-cars")
        {
            ModCars();   // the cars made for the mod: their figures, their files, the save's line and the quiet failure (ModCarChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--two-wheelers")
        {
            TwoWheelerRuleChecks();   // a rider policed and crashing as a driver is: what a machine can be seen doing, its fine, the patrol car's pace, the damages and the injury speed (TwoWheelerRuleChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--traffic-offences")
        {
            TrafficOffences();   // each traffic offence on its own option, started from the old switch, and nobody a vehicle carries is fined as a walker (TrafficOffenceChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--signals")
        {
            Signals();   // the red hand and the green man on the city's pedestrian signals: the figures, whose light a face shows, over the measured city, and nothing per frame (SignalChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--vehicle-feel")
        {
            VehicleFeelAll();   // a car of another mod given the game's soft ride, and the front springs' travel kept at the full pedal (VehicleFeelChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--price-page")
        {
            PricePageAll();   // the lowest market price kept current on the game's own pricing page (PricePageChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--bizpace")
        {
            BizPaceAll();   // BizMan's open, switch and tab change alone (BizPaceChecks.cs): RLO_BIZPACE_REPORT=1 prints the figures
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--click-draw")
        {
            UiClickDrawChecks();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--ui-items")
        {
            ItemsFixChecks();   // (the buying, items and overlays fixes: pages of a card buttons, steering assist, the surgeon, the caps, stale fields: UiChecks.ItemsFix.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--overlay-behind")
        {
            OverlayBehindChecks();   // (the game's box held hidden piece by piece behind an item's card, and given back whole: UiChecks.Overlays.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--click-behind")
        {
            UiClickBehindChecks();   // (a click one behind alone: UiChecks.ClickBehind.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--window-drag")
        {
            UiWindowDragChecks();   // (a window moved by its title strip alone: UiChecks.WindowDrag.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--map-leak")
        {
            UiMapLeakChecks();   // (the city map's filter dock whole under a drag, its list and the game's words: UiChecks.MapLeak.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--taxi-pick")
        {
            UiTaxiPickChecks();   // (a window opens whole on the screen and a kept place off it is pulled back: UiChecks.TaxiPick.cs)
            UiTaxiLabelChecks();  // (the taxi's "Travel here" whole on its buttons, the game's two lines with no comma: UiChecks.TaxiLabel.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--picture-ring")
        {
            UiPictureRingChecks();   // (the kit's pictures asked of their parts in turn, a layout and an opening refused inside their own: UiChecks.PictureRing.cs)
            CgSources();             // (the Gallery's sources, its answer among the kit's pictures: CameraGalleryChecks.cs)
            UiCaretBlink();          // (the caret's rules over the host's layout, which now stands behind its guard: UiChecks.Caret.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--map-drag")
        {
            UiMapDragChecks();   // (a kit window let go after a drag, so the map camera is free again: UiChecks.MapDrag.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--kit-click")
        {
            UiClickChecks();   // (a single click on a kit screen alone: UiChecks.Click.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--click-behind-all")
        {
            UiClickBehindAllChecks();   // (every kit screen's click drawn in its own press, another mod's hooks in the full menu or not: UiChecks.ClickBehindAll.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--blueprints-ui")
        {
            BlueprintsUiChecks();   // the pause menu's blueprints window: its rules, its states, its presses and the game's own Escape, alone (UiChecks.Blueprints.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--help-ui")
        {
            HelpUiChecks();   // the game's help window: its markdown, its states, its presses and the mod's own pages in its list, alone (UiChecks.Blueprints.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--options-ui")
        {
            OptionsUiChecks();   // the game's Options in the city and its custom difficulty on the kit: rules, rows, texts, the screen's code and its layouts (OptionsUiChecks.cs, UiChecks.Options.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--old-windows")
        {
            OldWindowsChecks();   // scene windows on the kit at their first opening, the scene card, and the audit by action (OldWindowsChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--sweep-ui")
        {
            SweepUiChecks();   // the audit of the total conversion: its table, its files, its screens' switches and the sweep's own conversions (SweepUiChecks.cs)
            _staffChecked = true;   // the staff checks read every screen's titles, which a filtered run does not give them: they run with --ui-screens
            UiOnly = "session_panel";   // the desk session's layouts alone, the one screen the sweep moved to a newer template (UiChecks.Pages.cs)
            UiScreenChecks();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--population-ui")
        {
            PopulationUiChecks();   // the city's people pages: every view, its rows, Back with the focus, Estate's entry and every fact on its page (UiChecks.Population.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--staff-hold")
        {
            StaffHoldChecks();   // a buyer that keeps the staff holds them to their jobs for 30 days (StaffHoldChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--services-ui")
        {
            ServicesUiChecks();   // the Services screen's pages, presses and entry points, and the rules a sale keeps, alone (UiChecks.Services.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--tech-update")
        {
            TechUpdate();   // a tech firm's record kept when its business is not read, the copy of the last good read and the one-time repair (TechUpdateChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--tech-ui")
        {
            TechUiChecks();   // the Tech app's pages, presses, entry points and rules alone (UiChecks.Tech.cs, TechUiRuleChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--studio-ui")
        {
            StudioUiChecks();   // the tech firm's page on the app window: both firms' pages, every fact and action, the director's acts and the scrolling alone (StudioUiChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--skip-count")
        {
            ActivitySkips();   // an activity that offers the time machine counts its minutes by the game's clock once, a cancelled skip's too (ActivitySkipChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--study-clear")
        {
            StudyClear();   // where each exam is sat, the notices and desks that say it, every refusal naming what is short with its numbers alone (StudyClearChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--school-marks")
        {
            Careers();           // the study rules the marks sit on (CareersChecks.cs)
            OutageExcuses();     // ...and the excused classes they count (OutageExcuseChecks.cs)
            SchoolMarks();       // what a course's marks, homework and final grade are made of, and that a sat result never moves (SchoolMarkChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--next-class")
        {
            NextClasses();   // the next class, the classes held and the Campus diary's classes alone (NextClassChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--day-result")
        {
            DayResults();   // the day's result on the top bar and the money card: the counting rules, the label, the option and the texts (DayResultChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--work-ui")
        {
            WorkUiChecks();   // the work screens' pages and presses alone (UiChecks.Work.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--overlays-ui")
        {
            OverlaysUiChecks();   // the cards over the world's items: the table of kinds, the rules, every target answered, the code (UiChecks.Overlays.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--work-walk")
        {
            WorkWalkChecks();   // the pad's walk of every work page alone (UiChecks.WorkWalk.cs): RLO_WALK_REPORT=1 prints each walk
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--work")
        {
            WorkUiRules();   // the work interface's rules and its day by day runs alone (WorkRulesChecks.cs, WorkRunChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--map25")
        {
            Map25Checks();   // the 2.5D map's game-free parts alone (Map25Checks.cs): RLO_MAP25_REPORT=1 prints the figures
            MinimapChecks();   // and the minimap's place, order and avoid rect it must leave as the HUD fix has them (UiMinimapChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--map5")
        {
            Map5Checks();   // the city map's panels on the kit, game-free parts alone (Map5Checks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--objectives-map")
        {
            ObjectivesMapChecks();   // the HUD clear of the city map's dock alone (ObjectivesMapChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--kit-prompt")
        {
            KitPromptChecks();   // (the keys' prompts and the app tray alone, while working on them: KitPromptChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--toast-hover")
        {
            ToastHoverChecks();   // (the game's toast under the pointer alone: ToastHoverChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--toasts")
        {
            ToastChecks();   // (the game's toasts on the kit alone, while working on them: ToastChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--fixw2")
        {
            FixW2Audit();   // the logic audit's fixes of wave 2 alone (FixW2Checks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--midnight")
        {
            MidnightAll();   // the midnight of two players' reports alone: the newest transaction, the population's links, the held lines, the work budget (MidnightChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--dayspread")
        {
            DaySpreadAll();   // the game's midnight spread over frames alone (DaySpreadChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--options4")
        {
            Options4();   // Mom's own contact, skills that need not fade, a licence of two years, a raise for the whole team and rivals' offers matched (Options4Checks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--rival-answers")
        {
            RivalAnswerSeason50();   // who answers the game's own rival offers, who is lost and why, a skipped week of 50 staff (RivalAnswerChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--roles-team")
        {
            RolesTeam37();   // the Team page lists everyone, a business filter on both interfaces, buttons that stay in the row, what a raise or a move reaches (RolesTeamChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--heavy-licence")
        {
            HeavyLicence();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--crest-motors")
        {
            CrestMotors();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--dealer")
        {
            Dealer();   // (the Car Showroom's rules alone, while working on them: DealerChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--dealer-floor")
        {
            UptownDealerFloor();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--love29")
        {
            Love29();   // seeing two people and being found out, nights, a child of a night, scandals, the path from dating to marriage (LoveChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--age-driver")
        {
            AgeDriver();   // the age in a talk's header, and the private driver's button on the bar (AgeDriverChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--phone-reach")
        {
            PhoneReach();   // a folded phone always has a way back: the bar's button, the key, the cause in Player.log (PhoneReachChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--glyphs")
        {
            GlyphAtlases();   // a text's characters are in an atlas before it is built, and built again if they come late (GlyphChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--phone-map")
        {
            PhoneMap();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--app-deck")
        {
            AppDeckChecks();   // the player's bar and favourites in All apps: the rules, the stored line, the frame's list and the sources (AppDeckChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--hud-start")
        {
            HudStart();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--scroll-hints")
        {
            ScrollHints();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 2 && args[0] == "--ui-only")
        {
            UiOnly = args[1];
            UiScreenChecks();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--typing")
        {
            TypingKeys();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--job-reach")
        {
            JobReach();
            StockerFixes();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--stocker")
        {
            StockerFixes();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--ventures-ui")
        {
            VenturesUi();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--estate-agency")
        {
            EstateAgencyBookCheckRun();   // (the estate agency's book of other owners' blocks alone: EstateAgencyBookChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--flats")
        {
            Flats();   // (flats and studios to buy as a home alone, while working on them: FlatChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--estate-duties")
        {
            EstateDuties();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length >= 3 && args[0] == "--estate-debug")
        {
            EstateDebug(args[1], float.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture), args.Length > 3 ? args[3] : "en");
            return 0;
        }
        if (args.Length == 1 && args[0] == "--estate-w4")
        {
            EstateWave4();
            DealerWave4();
            EstateRun();
            DealerRun();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--city-life")
        {
            ClientHours();
            TextsCheckerBirthday();
            TextsCitySix();
            TravelFixes();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--client-hours")
        {
            ClientHours();
            ClockSettles();   // (a shift cut short pays the clock's units once, while working on it: ClockSettleChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--util-pay")
        {
            Utilities();          // (the accounts, a cut and what stands in the cold: UtilitiesChecks.cs)
            UtilitiesPayAll();    // Pay all now and paying ticked bills in the Utilities app: the rules, the questions, one bank line each, nothing twice (OwnWorkPayChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--own-work")
        {
            OwnWork();            // own work keeps up the skills of the work done, starts at a desk and has its hours picked (OwnWorkChecks.cs)
            OwnWorkYield();       // (and its slider says what the hours picked will do before Start: OwnWorkPayChecks.cs)
            Own();                // (and the rules of working for oneself it builds on: OwnChecks.cs)
            OwnDesk();            // (the desk of one's own tech firm, whose learning it shares: OwnDeskChecks.cs)
            DeskSeat();           // (every seat held or given back, one more caller of it: DeskSeatChecks.cs)
            OwnContractOffice();  // (where a contract's desk work can be done: BusinessFixChecks.cs)
            SetOff();             // (the computer at home, whose activity and buttons a contract is now worked through: SetOffChecks.cs)
            InterviewPlaces();    // (...and what its video interview reads of the same activity: InterviewPlaceChecks.cs)
            HomeworkCounts();     // (...and its homework: HomeworkCountChecks.cs)
            ClassCounts();        // (...and its classes: ClassCountChecks.cs)
            DeskScreens();        // (...and the screens it lights: DeskScreenChecks.cs)
            SessionSharedDesk();  // (the tech firm's desk click, which a contract now rides on and shares with the desk sessions' panel: SessionChecks.cs)
            HiddenPanelSources(); // (the buttons that begin an activity are named for Going Public's press, the home computer's Start among them: HiddenPanelChecks.cs)
            DeskStartSources();   // (the director's desks and the one decision they read, whose StartAtComputer it shares: DeskStartChecks.cs)
            SessionDeskSources(); // (the game's panel is shown in one place only, DeskGame.Show: SessionDeskChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--own-ai")
        {
            TextsService();   // (Your own AI's checks alone, while working on them: TextsServiceChecks.cs)
            TextsSpoken();    // (and a spoken line's wait for it: TextsSpokenChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--texts-fallback")
        {
            TextsFallback();        // (RLO Texts' budget, queue and what was shown, while working on them: TextsFallbackChecks.cs)
            TextsShownSix();
            TextsQueue();
            TextsBudget();
            TextsHubs();
            FlareCommentsAsked();
            FlareWordsHolds();
            TextsSpoken();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--derivatives")
        {
            Derivatives();   // (the raw materials exchange, futures and options alone, while working on them: DerivChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--sale-buyers")
        {
            ServicesBuyers();   // (selling a business's named buyers, quality and rivals' sales alone, while working on them: ServicesBuyerChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--money37")
        {
            Money37();   // (the bank's Cards page, EconoView's business page and the company's listing page alone, while working on them: Money37Checks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--branch")
        {
            Branches();   // (the bank branches' checks alone, while working on them: BranchChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--bank-risk")
        {
            BankRiskChecks();   // (the own bank's risk, credit cards and trading desk alone, while working on them: BankRiskChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--avail-hours")
        {
            Life24Tables();   // (a part-timer's set hours alone, on the rota and on the game's own screens, while working on them: Life24Checks.cs)
            Life24Windows();
            Life24AvailSchedule();
            Life24AvailSources();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--travel")
        {
            FlightChecks();   // (travel as a whole: the flights, the family holidays' sources, the prices, the fixes, the moods, the home's and the guider's checks that read travel's files)
            Life24HolidaySources();
            TravelPrices();
            TravelFixes();
            HomeFixes();
            GuideMarks();
            VehicleCosts();
            MoodBuffs();
            FamilyBugs();
            FamilyBugContact();
            CityReserveChecks();
            CityReady();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--flights")
        {
            FlightChecks();   // (holidays that leave from the airport alone, while working on them: FlightChecks.cs)
            SeenAirportChecks();   // (and the rivals' trips from it: RivalSeenAirportChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--life24")
        {
            Life24Checks();   // (part-timers with set hours, family holidays that rest every need and the Black card tier alone, while working on them: Life24Checks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--bank-risk-report")
        {
            BankRiskReport();   // (what the bank earns a month before and after, by size and economy: prints a table, checks nothing: BankRiskReport.cs)
            return 0;
        }
        if (args.Length == 1 && args[0] == "--bank-levels")
        {
            BankLevels();   // (the bank's levels and the owner's pay alone, while working on them: BankTierChecks.cs)
            BankPayFixes();
            BankDividendChecks();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--flare-people")
        {
            FlarePeopleChecks();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--flarebatch29")
        {
            FlareBatchChecks();   // answering reviews in bulk and by a manager (FlareBatchChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--flare-use")
        {
            FlareUseChecks();
            FlareCompleteChecks();
            FlarePlayChecks();
            FlareAuditChecks();
            FlareSawPost();
            FlareLayoutChecks();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--ui")
        {
            UiKit();   // (the interface kit alone, while working on it: UiChecks.cs)
            UiIconChecks();   // (the icons: Phosphor's outlines, both variants, filled as their winding says, pinned and regenerated: UiIconChecks.cs)
            HudKitChecks();   // (the HUD's pieces and host: the zoom, the world prompt clamped, the pills, the activity, the money, no key taken, the cost: UiHudChecks.cs)
            MinimapChecks();   // (the minimap's card above the kit's bar and clear of its pieces, its canvas between the HUD and the windows: UiMinimapChecks.cs)
            UiGrids();        // (the app window's page shapes and the kit's links: UiGridChecks.cs)
            PhoneKitChecks();   // (the kit phone: its pages, nav bar, height, colours, sources: UiChecks.Phone.cs)
            ActivityKitChecks();   // (the activity panel, time skip, funeral and time of day tool on the kit: UiChecks.Activity.cs)
            UiKit2Checks();   // (a table cell's card, a row's blocks, any column sorted, a chart's least span, the search's suggestion, the designer's rows: UiKit2Checks.cs)
            UiCompatFixChecks();   // (the compat and face fixes of review 45: UiChecks.CompatFix.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--news-audit")
        {
            NewsAuditChecks();   // (the News audit's fixes alone, while working on them: NewsAuditChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length >= 1 && args[0] == "--studio")
        {
            Studio();       // (the game studio alone, while working on it: StudioChecks.cs; "studio" after it prints the bands and the ten years)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--outsource")
        {
            StudioOutsource();   // (the pitch's outsourcing of a big game alone: StudioChecks.More.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length >= 1 && args[0] == "--sector")
        {
            SectorChecks(); // (the other tech firms alone, while working on them: SectorChecks.cs; "sector" after it prints the markets and the sims)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--cloud-takings")
        {
            CloudTakings();   // (a data centre's cloud takings in the company's sector, books and tape, and the centre's thirty days, alone: CloudTakingsChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--net-districts")
        {
            NetDistricts();   // (the player's own broadband network in every district, the mod's own and later ones, and its own line for a data centre alone: NetDistrictChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--loan-means")
        {
            LoanMeans();   // (the loan means test and the game's year, with the bank's checks beside it, while working on them: LoanMeansChecks.cs, BankChecks.cs)
            Banks();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--love-stages")
        {
            LoveStages();   // (how many days each stage of a relationship takes, the figures that follow, and why Ask them out is not there: LoveStageChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--social-next")
        {
            SocialNext();   // (the outing's notice whole in every language and the next step of each figure, while working on them: SocialNextChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--own-quarter")
        {
            OwnQuarterAll();   // (the own company's quarters and the growth the market reads from them, while working on them: OwnQuarterChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--own-fall")
        {
            OwnFallAll();   // (a fall of the player's own company's price and why it is told, while working on it: OwnFallChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--market-why")
        {
            MarketWhySegments();   // (why the market moved, the size segments by market value and the player's statement alone: MarketWhyChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--net-providers")
        {
            NetProviders();   // (the rival line providers for a data centre alone: the table and its floor, the order fibre is laid in, quotes, lines held, the save, both interfaces and the texts: NetProviderChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--net-tenders")
        {
            NetTenders();   // (the line tenders of the player's broadband company: the table, the schedule of each hall, quotes, the buyer's choice, money, the save, the desk, both interfaces and the texts: NetTenderChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }

        if (args.Length == 1 && args[0] == "--leased")
        {
            LeasedLines();   // (the data centres' leased lines alone: the table, a rack's profit at every step, who may have one, fees and waits, the line beside a plan, the limits, the save: LeasedLineChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--segment")
        {
            Segments();   // (who an AI model is sold to alone: the choice at the start, the re-launch's cost, its work and days, the save, both interfaces: SegmentChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--ai-training")
        {
            AiTraining();   // (an AI model's training against the compute behind it alone: AiTrainingChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length >= 1 && args[0] == "--living")
        {
            Sessions();     // (the desk sessions and the tech money scale alone, while working on them: SessionChecks.cs, TechScaleChecks.cs; "scale" after it prints the tables)
            TechScale();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--living-years")
        {
            LivingYears();   // (the living economy's features together over 3,650 days at years of 60 and 365 days, every band asserted: LivingYearsChecks.cs; the full run holds a short version)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--managers")
        {
            Managers();   // (the managers' checks alone, the directory's among them, while working on them: ManagerChecks.cs, ManagerDirectoryChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--new-buildings")
        {
            NewBuildingsChecks();   // (the mod's own buildings alone, while working on them: NewBuildingsChecks.cs)
            SpecialServiceChecks();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--early-records")
        {
            EarlyRecordChecks();   // (the district's buildings findable at the load's first step alone, while working on them: EarlyRecordChecks.cs)
            DistrictSaveChecks();   // with the district save it hooks into (DistrictSaveChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--exit-agreed")
        {
            ExitAgreedChecks();   // (a sale agreed at a desk inside the firm and completed on leaving, alone, while working on it: ExitAgreedChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--loose-ends")
        {
            LooseEndsChecks();   // (the Offer button's words and the staff pay option's reach, alone, while working on them: LooseEndsChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--outlook")
        {
            OutlookApp();   // (the Economy app's checks alone, while working on them: OutlookChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--own-home")
        {
            OwnHomes();   // (a building of the player's own staying theirs alone, while working on it: OwnHomeChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--flare-photos")
        {
            FlarePictureChecks();   // (Flare's pictures and the bank of city photos alone, while working on them: FlarePictureChecks.cs, FlareBankChecks.cs, FlareFeedPhotoChecks.cs)
            FlareBankChecks();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--landmarks")
        {
            LandmarksChecks();   // (Uptown's landmarks alone, while working on them: LandmarksChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--heights")
        {
            HeightChecks();   // (Uptown's and Cedar Heights' height zones alone, while working on them: HeightChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--amenities")
        {
            AmenityChecks();   // (the parks and courts on Uptown's empty land alone, while working on them: AmenityChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--hoops")
        {
            HoopsChecks();   // (Shoot hoops and the people at the amenities alone, while working on them: HoopsChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--morning")
        {
            Morning();   // (the morning's redraws and costs alone: MorningChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--day-cost")
        {
            DayCost();   // (what forty tech firms cost at midnight and at the Exchange House's desk, alone: DayCostChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--pocket")
        {
            PocketChecks();   // (cash on you: the pocket, its hook in BizBooks, the machine's rules, the thieves' take and the save's line alone, while working on them: PocketChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--startup-money")
        {
            StartupMoneyChecks();   // (the firm account, the investor floor, the board and the courts alone, while working on them: StartupMoneyChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--startup-terms")
        {
            StartupTermsChecks();   // (term sheets with teeth, the waterfall's terms, the board's rights and the Law page alone, while working on them: StartupTermsChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--partners")
        {
            PartnerChecks();   // (partnerships between a tech firm's product and a listed company or a startup alone, while working on them: PartnerChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--startup-rivals")
        {
            StartupRivalsChecks();   // (competition in niches: the shared pool, the rivals' reactions, bake offs and incumbents alone, while working on them: StartupRivalsChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length >= 1 && args[0] == "--research-ties")
        {
            ResearchTieChecks();   // (the labs' ties to the marks clients rate a product by, the holding company's pooled lab and the partnerships' rivals alone, while working on them: ResearchTieChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length >= 1 && (args[0] == "--research" || args[0] == "--research-print"))
        {
            ResearchChecks();   // (the tech firms' labs: the technologies, the points, the projects, what they do to a product's figures, the rivals' labs, the balance, the save, the review and the time alone, while working on them: ResearchChecks.cs; "print" after it prints the balance)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--startup-founding")
        {
            StartupFoundingChecks();   // (founding a startup, its niches and going to market alone, while working on them: StartupFoundingChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--startup-exits")
        {
            StartupExitsChecks();   // (the startups' exits and the city's startups as real places alone, while working on them: StartupExitsChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--services")
        {
            Services();
            ServicesFixes();   // (the cleaning service and selling a business alone, while working on them: ServicesChecks.cs, ServicesFixChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--sale-holders")
        {
            SaleHoldersChecks();   // (a firm sold in the Services app shared with its other holders alone, while working on it: SaleHoldersChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--sell-tenth")
        {
            SellTenthChecks();   // (the one set of rules for selling the player's own shares alone, while working on it: SellTenthChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--exit-tax")
        {
            ExitTaxChecks();   // (a startup stake sold on the quarter's return alone, while working on it: ExitTaxChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--exit-market-gain")
        {
            ExitMarketGainChecks();   // (a founder's sale on the market noted for the return alone, while working on it: ExitMarketGainChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--exit-basis")
        {
            ExitBasisChecks();   // (the cost of shares bought back, and the whole company's sales on the return, alone, while working on them: ExitBasisChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--sale-terms")
        {
            SaleTermChecks();   // (the terms a firm's sale is accepted on, while working on them: SaleTermChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--sale-review")
        {
            SaleReviewChecks();   // (the lawyer's reading of an offer for a firm, while working on it: SaleReviewChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--exit-job")
        {
            ExitJobChecks();   // (the job an acqui-hire opens, while working on it: ExitJobChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--schools")
        {
            SchoolChecks();   // (Birchwood School and the city's schools alone, while working on them: SchoolChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--firms")
        {
            Firms();   // (the player's tech firms alone: the build, the sales, the contracts, the save and the forty firms of a big save: FirmsChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--cross-screens")
        {
            CrossScreens();   // (what one feature's screens and words say that another's makes untrue, alone: CrossScreensChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--universities")
        {
            UniversityChecks();   // (the player's private universities alone, while working on them: UniversityChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--uptown-notice")
        {
            UptownNoticeChecks();   // (the whole-building diagnostic is never a notice, while working on it: UptownNoticeChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--uptown-fill")
        {
            UptownLifeChecks();   // (Uptown's life and its filled band alone, while working on them: UptownLifeChecks.cs, UptownFillChecks.cs, UptownPlaceChecks.cs, UptownBigChecks.cs)
            UptownSpecialsChecks();
            UptownBigChecks();
            GateChecks();
            LandmarksChecks();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--flare-city")
        {
            FlareResidentChecks();   // (Flare in the city alone, while working on it: FlareResidentChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--population")
        {
            PopulationChecks();   // (the city's population alone, while working on it: PopulationChecks.cs; RLO_POPULATION_REPORT=1 prints the figures)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--demand")
        {
            PopDemandChecks();   // (what the people bring the mod's own businesses alone, while working on it: PopDemandChecks.cs; RLO_POPULATION_REPORT=1 prints the figures)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--stock-heal")
        {
            StockHealChecks();   // (a listed firm's price follows its real earnings over a move: StockHealChecks.cs; RLO_STOCK_REPORT=1 prints the figures)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--exit-stock")
        {
            ExitStockChecks();   // (a firm that listed on its own as a stock: the shares, the lock-up, the money, the endings, the city's startups and the saves alone, while working on them: ExitStockChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--own-listing")
        {
            Listing();   // (the player's own company on the market alone, while working on it: ListingChecks.cs)
            ListSector();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--shared-city")
        {
            Shared();   // (a Going Public session's messages and the parts that go through them alone, the host's market among them: SharedCityChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--market-mend")
        {
            MarketMendChecks();   // (the stock market's faults found after 1.0.52 alone, while working on them: MarketMendChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--gates")
        {
            GateChecks();   // (the vehicle entrances of the copied buildings alone, while working on them: GateChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--uptown-look")
        {
            UptownLookChecks();   // (the looks of Uptown's buildings alone, while working on them: UptownLookChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--civic-fix")
        {
            CivicFixes();   // (the faults fixed in Scripts/Civic alone, while working on them: CivicFixChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--civic-build")
        {
            CivicBuild();   // (the city around the construction company alone, while working on it: CivicBuildChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--builders")
        {
            Builders();   // (the construction game alone, while working on it: BuildersChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--desk-screens")
        {
            DeskScreens();   // (the screens at a computer desk alone: DeskScreenChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--desk")
        {
            BuilderDesk();   // (the front desks alone, while working on them: BuilderDeskChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--map")
        {
            MapFilterChecks();   // (the city map's filters and a building that stands or goes, while working on them: MapChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--standing-family")
        {
            Fame();             // (Standing, the family's fixes, the hard moments and the lines' needs alone, while working on them: FameChecks.cs, FamilyFixChecks.cs, HardTimesChecks.cs, LineNeedChecks.cs)
            FamilyFixes();
            HardTimesTriggers();
            LineNeedRule();
            CityEventFixes();   // and the city's events (CityEventFixChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--stand")
        {
            StandNowChecks();   // (a building handed over stands at once, and the opening day alone, while working on them: StandChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--crime-fix")
        {
            CrimeFixes();   // (crime's till, rewards, release words, charges and the hourly roll alone: CrimeFixChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--corners")
        {
            CornerChecks();   // (the corner buildings alone, while working on them: CornerChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--ledgerstories")
        {
            LedgerStoriesChecks();   // (the City Ledger's milestone and rival stories alone, while working on them: LedgerStoriesChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--justice-fixes")
        {
            JusticeFixes();   // (justice's evidence nudge, appeal window, joined sums and the car left in prison alone, while working on them: JusticeFixChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--older-fixes")
        {
            OlderFixes();   // (the faults found in the older features in December 2026 alone, while working on them: OlderFixChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--law-fixes")
        {
            LawFixes();   // (an arrest's precinct, the leisure panel's choices, a refused selfie and the ambient loops alone, while working on them: LawFixChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--community-service")
        {
            CommunityServiceChecks();   // (community service not cut short or broken into, while working on it: CommunityServiceChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--plotjoin")
        {
            PlotJoinChecks();   // (leftover plots alone, while working on them: PlotJoinChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--growth")
        {
            GrowChecks();   // (buildings that grow alone, while working on them: GrowChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--land-market")
        {
            LandMarketChecks();   // (the land market alone, while working on it: LandMarketChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--profit-day")
        {
            ProfitDayChecks();   // (stock bought and the day's result alone: ProfitDayChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--company-books")
        {
            CompanyBooksChecks();   // (the company's read of yesterday's statements alone: CompanyBooksChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--start-debt")
        {
            StartDebtChecks();   // (the student loan a new game starts with alone, while working on it: StartDebtChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--side-jobs")
        {
            SideJobShifts();   // (taxi and delivery shifts in the player's own vehicle alone, while working on them: SideJobChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--parking")
        {
            ParkChecks();   // (car parks alone, while working on them: ParkChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--bare-ground")
        {
            BuildGroundChecks();   // (the build mode grid's bare ground alone, while working on it: BuildGroundChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--to-let")
        {
            ToLetChecks();   // (the Property app's to let table alone: ToLetChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--build-rent")
        {
            BuildRentChecks();   // (build mode's rent a square metre by district alone: BuildRentChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--build-mode")
        {
            BuildModeChecks();   // (build mode alone, while working on it: BuildModeChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--track")
        {
            Track();   // (Show on map and the construction objectives alone, while working on them: TrackChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--absorb")
        {
            Absorb();   // (buying a rival builder whole, alone, while working on it: AbsorbChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--hire")
        {
            Hire();   // (a builder hired by the player alone, while working on it: HireChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--search-rush")
        {
            SearchRush();   // (a search firm's search rushed for the days saved, alone, while working on it: SearchRushChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--markets-build")
        {
            MarketsBuild();   // (the city's builders on the market and a project's hedge alone, while working on them: MarketsBuildChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--social-fixes")
        {
            SocialSteps();   // (the social steps asked too early and the age a stranger is told, alone: SocialStepChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--date-timing")
        {
            DateTiming();   // (a greeting that fits the days apart, lateness judged on the player, a walking companion's pace and place, alone: DateTimingChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--child-year")
        {
            ChildYear();   // (a child's year of 1 to 52 weeks alone, while working on it: ChildYearChecks.cs, with the Calendar's check of a child's birthday and of its sources: CalendarAppChecks.cs)
            CalendarChildren();
            CalendarSources();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--school-ride")
        {
            SchoolRide();   // (how a child gets to school, the player's own run, the private driver or the city bus, alone: SchoolRideChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--family-outings")
        {
            FamilyOutings();   // (days out with the children: who is offered what, what a day out is worth, the hours, golf, the landmarks, the save and the wiring, alone: FamilyOutingChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--traits29")
        {
            Traits29();   // (people's passions and the moments on outings, alone: TraitChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--romance")
        {
            Romance();   // (who the player can fall for: their sex and age, nobody made on the edge of the gap, the age a face brings, the street's flirt, the city's couples, the People page in every language and the checks of other features that read it, alone: RomanceChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--friends29")
        {
            Friends29();   // (meeting somebody's friends as a game: what each person is into, hints and the sure answer they give, the quiz and what it is worth, first impressions from the player's name, the save, the options off; Friends29Checks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--redevelop")
        {
            Redevelop();   // (redevelopment alone, while working on it: RedevelopChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--show-flats")
        {
            ShowFlats();   // (show flats and renovations alone, while working on them: ShowFlatsChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--test-run")
        {
            TestRunChecks();   // (the city expansion's test run alone, while working on it: TestRunChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--build-trades")
        {
            BuildTrades();   // (the building trades alone, while working on them: BuildTradesChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--work-place")
        {
            WorkPlace();   // (where each employer's work is done, found: the practice, the works sites and the boards, alone: WorkPlaceChecks.cs)
            MeetingPlaces();   // (and the checks of the sources it changed: a review's place, the employers on the map, the rota's shut doors)
            DriveMap();
            ShiftOpen();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }

        if (args.Length == 1 && args[0] == "--staff-centres")
        {
            StaffCentres();   // (a raise for several picked, a warehouse taken as a data centre, a data centre's crew by a search firm, alone)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--staff-raises")
        {
            StaffRaiseAnswers();   // (Offer less to all, the option that agrees raises by itself and the wage in My Employees' review before hiring, alone: StaffRaiseChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--staff-wage")
        {
            StaffWageChecks();   // (one wage everywhere, alone: what a page, the game's screens and an employee's panel show is what a day charges: StaffWageChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--hierarchy")
        {
            Hierarchy();   // (the company's hierarchy alone, while working on it: HierarchyChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--save-lines")
        {
            SaveLinesKept();   // (the lines a store cannot read, kept as read, with the job, career, justice and business stores alone: SaveLinesChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--hustles")
        {
            Hustles();   // (the Marketplace and freelance visits alone, while working on them: HustleChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--meals")
        {
            Meals();   // (meals and music alone, while working on them: MealsChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--logistics")
        {
            Logistics();   // (delivery trips and food spoilage alone, while working on them: LogisticsChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--parties")
        {
            Parties();   // (parties and company events alone, while working on them: PartyChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--party-paid")
        {
            PartyPaid();   // (paying people to come to a party, a hired crowd, a VIP table and the lavish door alone, while working on them: PartyChecks.Paid.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length >= 1 && args[0] == "--schemes")
        {
            _schemeTable = args.Length == 2 && args[1] == "table";   // the simulation's rows too, for whoever tunes a figure
            Schemes();   // (schemes and inquiries alone, while working on them: SchemeChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--networking")
        {
            Networking();   // (networking alone, while working on it: NetworkChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }

        if (args.Length == 1 && args[0] == "--permadeath")
        {
            Endings();   // (permadeath alone, while working on it: PermadeathChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--police")
        {
            Police();   // (the police career alone, while working on it: PoliceChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--fitness29")
        {
            Fitness29();   // (the fitness meter, diet and fitness for jobs alone, while working on them: Fitness29Checks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--health")
        {
            Health();   // (health alone, while working on it: HealthChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--cinematic")
        {
            Cinematic();   // (the cinematic shots alone, while working on them: CinematicChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--loyalty")
        {
            Loyalty();   // (loyalty cards alone, while working on them: LoyaltyChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--bizasks")
        {
            BizAsks();   // (the smaller business asks alone, while working on them: BizAsksChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--showroom-stand")
        {
            ShowroomStand();   // (the Car Showroom's car paid for is the car that stands, alone, while working on it: ShowroomStandChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--subway")
        {
            Subway();   // (the districts' subway stations alone, while working on them: SubwayChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--suppliers")
        {
            Suppliers();   // (suppliers and contracts alone, while working on them: SupplierChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--markets")
        {
            // (the stock market's own checks alone, while working on the market: every rule of it, its pace, the large investor, the listing, the fixes, the builders, the extras)
            Markets();
            MarketPace();
            Invest();
            Listing();
            MarketFixes();
            MarketsBuild();
            Stockx();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--stockx")
        {
            Stockx();   // (the stock market's extras alone, while working on them: StockxChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--rivalholdings")
        {
            RivalPlaceHoldings();   // (the game's rivals' buildings by their place, and their fortune, alone, while working on them: RivalHoldingsChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--rivalseen")
        {
            RivalSeen();   // (the rivals seen around the city alone, while working on them: RivalSeenChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--rivals")
        {
            Rivals();   // (the rival tycoons alone, while working on them: RivalChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--rivals-board")
        {
            RivalBoard();   // (a seat on a tycoon's board alone, while working on it: RivalBoardChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--dynasty")
        {
            Dynasty();   // (the dynasty alone, while working on it: DynastyChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--pets")
        {
            Pets();   // (pets alone, while working on them: PetChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--insurance")
        {
            Insurance();   // (insurance alone, while working on it: InsuranceChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--giving")
        {
            Giving();   // (giving alone, while working on it: GivingChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--wealth-give")
        {
            WealthGive();   // (the Flare giveaway alone, while working on it: WealthChecks.Give.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--wealth")
        {
            Wealth();   // (wealth alone, while working on it: WealthChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--household")
        {
            Household();   // (household staff alone, while working on them: HouseholdChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--cop-caps")
        {
            CopCaps();   // (the police caps option alone, while working on it: CopCapChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--patrol-option")
        {
            PatrolOption();   // (the patrol option and the people option alone, while working on them: PatrolOptionChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--furniture")
        {
            Meals();            // (moving furniture and the seat a meal is taken to, alone, while working on them: FurnitureMoveChecks.cs, MealsChecks.cs)
            FurnitureMoves();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--texts-server")
        {
            Texts();       // (RLO Texts with its server's start, hangs, speed and shader cache alone, while working on them: TextsChecks.cs and the files named below)
            TextsStart();
            TextsHang();
            TextsSpeedFix();
            TextsCacheFix();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--texts-history")
        {
            CallBack();       // (a call back's and RLO Texts' shared history's checks alone, while working on them: CallBackChecks.cs, TextsHistoryChecks.cs)
            TextsHistory();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--one-person")
        {
            OnePerson();   // (one face for one person alone, while working on it: OnePersonChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--lose-touch")
        {
            LoseTouch();   // (losing touch alone, while working on it: LoseTouchChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--more-people")
        {
            MorePeople();   // (more people to meet alone, while working on it: MorePeopleChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--save-fixes")
        {
            SaveFixChecks();     // the six faults around saving: the autosave's mark, its hold, the pause menu's line, load and save over, the Permadeath question (SaveFixChecks.cs)
            PauseMenuChecks();   // the pause menu's checks that the fixes touch (PauseMenuChecks.cs)
            LoadPaths();         // the load paths' checks, which name the pause menu's hand-over (LoadPathChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--loadpaths")
        {
            LoadPaths();   // (the load paths' checks alone, while working on them: LoadPathChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--exercise")
        {
            ExerciseFixes();   // (the test buttons that wait for the menu, and the Not now texts, alone: ExerciseFixChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--seasons")
        {
            Seasons();   // (the seasons' checks alone, while working on them: SeasonChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--graphics")
        {
            Graphics();   // (Realistic graphics' checks alone, while working on them: GraphicsChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }

        if (args.Length == 1 && args[0] == "--goods")
        {
            Goods();     // (the gym goods and flowers alone, while working on them: GoodsChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--shops")
        {
            Shops();     // (the new kinds of shop and their designs alone, while working on them: ShopChecks.cs, DesignChecks.cs)
            Designs();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--turn-signals")
        {
            TurnSignalChecks();   // (the car's automatic turn signals alone, while working on them: TurnSignalChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--designs")
        {
            Designs();   // (the ready-made designs' checks alone, while working on them: DesignChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--titles")
        {
            Titles();   // (the names of products and games alone, typed and made up, the player's and the rivals': TitleChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--licence-price")
        {
            LicencePrice41();   // (the price label of a licensed product against its upkeep a month: FirmsChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--firms-many")
        {
            FirmsManySaves();   // (the per-firm tech lines with 40 firms, each read back whole: FirmsChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--tech23")
        {
            Tech23();   // (the tech fixes of 23 Nov alone: licence page reasons, studio support, campaign, assignment, executives: Tech23Checks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--days33")
        {
            Days33();   // (the weekday names of the pause menu, the work card and a place's hours: Days33Checks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--techbreakdown52")
        {
            TechBreakdown52();   // (the team plan, the parts a studio leaves behind, the whole market, roles moved by any number and the tech income options alone: TechBreakdownChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length >= 1 && args[0] == "--techplan29")
        {
            TechPlan29();   // (the tech firm's figures of 27 Nov alone: the team lines' people for the most, the way up explained, the game development pace: TechPlanChecks.cs; "print" after it prints the pace table)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--tech28")
        {
            Tech28();   // (the tech fixes of 27 Nov alone: a subscription game's pay and month, a firm's price on its steady months, a licence's relaunch, a product's points: Tech28Checks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--techdeals29")
        {
            TechDeals29();   // (the new kinds of client: departments, individuals and the city's companies, no software or design client, their terms, risks and income: TechDeals29Checks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--techdeploy")
        {
            TechDeploy();   // (products at work for clients: the offers, signing and pay, the effects on the client and the rival side: TechDeployChecks.cs and TechDeployChecks.Rivals.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--support")
        {
            Support();   // (the support companies: the team, the pool, satisfaction and churn, the money between the player's firms, contracts, offers, the rivals' side, the save: SupportChecks.cs)
            Competitors();      // and the neighbours it stands among: the competitors' table, the staff reference, the businesses' lines, the firms' internet and the careers' roles
            StaffReference();
            BizIncome();
            NetSpeed();
            Work();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--techstaff29")
        {
            TechStaff29();   // (the roles changed together, which roles build a game and what a studio lacks, and a firm's named manager, alone: TechStaff29Checks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--tech36")
        {
            TechMoves();   // (a listed tech firm that moved keeps its listing, its lock-up and everything kept under its building; the designers' lift of appeal; the manager's rival offers and leavers; contracts: Tech36Checks.cs, with the older move checks)
            Tech36();
            TechPlan29();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--tech-points")
        {
            TechPoints();   // (a model's wait for its training and a product's reason for no customers alone: TechPointsChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--clean-fixes")
        {
            RagdollLifeFixes();   // (the clean-up's fixes alone, while working on them: RagdollFixChecks.cs and the rest named in Main)
            BusinessInteriorFixes();
            PhoneWorldFixes();
            DiagnosticsFixes();
            CalendarFixes();
            TextsStreetFixes();
            WiringFixes();
            CoreFixes();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--needs-panel")
        {
            NeedsPanel();   // (the bars of hygiene, stress and home standing whenever the game's top bar does, the home bar waiting for a home, alone: NeedsPanelChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--work-break")
        {
            WorkBreakChecks();   // (the coffee machine and the water cooler of a business or a job's building: where, what they give, the wait, the option, the texts: WorkBreakChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--tech-staff")
        {
            TechStaff();   // (the professionals' files without a bound, the hour's seating, the day's and the hour's cost at a save's size, the studio's people, the texts: TechStaffChecks.cs)
            TechSeats();   // (with the older checks this work changed: the hire form's desk line, SeatChecks.cs, and the professionals' line of ten thousand, WorkPaceChecks.cs)
            WorkPace();
            Hiring();      // (the candidate files in the hiring part's save, and the sources of the day and the hour that read the people part)
            Buyout();
            Tech();
            TechFixes();
            DataEngineers();
            StaffCentres();
            Studio();      // (the game studio's experience list, its index and its save)
            Sessions();    // (the older checks that read the people part's sources: the team meeting's week, the names, the wages, the rivals' offers and pull, the moves)
            HeadhunterAndProducts();
            Wages();
            StaffWageChecks();
            StaffLeaving();
            RolesBadge48();
            RivalOffers();
            StartupRivalsChecks();
            PartnerChecks();
            TechMoves();
            Tech36();
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--careers33")
        {
            Careers33();   // (the Career app's boards before the first walk outside, a late board's words, the detail's selector and long names: Careers33Checks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--ui-off")
        {
            UiOff();   // (the RLO interface off by default and switched off once, alone: UiOffChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--old-build")
        {
            OldBuild();   // (the notice of the game's build and the room of the game's question box, alone: OldBuildChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--bizman20")
        {
            UiBizman20Checks();   // (the purchasing tab's reason, the employee's card on hover and focus, blank columns and cut text on eight screens: UiBizman20Checks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--ui-kit2")
        {
            UiKit2Checks();   // (the kit's second pass alone: a table cell's card, a row's blocks, any column sorted, a chart's least span, the search's suggestion, the designer's rows: UiKit2Checks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--ui-compat")
        {
            UiCompatFixChecks();   // (the compat and face fixes of review 45 alone: an app the phone refused, a foreign window's lists, the designer's hints, a rival's staff, the dealer's search, a new save's faces: UiChecks.CompatFix.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--ui-stocks")
        {
            UiStocksFixChecks();   // (the Stocks, Company, Tech and Flare pages the kit had thinned, against the old pages: UiStocksFixChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--ui-cover")
        {
            UiCoverFixChecks();   // (the tutorial's arrow at a list row, the activity glyphs, the Gallery's storage line and the delivery result popups, alone: UiCoverChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--ui-seam")
        {
            UiSeam();   // (the routing of a notice or a button to the kit's apps, the one clock, the screens' faults and the clean-ups the guard runs, alone: UiSeamChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--ui-lists2")
        {
            UiLists2();   // (every warehouse in an open list, a cart that scrolls, a filter of several types, a bundle's contents, the bar's hover cards and portrait, the hints and objectives uncapped, and the pages that take what is asked: UiLists2Checks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--ui-oldside")
        {
            UiOldSide();   // (the Economy app's People tab, a firm's whole page on the game's widgets and the Mods page's switch that reads a fault, alone: UiOldSideChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--ui-garage")
        {
            UiGarageHostChecks();   // (the Garage's lists as the garage strip: the custom shop, the workshop, My vehicles, a stand's rack: UiGarageHostChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--ui-forms3")
        {
            UiForms3();   // (the dialogue forms' notes, entries and labels whole, answers that scroll, the game's picture beside a line, the hint chips past nine, the pieces nothing filled gone and the activity card fitted: UiForms3Checks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--rescue29")
        {
            Rescue();   // (how fast the emergency services answer: the delays, the start, the drive, the words, the crews' pace, the scene's length, the self-check and the wiring: RescueChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--staff-looks")
        {
            StaffLooks();   // (the pool's people who stand for staff are the same people at every visit, alone: StaffLookChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--ui33")
        {
            Ui33();   // (All apps never scrolls past its last app, a district in words on the supplier's call card, "1 day", a candidate's asking wage as the negotiation asks it: Ui33Checks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--ui-guard")
        {
            UiGuard();   // (a part switched off by the guard and what it leaves behind: the bug report, the holds, the interface's pieces, alone: UiGuardChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--rota")
        {
            Rota();        // (the staff rota planner alone: the solver, the advice, the ladder, the stock and the degenerate problems: Rota*Checks.cs)
            RotaFixes();   // (and its director's faults: RotaFixChecks.cs)
            Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
            return _failed == 0 ? 0 : 1;
        }
        if (args.Length == 1 && args[0] == "--probe-start")
        {
            return 0;   // (TextsStartChecks: can this checker be started as a program on this PC)
        }
        if (args.Length > 1 && args[0] == "-m")
        {
            return PretendLlama(args);   // (started by TextServer as a pretend llama-server: TextsStartChecks.cs)
        }
        if (args.Length == 2 && args[0] == "--texts-spec")
        {
            return WriteTextsSpec(args[1]);   // (RLO Texts' contract of data v6 and its fixtures, written from the mod: TextsSpecWriter.cs)
        }
        ModApi();
        CompanionChecks(null);
        Catalogue();
        Start();
        CleanHistory();
        Misses();
        Applications();
        OwedAndLegal();
        Bounds();
        Map25Checks();
        Map5Checks();
        ObjectivesMapChecks();
        Gate();
        Terms();
        Fee();
        Folding();
        Tests();
        SaveAndLoad();
        Identity();
        DailyRun();
        Products();
        CreditIncomeLimits();
        Interest();
        Instalments();
        OverdraftCover();
        CardCycle();
        LadderSteps();
        PaymentPlan();
        Repossession();
        Consolidation();
        Shark();
        WaysOut();
        SaveVersionTwo();
        LoanHoldsOnTheGamesFormula();
        City();
        Ventures();
        Company();
        Rota();
        Managers();   // the managers of the player's places: their decisions inside the limits, mistakes, undo and the save (ManagerChecks.cs)
        Hierarchy();  // the company's policy over the managers, its scopes, the escalations, who holds them and the save (HierarchyChecks.cs)
        StaffCentres();   // a raise for several picked in MyEmployees, a warehouse taken as a data centre, a data centre's crew by a search firm (PickedRaiseChecks.cs, CentreCrewChecks.cs)
        DataEngineers();   // data engineers hired for a data centre: who a place with no desks seats, the starts, the day's repair, the test and the texts (DataEngineerChecks.cs)
        TechSeats();   // every role at every kind of tech firm has a workstation the firm can furnish; the desks, the pages and the texts (SeatChecks.cs)
        TechStaff();   // every professional has a file, whatever their number, and a hire at a tech firm is seated: the seat rule, its option and texts (TechStaffChecks.cs)
        AiModels();   // Your own AI and the model names: each default held to the documentation, an unknown model told to the player (AiModelChecks.cs)
        Titles();       // products and games have names: typed ones cleaned and kept, made-up ones of their kind or genre, the rivals' too, none shared (TitleChecks.cs)
        Tech23();   // the tech fixes of 23 Nov (Tech23Checks.cs)
        Tech28();   // the tech fixes of 27 Nov (Tech28Checks.cs)
        Days33();   // the weekday names of 27 Nov (Days33Checks.cs)
        TechDeals29();   // the new kinds of client of a tech firm (TechDeals29Checks.cs)
        TechDeploy();   // products at work for clients: offers, signing and pay (TechDeployChecks.cs)
        Support();   // the support companies: the team, the pool, the money between the player's firms, contracts, offers, the rivals' side and the save (SupportChecks.cs)
        TechPlan29();   // the team lines' people for the most, the way up explained and the game development pace (TechPlanChecks.cs)
        TechBreakdown52();   // the team plan, the parts a studio leaves behind, the whole market, roles moved by any number and the tech income options (TechBreakdownChecks.cs)
        TechPoints();   // an AI lab's page never shows negative points to go, a product with no customers says why, and the sector's licence says its deals (TechPointsChecks.cs)
        StaffReference();   // the Staff and roles reference: generated from the code's tables, its figures held to the code, its texts and its search (StaffChecks.cs)
        FontFix();   // What's new tells of the font stutter fix in all nine languages (FontFixChecks.cs)
        MapTreesFix();   // What's new tells of the city map fix in all eleven languages; the guard and its test are wired (MapTreeChecks.cs)
        MomCall();   // the family dinner call: the ring answered from its notice and the phone, the dinner offered by Mom's call and Family, one table of dates (MomCallChecks.cs)
        Estate();
        EstateWave4();   // named tenants, the rent record, booked servicing, improvements, the city's rents and their save (EstateWave4Checks.cs)
        EstateAgencyBookCheckRun();   // the agency's book of other owners' blocks: fees, pitches against rival agencies, hours, a block's days, the month paid once, the line in the save (EstateAgencyBookChecks.cs)
        DealerWave4();   // the other dealers' cars and prices, looks, an auction's bids and their save (DealerWave4Checks.cs)
        EstateRun();   // a hundred and twenty days of the property business through its day entries, a save on day 30 and one from before (EstateRunChecks.cs)
        DealerRun();   // ninety days of the dealership through its hour, the same (DealerRunChecks.cs)
        VenturesUi();   // investors beyond the first deal, their save and a year of days, and the Ventures pages and their buttons (VenturesUiChecks.cs)
        Online();
        Logistics();   // delivery trips and food spoilage: departures, timeline, loads, fuel, wages, the rivals' books, batches, shelf life and both saves (LogisticsChecks.cs)
        Parties();   // parties and company events: the caps, each refusal before any money, the exploits, the option, the saves, the managers, the rivals, the pages (PartyChecks.cs)
        Services();
        Brands();
        HoldingAll();
        BoardMergerAll();   // the boards' talks: two cap tables made one, what the owners say, the sitting and the vote (BoardMergerChecks.cs)
        JointSaleAll();   // ...and the sale of the firm they made, with every firm of it (JointSaleChecks.cs)
        Tables();
        Roommates();
        Banks();
        Calendar();
        Utilities();
        UtilitiesPayAll();   // Pay all now and paying ticked bills: the rules, the questions, one bank line each, nothing twice (OwnWorkPayChecks.cs)
        OwnWorkYield();      // own work's slider says what the hours picked will do before Start (OwnWorkPayChecks.cs)
        UtilitiesPhone();   // no office to visit: the app takes the desk's work by phone, each office text has its twin for the app, and the office comes back (UtilitiesPhoneChecks.cs)
        SpecialNames();
        StudyPrompts();
        OutageExcuses();   // what the home's internet down for an outage excuses: an online class, a day from home, a video interview (OutageExcuseChecks.cs)
        NextClasses();
        Helpers();
        CampusRulesChecks();
        ClassDoors();
        ClassPlay();    // classes as the game's own studying: the computer's buttons at home, the minutes counted once (ClassPlayChecks.cs)
        CampusHome();
        CityReserveChecks();   // the two largest offices kept for the player, the courthouse at the moving company, the moves told once (CityReserveChecks.cs)   // the university's permanent building, its reservation, the older game's rule and the fallback (CampusHomeChecks.cs)
        ExchangeHouseChecks();   // the Exchange House at 13 10th Street: its pick, its desk and the draft the apps share (ExchangeHouseChecks.cs)
        Internet();
        Broadband();
        NetSpeed();     // internet speed: the one curve, a tech firm's work and an online shop's orders a day by the line (NetSpeedChecks.cs)
        Empire();
        Dealer();
        ShowroomFloor();
        Markets();
        MarketPace();   // the open and the close in pieces, the catch-up's budget, the worth taken apart once (MarketPaceChecks.cs)
        Invest();       // a large investor's tools: holdings by kind, worked orders, dividends put back, rollovers and ladders (InvestChecks.cs)
        Listing();
        Ledger();
        LedgerStoriesChecks();   // the City Ledger's milestone and rival stories: kinds, the ladder, the record, the most valuable, a rival taken over, the save, the real market, sources, texts (LedgerStoriesChecks.cs)
        Newsstand();
        Flare();
        FlareLive();   // Flare as a living network: the feed, the City Office, the reactions, the filter, pictures, Going Public, the save, the texts (FlareLiveChecks.cs)
        FlareReview();   // the review round of Flare as a living network (FlareReviewChecks.cs)
        FlareClosedReviews();   // the city's reviews come of visits: none of a business the game has closed then, asked again at the hour, a review that went up kept (FlareClosedReviewChecks.cs)
        Faults();   // the city's real faults: weighting, limits, reports, escalation, the city's people, the save, Going Public, the source of chance, texts (FaultChecks.cs)
        Texts();    // RLO Texts: the card byte for byte with the training's, the map, the checker, the queue, the budget, speed, the hub, the save, Going Public, packs, the real runner (TextsChecks.cs)
        TextsService();   // Your own AI: the services, each request and answer, faults and rests, the runner, the hub's fallback, Going Public, Sign in with ChatGPT end to end, the web client, the sealed keys, no secret in a log or a save (TextsServiceChecks.cs)
        TextsSpoken();    // a spoken line with your own AI: the wait for it, the pack in the end of the wait, a guess waited for, the first words, the stream read to its last word, the log naming the source (TextsSpokenChecks.cs)
        TextsSix();   // RLO Texts' contract of data v6: the fixtures are the mod's cards now, built by the mod and rendered from the spec alone, its shape, seven languages, older packs untouched (TextsSixChecks.cs)
        TextsLanguagesSix();   // RLO Texts in every language of the mod: the seven, a pack's languages, the length and tokens by script, the checker in each, the hub, Going Public's shared text (TextsLanguageChecks.cs)
        TextsDecodingSix();    // RLO Texts' requests of data v6: the grammars read and tried, the tokens, the name kept out, the bodies, the hub's job (TextsDecodingChecks.cs)
        TextsFallback();       // the written lines for a whole session: the budget a share of the machine's time, spoken lines kept room, what the queue held never a miss, a calm minute back up, the session replayed (TextsFallbackChecks.cs)
        TextsShownSix();       // what RLO Texts showed: the model's words against the written lines and why, by pack and intent, the hourly line, the hub counting every way (TextsShownChecks.cs)
        TextsMemorySix();      // what people remember: the lines, a card's choice the same in any order, whose keys, the save, caps and pruning, the topics (TextsMemoryChecks.cs)
        TextsCitySix();        // the city's new talk: the staff, life events, who texts, gossip, reviews, every written line, the save, RLO Texts Large, the sources (TextsCityChecks.cs)
        TextsServiceSix();     // your own AI beside data v6: the card finished as a pack's in the game's language, the pack's own card after a miss; each of the seven languages asked, checked and fallen back in; Dutch and Turkish keep their written lines (TextsServiceSixChecks.cs, TextsServiceLanguageChecks.cs)
        FlareDmTexts();   // a message's answer worded by RLO Texts: its speaker by the account's key, asked again after the model restarts (FlareDmTextsChecks.cs)
        ComposerChecks();   // a call's composer: the two answers without a pack, typed words worth the warm answer a day as before, the model's words read by no rule, cleaned (ComposerChecks.cs)
        TypedReadingChecks();   // what an answer typed on a call says, in every language, and what it gets back: never a sorry to good news (TypedReadingChecks.cs)
        CallBack();     // a call back opens on what the person just texted about: every feature's texts, the day and the next, once, the save, the flow, the table, the texts (CallBackChecks.cs)
        TextsHistory(); // RLO Texts' shared history: memories and the last text on the card in the packs' own shape, the budget, the day after an outing, the player's news without a pack (TextsHistoryChecks.cs)
        TextsStart();   // RLO Texts' start ends by its limits for certain: each stage timed, a watchdog, against a pretend server that never answers (TextsStartChecks.cs)
        TextsHang();   // RLO Texts' server that stops answering: a probe tells a hang from a slow machine, a hung or stopped server started again three times a session at most (TextsHangChecks.cs)
        TextsSpeedFix();   // RLO Texts on a GPU at normal priority with two threads, on the processor below normal; the start's lines say what each reply took (TextsSpeedChecks.cs)
        TextsCacheFix();   // RLO Texts' server without Steam's shader cache variables, so the GPU driver keeps its shaders; the first reply's limit and the cache's state (TextsCacheChecks.cs)
        FlareNoLimit();  // posting on Flare without a limit: all made and shown, what moves bounded, Going Public queued and none dropped, the save, the texts (FlareNoLimitChecks.cs)
        FlareSawPost();   // a city person's "saw your post" only after a real post of the player's, within three days; a hello that claims none for the tests (FlareSawPostChecks.cs)
        FlareInvites();   // invitations in Flare messages: reading, the decision, timing, booked once, the answer's words and card, three languages, sources (FlareInviteChecks.cs)
        StreetTalk();   // talking to anybody in the street: who, whether they stop, the choices, numbers and invitations, word of mouth, the words read, the lines, timing, sources (StreetTalkChecks.cs)
        StreetOffers();   // who in the street is offered a talk: reach, angle, the nearest in front, the time in front without reset, the grace, the kinds of people, give-back, the check lines (StreetOfferChecks.cs)
        StreetTextsV5();   // RLO Texts data v5 in street talk: v5's cards for a data 5 pack, v4's exact cards for a data 4 one, the moment, the name only when told, thanks, the packs' licences (StreetTextsV5Checks.cs)
        StreetConversation();   // street talk that feels alive: the order by the moment and the person, no repeats, follow-ups, patience, warmth, the panel and Esc, the turn's log line, the card's three lines, written lines once a day (StreetChatChecks.cs)
        FlareComments();   // the comments under posts that are not the player's: never more than the count, in time, the same after a save and on a guest, the cards, the texts, the cost (FlareCommentChecks.cs)
        FlareWordsHolds();      // Flare with a model present: an item shows only with its words, held until they come; the written line only for a real failure, counted (FlareWordsHoldChecks.cs)
        FlareCommentsAsked();   // every comment the count promises written and shown: each asked again after a miss, the open thread first, the budget not locked by what the queue held back, the times, the post's own words (FlareCommentAskChecks.cs)
        FlareCrowd();    // Flare's city of four hundred and its influencers with no fixed most, Mom's and Alex's one look (FlareCrowdChecks.cs)
        StreetLook();   // somebody met in the street keeps the look the game gave them, through a save; a city person met on Flare their face; a card's age the face's (StreetLookChecks.cs)
        Rescue();   // the emergency services answer like an emergency, and say when: the delays, the start, the drive, the words, the crews' pace, the scene's length, the self-check and the wiring (RescueChecks.cs)
        StaffLooks();   // a showroom's salesperson, a data centre's technicians and a fitted floor's desk staff are the same people at every visit: the seed, the shelf, thirty visits, the sources (StaffLookChecks.cs)
        FlareFaceLoad();   // Flare's faces drawn ahead: the likely ones behind the loading screen within its budget, once per look, the textures and the folder bounded, each face the person's own (FlareFaceLoadChecks.cs)
        FlareThemeSwitch();   // Flare's light and dark switch: the look by setting and hour, a press always the other look, its words, written and saved as the Settings app does, every open part painted again (FlareThemeChecks.cs)
        Shared();
        Fame();
        CrimeFixes();   // a hold-up empties the till, rewards at today's prices, a release in a session names no hours, no Crime.Pay dropped (CrimeFixChecks.cs)
        LawFixes();   // the precinct of an arrest nearest the city position, an ended activity's choices gone, a refused selfie dropped, the ambient loops stopped (LawFixChecks.cs)
        TrafficOffences();   // each traffic offence on its own option, started from the old switch, and nobody a vehicle carries is fined as a walker (TrafficOffenceChecks.cs)
        Signals();   // the red hand and the green man on the city's pedestrian signals: the figures, whose light a face shows, over the measured city, and nothing per frame (SignalChecks.cs)
        ModCars();   // the cars made for the mod: their figures, their files, the save's line and the quiet failure (ModCarChecks.cs)
        OtherCarsShowroom();   // the cars other mods brought, at the Car Showroom: what is a car, what fits a place, which are chosen, their plain names, the swaps put back (OtherCarChecks.cs)
        DealWork();   // work ordered with a car at the game's dealership: the rules' numbers, the sources, the option, both interfaces and the texts (DealWorkChecks.cs)
        RoofCargo();   // roof boxes that add cargo room: a copy's name read as its model, which cars take boxes and where, the room, the build line, the price, the sources and the texts (RoofCargoChecks.cs)
        CityEventFixes();   // the spare hose by the engine, a guest's traffic left alone by the weather, arrivals past one who never came (CityEventFixChecks.cs)
        RagdollLifeFixes();   // a kneeling medic struck as one standing and kneeling again if not, the memorial's ids with commas, the building manager tested (RagdollFixChecks.cs)
        BusinessInteriorFixes();   // a smear's room tested with its own dip, an office's stations with no item list, a refresh that says why not, the wear test as play (BusinessFixChecks.cs)
        PhoneWorldFixes();   // the level of detail put back only if it was set, the doctor's refused payment ends the call with a word (PhoneFixChecks.cs)
        DiagnosticsFixes();   // the logs page on the graphics card's figures, no count of civic props nobody reads (DiagnosticsFixChecks.cs)
        CalendarFixes();   // a failed calendar source leaves nothing behind, every app made only once the phone can take it (CalendarFixChecks.cs)
        WiringFixes();   // every Wiring adapter behind a try with a Wiring fault, the pairing before asked inside one, the financial analyst named, lists let go after a fault (WiringFixChecks.cs)
        CoreFixes();   // the phone dump gone, the shown buildings compared as a set, the tab copies taken back, the pictures found behind the loading screen, the bar marker by share, the font not looked for again (CoreFixChecks.cs)
        TextsStreetFixes();   // a raise thanked though first seen on another text's look, never "X and X", web requests let go, the packs said found by a barrier, a Done that asks again safe in the hub's look (TextsFixChecks.cs)
        LogNumbers();   // no number in a log line written in the machine's culture: decimals and groupings invariant (LogNumberChecks.cs)
        JusticeSaveRoundTrip();   // Justice's save line: names with %XXXX escapes come back as written, one at the very end too (JusticeSaveChecks.cs)
        JusticeFixes();   // Justice: the evidence nudge never wraps, an appeal after a term of prison, joined sums keep the larger, the car left in prison kept in the save (JusticeFixChecks.cs)
        OlderFixes();   // faults found in the older features in December 2026, each reproduced (OlderFixChecks.cs)
        CameraBills();   // a getaway's camera bill taken by its court case: nothing beside a summons, nothing after a dismissal, damages with a conviction (CameraBillChecks.cs)
        DialogTalk();   // the bank's loan terms and a point off, a lost trial's doubled fine, a tax settlement's quiet audits, and their saves (DialogTalkChecks.cs)
        TravelPrices();   // travel's extras, dinners, splurges, events and loyalty night at today's prices, and what the room shows is what it charges (TravelPriceChecks.cs)
        InsureAll();   // Insure all in the Garage contact: one way to buy a policy, every uninsured car or none, the summary only with two cars and one uninsured, its words (InsureAllChecks.cs)
        DealerFixedPrices();   // fixed prices at a Car Showroom: saved per showroom, every offer at the asking price, fewer offers sized so a fair price sells, the app and words (DealerFixedChecks.cs)
        MoneyBugs();   // finance minimums at today's prices, the taxi and franchise refusals, kiosk words by the option, one licence charge, a catch at today's prices (MoneyBugChecks.cs)
        Leftovers();   // every object a feature lists for clean-up is made, every text of leisure and photo mode is read (LeftoverChecks.cs)
        Endings();
        Infra2();
        CloudTakings();   // a data centre's cloud takings in the company's sector, books and tape, and the centre's thirty days (CloudTakingsChecks.cs)
        LeasedLines();   // the data centres' leased lines: the table, a rack's profit, who may have one, fees and waits, the line beside a plan, the limits, the save (LeasedLineChecks.cs)
        NetDistricts();   // the player's own network in every district and its own line for a data centre (NetDistrictChecks.cs)
        NetProviders();   // the rival line providers for a data centre: the table, the order fibre is laid in, quotes, lines held, the save, both interfaces, the texts (NetProviderChecks.cs)
        NetTenders();   // the line tenders of the player's broadband company: the table, each hall's schedule, quotes, the buyer's choice, money, the save, the desk, both interfaces, the texts (NetTenderChecks.cs)
        MarketWhySegments();   // why the market moved, the size segments and the player's statement (MarketWhyChecks.cs)
        OwnFallAll();   // a fall of the player's own company's price and why it is told (OwnFallChecks.cs)
        OwnQuarterAll();   // the own company's quarters are whole and its results never reprice it by most of its value (OwnQuarterChecks.cs)
        LoanMeans();   // the loan means test held to a 60 day year (LoanMeansChecks.cs)
        SocialNext();   // the outing's notice whole in every language and each figure's next step (SocialNextChecks.cs)
        Segments();   // who an AI model is sold to: the choice at the start and the re-launch's cost, work, days, save and both interfaces (SegmentChecks.cs)
        AiTraining();   // a lab's own AI racks train its models first, a cloud or not, and set how fast; rented compute tops up to 200 a day; rival labs alike (AiTrainingChecks.cs)
        Ventures2();
        PocketChecks();   // cash on you: the pocket against the wallet, the hook around every booking, the thieves' take and the save's line (PocketChecks.cs)
        StartupMoneyChecks();
        StartupTermsChecks();
        StartupFoundingChecks();
        StartupExitsChecks();
        SellTenthChecks();
        SaleHoldersChecks();   // a firm sold in the Services app: its investors, co-founders and staff with options are paid as an exit pays them, and the player is taxed on their own part (SaleHoldersChecks.cs)
        ExitTaxChecks();
        ExitMarketGainChecks();   // a founder's sale of a listed firm's shares in the Stocks app is a capital gain on the return (ExitMarketGainChecks.cs)
        ExitBasisChecks();   // shares bought back carry their cost, and the whole listed company's founder is taxed on a sale or a won bid (ExitBasisChecks.cs)
        ExitJobChecks();
        SaleTermChecks();   // the terms a firm's sale is accepted on: shares, a slice, an earn-out, a contract; never more than their rules, nothing twice, a lock that holds (SaleTermChecks.cs)
        SaleReviewChecks();   // the lawyer reads an offer for a firm: every case, a contract's loss, Law 39 against 40, nothing changed, the session and the texts (SaleReviewChecks.cs)
        StartupRivalsChecks();
        PartnerChecks();
        ResearchChecks();   // the tech firms' labs: the technologies, the points, the projects, the rivals' labs, the balance, the save, the review and the time (ResearchChecks.cs)
        ResearchTieChecks();   // the labs' ties to the marks of a product at work for clients, the holding company's pooled lab and the partnerships' rivals (ResearchTieChecks.cs)
        Firms();
        Competitors();
        LetGo();        // a building let go: the utilities' accounts and bills, business pressure's closures, an underground car park never supplied (LetGoChecks.cs)
        SoldBack();     // a building sold and put back as the player's for nothing goes back to its buyer, a purchase since stays the player's (SoldBackChecks.cs)
        Hiring();
        Buyout();       // buying out a notice: the price, who can be bought out, the rival's seeded once-only choice, the sources and texts (BuyoutChecks.cs)
        SearchRush();   // rushing a search firm's search: the price, which searches can be rushed, the one place that decides, the option and the texts (SearchRushChecks.cs)
        Tech();
        ListSector();   // a listed company's sector from what it earns now: the mix, the review, the load, the save (ListSectorChecks.cs)
        ExitStockChecks();   // a firm that listed on its own is a stock: the shares kept once, the lock-up one, the money lawful, every ending, the city's startups, the saves (ExitStockChecks.cs)
        OwnDesk();      // working at a desk of one's own tech firm: the minutes by the day, the crew's points, the professions, the save, the sources and texts (OwnDeskChecks.cs)
        OwnWork();      // own work keeps up the skills of the work done, can be started at a desk of an office business and has its hours picked on the panel's slider (OwnWorkChecks.cs)
        DeskSeat();     // every seat at a desk or station is one pair: held or given back at once, begun before it holds, stood up on every end; the test and texts (DeskSeatChecks.cs)
        DeskScreens();  // the screens at a computer desk lit while somebody is seated there to work and dark when they stand up, for the player and the staff the mod seats (DeskScreenChecks.cs)
        Careers();
        WorkPace();     // place keys, the professions a type employs and the save's writer, as they were (WorkPaceChecks.cs)
        LifePace();     // utility accounts and Flare's shops seen from their indexes, as the passes found them (LifePaceChecks.cs)
        Apps();         // the apps' clicks: a table written as it scrolls, the Ledger's pages kept, a photo's small copy made a row at a time (AppsChecks.cs)
        CartQueue();
        GigMusic();     // the player's own gig music (GigMusicChecks.cs)
        RealNames();    // the player's own company names, told on screen only (RealNamesChecks.cs)
        Small();        // sweep 52, small: the names file, the Open Roles raise, the Campus cards, the careers' events (SmallChecks.cs)
        GigPay();       // what gigs pay: the table by effort and skill, a day's tiredness, a first week, the earnings of three ways to play, a rota shift's whole wage for work done early (GigPayChecks.cs)
        CartSound();    // the drinks cart heard: the order cue, its one reminder, the till, the option and the texts (CartSoundChecks.cs)
        HairFog();      // hair in a street lamp's haze (HairFogChecks.cs)
        BugsMisc();     // the Guide audit's smaller bugs: the police report, the coat, a preset's value, the save report, a hand-over in a session, the school's hours, the cart (BugsMiscChecks.cs)
        VendorCartFixes();   // the drinks cart off crossings, its pitch checked after the cut, a customer who cannot reach it replaced (VendorCartFixChecks.cs)
        UiStocksFixChecks();   // the Stocks, Company, Tech and Flare pages against the old pages (UiStocksFixChecks.cs)
        UiGarageHostChecks();   // the Garage's lists as the garage strip (UiGarageHostChecks.cs)
        UiKit2Checks();      // the kit's second pass: a table cell's card, a row's blocks, any column sorted, a chart's least span, the search's suggestion (UiKit2Checks.cs)
        StockerFixes();      // the shelf to stock shown as soon as a box is carried in, its marker cleared on the way out (StockerFixChecks.cs)
        JobReach();          // the cleaner's dirt only where the mop goes and a floor left a patch still done, the stocker's shelf looked for at once and by the clock (JobReachChecks.cs)
        TypingKeys();        // no shortcut fires while a text field has the keyboard: every key reader asks, every field stands on the game's layer (TypingChecks.cs)
        ScrollHints();       // the wheel over a list's rows reaches the list, the phone folds with the HUD on, the key chips keep left of the phone (ScrollHintsChecks.cs)
        AppDeckChecks();     // the player's bar and favourites: rules, stored line, frame's list, sources (AppDeckChecks.cs)
        HudStart();          // the fonts read on past the loading screen's hold, every wait of the HUD's start named in Player.log (HudStartChecks.cs)
        PhoneReach();        // a folded phone always has a way back: the bar's button, the key, the cause in Player.log (PhoneReachChecks.cs)
        AgeDriver();         // the age in a talk's header, and the private driver's button on the bar (AgeDriverChecks.cs)
        GlyphAtlases();      // a text's characters are in an atlas before it is built, and built again if they come late (GlyphChecks.cs)
        PhoneMap();          // the HUD over the phone after the map, the phone cut at the bar, the fast forward pressed, the help put back a frame later (PhoneMapChecks.cs)
        Work();
        Desks();
        SetOff();       // a class's desk, the work desk and the computer at home: set off as the game's activities, stood up whatever fails, the keys (SetOffChecks.cs)
        SessionDesks(); // the school's and the university's desks in a Going Public session: never the game's study panel, which it takes (SessionDeskChecks.cs)
        Life();
        CareerPay();    // what the professions pay against the gigs, how long courses take, the reviews' pace, the climb, a timetable against the working days (CareerPayChecks.cs)
        Own();
        FamilyStudy();
        Districts();
        Interiors();
        Designs();      // the ready-made designs: the firms' folders, the names, the showroom's lot, and the plan from the game's own design files (DesignChecks.cs)
        Goods();        // the gym goods and the new flowers: the catalogue, models, holidays and seasons, rivals' ranges, texts, wiring (GoodsChecks.cs)
        Shops();        // the new kinds of shop: the catalogue against the game's goods and furniture, hours, help pages, icons, texts, wiring (ShopChecks.cs)
        BusRide();
        PlayerBank();
        Branches();     // the bank branches: an hour's customers, visits in the bank's books, the reach over many branches, a branch that pays, the save, the option off (BranchChecks.cs)
        BankLevels();   // the bank's levels and the owner's pay: each level's limits binding, moving up, an older save's bank fitted, the pay's split, the balance figures (BankTierChecks.cs)
        BankDividendChecks();   // the own bank's automatic dividends: the times, the share to the cent, what holds one back, off as before, the save, the page, the texts (BankDividendChecks.cs)
        BankRiskChecks();   // the own bank's risk, credit cards and trading desk: the levels, credit risk by the cycle, a run and its tools, the waterfall, the card book, the owner's card, the desk, the lines, the save, the texts (BankRiskChecks.cs)
        Life24Checks(); // part-timers with set hours, family holidays that rest every need and the Black card tier: the tables, the rota, the books, the saves, the places that carry each, the texts (Life24Checks.cs)
        FlightChecks(); // holidays that leave from the airport: check-in's window, the timetable, the messages, a change's fee, the ticket's days, the save, the places that carry it, the texts (FlightChecks.cs)
        BankPayFixes(); // the own bank's name on its lines and a fixed pay paid in full: the report's national bank reproduced, what holds it back, the save, the texts (BankPayFixChecks.cs)
        Office();
        CivicFixes();   // the player's own canvasser's leaflet, the bridges to Standing and the court, the donation cap (CivicFixChecks.cs)
        Construction();   // the rebuild and plot kinds in the save, in the host's line and in the texts (ConstructionChecks.cs)
        SaveLinesKept();
        Morning();
        DayCost();      // forty tech firms: the day's look-ups by number and by firm against the walks they replace, their time and growth, a press at the Exchange House's desk (DayCostChecks.cs)
        EndScale();     // the end game at scale: each venture's costs, upkeep, staff and income by size, the payback, old saves phased in, the option off (EndScaleChecks.cs)
        Sessions();     // the desk sessions: the registry, the schedule and furniture, managers' seeded choices, reminders, the save's line, the weekly team meeting and its week, the sources, the texts (SessionChecks.cs)
        HqDesk();       // the desk of an HQ: the click at every free desk and a notice that says marked only when it is (HqDeskChecks.cs)
        HoldMeeting(false);   // "Hold meeting" at the owner's desk: the sessions table, every state of what a firm can lack, a stuck save, the panel's redraw and walk, the texts (HoldMeetingChecks.cs)
        TechScale();    // the tech money scale: budgets, audience to sales and the bands, costs, one market, a studio over ten years against the end game, the one month rule (TechScaleChecks.cs)
        UiKit();        // the interface kit: tokens, fonts, text, motion, focus, every registered screen at every frame, language and look, the rules failing once, sources, texts, timings (UiChecks.cs)
        UiCleanupChecks(); // the dead dashboard page kind gone, every decision card's choices lifting (UiChecks.Lift.cs)
        ChartPlotChecks(true); // every kind of chart with every hard case of values: nothing drawn outside a plot, bars from nothing, few ticks that read apart, the report's EconoView page (UiChecks.ChartPlot.cs)
        UiIconChecks(); // the icons: Phosphor's outlines, both variants, filled as their winding says, pinned and regenerated (UiIconChecks.cs)
        HudKitChecks(); // the HUD's pieces and host: the UI zoom, the world prompt inside the screen at every frame, every pill whole in every language, the activity's states, the money's changes, no key taken, the cost (UiHudChecks.cs)
        MinimapChecks(); // the minimap's card above the kit's bar and clear of its pieces, its canvas between the HUD and the windows (UiMinimapChecks.cs)
        BlueprintsUiChecks();   // the pause menu's blueprints window (UiChecks.Blueprints.cs)
        HelpUiChecks();         // the game's help window (UiChecks.Blueprints.cs)
        PauseMenuChecks();   // the pause menu: the time played in the save, a save's age and the time in words, the game's save list and loading (PauseMenuChecks.cs)
        SaveFixChecks();     // the six faults around saving: the autosave's mark and hold, the pause menu's line, load and save over, the Permadeath question (SaveFixChecks.cs)
        TooltipChecks();   // the tooltip card: placing, customers shared, the days of net worth and its card, the live code's promises (TooltipChecks.cs)
        DesignerItemChecks();   // the interior designer's RLO fit-out tab, the facts on a tile and the old floor sold back (DesignerItemChecks.cs)
        UiGrids();      // the app window's page shapes (diary, board, reader, settings list, conversation, message list, feed, edition) and the kit's links (UiGridChecks.cs)
        PhoneKitChecks();   // the kit phone: every app on one page, the nav bar still, its own height, the apps' colours, the sources (UiChecks.Phone.cs)
        ActivityKitChecks();   // the activity panel, time skip, funeral and time of day tool on the kit: every activity through the one panel, the game's keys left to it, its sources (UiChecks.Activity.cs)
        Studio();       // the game studio: the plan, building, the sessions, hype and reviews, the bands and no cap, ten years, the models, after launch, bonuses, rivals, old saves, the save, the screens, the texts (StudioChecks.cs)
        SectorChecks(); // the other tech firms: the shared markets from the city, the curves for the old clamps, rivals by the same rules, IT work, data centres and the cloud, the desk sessions, old saves, the save and the shared part, the screens, ten years, the costs (SectorChecks.cs)
        QuitGuards();   // the game is left or the save list opened only from the death card, never by a tab sharing its command number (QuitGuardChecks.cs)
        NewsAuditChecks();   // the News audit: the Newsstand's Reading tab, fixing a loan's rate, the Economy app's unemployment, a business that opens (NewsAuditChecks.cs)
        FirstDaysChecks();   // the day-one list, "Your first days" and its hint on the second city day: ticks, hint, save line, texts, sources (FirstDaysChecks.cs)
        BugReports();   // "Report a bug": report.txt, the user folder taken out, a log's tail, the mod's lines, nothing sent (BugReportChecks.cs)
        Rivals();       // the rival tycoons: growth, pace, bounds, counters, a takeover, a seed, the save and the texts (RivalChecks.cs)
        Wages();        // wages the mod raises: the report's 30 days reproduced, the cap, one rise a period, the repair on load, every write bounded (WageChecks.cs)
        StaffWageChecks();   // one wage everywhere: what every page and the game's own screens show is what a day charges (StaffWageChecks.cs)
        StaffRaiseAnswers();   // raises answered together and by themselves, and the wage in My Employees' review before hiring (StaffRaiseChecks.cs)
        BrandRec();     // three gyms' recognition over 20 days, tenths shown, mornings missed, a quit influencer's paid posts, paid posts counted and saved (BrandRecChecks.cs)
        HourWatchChecks();   // the game's morning deliveries kept whole: the report's stopped hour reproduced, the pricing plan that threw, what was stuck at a load, a healthy week left alone (HourWatchChecks.cs)
        DayRoll();      // the game's night kept whole: the report's growing payroll and stuck brand reproduced, unknown goods taken out of the market, hours a stopped night left put right (DayRollChecks.cs)
        Founding();     // the start days of the player's businesses kept across a moving company's move: the report's 0.3 years reproduced, a moved business keeping its age, an unknown one not day 0, estimates, the save line, every feature asking the one place (FoundingChecks.cs)
        Photos();       // the Camera and the Gallery: names, the cap, deleted saves, the order from a folder, the photo and its small copy to Flare, the camera's rules, the restore, the sources, the texts (PhotoChecks.cs)
        Gallery();      // the Gallery: the photo that would not open, one tap, albums, days, rows in view, before and after, favourites, texts (GalleryChecks.cs)
        GuideMarks();   // the mod's marks on the game's destination guider: whose a marker is, Hide whatever was believed, the watch by time, owner and scene, unloading, the accident's own end (GuideMarkChecks.cs)
        TextBoxes();    // issue 22: a call's or a talk's text box closed however it ends (the phone shut, Esc, hung up, left, a door, a load, its own time), the panel's handle back after a call, the holds' own values (TextBoxChecks.cs)
        BugBooks();     // "Report a bug" with the staff and the money: each wage against the game's own with its hours, a day of each rota, yesterday's and today's money by kind and place (BugBooksChecks.cs)
        Beta();         // the beta channel: the tag a beta build carries in its version, none in a public build (BetaChecks.cs)
        Versions();     // versions across 1.0.0: the compare, the order and key of a version, and every row of What's new's table held to them (VersionChecks.cs)
        UiShaders();    // the pink text on a Mac: the faces given a text shader of the running game's on every system, a face without one left out, the check's line (UiShaderChecks.cs)
        HostPlatform(); // the mod on a Mac: the log's place, the report's paths, the packs aside, a session's key, the bundles' check and its line, the sources (PlatformChecks.cs)
        FontFallbacks(); // the Korean and Chinese text that was not drawn: the game's fallback fonts copied with the face's line and ordered by language, room in every text's box, every character of every language against the census of the game's fonts (FontFallbackChecks.cs)
        Ui33();         // 27 Nov fixes: All apps' scroll end, a district in words, "1 day", a candidate's asked wage (Ui33Checks.cs)
        CardFix();      // the credit card: paid off by hand inside a debt arrangement and the arrangement ended once, one miss a statement, the overdue minimum carried (CardFixChecks.cs)
        EconomyFixes(); // brands, services, the dealership and property: money paid short or twice, figures stale or a day out, state never put back (EconomyFixChecks.cs)
        CompanyFixes(); // running a business: a campaign's report, the day's books, cover, licences, a strike's overtime, a rival's offer, the strike's day (CompanyFixChecks.cs)
        CompanyAll();   // the Company app on the kit: its new answers, hand down, late days, leases, rota plans, the tax reserve, licences and the screens (CompanyRunChecks.cs)
        KitListsAll();  // the kit's lists that ran past their room, a delivery's typed amount, the lowest price and the hire button (KitListsChecks.cs)
        RotaFixes();    // the staff rota planner: a choice kept, a job never stuck, raises in the stamp, a confirmed plan as confirmed, the goods, the ladder, the page (RotaFixChecks.cs)
        EconomyFixes2(); // the own bank, the city, the web shops, investors and the Finance app: days run while off, money paid short or twice, sums at the start's prices, state lost (EconomyFix2Checks.cs)
        ShortCash();    // the overdraft pays whatever leaves the cash under nothing, the import payment is in the books, the bank's profit a day (OverdraftChecks.cs)
        BankingFixes(); // the player's banking: the student loan kept, an approval's interest once and on what is financed, a card paid early, a quest loan, loans priced again, the lender's fee (BankingFixChecks.cs)
        CompanyBooksChecks(); // the company reads yesterday's statement after every feature's day has booked its takings, and puts a false run of losses right (CompanyBooksChecks.cs)
        StartDebtChecks(); // the student loan a new game starts with: the amounts held to the courses' fees, a payment the loans page leaves alone, which game is new, what a missed payment does, the save, the option and its texts (StartDebtChecks.cs)
        SocialFixes();  // the social life: a loan's few more days, a report placed indoors, a missed call's favour, one trainer a cast, an outing put forward kept (SocialFixChecks.cs)
        SocialSteps();  // a step asked too early says how many days to wait and stays; the age a stranger is told matches the face (SocialStepChecks.cs)
        LoveStages();   // the pace of a relationship (days a stage takes and the figures that follow) and why Ask them out is not there (LoveStageChecks.cs)
        DateTiming();   // a greeting fits the days apart, lateness is the player's own, a walking companion keeps the player's pace and starts at a sight (DateTimingChecks.cs)
        PeopleAge();    // the People page: each person's age, a year more at each birthday, in every language; the Guide names People as a contact (PeopleAgeChecks.cs)
        MorePeople();   // more people to meet: the first eight kept, every place bringing somebody new up to 400, the later people's own record, the circle (MorePeopleChecks.cs)
        Romance();      // who the player can fall for: their sex and age against the player's, the cast and the street made and judged by one rule, nobody made on the edge of the gap, the age a face brings, the city's couples, the option, the People page's texts (RomanceChecks.cs)
        Friends29();    // meeting somebody's friends as a game: what each person is into, hints, the quiz and its worth, first impressions from the player's name, the save, the options off (Friends29Checks.cs)
        LoseTouch();    // losing touch: who can go and why not, the slot given to somebody new, a full cast making room, Flare letting go (LoseTouchChecks.cs)
        OnePerson();    // one face for one person: Alex and Mom fixed, a roommate's copy following the record, an old save mended once, every scene reading it (OnePersonChecks.cs)
        CinemaFixes();  // a film with a friend: rested as in the game's own cinema seat, given back on every way out (CinemaFixChecks.cs)
        PartnerTalk();    // the partner: Social's calls, texts and outings count as talking for family life (PartnerTalkChecks.cs)
        ExerciseFixes();
        MealFixes();    // a completed meal fills once by the game's food and records bought food through the bridge
        FixW2Audit();   // the logic audit of wave 2: the part-day slider of every shift that can stop part way, the funeral's backup, the offer's interview line, the clothes New filter, a car's fuel use and seats, the cargo move, a table's day, the rival's crew, the manager's double booking, Fill the gaps, the time skip's pace, the texts and cost lines, and 84 days (FixW2Checks.cs)
        ClientHours();  // cleaning and stocking: a client open for the walk and the work, one closing calls the job off, the clock paid up to closing (ClientHoursChecks.cs)
        ClockSettles(); // a shift cut short while the clock runs: the units it had done paid once, a fault paying nothing, the time machine's minutes heard before the run is let go (ClockSettleChecks.cs)
        TechFixes();    // the tech sector: a board that cannot hire, a pitch whose meeting never opened, the utilities asked safely, an interview cut short (TechFixChecks.cs)
        TechMoves();    // a tech firm moved by the moving company: its data follows whole, a save left behind is put back, nothing followed with a doubt (TechMoveChecks.cs)
        Tech36();       // a listed tech firm that moved keeps its listing and lock-up and all that is kept under its building; the designers' lift; the manager's rival offers and leavers; contracts (Tech36Checks.cs)
        TechUpdate();   // a tech firm's record kept when its business is not read, the copy of the last good read and the one-time repair (TechUpdateChecks.cs)
        BusKerb();      // no car but the player's stands in any bus stop: every place's zone, the game's cars gone at once and its lanes gated, every path of the mod asking one question (BusKerbChecks.cs)
        VehicleFeelAll(); // a car of another mod given the game's soft ride, the front springs' travel kept at the full pedal: the rules, the model, the sources, the texts (VehicleFeelChecks.cs)
        LagSecond();    // the stutter every second: which stretch of the mod's clock the engine's frame time is, and the mod never driving the engine's clock (LagSecondChecks.cs)
        TestShopsAll();   // the test tool that takes businesses over: the pick, the notice, the refusals, the texts (TestShopsChecks.cs)
        BizFactsAll();  // a business and a building on every card of the kit with the valuation and the market value (BizFactsChecks.cs)
        StartBizAll();  // BizMan's Start a business page: the list and its detail reachable, the game's facts, the sharp pictures (StartBizChecks.cs)
        FoundBizAll();  // a business started from an empty rented place for every kind, each page action in its own case, the open switch, a refused press said (FoundBizChecks.cs)
        PricePageAll(); // the lowest market price kept current on the game's own pricing page: the rules, the sources, the texts (PricePageChecks.cs)
        BizPaceAll();   // what the mod adds to BizMan's open, switch and tab change: the rules, the book, the registration filter and the start screen's walk timed on a large save, the sources, the texts (BizPaceChecks.cs)
        DaySpreadAll(); // the game's midnight spread over frames: a step queued is played in a later frame, a slice a frame equals the job at once, the save and the next day finish it, the weekly look of the investors (DaySpreadChecks.cs)
        MidnightAll();  // the midnight of two players' reports: the newest transaction by one copy, the population's links found in one look-up and left as the walks left them, the held lines in order, the budget by the clock (MidnightChecks.cs)
        Money37();      // the bank's Cards page whole and truthful, EconoView's business page telling where the money came in, the listing page's requirements and name (Money37Checks.cs)
        BizIncome();    // BizMan's income: every money line through BizBooks.Book, every key of the mod's businesses in one list of BizLines, the day's refresh, the self-check line (BizIncomeChecks.cs)
        DayResults();   // the day-end panel and the top bar show the game's profit or loss with the mod's money, transfers left out: the counting rules, the self-check line, the option and the texts (DayResultChecks.cs)
        KitFlareNeeds(); // Flare's rating and address on the kit, raw keys among words, the needs' bars' size and place (KitFlareNeedsChecks.cs)
        BizManOfferAll(); // BizMan makes offers on the kit: the game's boxes and buttons, the press that reaches its method (BizManOfferChecks.cs)
        Ui27Checks();     // BizMan's alert rows and price marks, the Company's reports and claims by place (Ui27Checks.cs)
        BizManUniformsAll(); // BizMan's settings page gives a role its uniform preset on the kit, the editor's name kept on every word (BizManUniformChecks.cs)
        UiBizman20Checks();   // the purchasing tab says why no plan is added, an employee's card on hover and focus, blank columns and cut text (UiBizman20Checks.cs)
        BizManLink();   // the Company app's Open in BizMan: on every business's page, the game's BizMan.Open for the player's own business, the notice, the texts (BizManLinkChecks.cs)
        MarketFixes();  // the stock market: a guest's trade lines culture-free, the index steady as companies join over the cap, the tape swapped safely, the chart's guard (MarketFixChecks.cs)
        WorkUiRules(); // the work interface's new rules: standing, colleagues, other applicants, seats, tutors, grades, rivals' offers, posts, past jobs, sellers (WorkRulesChecks.cs)
        CareersFixes(); // education and careers: stood down once the guard has switched it off, no sitting on a disabled host, a lost course never read back (CareersFixChecks.cs)
        BoardPlaces();  // a help-wanted board kept where it was, a meeting place told by its address, nobody thrown down by a bicycle mounted (BoardPlaceChecks.cs)
        MeetingPlaces(); // a review is held where the player can go: a board that stands, named with the shop it is outside and the way in, else the phone (MeetingPlaceChecks.cs)
        DriveMap();     // the driving test that cannot start (examiner never aboard, time stopped, a car that will not go) and the employers found on the map and in the Career app (DriveMapChecks.cs)
        InterviewPlaces(); // an interview where it is held: in at the door behind the black screen and out again, at the home's computer, every end (InterviewPlaceChecks.cs)
        HomeworkCounts(); // homework counts across sittings: minutes carried, finished over two, saved and loaded, the early-stop notice and hint (HomeworkCountChecks.cs)
        StudyClear();   // study and careers said clearly: where each exam is sat, the notices and desks that say it, every refusal naming what is short with its numbers (StudyClearChecks.cs)
        ClassCounts();  // a class, homework or exam being sat is never lost: settled once by its own record, the hourly pass asks the book, the clock's minutes, the school desk's keys (ClassCountChecks.cs)
        ActivitySkips(); // every activity that offers the time machine counts its minutes by the clock, once, a cancelled skip's too (ActivitySkipChecks.cs)
        DeskStarts();   // a classroom door, a school desk and the Campus app begin a class or exam by one rule; no button the game's panel cannot fill or dim (DeskStartChecks.cs)
        HiddenPanels(); // in a Going Public session, which hides the game's activity panel and presses Start for the player, a desk's class or exam begins (HiddenPanelChecks.cs)
        Layoff();       // an employer that closes, is bought, loses its building or moves: the job ends as a lay off with pay and a good reference, or follows it (LayoffChecks.cs)
        ShiftOpen();    // every job's week inside its workplace's opening hours, a save's put right at load, a day shut at its start excused, the rota's shut clients (ShiftOpenChecks.cs)
        Ladder();       // the management ladder at a city company: the ranks' powers, the company seeded, every task decided by the rank that may, promotion with its tools, the save (LadderChecks.cs)
        AgencyDesk();   // a seat at a recruitment office's desk always offers the jobs board (never the Basic HR course) or recruitment (the course first), the game's dialogue taken while the working life is on (AgencyDeskChecks.cs)
        OptionKeysFix(); // the options kept under the mod's own id for every copy: the older copies' values brought over once, the running copy's first, the sources, the texts (OptionKeysChecks.cs)
        HomeFixes();    // home life: the roommate's talk test with no character, the door to social life nobody read, rain and sleep in a hotel room (HomeFixChecks.cs)
        NeedsPanel();   // the bars of hygiene, stress and home stand whenever the game's top bar does, wherever the player is and however they are; the home bar waits for a home (NeedsPanelChecks.cs)
        WorkBreakChecks();   // a coffee or a glass of water at the machines of a business of the player's own or the building of their job (WorkBreakChecks.cs)
        LifeFixes();    // life events: news of the player's home, building, neighbours and landlord only to a player with a home (LifeFixChecks.cs)
        LineNeedRule(); // random lines only when what they take for granted is the player's: a fridge, a flat, a landlord, a car; every random line's English read for it (LineNeedChecks.cs)
        PremiseChecks(); // no notice of a rival's attack or ask for a tour without a business, no line twice running from one person, standing sites on pavement only, every sent line's premise (PremiseChecks.cs)
        VehicleCosts(); // vehicle costs: a purse past an int took 2.1 billion as a life event's loss; money into an int, a car's costs on their worst input, the wrong charge paid back (VehicleCostChecks.cs)
        TravelFixes();  // travel: the hotel room refused while the game was paused, the cottages' board by a house (TravelFixChecks.cs)
        ChessFixes();   // street chess: the whole setup clear of crossings in both placement paths (ChessFixChecks.cs)
        FrameFixes();   // the first car's and the street chess stutters: What's new in all eleven languages (FrameFixChecks.cs)
        ContactsTalk();   // the Contacts thread keeps a call's conversation: the history's order, caps, save, the places that keep and read it, What's new in all eleven languages (ContactsTalkChecks.cs)
        LedgerFixes();  // the City Ledger: a kiosk copy never charged when the page cannot open, the subscription's lines (LedgerFixChecks.cs)
        FamilyWealth(); // the partner takes the player's money by how they lean (FamilyWealthChecks.cs)
        FamilyWish();   // the partner stops working or retrains once the player is rich (FamilyWishChecks.cs)
        FamilyExpect(); // the partner expects a bigger home and more evenings out as the player gets richer (FamilyExpectChecks.cs)
        FamilyWork();   // the partner cuts back to half days once the player is well off (FamilyWorkChecks.cs)
        FamilyFixes();  // family life: a refused passage done at once, the player's own missed appointment booked again, counselling's threshold (FamilyFixChecks.cs)
        FamilyHomeFixes();  // the partner at home: night texts kept for the morning, cooking and watching together, moving about, the chat face to face (FamilyHomeChecks.cs)
        FamilyChores();  // household chores asked when really so and counted when really done (FamilyChoreChecks.cs)
        FamilyHeldTexts();  // the family texts kept for the morning, kept in the save too (FamilyHeldTextChecks.cs)
        ChildYear();    // a child's year of 1 to 52 weeks: the days in it, ageing by the exact day, the next birthday on the page and in the Calendar, a pregnancy's and an adoption's length and texts, every reader, the texts (ChildYearChecks.cs)
        SchoolRide();   // how a child gets to school: the player's own run, the private driver or the city bus, the fare, the fall back, the option off, an older save (SchoolRideChecks.cs)
        FamilyOutings();   // days out with the children: who is offered what, what a day out is worth inside the gap, the hours, golf, the landmarks, the save, the wiring, the texts (FamilyOutingChecks.cs)
        VentureFollowOns();  // a startup's follow-on once a round, back to the share before it and no more, kept in the save, older saves as they were (VentureFollowOnChecks.cs)
        MetaFixes();    // the options page and Report a bug: Import without its backup, a report never left busy, the pages' search and dispatcher lines (MetaFixChecks.cs)
        MoodBuffs();    // the mod's moods: a cap from each catalogue entry, a load puts saved moods back as saved (never through Going Public's scaled add), a save past the cap trimmed once (MoodBuffChecks.cs)
        LaterLanguages(); // Dutch and Turkish: listed wherever the other languages are, as complete as the other translations, What's new numbered and marked (LaterLanguageChecks.cs)
        RivalOffers();  // a rival's offer whose employee has left loses its buttons, every way of leaving, an older save (RivalOfferChecks.cs)
        RivalAnswerSeason50(); // who answers the game's own rival offers (the switch, the manager, the people chief), who is lost and why, a week skipped, the rate offers come at (RivalAnswerChecks.cs)
        RolesTeam37();         // the Team page lists everyone, a business filter on both interfaces, buttons that stay in the row, what a raise or a move reaches (RolesTeamChecks.cs)
        HeadhunterAndProducts(); // names no two people share (a list of everyone in use, doubled names mended), a hire the game refuses, a start that fails said; product limits 12 a firm and 36 together, withdrawn kept 12, said in the app and the Guide (HeadhunterChecks.cs)
        StaffLeaving(); // an employee the mod lets go leaves once, with one wage and one notice; one rival's offer to an employee at a time (StaffLeaveChecks.cs)
        HardTimesTriggers(); // a difficult moment at home comes of what is going on: each one's causes, nothing when all is well, a cause gone, the options, the save, the same state (HardTimesChecks.cs)
        MorningNotices(); // the morning line only from a sleep the game ended, with its hours; the city's news of the night packed into it; four notices' switches (MorningNewsChecks.cs)
        Hustles();      // the Marketplace: listings, worth, haggling, repairs, buyers, visits and their stars, helpers, the save, a year of it, the texts (HustleChecks.cs)
        LifeAuditChecks();   // the Planner and the Calendar on the kit pressed through their flows: the board's hours, Jump to now, notes deleted, done and edited, the Calendar's day (LifeAuditChecks.cs)
        CalendarApp();  // the Calendar: the months of every year length, the grid, each schedule's days against its feature's own rule, an empty month, the sources, the texts (CalendarAppChecks.cs)
        Meals();        // meals and music: the seat a meal is taken to, how long it is eaten, the dance's lift and its cap, every way out, the texts (MealsChecks.cs)
        HeldUnitsChecks(); // the game leaves the mod's buildings alone: claims counted per address, the ignore list's one rule, the night's lists, every way out, nothing saved (HeldUnitsChecks.cs)
        CityReady();    // DLC and update readiness: the city check's table, New York's districts and their order, every table by district with one it does not know (CityReadyChecks.cs)
        FloorsCore();   // the floors of the mod's buildings: floors a building holds, spare floors and a building taken for places, the panel's pages, every way in and out given back, the sources, the words (FloorsChecks.cs)
        BuildTrades();  // the building trades: the trades and what each asks, the courses and ladders, the bar, the match, the inspection and its bribe, the design game and its score, the tender, the book, the sources, the texts (BuildTradesChecks.cs)
        WorkPlace();    // every employer's place of work found: the clock on that names the practice or the site, the marker that stays up, the pin and the pages, the sources, the texts (WorkPlaceChecks.cs)
        NewBuildingsChecks(); // the mod's own buildings: the design picked and where it stands, the lot taken, what refuses one, nothing of them saved, none destroyed in a session, the texts (NewBuildingsChecks.cs)
        EarlyRecordChecks();    // the district's buildings findable at the load's first step: the records in the game's lookups before any mod's city part, the order of the mod's own steps, the same work in the make (EarlyRecordChecks.cs)
        SpecialServiceChecks(); // a made building with one of the game's special services: the special type only with one, the registration as the game fills one, the lists in and out, a branch's contact (SpecialServiceChecks.cs)
        Builders();     // the construction game: the catalogue, the land, the plans and planning, a site, the money, tenders and rivals, the developers, the frame, the store's line, the sources and wiring, the texts (BuildersChecks.cs)
        LooseEndsChecks();   // the applicants' button says Offer on both interfaces; the staff pay option stops a rival's offer, a strike threat and sick days, and the notices name the options (LooseEndsChecks.cs)
        Hire();         // a builder of the city's hired by the player: the quotes, the contract's money, the penalty, the pace, the line, the sources, the texts (HireChecks.cs)
        Absorb();       // buying a rival builder whole: the price, the keep, the field, the bids left out, the owners in the save, the sources, the texts (AbsorbChecks.cs)
        BuilderDesk();  // the front desks: what the desk talks about first, the front desk picked, the office's visitors, the one quote and hire, the click, the tests, the texts (BuilderDeskChecks.cs)
        ConstructionKitChecks();   // the Construction app's licence by floors, the land's monthly asks, the quotes' risk and their save (ConstructionKitChecks.cs)
        BuildModeChecks();   // build mode: the zoning cells on the real plan, sites, prices, rows, the state machine, colours, warnings, demand and the market, whole buildings, the store, the sources, the texts (BuildModeChecks.cs)
        BuildRentChecks();   // build mode's rent a square metre by the building's district, shown and tinted from one figure (BuildRentChecks.cs)
        ToLetChecks();   // the Property app's to let table: the size bands, the rent a square metre, the fixed order, one read, nothing written, the texts (ToLetChecks.cs)
        BuildGroundChecks();   // no ground of a block left unexplained: every spot a square, a held ground or the plan's margin, every column a building, for sale or held, each rule made to fail once (BuildGroundChecks.cs)
        GrowChecks();   // buildings that grow: zoning per square and its tools, the council's zoning, the developer's pick, the steady pace on the real plan, the tiers, tenants, condition, the store, the sources, the texts (GrowChecks.cs)
        PlotJoinChecks();   // leftover plots: the fit rule that leaves a single space, the join the Place tool offers, the city's growth leaving no stretch nothing fills, the sources, the texts (PlotJoinChecks.cs)
        CornerChecks();   // the corner buildings: the corner site rule on the real plan, the four turns, the fit and the ground beneath, the signs, the bundle, the records, the sources, the texts (CornerChecks.cs)
        ParkChecks();   // car parks: the layout of bays on every size of site, the works and their cost, where one may stand, the price band, how full by the hour, leases, the city's builders, the store, the sources, the texts (ParkChecks.cs)
        LandMarketChecks();   // the land market: the city's price, a rival's ask and its answer, the limits, the rivals' own trading and its cadence, the save's part, the sources, the texts (LandMarketChecks.cs)
        OutlookApp();   // the Economy app: its history and the line in the save, a change and its tone, the verdict, the districts' ranking, each piece of advice and its sentence, the charts' scaling and smoothing, the colours' contrast, the texts (OutlookChecks.cs)
        Track();        // Show on map and the construction objectives: what is under way, each line's words, the order, the cap, the claim kept, the one way to the destination, the game's objectives window, the texts (TrackChecks.cs)
        MapFilterChecks();   // a building the construction game finishes registers with the city map's filters when it stands and leaves them when it goes: the rows, the steps, the list, the sources, the text (MapChecks.cs)
        StandNowChecks();   // a building handed over stands at once, and the opening day is not missed: when it stands, the one declaration, the record set up once, the sources, the texts (StandChecks.cs)
        OwnHomes();     // a building the player puts up on their own land stays theirs: a block on sale until its last flat is sold, then its residents', the growth leaving the player's alone, the sources, the texts (OwnHomeChecks.cs)
        ShowFlats();    // show flats and renovations: viewings, buyers and prices, a refit's hours, grade and quote, the fittings' decor, the lines, the game's residential designs, the sources, the texts (ShowFlatsChecks.cs)
        Redevelop();    // redevelopment: refurnishing with the game's designs and its price, an AI business's new layout, the lines, the sources, the texts (RedevelopChecks.cs)
        DistrictSaveChecks();   // the district save: whose a place is, what each record does, put back where it stood, the store's line, nothing at all for a game with none (DistrictSaveChecks.cs)
        DistrictTaskChecks();   // the district's tasks put back at the city load given a row in the objectives window (DistrictTaskChecks.cs)
        DistrictSaveZipChecks();   // the district save's payload in pieces: the same records and the same bytes back as the old line, on any workers, a bad piece caught (DistrictSaveZipChecks.cs)
        UptownNoticeChecks();   // the whole-building diagnostic is never a notice, and an older line still loads (UptownNoticeChecks.cs)
        UptownLifeChecks();   // Uptown as a district of the game: its values, its map quad, its lots, its line, the district save, every table by district (UptownLifeChecks.cs)
        UptownSpecialsChecks();   // Uptown's special places: the table on the plan, its refusals, the importer's goods, the save's records, the sources, the texts (UptownSpecialsChecks.cs)
        UptownBigChecks();    // Uptown's wholesale store and gas station: their lots, their ground and where each stands, the whole designs, the mouths, the sources, the texts (UptownBigChecks.cs)
        GateChecks();         // the vehicle entrances of the copied buildings: the game's garage doors and car parks, which a copy keeps, where each looks out, the mouths kept clear, the sources, the texts (GateChecks.cs)
        MarketsBuild();   // the city's builders on the market and a project's hedge: who is listed, the news and its moves, two machines alike, the building materials, the hedge's rules and money, a project's exposure, the books, the sources, the texts (MarketsBuildChecks.cs)
        LandmarksChecks();    // Uptown's landmarks: their sites, a span of lots, the timetable, the lift, the season, the stadium, the line, the sources, the texts (LandmarksChecks.cs)
        HeightChecks();       // Uptown's and Cedar Heights' height zones: each block's tier, the construction game's limits, the look pick under the caps, the sources, the texts (HeightChecks.cs)
        AmenityChecks();      // the parks and courts on Uptown's empty land: the plots, the fit, the walking ground, giving way, the sources, the texts (AmenityChecks.cs)
        HoopsChecks();        // Shoot hoops at every court and the people at the amenities: the rules, the courts' hoops, the hours and squares, the sources, the texts (HoopsChecks.cs)
        SchoolChecks();       // Birchwood School and the city's schools: the campus on its block, the market, the owner's rule for NPCs, the days, the lift, the line, the sources, the texts (SchoolChecks.cs)
        CrossScreens();       // what one feature's screens and words say that another's makes untrue: the desk of partnerships and tenders, the options' needs, the Guide's money and moves (CrossScreensChecks.cs)
        UniversityChecks();   // the player's private universities: the charter, the students, results and the audit, Standing, a day's pass, the three desk sessions, the line, the sources, the texts (UniversityChecks.cs)
        TestRunChecks();   // the city expansion's test run: its order, its registry and every check in it, the lines it reads, the lots it gives, its carry-over, the summary, the texts (TestRunChecks.cs)
        CivicBuild();   // the city around the construction company: the building code, the one council's zoning, rigged tenders, unpaid bills, the building of the year, the lines, the sources, the texts (CivicBuildChecks.cs)
        Seasons();      // the seasons: the goods' table, the season of a day, the snow of a winter day and how much lies, the cost, the sources, the texts (SeasonChecks.cs)
        LoadPaths();    // load-path parity: nothing tells Continue from Load, the entry points, a game static that is null at a session's first city (LoadPathChecks.cs)
        RivalFirst();   // when the first rival tycoon comes forward, by the option: the steps, the tiers, a season at each, every reader, the texts (RivalFirstChecks.cs)
        RivalPlaceHoldings();   // the game's rivals' buildings by their place in the ranking: the curve, the pace, a new game dealt, a year of gentle days, what is never touched, their fortune by one rule, the sources, the texts (RivalHoldingsChecks.cs)
        SideJobShifts();   // taxi and delivery shifts in the player's own vehicle: the desks' gates, the meter, the firm's share, quality and tips, a vehicle's room, each drop's clock and pay, no fare for no distance, the day, the save, the firms' books, the sources and the texts (SideJobChecks.cs)
        TaxiComfort();  // ride fares' easier passengers: the two tables, the arithmetic, a rough ride under each, the gig reading only the table, the texts (TaxiComfortChecks.cs)
        FurnitureMoves(); // moving furniture: the game's own reason a right click or a place click is refused, whose a thing in the way is, the lines only reading (FurnitureMoveChecks.cs)
        Schemes();      // schemes and inquiries: every figure, the trail and its line, an inquiry's stages, the people, the rivals, the save, ten years of every plan, the pages, the texts (SchemeChecks.cs)
        Networking();   // networking: who holds a position (an introduction more often), each position's two favours once, when they are ready, the save, a job lead's name, the texts (NetworkChecks.cs)
        Loyalty();      // loyalty cards: the tables, members growing and falling away, the bounded lift in the one figure, the costs, no scheme giving back more than it brings unless chosen, the turn, the other owners' shops, the save, the sources, the texts (LoyaltyChecks.cs)
        Cinematic();    // the cinematic shots, a developer's tool: the list and its lenses and names, the picker, where the camera stands and is pulled in, the lights' hours, the focus, the sources, the texts (CinematicChecks.cs)
        Flats();        // flats and studios to buy as a home: the shares of a building, the price of a lease and a first deposit in every district, the listing, the bills once a month, a fold into a building bought whole, a sale, a let flat, the refusals, the save, the sources and the texts (FlatChecks.cs)
        BizAsks();      // the smaller business asks: a parking space in a building's car park and the showroom's suppliers, their rules, caps, saves, pages, sources and texts (BizAsksChecks.cs)
        Suppliers();    // suppliers and contracts: prices and terms, take or pay, the judging of a delivery, the remedy, what is owed, the suppliers' own books, the rivals, the buyer's rules, the save, the pages, the sources, the texts (SupplierChecks.cs)
        Insurance();    // insurance: a car's tier and the driver's record on the Garage's premium, a home's premium, what a claim pays and never pays, the first days, the year's limits, the days of grace, the rivals' cover, the save, the pages, the sources, the texts (InsuranceChecks.cs)
        Giving();       // giving: the steps and caps, the charities' months on a city, the deduction, standing and warmth by the sum given, loans, asks, the rivals, the save, the pages, the sources, the texts (GivingChecks.cs)
        WealthGive();   // the Flare giveaway: its sizes, what the entrants do to the account, the draw, the rivals' giveaway, the replies, the save, the sources, the texts (WealthChecks.Give.cs)
        Wealth();       // wealth: the temper and the one answer to money, gifts and their window, a quarrel mended, leaning for more, the hospital desk's fast lane, the save, the sources, the texts (WealthChecks.cs)
        Police();       // the police career: who may join, the outcome table across ranks and dangers, injury and death only where the switches allow, the rating, pay, dismissal, the file, the sources and the texts (PoliceChecks.cs)
        Fitness29();    // the fitness meter: diet and the idle days against exercise, the morning's one move, the jobs' minimums and the warning, the history, the save, the page, the options and the texts (Fitness29Checks.cs)
        Health();       // health: the draws and the wave, a case's days, plans and claims, bills and the debt, sick leave, the people's day, the staff, the rivals, the save, the option, the pages, the sources, the texts (HealthChecks.cs)
        Subway();       // the districts' subway stations: their place in the game's sorted list, the search, when they stand and when they may go, the people of the line, the campus's gates, the sources (fare, save, session, frame) and the texts (SubwayChecks.cs)
        Stockx();       // the stock market's extras: splits with nothing gained or lost, the fund against its parts, blocks, the bank's own books, the rivals, the save, the sources, the texts (StockxChecks.cs)
        RivalSeen();    // rivals seen around the city: form, car, the seeded week, the world's cap and cost, honest sightings, a greeting's cap, the save, the pages, the texts (RivalSeenChecks.cs)
        Dynasty();      // the dynasty: the tax and its bands, the gifts' window, the will, who carries on, an estate settled to the last unit, the debt, the retired founder, a handover in its steps, the rivals, the city, the save, the pages, the sources, the texts (DynastyChecks.cs)
        Pets();         // pets: the kinds, the needs over any run of hours, a day, an illness and a whole life, the vet and the policy, what is on offer, the home, the show, the counter, the save, the joints and the walk against the models, the pages, the texts (PetChecks.cs)
        Household();    // household staff: the kinds and their hours, wages from the going rate, the cook's dishes, candidates, unpaid visits, the save, money only through the game's call, the texts (HouseholdChecks.cs)
        CopCaps();      // the police caps option: the rules for an officer's head, the one place that dresses them and the shelf that follows the option, the option and its texts (CopCapChecks.cs)
        PatrolOption(); // the patrol option: the street police follow the police options and never the people option, the slider's 0, the older switch taken in, the page, the texts (PatrolOptionChecks.cs)
        Options4();     // Mom's own contact and its one a day, skills that need not fade, a licence of two years, a raise for the whole team, rivals' offers matched (Options4Checks.cs)
        HeavyLicence(); // the heavy goods licence: which trucks need it, the school's steps and waits, its save part, heavy loads on the courier round, the sources and texts (HeavyLicenceChecks.cs)
        PopulationChecks(); // the city's population: the measure, generation, a day with every cent placed, ten years, the labour market, the anchors, the costs (PopulationChecks.cs)
        FlareResidentChecks();  // Flare in the city: residents who follow and hear, attention that moves people between rivals and never makes them, the lift, reviews from real customers, ads, the save, the costs (FlareResidentChecks.cs)
        PopDemandChecks();  // what the people bring the mod's own businesses: the measure, the anchor, ten years, the save, the shared part, the screens, the costs (PopDemandChecks.cs)
        ShowroomStand();    // the Car Showroom's car paid for is the car that stands: the verdict, the cash given back, the chain from the market, the one place a car is made, the sources, the texts (ShowroomStandChecks.cs)
        TurnSignalChecks(); // the player's car signals its own turns: when a turn raises a signal and when it goes off, the driver's own signals never touched, the option, the car given back, the texts (TurnSignalChecks.cs)
        NoticeMuting();     // the mod's notifications by kind: what a switch keeps from popping up, the gate in the maker's place, the list, the cost, the texts (NoticeMuteChecks.cs)
        Graphics();         // Realistic graphics: the table of settings, the Free choice against the switches that start work, every minute of every look in every weather, no jumps, the grey card, the curves, the measurement, the cost, the sources, the texts (GraphicsChecks.cs)
        UiOff();            // the RLO interface off by default: the step that switches a saved "on" off once and never again, who is told, the default and the presets, the order at start, the texts (UiOffChecks.cs)
        OldBuild();         // the notice of the game's build: the question box's room at every zoom and screen, the notice as it was against it, the notice in every language with every part off and with one, the sources, the texts (OldBuildChecks.cs)
        UiGuard();          // a part the guard switched off and what it leaves behind: the bug report's way, the holds let go, the interface's pieces, every hold listed from the sources, the texts (UiGuardChecks.cs)
        UiOldSide();        // what only the kit had, given an equal on the game's widgets: the Economy app's People tab, a firm's whole page in the Tech app, the Mods page's switch that reads a fault (UiOldSideChecks.cs)
        SelfTestAll();      // the in-game self-test: the plan's reading, the step table, the results file, and nothing running, read or made without the trigger file (SelfTestChecks.cs)
        MemLine(true);
        Console.WriteLine(_failed == 0 ? "ALL CHECKS PASSED (" + _run + ")" : _failed + " of " + _run + " CHECKS FAILED");
        return _failed == 0 ? 0 : 1;
    }

    private static void Catalogue()
    {
        int sum = 0;
        foreach (int w in CreditCatalogue.Weights)
        {
            sum += w;
        }
        Check(sum == 100, "the factors' weights add up to 100 (they add up to " + sum + ")");
        Check(CreditCatalogue.Weights.Length == (int)CreditFactor.Count && CreditCatalogue.FactorKeys.Length == (int)CreditFactor.Count, "a weight and a name for every factor");
        Check(CreditCatalogue.GradeFrom.Length == 6 && CreditCatalogue.GradeKeys.Length == 6, "six grades, each with a name");
        Check(CreditCatalogue.GradeOf(300) == CreditGrade.VeryPoor && CreditCatalogue.GradeOf(499) == CreditGrade.VeryPoor, "300 to 499 is very poor");
        Check(CreditCatalogue.GradeOf(500) == CreditGrade.Poor && CreditCatalogue.GradeOf(579) == CreditGrade.Poor, "500 to 579 is poor");
        Check(CreditCatalogue.GradeOf(580) == CreditGrade.Fair && CreditCatalogue.GradeOf(669) == CreditGrade.Fair, "580 to 669 is fair");
        Check(CreditCatalogue.GradeOf(670) == CreditGrade.Good && CreditCatalogue.GradeOf(739) == CreditGrade.Good, "670 to 739 is good");
        Check(CreditCatalogue.GradeOf(740) == CreditGrade.VeryGood && CreditCatalogue.GradeOf(799) == CreditGrade.VeryGood, "740 to 799 is very good");
        Check(CreditCatalogue.GradeOf(800) == CreditGrade.Excellent && CreditCatalogue.GradeOf(850) == CreditGrade.Excellent, "800 to 850 is excellent");
        Check(CreditCatalogue.GradeFrom[(int)CreditGrade.Fair] == CreditCatalogue.LendingThreshold, "the lending threshold is where 'fair' begins");
        Check(CreditCatalogue.GradeTo(CreditGrade.Poor) == 579 && CreditCatalogue.GradeTo(CreditGrade.Excellent) == 850, "the top of a grade");
        Check(CreditCatalogue.ScoreFor(0f) == 300 && CreditCatalogue.ScoreFor(100f) == 850 && CreditCatalogue.ScoreFor(-5f) == 300 && CreditCatalogue.ScoreFor(140f) == 850, "the scale runs from 300 to 850");
        Check((int)CreditKind.Count == 25 && (int)CreditKind.TestAdjust == 15 && (int)CreditKind.Application == 8 && (int)CreditKind.Consolidated == 16 && (int)CreditKind.Bankruptcy == 24,
            "the kinds of event keep their numbers (they are in saves); the new ones follow the old");
    }

    private static void Start()
    {
        Begin(1);
        Check(Score() == CreditCatalogue.CleanStart && CreditCatalogue.CleanStart == 640, "no debts and no record starts at 640 (got " + Score() + ")");
        Check(CreditLedger.Grade == CreditGrade.Fair, "640 is fair");
        Begin(200);
        Check(Score() == 640, "a late start with nothing on file is the same 640");

        // A save with a loan half paid: taken as paid on time for the days that took.
        var loans = new List<LoanView> { new LoanView { Street = "5th Ave", Number = 12, Total = 10000f, Remaining = 6000f, Payment = 100, Interest = 10 } };
        var file = new CreditFile();
        CreditScoring.Open(file, loans, 90);
        Check(file.FirstCreditDay == 50 && file.OldOnTime == 40 && file.StartDay == 90, "a half-paid loan gives 40 days of history");
        Account a = Begin(90, file);
        a.Owed = 6000f;
        a.Due = 110f;
        _income = 2000f;
        int withLoan = Score();
        Check(withLoan > 640 && withLoan < 760, "a loan in good order starts above a blank file, not at the top (got " + withLoan + ")");

        // The same loan with a conviction and a court debt running late starts lower, but from the record, not from a penalty.
        _legal = new LegalStanding { Convictions = 1, LateDays = 3, Outstanding = 900 };
        int withRecord = Score();
        Check(withRecord < withLoan && withRecord >= 300, "a record lowers the starting estimate (got " + withRecord + ")");
        var early = new CreditFile();
        CreditScoring.Open(early, loans, 10);
        Check(early.FirstCreditDay == 1, "the history cannot begin before day 1");
        var fresh = new CreditFile();
        CreditScoring.Open(fresh, new List<LoanView> { new LoanView { Total = 5000f, Remaining = 5000f, Payment = 50 } }, 30);
        Check(fresh.FirstCreditDay == 30 && fresh.OldOnTime == 0, "a loan with nothing paid yet starts its history today");
    }

    private static void CleanHistory()
    {
        Account a = Begin(1);
        CreditLedger.Post(CreditKind.NewCredit, 10000, 1, "loans");
        a.Owed = 10000f;
        a.Due = 120f;
        _income = 1500f;
        int previous = Score(), first = previous;
        bool rising = true;
        for (int day = 2; day <= 200; day++)
        {
            _day = day;
            a.Owed = Math.Max(0f, a.Owed - 100f);
            CreditLedger.File.Roll(day);
            CreditLedger.Post(CreditKind.PaidOnTime, 120, day - 1, "loans");
            int now = Score();
            rising &= now >= previous - 1;   // (a point of rounding either way is not a fall)
            previous = now;
        }
        Check(rising, "a clean history never falls");
        Check(previous >= 800 && previous > first + 100, "a clean history rises towards the top (from " + first + " to " + previous + ")");
        Check(CreditLedger.Grade == CreditGrade.Excellent, "two hundred days on time is excellent");
        Check(CreditLedger.Score.Missed == 0 && CreditLedger.Score.OnTime == CreditCatalogue.PaymentFadeDays - 1, "the app counts the instalments of the last sixty days, today's not yet taken (" + CreditLedger.Score.OnTime + ")");
    }

    private static void Misses()
    {
        Account a = Begin(1);
        CreditLedger.Post(CreditKind.NewCredit, 10000, 1, "loans");
        a.Owed = 10000f;
        a.Due = 120f;
        _income = 1500f;
        for (int day = 2; day <= 40; day++)
        {
            _day = day;
            CreditLedger.Post(CreditKind.PaidOnTime, 120, day - 1, "loans");
        }
        int before = Score();
        _day = 41;
        int effect = CreditLedger.Post(CreditKind.Missed, 100, 40, "loans");
        int after = Score();
        Check(effect < -15 && after == before + effect, "a missed instalment drops the score at once (by " + effect + ")");
        Check(CreditLedger.File.UnseenMissed == 1 && CreditLedger.File.LastMissedDay == 40 && CreditLedger.File.LastMissedAmount == 100, "a miss is kept for the badge and the Planner");
        int second = CreditLedger.Post(CreditKind.Missed, 100, 41, "loans");
        Check(second < 0, "a second miss drops it further");
        int low = Score();

        // Paying on time again: it climbs back, and the misses are gone from the factor after the fade.
        int previous = low;
        bool recovering = true;
        for (int day = 42; day <= 41 + CreditCatalogue.PaymentFadeDays + 1; day++)
        {
            _day = day;
            CreditLedger.File.Roll(day);
            CreditLedger.Post(CreditKind.PaidOnTime, 120, day - 1, "loans");
            int now = Score();
            recovering &= now >= previous - 1;
            previous = now;
        }
        Check(recovering && previous > before, "it recovers over the stated sixty days (" + low + " to " + previous + ", was " + before + ")");
        Check(CreditLedger.Score.Missed == 0, "after the fade no miss weighs on the payment factor");
        Check(CreditLedger.File.OldMissed == 2, "the misses stay on the file's totals");

        // A miss weighs more on a thin file than on a long one.
        Account thin = Begin(1);
        thin.Owed = 5000f;
        CreditLedger.Post(CreditKind.PaidOnTime, 60, 1, "loans");
        int thinEffect = CreditLedger.Post(CreditKind.Missed, 50, 1, "loans");
        Check(thinEffect < effect, "a miss costs a thin file more (" + thinEffect + " against " + effect + ")");
        int part = CreditLedger.Post(CreditKind.PartPaid, 25, 1, "loans");
        Check(part < 0 && part > thinEffect, "an instalment paid in part costs less than one missed");
    }

    private static void Applications()
    {
        Begin(10);
        int before = Score();
        int effect = CreditLedger.Post(CreditKind.Application, 5000, 10, "phone");
        Check(effect < 0 && effect >= -12, "an application dents the score a little (" + effect + ")");
        int second = CreditLedger.Post(CreditKind.Application, 5000, 10, "phone");
        int third = CreditLedger.Post(CreditKind.Application, 5000, 10, "phone");
        Check(second < 0 && third < 0 && Score() == before + effect + second + third, "applying over and over costs each time");
        Check(CreditLedger.Score.Applications == 3, "three applications are counting");
        int previous = Score();
        bool fading = true;
        for (int day = 11; day <= 10 + CreditCatalogue.ApplicationFadeDays; day++)
        {
            _day = day;
            int now = Score();
            fading &= now >= previous;
            previous = now;
        }
        Check(fading && previous == before, "the dent fades over ten days and is gone (" + previous + ")");
        Check(CreditLedger.Score.Applications == 0, "after ten days no application counts");
        for (int i = 0; i < 20; i++)
        {
            CreditLedger.Post(CreditKind.Application, 500, 20, "phone");
        }
        Check(CreditLedger.Score.Factor[(int)CreditFactor.Applications] == 0f && Score() >= 300, "the dent stops at the whole factor");
    }

    private static void OwedAndLegal()
    {
        Account a = Begin(5);
        int clear = Score();
        a.Owed = 50000f;
        int half = Score();
        a.Owed = 100000f;
        int full = Score();
        a.Owed = 250000f;
        int over = Score();
        Check(clear > half && half > full && full == over, "owing more of what could be borrowed lowers the score, to a floor (" + clear + ", " + half + ", " + full + ")");
        a.Owed = 20000f;
        a.Due = 300f;
        _income = 0f;
        int noIncome = Score();
        _income = 3000f;
        int income = Score();
        _income = 600f;
        int tight = Score();
        Check(income > tight && tight == noIncome, "payments against income: comfortable beats tight, and no income is the worst (" + income + ", " + tight + ")");
        Check(CreditLedger.Score.ServiceShare == 0.5f, "the share of income the payments take is reported");
        a.Cap = 0f;
        Check(CreditLedger.Gather().Limit == 0f && Score() <= tight, "owing with nothing to measure against counts as fully used");

        Begin(5);
        int clean = Score();
        _legal = new LegalStanding { Outstanding = 400 };
        int owing = Score();
        _legal = new LegalStanding { Outstanding = 400, LateDays = 2 };
        int late = Score();
        _legal = new LegalStanding { Convictions = 1 };
        int convicted = Score();
        _legal = new LegalStanding { Convictions = 2, Judgments = 1, LateDays = 9, Outstanding = 1 };
        int worst = Score();
        Check(clean > owing && owing > late && clean > convicted && convicted > worst, "the record: a debt, a late debt, a conviction, all of it");
        Check(CreditScoring.Legal(_legal) == 0f && clean - worst == (int)Math.Round(CreditCatalogue.PointsOf(CreditFactor.Legal)), "the record can cost its whole 15% and no more (" + (clean - worst) + " points)");
        Check(worst < CreditCatalogue.LendingThreshold, "a bad enough record alone puts a blank file under the threshold (" + worst + ")");
        var tips = new CreditFactor[2];
        int count = CreditScoring.Tips(CreditLedger.Score, tips);
        Check(count == 2 && (tips[0] == CreditFactor.Legal || tips[1] == CreditFactor.Legal), "with that record, the record is one of the two things to mend");
    }

    private static void Bounds()
    {
        var random = new Random(12345);
        bool inside = true;
        for (int run = 0; run < 400; run++)
        {
            Account a = Begin(1 + random.Next(300));
            a.Owed = random.Next(3) == 0 ? 0f : random.Next(400000);
            a.Cap = random.Next(4) == 0 ? 0f : random.Next(300000);
            a.Due = random.Next(5000);
            _income = random.Next(8000) - 2000;
            _legal = new LegalStanding { Convictions = random.Next(4), Judgments = random.Next(3), LateDays = random.Next(12), Outstanding = random.Next(2) * 500, RecentOffences = random.Next(8) };
            for (int i = 0; i < 40; i++)
            {
                var kind = (CreditKind)random.Next((int)CreditKind.TestAdjust);
                CreditLedger.Post(kind, random.Next(20000), _day - random.Next(80), "x", 1 + random.Next(3));
            }
            if (random.Next(4) == 0)
            {
                CreditLedger.TestSet(300 + random.Next(551), _day);
            }
            int score = Score();
            inside &= score >= CreditCatalogue.ScoreMin && score <= CreditCatalogue.ScoreMax;
            for (int f = 0; f < (int)CreditFactor.Count; f++)
            {
                inside &= CreditLedger.Score.Factor[f] >= 0f && CreditLedger.Score.Factor[f] <= 1f;
            }
        }
        Check(inside, "the score is always within 300 to 850 and every factor within 0 to 1");
    }

    private static void Gate()
    {
        CreditLedger.Close();
        CreditRefusal reason;
        Check(!CreditLedger.CanBorrow(out reason) && reason == CreditRefusal.NotReady, "no file, no loan");
        Check(CreditLedger.Post(CreditKind.Missed, 1, 1, "x") == 0 && CreditLedger.Value == 640, "nothing is recorded while there is no file");
        Begin(1);
        Check(CreditLedger.CanBorrow(out reason) && reason == CreditRefusal.None, "at 640 lenders lend");
        CreditLedger.TestSet(580, 1);
        Check(CreditLedger.CanBorrow(out reason), "at exactly 580 lenders lend");
        CreditLedger.TestSet(579, 1);
        Check(!CreditLedger.CanBorrow(out reason) && reason == CreditRefusal.BelowThreshold, "at 579 nobody lends");
        Check(LendingTerms.Decide(579, 1000f, 50000f) == LoanAnswer.BelowThreshold && LendingTerms.Decide(300, 500f, 1e9f) == LoanAnswer.BelowThreshold, "under the threshold every amount is refused");
        Check(LendingTerms.Decide(580, 1000f, 50000f) == LoanAnswer.Approved, "at the threshold an amount within the limit is approved");
        Check(LendingTerms.Decide(700, 499f, 50000f) == LoanAnswer.TooLittle && LendingTerms.Decide(700, 500f, 50000f) == LoanAnswer.Approved, "the smallest loan is 500");
        Check(LendingTerms.Decide(700, 50001f, 50000f) == LoanAnswer.TooMuch && LendingTerms.Decide(700, 50000f, 50000f) == LoanAnswer.Approved, "no more than the lender will lend now");

        int changes = 0;
        CreditGrade was = CreditGrade.Fair, now = CreditGrade.Fair;
        Action<CreditGrade, CreditGrade> heard = (a, b) =>
        {
            changes++;
            was = a;
            now = b;
        };
        CreditLedger.GradeChanged += heard;
        CreditLedger.TestSet(578, 1);
        Check(changes == 0, "a move inside a grade raises nothing");
        CreditLedger.TestSet(700, 1);
        Check(changes == 1 && was == CreditGrade.Poor && now == CreditGrade.Good && CreditLedger.File.UnseenGrade && CreditLedger.File.LastGradeWas == (int)CreditGrade.Poor, "a change of grade is raised once, with both grades");
        CreditLedger.GradeChanged -= heard;
    }

    private static void Terms()
    {
        const float own = 100000f;
        const int rate = 8;
        bool capRises = true, rateFalls = true, floor = true, shut = true;
        LenderTerms previous = LendingTerms.For(CreditCatalogue.LendingThreshold, own, rate);
        for (int score = CreditCatalogue.ScoreMin; score <= CreditCatalogue.ScoreMax; score++)
        {
            LenderTerms t = LendingTerms.For(score, own, rate);
            if (score < CreditCatalogue.LendingThreshold)
            {
                shut &= !t.Lends && t.Cap == 0f;
                continue;
            }
            capRises &= t.Cap >= previous.Cap && t.Lends;
            rateFalls &= t.AnnualRate <= previous.AnnualRate;
            previous = t;
            for (int lowRate = 0; lowRate <= 3; lowRate++)
            {
                floor &= LendingTerms.For(score, own, lowRate).AnnualRate >= CreditCatalogue.RateFloor;
            }
        }
        Check(shut, "under the threshold the cap is 0 at every score");
        Check(capRises, "the cap never falls as the score rises");
        Check(rateFalls, "the rate never rises as the score rises");
        Check(floor, "a rate is never under 1");
        LenderTerms at = LendingTerms.For(580, own, rate), best = LendingTerms.For(800, own, rate), top = LendingTerms.For(850, own, rate), mid = LendingTerms.For(690, own, rate);
        Check(at.Cap == 40000f && at.AnnualRate == 14, "at 580: 40% of the bank's cap, its rate plus 6");
        Check(best.Cap == 130000f && best.AnnualRate == 6 && top.Cap == best.Cap && top.AnnualRate == best.AnnualRate, "from 800: 130% of the cap, the rate less 2");
        Check(mid.Cap == 85000f && mid.AnnualRate == 10, "half way: 85% of the cap, the rate plus 2");
        Check(LendingTerms.For(579, own, rate).AnnualRate == 14, "under the threshold the rate is the threshold's (it is not offered)");
        Check(LendingTerms.For(800, own, 2).AnnualRate == 1 && LendingTerms.For(800, own, 1).AnnualRate == 1, "a low rate stops at 1");
        Check(LendingTerms.For(700, 0f, rate).Cap == 0f && LendingTerms.For(700, -5f, rate).Cap == 0f, "a bank with no cap lends nothing");
        Check(LendingTerms.MostNow(40000f, 15000f, 1e9f) == 25000f && LendingTerms.MostNow(40000f, 50000f, 1e9f) == 0f, "what is owed to a lender comes off its cap");
        Check(LendingTerms.MostNow(40000f, 0f, 12000.9f) == 12000f && LendingTerms.MostNow(40000f, 0f, -3f) == 0f, "never more than the borrower's means allow");
    }

    private static void Fee()
    {
        Check(LendingTerms.PhoneFee(500f) == 25 && LendingTerms.PhoneFee(1000f) == 25 && LendingTerms.PhoneFee(1666f) == 25, "the fee is never under 25");
        Check(LendingTerms.PhoneFee(2000f) == 30 && LendingTerms.PhoneFee(10000f) == 150 && LendingTerms.PhoneFee(100000f) == 1500, "the fee is 1.5% of the amount");
        Check(LendingTerms.PhoneFee(2010f) == 31, "a fee with a fraction is rounded up");
        Check(LendingTerms.PhoneFee(0f) == 0 && LendingTerms.PhoneFee(-10f) == 0, "no amount, no fee");
        bool rises = true;
        int previous = 0;
        for (int amount = 500; amount <= 300000; amount += 137)
        {
            int fee = LendingTerms.PhoneFee(amount);
            rises &= fee >= previous && fee >= amount * 0.015f - 0.01f && fee <= amount * 0.015f + 25f;
            previous = fee;
        }
        Check(rises, "the fee never falls as the amount rises");
    }

    private static void Folding()
    {
        Begin(1);
        CreditFile file = CreditLedger.File;
        long paid = 0;
        int count = 0;
        for (int i = 0; i < 500; i++)
        {
            _day = 1 + i / 3;
            int amount = 100 + i;
            CreditLedger.Post(CreditKind.PaidOnTime, amount, _day, "loans", 1 + i % 2);
            paid += amount;
            count += 1 + i % 2;
            if (i % 50 == 0)
            {
                CreditLedger.Post(CreditKind.Missed, 77, _day, "loans");
            }
        }
        Check(file.Events.Count == CreditCatalogue.LedgerMost, "the file keeps the last 120 events (" + file.Events.Count + ")");
        long amountOnFile;
        int total = file.Total(CreditKind.PaidOnTime, out amountOnFile);
        Check(total == count && amountOnFile == paid, "folding keeps the totals (" + total + " of " + count + ", " + amountOnFile + " of " + paid + ")");
        long missedAmount;
        Check(file.Total(CreditKind.Missed, out missedAmount) == 10 && missedAmount == 770, "every kind keeps its own total");
        Check(file.Events[file.Events.Count - 1].Day == _day && file.Events[0].Day <= file.Events[file.Events.Count - 1].Day, "the newest events are the ones kept, in order");

        file.Roll(_day);
        int inWindow = 0, missedInWindow = 0;
        foreach (PayDay d in file.Days)
        {
            inWindow += d.OnTime;
            missedInWindow += d.Missed;
        }
        Check(file.Days.Count <= CreditCatalogue.PaymentFadeDays && file.Days[0].Day > _day - CreditCatalogue.PaymentFadeDays, "the days kept are the last sixty");
        Check(inWindow + file.OldOnTime == count && missedInWindow + file.OldMissed == 10, "rolling the days keeps every instalment counted");

        // A day posted out of order lands in its place.
        file.CountPayments(_day - 5, 1, 0, 0);
        bool ordered = true;
        for (int i = 1; i < file.Days.Count; i++)
        {
            ordered &= file.Days[i].Day > file.Days[i - 1].Day;
        }
        Check(ordered, "the days stay in order, one entry a day");
    }

    // The file's line without its header: the days, the events, the totals and the loans.
    private static string Body(CreditFile file)
    {
        string line = CreditStore.Write(file);
        return line.Substring(line.IndexOf("~d:", StringComparison.Ordinal));
    }

    private static void Tests()
    {
        Account a = Begin(30);
        a.Owed = 3000f;
        CreditLedger.Post(CreditKind.PaidOnTime, 50, 29, "loans");
        string before = Body(CreditLedger.File);
        int real = Score();
        Check(CreditLedger.TestSet(560, 30) == 560 && !CreditLedger.Score.Lends, "the test tool sets 560");
        Check(CreditLedger.TestSet(600, 30) == 600 && CreditLedger.TestSet(760, 30) == 760, "and 600, and 760");
        CreditLedger.Post(CreditKind.Missed, 100, 30, "test", 1, true);
        for (int day = 1; day <= 30; day++)
        {
            CreditLedger.Post(CreditKind.PaidOnTime, 100, day, "test", 1, true);
        }
        Check(CreditLedger.File.UnseenMissed == 0, "a test miss sets no badge");
        Check(CreditLedger.TestClear(), "there was something to clear");
        Check(Score() == real && Body(CreditLedger.File) == before && CreditLedger.File.TestOffset == 0, "clearing the test entries leaves the score, the days, the events and the totals exactly as they were");
        Check(!CreditLedger.TestClear(), "nothing to clear the second time");

        // Test entries never reach the totals, even when they are folded away.
        Begin(1);
        for (int i = 0; i < 200; i++)
        {
            CreditLedger.Post(CreditKind.Missed, 10, 1, "test", 1, true);
        }
        long amount;
        Check(CreditLedger.File.Total(CreditKind.Missed, out amount) == 0 && amount == 0, "test entries are never folded into the totals");
    }

    private static void SaveAndLoad()
    {
        Account a = Begin(12);
        a.Owed = 8000f;
        CreditFile file = CreditLedger.File;
        CreditLedger.Post(CreditKind.NewCredit, 8000, 12, "phone");
        CreditLedger.Post(CreditKind.Application, 8000, 12, "phone");
        for (int day = 13; day <= 150; day++)
        {
            _day = day;
            file.Roll(day);
            CreditLedger.Post(day % 17 == 0 ? CreditKind.Missed : CreditKind.PaidOnTime, 95, day - 1, "loans");
        }
        CreditLedger.TestSet(601, _day);
        file.LegalSeen = new LegalStanding { Convictions = 1, Judgments = 2, LateDays = 3, Outstanding = 450, RecentOffences = 1 };
        file.Loans.Add(new LoanMark { Street = "Odd|Name; St~", Number = 7, Total = 8000f, FirstDay = 12, Remaining = 1234.5f, Payment = 66, Interest = 9 });
        file.Loans.Add(new LoanMark { Street = "W 34th St", Number = 120, Total = 25000f, FirstDay = 90, Remaining = 25000f, Payment = 208, Interest = 34 });
        int score = Score();

        var data = new Dictionary<string, string>();
        CreditStore.Save(data, file);
        string line = data[CreditStore.Key];
        Check(data.Count == 1 && line.StartsWith("v=2~h:"), "one line in the save, under reallife:economy, with its version first");
        Check(line.IndexOf('\n') < 0 && line.Length < 8000, "the line is small (" + line.Length + " characters with a full file)");
        bool fresh;
        int version;
        CreditFile back = CreditStore.Load(data, out fresh, out version);
        Check(back != null && !fresh && version == 2, "it loads");
        Check(back != null && CreditStore.Write(back) == line, "a round trip writes the same line");
        if (back != null)
        {
            Check(back.Loans.Count == 2 && back.Loans[0].Street == "Odd Name  St " && back.Loans[0].Remaining == 1234.5f && back.Loans[1].Interest == 34, "the loans come back, a street name's dividers taken out");
            Check(back.Loans[0].Ref == null, "no object is carried across a save");
            Check(back.LegalSeen.Judgments == 2 && back.LegalSeen.Outstanding == 450 && back.TestOffset == file.TestOffset && back.FirstCreditDay == 12, "the header comes back");
            Begin(_day, back).Owed = 8000f;
            Check(Score() == score, "the loaded file scores the same (" + Score() + " and " + score + ")");
        }

        // A later version: a higher number, more fields at the end of records, and a part this version does not know.
        string later = line.Replace("v=2~", "v=3~").Replace("~d:", "|77|new~x:something|new;more~d:") + "~z:1|2|3";
        int laterVersion;
        CreditFile fromLater = CreditStore.Read(later, out laterVersion);
        Check(fromLater != null && laterVersion == 3, "a save from a later version is read");
        Check(fromLater != null && CreditStore.Write(fromLater) == line, "what this version knows of it is all there, written back as this version");

        // Damage: nothing throws, and what cannot be read opens a fresh file.
        var damaged = new[] { "", "v=", "v=0~h:1", "nonsense", "v=1", "v=1~h:~d:~e:~f:~l:", "v=1~h:a|b|c~d:x|y;1|2~e:99|1|1;|||~f:x~l:a|b", "v=1~~~q~h:5", "v=1~e:" + new string(';', 400) };
        bool calm = true;
        int opened = 0;
        foreach (string text in damaged)
        {
            try
            {
                var d = new Dictionary<string, string> { { CreditStore.Key, text } };
                CreditFile f = CreditStore.Load(d, out fresh, out version);
                opened += f != null ? 1 : 0;
                calm &= f == null == fresh;
                if (f != null)
                {
                    CreditStore.Write(f);
                    var s = new CreditScore();
                    CreditScoring.Compute(f, default(CreditInputs), 10, s);
                    calm &= s.Value >= 300 && s.Value <= 850;
                }
            }
            catch (Exception)
            {
                calm = false;
            }
        }
        Check(calm, "a damaged line never throws");
        Check(opened == 5, "a line with a version is read as far as it goes, one without is not (" + opened + ")");
        Check(CreditStore.Load(null, out fresh, out version) == null && fresh && CreditStore.Load(new Dictionary<string, string>(), out fresh, out version) == null && fresh, "a save without the line is a fresh file");
        var many = new CreditFile();
        var text2 = new System.Text.StringBuilder("v=1~e:");
        for (int i = 0; i < 300; i++)
        {
            text2.Append(i > 0 ? ";" : "").Append("0|1|5|1|0|0|loans");
        }
        Check(CreditStore.Read(text2.ToString(), out version).Events.Count == CreditCatalogue.LedgerMost && many.Events.Count == 0, "a line with too many events is cut to the cap");
    }

    private static LoanView View(object reference, string street, int number, float total, float remaining, int payment, int interest = 10)
    {
        return new LoanView { Ref = reference, Street = street, Number = number, Total = total, Remaining = remaining, Payment = payment, Interest = interest };
    }

    private static int Count(List<LoanFinding> findings, LoanNote note)
    {
        int count = 0;
        foreach (LoanFinding f in findings)
        {
            count += f.Note == note ? 1 : 0;
        }
        return count;
    }

    private static void Identity()
    {
        object a = new object(), b = new object(), c = new object(), d = new object();
        var marks = new List<LoanMark>();
        var findings = new List<LoanFinding>();
        var live = new List<LoanView> { View(a, "5th Ave", 12, 10000f, 10000f, 100), View(b, "5th Ave", 12, 10000f, 10000f, 100), View(c, "Wall St", 3, 4000f, 4000f, 40) };
        LoanBook.Sync(marks, live, 5, findings, true);
        Check(marks.Count == 3 && findings.Count == 0, "the first look is quiet");
        Check(ReferenceEquals(marks[0].Ref, a) && ReferenceEquals(marks[1].Ref, b) && marks[2].FirstDay == 5, "each loan has its mark");

        // The list changes: the first is paid off and removed, one is added at the end.
        live = new List<LoanView> { View(b, "5th Ave", 12, 10000f, 10000f, 100), View(c, "Wall St", 3, 4000f, 4000f, 40), View(d, "5th Ave", 12, 10000f, 10000f, 100) };
        LoanBook.Sync(marks, live, 6, findings);
        Check(Count(findings, LoanNote.Gone) == 1 && Count(findings, LoanNote.New) == 1 && findings.Count == 2, "one gone, one new, though all three share a bank and two an amount");
        Check(marks.Count == 3 && ReferenceEquals(marks[0].Ref, b) && ReferenceEquals(marks[2].Ref, d) && marks[2].FirstDay == 6, "the marks follow the objects, not the places in the list");

        findings.Clear();
        live[0] = View(b, "5th Ave", 12, 10000f, 7000f, 100);
        live[1] = View(c, "Wall St", 3, 4000f, 4000f, 60);
        LoanBook.Sync(marks, live, 6, findings);
        Check(findings.Count == 2 && findings[0].Note == LoanNote.ExtraPaid && findings[0].Amount == 3000 && findings[1].Note == LoanNote.PaymentChanged && findings[1].Amount == 60, "paying part off and changing the daily payment are seen");
        findings.Clear();
        LoanBook.Sync(marks, live, 6, findings);
        Check(findings.Count == 0, "nothing changed, nothing found");

        // Across a save: the objects are new, the fingerprints and balances tell the loans apart.
        var file = new CreditFile();
        file.Loans.AddRange(marks);
        int version;
        CreditFile loaded = CreditStore.Read(CreditStore.Write(file), out version);
        object b2 = new object(), c2 = new object(), d2 = new object();
        live = new List<LoanView> { View(b2, "5th Ave", 12, 10000f, 7000f, 100), View(c2, "Wall St", 3, 4000f, 4000f, 60), View(d2, "5th Ave", 12, 10000f, 10000f, 100) };
        findings.Clear();
        LoanBook.Sync(loaded.Loans, live, 9, findings);
        Check(findings.Count == 0 && loaded.Loans.Count == 3, "after a load every loan is known again: nothing new, nothing gone");
        Check(ReferenceEquals(loaded.Loans[0].Ref, b2) && loaded.Loans[0].Remaining == 7000f && ReferenceEquals(loaded.Loans[2].Ref, d2) && loaded.Loans[2].FirstDay == 6, "twins of one bank and one amount are told apart by their balance");

        // The list in another order after the load, and one twin paid down while the mod was away.
        loaded = CreditStore.Read(CreditStore.Write(file), out version);
        live = new List<LoanView> { View(d2, "5th Ave", 12, 10000f, 9000f, 100), View(c2, "Wall St", 3, 4000f, 4000f, 60), View(b2, "5th Ave", 12, 10000f, 7000f, 100) };
        findings.Clear();
        LoanBook.Sync(loaded.Loans, live, 9, findings);
        Check(Count(findings, LoanNote.New) == 0 && Count(findings, LoanNote.Gone) == 0 && Count(findings, LoanNote.ExtraPaid) == 1, "a twin paid down in the meantime is still the same loan");
        Check(ReferenceEquals(loaded.Loans[0].Ref, b2) && ReferenceEquals(loaded.Loans[2].Ref, d2), "the exact balance is matched first, whatever the order");

        // A loan that left the list is not taken for a new one of the same print made the same hour.
        marks.Clear();
        findings.Clear();
        object old = new object(), fresh = new object();
        LoanBook.Sync(marks, new List<LoanView> { View(old, "Wall St", 3, 4000f, 1000f, 40) }, 3, findings, true);
        LoanBook.Sync(marks, new List<LoanView> { View(fresh, "Wall St", 3, 4000f, 4000f, 40) }, 4, findings);
        Check(Count(findings, LoanNote.Gone) == 1 && Count(findings, LoanNote.New) == 1 && marks.Count == 1 && marks[0].FirstDay == 4, "paid off and borrowed again is one gone and one new");
    }

    private static void DailyRun()
    {
        object a = new object(), b = new object(), c = new object(), d = new object();
        var marks = new List<LoanMark>();
        var findings = new List<LoanFinding>();
        // Before the run (the hour event): four loans. a is paid, b is missed (only its interest is taken),
        // c has less left than its daily payment and is paid off, d was changed by the player an hour ago.
        var before = new List<LoanView> { View(a, "5th Ave", 12, 10000f, 5000f, 100, 12), View(b, "5th Ave", 12, 10000f, 5000f, 100, 12), View(c, "Wall St", 3, 4000f, 30f, 40, 5), View(d, "Wall St", 3, 9000f, 9000f, 75, 11) };
        LoanBook.Sync(marks, before, 20, findings, true);
        var after = new List<LoanView> { View(a, "5th Ave", 12, 10000f, 4900f, 100, 12), View(b, "5th Ave", 12, 10000f, 5000f, 100, 12), View(d, "Wall St", 3, 9000f, 8925f, 75, 11) };
        LoanBook.Settle(marks, after, findings);
        Check(findings.Count == 4 && Count(findings, LoanNote.Paid) == 2 && Count(findings, LoanNote.Missed) == 1 && Count(findings, LoanNote.PaidOff) == 1, "paid, missed and paid off are told apart");
        foreach (LoanFinding f in findings)
        {
            if (f.Note == LoanNote.Missed)
            {
                Check(f.Mark.Total == 10000f && f.Amount == 100, "the missed one is the loan whose balance did not move, for its daily payment");
            }
            if (f.Note == LoanNote.PaidOff)
            {
                Check(f.Mark.Street == "Wall St" && f.Amount == 35, "the last instalment is what was left, and the interest");
            }
        }
        Check(marks.Count == 3 && marks[0].Remaining == 4900f, "the marks are brought up to date, the paid-off loan gone from them");

        // The player pays part off during the day; the hour event before the run sees it, so the run's own part is read right.
        findings.Clear();
        var midday = new List<LoanView> { View(a, "5th Ave", 12, 10000f, 2900f, 100, 12), View(b, "5th Ave", 12, 10000f, 5000f, 100, 12), View(d, "Wall St", 3, 9000f, 8925f, 75, 11) };
        LoanBook.Sync(marks, midday, 21, findings);
        Check(findings.Count == 1 && findings[0].Note == LoanNote.ExtraPaid && findings[0].Amount == 2000, "paying part off by hand is its own event");
        findings.Clear();
        LoanBook.Settle(marks, midday, findings);
        Check(Count(findings, LoanNote.Missed) == 3 && findings.Count == 3, "and if the run then takes nothing, all three are missed, the one paid down by hand included");

        // A loan with no daily payment (a bank without settings lets it be set to nothing) is neither paid nor missed.
        marks.Clear();
        findings.Clear();
        var zero = new List<LoanView> { View(a, "5th Ave", 12, 10000f, 5000f, 0, 12) };
        LoanBook.Sync(marks, zero, 5, findings, true);
        LoanBook.Settle(marks, zero, findings);
        Check(findings.Count == 0, "no payment due, nothing to report");
    }
}

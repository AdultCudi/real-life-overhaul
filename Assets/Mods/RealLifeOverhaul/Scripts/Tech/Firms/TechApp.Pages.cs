using System.Collections.Generic;
using System.Text;
using RealLifeOverhaul.GameUi;
using UnityEngine;

namespace RealLifeOverhaul.Tech
{
    /// <summary>The Tech app's tabs and the page of the one thing picked on each.</summary>
    public sealed partial class TechApp
    {
        private static readonly int[] Shares = { 0, 25, 50, 75, 100 };
        private static readonly int[] Bids = { 800, 900, 1000, 1100, 1200 };

        private int _newKind = -1, _newSegment = 1, _newScope, _bid = 2, _bidFirm;
        private bool _newWide;   // a new product made for the whole market, not the niche its firm was founded in
        private int _moveTo = -1, _moveFor;   // the segment an AI model's page offers to move it to (SegmentRules), for the product _moveFor
        private string _newName;   // the name typed for the product about to be started; none: the one the page offers
        private int _newTurn;      // which of the offered names the page shows: "suggest" moves to the next
        private readonly List<FirmPlace> _takers = new List<FirmPlace>(8), _makers = new List<FirmPlace>(8);

        private static long Level(long cents) => cents * Prices.Level / 1000;

        private const string Mod = "reallife";
        private const string SectorGuide = "reallife_meta_title_tech_sector", StartupsGuide = "reallife_meta_title_tech_startups";

        private TableSpec WriteFirms(InfoBox box, FirmsFile f, int day)
        {
            if (Picked(_picked, RivalsRow) != null || Picked(_picked, RivalRow) != null)
            {
                return WriteRivals(box, f, day);
            }
            IReadOnlyList<FirmPlace> firms = _director.FirmPlaces;
            FirmPlace picked = null;
            string id = Picked(_picked, FirmRow), newFor = Picked(_picked, NewProductRow), labFor = Picked(_picked, LabRow);
            for (int i = 0; i < firms.Count; i++)
            {
                FirmPlace firm = firms[i];
                Firm m = firm.File;
                int products = 0, contracts = 0;
                for (int p = 0; p < f.Products.Count; p++)
                {
                    products += f.Products[p].Place == m.Place && f.Products[p].Stage < 2 ? 1 : 0;
                }
                for (int c = 0; c < f.Contracts.Count; c++)
                {
                    contracts += f.Contracts[c].Place == m.Place && f.Contracts[c].Stage == (int)WorkStage.Active ? 1 : 0;
                }
                TableRow row = Row(FirmRow + m.Place);
                row.Set(0, m.Name);
                row.Set(1, TechText.FirmName(m.K));
                row.Set(2, firm.People.ToString(), firm.People);
                row.Set(3, firm.Team.Engineering.ToString(), firm.Team.Engineering);
                row.Set(4, products.ToString(), products);
                row.Set(5, contracts.ToString(), contracts);
                Cents(row, 6, m.Revenue30);
                Cents(row, 7, Level(FirmsRules.Arr(f, m.Place) / 12));
                row.Set(8, TechText.Mille(m.Reputation), m.Reputation, m.Reputation < 350 ? TableRow.Red : TableRow.Plain);
                picked = m.Place == id || m.Place == newFor || m.Place == labFor ? firm : picked;
            }
            if (_rows.Count == 0)
            {
                Say(TechText.T("reallife_tech_row_no_firm"));
            }
            if (picked != null && labFor != null && _director.ResearchHas(picked))
            {
                WriteLab(box, f, picked, day);
            }
            else if (picked != null && newFor != null)
            {
                WriteNewProduct(box, f, picked);
            }
            else if (picked != null)
            {
                WriteFirm(box, f, picked, day);
            }
            else
            {
                _picked = null;
                box.Title(TechText.T("reallife_tech_path_title"));
                Path(box, f);
                Meta.Guide.Point(box, SectorGuide);
            }
            return TechColumns.Firms;
        }

        /// <summary>
        /// The way from a studio up, a step at a time: what it is and where to do it, what it gave once done, and what it still asks for with each
        /// figure and whether it is met (TechPathViews, which the RLO interface draws too).
        /// </summary>
        private void Path(InfoBox box, FirmsFile f)
        {
            TechPathStep[] steps = TechPathViews.Build(_director.PathNow(), _studioWords);
            for (int i = 0; i < _director.PathShown; i++)
            {
                TechPathStep s = steps[i];
                Step(box, s.Done, s.TitleKey, null);
                box.Line(TechText.T(s.WhatKey));
                if (s.Done)
                {
                    box.Line(TechText.T(s.GaveKey));
                    continue;
                }
                for (int r = 0; r < s.Reqs.Count; r++)
                {
                    TechPathReq q = s.Reqs[r];
                    box.Line(TechText.T(q.Met ? "reallife_tech_path_req_met" : "reallife_tech_path_req_unmet", "what", TechText.Fill(q.Key, q.Pairs)), q.Met ? CellTone.Plain : CellTone.Yellow);
                }
            }
        }

        // The office's connection and what it does to the firm's work, as the morning's work read it (or as it reads now,
        // before the first morning since loading), and the plan that would lift it; nothing with speed not counted.
        private static void NetLine(InfoBox box, FirmPlace firm)
        {
            int mbps = firm.Mbps != NetSpeedRules.Unknown ? firm.Mbps : TechBridges.PlanMbpsAt(firm.Reg), kind = firm.File.Kind;
            if (mbps == NetSpeedRules.Unknown)
            {
                return;
            }
            if (mbps == NetSpeedRules.Grace)
            {
                box.Line(TechText.T("reallife_tech_firm_net_grace"));
                return;
            }
            int next = FirmsRules.LiftFrom(kind, mbps);
            if (mbps == 0)
            {
                box.Line(TechText.T("reallife_tech_firm_net_none", "mbps", next.ToString(), "work", TechText.Mille(FirmsRules.Connection(kind, next))), CellTone.Yellow);
                return;
            }
            int work = FirmsRules.Connection(kind, mbps);
            string lift = next > 0 ? TechText.T("reallife_tech_firm_net_lift", "mbps", next.ToString(), "work", TechText.Mille(FirmsRules.Connection(kind, next)))
                : NetSpeedRules.NextFloor(mbps) > 0 ? string.Empty : TechText.T("reallife_tech_firm_net_top");   // a faster plan there is, and it would lift nothing here
            box.Line(TechText.Fill("reallife_tech_firm_net", "mbps", mbps.ToString(), "work", TechText.Mille(work), "lift", lift).TrimEnd(), work < 1000 ? CellTone.Yellow : CellTone.Plain);
        }

        internal static void Step(InfoBox box, bool done, string key, string needs)
        {
            box.Line(TechText.T(key) + " " + (done ? TechText.T("reallife_tech_path_done") : needs ?? TechText.T("reallife_tech_path_not_yet")));
        }

        private void WriteFirm(InfoBox box, FirmsFile f, FirmPlace firm, int day)
        {
            if (_director.SupportPageFor(firm))
            {
                WriteSupportFirm(box, firm, day);   // a support company has its own page (Tech/Support)
                return;
            }
            if (_director.SectorOn && WriteSectorFirm(box, f, firm, day))
            {
                return;   // under Living population the firm's page is the sector's screen (TechApp.Sector)
            }
            Firm m = firm.File;
            Crew c = firm.Team;
            string place = m.Place;
            box.Title(m.Name);
            box.Subtitle(TechText.FirmName(m.K));
            box.Chip(TechText.T(day < m.RegisteredUntil ? "reallife_ibox_chip_registered" : "reallife_ibox_chip_unregistered"), day < m.RegisteredUntil ? CellTone.Green : CellTone.Yellow);
            box.Section("reallife_ibox_sec_work");
            Idle idle = WorkLines(box, firm, -1, false);
            box.Section("reallife_ibox_sec_now");
            box.Line(day < m.RegisteredUntil ? TechText.T("reallife_tech_firm_registered", "day", m.RegisteredUntil.ToString())
                : TechText.T("reallife_tech_firm_unregistered", "fee", TechText.Money(Prices.At(FirmsCatalogue.RegisterFee / 100))), day < m.RegisteredUntil ? CellTone.Plain : CellTone.Yellow);
            long arr = Level(FirmsRules.Arr(f, place));
            box.Line(TechText.Fill("reallife_tech_firm_value", "value", TechText.Cents(FirmsRules.Value(m, arr, 0)), "arr", TechText.Cents(arr),
                "relief", TechText.Cents(FirmsRules.Relief(m.RnD)), "day", (m.ReliefDay + 90).ToString()));
            box.Line(TechText.Fill("reallife_tech_firm_crew", "people", firm.People.ToString(), "engineering", c.Engineering.ToString(), "testing", c.Testing.ToString(), "design", c.Design.ToString(),
                "product", c.Product.ToString(), "selling", c.Selling.ToString(), "support", FirmsRules.PeopleText(c.SupportDays),
                "spare", firm.Spare < 1000 ? TechText.T("reallife_tech_firm_spare", "share", TechText.Mille(firm.Spare)) : string.Empty));
            NetLine(box, firm);
            _director.OwnDeskLine(box, firm);
            if (FirmsCatalogue.MakesProducts[m.Kind] != 0)
            {
                box.Line(RoomLine(f, place));
            }
            if (_director.StudioRuns(m.K))
            {
                WriteStudioPart(box, firm);
            }
            box.Section("reallife_ibox_sec_risk");
            box.Line(TechText.Fill("reallife_tech_firm_risks", "security", TechText.Mille(c.Security), "reliability", TechText.Mille(c.Reliability), "debt", TechText.Mille(m.Debt),
                "reputation", TechText.Mille(m.Reputation), "outages", m.Outages.ToString(), "breaches", m.Breaches.ToString()));
            if (box.HasSelector)
            {
                box.Selector((int)Focus.Count, m.Focus, i => TechText.T("reallife_tech_firm_focus", "focus", TechText.FocusName((Focus)i)), i => Do(() => _director.SetFocus(place, i)));
            }
            // A row holds one button of each kind, so starting a product and registering, both positive, take a row each.
            bool makes = FirmsCatalogue.MakesProducts[m.Kind] != 0, register = day >= m.RegisteredUntil - 7;
            Transform buttons = box.ButtonRow();
            if (makes)
            {
                InfoBox.Button(buttons, InfoBox.Positive, "reallife_tech_button_new_product", () =>
                {
                    _picked = NewProductRow + place;
                    _newKind = -1;
                    Refresh();
                });
            }
            if (register && !makes)
            {
                InfoBox.Button(buttons, InfoBox.Positive, "reallife_tech_button_register", () => Do(() => _director.Register(place)));
            }
            InfoBox.Button(buttons, InfoBox.Additional, "common_close", ClosePick);
            Transform more = box.ButtonRow();
            if (register && makes)
            {
                InfoBox.Button(more, InfoBox.Positive, "reallife_tech_button_register", () => Do(() => _director.Register(place)));
            }
            InfoBox.Button(more, InfoBox.Additional, "reallife_tech_button_rivals", () => Set(() => _picked = RivalsRow + place));
            if (_director.StudioRuns(m.K))
            {
                InfoBox.Button(box.ButtonRow(), InfoBox.Additional, "reallife_firmpage_open", () => Do(() => _director.OpenFirmPage(place)));   // the studio's whole page, as the kit draws it
            }
            WorkButtons(box, firm, idle, true);
            if (FirmsCatalogue.MakesProducts[m.Kind] != 0)
            {
                box.Note(TechText.T("reallife_tech_firm_products_how"));
            }
            Meta.Guide.Point(box, SectorGuide);
        }

        // Who worked yesterday on a kind of contract (-1: any of the firm's work) and for how long, or why nobody did; a line
        // more when something is in the way from now on. Returns what is in the way now, else what was yesterday.
        private Idle WorkLines(InfoBox box, FirmPlace firm, int kind, bool contract)
        {
            FirmFacts facts = _director.FactsOf(firm, kind);
            IReadOnlyList<Person> people = _director.People;
            var who = new StringBuilder(96);
            int shown = 0, more = 0, hours = 0;
            int own = OwnDeskRules.HoursFor(firm.OwnMinutes, firm.OwnRole, kind, firm.File.K);
            if (own > 0)
            {
                hours += own;   // the owner at a desk of theirs, first
                who.Append(TechText.T("reallife_tech_work_person", "name", TechText.T("reallife_tech_work_you"), "hours", own.ToString()));
                shown++;
            }
            for (int i = 0; i < people.Count; i++)
            {
                Person person = people[i];
                int h = person.HoursYesterday;
                if (h <= 0 || person.File.Place != firm.File.Place || (kind >= 0 ? !FirmsRules.CanDo(person.File.Def, (WorkKind)kind) : !FirmsRules.WorksFor(person.File.Def, firm.File.K)))
                {
                    continue;
                }
                hours += h;
                if (shown < 4)
                {
                    who.Append(shown > 0 ? ", " : string.Empty).Append(TechText.T("reallife_tech_work_person", "name", person.Name, "hours", h.ToString()));
                    shown++;
                }
                else
                {
                    more++;
                }
            }
            Idle now = FirmsRules.Why(facts, false);
            if (hours > 0)
            {
                if (more > 0)
                {
                    who.Append(' ').Append(TechText.T("reallife_tech_work_more", "count", more.ToString()));
                }
                box.Line(TechText.T(contract ? "reallife_tech_contract_worked" : "reallife_tech_work_yesterday", "who", who.ToString(), "hours", hours.ToString()));
                if (now != Idle.None)
                {
                    box.Line(TechText.T("reallife_tech_work_now", "why", TechText.IdleLine(now, facts, false)));
                }
                return now;
            }
            Idle why = FirmsRules.Why(facts, true);
            box.Line(TechText.T(contract ? "reallife_tech_contract_nobody" : "reallife_tech_work_nobody", "why", TechText.IdleLine(why == Idle.None ? Idle.Away : why, facts, true)));
            if (now != Idle.None && now != why)
            {
                box.Line(TechText.T("reallife_tech_work_now", "why", TechText.IdleLine(now, facts, false)));
            }
            return now != Idle.None ? now : why;
        }

        // The buttons that put right what keeps a firm's people from work; on the firm's page (always) the schedule or rota
        // is there whatever is in the way.
        private void WorkButtons(InfoBox box, FirmPlace firm, Idle idle, bool always)
        {
            bool net = idle == Idle.NetNone || idle == Idle.NetInstalling;
            bool schedule = always || idle == Idle.Shut || idle == Idle.NoHours || idle == Idle.NoShifts || idle == Idle.NoStations || idle == Idle.DayOff;
            bool rota = TechBridges.OpenRota != null && (always || idle == Idle.NoShifts || idle == Idle.DayOff);
            if (!net && !schedule && !rota)
            {
                return;
            }
            Transform row = box.ButtonRow();
            if (net)
            {
                InfoBox.Button(row, InfoBox.Positive, "reallife_tech_button_internet", () => Do(() => _director.OpenInternet()));
            }
            // one additional button to a row: the rota where it can be opened, else the game's schedule
            if (rota)
            {
                InfoBox.Button(row, InfoBox.Additional, "reallife_tech_button_rota", () => Do(() => _director.OpenRota(firm)));
            }
            else if (schedule)
            {
                InfoBox.Button(row, InfoBox.Additional, "reallife_tech_button_schedule", () => Do(() => _director.OpenSchedule(firm)));
            }
        }

        private void Makers(List<FirmPlace> into)
        {
            into.Clear();
            IReadOnlyList<FirmPlace> firms = _director.FirmPlaces;
            for (int i = 0; i < firms.Count; i++)
            {
                if (FirmsCatalogue.MakesProducts[firms[i].File.Kind] != 0)
                {
                    into.Add(firms[i]);
                }
            }
        }

        // What each kind of product the player's firms make needs, or every kind with no maker.
        private void Needs(InfoBox box, List<FirmPlace> makers)
        {
            for (int k = 0; k < (int)ProductKind.Count; k++)
            {
                bool made = makers.Count == 0;
                for (int i = 0; i < makers.Count && !made; i++)
                {
                    made = FirmsRules.Makes(makers[i].File.K, (ProductKind)k);
                }
                if (made)
                {
                    box.Line(Need((ProductKind)k));
                }
            }
        }

        private static string Need(ProductKind kind)
        {
            string features = FirmsCatalogue.LaunchFeatures.ToString();
            switch (kind)
            {
                case ProductKind.Saas: return TechText.T("reallife_tech_needs_saas", "features", features);
                case ProductKind.App: return TechText.T("reallife_tech_needs_app", "features", features);
                case ProductKind.Licence: return TechText.T("reallife_tech_needs_licence", "features", features, "price",
                    TechText.Money(Prices.At((int)(TechProfitRules.Of(ProductKind.Licence, FirmsCatalogue.LicenceDeal) / 100))));
                case ProductKind.Game: return TechText.T("reallife_tech_needs_game", "points", FirmsCatalogue.GameScope[0].ToString());
                default: return TechText.T("reallife_tech_needs_model");
            }
        }

        // The two limits on products being built or on sale, with where this firm and all the firms stand (the sector's higher ones while it runs).
        private string RoomLine(FirmsFile f, string place)
        {
            return TechText.Fill("reallife_tech_products_room", "firm", FirmsRules.LiveCount(f, place).ToString(), "firm_most", ProductsPerFirmNow.ToString(),
                "all", FirmsRules.LiveCount(f, null).ToString());
        }

        private void WriteNewProduct(InfoBox box, FirmsFile f, FirmPlace firm)
        {
            Firm m = firm.File;
            string place = m.Place;
            if (FirmsRules.Makes(m.K, ProductKind.Game) && WriteConcept(box, firm))
            {
                return;   // a studio's game begins as a concept, pitched at the desk (Tech/Studio)
            }
            var kinds = new List<int>(4);
            for (int k = 0; k < (int)ProductKind.Count; k++)
            {
                if (FirmsRules.Makes(m.K, (ProductKind)k))
                {
                    kinds.Add(k);
                }
            }
            box.Title(TechText.T("reallife_tech_new_title", "firm", m.Name));
            int room = FirmsRules.Room(f, place, _director.SectorOn);
            box.Line(RoomLine(f, place), room == FirmsRules.RoomYes ? CellTone.Plain : CellTone.Yellow);
            if (room != FirmsRules.RoomYes)
            {
                box.Line(TechText.T("reallife_tech_new_full_firm"));
            }
            Makers(_makers);
            int maker = _makers.IndexOf(firm);
            if (_makers.Count > 1 && maker >= 0 && box.HasSelector)
            {
                box.Selector(_makers.Count, maker, i => _makers[i].File.Name, i => Set(() =>
                {
                    _picked = NewProductRow + _makers[i].File.Place;
                    _newKind = -1;
                }));
            }
            if (kinds.Count == 0)
            {
                box.Line(TechText.T("reallife_tech_new_none"));
                InfoBox.Button(box.ButtonRow(), InfoBox.Additional, "common_close", ClosePick);
                return;
            }
            int at = Mathf.Max(0, kinds.IndexOf(_newKind));
            _newKind = kinds[at];
            var kind = (ProductKind)_newKind;
            int forced = _director.NicheSegment(place, kind, out int niche), shown = forced >= 0 ? forced : _newSegment;
            bool wide = forced >= 0 && _newWide;   // the firm has a niche and the player chose the whole market over it: the segment is theirs to pick
            if (wide)
            {
                forced = -1;
                shown = _newSegment;
            }
            if (box.HasSelector)
            {
                if (kinds.Count > 1)
                {
                    box.Selector(kinds.Count, at, i => TechText.ProductName((ProductKind)kinds[i]), i => Set(() => _newKind = kinds[i]));
                }
                if (niche >= 0)
                {
                    string made = TechText.T("reallife_tech_new_made_for");
                    string[] madeWords = { TechText.Fill("reallife_tech_new_made_niche", "niche", TechText.T(NicheCatalogue.NameKey(niche))), TechText.T("reallife_tech_new_made_wide") };
                    box.Selector(2, wide ? 1 : 0, i => made + ": " + madeWords[Mathf.Clamp(i, 0, 1)], i => Set(() => _newWide = i == 1));
                    if (wide)
                    {
                        box.Note(TechText.T("reallife_tech_new_wide_note"));
                    }
                }
                if (forced >= 0)
                {
                    box.Row("reallife_ui_tech_segment", TechText.SegmentName((Segment)forced));
                    box.Note(TechText.Fill("reallife_tech_new_niche_made", "niche", TechText.T(NicheCatalogue.NameKey(niche)), "who", TechText.SegmentName((Segment)forced)));
                }
                else if (kind == ProductKind.Saas || kind == ProductKind.Model)
                {
                    // who it is sold to fixes its list price, its churn and its support: the three are written out before the choice is made
                    box.Selector((int)Segment.Count, _newSegment, i => TechText.SegmentName((Segment)i), i => Set(() => _newSegment = i));
                    for (int s = 0; s < (int)Segment.Count; s++)
                    {
                        string means = TechText.SegmentMeans((Segment)s, TechText.Cents(Level(FirmsRules.SegmentPrice(kind, s))), _director.BuyersToday(kind, s));
                        box.Line(means, s == _newSegment ? CellTone.Green : CellTone.Plain);
                    }
                    box.Note(TechText.SegmentLimit((Segment)_newSegment, _director.BuyersToday(kind, _newSegment)));
                    if (kind == ProductKind.Model)
                    {
                        box.Note(TechText.T("reallife_tech_new_segment_model"));
                    }
                }
                if (kind == ProductKind.Game)
                {
                    box.Selector(3, _newScope, TechText.Scope, i => Set(() => _newScope = i));
                }
            }
            // what it will be called: the name typed, else one made up for its kind, which "suggest" changes for the next
            int turn = _newTurn;
            string typed = _newName, called = string.IsNullOrEmpty(typed) ? _director.SuggestTitle(kind, shown, turn) : typed;
            WritePartnerSeek(box, kind);
            box.Row("reallife_tech_label_name", called);
            box.Note(TechText.T(string.IsNullOrEmpty(typed) ? "reallife_tech_name_suggested" : "reallife_tech_name_typed"));
            Transform buttons = box.ButtonRow();
            int segment = shown, scope = _newScope;
            bool seek = _newSeek;
            if (room == FirmsRules.RoomYes)
            {
                InfoBox.Button(buttons, InfoBox.Positive, "reallife_tech_button_start", () => Do(() =>
                {
                    Product made = _director.NewProduct(place, kind, (Segment)segment, scope, typed, turn, seek, wide);
                    if (made != null)
                    {
                        _tab = TechDirector.TabProducts;
                        _picked = ProductRow + made.Id;
                        _newName = null;
                        _newTurn = 0;
                        _newSeek = false;
                        _newWide = false;   // the next product starts in the firm's industry again, as the page says, unless the whole market is chosen again
                    }
                }));
                if (GameUi.TextBox.CanType)
                {
                    InfoBox.Button(buttons, InfoBox.Additional, "reallife_tech_button_name", () => AskName(called, true, text =>
                    {
                        if (_director.TypedTitle(text, out string name) == TitleRules.Ok)
                        {
                            _newName = name;   // empty: back to the offered name
                        }
                    }));
                }
                InfoBox.Button(buttons, InfoBox.Additional, "reallife_tech_button_suggest", () => Set(() =>
                {
                    _newName = null;
                    _newTurn++;
                }));
            }
            InfoBox.Button(buttons, InfoBox.Additional, "common_close", ClosePick);
            box.Line(Need(kind));
            box.Line(TechText.T(Mod + "_tech_new_about_" + kind.ToString().ToLowerInvariant()));
            WritePlan(box, firm, kind, null, _newScope);
            Meta.Guide.Point(box, SectorGuide);
        }

        private TableSpec WriteProducts(InfoBox box, FirmsFile f, int day)
        {
            Product picked = null;
            string id = Picked(_picked, ProductRow), newFor = Picked(_picked, NewProductRow);
            for (int i = 0; i < f.Products.Count; i++)
            {
                Product p = f.Products[i];
                FirmPlace firm = _director.FirmOf(p.Place);
                TableRow row = Row(ProductRow + p.Id);
                row.Set(0, p.Name);
                row.Set(1, firm != null ? firm.File.Name : "-");
                row.Set(2, TechText.ProductName(p.K) + (p.K == ProductKind.Saas || p.K == ProductKind.Model ? ", " + TechText.SegmentName(p.S) : string.Empty));
                row.Set(3, State(p, day), FirmsRules.CanLaunch(p) || SegmentRules.Moving(p, day) ? TableRow.Green : TableRow.Plain);
                row.Set(4, p.K == ProductKind.Game ? TechText.Mille((int)System.Math.Min(1000L, (long)p.Progress * 1000 / FirmsCatalogue.GameScope[TalentCatalogue.Clamp(p.Scope, 0, 2)]))
                    : TechText.T("reallife_tech_row_features", "ours", p.Features.ToString(), "theirs", p.RivalFeatures.ToString()), p.Features,
                        p.Features < p.RivalFeatures ? TableRow.Yellow : TableRow.Plain);
                row.Set(5, TechText.Whole(p.Users), p.Users);
                Cents(row, 6, Level(_director.MonthOf(p)));
                int studio = p.K == ProductKind.Game ? _director.StudioQualityOf(p.Id) : -1;
                int q = studio >= 0 ? studio * 10 : FirmsRules.Quality(p);   // a studio game's quality is its parts', 0 to 100
                row.Set(7, TechText.Mille(q), q, q < 600 ? TableRow.Red : TableRow.Plain);
                row.Set(8, p.Bugs.ToString(), p.Bugs);
                row.Kind = p.Stage == 0 ? TechColumns.Building : p.Stage == 1 ? TechColumns.OnSale : TechColumns.Withdrawn;
                picked = id == p.Id.ToString() ? p : picked;
            }
            FirmPlace starting = newFor != null ? _director.FirmOf(newFor) : null;
            if (starting != null)
            {
                WriteNewProduct(box, f, starting);
            }
            else if (picked != null)
            {
                WriteProduct(box, f, picked, day);
            }
            else
            {
                _picked = null;
                _newName = null;   // the list again: a name typed for a product that was not started is let go
                _newTurn = 0;
                _newSeek = false;
                box.Title(TechText.T("reallife_tech_products_title"));
                Makers(_makers);
                if (_makers.Count > 0)
                {
                    FirmPlace first = _makers[0];
                    InfoBox.Button(box.ButtonRow(), InfoBox.Positive, "reallife_tech_button_new_product", () =>
                    {
                        _picked = NewProductRow + first.File.Place;
                        _newKind = -1;
                        Refresh();
                    });
                    box.Line(TechText.T(f.Products.Count == 0 ? "reallife_tech_products_none" : "reallife_tech_products_start"));
                    box.Line(TechText.Fill("reallife_tech_products_room_all", "all", FirmsRules.LiveCount(f, null).ToString(),
                        "firm_most", ProductsPerFirmNow.ToString(), "kept", FirmsCatalogue.WithdrawnKept.ToString()));
                }
                else
                {
                    box.Line(TechText.T("reallife_tech_products_no_maker"));
                }
                Needs(box, _makers);
                box.Note(TechText.T("reallife_tech_products_about"));
                Meta.Guide.Point(box, SectorGuide);
            }
            return TechColumns.Products;
        }

        private static string State(Product p, int day)
        {
            if (p.Stage == 2)
            {
                return TechText.T("reallife_tech_state_withdrawn");
            }
            if (p.Stage == 1)
            {
                if (SegmentRules.Moving(p, day))
                {
                    return TechText.T("reallife_tech_state_relaunch");   // off sale while an AI model is re-launched for another segment
                }
                return TechText.T("reallife_tech_state_on_sale");
            }
            return FirmsRules.CanLaunch(p) ? TechText.T("reallife_tech_state_ready") : TechText.T("reallife_tech_state_building");
        }

        private void WriteProduct(InfoBox box, FirmsFile f, Product p, int day)
        {
            if (p.K == ProductKind.Game && WriteGame(box, p))
            {
                return;   // the game studio's own page (Tech/Studio)
            }
            FirmPlace firm = _director.FirmOf(p.Place);
            int id = p.Id;
            box.Title(p.Name);
            box.Subtitle(TechText.ProductName(p.K) + (p.K == ProductKind.Model ? ", " + TechText.SegmentName(p.S) : string.Empty));
            box.Chip(State(p, day));
            box.Section("reallife_ibox_sec_now");
            if (p.Wide)
            {
                box.Line(TechText.T("reallife_tech_product_wide"));   // made for the whole market: said where the product is read, since its firm's other products sell to the industry
            }
            if (p.K == ProductKind.Game)
            {
                int scope = FirmsCatalogue.GameScope[TalentCatalogue.Clamp(p.Scope, 0, 2)];
                box.Line(TechText.Fill("reallife_tech_product_game_line", "scope", TechText.Scope(p.Scope), "done", TechText.Mille((int)System.Math.Min(1000L, (long)p.Progress * 1000 / scope)),
                    "hype", TechText.Mille(p.Hype), "sold", TechText.Whole(p.Users), "takings", TechText.Cents(Level(p.Revenue))));
            }
            else if (_director.SectorOn)
            {
                // under the sector a product has no rival of its own and no top on its features: its market's section below names the rivals
                SayIf(box, TechText.NextFeature(p, true));
                box.Line(TechText.Fill("reallife_tech_product_sales", "customers", TechText.Whole(p.Users), "free", TechText.Whole(p.Free),
                    "monthly", TechText.Cents(Level(_director.MonthOf(p))),
                    "support", _director.SupportNeed(p).ToString(), "have", FirmsRules.PeopleText(firm != null ? firm.Team.SupportDays : 0)));
                SayIf(box, TechText.OffSale(p));
            }
            else
            {
                SayIf(box, TechText.NextFeature(p, false));
                if (p.Features >= FirmsCatalogue.FeaturesMost)
                {
                    box.Line(TechText.Fill("reallife_tech_product_features_full", "most", FirmsCatalogue.FeaturesMost.ToString()), CellTone.Yellow);
                }
                box.Line(TechText.Fill("reallife_tech_product_sales", "customers", TechText.Whole(p.Users), "free", TechText.Whole(p.Free),
                    "monthly", TechText.Cents(Level(_director.MonthOf(p))),
                    "support", _director.SupportNeed(p).ToString(), "have", FirmsRules.PeopleText(firm != null ? firm.Team.SupportDays : 0)));
                SayIf(box, TechText.OffSale(p));
                if (p.K == ProductKind.Licence && p.Stage < 2 && firm != null)
                {
                    // How often it sells as things stand: a licence's deals are few and large, so the page says when to expect the next.
                    long rate = FirmsRules.LicenceRate(FirmsRules.Appeal(p, firm.File, firm.Crew), FirmsRules.CycleSpend[TalentCatalogue.Clamp(HiringGame.Cycle, 0, 3)], firm.Crew.Selling);
                    box.Line(TechText.Fill(firm.Crew.Selling > 0 ? "reallife_tech_product_deals" : "reallife_tech_product_deals_none",
                        "days", FirmsRules.LicenceDealDays(rate).ToString()));
                }
            }
            if (p.K == ProductKind.Model)
            {
                box.Line(TechText.Fill("reallife_tech_product_training", "done", TechText.Whole(p.Compute),
                    "need", TechText.Whole(InfraRules.TrainNeed(p.Features)), "inference", InfraRules.Inference(p).ToString()));
                ViewLine training = ProductViews.TrainingWait(p);
                if (training != null)
                {
                    if (training.Tone == ViewTone.Warn)
                    {
                        box.Line(TechText.Say(training), CellTone.Yellow);   // switched off: nothing will come until the level is raised
                    }
                    else
                    {
                        box.Note(TechText.Say(training));
                    }
                }
            }
            ViewLine research = _director.ResearchOnProduct(p, _studioWords);
            if (research != null)
            {
                box.Line(TechText.Say(research));   // what the firm's lab gives this product
            }
            if (_director.SectorOn)
            {
                box.Line(TechText.Fill("reallife_tech_mkt_product_quality", "quality", TechText.Mille(SectorRules.Soundness(p.Bugs, FirmsRules.Allowance(p))), "bugs", p.Bugs.ToString()));
                DrawSection(box, _director.SectorMarketSection(p, _studioWords));
            }
            else
            {
                box.Line(TechText.Fill("reallife_tech_product_quality", "quality", TechText.Mille(FirmsRules.Quality(p)), "bugs", p.Bugs.ToString(),
                    "appeal", firm != null ? TechText.Mille(FirmsRules.Appeal(p, firm.File, firm.Crew)) : "-"));
            }
            if (p.Stage < (p.K == ProductKind.Game ? 1 : 2))
            {
                WritePlan(box, firm, p.K, p, p.Scope);   // a game of the firms' own rules has a plan while it is built; a studio's game has its own page
            }
            if (box.HasSelector && p.Stage < 2)
            {
                if (p.K != ProductKind.Game)
                {
                    box.Selector(3, p.Tier, i => TechText.Fill(p.K == ProductKind.Licence ? "reallife_tech_product_tier_licence" : "reallife_tech_product_tier", "tier", TechText.Tier(i),
                        "price", TechText.Cents(Level(FirmsRules.TierPrice(p, i)))),
                        i => Do(() => _director.SetProduct(id, i, -1, -1)));
                }
                box.Selector(FirmsCatalogue.MarketingDay.Length, p.Marketing, TechText.MarketingLevel, i => Do(() => _director.SetProduct(id, -1, i, -1)));
                if (p.K == ProductKind.Model)
                {
                    // the levels up to the highest its compute covers (one set before racks were sold stays listed until it is lowered), each as the day
                    // gives it, then what holds it there and what raises it
                    TrainingLook t = _director.Training(p);
                    box.Selector(Mathf.Max(t.Most, t.Level) + 1, t.Level, i => Words(TrainingViews.Level(t, i, _studioWords)), i => Do(() => _director.SetTraining(id, i)));
                    ViewLine room = TrainingViews.Room(t);
                    if (room.Tone == ViewTone.Warn)
                    {
                        box.Line(Words(room), CellTone.Yellow);
                    }
                    else
                    {
                        box.Note(Words(room));
                    }
                }
                int at = 0;
                for (int i = 0; i < Shares.Length; i++)
                {
                    at = Shares[i] <= p.Share ? i : at;
                }
                box.Selector(Shares.Length, at, i => TechText.T("reallife_tech_product_share", "share", TechText.Percent(Shares[i])), i => Do(() => _director.SetProduct(id, -1, -1, Shares[i])));
            }
            if (p.K == ProductKind.Model)
            {
                WriteMove(box, p);
            }
            WritePartnerCard(box, p);
            WriteDeployCard(box, p);   // what clients see of it: its marks and who would take it
            WriteSupportProduct(box, p);   // who answers its customers: a support company or its own firm's team, and at what service level
            Transform buttons = box.ButtonRow();
            if (FirmsRules.CanLaunch(p))
            {
                InfoBox.Button(buttons, InfoBox.Positive, "reallife_tech_button_launch", () => Do(() => _director.Launch(id)));
            }
            if (p.Stage < 2)
            {
                if (GameUi.TextBox.CanType)
                {
                    string now = p.Name;
                    InfoBox.Button(buttons, InfoBox.Additional, "reallife_tech_button_rename", () => AskName(now, false, text => _director.RenameProduct(id, text)));
                }
                InfoBox.Button(buttons, InfoBox.Negative, "reallife_tech_button_withdraw", () => GameConfirm.Show("reallife_tech_confirm_withdraw_title", "reallife_tech_confirm_withdraw_body",
                    () => UiClone.Safe(() => Do(() => _director.Withdraw(id))), null, null, null, true, true));
            }
            else
            {
                InfoBox.Button(buttons, InfoBox.Negative, "reallife_tech_button_forget", () => GameConfirm.Show("reallife_tech_confirm_forget_title", "reallife_tech_confirm_forget_body",
                    () => UiClone.Safe(() => Do(() => _director.Forget(id))), null, null, null, true, true));
            }
            InfoBox.Button(buttons, InfoBox.Additional, "common_close", ClosePick);
            Meta.Guide.Point(box, SectorGuide);
        }

        // An AI model's change of who it is sold to: the segment to move to, what the re-launch costs and brings before anything is pressed, and the button that asks the game's question.
        private void WriteMove(InfoBox box, Product p)
        {
            ViewLine going = _director.MoveUnderWay(p);
            if (going != null)
            {
                box.Line(TechText.Say(going), CellTone.Yellow);
                return;
            }
            if (!_director.CanMove(p))
            {
                return;
            }
            int[] targets = TechDirector.MoveTargets(p);
            if (_moveFor != p.Id || System.Array.IndexOf(targets, _moveTo) < 0)
            {
                _moveFor = p.Id;
                _moveTo = targets[0];
            }
            int to = _moveTo, id = p.Id;
            box.Section("reallife_tech_move_section");
            box.Line(TechText.Fill("reallife_tech_move_about", "from", TechText.SegmentName(p.S)));
            if (box.HasSelector)
            {
                box.Selector(targets.Length, System.Array.IndexOf(targets, to), i => TechText.Fill("reallife_tech_move_to", "segment", TechText.SegmentName((Segment)targets[i])),
                    i => Set(() => _moveTo = targets[i]));
            }
            List<ViewLine> lines = _director.MoveLines(p, to);
            for (int i = 0; i < lines.Count; i++)
            {
                box.Line(TechText.Say(lines[i]), lines[i].Tone == ViewTone.Warn ? CellTone.Yellow : CellTone.Plain);
            }
            _director.MoveQuestion(p, to, out string title, out string body);
            InfoBox.Button(box.ButtonRow(), InfoBox.Additional, "reallife_tech_button_move", () => GameConfirm.Show(title, body,
                () => UiClone.Safe(() => Do(() => _director.ChangeSegment(id, to))), null, null, null, true, true));
        }

        // A name asked for in the game's own text box, as the cloud's is (GameUi.TextBox; the RLO interface draws it on its own card where that
        // option is on). The director cleans what is typed and nothing ever reads it but to show it. The page is written again once it is answered.
        private void AskName(string initial, bool allowEmpty, System.Action<string> typed)
        {
            GameUi.TextBox.Ask("reallife_tech_name_placeholder", "common_confirm", text => UiClone.Safe(() => Do(() => typed(text))), null, initial ?? string.Empty, allowEmpty,
                TitleCatalogue.Most);
        }

        // A line of the product's page that some products have none of (a withdrawn one's next feature, an on-sale one's reason for no customers).
        private static void SayIf(InfoBox box, string words)
        {
            if (words != null)
            {
                box.Line(words);
            }
        }

        private void TenderRivals(InfoBox box, FirmsFile f, Contract t)
        {
            _words.Clear();
            for (int r = 0; t.Council && r < t.Rivals; r++)
            {
                int c = CompetitorRules.TenderRival(f.Seed, t, r);
                if (c >= 0)
                {
                    _words.Append(_words.Length > 0 ? ", " : string.Empty).Append(HiringCatalogue.RivalFirms[c]);
                }
            }
            if (_words.Length > 0)
            {
                box.Line(TechText.T("reallife_tech_contract_rivals_named", "names", _words.ToString()));
            }
        }

        private TableSpec WriteContracts(InfoBox box, FirmsFile f, int day)
        {
            Contract picked = null;
            string id = Picked(_picked, ContractRow);
            for (int i = 0; i < f.Contracts.Count; i++)
            {
                Contract w = f.Contracts[i];
                FirmPlace firm = _director.FirmOf(w.Place);
                TableRow row = Row(ContractRow + w.Id);
                bool waiting = w.Stage == (int)WorkStage.Offered || w.Stage == (int)WorkStage.Tender || w.Stage == (int)WorkStage.Bid;
                row.Pinned = w.Stage == (int)WorkStage.Offered || w.Stage == (int)WorkStage.Tender;
                row.Set(0, w.Client);
                row.Set(1, ClientWords.WorkTag(w));   // the kind of client after the work, for a department, an individual or a company
                row.Set(2, firm != null ? firm.File.Name : "-");
                Cents(row, 3, Level(w.Stage == (int)WorkStage.Bid ? w.Bid : w.Value));
                int progress = w.Monthly ? -1 : w.Points > 0 ? w.Done * 1000 / w.Points : 0;
                row.Set(4, progress < 0 ? "-" : TechText.Mille(progress), progress);
                row.Set(5, w.Monthly ? "-" : waiting ? TechText.T("reallife_hire_row_day", "day", w.End.ToString()) : w.Due.ToString(), w.Monthly ? 0 : waiting ? w.End : w.Due,
                    w.Stage == (int)WorkStage.Active && !w.Monthly && day > w.Due ? TableRow.Red : TableRow.Plain);
                row.Set(6, w.Stage == (int)WorkStage.Active ? TechText.Mille(w.Satisfaction) : "-", w.Satisfaction);
                row.Set(7, TechText.StageName(w.At), waiting ? TableRow.Yellow : TableRow.Plain);
                row.Kind = waiting ? TechColumns.Waiting : w.Stage == (int)WorkStage.Active ? TechColumns.UnderWay : TechColumns.Finished;
                picked = id == w.Id.ToString() ? w : picked;
            }
            Deployment deal = DeployRows(Picked(_picked, UseRow), day);   // the products at work for clients follow the contracts in the table
            if (picked != null)
            {
                WriteContract(box, f, picked, day);
            }
            else if (deal != null)
            {
                WriteUse(box, deal, day);
            }
            else
            {
                _picked = null;
                box.Title(TechText.T("reallife_tech_contracts_title"));
                box.Note(TechText.Fill("reallife_tech_contracts_about", "upfront", TechText.Mille(FirmsCatalogue.UpfrontShare), "late", TechText.Mille(FirmsCatalogue.LatePenalty),
                    "every", FirmsCatalogue.TenderEvery.ToString()));
                Meta.Guide.Point(box, SectorGuide);
            }
            return TechColumns.Contracts;
        }

        private readonly List<DealLine> _dealLines = new List<DealLine>(10);

        private void WriteContract(InfoBox box, FirmsFile f, Contract w, int day)
        {
            FirmPlace firm = _director.FirmOf(w.Place);
            int id = w.Id;
            Idle idle = Idle.None;
            box.Title(w.Client);
            box.Subtitle(ClientWords.WorkTag(w));
            box.Chip(TechText.StageName(w.At),
                w.At == WorkStage.Offered || w.At == WorkStage.Active ? CellTone.Green : w.At == WorkStage.Tender || w.At == WorkStage.Bid ? CellTone.Plain : CellTone.Yellow);
            string brief = ClientWords.Brief(w);
            if (brief.Length > 0)
            {
                box.Section("reallife_deal_sec_brief");   // the client's own words
                box.Line(brief);
            }
            box.Section("reallife_ibox_sec_now");
            switch (w.At)
            {
                case WorkStage.Offered:
                    box.Line(TechText.T("reallife_tech_contract_offered", "firm", firm != null ? firm.File.Name : "-", "day", w.End.ToString()));
                    break;
                case WorkStage.Tender:
                    box.Line(TechText.Fill("reallife_tech_contract_tender", "rivals", w.Rivals.ToString(), "day", w.End.ToString()));
                    TenderRivals(box, f, w);
                    break;
                case WorkStage.Bid:
                    box.Line(TechText.T("reallife_tech_contract_bid_in", "amount", TechText.Cents(Level(w.Bid)), "day", w.End.ToString()));
                    TenderRivals(box, f, w);
                    break;
                case WorkStage.Active:
                    box.Line(w.Monthly
                        ? TechText.Fill("reallife_tech_contract_running", "satisfaction", TechText.Mille(w.Satisfaction), "paid", TechText.Cents(Level(w.Paid)), "day", w.End.ToString())
                        : TechText.Fill("reallife_tech_contract_progress", "done", w.Done.ToString(), "points", w.Points.ToString(), "due", w.Due.ToString(), "paid", TechText.Cents(Level(w.Paid))));
                    box.Line(TechText.ContractAsk(w, day));
                    if (firm != null)
                    {
                        idle = WorkLines(box, firm, w.Kind, true);
                    }
                    break;
                default:
                    box.Line(TechText.StageName(w.At) + ". " + TechText.T("reallife_tech_contract_paid", "paid", TechText.Cents(Level(w.Paid))));
                    break;
            }
            box.Section("reallife_ibox_sec_terms");
            box.Line(w.Monthly
                ? TechText.Fill("reallife_tech_contract_monthly", "value", TechText.Cents(Level(w.Value)), "points", FirmsCatalogue.ManagedPoints.ToString())
                : TechText.Fill("reallife_tech_contract_project", "value", TechText.Cents(Level(w.Value)), "points", w.Points.ToString(), "days", FirmsCatalogue.WorkDays[w.Kind].ToString(),
                    "upfront", TechText.Mille(FirmsCatalogue.UpfrontShare)));
            if (!string.IsNullOrEmpty(w.OwnPlace))
            {
                box.Line(TechText.T("reallife_tech_contract_own"));
            }
            _dealLines.Clear();
            ClientViews.Lines(_dealLines, w, firm != null, firm != null ? firm.Crew : default(Crew), firm != null ? firm.File.Name : string.Empty);
            if (_dealLines.Count > 0)
            {
                box.Section("reallife_deal_sec_asks");   // what the client asks of the firm and what it risks
                for (int i = 0; i < _dealLines.Count; i++)
                {
                    box.Line(ClientWords.Say(_dealLines[i], Prices.Level), _dealLines[i].Warn ? CellTone.Yellow : CellTone.Plain);
                }
            }
            string bidPlace = null;
            int bidShare = 0;
            if (w.At == WorkStage.Tender)
            {
                _takers.Clear();
                IReadOnlyList<FirmPlace> firms = _director.FirmPlaces;
                for (int i = 0; i < firms.Count; i++)
                {
                    if (FirmsRules.Takes(firms[i].File.K, w.K))
                    {
                        _takers.Add(firms[i]);
                    }
                }
                if (_takers.Count > 0 && box.HasSelector)
                {
                    _bidFirm = Mathf.Clamp(_bidFirm, 0, _takers.Count - 1);
                    if (_takers.Count > 1)
                    {
                        box.Selector(_takers.Count, _bidFirm, i => _takers[i].File.Name, i => Set(() => _bidFirm = i));
                    }
                    box.Selector(Bids.Length, _bid, i => TechText.Fill("reallife_tech_contract_bid", "amount", TechText.Cents(Level(FirmsRules.BidAt(w, Bids[i]))), "share", TechText.Mille(Bids[i])),
                        i => Set(() => _bid = i));
                    bidPlace = _takers[_bidFirm].File.Place;
                    bidShare = Bids[_bid];
                }
                else
                {
                    box.Line(TechText.T("reallife_tech_contract_no_taker"));
                }
            }
            Transform buttons = box.ButtonRow();
            switch (w.At)
            {
                case WorkStage.Offered:
                    InfoBox.Button(buttons, InfoBox.Positive, "reallife_tech_button_take", () => Do(() => _director.TakeContract(id)));
                    InfoBox.Button(buttons, InfoBox.Negative, "reallife_tech_button_decline", () => Do(() => _director.DeclineContract(id)));
                    break;
                case WorkStage.Tender:
                    if (bidPlace != null)
                    {
                        string place = bidPlace;
                        int share = bidShare;
                        InfoBox.Button(buttons, InfoBox.Positive, "reallife_tech_button_bid", () => Do(() => _director.BidTender(id, place, share)));
                    }
                    InfoBox.Button(buttons, InfoBox.Negative, "reallife_tech_button_decline", () => Do(() => _director.DeclineContract(id)));
                    break;
                case WorkStage.Active:
                    InfoBox.Button(buttons, InfoBox.Negative, "reallife_tech_button_drop", () => GameConfirm.Show("reallife_tech_confirm_drop_title", "reallife_tech_confirm_drop_body",
                        () => UiClone.Safe(() => Do(() => _director.DropContract(id))), null, null, null, true, true));
                    break;
            }
            InfoBox.Button(buttons, InfoBox.Additional, "common_close", ClosePick);
            if (firm != null && idle != Idle.None)
            {
                WorkButtons(box, firm, idle, false);
            }
            box.Line(TechText.T(Mod + "_tech_work_about_" + w.K.ToString().ToLowerInvariant()));
            Meta.Guide.Point(box, SectorGuide);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Text;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Tech;

namespace RealLifeOverhaul.Ui
{
    public sealed partial class TechLive
    {
        // What a new product has chosen and not yet started: the kind, the segment and the size, kept over the page's writing.
        private static int _newKind = -1, _newSegment = 1, _newScope;
        private static bool _newWide;   // a new product made for the whole market, not the niche its firm was founded in
        private static int _moveTo = -1, _moveFor;   // the segment an AI model's page offers to move it to (SegmentRules), for the product _moveFor
        private static string _newName;   // the name typed for it; none: the one the page offers
        private static int _newTurn;      // which of the offered names the page shows: "suggest" moves to the next
        private static readonly int[] Shares = { 0, 25, 50, 75, 100 };

        private sealed partial class Page
        {
            // ------------------------------------------------------------------------------------------------- the products tab

            private void ProductsTab()
            {
                string pick = _v.Pick;
                if (pick != null)
                {
                    if (Pick(pick, TechApp.NewProductRow) != null)
                    {
                        _firm = _d.FirmOf(Pick(pick, TechApp.NewProductRow));
                        if (_firm != null)
                        {
                            NewProductPage(pick);
                            return;
                        }
                    }
                    else if (Pick(pick, TechApp.ProductRow) != null)
                    {
                        ProductPage(pick);
                        return;
                    }
                    _v.Pick = null;
                }
                var rows = new List<UiDataRow>(16);
                var keys = new List<string>(16);
                List<Product> list = ProductsInOrder(null);
                for (int i = 0; i < list.Count; i++)
                {
                    rows.Add(ProductDataRow(list[i]));
                    keys.Add("prod:" + list[i].Id);
                }
                _m.Shape = TechShape.Table;
                _m.Table = ProductTable(rows, TechText.T("reallife_tech_products_none"));
                NameSort(_m.Table);
                _m.RowKeys = keys.ToArray();
                var makers = Makers();
                if (makers.Count > 0)
                {
                    string place = makers[0].File.Place;
                    _m.Next = TechText.Fill("reallife_tech_products_room_all", "all", FirmsRules.LiveCount(_f, null).ToString(Inv),
                        "firm_most", ProductsPerFirm.ToString(Inv), "kept", FirmsCatalogue.WithdrawnKept.ToString());
                    _m.Actions = new[] { Button(TechText.T("reallife_tech_button_new_product"), UiButtonKind.Primary, UiAction.Alt, Go(v => v.Open("newprod:" + place))) };
                    _newKind = -1;
                    _newName = null;
                    _newTurn = 0;
                    _newSeek = false;
                }
                else
                {
                    _m.Next = TechText.T("reallife_tech_products_no_maker");
                }
            }

            // The products of a firm, or of every firm with no place, the newest first; by name where the table's head was pressed for it (TechView.Sort),
            // compared letter by letter whatever the machine's language, so the order is the same everywhere.
            private List<Product> ProductsInOrder(string place)
            {
                var list = new List<Product>(_f.Products.Count);
                for (int i = _f.Products.Count - 1; i >= 0; i--)
                {
                    if (place == null || _f.Products[i].Place == place)
                    {
                        list.Add(_f.Products[i]);
                    }
                }
                if (_v.Sort == 0)
                {
                    bool down = _v.SortDown;
                    list.Sort((a, b) =>
                    {
                        int c = string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
                        return c != 0 ? (down ? -c : c) : b.Id.CompareTo(a.Id);
                    });
                }
                return list;
            }

            // The products' table sorts by its first column, the name: the head is a target, and shows which way it stands.
            private void NameSort(UiDataTableModel table)
            {
                table.Columns[0].Sortable = true;
                table.SortColumn = _v.Sort == 0 ? 0 : -1;
                table.SortDown = _v.SortDown;
            }

            private List<FirmPlace> Makers()
            {
                var list = new List<FirmPlace>(8);
                IReadOnlyList<FirmPlace> firms = _d.FirmPlaces;
                for (int i = 0; i < firms.Count; i++)
                {
                    if (FirmsCatalogue.MakesProducts[firms[i].File.Kind] != 0)
                    {
                        list.Add(firms[i]);
                    }
                }
                return list;
            }

            private string State(Product p)
            {
                if (p.Stage == 2)
                {
                    return TechText.T("reallife_tech_state_withdrawn");
                }
                if (p.Stage == 1)
                {
                    if (SegmentRules.Moving(p, _day))
                    {
                        return TechText.T("reallife_tech_state_relaunch");   // off sale while an AI model is re-launched for another segment
                    }
                    return TechText.T("reallife_tech_state_on_sale");
                }
                return FirmsRules.CanLaunch(p) ? TechText.T("reallife_tech_state_ready") : TechText.T("reallife_tech_state_building");
            }

            private UiRole StateTone(Product p) =>
                p.Stage == 2 ? UiRole.Warn : p.Stage == 1 ? (SegmentRules.Moving(p, _day) ? UiRole.Notice : UiRole.Ok) : FirmsRules.CanLaunch(p) ? UiRole.Ok : UiRole.Notice;

            private UiDataRow ProductDataRow(Product p)
            {
                FirmPlace firm = _d.FirmOf(p.Place);
                UiDataRow row = Row(8);
                row.Cells[0] = p.Name;
                row.Sub = TechText.ProductName(p.K) + (p.K == ProductKind.Saas || p.K == ProductKind.Model ? ", " + TechText.SegmentName(p.S) : string.Empty);
                row.Values[0] = (int)TechGlyphs.Of(TechGlyphs.Product, p.Kind);
                row.Cells[1] = firm != null ? firm.File.Name : "-";
                row.Cells[2] = State(p);
                row.Tones[2] = StateTone(p);
                row.Cells[3] = p.K == ProductKind.Game ? TechText.Mille((int)Math.Min(1000L, (long)p.Progress * 1000 / FirmsCatalogue.GameScope[TalentCatalogue.Clamp(p.Scope, 0, 2)]))
                    : TechText.T("reallife_tech_row_features", "ours", p.Features.ToString(Inv), "theirs", p.RivalFeatures.ToString(Inv));
                row.Cells[4] = TechText.Whole(p.Users);
                row.Values[4] = (int)Math.Min(int.MaxValue, p.Users);
                row.Cells[5] = Cents(Level(_d.MonthOf(p)));
                int studio = p.K == ProductKind.Game ? _d.StudioQualityOf(p.Id) : -1;
                int quality = studio >= 0 ? studio : FirmsRules.Quality(p) / 10;
                row.Cells[6] = quality.ToString(Inv);
                row.Values[6] = Math.Max(0, Math.Min(100, quality));
                row.Cells[7] = p.Bugs.ToString(Inv);
                row.Values[7] = p.Bugs;
                return row;
            }

            private static UiDataTableModel ProductTable(List<UiDataRow> rows, string empty) => new UiDataTableModel
            {
                Columns = new[]
                {
                    Col("reallife_tech_col_product", UiCellKind.Tile), Col("reallife_tech_col_firm", UiCellKind.Text, 132f), Col("reallife_ui_tech_col_status", UiCellKind.Chip, 112f),
                    Col("reallife_ui_tech_col_progress", UiCellKind.Text, 96f), Col("reallife_ui_tech_col_customers", UiCellKind.Figure, 84f), Col("reallife_ui_tech_col_month", UiCellKind.Money, 96f),
                    Col("reallife_ui_tech_col_quality", UiCellKind.Figure, 72f, true), Col("reallife_tech_col_bugs", UiCellKind.Figure, 56f)
                },
                Rows = rows.ToArray(), RowCount = rows.Count, Selected = -1, EmptyTitle = empty, EmptyBody = TechText.T("reallife_tech_products_about"), EmptyIcon = UiIcon.Package
            };

            // ------------------------------------------------------------------------------------------------- one product

            private void ProductPage(string pick)
            {
                Product p = int.TryParse(Pick(pick, TechApp.ProductRow), out int id) ? _f.ProductOf(id) : null;
                if (p == null)
                {
                    _v.Pick = null;
                    if (_firm != null) { FirmProducts(); } else { ProductsTab(); }
                    return;
                }
                if (p.K == ProductKind.Game && GamePage(p))
                {
                    return;
                }
                FirmPlace firm = _d.FirmOf(p.Place);
                bool studio = firm != null && _d.StudioRuns(firm.File.K);
                _m.Shape = TechShape.Sheet;
                _m.Back = TechText.T(_firm != null && !(studio && p.K == ProductKind.Game) ? "reallife_ui_tech_back_firm" : "reallife_tech_tab_products");
                _m.Head = new UiHeadModel
                {
                    Name = p.Name, Icon = TechGlyphs.Of(TechGlyphs.Product, p.Kind), Role = TechText.ProductName(p.K) + (firm != null ? ", " + firm.File.Name : string.Empty),
                    Status = State(p), StatusTone = StateTone(p)
                };
                var actions = new List<UiActionModel>(3);
                int pid = p.Id;
                if (p.Stage < 2)
                {
                    if (GameUi.TextBox.CanType)
                    {
                        actions.Add(Button(TechText.T("reallife_tech_button_rename"), UiButtonKind.Secondary, UiAction.Option, NameRun(p.Name, false, text => _d.RenameProduct(pid, text))));
                    }
                    actions.Add(Button(TechText.T("reallife_tech_button_withdraw"), UiButtonKind.Destructive, UiAction.Count,
                        Ask("reallife_tech_confirm_withdraw_title", "reallife_tech_confirm_withdraw_body", () => _d.Withdraw(pid))));
                }
                else
                {
                    actions.Add(Button(TechText.T("reallife_tech_button_forget"), UiButtonKind.Destructive, UiAction.Count,
                        Ask("reallife_tech_confirm_forget_title", "reallife_tech_confirm_forget_body", () => _d.Forget(pid))));
                }
                if (FirmsRules.CanLaunch(p))
                {
                    actions.Add(Button(TechText.T("reallife_tech_button_launch"), UiButtonKind.Primary, UiAction.Alt, Do(() => _d.Launch(pid))));
                }
                _m.HeadActions = actions.ToArray();
                _m.Figures = new[]
                {
                    new UiFigureModel { Label = TechText.T("reallife_tech_col_customers"), Value = TechText.Whole(p.Users) },
                    new UiFigureModel { Label = TechText.T("reallife_ui_tech_col_month"), Value = Cents(Level(_d.MonthOf(p))) },
                    new UiFigureModel { Label = TechText.T("reallife_ui_tech_col_quality"), Value = TechText.Mille(FirmsRules.Quality(p)) },
                    new UiFigureModel { Label = TechText.T("reallife_tech_col_bugs"), Value = p.Bugs.ToString(Inv) }
                };
                var now = new TechCard(_runs, TechText.T("reallife_ibox_sec_now"));
                ProductLines(now, p, firm);
                _m.Left = new[] { now.Build() };
                UiFactCardModel move = p.K == ProductKind.Model ? MoveCard(p) : null, partner = PartnerCard(p);
                UiFactCardModel clients = DeployCard(p);   // what clients see of it, while the part runs
                UiFactCardModel support = SupportProductCard(p);   // who answers its customers and at what service level, while the part runs
                var right = new List<UiFactCardModel>(4) { ProductSettings(p) };
                if (move != null)
                {
                    right.Add(move);
                }
                if (clients != null)
                {
                    right.Add(clients);
                }
                if (partner != null)
                {
                    right.Add(partner);
                }
                if (support != null)
                {
                    right.Add(support);
                }
                // a game of the firms' own rules has a plan while it is built; a studio's game has its own page
                UiFactCardModel plan = p.Stage < (p.K == ProductKind.Game ? 1 : 2) ? PlanCard(firm, p.K, p, p.Scope) : null;
                if (plan != null)
                {
                    right.Add(plan);
                }
                _m.Right = right.ToArray();
            }

            // An AI model's change of who it is sold to: the segment to move to as a step, what the re-launch costs and brings before anything is pressed, and the button that asks the
            // game's question. A re-launch under way says so instead; a model that cannot move gets no card.
            private UiFactCardModel MoveCard(Product p)
            {
                ViewLine going = _d.MoveUnderWay(p);
                if (going != null)
                {
                    return new TechCard(_runs, TechText.T("reallife_tech_move_section")).Say(Words(going), UiRole.WarnText).Build();
                }
                if (!_d.CanMove(p))
                {
                    return null;
                }
                int[] targets = TechDirector.MoveTargets(p);
                if (_moveFor != p.Id || Array.IndexOf(targets, _moveTo) < 0)
                {
                    _moveFor = p.Id;
                    _moveTo = targets[0];
                }
                int at = Array.IndexOf(targets, _moveTo), id = p.Id, to = _moveTo;
                var card = new TechCard(_runs, TechText.T("reallife_tech_move_section"));
                card.Say(TechText.Fill("reallife_tech_move_about", "from", TechText.SegmentName(p.S)), UiRole.Text2);
                card.Step(TechText.T("reallife_tech_move_label"), TechText.SegmentName((Segment)to), null, at > 0, at < targets.Length - 1,
                    Go(v => _moveTo = targets[Math.Max(0, at - 1)]), Go(v => _moveTo = targets[Math.Min(targets.Length - 1, at + 1)]));
                List<ViewLine> lines = _d.MoveLines(p, to);
                for (int i = 0; i < lines.Count; i++)
                {
                    card.Say(Words(lines[i]), Ink(lines[i].Tone));
                }
                _d.MoveQuestion(p, to, out string title, out string body);
                card.Button(TechText.T("reallife_tech_button_move"), UiButtonKind.Secondary, UiAction.Count, Ask(title, body, () => _d.ChangeSegment(id, to)));
                return card.Build();
            }

            // A name asked for in the game's own text box, which the kit draws on its own card where that option is on: what is typed goes to the
            // director, which cleans it and reads it for nothing but showing it, and the page is written again.
            private TechRun NameRun(string initial, bool allowEmpty, Action<string> typed) => () =>
            {
                GameUi.TextBox.Ask("reallife_tech_name_placeholder", "common_confirm", text => UiClone.Safe(() =>
                {
                    typed(text);
                    _live.Touch();
                }), null, initial ?? string.Empty, allowEmpty, TitleCatalogue.Most);
                return true;
            };

            // The lines the old page wrote for a product, in the order it wrote them.
            private void ProductLines(TechCard card, Product p, FirmPlace firm)
            {
                if (p.Wide)
                {
                    card.Say(TechText.T("reallife_tech_product_wide"), UiRole.Text2);   // made for the whole market, where its firm's other products sell to the industry
                }
                if (p.K == ProductKind.Game)
                {
                    int scope = FirmsCatalogue.GameScope[TalentCatalogue.Clamp(p.Scope, 0, 2)];
                    card.Say(TechText.Fill("reallife_tech_product_game_line", "scope", TechText.Scope(p.Scope), "done", TechText.Mille((int)Math.Min(1000L, (long)p.Progress * 1000 / scope)),
                        "hype", TechText.Mille(p.Hype), "sold", TechText.Whole(p.Users), "takings", Cents(Level(p.Revenue))));
                }
                else
                {
                    string support = TechText.Fill("reallife_tech_product_sales", "customers", TechText.Whole(p.Users), "free", TechText.Whole(p.Free), "monthly",
                        Cents(Level(_d.MonthOf(p))),
                        "support", _d.SupportNeed(p).ToString(Inv), "have", FirmsRules.PeopleText(firm != null ? firm.Crew.SupportDays : 0));
                    if (_d.SectorOn)
                    {
                        card.Say(TechText.NextFeature(p, true));
                        card.Say(support);
                        card.Say(TechText.OffSale(p));
                    }
                    else
                    {
                        card.Say(TechText.NextFeature(p, false));
                        if (p.Features >= FirmsCatalogue.FeaturesMost)
                        {
                            card.Say(TechText.Fill("reallife_tech_product_features_full", "most", FirmsCatalogue.FeaturesMost.ToString()), UiRole.WarnText);
                        }
                        card.Say(support);
                        card.Say(TechText.OffSale(p));
                        if (p.K == ProductKind.Licence && p.Stage < 2 && firm != null)
                        {
                            long rate = FirmsRules.LicenceRate(FirmsRules.Appeal(p, firm.File, firm.Crew), FirmsRules.CycleSpend[TalentCatalogue.Clamp(HiringGame.Cycle, 0, 3)], firm.Crew.Selling);
                            card.Say(TechText.Fill(firm.Crew.Selling > 0 ? "reallife_tech_product_deals" : "reallife_tech_product_deals_none", "days", FirmsRules.LicenceDealDays(rate).ToString(Inv)));
                        }
                    }
                }
                if (p.K == ProductKind.Model)
                {
                    card.Say(TechText.Fill("reallife_tech_product_training", "done", TechText.Whole(p.Compute), "need", TechText.Whole(InfraRules.TrainNeed(p.Features)), "inference",
                        InfraRules.Inference(p).ToString(Inv)));
                    ViewLine training = ProductViews.TrainingWait(p);
                    card.Say(TechText.Say(training), training != null && training.Tone == ViewTone.Warn ? UiRole.WarnText : UiRole.Text2);
                }
                ViewLine research = _d.ResearchOnProduct(p, W);
                if (research != null)
                {
                    card.Say(Words(research), UiRole.OkText);   // what the firm's lab gives this product
                }
                if (_d.SectorOn)
                {
                    card.Say(TechText.Fill("reallife_tech_mkt_product_quality", "quality", TechText.Mille(SectorRules.Soundness(p.Bugs, FirmsRules.Allowance(p))), "bugs", p.Bugs.ToString(Inv)));
                    ViewSection market = _d.SectorMarketSection(p, W);
                    for (int i = 0; market != null && i < market.Lines.Count; i++)
                    {
                        card.Say(Words(market.Lines[i]), Ink(market.Lines[i].Tone));
                    }
                }
                else
                {
                    card.Say(TechText.Fill("reallife_tech_product_quality", "quality", TechText.Mille(FirmsRules.Quality(p)), "bugs", p.Bugs.ToString(Inv),
                        "appeal", firm != null ? TechText.Mille(FirmsRules.Appeal(p, firm.File, firm.Crew)) : "-"));
                }
            }

            // The price, the marketing, an AI model's training and the share of the firm's time, each a step between a minus and a plus.
            private UiFactCardModel ProductSettings(Product p)
            {
                var card = new TechCard(_runs, TechText.T("reallife_ui_tech_settings"));
                if (p.Stage >= 2)
                {
                    return card.Say(TechText.T("reallife_ui_tech_withdrawn_note")).Build();
                }
                int id = p.Id;
                if (p.K != ProductKind.Game)
                {
                    string TierWords(int i) => TechText.Fill(p.K == ProductKind.Licence ? "reallife_tech_product_tier_licence" : "reallife_tech_product_tier", "tier", TechText.Tier(i), "price",
                        Cents(Level(FirmsRules.TierPrice(p, i))));
                    card.Step(TechText.T("reallife_ui_tech_price"), TierWords(p.Tier), null, p.Tier > 0, p.Tier < 2, Do(() => _d.SetProduct(id, p.Tier - 1, -1, -1)),
                        Do(() => _d.SetProduct(id, p.Tier + 1, -1, -1)));
                }
                int levels = FirmsCatalogue.MarketingDay.Length;
                card.Step(TechText.T("reallife_ui_tech_marketing"), TechText.MarketingLevel(p.Marketing), null, p.Marketing > 0, p.Marketing < levels - 1,
                    Do(() => _d.SetProduct(id, -1, p.Marketing - 1, -1)),
                    Do(() => _d.SetProduct(id, -1, p.Marketing + 1, -1)));
                if (p.K == ProductKind.Model)
                {
                    // up to the highest level its compute covers, as the day gives it, then what holds it there and what raises it, with the way to the AI racks
                    TrainingLook t = _d.Training(p);
                    int train = t.Level;
                    card.Step(TechText.T("reallife_ui_tech_training"), Words(TrainingViews.Level(t, train, W)), null, train > 0, train < t.Most, Do(() => _d.SetTraining(id, train - 1)),
                        Do(() => _d.SetTraining(id, train + 1)));
                    ViewLine room = TrainingViews.Room(t);
                    card.Say(Words(room), Ink(room.Tone));
                    if (TrainingViews.WantsRacks(t))
                    {
                        card.Go(TechText.T("reallife_ui_tech_open_infra"), Go(v => v.Open("tab:" + TabInfra)));
                    }
                }
                int at = 0;
                for (int i = 0; i < Shares.Length; i++)
                {
                    at = Shares[i] <= p.Share ? i : at;
                }
                card.Step(TechText.T("reallife_ui_tech_time_share"), TechText.T("reallife_tech_product_share", "share", TechText.Percent(Shares[at])), null, at > 0, at < Shares.Length - 1,
                    Do(() => _d.SetProduct(id, -1, -1, Shares[at - 1])), Do(() => _d.SetProduct(id, -1, -1, Shares[at + 1])));
                return card.Build();
            }

            // ------------------------------------------------------------------------------------------------- a new product

            private void NewProductPage(string pick)
            {
                string place = Pick(pick, TechApp.NewProductRow);
                FirmPlace firm = place != null ? _d.FirmOf(place) : null;
                if (firm == null)
                {
                    _v.Pick = null;
                    return;
                }
                Firm m = firm.File;
                if (FirmsRules.Makes(m.K, ProductKind.Game) && _d.StudioRuns(m.K))
                {
                    ConceptPage(firm);
                    return;
                }
                var kinds = new List<int>(4);
                for (int k = 0; k < (int)ProductKind.Count; k++)
                {
                    if (FirmsRules.Makes(m.K, (ProductKind)k))
                    {
                        kinds.Add(k);
                    }
                }
                _m.Shape = TechShape.Sheet;
                _m.Back = TechText.T("reallife_ui_tech_back_products");
                _m.Head = new UiHeadModel { Name = TechText.T("reallife_tech_new_title", "firm", m.Name), Icon = UiIcon.Package, Role = TechText.FirmName(m.K) };
                int room = FirmsRules.Room(_f, place, _d.SectorOn);
                var card = new TechCard(_runs, TechText.T("reallife_ui_tech_new_product"));
                card.Say(TechText.Fill("reallife_tech_products_room", "firm", FirmsRules.LiveCount(_f, place).ToString(Inv), "firm_most", ProductsPerFirm.ToString(Inv),
                    "all", FirmsRules.LiveCount(_f, null).ToString(Inv)), room == FirmsRules.RoomYes ? UiRole.None : UiRole.WarnText);
                if (room != FirmsRules.RoomYes)
                {
                    card.Say(TechText.T("reallife_tech_new_full_firm"), UiRole.WarnText);
                }
                var makers = Makers();
                int maker = makers.IndexOf(firm);
                if (makers.Count > 1 && maker >= 0)
                {
                    card.Step(TechText.T("reallife_tech_col_firm"), m.Name, null, true, true,
                        Go(v => { v.Pick = TechApp.NewProductRow + makers[(maker + makers.Count - 1) % makers.Count].File.Place; _newKind = -1; }),
                        Go(v => { v.Pick = TechApp.NewProductRow + makers[(maker + 1) % makers.Count].File.Place; _newKind = -1; }));
                }
                if (kinds.Count == 0)
                {
                    card.Say(TechText.T("reallife_tech_new_none"));
                    _m.Left = new[] { card.Build() };
                    return;
                }
                int at = Math.Max(0, kinds.IndexOf(_newKind));
                _newKind = kinds[at];
                var kind = (ProductKind)_newKind;
                if (kinds.Count > 1)
                {
                    card.Step(TechText.T("reallife_ui_tech_kind"), TechText.ProductName(kind), null, true, true, Go(v => _newKind = kinds[(at + kinds.Count - 1) % kinds.Count]),
                        Go(v => _newKind = kinds[(at + 1) % kinds.Count]));
                }
                int forced = _d.NicheSegment(place, kind, out int niche), shown = forced >= 0 ? forced : _newSegment;
                bool wide = forced >= 0 && _newWide;   // the firm has a niche and the player chose the whole market over it: the segment is theirs to pick
                if (wide)
                {
                    forced = -1;
                    shown = _newSegment;
                }
                if (niche >= 0)
                {
                    card.Step(TechText.T("reallife_tech_new_made_for"),
                        wide ? TechText.T("reallife_tech_new_made_wide") : TechText.Fill("reallife_tech_new_made_niche", "niche", TechText.T(NicheCatalogue.NameKey(niche))), null, true, true,
                        Go(v => _newWide = !wide), Go(v => _newWide = !wide));
                    if (wide)
                    {
                        card.Say(TechText.T("reallife_tech_new_wide_note"), UiRole.Text2);
                    }
                }
                if (forced >= 0)
                {
                    card.Row(TechText.T("reallife_ui_tech_segment"), TechText.SegmentName((Segment)forced));
                    card.Say(TechText.Fill("reallife_tech_new_niche_made", "niche", TechText.T(NicheCatalogue.NameKey(niche)), "who", TechText.SegmentName((Segment)forced)), UiRole.Text2);
                }
                else if (kind == ProductKind.Saas || kind == ProductKind.Model)
                {
                    int s = _newSegment;
                    int n = (int)Segment.Count;
                    card.Step(TechText.T("reallife_ui_tech_segment"), TechText.SegmentName((Segment)s), null, true, true, Go(v => _newSegment = (s + n - 1) % n), Go(v => _newSegment = (s + 1) % n));
                    // who it is sold to fixes its list price, its churn and its support: the three are written out before the choice is made, the chosen one first in ink
                    for (int k = 0; k < n; k++)
                    {
                        card.Say(TechText.SegmentMeans((Segment)k, Cents(_d.Level(FirmsRules.SegmentPrice(kind, k))), _d.BuyersToday(kind, k)), k == s ? UiRole.None : UiRole.Text2);
                    }
                    card.Say(TechText.SegmentLimit((Segment)s, _d.BuyersToday(kind, s)), UiRole.Text2);
                    if (kind == ProductKind.Model)
                    {
                        card.Say(TechText.T("reallife_tech_new_segment_model"), UiRole.Text2);
                    }
                }
                if (kind == ProductKind.Game)
                {
                    int s = _newScope;
                    card.Step(TechText.T("reallife_ui_tech_size"), TechText.Scope(s), null, true, true, Go(v => _newScope = (s + 2) % 3), Go(v => _newScope = (s + 1) % 3));
                }
                PartnerSeekStep(card, kind);
                // what it will be called: the name typed, else one made up for its kind, which "suggest" changes for the next
                int turn = _newTurn;
                string typed = _newName, called = string.IsNullOrEmpty(typed) ? _d.SuggestTitle(kind, shown, turn) : typed;
                card.Row(TechText.T("reallife_tech_label_name"), called);
                card.Say(TechText.T(string.IsNullOrEmpty(typed) ? "reallife_tech_name_suggested" : "reallife_tech_name_typed"), UiRole.Text2);
                if (room == FirmsRules.RoomYes)
                {
                    if (GameUi.TextBox.CanType)
                    {
                        card.Button(TechText.T("reallife_tech_button_name"), UiButtonKind.Secondary, UiAction.Count, NameRun(called, true, text =>
                        {
                            if (_d.TypedTitle(text, out string name) == TitleRules.Ok)
                            {
                                _newName = name;   // empty: back to the offered name
                            }
                        }));
                    }
                    card.Button(TechText.T("reallife_tech_button_suggest"), UiButtonKind.Secondary, UiAction.Count, Go(v =>
                    {
                        _newName = null;
                        _newTurn++;
                    }));
                }
                card.Say(Need(kind));
                card.Say(TechText.T(Mod + "_tech_new_about_" + kind.ToString().ToLowerInvariant()));
                int segment = shown, scope = _newScope;
                bool seek = _newSeek;
                if (room == FirmsRules.RoomYes)
                {
                    _m.HeadActions = new[]
                    {
                        Button(TechText.T("reallife_tech_button_start"), UiButtonKind.Primary, UiAction.Alt, () =>
                        {
                            UiClone.Safe(() =>
                            {
                                Product made = _d.NewProduct(place, kind, (Segment)segment, scope, typed, turn, seek, wide);
                                if (made != null)
                                {
                                    _newName = null;
                                    _newTurn = 0;
                                    _newSeek = false;
                                    _newWide = false;   // the next product starts in the firm's industry again unless the whole market is chosen again
                                    _v.Pick = "prod:" + made.Id;
                                    _v.From = null;
                                    if (_firm == null)
                                    {
                                        _v.Tab = TabProducts;
                                    }
                                }
                            });
                            _live.Touch();
                            return true;
                        })
                    };
                }
                UiFactCardModel plan = PlanCard(firm, kind, null, _newScope);
                _m.Left = plan != null ? new[] { card.Build(), plan } : new[] { card.Build() };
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

            // A studio's game begins as a concept: its choices as steps, and the one action that takes it to the desk to be pitched (or greenlights it where no desk runs).
            private void ConceptPage(FirmPlace firm)
            {
                StudioScreen v = _d.StudioConcept(firm, W);
                string place = firm.File.Place;
                _m.Shape = TechShape.Sheet;
                _m.Back = TechText.T("reallife_ui_tech_back_products");
                _m.Head = new UiHeadModel { Name = TechText.Fill(v.TitleKey, v.TitlePairs ?? Array.Empty<string>()), Icon = UiIcon.GameController,
                    Role = TechText.T(v.ChipKey ?? "reallife_studio_chip_draft") };
                var left = new List<UiFactCardModel>(3);
                var right = new List<UiFactCardModel>(3);
                for (int i = 0; i < v.Sections.Count; i++)
                {
                    (i == 0 ? left : right).Add(SectionCard(v.Sections[i], place, 0));
                }
                if (v.Next != null)
                {
                    right.Add(new TechCard(_runs).Say(Words(v.Next), Ink(v.Next.Tone)).Build());
                }
                var actions = new List<UiActionModel>(2);
                for (int i = 0; i < v.Others.Count; i++)
                {
                    if (v.Others[i].Act == StudioAct.Suggest)
                    {
                        actions.Add(Button(TechText.T(v.Others[i].Key), UiButtonKind.Secondary, UiAction.Option, ActRun(v.Others[i], place, 0)));   // another name of the genre's
                    }
                }
                if (v.Primary != null && v.Primary.Enabled)
                {
                    actions.Add(Button(TechText.T(v.Primary.Key), UiButtonKind.Primary, UiAction.Alt, ActRun(v.Primary, place, 0)));
                }
                _m.HeadActions = actions.ToArray();
                _m.Left = left.ToArray();
                _m.Right = right.ToArray();
            }

            private void Quiet(StringBuilder sb)
            {
                sb.Clear();
            }
        }
    }
}

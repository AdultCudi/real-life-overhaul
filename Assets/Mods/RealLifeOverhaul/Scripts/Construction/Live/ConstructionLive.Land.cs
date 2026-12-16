using System;
using System.Collections.Generic;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Ui;
using UnityEngine;

namespace RealLifeOverhaul.Construction
{
    /// <summary>The Land tab: the district's lots for sale, the player's own lots, and the player's buildings that can be rebuilt.</summary>
    public sealed partial class ConstructionLive
    {
        private readonly List<BuildingView> _owned = new List<BuildingView>(8);
        private readonly List<LandRun> _landRuns = new List<LandRun>(32);
        private int _runSpaces = 1;   // spaces of a run the player means to buy, as the Land tab's selector last stood

        partial void WriteLand(KitBox box, BuildState state, ref string selected)
        {
            IReadOnlyList<LotView> lots = Director.Lots;
            string pickedLot = null;
            for (int i = 0; i < lots.Count; i++)
            {
                LotView lot = lots[i];
                LotFile owned = state.Lot(lot.Id);
                if (owned == null && (ConstructionDirector.OnSpaces(lot) || !lot.Open || ConstructionDirector.LotTaken(lot.Id) || Director.DeveloperOn(lot.Id)))
                {
                    continue;   // built on, the developers', or a free space of the grid (its run's row sells it): not land to buy here
                }
                if (owned != null && Director.Lot(lot.Id, out LotView site))
                {
                    lot = site;   // a site of several spaces as one lot
                }
                TableRow row = Pick((owned != null ? "own:" : "lot:") + lot.Id, ref selected);
                row.Kind = owned != null ? ConstructionTables.LandOwned : ConstructionTables.LandForSale;
                row.Set(0, ConstructionGame.AddressText(lot.Street, lot.Number));
                row.Set(1, ConstructionText.T("reallife_bld_value_size", "width", lot.Width.ToString(), "depth", lot.Depth.ToString()), lot.Width * lot.Depth);
                row.Set(2, ConstructionText.ZonesWords(owned != null ? Director.ZonesNow(owned) : Director.ClassZones(lot.Class)));
                long price = owned != null ? owned.Paid : Director.LotPrice(lot);
                row.Set(3, price > 0 ? ConstructionText.Money(price) : "-", price);
                row.Set(4, LotState(state, lot, owned), owned != null ? CellTone.Green : CellTone.Plain);
                SqmCell(row, price, lot.Width * lot.Depth);
                if (row.Id == selected)
                {
                    pickedLot = lot.Id;
                }
            }
            // A block's free spaces in runs side by side: each run one row, bought a space or more at a time.
            Director.Runs(_landRuns);
            LandRun pickedRun = default(LandRun);
            bool run = false;
            for (int i = 0; i < _landRuns.Count; i++)
            {
                LandRun r = _landRuns[i];
                TableRow row = Pick("run:" + r.First.Id, ref selected);
                row.Kind = ConstructionTables.LandForSale;
                row.Set(0, ConstructionGame.AddressText(r.First.Street, r.First.Number));
                row.Set(1, ConstructionText.T("reallife_bld_value_spaces", "count", r.Spaces.ToString(), "width", r.Width.ToString(), "depth",
                    r.First.Depth.ToString()), r.Width * r.First.Depth);
                row.Set(2, ConstructionText.ZonesWords(Director.ClassZones(r.First.Class)));
                long each = Director.SitePrice(r.First.Id, 1);
                row.Set(3, each > 0 ? ConstructionText.T("reallife_bld_value_a_space", "amount", ConstructionText.Money(each)) : "-", each);
                row.Set(4, ConstructionText.T(GoingPublic.InSession ? "reallife_bld_land_state_session" : "reallife_bld_land_state_sale"));
                SqmCell(row, each, r.First.Width * r.First.Depth);
                if (row.Id == selected)
                {
                    pickedRun = r;
                    run = true;
                }
            }
            ConstructionGame.Owned(_owned);
            BuildingView pickedBuilding = default(BuildingView);
            bool building = false;
            for (int i = 0; i < _owned.Count; i++)
            {
                BuildingView b = _owned[i];
                if (BuildCatalogue.UseOf(b.Type) < 0)
                {
                    continue;   // a type the company does not build
                }
                TableRow row = Pick("bld:" + ConstructionGame.Place(b.Street, b.Number), ref selected);
                row.Kind = ConstructionTables.LandBuilding;
                row.Set(0, b.Name);
                row.Set(1, ConstructionText.T("reallife_bld_value_area", "area", ConstructionText.N(b.TotalSqm)), b.TotalSqm);
                row.Set(2, ConstructionText.T(BuildCatalogue.UseKeys[BuildCatalogue.UseOf(b.Type)]));
                row.Set(3, string.Empty);
                row.Set(4, RebuildState(state, b));
                if (row.Id == selected)
                {
                    pickedBuilding = b;
                    building = true;
                }
            }
            // The landmarks' sites: their lots held for the city's megaprojects, shown as one row each.
            IReadOnlyList<LotView> landmarks = Director.LandmarkSites;
            string pickedLandmark = null;
            for (int i = 0; i < landmarks.Count; i++)
            {
                LotView site = landmarks[i];
                TableRow row = Pick("lmk:" + site.Id, ref selected);
                row.Kind = ConstructionTables.LandLandmark;
                row.Set(0, ConstructionDirector.LandmarkName(site.Id) ?? ConstructionText.T("reallife_lmk_tender_unnamed"));
                row.Set(1, ConstructionText.T("reallife_bld_value_size", "width", site.Width.ToString(), "depth", site.Depth.ToString()), site.Width * site.Depth);
                row.Set(2, ConstructionText.T("reallife_lmk_land_zoned"));
                row.Set(3, "-", 0L);
                row.Set(4, ConstructionDirector.LandmarkWords(site.Id) ?? string.Empty);
                if (row.Id == selected)
                {
                    pickedLandmark = site.Id;
                }
            }
            bool business = WriteUnitRows(ref selected, out UnitView pickedUnit);
            RedevFile pickedOffer = WriteOfferRows(ref selected);   // ConstructionApp.Redevelop.cs: the developers' offers for Uptown's buildings for sale
            // Every row writer runs before any page is chosen: the preview pass builds the table from these same rows, so an early return would drop the later rows.
            WriteAuctionRows(box, ref selected, out bool auctionPage);   // ConstructionLive.Auction.cs: lots under the hammer, and the player's offers for the city's spaces
            WriteMarketRows(box, ref selected, out bool marketPage);   // ConstructionApp.Market.cs: land the rivals hold, and their offers for the player's
            if (auctionPage || marketPage)
            {
                return;
            }
            if (pickedLot != null && Director.Lot(pickedLot, out LotView picked))
            {
                WriteLot(box, state, picked);
                return;
            }
            if (pickedOffer != null)
            {
                WriteOffer(box, pickedOffer);
                return;
            }
            if (run)
            {
                WriteRun(box, pickedRun);
                return;
            }
            if (pickedLandmark != null && Director.Lot(pickedLandmark, out LotView landmark))
            {
                WriteLandmark(box, state, landmark);
                return;
            }
            if (building)
            {
                WriteBuilding(box, state, pickedBuilding);
                return;
            }
            if (business)
            {
                WriteUnit(box, pickedUnit);
                return;
            }
            box.Title(ConstructionText.T("reallife_bld_tab_land"));
            box.Note(ConstructionText.T(!ConstructionDirector.DistrictLives() ? "reallife_bld_land_no_district" : GoingPublic.InSession
                ? "reallife_bld_land_session" : "reallife_bld_land_pick"));
            box.Note(ConstructionText.T("reallife_land_tip"));
            Guide(box);
        }

        // What a square metre of the lot costs: the kit's column beside its price.
        private static void SqmCell(TableRow row, long price, int area)
        {
            if (price > 0L && area > 0)
            {
                long each = price / area;
                row.Set(5, ConstructionText.Money(each), each);
            }
        }

        private string LotState(BuildState state, LotView lot, LotFile owned)
        {
            if (owned == null)
            {
                return ConstructionText.T(GoingPublic.InSession ? "reallife_bld_land_state_session" : "reallife_bld_land_state_sale");
            }
            ProjectFile p = state.OnLot(lot.Id);
            if (p != null)
            {
                return ConstructionText.StageWords(p);
            }
            if (Director.ParkOf(lot.Id) != null)
            {
                return ConstructionText.T("reallife_park_land_state");   // a car park stands there
            }
            return ConstructionText.T(owned.ZoneAsk != 0 ? "reallife_bld_land_state_zoning" : Director.ClearedGround(lot.Id)
                ? "reallife_bld_land_state_cleared" : "reallife_bld_land_state_empty");
        }

        private static string RebuildState(BuildState state, BuildingView b)
        {
            for (int i = 0; i < state.Projects.Count; i++)
            {
                ProjectFile p = state.Projects[i];
                if (p.Live && p.Street == b.Street && p.Number == b.Number)
                {
                    return ConstructionText.StageWords(p);
                }
            }
            return ConstructionText.T("reallife_bld_land_state_yours");
        }

        // A run of a block's free spaces: what a space costs, and a button for each site it holds from its first space, one
        // space to all of them side by side, each building one that fills it.
        private void WriteRun(KitBox box, LandRun run)
        {
            LotView first = run.First;
            box.Title(ConstructionGame.AddressText(first.Street, first.Number));
            box.Subtitle(ConstructionText.T("reallife_bld_land_run_sub", "count", run.Spaces.ToString()));
            MapRow(box, () => Director.ShowLot(first.Id));
            box.RowPair("reallife_bld_row_spaces", ConstructionText.T("reallife_bld_value_spaces", "count", run.Spaces.ToString(), "width", run.Width.ToString(), "depth",
                first.Depth.ToString()), "reallife_bld_row_traffic", ConstructionText.N(first.Traffic));
            box.Row("reallife_bld_row_zoned", ConstructionText.ZonesWords(Director.ClassZones(first.Class)));
            ZoneRow(box, first.Id);   // a run lies along one side of one block, so its first space names the zone of all of them
            box.Note(ConstructionText.T("reallife_bld_land_run_note"));
            CityOfferBox(box, first.Id);   // ConstructionLive.Auction.cs: the auction it is up at, or an offer under its list price
            // How many of its spaces side by side to buy, from its first: one site, one building that fills it.
            int spaces = Mathf.Clamp(_runSpaces, 1, run.Spaces);
            box.Selector(run.Spaces, spaces - 1, i => ConstructionText.T(i == 0 ? "reallife_bld_set_one_space" : "reallife_bld_set_spaces", "count", (i + 1).ToString()),
                i => UiClone.Safe(() =>
                {
                    _runSpaces = i + 1;
                    Refresh();
                }));
            string id = first.Id;
            long price = Director.SitePrice(id, spaces);
            box.Row("reallife_bld_row_price", price > 0 ? ConstructionText.Money(price) : ConstructionText.T("reallife_bld_value_not_known"));
            KitRow buttons = box.ButtonRow();
            string block = Director.BuySiteBlock(id, spaces);
            if (block != null)
            {
                box.Line(ConstructionText.T(block), CellTone.Yellow);
            }
            else
            {
                KitBox.Button(buttons, KitBox.Positive, "reallife_bld_button_buy_site", () =>
                    Confirm("reallife_bld_confirm_site", "reallife_bld_confirm_site_body", Director.LotWords(id), price, () => Bought(id, Director.BuySite(id, spaces)), false));
            }
            KitBox.Button(buttons, KitBox.Additional, "reallife_bld_back", () => Back());
            Guide(box);
        }

        // Land just bought stays in front on its own page, where it is planned on, joined and sold: the row it was bought from is gone, and the app fell back to the
        // whole list, its new site somewhere down it. A purchase that was refused leaves the page as it is.
        private string Bought(string lotId, string answer)
        {
            if (Director.State.Lot(lotId) != null)
            {
                Jump(ConstructionDirector.TabLand, "own:" + lotId);
            }
            return answer;
        }

        // The lot's height zone (Uptown's HeightRules: "Low rise block, up to 5 storeys") as a row, where its block has one.
        private static void ZoneRow(KitBox box, string lotId)
        {
            string zone = ConstructionDirector.ZoneWords(lotId);
            if (zone != null)
            {
                box.Row("reallife_bld_row_zone", zone);
            }
        }

        private void WriteLot(KitBox box, BuildState state, LotView lot)
        {
            LotFile owned = state.Lot(lot.Id);
            box.Title(ConstructionGame.AddressText(lot.Street, lot.Number));
            box.Subtitle(ConstructionText.T(BuildCatalogue.ClassKeys[BuildCatalogue.Clamp(lot.Class, 0, BuildCatalogue.ClassCount - 1)]));
            string lotId = lot.Id;
            MapRow(box, () => Director.ShowLot(lotId));
            box.RowPair("reallife_bld_row_size", ConstructionText.T("reallife_bld_value_size", "width", lot.Width.ToString(), "depth", lot.Depth.ToString()),
                "reallife_bld_row_traffic", ConstructionText.N(lot.Traffic));
            if (ConstructionDirector.OnSpaces(lot))
            {
                box.Row("reallife_bld_row_spaces", ConstructionText.T("reallife_bld_value_spaces", "count", lot.Spaces.ToString(), "width",
                    lot.Width.ToString(), "depth", lot.Depth.ToString()));
            }
            int zones = owned != null ? Director.ZonesNow(owned) : Director.ClassZones(lot.Class);
            box.Row("reallife_bld_row_zoned", ConstructionText.ZonesWords(zones));
            box.Row("reallife_bld_row_usual", ConstructionText.T("reallife_bld_value_area", "area", ConstructionText.N(LandRules.UsualArea(lot.Width, lot.Depth, lot.Class))));
            ZoneRow(box, lot.Id);
            int rises = Math.Min(ConstructionDirector.StoreysOn(lot.Id), Director.FloorsLicensed);
            box.RowPair("reallife_ui_cons_row_floors", ConstructionText.T("reallife_ui_cons_floors_n", "count", rises.ToString()), "reallife_ui_cons_row_cash",
                ConstructionText.Money((long)ConstructionGame.Cash));
            if (owned == null)
            {
                long price = Director.LotPrice(lot);
                box.Row("reallife_bld_row_price", price > 0 ? ConstructionText.Money(price) : ConstructionText.T("reallife_bld_value_not_known"));
                if (price > 0)
                {
                    box.Row("reallife_bld_row_land_tax", ConstructionText.T("reallife_bld_value_a_year", "amount",
                        ConstructionText.Money(LandRules.LandTax(price, ConstructionGame.DaysPerYear, ConstructionGame.DaysPerYear, false, ConstructionDirector.Code))));
                }
                string block = Director.BuyBlock(lot);
                if (block != null)
                {
                    box.Line(ConstructionText.T(block), CellTone.Yellow);
                }
                else
                {
                    string id = lot.Id;
                    KitBox.Button(box.ButtonRow(), KitBox.Positive, "reallife_bld_button_buy_lot", () =>
                        Confirm("reallife_bld_confirm_lot", "reallife_bld_confirm_lot_body", Director.LotWords(id), price, () => Bought(id, Director.BuyLot(id)), false));
                }
                BackButton(box);
                return;
            }
            box.RowPair("reallife_bld_row_bought", ConstructionText.Day(owned.Bought), "reallife_bld_row_paid", ConstructionText.Money(owned.Paid));
            bool empty = LandRules.Empty(owned.EmptySince, ConstructionGame.Day);
            box.Row("reallife_bld_row_land_tax", ConstructionText.T("reallife_bld_value_a_year", "amount",
                ConstructionText.Money(LandRules.LandTax(owned.Paid, ConstructionGame.DaysPerYear, ConstructionGame.DaysPerYear, empty, ConstructionDirector.Code))),
                empty ? CellTone.Yellow : CellTone.Plain);
            if (empty)
            {
                box.Line(ConstructionText.T("reallife_bld_land_vacant"), CellTone.Yellow);
            }
            if (owned.ZoneAsk != 0)
            {
                box.Line(ConstructionText.T("reallife_bld_land_zone_heard", "use", ConstructionText.ZonesWords(owned.ZoneAsk), "day",
                    ConstructionText.Day(owned.ZoneDay)), CellTone.Plain);
            }
            ProjectFile p = state.OnLot(lot.Id);
            KitRow buttons = box.ButtonRow();
            if (p != null)
            {
                int project = p.Id;
                KitBox.Button(buttons, KitBox.Positive, "reallife_bld_button_to_project", () => Jump(ConstructionDirector.TabProjects, "prj:" + project));
            }
            else
            {
                string id = lot.Id;
                KitBox.Button(buttons, KitBox.Positive, "reallife_bld_button_plan", () =>
                {
                    int made = Director.NewPlot(id, out string why);
                    if (made > 0)
                    {
                        Jump(ConstructionDirector.TabProjects, "prj:" + made);
                    }
                    else
                    {
                        Answer(why);
                    }
                });
            }
            if (owned.ZoneAsk == 0 && zones != (1 << (int)BuildUse.Count) - 1)
            {
                KitBox.Button(buttons, KitBox.Negative, "reallife_bld_button_rezone", () => PlanningCall.Open(0));
            }
            KitBox.Button(buttons, KitBox.Additional, "reallife_bld_back", () => Back());
            if (p == null)
            {
                JoinButtons(box, lot.Id);   // joined with the next site, or split back into its lots (ConstructionApp.Redevelop.cs)
                MarketButtons(box, lot.Id);   // sold back to the city, and the neighbour a rival developer holds (ConstructionApp.Market.cs)
            }
            Guide(box);
        }

        // A landmark's site: what it is, how far it has come, and its tender if one is open.
        private void WriteLandmark(KitBox box, BuildState state, LotView site)
        {
            box.Title(ConstructionDirector.LandmarkName(site.Id) ?? ConstructionText.T("reallife_lmk_tender_unnamed"));
            box.Subtitle(ConstructionText.T("reallife_lmk_source"));
            string siteId = site.Id;
            MapRow(box, () => Director.ShowLot(siteId));
            box.RowPair("reallife_bld_row_size", ConstructionText.T("reallife_bld_value_size", "width", site.Width.ToString(), "depth", site.Depth.ToString()),
                "reallife_bld_row_traffic", ConstructionText.N(site.Traffic));
            box.Row("reallife_bld_col_state", ConstructionDirector.LandmarkWords(site.Id) ?? string.Empty);
            box.Note(ConstructionText.T("reallife_lmk_land_note"));
            KitRow buttons = box.ButtonRow();
            for (int i = state.Tenders.Count - 1; i >= 0; i--)
            {
                TenderFile t = state.Tenders[i];
                if (t.Source == TenderSource.Landmark && t.Lot == site.Id && t.State == TenderState.Open)
                {
                    int tender = t.Id;
                    KitBox.Button(buttons, KitBox.Positive, "reallife_lmk_button_tender", () => Jump(ConstructionDirector.TabTenders, "tnd:" + tender));
                    break;
                }
            }
            KitBox.Button(buttons, KitBox.Additional, "reallife_bld_back", () => Back());
            Guide(box);
        }

        private void WriteBuilding(KitBox box, BuildState state, BuildingView b)
        {
            box.Title(b.Name);
            box.Subtitle(ConstructionGame.AddressText(b.Street, b.Number));
            string where = b.Street;
            int at = b.Number;
            MapRow(box, () => Director.ShowBuilding(where, at));
            box.RowPair("reallife_bld_row_area", ConstructionText.T("reallife_bld_value_area", "area", ConstructionText.N(b.TotalSqm)),
                "reallife_bld_row_traffic", ConstructionText.N(b.Traffic));
            box.Row("reallife_bld_row_district", ConstructionGame.DistrictWords(b.District));
            box.Note(ConstructionText.T("reallife_bld_rebuild_note"));
            ProjectFile live = null;
            for (int i = 0; i < state.Projects.Count && live == null; i++)
            {
                ProjectFile p = state.Projects[i];
                live = p.Live && p.Street == b.Street && p.Number == b.Number ? p : null;
            }
            KitRow buttons = box.ButtonRow();
            if (live != null)
            {
                int project = live.Id;
                KitBox.Button(buttons, KitBox.Positive, "reallife_bld_button_to_project", () => Jump(ConstructionDirector.TabProjects, "prj:" + project));
            }
            else
            {
                string street = b.Street;
                int number = b.Number;
                KitBox.Button(buttons, KitBox.Positive, "reallife_bld_button_rebuild", () =>
                {
                    int made = Director.NewRebuild(street, number, out string why);
                    if (made > 0)
                    {
                        Jump(ConstructionDirector.TabProjects, "prj:" + made);
                    }
                    else
                    {
                        Answer(why);
                    }
                });
            }
            KitBox.Button(buttons, KitBox.Additional, "reallife_bld_back", () => Back());
            if (live == null)
            {
                RedevelopButtons(box, b);   // a building of Uptown's: knocked down to its ground (ConstructionApp.Redevelop.cs)
            }
            if (live == null && ConstructionGame.Unit(b.Street, b.Number, out UnitView inside))
            {
                RefitButtons(box, inside);
            }
            Guide(box);
        }
    }
}

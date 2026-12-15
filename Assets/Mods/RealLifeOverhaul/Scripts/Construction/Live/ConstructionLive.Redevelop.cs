using System;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Ui;
using UnityEngine;

namespace RealLifeOverhaul.Construction
{
    /// <summary>
    /// Redevelopment in the app (docs/features/construction.md, "Redevelopment"): on the Land tab's page of a building of the
    /// player's in Uptown, the ways to redevelop it (knock it down, put storeys on it, make it another use); the own page of a
    /// demolition or a change of use while its permission is asked for and before its works start (the notice to its tenants and
    /// business, the permission at City Hall, the company's crews or the city's contractor at its quote); an extension's storeys
    /// on its plans page. The site's own stages are the project's usual pages. Written on a page's opening, a pick or a press.
    /// </summary>
    public sealed partial class ConstructionLive
    {
        private readonly System.Collections.Generic.List<BuildUse> _uses = new System.Collections.Generic.List<BuildUse>(4);
        private readonly System.Collections.Generic.List<RedevFile> _offers = new System.Collections.Generic.List<RedevFile>(4);

        /// <summary>The city's developers' offers for Uptown's buildings for sale, one row each on the Land tab; the one picked, or null.</summary>
        private RedevFile WriteOfferRows(ref string selected)
        {
            RedevFile picked = null;
            Director.CityOffers(_offers);
            for (int i = 0; i < _offers.Count; i++)
            {
                RedevFile r = _offers[i];
                TableRow row = Pick("cof:" + r.Id, ref selected);
                row.Kind = ConstructionTables.LandForSale;
                row.Set(0, ConstructionGame.AddressText(r.Street, r.Number));
                row.Set(1, ConstructionText.T("reallife_bld_value_area", "area", ConstructionText.N(r.Area)), r.Area);
                row.Set(2, ConstructionDirector.DeveloperName(r));
                row.Set(3, r.Price > 0 ? ConstructionText.Money(r.Price) : "-", r.Price);
                row.Set(4, ConstructionText.T("reallife_bld_land_state_offer", "day", ConstructionText.Day(r.Until)), CellTone.Yellow);
                picked = row.Id == selected ? r : picked;
            }
            return picked;
        }

        /// <summary>A developer's offer for a building for sale: who, what they pay, the day it completes, and that BizMan sells it to the player first.</summary>
        private void WriteOffer(KitBox box, RedevFile r)
        {
            box.Title(ConstructionGame.AddressText(r.Street, r.Number));
            box.Subtitle(ConstructionText.T("reallife_bld_city_offer_title"));
            box.RowPair("reallife_bld_row_developer", ConstructionDirector.DeveloperName(r), "reallife_bld_row_offer_price", r.Price > 0 ? ConstructionText.Money(r.Price) : "-");
            box.RowPair("reallife_bld_row_area", ConstructionText.T("reallife_bld_value_area", "area", ConstructionText.N(r.Area)), "reallife_bld_row_offer_day",
                ConstructionText.Day(r.Until));
            box.Row("reallife_bld_row_city_plan", ConstructionText.T(ConstructionDirector.CityMoveKeys[(int)r.Move]));
            box.Note(ConstructionText.T("reallife_bld_city_offer_note"));
            BackButton(box);
        }

        /// <summary>On a rival builder's page: the city's redevelopments it does, under way and the last done.</summary>
        private void WriteCityRedevs(KitBox box, BuildState state, int rival)
        {
            int shown = 0;
            for (int i = state.CityRedevs.Count - 1; i >= 0 && shown < 6; i--)
            {
                RedevFile r = state.CityRedevs[i];
                if (r.Rival != rival)
                {
                    continue;
                }
                if (shown == 0)
                {
                    box.Section("reallife_bld_sec_city_redevs");
                }
                box.RowWords(ConstructionDirector.CityName(r), ConstructionDirector.CityStageWords(r), r.Live
                    ? CellTone.Yellow : r.Stage == CityStage.Done ? CellTone.Green : CellTone.Plain);
                shown++;
            }
        }

        // What the height zone of a building's block says about an extension there (Uptown's HeightRules), where the block has one.
        private static void ZoneNote(KitBox box, string lotId)
        {
            ZoneView zone = ConstructionDirector.Zone(lotId);
            if (zone.Storeys > 0)
            {
                box.Note(ConstructionText.T("reallife_bld_extend_zone", "tier", ConstructionText.T(zone.NameKey), "limit", ConstructionText.N(ConstructionDirector.StoreysOn(lotId))));
            }
        }

        /// <summary>The ways to redevelop a building of the player's that is one of Uptown's; nothing for a building of the game's own districts.</summary>
        private void RedevelopButtons(KitBox box, BuildingView b)
        {
            if (!ConstructionDirector.Standing(b.Street, b.Number, out StandingView s))
            {
                return;   // the game's own buildings are rebuilt, never knocked down
            }
            box.Section("reallife_bld_sec_redevelop");
            box.RowPair("reallife_bld_row_storeys", ConstructionText.N(s.Storeys), "reallife_bld_row_spaces_held", ConstructionText.N(1 + (s.Over != null ? s.Over.Length : 0)));
            string street = b.Street;
            int number = b.Number;
            string block = Director.DemolishBlock(street, number), extend = Director.ExtendBlock(street, number), convert = Director.ConvertBlock(street, number);
            if (block != null)
            {
                box.Line(ConstructionText.T(block), CellTone.Yellow);   // why it cannot come down: the commonest reason, and the player's own things inside
            }
            if (extend == "reallife_bld_answer_extension_no_room" && block == null)
            {
                box.Line(ConstructionText.T(extend), CellTone.Yellow);
            }
            KitRow buttons = box.ButtonRow();
            if (extend == null)
            {
                KitBox.Button(buttons, KitBox.Positive, "reallife_bld_button_extend", () =>
                    Confirm("reallife_bld_confirm_extend", "reallife_bld_confirm_extend_body", b.Name, 0L, () => Planned(Director.NewExtension(street, number, out string why), why,
                        "reallife_bld_answer_extension_planned"), false));
            }
            if (convert == null)
            {
                KitBox.Button(buttons, KitBox.Positive, "reallife_bld_button_convert", () =>
                    Confirm("reallife_bld_confirm_convert", "reallife_bld_confirm_convert_body", b.Name, 0L,
                        () => Planned(Director.NewConversion(street, number, out string why), why,
                        "reallife_bld_answer_conversion_planned"), false));
            }
            if (block == null)
            {
                KitBox.Button(buttons, KitBox.Negative, "reallife_bld_button_demolish", () =>
                    Confirm("reallife_bld_confirm_demolish", "reallife_bld_confirm_demolish_body", b.Name, 0L,
                        () => Planned(Director.NewDemolition(street, number, out string why), why,
                        "reallife_bld_answer_demolition_planned"), true));
            }
            box.Note(ConstructionText.T("reallife_bld_demolish_note"));
            box.Note(ConstructionText.T("reallife_bld_extend_note", "limit", Director.UptownStoreys().ToString()));
            ZoneNote(box, s.Lot);
        }

        // A project of redevelopment made: its page opened, and what to do next; else why it was not made.
        private string Planned(int made, string why, string next)
        {
            if (made <= 0)
            {
                return why;
            }
            Jump(ConstructionDirector.TabProjects, "prj:" + made);
            return next;
        }

        /// <summary>An extension's storeys on top, chosen before its plans are asked for: up to the building code's limit in force.</summary>
        private void StoreysSelector(KitBox box, ProjectFile p, bool asked)
        {
            int room = Director.ExtensionRoomOf(p);
            if (!asked && !p.PlansDone && room > 0)
            {
                int most = Math.Max(room, p.Added);
                box.Selector(most, BuildCatalogue.Clamp(p.Added - 1, 0, most - 1), i => ConstructionText.T("reallife_bld_sel_added", "storeys", (i + 1).ToString()),
                    i => Answer(Director.SetAdded(p, i + 1)));
            }
            else
            {
                box.Row("reallife_bld_row_added", ConstructionText.N(p.Added));
            }
            box.Note(ConstructionText.T("reallife_bld_extension_plans_note"));
        }

        /// <summary>
        /// The page of works that need their building empty, before they start (a demolition, a change of use): the notice to its
        /// tenants and business, the permission, and who does the works.
        /// </summary>
        private void WriteVacant(KitBox box, BuildState state, ProjectFile p)
        {
            bool down = p.Kind == ProjectKind.Demolition;
            if (!down)
            {
                WriteUseChoice(box, p);
            }
            box.RowPair("reallife_bld_row_area", ConstructionText.T("reallife_bld_value_area", "area", ConstructionText.N(p.Area)),
                "reallife_bld_row_storeys", ConstructionText.N(p.Storeys));
            if (down)
            {
                box.RowPair("reallife_bld_row_hours", ConstructionText.N(p.Hours), "reallife_bld_row_rubble", ConstructionText.N(RedevelopRules.RubbleLoads(p.Area)));
            }
            else
            {
                box.Row("reallife_bld_row_hours", ConstructionText.N(p.Hours));
            }
            box.Row("reallife_bld_row_estimate", ConstructionText.Money(p.Estimate));
            box.Row("reallife_bld_row_notice", NoticeWords(p), Emptied(p) ? CellTone.Green : CellTone.Plain);
            KitRow buttons = box.ButtonRow();
            if (p.Stage == ProjectStage.Design)
            {
                int days = down ? RedevelopRules.PermitDays(p.Area) : PlanningRules.WorkingDays(p.Area);
                box.Row(down ? "reallife_bld_row_permit_fee" : "reallife_bld_row_change_fee",
                    ConstructionText.T("reallife_bld_value_permit", "amount", ConstructionText.Money(Director.PlanningFee(p)), "days", days.ToString()));
                KitBox.Button(buttons, KitBox.Positive, down ? "reallife_bld_button_permit" : "reallife_bld_button_change_permit", () => Answer(Director.Apply(p)));
                box.Note(ConstructionText.T(down ? "reallife_bld_demolish_permit_note" : "reallife_bld_convert_permit_note"));
            }
            else
            {
                string block = Director.StartBlock(p);
                if (Director.State.Firm.Founded > 0)
                {
                    if (block == null)
                    {
                        KitBox.Button(buttons, KitBox.Positive, "reallife_bld_button_start", () => Answer(Director.StartBuilding(p)));
                    }
                    else
                    {
                        box.Line(Director.BlockWords(p, block), CellTone.Yellow);
                    }
                }
                RefitQuote q = Director.VacantQuote(p);
                box.Row(down ? "reallife_bld_row_demolition_quote" : "reallife_bld_row_conversion_quote", ConstructionText.T("reallife_bld_value_refit_quote", "contractor",
                    ConstructionText.T(BuildCatalogue.RivalKeys[q.Rival]), "amount", ConstructionText.Money(q.Price), "days", q.Days.ToString()));
                if (ConstructionDirector.Emptied(p))
                {
                    KitBox.Button(buttons, KitBox.Negative, down ? "reallife_bld_button_demolition_contractor" : "reallife_bld_button_conversion_contractor", () =>
                        Confirm(down ? "reallife_bld_confirm_demolition_contractor" : "reallife_bld_confirm_conversion_contractor",
                            down ? "reallife_bld_confirm_demolition_contractor_body" : "reallife_bld_confirm_conversion_contractor_body", Director.ProjectName(p), q.Price,
                            () => Director.ContractorVacant(p, false), false));
                }
                box.Note(ConstructionText.T(down ? "reallife_bld_demolish_ready_note" : "reallife_bld_convert_ready_note"));
            }
            KitBox.Button(box.ButtonRow(), KitBox.Negative, "reallife_bld_button_abandon", () =>
                Confirm("reallife_bld_confirm_abandon", "reallife_bld_confirm_abandon_body", Director.ProjectName(p), p.Spent, () => Director.Abandon(p), true));
            BackButton(box);
        }

        /// <summary>A site of the player's joined with the next along its block's side (bought first if it is a free space), or split back into its lots.</summary>
        private void JoinButtons(KitBox box, string firstId)
        {
            string join = Director.JoinBlock(firstId, out string nextId);
            string split = Director.SplitBlock(firstId);
            if (join != null && join != "reallife_bld_answer_join_buy_first" && join != "reallife_bld_answer_join_too_wide" && split != null)
            {
                return;   // nothing beside it to join, and one lot already
            }
            box.Section("reallife_bld_sec_join");
            KitRow buttons = box.ButtonRow();
            if (join == null)
            {
                KitBox.Button(buttons, KitBox.Positive, "reallife_bld_button_join", () => Answer(Director.Join(firstId)));
            }
            else if (join == "reallife_bld_answer_join_buy_first")
            {
                long price = Director.NextSpacePrice(firstId);
                KitBox.Button(buttons, KitBox.Positive, "reallife_bld_button_buy_join", () =>
                    Confirm("reallife_bld_confirm_buy_join", "reallife_bld_confirm_buy_join_body", Director.LotWords(nextId), price, () => Director.BuyAndJoin(firstId), false));
            }
            else if (join == "reallife_bld_answer_join_too_wide")
            {
                box.Line(ConstructionText.T(join), CellTone.Yellow);
            }
            if (split == null)
            {
                KitBox.Button(buttons, KitBox.Negative, "reallife_bld_button_split", () => Answer(Director.Split(firstId)));
            }
            box.Note(ConstructionText.T("reallife_bld_join_note"));
        }

        // A change of use's new use: chosen among those its structure takes before its permission is asked for, shown after.
        private void WriteUseChoice(KitBox box, ProjectFile p)
        {
            if (p.Stage != ProjectStage.Design)
            {
                box.Row("reallife_bld_row_new_use", ConstructionText.T(BuildCatalogue.UseKeys[(int)p.Use]));
                return;
            }
            Director.ConversionUsesOf(p, _uses);
            if (_uses.Count == 0)
            {
                box.Line(ConstructionText.T("reallife_bld_answer_conversion_none"), CellTone.Red);
                return;
            }
            int at = Math.Max(0, _uses.IndexOf(p.Use));
            box.Selector(_uses.Count, at, i => ConstructionText.T("reallife_bld_sel_new_use", "use", ConstructionText.T(BuildCatalogue.UseKeys[(int)_uses[i]])),
                i => Answer(Director.SetConversionUse(p, _uses[i])));
        }

        // The notice to a building's tenants and business in words: not given yet, running to its day, or done and what it cost.
        private static string NoticeWords(ProjectFile p)
        {
            if (p.BuyOut > 0L)
            {
                return ConstructionText.T("reallife_bld_notice_state_bought", "amount", ConstructionText.Money(p.BuyOut));
            }
            if (p.BuyOut < 0L)
            {
                return ConstructionText.T("reallife_bld_notice_state_empty");
            }
            return p.NoticeUntil > 0 ? ConstructionText.T("reallife_bld_notice_state_running", "day", ConstructionText.Day(p.NoticeUntil))
                : ConstructionText.T("reallife_bld_notice_state_none");
        }

        private static bool Emptied(ProjectFile p) => ConstructionDirector.Emptied(p);
    }
}

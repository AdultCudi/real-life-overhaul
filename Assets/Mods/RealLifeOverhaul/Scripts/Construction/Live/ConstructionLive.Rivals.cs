using System;
using System.Collections.Generic;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Ui;
using UI.Notification;

namespace RealLifeOverhaul.Construction
{
    /// <summary>
    /// The Rivals tab: the city's other builders, what they are known for, their standing, what they have won and built in
    /// this save, and their office in Uptown (a business of the construction company's type on the map's filter and in
    /// BizMan), which a press makes the game's destination.
    /// </summary>
    public sealed partial class ConstructionLive
    {
        partial void WriteRivals(KitBox box, BuildState state, ref string selected)
        {
            int picked = -1;
            for (int r = 0; r < BuildCatalogue.RivalCount; r++)
            {
                RivalFile rival = state.Rivals[r];
                TableRow row = Pick("rival:" + r, ref selected);
                row.Set(0, RivalTagged(r));
                row.Set(1, ConstructionText.T(BuildCatalogue.SpecialityKeys[(int)BuildCatalogue.RivalSpeciality[r]]));
                row.Set(2, ConstructionText.N(rival.Reputation), rival.Reputation);
                row.Set(3, ConstructionText.N(rival.Won), rival.Won);
                row.Set(4, ConstructionText.N(rival.Built), rival.Built);
                row.Set(5, ConstructionText.T("reallife_ui_cons_floors_n", "count", LevelRules.FloorsOf(Director.RivalLevel(r)).ToString()), Director.RivalLevel(r));
                int jobs = Math.Max(rival.Jobs, Director.HiredBy(r));
                row.Set(6, jobs > 0 ? ConstructionText.N(jobs) : string.Empty, jobs);
                long worth = Director.RivalWorth(r);
                row.Set(7, ConstructionText.Money(worth), worth);
                picked = row.Id == selected ? r : picked;
            }
            if (state.Firm.Founded > 0)
            {
                TableRow own = Row("rival:you");
                own.Pinned = true;
                own.Set(0, ConstructionText.T("reallife_bld_rival_you"));
                own.Set(1, ConstructionText.T(BuildCatalogue.SpecialityKeys[(int)state.Firm.Speciality]));
                own.Set(2, ConstructionText.N(state.Firm.Reputation), state.Firm.Reputation, CellTone.Green);
                own.Set(3, ConstructionText.N(state.Firm.TendersWon), state.Firm.TendersWon);
                own.Set(4, ConstructionText.N(state.Firm.Finished), state.Firm.Finished);
                own.Set(5, ConstructionText.T("reallife_ui_cons_floors_n", "count", Director.FloorsLicensed.ToString()), state.Firm.Level);
                long mine = Director.Worth();
                own.Set(7, ConstructionText.Money(mine), mine);
            }
            if (picked < 0)
            {
                box.Title(ConstructionText.T("reallife_bld_tab_rivals"));
                box.Note(ConstructionText.T("reallife_bld_rivals_pick"));
                string talks = Director.TalksShown() ? Director.TalkWords() : string.Empty;
                if (talks.Length > 0)
                {
                    box.Line(talks, CellTone.Yellow);   // two builders in talks: the player may buy the target first
                }
                Guide(box);
                return;
            }
            WriteRival(box, state, picked);
        }

        private void WriteRival(KitBox box, BuildState state, int r)
        {
            RivalFile rival = state.Rivals[r];
            box.Title(RivalName(r));
            if (Settings.ConstructionAbsorb && Director.TalksShown() && Director.TalkNow(out _, out _, out _))
            {
                // The table's first builder stands beside it when none is picked, so the "pick a builder" page is never seen: every page says the talks.
                box.Line(Director.TalkWords(), CellTone.Yellow);   // in talks to be bought, or to buy: the player has the days of the talks to buy the target first
            }
            box.Subtitle(ConstructionText.T("reallife_bld_rival_known", "speciality", ConstructionText.T(BuildCatalogue.SpecialityKeys[(int)BuildCatalogue.RivalSpeciality[r]])));
            box.Meter("reallife_bld_row_reputation", rival.Reputation / 100f, rival.Reputation.ToString(), CellTone.Plain);
            box.RowPair("reallife_bld_row_crews_all", ConstructionText.N(BuildCatalogue.RivalCrews[r]), "reallife_bld_row_margin",
                ConstructionText.Share(BuildCatalogue.RivalMarginPermille[r]));
            box.RowPair("reallife_bld_row_tenders_won", ConstructionText.N(rival.Won), "reallife_bld_row_built", ConstructionText.N(rival.Built));
            int going = 0;
            for (int i = 0; i < state.Developments.Count; i++)
            {
                DevFile dev = state.Developments[i];
                if (dev.SiteId > 0 && !dev.Handed && !dev.Public && Director.Lot(dev.Lot, out LotView lot))
                {
                    going += DevelopmentRules.Rival(lot.Id, DevelopmentRules.Use(lot.Id, lot.Class)) == r ? 1 : 0;
                }
            }
            box.RowPair("reallife_bld_row_going_up", ConstructionText.N(going), "reallife_bld_row_for_you", ConstructionText.N(Math.Max(rival.Jobs, Director.HiredBy(r))));
            box.Row("reallife_ui_cons_row_licensed", ConstructionText.T("reallife_ui_cons_floors_n", "count", LevelRules.FloorsOf(Director.RivalLevel(r)).ToString()));
            box.RowPair("reallife_ui_cons_row_worth", ConstructionText.Money(Director.RivalWorth(r)), "reallife_ui_cons_row_land_cash", ConstructionText.Money(Director.RivalCash(r)));
            box.RowPair("reallife_ui_cons_row_made", ConstructionText.Money(rival.Gained), "reallife_ui_cons_row_variances",
                ConstructionText.T("reallife_ui_cons_variances_of", "granted", rival.VarianceGranted.ToString(), "asked", rival.VarianceAsked.ToString()));
            string office = ConstructionBridges.RivalOffice != null ? ConstructionBridges.RivalOffice(r) : null;
            box.Row("reallife_bld_row_office", office ?? ConstructionText.T("reallife_bld_rival_office_none"));
            WriteAbsorb(box, r);
            int against = 0;
            for (int i = 0; i < state.Tenders.Count; i++)
            {
                TenderFile t = state.Tenders[i];
                against += t.BidPermille > 0 && t.State != TenderState.Open && t.Winner == r ? 1 : 0;
            }
            if (against > 0)
            {
                box.Line(ConstructionText.T("reallife_bld_rival_beat_you", "count", against.ToString()), CellTone.Yellow);
            }
            WriteCityRedevs(box, state, r);   // ConstructionApp.Redevelop.cs
            box.Note(ConstructionText.T("reallife_bld_rival_note"));
            if (Director.Owner(r) == AbsorbRules.Free)
            {
                box.Note(ConstructionText.T("reallife_bld_rival_hire_note"));
            }
            if (office != null)
            {
                KitBox.Button(box.ButtonRow(), KitBox.Positive, "reallife_bld_rival_office_go", () => GoToOffice(r, office));
            }
            BackButton(box);
        }

        // A builder's name with who owns it after, for its row.
        private string RivalTagged(int r)
        {
            string tag = Director.OwnerTag(r);
            return tag.Length == 0 ? RivalName(r) : RivalName(r) + " (" + tag + ")";
        }

        // What buying a builder means: its price, keep and sites, why not now, and where to sign (its front desk); for a firm of the player's, its keep and sites.
        private void WriteAbsorb(KitBox box, int r)
        {
            if (!Settings.ConstructionAbsorb)
            {
                return;
            }
            int owner = Director.Owner(r);
            string tag = Director.OwnerTag(r);
            if (tag.Length > 0)
            {
                box.Line(tag, owner == AbsorbRules.Player ? CellTone.Green : CellTone.Plain);
            }
            if (!Director.AbsorbQuote(r, out long price, out long keep))
            {
                return;
            }
            if (owner == AbsorbRules.Free)
            {
                box.RowPair("reallife_bld_row_absorb_price", ConstructionText.Money(price), "reallife_bld_row_absorb_keep", ConstructionText.Money(keep));
                box.Row("reallife_bld_row_absorb_sites", ConstructionText.N(ConstructionDirector.FirmSites(r)));
                string block = Director.AbsorbBlock(r);
                string comes = Director.AbsorbComes(r);
                if (comes.Length > 0)
                {
                    // it owns others: they come with it, in the price and the keep
                    box.Line(ConstructionText.T("reallife_bld_absorb_with", "builder", RivalName(r), "others", comes), CellTone.Yellow);
                }
                box.Note(ConstructionText.T("reallife_bld_absorb_note"));
                if (block != null)
                {
                    box.Line(ConstructionText.T(block), CellTone.Yellow);
                }
            }
            else if (owner == AbsorbRules.Player)
            {
                box.RowPair("reallife_bld_row_absorb_keep", ConstructionText.Money(keep), "reallife_bld_row_absorb_sites", ConstructionText.N(ConstructionDirector.FirmSites(r)));
                box.Note(ConstructionText.T("reallife_bld_firm_note"));
            }
        }

        // The game's own destination at the rival's office, said in a notice of the game's.
        private void GoToOffice(int r, string office)
        {
            Func<int, bool> go = ConstructionBridges.RivalOfficeGo;
            if (go != null && go(r))
            {
                Notifications.Show(NotificationType.Info, "reallife_bld_rival_office_set", new Dictionary<string, string> { { "rival", RivalName(r) }, { "address", office } }, 6f);
            }
            Refresh();
        }
    }
}

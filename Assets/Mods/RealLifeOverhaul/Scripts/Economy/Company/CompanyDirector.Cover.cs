using System.Collections.Generic;
using UI.Notification;

namespace RealLifeOverhaul.Economy
{
    /// <summary>The insurance part: daily premiums, and claims paid some days after they are put in.</summary>
    public sealed partial class CompanyDirector
    {
        partial void CoverDay(int day)
        {
            int yesterday = day - 1, term = CompanyCatalogue.TermDays(CompanyGame.DaysPerYear);
            for (int i = 0; i < _shops.Count; i++)
            {
                CompanyShop shop = _shops[i];
                for (int k = 0; k < shop.File.Cover.Length; k++)
                {
                    Policy p = shop.File.Cover[k];
                    if (!p.Active)
                    {
                        continue;
                    }
                    if (p.From <= yesterday)
                    {
                        bool taken = Cost(p.Premium, CompanyGame.PremiumKey, shop, shop.Name, CostKind.Premiums, yesterday,
                            CompanyText.Cover(k) + " cover with insurer " + p.Insurer + " for day " + yesterday + ", fixed for the term to day " + p.Until);
                        if (CoverRules.Charged(p, taken))
                        {
                            Tell(NotificationType.Warning, "reallife_co_note_cover_lapsed", CoverData(shop, k, 0, 0), TabCover, "pol:" + shop.File.Place + ":" + k);
                            continue;
                        }
                    }
                    if (CoverRules.TermOver(p, day))
                    {
                        int insurer = p.Insurer, claims = p.Claims, before = p.Premium;
                        int cut = CompanyBridges.CoverCutAt(shop.File.Place);
                        bool renewed = CoverRules.Renew(p, k, shop.Average, shop.Income, _index, day, term, Certified(shop, day), cut);
                        if (renewed && cut > 0)
                        {
                            CompanyBridges.GroupSavedAt(3, (long)(CoverRules.Premium(k, insurer, shop.Average, shop.Income, claims, _index, Certified(shop, day)) - p.Premium) * term);
                        }
                        Tell(renewed ? NotificationType.Info : NotificationType.Warning, renewed ? "reallife_co_note_cover_renewed" : "reallife_co_note_cover_declined",
                            CoverData(shop, k, insurer, p.Premium), TabCover, "pol:" + shop.File.Place + ":" + k);
                        if (Verbose)
                        {
                            Logger?.Info("Company check (cover, " + shop.Name + ", " + CompanyText.Cover(k) + "): the term ended with " + claims + " claim(s); insurer "
                                         + insurer + " stands " + (CompanyCatalogue.InsurerClaimsMost[insurer] - 1) + " in a term: "
                                         + (renewed ? "renewed to day " + p.Until + ", premium " + before + " to " + p.Premium + " a day (an average day's takings "
                                                      + shop.Average + ", district income " + shop.Income + ", prices " + _index + ")"
                                             : "declined, the policy has ended") + ": PASS");
                        }
                    }
                }
            }
            for (int i = 0; i < _state.Claims.Count; i++)
            {
                Claim c = _state.Claims[i];
                if (CoverRules.Day(c, day))
                {
                    Pay(c.Payout, CompanyGame.ClaimKey, ShopAt(c.Place), c.Name, null,
                        "claim " + c.Id + " for a loss of " + c.Loss + " on day " + c.Day + ", less an excess of " + c.Excess + ", paid by insurer " + c.Insurer);
                    Tell(NotificationType.Success, "reallife_co_note_claim_paid", new Dictionary<string, string>
                    {
                        { "business", c.Name }, { "insurer", CompanyText.Insurer(c.Insurer) }, { "amount", CompanyText.Money(c.Payout) }
                    }, TabCover, "claim:" + c.Id);
                }
            }
        }

        private static Dictionary<string, string> CoverData(CompanyShop shop, int kind, int insurer, int premium)
        {
            return new Dictionary<string, string>
            {
                { "business", shop.Name }, { "cover", CompanyText.Cover(kind) }, { "insurer", CompanyText.Insurer(insurer) }, { "premium", CompanyText.Money(premium) }
            };
        }

        /// <summary>Another feature's loss at a business: a claim opens where a policy covers it today.</summary>
        public void Loss(BuildingRegistration reg, CoverKind kind, int amount)
        {
            if (!On(CompanyPart.Cover) || reg == null || amount <= 0 || Save == null)
            {
                return;
            }
            try
            {
                CompanyShop shop = _regs.First(_shops, reg, _read) ?? ShopAt(CompanyGame.Place(reg));
                if (shop == null)
                {
                    return;   // not a business that takes money: nothing to insure
                }
                Policy p = shop.File.Cover[(int)kind];
                bool uncertified = kind == CoverKind.Fire && LicenceRules.Needed(shop.Needs, (int)LicenceKind.FireSafety) && On(CompanyPart.Licences)
                                   && !LicenceRules.Valid(shop.File.Permits[(int)LicenceKind.FireSafety], Save.Day);
                Claim claim = CoverRules.Open(_state, p, shop.File.Place, shop.Name, (int)kind, amount, Save.Day, uncertified);
                if (Verbose)
                {
                    Logger?.Info("Company check (cover, a loss at " + shop.Name + "): " + kind + ", " + amount + "; "
                                 + (claim != null ? "covered by insurer " + claim.Insurer + ", excess " + claim.Excess + ", pays " + claim.Payout
                                                    + (uncertified ? " (half: the fire safety certificate the business needs had run out)" : string.Empty)
                                                    + " if it is put in by day " + (claim.Day + CompanyCatalogue.ClaimWindowDays)
                                     : p.Active ? "the policy pays nothing for a loss of that size" : "no policy: the loss is the player's in full") + ": PASS");
                }
                if (claim == null)
                {
                    return;
                }
                if (!Manages(shop.File.Place, ManagerTask.Claims))   // its manager looks at it at their hour
                {
                    Tell(NotificationType.Info, "reallife_co_note_claim_open", new Dictionary<string, string>
                    {
                        { "business", shop.Name }, { "cover", CompanyText.Cover((int)kind) }, { "amount", CompanyText.Money(claim.Payout) },
                        { "day", (claim.Day + CompanyCatalogue.ClaimWindowDays).ToString() }
                    }, TabCover, "claim:" + claim.Id);
                }
                Changed();
            }
            catch (System.Exception e)
            {
                PartFault(CompanyPart.Cover, "a loss", e);
            }
        }

        /// <summary>
        /// A police report on a break-in was handed over at a front desk: the insurer takes its number, and the newest theft claim
        /// still to be paid within <paramref name="days"/> days pays in full, the excess too. True if a claim changed.
        /// </summary>
        public bool PoliceReport(int days)
        {
            if (!On(CompanyPart.Cover) || Save == null)
            {
                return false;
            }
            try
            {
                Claim c = CoverRules.NewestTheft(_state.Claims, Save.Day, days);
                if (!CoverRules.Reported(c))
                {
                    return false;
                }
                Logger?.Info("Company: claim " + c.Id + " (" + CompanyText.Cover(c.Kind) + " at " + c.Name + ") has a police report: the excess is waived, it pays " + c.Payout + ".");
                Tell(NotificationType.Success, "reallife_co_note_claim_reported", new Dictionary<string, string>
                {
                    { "insurer", CompanyText.Insurer(c.Insurer) }, { "business", c.Name }, { "amount", CompanyText.Money(c.Payout) }
                }, TabCover, "claim:" + c.Id);
                Changed();
                return true;
            }
            catch (System.Exception e)
            {
                PartFault(CompanyPart.Cover, "a police report", e);
                return false;
            }
        }

        /// <summary>What an insurer would charge a day for a kind of cover today, the last term's claims here counted.</summary>
        public int Quote(CompanyShop shop, int kind, int insurer)
        {
            return CoverRules.Premium(kind, insurer, shop.Average, shop.Income, CoverRules.Carried(shop.File.Cover[kind]), _index, Certified(shop, Today), CompanyBridges.CoverCutAt(shop.File.Place));
        }

        /// <summary>Whether the business holds a fire safety certificate in force, which takes a share off its fire premium when a policy is bought or renewed.</summary>
        internal bool Certified(CompanyShop shop, int day)
        {
            return On(CompanyPart.Licences) && shop != null && LicenceRules.Valid(shop.File.Permits[(int)LicenceKind.FireSafety], day);
        }

        public void BuyCover(string place, int kind, int insurer)
        {
            CompanyShop shop = On(CompanyPart.Cover) ? ShopAt(place) : null;
            if (shop == null || kind < 0 || kind >= CompanyCatalogue.CoverKinds || insurer < 0 || insurer >= CompanyCatalogue.Insurers)
            {
                return;
            }
            Policy p = shop.File.Cover[kind];
            if (p.Active || !CoverRules.WillWrite(p, insurer))
            {
                return;
            }
            int premium = Quote(shop, kind, insurer), carried = CoverRules.Carried(p);
            int termDays = CompanyCatalogue.TermDays(CompanyGame.DaysPerYear);
            CoverRules.Buy(p, insurer, premium, Save.Day, termDays);
            if (CompanyBridges.CoverCutAt(shop.File.Place) > 0)
            {
                CompanyBridges.GroupSavedAt(3, (long)(CoverRules.Premium(kind, insurer, shop.Average, shop.Income, carried, _index, Certified(shop, Today)) - premium) * termDays);
            }
            Logger?.Info("Company: " + CompanyText.Cover(kind) + " cover bought for " + shop.Name + " from insurer " + insurer + ": " + premium
                         + " a day (an average day's takings " + shop.Average + ", district income " + shop.Income + ", prices " + _index + ", " + carried
                         + " claim(s) of the last term here), to day " + p.Until + ".");
            Notify(NotificationType.Success, "reallife_co_note_cover_bought", CoverData(shop, kind, insurer, premium), 8f);
            Changed();
        }

        public void CancelCover(string place, int kind)
        {
            CompanyShop shop = On(CompanyPart.Cover) ? ShopAt(place) : null;
            if (shop == null || kind < 0 || kind >= CompanyCatalogue.CoverKinds || !shop.File.Cover[kind].Active)
            {
                return;
            }
            CoverRules.End(shop.File.Cover[kind]);
            Logger?.Info("Company: " + CompanyText.Cover(kind) + " cover at " + shop.Name + " cancelled by the player.");
            Changed();
        }

        public void FileClaim(int id)
        {
            Claim c = On(CompanyPart.Cover) ? _state.ClaimOf(id) : null;
            if (c == null || c.Stage != ClaimStage.Open)
            {
                return;
            }
            ShopFile file = _state.Shop(c.Place);
            CoverRules.File(c, file != null ? file.Cover[c.Kind] : null, Save.Day);
            Logger?.Info("Company: claim " + c.Id + " (" + CompanyText.Cover(c.Kind) + " at " + c.Name + ", loss " + c.Loss + ") put in: " + c.Payout
                         + " is paid on day " + c.PayDay + ".");
            Notify(NotificationType.Success, "reallife_co_note_claim_filed", new Dictionary<string, string>
            {
                { "insurer", CompanyText.Insurer(c.Insurer) }, { "amount", CompanyText.Money(c.Payout) }, { "day", c.PayDay.ToString() }
            }, 8f);
            Changed();
        }

        partial void CoverAlerts(int day)
        {
            int premiums = 0;
            for (int i = 0; i < _shops.Count; i++)
            {
                for (int k = 0; k < _shops[i].File.Cover.Length; k++)
                {
                    premiums += _shops[i].File.Cover[k].Active ? _shops[i].File.Cover[k].Premium : 0;
                }
            }
            if (premiums > 0)
            {
                Alert(2, 0, day + 1, CompanyText.T("reallife_co_plan_premium_title"), CompanyText.T("reallife_co_plan_premium_what"),
                    CompanyText.T("reallife_planner_costs", "amount", CompanyText.Money(premiums)),
                    CompanyText.T("reallife_co_plan_premium_missed", "days", CompanyCatalogue.PremiumMissedMost.ToString()));
            }
            for (int i = 0; i < _state.Claims.Count; i++)
            {
                Claim c = _state.Claims[i];
                if (c.Stage == ClaimStage.Open)
                {
                    Alert(11, c.Id, c.Day + CompanyCatalogue.ClaimWindowDays, CompanyText.T("reallife_co_plan_claim_title", "business", c.Name),
                        CompanyText.T("reallife_co_plan_claim_what", "cover", CompanyText.Cover(c.Kind)),
                        CompanyText.T("reallife_planner_pays", "amount", CompanyText.Money(c.Payout)), CompanyText.T("reallife_co_plan_claim_missed"));
                }
                else if (c.Stage == ClaimStage.Filed && c.PayDay == day + 1)
                {
                    Alert(5, c.Id, c.PayDay, CompanyText.T("reallife_co_plan_paid_title", "business", c.Name),
                        CompanyText.T("reallife_co_plan_paid_what", "insurer", CompanyText.Insurer(c.Insurer)),
                        CompanyText.T("reallife_planner_pays", "amount", CompanyText.Money(c.Payout)), null);
                }
            }
        }
    }
}

using System;

namespace RealLifeOverhaul.Tech
{
    public static partial class RivalryRules
    {
        // ---------------------------------------------------------------- the city's allies (partnerships, the plan's section 4.3)

        /// <summary>The days an ally lasts: its billing months, the one clock.</summary>
        public static int AllyDays => RivalryCatalogue.AllyMonths * CalendarRules.BillingMonthDays;

        /// <summary>
        /// Whether a listed company has room for another deal: the player's partnerships and the city's allies it takes part in, together, against its slots. A company that is not one
        /// that puts a team on products has none.
        /// </summary>
        public static bool Free(RivalryWorld w, int company)
        {
            return PartnerRules.Partners(company) && w.PartnerDeals(PartnerKind.Company, company) + w.Rec.AlliesOf(company) < PartnerCatalogue.SlotsCompany;
        }

        /// <summary>
        /// A day of the city's allies, after the listed companies' own moves and before hiring: allies whose term has come, whose startup is gone or has been bought by another end (the end of
        /// a backing may be the backer buying the startup, as the sector's own buys are priced), then at most one new ally a day, a listed company backing a funded startup or two listed
        /// companies building together. Seeded, on streams of their own, on the host or a lone player only, and never reading or changing a record of the player's: the world holds the
        /// player's partnerships as figures only. Nothing runs while partnerships are off. COST: a pass over at most three allies, the rival products and the pairs of six companies.
        /// </summary>
        private static void Allies(RivalryWorld w, int day)
        {
            if (!w.AlliesOn)
            {
                return;
            }
            AlliesEnd(w, day);
            if (w.Rec.Allies.Count >= RivalryCatalogue.AlliesMost)
            {
                return;
            }
            if (!BackingStarts(w, day))
            {
                AllianceStarts(w, day);
            }
        }

        private static void AlliesEnd(RivalryWorld w, int day)
        {
            for (int i = w.Rec.Allies.Count - 1; i >= 0; i--)
            {
                RivalryAlly a = w.Rec.Allies[i];
                if (a.Kind == RivalryCatalogue.AllyAlliance)
                {
                    if (day >= a.End)
                    {
                        w.Rec.Allies.RemoveAt(i);
                    }
                    continue;
                }
                RivalProduct r = w.Sector.StartupProduct(a.Startup);
                Startup s = w.Venture != null ? w.Venture.StartupOf(a.Startup) : null;
                bool gone = r == null || s == null || !s.Alive || Kept(w.Rec, r);
                bool held = !gone && RivalryBridges.HeldNow(a.Startup);   // a startup the player holds outright is not sold behind their back: the backing ends with no sale
                if (!gone && !held && day < a.End)
                {
                    continue;
                }
                w.Rec.Allies.RemoveAt(i);
                if (!gone && !held && s.Stage >= (int)RoundStage.Seed && TechRandom.Mille(w.Seed, a.Id, day, RivalryCatalogue.AllyEndRoll) < RivalryCatalogue.AllyBuy)
                {
                    VentureRules.Sell(w.Venture, s, SalePrice(w, s, day), VentureRules.NoteAcquired, w.Sales);
                    Back(w, r, day, a.Company, true);   // the waterfall pays everyone, the player's own lines in it as for any sale
                }
            }
        }

        // A listed company that sells where a funded startup does backs it: the startup's own money and team are the sector's, the backer's reach and people are added (Prepare).
        private static bool BackingStarts(RivalryWorld w, int day, bool force = false)
        {
            for (int i = 0; i < w.Sector.Rivals.Count; i++)
            {
                RivalProduct r = w.Sector.Rivals[i];
                if (!r.Startups || r.Startup <= 0 || Kept(w.Rec, r) || RivalryBridges.HeldNow(r.Startup) || w.Rec.AllyBacking(r.Startup) != null || w.PartnerDeals(PartnerKind.Startup, r.Startup) > 0)
                {
                    continue;
                }
                Startup s = w.Venture != null ? w.Venture.StartupOf(r.Startup) : null;
                if (s == null || !s.Alive || s.Stage < (int)RoundStage.Seed || VentureRules.Runway(s.Cash, s.Burn, s.Mrr) < RivalryCatalogue.FundedRunway
                    || (!force && TechRandom.Mille(w.Seed, s.Id, day, RivalryCatalogue.AllyBackRoll) >= RivalryCatalogue.AllyChance))
                {
                    continue;
                }
                int company = Buyer(w, r.Market, day, s.Id);
                if (company < 0 || !Free(w, company))
                {
                    continue;
                }
                var a = new RivalryAlly { Id = w.Rec.NextAlly++, Kind = RivalryCatalogue.AllyBacking, Company = company, Startup = s.Id, Start = day, End = day + AllyDays };
                w.Rec.Allies.Add(a);
                int niche = NicheOf(w, r, w.Rec.RecOf(r.Id));
                var x = new RivalryReaction
                {
                    Day = day, Kind = ReactKind.Partnered, Rival = r.Id, Name = r.Name ?? string.Empty, Place = PlaceIn(w, niche), Niche = niche, Amount = RivalryCatalogue.AllyBacking,
                    Other = HiringCatalogue.RivalFirms[company]
                };
                Tell(w, x);
                return true;
            }
            return false;
        }

        // Two listed companies that each have room build together, unless either already has a deal of the player's in a market they both sell in.
        private static bool AllianceStarts(RivalryWorld w, int day, bool force = false)
        {
            int n = Math.Min(SectorCatalogue.CompanyTeam.Length, HiringCatalogue.RivalFirms.Length);
            for (int a = 0; a < n; a++)
            {
                for (int b = a + 1; b < n; b++)
                {
                    if (!Free(w, a) || !Free(w, b) || Allied(w.Rec, a, b))
                    {
                        continue;
                    }
                    int both = SectorCatalogue.CompanyMarkets[a] & SectorCatalogue.CompanyMarkets[b];
                    if ((w.PartnerMarkets(a) & both) != 0 || (w.PartnerMarkets(b) & both) != 0
                        || (!force && TechRandom.Mille(w.Seed, a * 32 + b, day, RivalryCatalogue.AllyPairRoll) >= RivalryCatalogue.AllyChance))
                    {
                        continue;
                    }
                    w.Rec.Allies.Add(new RivalryAlly
                    {
                        Id = w.Rec.NextAlly++, Kind = RivalryCatalogue.AllyAlliance, Company = a, Other = b, Start = day, End = day + AllyDays
                    });
                    Tell(w, new RivalryReaction
                    {
                        Day = day, Kind = ReactKind.Partnered, Name = HiringCatalogue.RivalFirms[a], Niche = -1, Amount = RivalryCatalogue.AllyAlliance, Other = HiringCatalogue.RivalFirms[b]
                    });
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Starts one ally now, as the daily roll would but with the roll skipped (Options, Tests): a backing of a funded startup if one qualifies, else an alliance of two companies with room.
        /// Told as any is. False when nothing qualifies or the city has its most already.
        /// </summary>
        public static bool AllyNow(RivalryWorld w, int day)
        {
            if (!w.AlliesOn || w.Rec.Allies.Count >= RivalryCatalogue.AlliesMost)
            {
                return false;
            }
            return BackingStarts(w, day, true) || AllianceStarts(w, day, true);
        }

        /// <summary>True when two listed companies are allies already.</summary>
        public static bool Allied(RivalryFile f, int a, int b)
        {
            for (int i = 0; i < f.Allies.Count; i++)
            {
                RivalryAlly x = f.Allies[i];
                if (x.Kind == RivalryCatalogue.AllyAlliance && ((x.Company == a && x.Other == b) || (x.Company == b && x.Other == a)))
                {
                    return true;
                }
            }
            return false;
        }

        // Told always; kept for the firm's page when it is against one of the player's firms.
        private static void Tell(RivalryWorld w, RivalryReaction x)
        {
            w.Told.Add(x);
            if (x.Place.Length > 0)
            {
                w.Rec.Say(x);
            }
        }

        /// <summary>
        /// What the city's allies add to a rival product today, set with the other pushes and never saved: a backed startup gets part of its backer's reach and team, a company in an alliance
        /// gets part of the other's team spread over its products. Always under what a buy adds (<see cref="RivalryCatalogue.BackMarketing"/>, <see cref="RivalryCatalogue.BackPoints"/>).
        /// </summary>
        private static void AllyPush(RivalryWorld w, RivalProduct r)
        {
            if (!w.AlliesOn)
            {
                return;
            }
            for (int i = 0; i < w.Rec.Allies.Count; i++)
            {
                RivalryAlly a = w.Rec.Allies[i];
                if (a.Kind == RivalryCatalogue.AllyBacking)
                {
                    if (r.Startups && r.Startup == a.Startup && a.Company >= 0 && a.Company < SectorCatalogue.CompanyTeam.Length)
                    {
                        r.PushMarketing += SectorCatalogue.CompanyMarketing[a.Company] * RivalryCatalogue.AllyBackMarketing / 1000;
                        r.PushPoints += SectorCatalogue.CompanyTeam[a.Company] * RivalryCatalogue.AllyBackPoints / 1000;
                    }
                    continue;
                }
                int other = r.Startups ? -1 : r.Company == a.Company ? a.Other : r.Company == a.Other ? a.Company : -1;
                if (other >= 0 && other < SectorCatalogue.CompanyTeam.Length)
                {
                    r.PushPoints += SectorCatalogue.CompanyTeam[other] * RivalryCatalogue.AllyAlliancePoints / 1000 / Math.Max(1, ProductsOf(w.Sector, r.Company));
                }
            }
        }

        // The rival products a company sells, as SectorRules.RivalPoints counts them.
        private static int ProductsOf(SectorFile f, int company)
        {
            int n = 0;
            for (int i = 0; i < f.Rivals.Count; i++)
            {
                n += f.Rivals[i].Company == company ? 1 : 0;
            }
            return n;
        }
    }
}

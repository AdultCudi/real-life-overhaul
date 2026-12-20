using System;

namespace RealLifeOverhaul.Tech
{
    /// <summary>The four terms of a partnership as the desk's choices (each a place in its step), and the odds of a partner saying yes to them.</summary>
    public struct PartnerTerms
    {
        public int Help, Brings, Costs, Term;

        public static PartnerTerms Default => new PartnerTerms
        {
            Help = PartnerCatalogue.DefaultHelp, Brings = PartnerCatalogue.DefaultBrings, Costs = PartnerCatalogue.DefaultCosts, Term = PartnerCatalogue.DefaultTerm
        };
    }

    /// <summary>What one day of a partnership came to in money, cents at the start's prices: Share = Repaid + Paid always.</summary>
    public struct PartnerDay
    {
        public long Share;       // the partner's share of the takings
        public long Repaid;      // ...of which went to earn back the advance (never paid out)
        public long Paid;        // ...of which is paid to the partner, a cost at the firm
        public long Carried;     // the product's costs the partner carried, money in at the firm
    }

    /// <summary>
    /// A partner as the pages of a product or a game reckon with it. The points it puts in go by the firm's own that reach the work (<see cref="PartnerRules.Points"/>), so a plan with more of
    /// the firm's own has more of the partner's too, up to its cap. No partner by default.
    /// </summary>
    public struct PartnerHand
    {
        public int Cap;          // the most points a day it puts in; 0: no partner
        public int Help;         // the help agreed
        public int Lift;         // what a point put into a game is worth in its build (the pace, the day's boost), thousandths; 0: a point

        /// <summary>The partner's points a day beside so many of the firm's own, both as the work counts them.</summary>
        public long Beside(long own)
        {
            long one = Lift > 0 ? Lift : 1000;
            return Cap <= 0 ? 0 : PartnerRules.Points(Cap, (int)Math.Min(int.MaxValue, Math.Max(0L, own) * 1000 / one), Help) * one / 1000;
        }
    }

    /// <summary>
    /// The rules of partnerships between a tech firm's product and a listed company or a startup (the plan's section 4.1): how many points a partner puts on a product, the ledger of
    /// effort and the share of the takings it earns, who carries the costs, what the advance is and how it is earned back, the fee, the partner's yes, and how a deal ends. Whole
    /// numbers and seeded rolls only, so every machine decides the same. COST: arithmetic once a product's day; nothing per frame. Game-free: EconomyCheck's PartnerChecks hold it.
    /// </summary>
    public static partial class PartnerRules
    {
        private static readonly long Point = StudioCatalogue.PointCents;
        private const long MonthMost = 1000000000000000L;   // a month's takings that is read as no more than this (cents), so the sums below never overflow

        // ---------------------------------------------------------------- who, and how much they can put in

        /// <summary>A listed company that can partner: one that puts a team on products (its team in the shared markets above nothing).</summary>
        public static bool Partners(int company) => company >= 0 && company < SectorCatalogue.CompanyTeam.Length && SectorCatalogue.CompanyTeam[company] > 0;

        /// <summary>The most points a day a partner can put on one product: a listed company's project team, a startup's whole team.</summary>
        public static int Cap(int kind, int who, int stage)
        {
            if (kind == PartnerKind.Startup)
            {
                int rounds = Math.Max(0, Math.Min(PartnerCatalogue.StartupStageMost, stage));
                return (SectorCatalogue.StartupTeamSeed + SectorCatalogue.StartupTeamPerStage * rounds) * PartnerCatalogue.StartupCapTimes / 1000;
            }
            if (who == PartnerCatalogue.StudioCompany)
            {
                return PartnerCatalogue.StudioTeam * PartnerCatalogue.CapTimes / 1000;   // the game studio that partners with games only
            }
            return Partners(who) ? SectorCatalogue.CompanyTeam[who] * PartnerCatalogue.CapTimes / 1000 : 0;
        }

        /// <summary>The partner a game can have: the one game studio of the city's companies, asked for its people alone.</summary>
        public static bool GamePartner(int kind, int who) => kind == PartnerKind.Company && who == PartnerCatalogue.StudioCompany;

        /// <summary>True when the partner sells in the market: a listed company by the markets it sells in, a startup by the market of its own product.</summary>
        public static bool SellsIn(int kind, int who, int market, int startupMarket)
        {
            if (market < 0)
            {
                return false;
            }
            if (kind == PartnerKind.Startup)
            {
                return startupMarket == market;
            }
            return who >= 0 && who < SectorCatalogue.CompanyMarkets.Length && (SectorCatalogue.CompanyMarkets[who] & (1 << market)) != 0;
        }

        /// <summary>The work points a day the partner puts on the product: the firm's own points (at least the floor) times the help, never above the partner's cap.</summary>
        public static int Points(int cap, int own, int help)
        {
            if (cap <= 0)
            {
                return 0;
            }
            long asked = (long)Math.Max(own, PartnerCatalogue.SoloFloor) * PartnerCatalogue.HelpMille[Clamp(help)] / 1000;
            return (int)Math.Min(cap, asked);
        }

        // ---------------------------------------------------------------- the ledger

        /// <summary>The days a term runs: its billing months, the one clock.</summary>
        public static int TermDays(int term) => PartnerCatalogue.TermMonths[Clamp(term)] * CalendarRules.BillingMonthDays;

        /// <summary>The work already built into a product, thousandths of a point: its features' cost and the progress on the next.
        /// A partner joining a finished product starts with a small share.</summary>
        public static long HeadOf(int features, int progress)
        {
            long points = Math.Max(0, progress);
            for (int i = 0; i < Math.Max(0, features); i++)
            {
                points += FirmsRules.FeatureCost(i);
            }
            return points * 1000;
        }

        /// <summary>What an advance is worth in work a day over the term, thousandths of a point: the money counts on the partner's side of the ledger.</summary>
        public static long MoneyMilli(long advance, int term)
        {
            return advance <= 0 ? 0 : advance * 1000 / Point / Math.Max(1, TermDays(term));
        }

        /// <summary>What a partner's sales effort is worth in work a day, thousandths of a point (a listed company's marketing, a startup's own).</summary>
        public static long SalesMilli(int kind, int who, int brings)
        {
            if (brings != PartnerCatalogue.BringsReach)
            {
                return 0;
            }
            long marketing = kind == PartnerKind.Startup ? SectorCatalogue.StartupMarketing : who >= 0 && who < SectorCatalogue.CompanyMarketing.Length ? SectorCatalogue.CompanyMarketing[who] : 0;
            return marketing * PartnerCatalogue.SalesShare / Point;
        }

        /// <summary>A product's day of work put into the ledger, once for each day: the firm's points on one side, the partner's points and the worth of its money and sales on the other.</summary>
        public static bool Accrue(Partnership d, int day, int own, int partnerPoints)
        {
            if (d == null || d.LastDay >= day)
            {
                return false;
            }
            d.LastDay = day;
            d.Mine += (long)Math.Max(0, own) * 1000;
            d.Theirs += (long)Math.Max(0, partnerPoints) * 1000 + MoneyMilli(d.Advance, d.Term) + SalesMilli(d.Kind, d.Who, d.Brings);
            return true;
        }

        /// <summary>The partner's part of the effort so far, thousandths: 0 with nothing put in.</summary>
        public static int Effort(long mine, long theirs)
        {
            if (theirs <= 0)
            {
                return 0;
            }
            return (int)(theirs * 1000 / (theirs + Math.Max(0, mine)));
        }

        /// <summary>
        /// The partner's share of the product's takings, thousandths: its part of the effort, a premium when it sells the product too and when it carries all the costs, less one when the
        /// firm does, kept between the least and the most. None at all while it has put nothing in.
        /// </summary>
        public static int Share(long mine, long theirs, int brings, int costs)
        {
            if (theirs <= 0)
            {
                return 0;
            }
            int share = Effort(mine, theirs);
            share += brings == PartnerCatalogue.BringsReach ? PartnerCatalogue.SalesPremium : 0;
            share += costs == PartnerCatalogue.CostsThey ? PartnerCatalogue.TheyCarryPremium : costs == PartnerCatalogue.CostsYou ? PartnerCatalogue.YouCarryPremium : 0;
            return Math.Max(PartnerCatalogue.ShareLeast, Math.Min(PartnerCatalogue.ShareMost, share));
        }

        public static int Share(Partnership d) => d == null ? 0 : Share(d.Mine, d.Theirs, d.Brings, d.Costs);

        /// <summary>The part of the product's costs the partner carries, thousandths: the same as its share when costs follow the work, all of them, or none.</summary>
        public static int Carry(int costs, int share)
        {
            return costs == PartnerCatalogue.CostsThey ? 1000 : costs == PartnerCatalogue.CostsYou ? 0 : Math.Max(0, Math.Min(1000, share));
        }

        /// <summary>
        /// A day's money from the product's takings, hosting and marketing (cents at the start's prices): the partner's share of the takings, the part of it that earns the advance back
        /// first and the rest paid, and the part of the costs the partner carries. Nothing is below zero and the parts add up to the whole, to the cent.
        /// </summary>
        public static PartnerDay Settle(int share, int carry, long takings, long hosting, long marketing, long owed)
        {
            share = Math.Max(0, Math.Min(1000, share));
            carry = Math.Max(0, Math.Min(1000, carry));
            long total = Math.Max(0L, takings) * share / 1000;
            long repaid = Math.Min(Math.Max(0L, owed), total);
            long costs = Math.Max(0L, hosting) + Math.Max(0L, marketing);
            return new PartnerDay { Share = total, Repaid = repaid, Paid = total - repaid, Carried = costs * carry / 1000 };
        }

        /// <summary>The awareness a partner's sales add to the product, thousandths: more when it sells in the product's market. None unless it was asked to sell.</summary>
        public static int Boost(int brings, bool sellsHere)
        {
            return brings != PartnerCatalogue.BringsReach ? 0 : sellsHere ? PartnerCatalogue.SalesBoostMarket : PartnerCatalogue.SalesBoost;
        }

        /// <summary>
        /// What a launch channel and a partner's sales add together to a founded firm's awareness, thousandths: both count, but no more than <see cref="PartnerCatalogue.BoostMost"/>, and never
        /// less than the channel alone gives.
        /// </summary>
        public static int BoostWith(int channel, int partner)
        {
            channel = Math.Max(0, channel);
            partner = Math.Max(0, partner);
            return Math.Max(channel, Math.Min(channel + partner, PartnerCatalogue.BoostMost));
        }

        /// <summary>
        /// A game's crew with the partner's points joined to it (the plan's section 4.9): the points go in whole to its engineers, designers and testers (60, 25 and 15 per cent), divided by the
        /// game's share of the studio so that the build, which multiplies by that share, takes them in whole. Crafts and faults stay the studio's. A copy: the caller's crew is not written.
        /// </summary>
        public static StudioCrew Crew(StudioCrew crew, int points, int share)
        {
            if (points <= 0 || share <= 0)
            {
                return crew;
            }
            long whole = (long)points * 1000 / share;
            long eng = whole * PartnerCatalogue.CrewEngineering / 1000, des = whole * PartnerCatalogue.CrewDesign / 1000;
            crew.Engineering = (int)Math.Min(int.MaxValue, (long)crew.Engineering + eng);
            crew.Design = (int)Math.Min(int.MaxValue, (long)crew.Design + des);
            crew.Testing = (int)Math.Min(int.MaxValue, (long)crew.Testing + (whole - eng - des));
            return crew;
        }

        /// <summary>
        /// A recurring revenue less the partner's share of it, cents: what a buyer, a listing or a round is priced on, so that the part of a product's takings that is the partner's is not sold
        /// as well. A product with no partner has no share, and the figure is whole.
        /// </summary>
        public static long ArrNet(long arr, int share)
        {
            long cut = Math.Max(0, Math.Min(1000, share));
            return arr <= 0 ? Math.Max(0L, arr) : arr - arr * cut / 1000;
        }

        /// <summary>The points a day a game's own studio puts on it: the studio's points at the game's share of its time.</summary>
        public static int GameOwn(long studioPoints, int share) => (int)Math.Min(int.MaxValue, Math.Max(0L, studioPoints) * Math.Max(0, Math.Min(1000, share)) / 1000);

        /// <summary>
        /// The part of a game's day of building that is the studio's own: the built points shared out in proportion to the points that went in, so the partner's part is not the studio's
        /// research and development. Whole when there is no partner.
        /// </summary>
        public static long OwnPart(long built, int ownPoints, int partnerPoints)
        {
            long total = (long)Math.Max(0, ownPoints) + Math.Max(0, partnerPoints);
            return total <= 0 || partnerPoints <= 0 ? built : built * Math.Max(0, ownPoints) / total;
        }

        // ---------------------------------------------------------------- signing

        /// <summary>The advance cents at the start's prices: three months of the firm's own build cost on the product. A startup has none to spare; a deal of people alone has none.</summary>
        public static long AdvanceOf(int own, int brings, int kind)
        {
            if (kind == PartnerKind.Startup || brings == PartnerCatalogue.BringsPeople)
            {
                return 0;
            }
            return (long)PartnerCatalogue.AdvanceDays * Math.Max(own, PartnerCatalogue.SoloFloor) * Point;
        }

        /// <summary>
        /// The most an advance can be against what a product takes, cents at the start's prices: <see cref="PartnerCatalogue.AdvanceMonths"/> months of
        /// <see cref="PartnerCatalogue.AdvanceShare"/> of its monthly takings. A product that takes nothing has none, so an advance is paid against earnings and never from nothing.
        /// </summary>
        public static long AdvanceBacked(long month)
        {
            return month <= 0 ? 0 : Math.Min(month, MonthMost) * PartnerCatalogue.AdvanceMonths * PartnerCatalogue.AdvanceShare / 1000;
        }

        /// <summary>
        /// The advance a deal brings now, cents at the start's prices: the work figure (<see cref="AdvanceOf"/>) but never more than the takings stand behind
        /// (<see cref="AdvanceBacked"/>), less what is still owed on an earlier advance of the deal, so a renewal adds only what the product backs beyond it.
        /// </summary>
        public static long AdvanceNow(int own, int brings, int kind, long month, long owed)
        {
            long asked = AdvanceOf(own, brings, kind);
            return asked <= 0 ? 0 : Math.Max(0L, Math.Min(asked, AdvanceBacked(month)) - Math.Max(0L, owed));
        }

        /// <summary>The signing fee, cents at the start's prices: lawyers and talks, less up to half with Law (0 to 100).</summary>
        public static long Fee(int law)
        {
            int off = Math.Max(0, Math.Min(100, law)) * PartnerCatalogue.FeeLawHalf;
            return (long)PartnerCatalogue.FeePoints * Point * (1000 - off) / 1000;
        }

        /// <summary>
        /// The partner's yes in a thousand: a base, the player's Relationships (twice), Selling and Law, the firm's name against the middle, less what is asked and moved by the agreement
        /// on costs and the term, less a rival that sells in the market of a product that is behind it, more for a startup and for a product with customers. Kept to 50 to 950.
        /// </summary>
        public static int Accept(in PartnerTerms t, int relationships, int selling, int law, int reputation, bool startup, bool sellsHere, bool behindMarket, bool live)
        {
            int v = PartnerCatalogue.AcceptBase + PartnerCatalogue.AcceptRelationships * Skill(relationships) + Skill(selling) + Skill(law)
                    + (reputation - 500) / PartnerCatalogue.AcceptNameDivisor;
            v -= PartnerCatalogue.AskHelp[Clamp(t.Help)] + PartnerCatalogue.AskBrings[Clamp(t.Brings)];
            v += PartnerCatalogue.AskCosts[Clamp(t.Costs)] + PartnerCatalogue.AskTerm[Clamp(t.Term)];
            v -= sellsHere && behindMarket ? PartnerCatalogue.RivalAsk : 0;
            v += startup ? PartnerCatalogue.StartupAsk : 0;
            v += live ? PartnerCatalogue.LiveAsk : 0;
            return Math.Max(PartnerCatalogue.AcceptLeast, Math.Min(PartnerCatalogue.AcceptMost, v));
        }

        /// <summary>How a partner receives the terms: 2 keen, 1 open, 0 hard.</summary>
        public static int Mood(int odds) => odds >= PartnerCatalogue.MoodKeen ? 2 : odds >= PartnerCatalogue.MoodOpen ? 1 : 0;

        /// <summary>The partner's answer at the desk: one seeded roll for a product, a partner and a day, against the odds. The same on every machine and for every reload.</summary>
        public static bool Yes(int seed, int productId, int partnerKey, int day, int odds)
        {
            return TechRandom.Mille(seed, productId, partnerKey, day * 100 + 61) < odds;
        }

        /// <summary>
        /// Why a partner said no, for the notice (<see cref="PartnerNoBy"/>): the firm's name or what was asked, whichever took more off the odds, or luck when neither took anything off
        /// or the partner was keen (<paramref name="odds"/> at the keen mark or over, when given) and the roll simply fell the other way.
        /// </summary>
        public static int RefusedBy(in PartnerTerms t, int reputation, int odds = 0)
        {
            int name = Math.Max(0, (500 - reputation) / PartnerCatalogue.AcceptNameDivisor);
            int ask = Math.Max(0, PartnerCatalogue.AskHelp[Clamp(t.Help)] + PartnerCatalogue.AskBrings[Clamp(t.Brings)] - PartnerCatalogue.AskCosts[Clamp(t.Costs)]
                                  - PartnerCatalogue.AskTerm[Clamp(t.Term)]);
            if ((name <= 0 && ask <= 0) || odds >= PartnerCatalogue.MoodKeen)
            {
                return PartnerNoBy.Luck;
            }
            return name > 0 && name >= ask ? PartnerNoBy.Name : PartnerNoBy.Ask;
        }

        // ---------------------------------------------------------------- the end

        /// <summary>A day of the firm's name against the partner's patience: a day under the low mark adds one, any day above clears it.</summary>
        public static void Watch(Partnership d, int reputation)
        {
            d.Low = reputation < PartnerCatalogue.LowName ? d.Low + 1 : 0;
        }

        /// <summary>
        /// Why a deal ends today, or <see cref="PartnerEnd.None"/>: the product or firm gone, the partner gone (a startup that is no longer running, a rival product a listed company bought),
        /// a notice the player gave that has run out, the term's last day, the firm's name too low for too long. In that order, so a deal ends once.
        /// </summary>
        public static int EndWhy(Partnership d, int day, bool gone, bool partnerGone)
        {
            if (d == null)
            {
                return PartnerEnd.None;
            }
            if (gone)
            {
                return PartnerEnd.Gone;
            }
            if (partnerGone)
            {
                return PartnerEnd.Partner;
            }
            if (d.Notice > 0 && day >= d.Notice)
            {
                return PartnerEnd.Called;
            }
            if (day >= d.End)
            {
                return PartnerEnd.Term;
            }
            return d.Low >= PartnerCatalogue.LowDays ? PartnerEnd.Name : PartnerEnd.None;
        }

        /// <summary>What the firm owes back when a deal ends, cents at the start's prices: what the advance has not earned back,
        /// for a deal the player ends or a product or firm that is gone; a deal run out, or left by the partner, forgives it.</summary>
        public static long OwedAt(int why, Partnership d)
        {
            return d != null && (why == PartnerEnd.Called || why == PartnerEnd.Gone) ? d.Owed : 0;
        }

        /// <summary>What an end forgives, cents at the start's prices.</summary>
        public static long ForgivenAt(int why, Partnership d)
        {
            return d != null && why != PartnerEnd.None ? d.Owed - OwedAt(why, d) : 0;
        }

        /// <summary>
        /// True when a notice given today would end the deal before its term does: no notice is running and the notice's last day is the term's last day or before it. In the last days of a
        /// term a call-off changes nothing, for the term runs out first, so none is offered and none is taken.
        /// </summary>
        public static bool CanCallOff(Partnership d, int day) => d != null && d.Notice == 0 && day + PartnerCatalogue.NoticeDays <= d.End;

        /// <summary>Calls a deal off: everything runs on for the notice, then it ends. False when a notice already runs, or when the term would run out first (<see cref="CanCallOff"/>).</summary>
        public static bool CallOff(Partnership d, int day)
        {
            if (!CanCallOff(d, day))
            {
                return false;
            }
            d.Notice = day + PartnerCatalogue.NoticeDays;
            return true;
        }

        /// <summary>The first day a deal is not worked: the term's last day, or the notice's, whichever comes first.</summary>
        public static int LastDay(Partnership d) => d.Notice > 0 ? Math.Min(d.End, d.Notice) : d.End;

        /// <summary>True in the last days of the term, once: the player is told it runs out.</summary>
        public static bool Expiring(Partnership d, int day) => d.Notice == 0 && d.End - day == PartnerCatalogue.ExpiringDays;

        // ---------------------------------------------------------------- the pieces both sides share

        private static int Clamp(int choice) => choice < 0 ? 0 : choice >= PartnerCatalogue.Terms ? PartnerCatalogue.Terms - 1 : choice;

        private static int Skill(int skill) => skill < 0 ? 0 : skill > 100 ? 100 : skill;
    }
}

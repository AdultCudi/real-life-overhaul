using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>A firm's people by what they do, counted by the director from their files for the screens.</summary>
    public struct SectorTeam
    {
        public int People, Builders, Testers, Product, Designers, Web, Support, Sellers, Reliability, Security, Ml, Seniors;
    }

    /// <summary>One of a firm's desk sessions as its page shows it: the kind, whether it is due, who takes it, why it cannot be held now.</summary>
    public struct SectorDue
    {
        public int Kind;                 // SectorRules.Desk*
        public bool Due;
        public int Days;                 // days until it is due when it is not
        public bool Delegated;           // a manager takes it
        public string Blocked;           // the key of why it cannot be held now, or null
    }

    /// <summary>What the screens know of a firm from the game, filled by the director when a page is drawn.</summary>
    public sealed class SectorPlace
    {
        public string Place = string.Empty, Name = string.Empty;
        public int Kind;                 // FirmKind
        public int Reputation = 500;
        public SectorTeam Team;
        public Crew Crew;
        public int Products, ProductsAll;   // being built or on sale, here and across the firms
        public int Ready;                // products ready to launch here
        public string ReadyName;         // ...the first of them
        public int ReadyId;
        public long Customers;           // on its products, the free users in
        public long SupportNeeded;       // support people its products' tickets need
        public int Contracts, Offers;    // contracts under way and offers or tenders waiting at it
        public string OfferClient;       // the first offer's client
        public long OffersMonth;         // thousandths of an offer a month its share of the city's IT work brings
        public int Focus;                // the firm's focus (Focus): its share of builders' time for features, fixes and debt, which the testers' need reads
        public int Idle;                 // FirmsRules.Why now (Idle)
        public string IdleWords;         // ...in words
        public bool Desks = true;        // desk sessions run
        public string Address = string.Empty;   // where the office stands, in words; empty when the game's list does not have it
        public string Manager;           // its manager's name, or null
        public readonly List<SectorDue> Due = new List<SectorDue>(4);
    }

    /// <summary>What a screen's button asks the director or the app to do (TechDirector.SectorDo).</summary>
    public static class SectorAct
    {
        public const int OpenRoles = 101, NewProduct = 102, Launch = 103, Desk = 104, Schedule = 105, Contracts = 106, Close = 107, Infra = 108;
    }

    /// <summary>
    /// The other tech firms' screens as data (the owner, 1 Nov 2026: "The most important thing in the overhaul is the UI and
    /// UX ... not cluttered"; players, Oct 2026: "my employees aren't doing anything ... not sure how to actually create
    /// products", "tell us exactly what employees are needed"): a firm's page says what to do next, which roles it needs and
    /// why, its markets, its desk sessions and every limit in words; a product's market and the data centres' markets are
    /// sections of their pages. The Tech app draws them today; the mod's design system (Scripts/Ui) will draw the same data.
    /// Game-free: EconomyCheck's SectorChecks build every screen offline.
    /// </summary>
    public static partial class SectorViews
    {
        // the keys' start, written so the source holds no key prefix as a literal
        private const string Mod = "reallife", P = Mod + "_tech_mkt_", D = Mod + "_tech_desk_", Prod = Mod + "_tech_product_";

        public static string MarketKey(int market) => P + "market_" + ((SectorMarket)SectorRules.Clamp(market, 0, (int)SectorMarket.Count - 1)).ToString().ToLowerInvariant();

        public static string DeskKey(int kind) => D + SectorRules.DeskIds[SectorRules.Clamp(kind, 0, SectorRules.Desks - 1)].Substring(5) + "_title";

        public static string BuyersKey(int who) => P + "buyers_" + ((SectorBuyers)SectorRules.Clamp(who, 0, (int)SectorBuyers.Count - 1)).ToString().ToLowerInvariant();

        private static ViewLine Line(ViewSection s, string key, ViewTone tone, params string[] pairs)
        {
            var l = new ViewLine { Key = key, Pairs = pairs, Tone = tone };
            s?.Lines.Add(l);
            return l;
        }

        private static ViewLine Words(string key, ViewTone tone, params string[] pairs) => new ViewLine { Key = key, Pairs = pairs, Tone = tone };

        // ---------------------------------------------------------------- a firm's page

        /// <summary>
        /// A firm's page under Living population: what to do next with the one action that does it, its markets (who buys,
        /// its share, who leads), its team against what its work needs and why, its desk sessions, and its limits in words.
        /// </summary>
        public static StudioScreen Firm(SectorFile f, FirmsFile ff, SectorPlace s, int day, IStudioFormat fmt)
        {
            var v = new StudioScreen { Kind = 10, TitleKey = P + "firm_title", TitlePairs = new[] { "firm", s.Name }, ChipKey = P + "chip_market" };
            v.Next = Next(s, fmt, out ViewAction primary);
            v.Primary = primary;
            v.ChipTone = v.Next.Tone == ViewTone.Bad ? ViewTone.Bad : v.Next.Tone == ViewTone.Warn ? ViewTone.Warn : ViewTone.Plain;
            bool makes = FirmsCatalogue.MakesProducts[SectorRules.Clamp(s.Kind, 0, (int)FirmKind.Count - 1)] != 0;
            if (makes)
            {
                Markets(v.Section(P + "sec_markets"), f, s, fmt);
            }
            if (FirmsCatalogue.TakesWork[SectorRules.Clamp(s.Kind, 0, (int)FirmKind.Count - 1)] != 0)
            {
                ViewSection work = v.Section(P + "sec_work");
                Line(work, P + "work_share", ViewTone.Plain, "offers", Tenths(s.OffersMonth, fmt), "contracts", fmt.Whole(s.Contracts));
            }
            Team(v.Section(P + "sec_team"), s, fmt);
            if (s.Due.Count > 0)
            {
                Desk(v.Section(P + "sec_desk"), s, fmt);
            }
            // The way to the desk is always on the page while sessions are held here, not only when it is the next step: a firm with a hire or a product first never offered it.
            if (s.Due.Count > 0 && s.Desks && (primary == null || primary.Act != SectorAct.Desk))
            {
                v.Others.Add(new ViewAction { Key = P + "button_desk", Act = SectorAct.Desk });
            }
            ViewSection limits = v.Section(P + "sec_limits");
            if (makes)
            {
                Line(limits, P + "limit_products", s.Products >= SectorCatalogue.ProductsPerFirm ? ViewTone.Warn : ViewTone.Plain, "firm", fmt.Whole(s.Products),
                    "firm_most", fmt.Whole(SectorCatalogue.ProductsPerFirm), "all", fmt.Whole(s.ProductsAll));
                Line(limits, P + "limit_market", ViewTone.Plain);
            }
            if (FirmsCatalogue.TakesWork[SectorRules.Clamp(s.Kind, 0, (int)FirmKind.Count - 1)] != 0)
            {
                Line(limits, P + "limit_contracts", ViewTone.Plain, "offers", fmt.Whole(FirmsCatalogue.OffersMost), "kept", fmt.Whole(SectorCatalogue.ContractsMost));
            }
            v.Others.Add(new ViewAction { Key = "common_close", Act = SectorAct.Close });
            return v;
        }

        /// <summary>What to do next with a firm, always said, and the action that does it: the first thing in the way, in the order a new firm meets them.</summary>
        public static ViewLine Next(SectorPlace s, IStudioFormat fmt, out ViewAction primary)
        {
            primary = null;
            int kind = SectorRules.Clamp(s.Kind, 0, (int)FirmKind.Count - 1);
            bool makes = FirmsCatalogue.MakesProducts[kind] != 0, takes = FirmsCatalogue.TakesWork[kind] != 0;
            if (s.Team.People == 0)
            {
                primary = new ViewAction { Key = P + "button_roles", Act = SectorAct.OpenRoles };
                return Words(P + "next_hire_first", ViewTone.Bad, "roles", fmt.Text(FirstRoles(kind)));
            }
            if ((kind == (int)FirmKind.Support ? s.Crew.AgentDays : s.Team.Builders + s.Team.Designers + s.Team.Ml) == 0)   // a support company's work is its agents' (Tech/Support)
            {
                primary = new ViewAction { Key = P + "button_roles", Act = SectorAct.OpenRoles };
                return Words(P + "next_hire_builder", ViewTone.Bad, "roles", fmt.Text(FirstRoles(kind)));
            }
            if (s.Idle != (int)Idle.None)
            {
                primary = new ViewAction { Key = P + "button_schedule", Act = SectorAct.Schedule };
                return Words(P + "next_idle", ViewTone.Bad, "why", s.IdleWords ?? string.Empty);
            }
            if (makes && s.Products == 0)
            {
                primary = new ViewAction { Key = P + "button_product", Act = SectorAct.NewProduct };
                return Words(P + "next_product", ViewTone.Warn);
            }
            if (s.Ready > 0)
            {
                primary = new ViewAction { Key = P + "button_launch", Act = SectorAct.Launch, Arg = s.ReadyId };
                return Words(P + "next_launch", ViewTone.Good, "product", s.ReadyName ?? string.Empty);
            }
            for (int i = 0; i < s.Due.Count; i++)
            {
                if (s.Due[i].Due && s.Due[i].Blocked == null && !s.Due[i].Delegated && s.Desks)
                {
                    primary = new ViewAction { Key = P + "button_desk", Act = SectorAct.Desk };
                    return Words(P + "next_desk", ViewTone.Plain, "session", fmt.Text(DeskKey(s.Due[i].Kind)), "firm", s.Name);
                }
            }
            if (takes && s.Offers > 0)
            {
                primary = new ViewAction { Key = P + "button_contracts", Act = SectorAct.Contracts };
                return Words(P + "next_offer", ViewTone.Plain, "client", s.OfferClient ?? string.Empty);
            }
            string gap = Gap(s, kind);
            if (gap != null)
            {
                primary = new ViewAction { Key = P + "button_roles", Act = SectorAct.OpenRoles };
                return Words(gap, ViewTone.Warn);
            }
            return makes ? Words(P + "next_selling", ViewTone.Plain) : Words(P + "next_working", ViewTone.Plain);
        }

        /// <summary>The roles a new firm of a kind hires first, as a key.</summary>
        public static string FirstRoles(int kind) => P + "roles_first_" + ((FirmKind)kind).ToString().ToLowerInvariant();

        // The most important role a firm lacks for its work, as the key of its line; null with nothing lacking.
        private static string Gap(SectorPlace s, int kind)
        {
            SectorTeam t = s.Team;
            if (s.SupportNeeded > t.Support && s.Customers > 0)
            {
                return P + "next_gap_support";
            }
            if ((kind == (int)FirmKind.Software || kind == (int)FirmKind.AiLab) && s.Customers > 0 && t.Reliability == 0)
            {
                return P + "next_gap_reliability";
            }
            if (s.Customers > 1000 && t.Security == 0)
            {
                return P + "next_gap_security";
            }
            if (t.Builders >= 4 && t.Testers == 0 && FirmsCatalogue.MakesProducts[kind] != 0)
            {
                return P + "next_gap_testers";
            }
            if (t.Sellers == 0 && (FirmsCatalogue.TakesWork[kind] != 0 || kind == (int)FirmKind.Software))
            {
                return P + "next_gap_sellers";
            }
            return null;
        }

        // The markets the firm sells in: their buyers, the player's share, who leads.
        private static void Markets(ViewSection sec, SectorFile f, SectorPlace s, IStudioFormat fmt)
        {
            int shown = 0;
            for (int m = 0; m < (int)SectorMarket.Count; m++)
            {
                if (!SectorRules.Sells(s.Kind, m))
                {
                    continue;
                }
                SectorMarketDay md = f.Markets[m];
                int mine = md.Buyers > 0 ? (int)Math.Min(1000L, md.Mine * 1000 / md.Buyers) : 0;
                RivalProduct lead = md.Leader >= 0 && md.Leader < f.Rivals.Count ? f.Rivals[md.Leader] : null;
                int theirs = lead != null && md.Buyers > 0 ? (int)Math.Min(1000L, lead.Customers * 1000 / md.Buyers) : 0;
                Line(sec, lead != null ? P + "market_line" : P + "market_line_alone", mine > theirs && mine > 0 ? ViewTone.Good : ViewTone.Plain,
                    "market", fmt.Text(MarketKey(m)), "buyers", fmt.Whole(md.Buyers), "who", fmt.Text(BuyersKey(md.Who)), "mine", fmt.Mille(mine),
                    "leader", lead != null ? lead.Called : string.Empty, "theirs", fmt.Mille(theirs));
                shown++;
            }
            if (shown == 0)
            {
                Line(sec, P + "market_none", ViewTone.Plain);
            }
            if (!f.City.Known)
            {
                Line(sec, P + "market_documented", ViewTone.Plain);
            }
        }

        // The team against what its work needs, a line a role the kind uses: who they are, how many, and why it matters.
        private static void Team(ViewSection sec, SectorPlace s, IStudioFormat fmt)
        {
            SectorTeam t = s.Team;
            int kind = SectorRules.Clamp(s.Kind, 0, (int)FirmKind.Count - 1);
            bool makes = FirmsCatalogue.MakesProducts[kind] != 0;
            if (kind == (int)FirmKind.Support)
            {
                // a support company's team is the people who answer customers: it builds nothing, sells nothing of the sector's and has no posture of its own to keep (Tech/Support)
                Line(sec, P + "team_builders_support", s.Crew.AgentDays == 0 ? ViewTone.Bad : ViewTone.Plain, "count", FirmsRules.PeopleText(s.Crew.AgentDays), "points", fmt.Whole(0));
                return;
            }
            int builders = kind == (int)FirmKind.Design ? t.Designers : kind == (int)FirmKind.AiLab ? t.Builders + t.Ml : t.Builders;
            Line(sec, P + "team_builders_" + ((FirmKind)kind).ToString().ToLowerInvariant(), builders == 0 ? ViewTone.Bad : ViewTone.Plain, "count", fmt.Whole(builders),
                "points", fmt.Whole(kind == (int)FirmKind.Design ? s.Crew.Design : s.Crew.Engineering));
            Line(sec, P + "need_builders", ViewTone.Plain, "each", fmt.Whole(TeamNeedRules.BuilderEach(kind == (int)FirmKind.Design ? s.Crew.Design : s.Crew.Engineering, builders)));
            if (makes)
            {
                Line(sec, P + "team_testers", t.Testers == 0 && t.Builders >= 4 ? ViewTone.Warn : ViewTone.Plain, "count", fmt.Whole(t.Testers));
                NeedTesters(sec, s, fmt);
                int designLift = SectorRules.DesignLift(s.Crew);
                Line(sec, P + "team_designers", ViewTone.Plain, "count", fmt.Whole(t.Designers), "lift", fmt.Mille(designLift));
                NeedCurve(sec, TeamNeedRules.Designers(s.Crew, t), true, fmt);
                Line(sec, P + "team_product", ViewTone.Plain, "count", fmt.Whole(t.Product), "boost", fmt.Mille(SectorRules.ProductBoost(s.Crew)));
                NeedCurve(sec, TeamNeedRules.Product(s.Crew, t), true, fmt);
                Line(sec, P + "team_support", s.SupportNeeded > t.Support ? ViewTone.Warn : ViewTone.Plain, "count", fmt.Whole(t.Support), "need", fmt.Whole(s.SupportNeeded));
                NeedSupport(sec, TeamNeedRules.Support(s.SupportNeeded, t.Support), fmt);
                Line(sec, P + "team_reliability", t.Reliability == 0 && s.Customers > 0 ? ViewTone.Warn : ViewTone.Plain, "count", fmt.Whole(t.Reliability),
                    "posture", fmt.Mille(s.Crew.Reliability));
                NeedCurve(sec, TeamNeedRules.Reliability(s.Crew, t), false, fmt);
            }
            Line(sec, P + "team_security", t.Security == 0 && s.Customers > 1000 ? ViewTone.Warn : ViewTone.Plain, "count", fmt.Whole(t.Security), "posture", fmt.Mille(s.Crew.Security));
            NeedCurve(sec, TeamNeedRules.Security(s.Crew, t), false, fmt);
            Line(sec, P + "team_sellers", ViewTone.Plain, "count", fmt.Whole(t.Sellers), "lift", fmt.Mille(SectorRules.Lift(s.Crew.Selling, SectorCatalogue.SellingHalf, SectorCatalogue.SellingGain)));
            NeedCurve(sec, TeamNeedRules.Sellers(s.Crew, t), true, fmt);
        }

        // The need lines' whole keys by NeedRole: the people the figure's curve is made of, in the words of the line.
        private static readonly string[] NeedWho =
        {
            "reallife_tech_mkt_need_who_designers", "reallife_tech_mkt_need_who_product", "reallife_tech_mkt_need_who_sellers", "reallife_tech_mkt_need_who_reliability",
            "reallife_tech_mkt_need_who_security"
        };

        /// <summary>A share of a thousand as a per cent, with one decimal under ten per cent (an added person gives tenths): "0.2%", "1.7%".</summary>
        public static string Pct(int thousandths, IStudioFormat fmt)
        {
            if (thousandths > 0 && thousandths < 100)
            {
                return (thousandths / 10).ToString(System.Globalization.CultureInfo.InvariantCulture) + "." + (thousandths % 10).ToString(System.Globalization.CultureInfo.InvariantCulture) + "%";
            }
            return fmt.Mille(thousandths);
        }

        // What a role with a curve can give, under its line: the most, the people for half and for nine tenths of it, and what one more adds now. A lift reads "+36%", a posture "92%".
        private static void NeedCurve(ViewSection sec, TeamNeed n, bool lift, IStudioFormat fmt)
        {
            string plus = lift ? "+" : string.Empty;
            string each = n.EachFigure > 0 ? plus + Pct(n.EachFigure, fmt) : fmt.Text(P + "need_tiny");
            Line(sec, n.Past ? P + "need_gain_past" : P + "need_gain", ViewTone.Plain, "who", fmt.Text(NeedWho[n.Role]), "top", plus + fmt.Mille(n.Top), "half_fig", plus + Pct(n.HalfFigure, fmt),
                "half_count", fmt.Whole(n.HalfPeople), "full_fig", plus + Pct(n.FullFigure, fmt), "full_count", fmt.Whole(n.FullPeople), "more", fmt.Whole(n.More),
                "count", fmt.Whole(n.Have), "each", each);
        }

        // Support has a ceiling: the people its customers' tickets need.
        private static void NeedSupport(ViewSection sec, SupportNeed n, IStudioFormat fmt)
        {
            if (n.Need == 0)
            {
                Line(sec, P + "need_support_none", ViewTone.Plain);
            }
            else if (n.More > 0)
            {
                Line(sec, P + "need_support_more", ViewTone.Warn, "more", fmt.Whole(n.More), "need", fmt.Whole(n.Need));
            }
            else
            {
                Line(sec, P + "need_support_met", ViewTone.Plain, "need", fmt.Whole(n.Need), "spare", fmt.Whole(n.Spare));
            }
        }

        // Testers who keep up with the bugs the builders make: a ceiling too, once there are builders.
        private static void NeedTesters(ViewSection sec, SectorPlace s, IStudioFormat fmt)
        {
            if (s.Crew.Engineering <= 0)
            {
                return;
            }
            TesterNeed n = TeamNeedRules.Testers(s.Crew, s.Team, s.Focus);
            if (n.Points <= 0)
            {
                Line(sec, P + "need_testers_none", ViewTone.Plain);
            }
            else if (n.More > 0)
            {
                Line(sec, P + "need_testers_more", ViewTone.Plain, "made", fmt.Whole(n.Made), "fixed", fmt.Whole(n.Fixed), "people", fmt.Whole(n.People), "more", fmt.Whole(n.More));
            }
            else
            {
                Line(sec, P + "need_testers_met", ViewTone.Plain, "made", fmt.Whole(n.Made), "fixed", fmt.Whole(n.Fixed));
            }
        }

        // The firm's desk sessions: due or when, who takes them, or why not now.
        private static void Desk(ViewSection sec, SectorPlace s, IStudioFormat fmt)
        {
            if (s.Desks)
            {
                Line(sec, string.IsNullOrEmpty(s.Address) ? P + "desk_where_plain" : P + "desk_where", ViewTone.Plain, "firm", s.Name, "address", s.Address ?? string.Empty);
            }
            for (int i = 0; i < s.Due.Count; i++)
            {
                SectorDue d = s.Due[i];
                string title = fmt.Text(DeskKey(d.Kind));
                if (d.Blocked != null)
                {
                    Line(sec, P + "desk_blocked", ViewTone.Plain, "session", title, "why", fmt.Text(d.Blocked));
                }
                else if (d.Due)
                {
                    Line(sec, d.Delegated ? P + "desk_due_manager" : P + "desk_due", d.Delegated ? ViewTone.Plain : ViewTone.Warn, "session", title, "manager", s.Manager ?? string.Empty);
                }
                else
                {
                    Line(sec, P + "desk_later", ViewTone.Plain, "session", title, "days", fmt.Whole(d.Days));
                }
            }
            if (!s.Desks)
            {
                Line(sec, P + "desk_off", ViewTone.Plain);
            }
        }

        // An amount in thousandths written with one decimal place at most (offers a month).
        private static string Tenths(long thousandths, IStudioFormat fmt)
        {
            long tenths = (Math.Max(0L, thousandths) + 50) / 100;
            return tenths % 10 == 0 ? fmt.Whole(tenths / 10) : fmt.Whole(tenths / 10) + "." + (tenths % 10).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        // ---------------------------------------------------------------- a product's market

        /// <summary>
        /// Where a firm's engineers' day went, for a product that gains no feature to say why: its own points, the client contracts' and its other products' of the firm's
        /// <paramref name="total"/>, or (a warning) that no engineer worked, since only engineering, data, security and infrastructure roles build a product.
        /// </summary>
        public static ViewLine Points(int put, int total, int contracts, IStudioFormat fmt)
        {
            if (total <= 0)
            {
                return new ViewLine { Key = P + "product_points_none", Tone = ViewTone.Warn };
            }
            int took = Math.Max(0, contracts), mine = Math.Max(0, put);
            return new ViewLine
            {
                Key = P + "product_points", Tone = mine <= 0 ? ViewTone.Warn : ViewTone.Plain,
                Pairs = new[] { "put", fmt.Whole(mine), "total", fmt.Whole(total), "contracts", fmt.Whole(took), "others", fmt.Whole(Math.Max(0, total - took - mine)) }
            };
        }

        /// <summary>The companies a firm's withdrawn licences already sold to, still counted as served for a new licence (<see cref="SectorRules.Former"/>).</summary>
        public static ViewLine Former(long count, IStudioFormat fmt)
        {
            return new ViewLine { Key = P + "product_former", Tone = ViewTone.Plain, Pairs = new[] { "count", fmt.Whole(count) } };
        }

        /// <summary>
        /// A product's market as a section of its page: who buys and how many, the share it holds and the share its pull earns it (where its customers are heading), how many know of
        /// it, the market's going features and price, and the three rivals with the most customers. The share is the only limit there is, and the section says so. The heading and a
        /// licence's deals (given the firm's selling points, <paramref name="selling"/>; none when not given) are said only of a market that has been counted (buyers in it) and of a
        /// product on sale; they are worked in <paramref name="frame"/>, the market the sale weighs the product in (its niche's view for a founded firm's, null for the whole market),
        /// with the appeal, awareness and selling the sale uses there. <paramref name="former"/> is the companies a withdrawn licence of the firm's sold to (<see
        /// cref="SectorRules.Former"/>): a licence whose share they fill is told so, not that it grows or closes deals, as the sale (<see cref="SectorRules.LicenceOpen"/>) closes none.
        /// </summary>
        public static ViewSection Market(SectorFile f, Product p, int appeal, int awareness, IStudioFormat fmt, int selling = -1, SectorMarketDay frame = null, long former = 0)
        {
            int m = SectorRules.MarketOf(p);
            var sec = new ViewSection { TitleKey = P + "sec_market" };
            if (m < 0)
            {
                return sec;
            }
            SectorMarketDay md = f.Markets[m], sold = frame ?? md;
            long attraction = SectorRules.Attraction(appeal, awareness);
            long target = SectorRules.Target(sold, attraction);
            long have = SectorRules.Have(p);
            int share = sold.Buyers > 0 ? (int)Math.Min(1000L, have * 1000 / sold.Buyers) : 0;
            int heading = ScaleRules.Share(attraction, sold.All);
            // A market with no buyers counted in it has no pull to speak of: a save just loaded has its markets counted by the next day (they are worked out each day and not saved), and
            // what a pull earns against nothing counted is nothing, which says nothing of the product.
            bool counted = sold.Buyers > 0;
            bool held = p.K == ProductKind.Licence && former > 0 && target > have && SectorRules.LicenceOpen(target, p.Users, former) == 0;   // its share is filled by the firm's own former customers
            Line(sec, P + "product_buyers", ViewTone.Plain, "market", fmt.Text(MarketKey(m)), "buyers", fmt.Whole(md.Buyers), "who", fmt.Text(BuyersKey(md.Who)));
            if (p.Live && counted)
            {
                // where its customers are heading: a product not on sale yet has none to head anywhere, and its page says why it has none
                Line(sec, held ? P + "product_heading_held" : target > have ? P + "product_heading_up" : target < have ? P + "product_heading_down" : P + "product_heading_flat",
                    held ? ViewTone.Plain : target > have ? ViewTone.Good : target < have ? ViewTone.Warn : ViewTone.Plain, "share", fmt.Mille(share), "heading", fmt.Mille(heading),
                        "target", fmt.Whole(target));
            }
            if (p.Live && counted)
            {
                Yesterday(sec, f, p, m, sold, frame, fmt);
            }
            Line(sec, P + "product_known", awareness < 200 ? ViewTone.Warn : ViewTone.Plain, "known", fmt.Mille(awareness), "appeal", fmt.Mille(appeal));
            Line(sec, p.Features < md.Average ? P + "product_going_behind" : P + "product_going", p.Features < md.Average ? ViewTone.Warn : ViewTone.Plain,
                "features", fmt.Whole(p.Features), "going", fmt.Whole(md.Average), "price", fmt.Mille(FirmsCatalogue.PriceTiers[SectorRules.Clamp(p.Tier, 0, 2)]), "going_price", fmt.Mille(md.Going));
            if (p.K == ProductKind.Licence && p.Live && counted && selling >= 0)
            {
                Deals(sec, sold, p, appeal, awareness, target, selling, held ? former : 0, fmt);
            }
            if (p.Live && counted)
            {
                MoreFeatures(sec, sold, p, appeal, awareness, attraction, target, have, held, fmt);
            }
            Rivals(sec, f, m, fmt);
            Line(sec, P + "product_no_cap", ViewTone.Plain);
            return sec;
        }

        // A licence sells a deal at a time, at the pace its appeal, the economy and its sellers give while it holds fewer companies than its pull earns it; once it holds them
        // the section says what it has and what earns it more (a pull that earns less than one company says so, rather than leaving a product with no customers and no reason).
        private static void Deals(ViewSection sec, SectorMarketDay sold, Product p, int appeal, int awareness, long target, int selling, long held, IStudioFormat fmt)
        {
            if (held > 0)
            {
                // the pull earns more companies than it holds, but the firm's former customers fill the rest: no deal closes until they fade (the levers are not what is missing)
                Line(sec, P + "product_deals_held", ViewTone.Warn, "target", fmt.Whole(target), "have", fmt.Whole(p.Users), "who", fmt.Text(BuyersKey(sold.Who)), "former", fmt.Whole(held));
                return;
            }
            if (target <= p.Users)
            {
                // the levers still to pull: a product with its marketing at the top and its price at the lowest is not told to market and price more
                bool marketing = p.Marketing >= FirmsCatalogue.MarketingDay.Length - 1 || awareness >= ScaleCatalogue.ReachMost, price = p.Tier == 0;
                string key = marketing && price ? "_both" : marketing ? "_marketing" : price ? "_price" : string.Empty;
                if (marketing)
                {
                    Line(sec, P + "product_deals_full" + key, ViewTone.Warn, "target", fmt.Whole(target), "have", fmt.Whole(p.Users), "who", fmt.Text(BuyersKey(sold.Who)),
                        "reach", fmt.Mille(ScaleCatalogue.ReachMost));
                }
                else
                {
                    Line(sec, P + "product_deals_full" + key, ViewTone.Warn, "target", fmt.Whole(target), "have", fmt.Whole(p.Users), "who", fmt.Text(BuyersKey(sold.Who)));
                }
                return;
            }
            long rate = SectorRules.LicenceRate(appeal, sold.Spend, selling);
            if (rate > 0)
            {
                Line(sec, Prod + (selling > 0 ? "deals" : "deals_none"), ViewTone.Plain, "days", fmt.Whole(FirmsRules.LicenceDealDays(rate)));
            }
        }

        // Yesterday's change in a product's customers, in words with figures: what it won, what it lost and to what, and what is left of its market. A product
        // not yet through a day of the sector (a save just loaded) says nothing, as its heading does.
        private static void Yesterday(ViewSection sec, SectorFile f, Product p, int market, SectorMarketDay sold, SectorMarketDay frame, IStudioFormat fmt)
        {
            if (p.LastDay < 0)
            {
                return;
            }
            ProductDay d = p.Last;
            Line(sec, P + "product_yesterday", ViewTone.Plain, "won", fmt.Whole(d.Won), "lost", fmt.Whole(d.Lost), "churn", fmt.Whole(d.LostChurn), "drift", fmt.Whole(d.LostDrift),
                "incident", fmt.Whole(d.LostIncident));
            if (d.LostChurn > 0 || d.ChurnWhy != 0)
            {
                if (d.ChurnWhy != 0)
                {
                    Line(sec, P + "product_why", ViewTone.Warn, "why", WhyWords(d.ChurnWhy, fmt));
                }
                else
                {
                    Line(sec, P + "product_why_base", ViewTone.Plain);
                }
            }
            long rivals = 0;
            for (int i = 0; i < f.Rivals.Count; i++)
            {
                RivalProduct r = f.Rivals[i];
                bool here = frame != null ? ReferenceEquals(r.View, frame) || ReferenceEquals(r.Frame, frame) : r.Market == market && r.View == null;
                rivals += here ? Math.Max(0L, r.Customers) : 0;
            }
            long mine = SectorRules.Have(p);
            Line(sec, P + "product_left", ViewTone.Plain, "buyers", fmt.Whole(sold.Buyers), "mine", fmt.Whole(mine), "rivals", fmt.Whole(rivals),
                "left", fmt.Whole(Math.Max(0L, sold.Buyers - mine - rivals)));
        }

        // The causes of a product's higher churn, in one phrase: "bugs it has not fixed, too few support people".
        private static string WhyWords(int why, IStudioFormat fmt)
        {
            string words = string.Empty;
            string[] keys = { P + "why_bugs", P + "why_support", P + "why_behind", P + "why_price" };
            for (int i = 0; i < keys.Length; i++)
            {
                if ((why & (1 << i)) != 0)
                {
                    words += (words.Length > 0 ? ", " : string.Empty) + fmt.Text(keys[i]);
                }
            }
            return words;
        }

        // What one more feature does for a product, and what features can never do: they count in its appeal up to twice the market's usual number and no more, so once its
        // market is taken more of them only win a larger share of it.
        private static void MoreFeatures(ViewSection sec, SectorMarketDay sold, Product p, int appeal, int awareness, long attraction, long target, long have, bool held, IStudioFormat fmt)
        {
            int going = Math.Max(1, sold.Average);
            int now = SectorRules.FeatureAppeal(p.Features, going), next = SectorRules.FeatureAppeal(p.Features + 1, going);
            long nextAppeal = (long)appeal * next / Math.Max(1, now);
            long nextPull = SectorRules.Attraction((int)Math.Min(int.MaxValue / 4, nextAppeal), awareness);
            long all = Math.Max(0L, sold.All - attraction) + nextPull;   // the rest of the pool stays as it is
            long nextTarget = sold.Buyers * ScaleRules.Share(nextPull, all) / 1000;
            Line(sec, target <= have || held ? P + "product_features_taken" : P + "product_features_room", ViewTone.Plain, "now", fmt.Mille(now), "top", fmt.Mille(2 * SectorCatalogue.FeatureCurve),
                "target", fmt.Whole(target), "next", fmt.Whole(nextTarget));
        }

        // The rivals in a market with the most customers, three at most.
        private static void Rivals(ViewSection sec, SectorFile f, int market, IStudioFormat fmt)
        {
            SectorMarketDay md = f.Markets[market];
            int shown = 0;
            long below = long.MaxValue;
            while (shown < 3)
            {
                RivalProduct best = null;
                for (int i = 0; i < f.Rivals.Count; i++)
                {
                    RivalProduct r = f.Rivals[i];
                    if (r.Market == market && r.Customers < below && (best == null || r.Customers > best.Customers))
                    {
                        best = r;
                    }
                }
                if (best == null)
                {
                    break;
                }
                below = best.Customers;
                Line(sec, best.Startups ? P + "rival_startup" : P + "rival_company", ViewTone.Plain, "name", best.Called, "features", fmt.Whole(best.Features),
                    "share", fmt.Mille(md.Buyers > 0 ? (int)Math.Min(1000L, best.Customers * 1000 / md.Buyers) : 0), "price", fmt.Mille(FirmsCatalogue.PriceTiers[SectorRules.Clamp(best.Tier, 0, 2)]));
                shown++;
            }
            if (shown == 0)
            {
                Line(sec, P + "rival_none", ViewTone.Plain);
            }
        }

        // ---------------------------------------------------------------- the data centres' markets

        /// <summary>
        /// The data centres' markets as a section of the Infra tab: the racks the city's firms rent and the player's share of
        /// them, the compute and AI compute the city buys and the cloud's share, and the power price (a spike and how it was
        /// answered). In place of the old fixed 40 racks and the rival clouds' fixed half.
        /// </summary>
        public static ViewSection Infra(SectorFile f, InfraFile infra, int cycle, int share, int day, IStudioFormat fmt)
        {
            var sec = new ViewSection { TitleKey = P + "sec_infra" };
            int tier = 0, let = 0;
            for (int i = 0; i < infra.Centres.Count; i++)
            {
                tier = Math.Max(tier, infra.Centres[i].Tier);
                let += infra.Centres[i].Colo;
            }
            int racks = SectorRules.RacksWanted(f.City, cycle, share);
            Line(sec, P + "infra_racks", ViewTone.Plain, "racks", fmt.Whole(racks), "share", fmt.Mille(SectorRules.RackShare(tier, infra.Cloud.Reputation)), "let", fmt.Whole(let));
            int regions = InfraRules.Regions(infra.Centres);
            long cloud = SectorRules.CloudMarket(f, false, cycle, share, infra.Cloud.Hyper, regions), gpu = SectorRules.CloudMarket(f, true, cycle, share, infra.Cloud.Hyper, regions);
            Line(sec, infra.Cloud.Open ? P + "infra_cloud" : P + "infra_cloud_closed", ViewTone.Plain, "units", fmt.Whole(cloud), "gpu", fmt.Whole(gpu),
                "share", fmt.Mille(SectorRules.CloudShare(infra.Cloud)));
            if (SectorRules.Spiking(f, day))
            {
                Line(sec, f.Hedged ? P + "infra_spike_hedged" : day < f.ThrottleUntil ? P + "infra_spike_throttled" : P + "infra_spike", f.Hedged ? ViewTone.Plain : ViewTone.Warn,
                    "tariff", fmt.Mille(f.SpikeFactor), "day", fmt.Day(f.SpikeUntil));
            }
            else
            {
                Line(sec, P + "infra_power_usual", ViewTone.Plain);
            }
            return sec;
        }
    }
}

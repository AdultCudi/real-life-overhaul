using System;
using System.Collections.Generic;
using RealLifeOverhaul.Markets;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// What a deal's page says of the rivals at its client: who runs the work today, how it rates, when the client looks around, the best rival product for
    /// it, and who took an offer that lapsed.
    /// </summary>
    public sealed class RivalCard
    {
        public RivalProduct Incumbent;          // the rival that runs the client's lane today, or null
        public int IncumbentPerf;               // its result at this brief, thousandths
        public bool InWindow;                   // the client is looking at other products now
        public int WindowFrom, WindowTo;        // the days of the shopping window now or next
        public RivalProduct Best;               // the best rival product that meets the brief, or null
        public int BestPerf;
        public RivalProduct Took;               // the rival an offer was lost to, or null
        public int TookPerf;
    }

    /// <summary>One piece of rival news for the paper: a rival product signing, doing well or failing at a client.</summary>
    public struct DeployRivalNews
    {
        public int Rival;                       // its index in the file's list
        public int Kind;                        // DeployRules.NewsSigned, NewsGood, NewsHack
        public DeployClass Class;               // Listed or Department
        public int Client;                      // the company's market id, or the department's brief number
        public string ClientName;
        public DeployBrief Brief;
        public int Variant;                     // which of the story's wordings, by hash
    }

    /// <summary>
    /// The rival side of products at work for clients: who already serves a client, when it looks around, who takes an offer the player lets lapse, and the
    /// news the rivals make. Nothing is saved and nothing
    /// of the player's is read or written: each answer is a pure function of <see cref="DeployCatalogue.WorldSeed"/>, the shared rival products, the client
    /// and the day, so every machine says the same and a
    /// reload says it again. Game-free. COST: a few hashes and sums over at most 64 rival products, when an offer is made, a page is written or the day runs.
    /// </summary>
    public static partial class DeployRules
    {
        public const int NewsSigned = 0, NewsGood = 1, NewsHack = 2;
        public const int Variants = 4;

        private const int StreamIncumbent = 101, StreamWindow = 103, StreamStory = 104, StreamKind = 105, StreamWho = 106, StreamHack = 107, StreamVariant = 108, StreamClientPick = 109;

        /// <summary>True when a rival product is one a client can buy for its business: a service or a licence or an AI model sold to businesses or enterprises.</summary>
        public static bool Serves(RivalProduct r)
        {
            if (r == null)
            {
                return false;
            }
            switch ((SectorMarket)r.Market)
            {
                case SectorMarket.BusinessSoftware:
                case SectorMarket.EnterpriseSoftware:
                case SectorMarket.Licences:
                case SectorMarket.BusinessAi:
                case SectorMarket.EnterpriseAi:
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsModel(RivalProduct r) => r.Market == (int)SectorMarket.ConsumerAi || r.Market == (int)SectorMarket.BusinessAi || r.Market == (int)SectorMarket.EnterpriseAi;

        /// <summary>
        /// A rival product's four marks by the player's own rules on its numbers: its features against its market's going features, how sound it is for its bugs against a room of its features times
        /// twelve and ten, a company's security from its reputation (a startup's is a fixed figure) and its price against the going price.
        /// </summary>
        public static DeployMarks RivalMarks(RivalProduct r, SectorFile f)
        {
            int market = Clamp(r.Market, 0, (int)SectorMarket.Count - 1);
            SectorMarketDay md = f.Markets[market];
            int going = md.Count > 0 ? md.Average : FirmsCatalogue.RivalFeaturesAtStart[SectorRules.BuyersOf(market)];
            int rep = r.Company >= 0 && r.Company < f.CompanyRep.Length ? f.CompanyRep[r.Company] : 0;
            return new DeployMarks
            {
                Accuracy = Math.Min(DeployCatalogue.AccuracyMost, SectorRules.FeatureAppeal(r.Features, Math.Max(1, going))),
                Reliability = SectorRules.Soundness(r.Bugs, Math.Max(1, r.Features) * DeployCatalogue.RivalRoom + DeployCatalogue.RivalRoomBase),
                Security = r.Startups ? DeployCatalogue.RivalSecurityStartup : Clamp(DeployCatalogue.RivalSecurity + rep / 2, 0, 1000),
                Price = SectorRules.PriceAppeal(r.Tier, md.Going)
            };
        }

        /// <summary>
        /// The thousandths of its result a rival product loses for going without a new feature, by the player's rule: nothing for 90 days after its last, then a
        /// little a day, an AI model faster.
        /// </summary>
        public static int RivalDrift(RivalProduct r, int day) =>
            Math.Min(DeployCatalogue.DriftMost, Math.Max(0, day - r.LastShip - DeployCatalogue.DriftFree) * (IsModel(r) ? DeployCatalogue.DriftPerDayModel : DeployCatalogue.DriftPerDay));

        /// <summary>A rival product's result at a brief on a day, thousandths: the player's rule on its marks and its drift, and no shortfall of support.</summary>
        public static int RivalPerf(RivalProduct r, SectorFile f, DeployBrief b, int day) => PerfOf(Perf0(RivalMarks(r, f), b), RivalDrift(r, day), 0);

        /// <summary>True when a rival product could serve a brief: sold to businesses, and its accuracy at 60 per cent of what the brief asks or better.</summary>
        public static bool RivalMeets(RivalProduct r, SectorFile f, DeployBrief b)
        {
            return Serves(r) && (long)RivalMarks(r, f).Accuracy * 1000 >= (long)b.Need[(int)DeployMark.Accuracy] * DeployCatalogue.IncumbentAccuracy;
        }

        // Which pair a client and a lane make, for the dice: a department's and a company's never share one.
        private static int PairOf(DeployClass cls, DeployLane lane) => (int)cls * 2 + (int)lane;

        /// <summary>
        /// The rival product that already serves a client in the brief's lane, or null: a pair has one 40 per cent of the time by a hash, and the product is the one of those that meet the brief with
        /// the highest hash for the pair, so a small change in the rivals leaves the pair as it was. An own business has none. Null with the rival side off (<paramref name="f"/> null).
        /// </summary>
        public static RivalProduct Incumbent(SectorFile f, DeployClass cls, int client, DeployBrief b, int day)
        {
            if (f == null || b == null || cls == DeployClass.Own || f.Rivals.Count == 0)
            {
                return null;
            }
            int pair = PairOf(cls, b.Lane);
            if (TechRandom.Mille(DeployCatalogue.WorldSeed, client, pair, StreamIncumbent) >= DeployCatalogue.IncumbentChance)
            {
                return null;
            }
            return Strongest(f, cls, client, b, pair);
        }

        // The rival product that meets the brief with the highest hash for the pair, or null.
        private static RivalProduct Strongest(SectorFile f, DeployClass cls, int client, DeployBrief b, int pair)
        {
            RivalProduct best = null;
            uint bestScore = 0;
            for (int i = 0; i < f.Rivals.Count && i < SectorCatalogue.RivalProductsMost; i++)
            {
                RivalProduct r = f.Rivals[i];
                if (!RivalMeets(r, f, b))
                {
                    continue;
                }
                uint score = TechRandom.Hash(DeployCatalogue.WorldSeed, r.Id, client, pair);
                if (best == null || score > bestScore)
                {
                    best = r;
                    bestScore = score;
                }
            }
            return best;
        }

        /// <summary>The day of its term a client's shopping window opens, by a hash of the pair: 0 to 359.</summary>
        public static int WindowOffset(DeployClass cls, int client, DeployLane lane) =>
            (int)(TechRandom.Hash(DeployCatalogue.WorldSeed, client, PairOf(cls, lane), StreamWindow) % (uint)DeployCatalogue.TermDays);

        /// <summary>The days into its term a client's window has run on a day (0 on its first day), or -1 when it is not open.</summary>
        public static int WindowPhase(DeployClass cls, int client, DeployLane lane, int day)
        {
            int term = DeployCatalogue.TermDays;
            int phase = (((day - WindowOffset(cls, client, lane)) % term) + term) % term;
            return phase < DeployCatalogue.WindowDays ? phase : -1;
        }

        public static bool InWindow(DeployClass cls, int client, DeployLane lane, int day) => WindowPhase(cls, client, lane, day) >= 0;

        /// <summary>The first day on or after a day that a client's shopping window is open, and the day it closes (the last day it is open).</summary>
        public static void Window(DeployClass cls, int client, DeployLane lane, int day, out int from, out int to)
        {
            int term = DeployCatalogue.TermDays;
            int phase = WindowPhase(cls, client, lane, day);
            if (phase >= 0)
            {
                from = day - phase;
                to = from + DeployCatalogue.WindowDays - 1;
                return;
            }
            int gap = ((WindowOffset(cls, client, lane) - day) % term + term) % term;
            from = day + gap;
            to = from + DeployCatalogue.WindowDays - 1;
        }

        /// <summary>
        /// Whether a client may be offered the player's product in a brief's lane today: nobody serves it, or its shopping window is open, or what serves it rates under 6 out of 10 by the player's
        /// rule and its own drift. With the rival side off (<paramref name="f"/> null) every client is open.
        /// </summary>
        public static bool OpenTo(SectorFile f, DeployClass cls, int client, DeployBrief b, int day)
        {
            RivalProduct r = Incumbent(f, cls, client, b, day);
            return r == null || InWindow(cls, client, b.Lane, day) || RivalPerf(r, f, b, day) < DeployCatalogue.IncumbentWeak;
        }

        /// <summary>
        /// The rival that takes a client's work when the player's offer lapses: the incumbent, or else the rival product that meets the brief with the highest
        /// hash; null when none does.
        /// </summary>
        public static RivalProduct Taker(SectorFile f, DeployClass cls, int client, DeployBrief b, int day)
        {
            if (f == null || b == null || cls == DeployClass.Own)
            {
                return null;
            }
            return Incumbent(f, cls, client, b, day) ?? Strongest(f, cls, client, b, PairOf(cls, b.Lane));
        }

        /// <summary>The rival product with an id, or null.</summary>
        public static RivalProduct RivalById(SectorFile f, int id)
        {
            for (int i = 0; f != null && i < f.Rivals.Count; i++)
            {
                if (f.Rivals[i].Id == id)
                {
                    return f.Rivals[i];
                }
            }
            return null;
        }

        /// <summary>What a deal's page says of the rivals at its client on a day. Null for an own business or with the rival side off.</summary>
        public static RivalCard CardFor(SectorFile f, Deployment d, DeployBrief b, int day)
        {
            if (f == null || b == null || d.K == DeployClass.Own)
            {
                return null;
            }
            var card = new RivalCard { Incumbent = Incumbent(f, d.K, d.Client, b, day) };
            if (card.Incumbent != null)
            {
                card.IncumbentPerf = RivalPerf(card.Incumbent, f, b, day);
                card.InWindow = InWindow(d.K, d.Client, b.Lane, day);
                Window(d.K, d.Client, b.Lane, day, out card.WindowFrom, out card.WindowTo);
            }
            for (int i = 0; i < f.Rivals.Count && i < SectorCatalogue.RivalProductsMost; i++)
            {
                RivalProduct r = f.Rivals[i];
                if (!RivalMeets(r, f, b))
                {
                    continue;
                }
                int perf = RivalPerf(r, f, b, day);
                if (card.Best == null || perf > card.BestPerf)
                {
                    card.Best = r;
                    card.BestPerf = perf;
                }
            }
            if (d.LostTo >= 0)
            {
                card.Took = RivalById(f, d.LostTo);
                card.TookPerf = card.Took != null ? RivalPerf(card.Took, f, b, day) : 0;
            }
            return card;
        }

        // ---------------------------------------------------------------- the rivals' news

        /// <summary>
        /// The day's rival news, at most one: each rival product (at most 32, from a start that moves by a hash so none always goes first) draws 6 per mille, and
        /// one that comes up signs a client (60 per
        /// cent of the time), has a good month (25) or has an incident its product did not contain (15). A good month needs its result at 7 or better by the player's rule, an incident only when its
        /// reliability fails to contain it. The client is a department or a listed company that is not one of the player's deals. False with no news today or with the rival side off.
        /// </summary>
        public static bool RivalNews(SectorFile f, DeployFile mine, int day, out DeployRivalNews news)
        {
            news = default(DeployRivalNews);
            int n = f != null ? Math.Min(f.Rivals.Count, DeployCatalogue.RivalStoryMost) : 0;
            if (n == 0)
            {
                return false;
            }
            int start = TechRandom.Mille(DeployCatalogue.WorldSeed, day, StreamStory) * n / 1000;
            for (int k = 0; k < n; k++)
            {
                int at = (start + k) % n;
                RivalProduct r = f.Rivals[at];
                if (!Serves(r) || TechRandom.Mille(DeployCatalogue.WorldSeed, r.Id, day, StreamStory) >= DeployCatalogue.RivalStoryChance)
                {
                    continue;
                }
                int roll = TechRandom.Mille(DeployCatalogue.WorldSeed, r.Id, day, StreamKind);
                int kind = roll < DeployCatalogue.RivalStorySign ? NewsSigned : roll < DeployCatalogue.RivalStorySign + DeployCatalogue.RivalStoryGood ? NewsGood : NewsHack;
                int fit = 0;
                for (int i = 0; i < DeployCatalogue.Briefs.Length; i++)
                {
                    fit += RivalMeets(r, f, DeployCatalogue.Briefs[i]) ? 1 : 0;
                }
                if (fit == 0)
                {
                    continue;
                }
                int pick = (int)(TechRandom.Hash(DeployCatalogue.WorldSeed, r.Id, day, StreamWho) % (uint)fit);
                DeployBrief b = null;
                for (int i = 0; i < DeployCatalogue.Briefs.Length && b == null; i++)
                {
                    b = RivalMeets(r, f, DeployCatalogue.Briefs[i]) && pick-- == 0 ? DeployCatalogue.Briefs[i] : null;
                }
                if (b == null || !RivalClient(f, mine, r, b, day, out int client, out string name))
                {
                    continue;
                }
                DeployMarks marks = RivalMarks(r, f);
                if (kind == NewsGood && RivalPerf(r, f, b, day) < DeployCatalogue.GoodPerf)
                {
                    continue;
                }
                if (kind == NewsHack && TechRandom.Mille(DeployCatalogue.WorldSeed, r.Id, day, StreamHack) < Contained(marks.Reliability, b.Lane))
                {
                    continue;
                }
                news = new DeployRivalNews
                {
                    Rival = at, Kind = kind, Class = b.Class == DeployClass.Department ? DeployClass.Department : DeployClass.Listed, Client = client, ClientName = name, Brief = b,
                    Variant = TechRandom.Range(DeployCatalogue.WorldSeed, r.Id, day, StreamVariant, 0, Variants - 1)
                };
                return true;
            }
            return false;
        }

        /// <summary>The chance, per mille, that an incident at a client is contained: 400 and the reliability's 60 per cent, 150 more for a Shield product, at most 950.</summary>
        public static int Contained(int reliability, DeployLane lane) => Math.Min(950, 400 + Clamp(reliability, 0, 1000) * 600 / 1000 + (lane == DeployLane.Shield ? 150 : 0));

        // A client for a rival's news: the brief's department, or a company of its trade picked by hash; not one the player has a deal with.
        private static bool RivalClient(SectorFile f, DeployFile mine, RivalProduct r, DeployBrief b, int day, out int client, out string name)
        {
            client = 0;
            name = string.Empty;
            if (b.Class == DeployClass.Department)
            {
                client = b.Id;
                name = b.Name;
                return mine == null || !Held(mine, DeployClass.Department, client, string.Empty, b.Lane, day, 0);
            }
            CompanyDef[] pool = ClientFilter.Pool(b.Trade);
            int n = 0;
            for (int i = 0; i < pool.Length; i++)
            {
                n += RivalFits(mine, pool[i], b, day) ? 1 : 0;
            }
            if (n == 0)
            {
                return false;
            }
            int at = TechRandom.Range(DeployCatalogue.WorldSeed, r.Id, day, StreamClientPick, 0, n - 1);
            for (int i = 0; i < pool.Length; i++)
            {
                if (RivalFits(mine, pool[i], b, day) && at-- == 0)
                {
                    client = pool[i].Id;
                    name = pool[i].Name;
                    return true;
                }
            }
            return false;
        }

        private static bool RivalFits(DeployFile mine, CompanyDef c, DeployBrief b, int day) =>
            (int)DeployCatalogue.SizeOf(c.Size) >= b.SizeLeast && (mine == null || !Held(mine, DeployClass.Listed, c.Id, string.Empty, b.Lane, day, 0));

        /// <summary>The share price move a piece of rival news brings a listed client, basis points: the same figures as the player's own deals.</summary>
        public static int NewsMood(int kind) => kind == NewsSigned ? DeployCatalogue.MoodSigned : kind == NewsGood ? DeployCatalogue.MoodGood : DeployCatalogue.MoodHack;
    }
}

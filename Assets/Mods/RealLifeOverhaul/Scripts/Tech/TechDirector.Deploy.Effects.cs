using System;
using System.Collections.Generic;
using System.Globalization;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// What products at work for clients do to the client and the world around it: the customers an own business gains (written through business pressure's promotion figure), the money an own
    /// business loses to an incident, the mood on a listed client's share price, the public's trust in a department, the City Ledger's stories, and the rivals' news. Under the same option as the
    /// rest: with it off nothing here moves. COST: nothing per frame; a dictionary look-up when business pressure writes a figure, and a pass over at most 64 deals on the game day.
    /// </summary>
    public sealed partial class TechDirector
    {
        private static readonly string[] StorySigned = { "reallife_dep_story_signed_1", "reallife_dep_story_signed_2", "reallife_dep_story_signed_3" };
        private static readonly string[] StoryGood = { "reallife_dep_story_good_1", "reallife_dep_story_good_2", "reallife_dep_story_good_3" };
        private static readonly string[] StoryHack = { "reallife_dep_story_hack_1", "reallife_dep_story_hack_2", "reallife_dep_story_hack_3" };
        private static readonly string[] StoryCancelled = { "reallife_dep_story_cancelled_1", "reallife_dep_story_cancelled_2" };
        private static readonly string[] RivalSigned =
            { "reallife_dep_story_rival_signed_1", "reallife_dep_story_rival_signed_2", "reallife_dep_story_rival_signed_3", "reallife_dep_story_rival_signed_4" };
        private static readonly string[] RivalGood =
            { "reallife_dep_story_rival_good_1", "reallife_dep_story_rival_good_2", "reallife_dep_story_rival_good_3", "reallife_dep_story_rival_good_4" };
        private static readonly string[] RivalHack =
            { "reallife_dep_story_rival_hack_1", "reallife_dep_story_rival_hack_2", "reallife_dep_story_rival_hack_3", "reallife_dep_story_rival_hack_4" };
        private static readonly List<DeployOwn> NoOwn = new List<DeployOwn>(0);

        // The per cent more customers each own business has from the deals at work, by place; read by the Ambient chain when business pressure writes a figure.
        private readonly Dictionary<string, int> _deployFoot = new Dictionary<string, int>(8);
        private readonly Dictionary<string, int> _deployFootNext = new Dictionary<string, int>(8);
        private readonly List<string> _deployFootChanged = new List<string>(8);

        /// <summary>The shared markets the rivals sell in, while they run (the tech markets and the rival side with them); null otherwise, and every client is open.</summary>
        private SectorFile DeployWorld => _sectorOn ? _sector : null;

        /// <summary>
        /// The per cent more customers products at work bring the business at a registration now: asked by business pressure's chain every time it writes a figure, so a look-up by place and nothing
        /// when no deal has one (the common case). Zero with the part off.
        /// </summary>
        public static int DeployFootfallOf(BuildingRegistration reg)
        {
            TechDirector d = Instance;
            if (d == null || !d._deployOn || d._deployFoot.Count == 0 || reg == null)
            {
                return 0;
            }
            return d._deployFoot.TryGetValue(TalentGame.Place(reg), out int pct) ? pct : 0;
        }

        // The own businesses a deal may be with, read once a day: those that can be written to, a loss booked at, and that sold something yesterday.
        private bool DeployOwnRead()
        {
            return DeployGame.Own(_deployOwn);
        }

        /// <summary>What an own business took yesterday over a year, cents at the start's prices; read from today's list, or from the business itself when it is not listed.</summary>
        private long DeployOwnYear(string place)
        {
            for (int i = 0; i < _deployOwn.Count; i++)
            {
                if (_deployOwn[i].Place == place)
                {
                    return _deployOwn[i].Year;
                }
            }
            return DeployGame.YearOf(TalentGame.Find(place));
        }

        /// <summary>
        /// The customers the deals at work bring each own business, worked out again; a business whose figure changed has its promotion written again at once, so the change shows the same day. With
        /// the part off the table is empty and each business that had one is written again once.
        /// </summary>
        private void DeployFootfallSync()
        {
            DeployRules.Footfalls(_deployOn ? _deploy : null, _deployFootNext);
            DeployRules.Changed(_deployFoot, _deployFootNext, _deployFootChanged);
            _deployFoot.Clear();
            foreach (KeyValuePair<string, int> now in _deployFootNext)
            {
                _deployFoot[now.Key] = now.Value;
            }
            for (int i = 0; i < _deployFootChanged.Count; i++)
            {
                bool written = false;
                try
                {
                    written = DeployBridges.Footfall != null && DeployBridges.Footfall(_deployFootChanged[i]);
                }
                catch (Exception e)
                {
                    Logger?.Error(e);
                }
                if (Verbose)
                {
                    _deployFoot.TryGetValue(_deployFootChanged[i], out int pct);
                    Logger?.Info("Tech check (deploy, footfall): " + _deployFootChanged[i] + " now " + pct.ToString(CultureInfo.InvariantCulture) + " per cent more customers"
                                 + (written ? ", written" : ", to be written on business pressure's own day") + ": PASS");
                }
            }
            _deployFootChanged.Clear();
        }

        /// <summary>
        /// Books money an own client lost to an incident (cents at the start's prices) as a running cost at the business: the rules have put it on the deal's loss already. A listed client's or a
        /// department's loss is a figure only. Returns whether money was booked.
        /// </summary>
        internal bool DeployBookLoss(Deployment d, long cents)
        {
            if (d == null || cents <= 0)
            {
                return false;
            }
            Product p = _firmsFile.ProductOf(d.ProductId);
            return d.K == DeployClass.Own && DeployGame.Loss(d.ClientPlace, Level(cents), p != null ? p.Name : string.Empty);
        }

        // ---------------------------------------------------------------- the market, the public and the paper

        // A listed client's share price moves by a mood (basis points) through the market's own tape; the deal remembers the total so a page can say how far.
        private void DeployMood(Deployment d, int bp)
        {
            int moved = DeployRules.Mood(d, bp);
            if (moved != 0)
            {
                TechBridges.Stock?.Invoke(d.Client, moved);
            }
        }

        // The public's trust moves with a department's deal (the same part and size a breach uses).
        private void DeployTrust(Deployment d, int points)
        {
            int moved = DeployRules.Trust(d, points);
            if (moved != 0)
            {
                TechBridges.Fame?.Invoke(DeployCatalogue.FamePart, moved);
            }
        }

        private void DeployStory(string[] keys, Deployment d, int day)
        {
            Product p = _firmsFile.ProductOf(d.ProductId);
            int pick = TechRandom.Range(_deploy.Seed, d.Id, day, 77, 0, keys.Length - 1);
            Story(keys[pick], "client", d.ClientName, "product", p != null ? p.Name : string.Empty);
        }

        /// <summary>A deal signed moves its client: a listed company's share price, a story in the paper for a company or a department, an own business's customers.</summary>
        private void DeploySigned(Deployment d, int day)
        {
            DeployMood(d, DeployCatalogue.MoodSigned);
            if (d.K != DeployClass.Own)
            {
                DeployStory(StorySigned, d, day);
            }
            DeployFootfallSync();
        }

        // What a month's end, or a cancellation, does to the client's side: the share price, the public's trust, the paper.
        private void DeployEffect(DeployNote n)
        {
            Deployment d = _deploy.DealOf(n.Deal);
            if (d == null)
            {
                return;
            }
            if (n.Kind == DeployRules.NoteMonth)
            {
                int average = (int)n.Amount;
                DeployMood(d, DeployRules.MonthMood(average));
                DeployTrust(d, DeployRules.MonthFame(average));
                if (average >= DeployCatalogue.StoryPerf && d.K != DeployClass.Own)
                {
                    DeployStory(StoryGood, d, n.Day);
                }
                if (Verbose)
                {
                    Logger?.Info("Tech check (deploy, day " + n.Day + "): " + d.ClientName + " month closed at " + DeployViews.Ten(average) + ", share price "
                                 + DeployViews.Bp(d.Mood) + " in all: PASS");
                }
            }
            else if (n.Kind == DeployRules.NoteHack)
            {
                DeployBookLoss(d, n.Amount);
                DeployMood(d, DeployCatalogue.MoodHack);
                DeployTrust(d, DeployCatalogue.FameHack);
                if (d.K != DeployClass.Own)
                {
                    DeployStory(StoryHack, d, n.Day);
                }
                if (Verbose)
                {
                    Logger?.Info("Tech check (deploy, day " + n.Day + "): " + d.ClientName + " was hacked through the product, the loss " + TechText.Cents(Level(n.Amount)) + ", share price "
                                 + DeployViews.Bp(d.Mood) + " in all: PASS");
                }
            }
            else if (n.Kind == DeployRules.NoteContained)
            {
                DeployBookLoss(d, n.Amount);
            }
            else if (n.Kind == DeployRules.NoteCancelled)
            {
                DeployMood(d, DeployCatalogue.MoodCancelled);
                if (d.K != DeployClass.Own)
                {
                    DeployStory(StoryCancelled, d, n.Day);
                }
            }
        }

        // The rivals' news of the day: one piece at most, for the paper and (at a listed client) the market, by the rivals' own rules and never by anything of the player's.
        private void DeployRivalDay(int day)
        {
            SectorFile world = DeployWorld;
            if (world != null && DeployRules.RivalNews(world, day, out DeployRivalNews news))
            {
                DeployRivalTell(world, news, day);
            }
        }

        // One piece of rival news told: tomorrow's paper, and the listed client's share price now. Returns the rival's product, or null when it has gone from the market.
        private RivalProduct DeployRivalTell(SectorFile world, DeployRivalNews news, int day)
        {
            RivalProduct r = news.Rival >= 0 && news.Rival < world.Rivals.Count ? world.Rivals[news.Rival] : null;
            if (r == null)
            {
                return null;
            }
            string[] keys = news.Kind == DeployRules.NewsSigned ? RivalSigned : news.Kind == DeployRules.NewsGood ? RivalGood : RivalHack;
            Story(keys[Math.Min(keys.Length - 1, Math.Max(0, news.Variant))], "client", news.ClientName, "rival", r.Called);
            int bp = DeployRules.NewsMood(news.Kind);
            if (news.Class == DeployClass.Listed && news.Client > 0)
            {
                TechBridges.Stock?.Invoke(news.Client, bp);
            }
            if (Verbose)
            {
                Logger?.Info("Tech check (deploy, day " + day + "): rival news " + news.Kind + " at " + news.ClientName + " by " + r.Called
                             + (news.Class == DeployClass.Listed ? ", share price " + DeployViews.Bp(bp) : string.Empty) + ": PASS");
            }
            return r;
        }

        // An offer that cannot be exclusive, whatever is chosen at the table: it would be signed plain.
        private bool DeployPlainOnly(Deployment d, DeployBrief b) => d.Open && b != null && (DeployRules.ExclusiveWhy(d) != 0 || DeployRules.Barred(_deploy, d.ProductId, b));

        /// <summary>What the page needs of the world outside a deal: the base the product reaches, an own business's customers and the rivals at the client.</summary>
        private DeployOutside DeployOutsideOf(Deployment d, DeployBrief b)
        {
            int day = Save != null ? Save.Day : 0;
            SectorFile world = DeployWorld;
            _deployFoot.TryGetValue(d.ClientPlace ?? string.Empty, out int foot);
            return new DeployOutside
            {
                Covered = DeployRules.CoveredYear(d.K, d.Size, d.Client, d.K == DeployClass.Own ? DeployOwnYear(d.ClientPlace) : 0), Footfall = foot, FootfallOn = DeployBridges.FootfallNow(),
                RivalsOn = world != null, Card = DeployRules.CardFor(world, d, b, day), Day = day, PlainOnly = DeployPlainOnly(d, b)
            };
        }
    }
}

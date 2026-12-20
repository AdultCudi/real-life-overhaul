using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>The files, beyond the firms', the hiring's and the startups' own, that keep a firm's data under its building's place: each is null while its part is not running.</summary>
    public sealed class MoveExtras
    {
        public ExitFile Exits;          // the firm's way to the market, its offers and its sales of shares
        public StockFile Stock;         // what the tech sector remembers of the firm's stock
        public GainFile Gains;          // the cost basis of its stake, for the tax return
        public RivalryFile Rivalry;     // what competition kept of the firm
        public FoundedFile Founded;     // the startup the player founded: its stage, co-founders and fit
        public StudioFile Studio;       // a game studio's games, drafts and engine
        public SectorFile Sector;       // what the markets keep of the firm
        public PartnerFile Partners;    // the partnerships of the firm's products, the partners asked to its desk and those that refused it
        public DeployFile Deploy;       // the products it has at work for clients
        public ResearchFile Research;   // the firm's lab: its bank, its technologies and its projects
        public SupportFile Support;     // a support company's desk, the products handed to it and its outside contracts
        public TermFile Terms;          // the contract a firm was sold on, which holds it for its buyer
    }

    /// <summary>
    /// The rest of what a move takes along. A listed firm that moved lost its way to the market, its stock record and its lock-up, since they were kept under the old building (a player: "took one
    /// of my tech firms public, moved it to another building, it went off the stock market and the 180 days to sell were lost"). Every record kept under a firm's place follows the firm here, one rule
    /// for all: the firm's record is moved to the new building; where the firm's own record went whole (or the firm at the new building was replaced), a record already at the new building is
    /// the replaced firm's and goes, else it is kept and the old one is left where it was. Game-free.
    /// </summary>
    public static partial class MoveRules
    {
        /// <summary>The firm's named manager follows it, with the firm's people.</summary>
        public static void Managers(TalentFile t, string from, string to, bool whole, bool replaced, ref MoveCount n)
        {
            if (t == null)
            {
                return;
            }
            ManagerPost a = t.ManagerAt(from), b = t.ManagerAt(to);
            if (b != null && (replaced || (whole && a != null)))
            {
                t.Managers.Remove(b);
                n.Dropped++;
                b = null;
            }
            if (a != null && b == null)
            {
                a.Place = to;
                n.Managers++;
            }
        }

        /// <summary>The recruitment office's campaigns for the old building follow (the ads do, in <see cref="Ads"/>).</summary>
        public static void Campaigns(HiringFile h, string from, string to, ref MoveCount n)
        {
            for (int i = 0; h != null && i < h.Campaigns.Count; i++)
            {
                if (h.Campaigns[i].Place == from)
                {
                    h.Campaigns[i].Place = to;
                    n.Campaigns++;
                }
            }
        }

        /// <summary>Every record of the extra files that is kept under the old building follows.</summary>
        public static void More(MoveExtras x, string from, string to, bool whole, bool replaced, ref MoveCount n)
        {
            if (x == null || string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to) || from == to)
            {
                return;
            }
            Exits(x.Exits, from, to, whole, replaced, ref n);
            Stock(x.Stock, from, to, whole, replaced, ref n);
            Gains(x.Gains, from, to, whole, replaced, ref n);
            Rivalry(x.Rivalry, from, to, whole, replaced, ref n);
            Founded(x.Founded, from, to, whole, replaced, ref n);
            Studio(x.Studio, from, to, whole, replaced, ref n);
            Sector(x.Sector, from, to, whole, replaced, ref n);
            Partners(x.Partners, from, to, whole, replaced, ref n);
            Deploy(x.Deploy, from, to, whole, replaced, ref n);
            Research(x.Research, from, to, whole, replaced, ref n);
            Support(x.Support, from, to, whole, replaced, ref n);
            Terms(x.Terms, from, to, whole, replaced, ref n);
        }

        /// <summary>
        /// The contract a firm was sold on follows it. A contract holds its firm for the buyer by the building the firm stands at: a firm that moved was held by nobody, so its contract ended as gone
        /// and the player had the sold firm back, with its price. Only a contract that still holds its firm moves; the other deals name a firm that went to its buyer long ago. The contract
        /// of a firm the move replaced names no building any more and ends as gone on its pay day, as that of a firm that closed; one that holds the firms of a joint sale goes on with the others.
        /// </summary>
        public static void Terms(TermFile f, string from, string to, bool whole, bool replaced, ref MoveCount n)
        {
            if (f == null)
            {
                return;
            }
            TermDeal a = f.BossOf(from), b = f.BossOf(to);
            if (Over(b != null, a != null, whole, replaced))
            {
                b.Leave(to);
                n.Dropped++;
                b = null;
            }
            if (a != null && b == null)
            {
                a.Move(from, to);
                n.Terms++;
            }
        }

        /// <summary>
        /// The building a part that is off still keeps the records of the firm at <paramref name="place"/> under: where the moves it has not followed began. Null when the records there are those of
        /// a firm that has since moved away, so what stands there now has none.
        /// </summary>
        public static string KeptAt(TalentFile talent, string place, int part)
        {
            for (int i = talent != null ? talent.Moves.Count - 1 : -1; i >= 0; i--)
            {
                MoveRecord r = talent.Moves[i];
                if ((r.Parts & part) != 0)
                {
                    continue;
                }
                if (r.To == place)
                {
                    place = r.From;
                }
                else if (r.From == place)
                {
                    return null;
                }
            }
            return place;
        }

        /// <summary>A support company's desk, the products handed to it and its contracts follow it; a replaced firm's at the new building go.</summary>
        public static void Support(SupportFile f, string from, string to, bool whole, bool replaced, ref MoveCount n)
        {
            if (f == null)
            {
                return;
            }
            bool atOld = f.DeskAt(from, false) != null, atNew = f.DeskAt(to, false) != null;
            for (int i = 0; i < f.Contracts.Count; i++)
            {
                atOld |= f.Contracts[i].Place == from;
                atNew |= f.Contracts[i].Place == to;
            }
            for (int i = 0; i < f.Recs.Count; i++)
            {
                atOld |= f.Recs[i].Place == from;
                atNew |= f.Recs[i].Place == to;
            }
            if (Over(atNew, atOld, whole, replaced))
            {
                for (int i = f.Desks.Count - 1; i >= 0; i--)
                {
                    if (f.Desks[i].Place == to)
                    {
                        f.Desks.RemoveAt(i);
                        n.Dropped++;
                    }
                }
                for (int i = f.Contracts.Count - 1; i >= 0; i--)
                {
                    if (f.Contracts[i].Place == to)
                    {
                        f.Contracts.RemoveAt(i);
                        n.Dropped++;
                    }
                }
                for (int i = 0; i < f.Recs.Count; i++)
                {
                    f.Recs[i].Place = f.Recs[i].Place == to ? string.Empty : f.Recs[i].Place;   // the products it answered for go back to their makers' teams
                }
                atNew = false;
            }
            if (!atOld || atNew)
            {
                return;
            }
            for (int i = 0; i < f.Desks.Count; i++)
            {
                if (f.Desks[i].Place == from)
                {
                    f.Desks[i].Place = to;
                    n.Supports++;
                }
            }
            for (int i = 0; i < f.Contracts.Count; i++)
            {
                if (f.Contracts[i].Place == from)
                {
                    f.Contracts[i].Place = to;
                    n.Supports++;
                }
            }
            for (int i = 0; i < f.Recs.Count; i++)
            {
                if (f.Recs[i].Place == from)
                {
                    f.Recs[i].Place = to;
                    n.Supports++;
                }
            }
        }

        // Whether the record at the new building is the replaced firm's, which the moved firm's record takes the place of.
        private static bool Over(bool atNew, bool atOld, bool whole, bool replaced) => atNew && (replaced || (whole && atOld));

        public static void Exits(ExitFile f, string from, string to, bool whole, bool replaced, ref MoveCount n)
        {
            if (f == null)
            {
                return;
            }
            FirmExit a = f.Exit(from, false), b = f.Exit(to, false);
            if (Over(b != null, a != null, whole, replaced))
            {
                f.Firms.Remove(b);
                n.Dropped++;
                b = null;
            }
            if (a != null && b == null)
            {
                a.Place = to;
                n.Exits++;
            }
        }

        public static void Stock(StockFile f, string from, string to, bool whole, bool replaced, ref MoveCount n)
        {
            if (f == null)
            {
                return;
            }
            bool atOld = false, atNew = false;
            for (int i = 0; i < f.Firms.Count; i++)
            {
                atOld |= f.Firms[i].Place == from;
                atNew |= f.Firms[i].Place == to;
            }
            if (Over(atNew, atOld, whole, replaced))
            {
                for (int i = f.Firms.Count - 1; i >= 0; i--)
                {
                    if (f.Firms[i].Place == to)
                    {
                        f.Firms.RemoveAt(i);
                        n.Dropped++;
                    }
                }
                atNew = false;
            }
            for (int i = 0; atOld && !atNew && i < f.Firms.Count; i++)
            {
                if (f.Firms[i].Place == from)
                {
                    f.Firms[i].Place = to;
                    n.Stocks++;
                }
            }
        }

        public static void Gains(GainFile f, string from, string to, bool whole, bool replaced, ref MoveCount n)
        {
            if (f == null)
            {
                return;
            }
            BasisLine a = f.BasisOf(from, false), b = f.BasisOf(to, false);
            if (Over(b != null, a != null, whole, replaced))
            {
                f.Basis.Remove(b);
                n.Dropped++;
                b = null;
            }
            if (a != null && b == null)
            {
                a.Place = to;
                n.Gains++;
            }
        }

        public static void Rivalry(RivalryFile f, string from, string to, bool whole, bool replaced, ref MoveCount n)
        {
            if (f == null)
            {
                return;
            }
            for (int i = 0; i < f.Recs.Count; i++)
            {
                if (f.Recs[i].CopyPlace == from)
                {
                    f.Recs[i].CopyPlace = to;
                    n.Rivalry++;
                }
            }
            RivalrySeen a = f.SeenOf(from), b = f.SeenOf(to);
            if (Over(b != null, a != null, whole, replaced))
            {
                f.Seen.Remove(b);
                n.Dropped++;
                b = null;
            }
            if (a != null && b == null)
            {
                a.Place = to;
                n.Rivalry++;
            }
            for (int i = 0; i < f.Log.Count; i++)
            {
                if (f.Log[i].Place == from)
                {
                    f.Log[i].Place = to;
                    n.Rivalry++;
                }
            }
            for (int i = 0; i < f.Bakes.Count; i++)
            {
                BakeOff bake = f.Bakes[i];
                if (bake.Place == from)
                {
                    bake.Place = to;
                    n.Rivalry++;
                }
                BakeEntry e = bake.EntryOf(from);
                if (e != null && bake.EntryOf(to) == null)
                {
                    e.Place = to;
                    n.Rivalry++;
                }
                else if (e != null)
                {
                    bake.Entries.Remove(e);   // the firm is in this bake off already, under the new place: one entry for one firm
                    n.Dropped++;
                }
            }
        }

        public static void Founded(FoundedFile f, string from, string to, bool whole, bool replaced, ref MoveCount n)
        {
            if (f == null)
            {
                return;
            }
            FoundedFirm a = f.Of(from), b = f.Of(to);
            if (Over(b != null, a != null, whole, replaced))
            {
                f.Items.Remove(b);
                n.Dropped++;
                b = null;
            }
            if (a != null && b == null)
            {
                a.Place = to;
                n.Founded++;
            }
        }

        public static void Studio(StudioFile f, string from, string to, bool whole, bool replaced, ref MoveCount n)
        {
            if (f == null)
            {
                return;
            }
            GameDraft draftA = f.DraftAt(from), draftB = f.DraftAt(to);
            StudioEngine engineA = f.EngineAt(from), engineB = f.EngineAt(to);
            if (Over(draftB != null, draftA != null, whole, replaced))
            {
                f.Drafts.Remove(draftB);
                n.Dropped++;
                draftB = null;
            }
            if (Over(engineB != null, engineA != null, whole, replaced))
            {
                f.Engines.Remove(engineB);
                n.Dropped++;
                engineB = null;
            }
            if (draftA != null && draftB == null)
            {
                draftA.Place = to;
                n.Studios++;
            }
            if (engineA != null && engineB == null)
            {
                engineA.Place = to;
                n.Studios++;
            }
            for (int i = 0; i < f.Games.Count; i++)
            {
                if (f.Games[i].Place == from)
                {
                    f.Games[i].Place = to;
                    n.Studios++;
                }
            }
            if (f.SnubUntil.TryGetValue(from, out int snub))
            {
                f.SnubUntil.Remove(from);
                if (!f.SnubUntil.ContainsKey(to))
                {
                    f.SnubUntil[to] = snub;
                }
            }
        }

        /// <summary>The firm's deals follow it; a deal of a replaced firm at the new building goes, and a deal with an own business as its client follows that business.</summary>
        public static void Deploy(DeployFile f, string from, string to, bool whole, bool replaced, ref MoveCount n)
        {
            if (f == null)
            {
                return;
            }
            bool atOld = false, atNew = false;
            for (int i = 0; i < f.Deals.Count; i++)
            {
                atOld |= f.Deals[i].Place == from;
                atNew |= f.Deals[i].Place == to;
            }
            if (Over(atNew, atOld, whole, replaced))
            {
                for (int i = f.Deals.Count - 1; i >= 0; i--)
                {
                    if (f.Deals[i].Place == to)
                    {
                        f.Deals.RemoveAt(i);
                        n.Dropped++;
                    }
                }
                atNew = false;
            }
            for (int i = 0; i < f.Deals.Count; i++)
            {
                Deployment d = f.Deals[i];
                if (atOld && !atNew && d.Place == from)
                {
                    d.Place = to;
                    n.Deploys++;
                }
                if (d.ClientPlace == from)
                {
                    d.ClientPlace = to;
                    n.Deploys++;
                }
            }
        }

        public static void Sector(SectorFile f, string from, string to, bool whole, bool replaced, ref MoveCount n)
        {
            if (f == null)
            {
                return;
            }
            SectorFirm a = f.FirmAt(from), b = f.FirmAt(to);
            if (Over(b != null, a != null, whole, replaced))
            {
                f.Firms.Remove(b);
                n.Dropped++;
                b = null;
            }
            if (a != null && b == null)
            {
                a.Place = to;
                n.Sectors++;
            }
        }

        public static void Research(ResearchFile f, string from, string to, bool whole, bool replaced, ref MoveCount n)
        {
            if (f == null)
            {
                return;
            }
            LabFirm a = f.LabAt(from), b = f.LabAt(to);
            if (Over(b != null, a != null, whole, replaced))
            {
                f.Labs.Remove(b);
                n.Dropped++;
                b = null;
            }
            if (a != null && b == null)
            {
                a.Place = to;
                n.Researches++;
            }
        }

        /// <summary>
        /// The partnerships follow the firm: its deals, the partner asked to its desk, the partners that refused and the log of deals that ended all name the new building, or a deal would find
        /// no firm at its place and end as gone, with its advance given back. The deals of a firm the move replaced stay: their products went with that firm, and they end as gone.
        /// </summary>
        public static void Partners(PartnerFile f, string from, string to, bool whole, bool replaced, ref MoveCount n)
        {
            if (f == null)
            {
                return;
            }
            for (int i = 0; i < f.Deals.Count; i++)
            {
                if (f.Deals[i].Place == from)
                {
                    f.Deals[i].Place = to;
                    n.Partners++;
                }
            }
            PartnerApproach a = f.ApproachOf(from), b = f.ApproachOf(to);
            if (Over(b != null, a != null, whole, replaced))
            {
                f.Approaches.Remove(b);
                n.Dropped++;
                b = null;
            }
            if (a != null && b == null)
            {
                a.Place = to;
                n.Partners++;
            }
            for (int i = 0; i < f.Refusals.Count; i++)
            {
                if (f.Refusals[i].Place == from)
                {
                    f.Refusals[i].Place = to;
                    n.Partners++;
                }
            }
            for (int i = 0; i < f.Log.Count; i++)
            {
                if (f.Log[i].Place == from)
                {
                    f.Log[i].Place = to;
                    n.Partners++;
                }
            }
        }

        /// <summary>
        /// A part's own files follow the moves it missed or never saw (a part that was off at the move, or a version before the part followed moves at all): each record of
        /// <see cref="TalentFile.Moves"/> the part has not followed is followed now, oldest first, but only where nothing of the player's stands at the old building any more and a business of the
        /// player's stands at the new one, or the data would be taken from a business that is there. Every record is marked, so none is looked at twice.
        /// </summary>
        public static int CatchUpMore(TalentFile talent, int part, HiringFile hiring, MoveExtras more, IReadOnlyList<BusinessNow> now, ref MoveCount n)
        {
            int followed = 0;
            for (int i = 0; talent != null && i < talent.Moves.Count; i++)
            {
                MoveRecord r = talent.Moves[i];
                if ((r.Parts & part) != 0)
                {
                    continue;
                }
                r.Parts |= part;
                bool further = false;   // another move goes on from the new building (moved, then moved again): the data goes there through it
                for (int k = i + 1; k < talent.Moves.Count; k++)
                {
                    further |= talent.Moves[k].From == r.To;
                }
                if (IndexOf(now, r.From) >= 0 || (KindAt(now, r.To) < 0 && !further))
                {
                    continue;
                }
                int before = n.Total;
                if (part == PartManagers)
                {
                    Managers(talent, r.From, r.To, r.Whole, r.Replaced, ref n);
                }
                else if (part == PartCampaigns)
                {
                    Campaigns(hiring, r.From, r.To, ref n);
                }
                else
                {
                    More(more, r.From, r.To, r.Whole, r.Replaced, ref n);
                }
                followed += n.Total > before ? 1 : 0;
            }
            return followed;
        }
    }
}

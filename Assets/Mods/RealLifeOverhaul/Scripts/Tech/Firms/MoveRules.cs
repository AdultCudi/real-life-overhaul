using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>One of the player's businesses as it stands now: its place, its firm kind (-1 for a business that is no tech firm) and its name.</summary>
    public struct BusinessNow
    {
        public string Place;
        public int Kind;
        public string Name;
    }

    /// <summary>A move the game's moving company made with the business's settings moved too: the business named <see cref="Name"/> left <see cref="From"/> for <see cref="To"/>.</summary>
    public sealed class MoveSeen
    {
        public string From = string.Empty, To = string.Empty, Name = string.Empty;
        public int Day, Hour;
    }

    /// <summary>What following a move took along, for the log.</summary>
    public struct MoveCount
    {
        public int Firm;          // the firm's own record (its founding, reputation, debt, register, takings of 30 days)
        public int Closed;        // a firm of the player's that stood at the new building before, whose business the move replaced
        public int Products, Contracts, Clients, People, Ads, Caps, CapsDropped;
        public int Managers, Campaigns;                                   // the firm's named manager, the recruitment office's campaigns
        public int Exits, Stocks, Gains, Rivalry, Founded, Studios, Sectors, Partners, Deploys, Researches, Supports;   // records of the firm's way to the market and the rest (MoveRules.More)
        public int Terms;                                                 // the contract a firm was sold on, which holds it for its buyer
        public int Dropped;                                               // records at the new building that were the replaced firm's, taken out for the moved firm's

        public int Total => Firm + Products + Contracts + Clients + People + Ads + Caps + Managers + Campaigns + Exits + Stocks + Gains + Rivalry + Founded + Studios + Sectors + Partners + Deploys
                            + Researches + Supports + Terms;
    }

    /// <summary>Whether the Tech parts follow a move now.</summary>
    public enum MoveVerdict
    {
        No = 0,      // no move of the moving company's accounts for the data, or not without doubt
        Yes = 1,
        Later = 2    // a move to a tech firm while the firms part is not running: asked again when it is
    }

    /// <summary>
    /// The game's moving company can move a business to another building of the player's, its name, type, staff and settings
    /// too (MovingServiceHelper.MoveBusiness, BizManTransfer). The Tech parts keep a business's data under its building's
    /// place key, so after such a move the firm stood at an empty building and was closed with its products. Here the data
    /// follows the move whole: the firm, its products, contracts, professionals, ads and cap table, and a contract's own
    /// client. A move is only followed when the game's own account of it says where the business went and nothing leaves a
    /// doubt; a part not running then follows it when it starts, from <see cref="TalentFile.Moves"/>. Game-free.
    /// </summary>
    public static partial class MoveRules
    {
        public const int PartPeople = 1, PartHiring = 2, PartFirms = 4, PartVenture = 8;
        // A part that has since come to follow moves too (a version before it left the move's data where it was): marked apart from the four,
        // so a save's older moves are followed by it once, when it starts.
        public const int PartManagers = 16, PartCampaigns = 32, PartExits = 64, PartStudio = 128, PartSector = 256, PartDeploy = 512, PartPartners = 1024, PartResearch = 2048, PartSupport = 4096;
        public const int PartTerms = 8192;   // the terms of sales: a firm sold on a contract is found by its building
        public const int PartsMain = 15, PartsAll = 16383;
        public const int RecordsMost = 16;   // moves kept in the save: enough to know a later one from one already followed
        public const int HopsMost = 8;       // moves in a row followed at once (moved, then moved again before the parts looked)
        public const string DoneKey = "ba:messagetype_dialog_moving_service_done";
        public const string DoneSoldKey = "ba:messagetype_dialog_moving_service_done_items_sold";
        public const string OriginField = "businessName", DestinationField = "businessName2";

        /// <summary>True for the moving company's message that a move is done (MovingServiceHelper.SendDoneMessage).</summary>
        public static bool IsDone(string key) => key == DoneKey || key == DoneSoldKey;

        /// <summary>
        /// The name and address in a composed name, "name (address)" as the game's BuildingRegistration.GetComposedName writes
        /// it for a business. False for a bare address, which is what the origin of a move reads once its business has gone.
        /// </summary>
        public static bool Composed(string composed, out string name, out string address)
        {
            name = null;
            address = null;
            if (string.IsNullOrEmpty(composed) || composed.Length < 5 || composed[composed.Length - 1] != ')')
            {
                return false;
            }
            int at = composed.LastIndexOf(" (", System.StringComparison.Ordinal);
            if (at <= 0)
            {
                return false;
            }
            name = composed.Substring(0, at);
            address = composed.Substring(at + 2, composed.Length - at - 3);
            return address.Length > 0;
        }

        public static int IndexOf(IReadOnlyList<BusinessNow> now, string place)
        {
            for (int i = 0; now != null && i < now.Count; i++)
            {
                if (now[i].Place == place)
                {
                    return i;
                }
            }
            return -1;
        }

        // A tech firm's kind at a place now, -1 for a business that is none, -2 for no business of the player's.
        private static int KindAt(IReadOnlyList<BusinessNow> now, string place)
        {
            int i = IndexOf(now, place);
            return i < 0 ? -2 : now[i].Kind;
        }

        private static void Add(List<string> into, string place)
        {
            if (!string.IsNullOrEmpty(place) && !into.Contains(place))
            {
                into.Add(place);
            }
        }

        /// <summary>
        /// The places that hold the parts' data with no business of the player's there now for it: a firm or cap table where no
        /// tech firm stands, the mod's own professionals, ads and a contract's own client where no business stands. Only these
        /// are asked about moves.
        /// </summary>
        public static void Loose(FirmsFile firms, TalentFile talent, HiringFile hiring, VentureFile venture, IReadOnlyList<BusinessNow> now, int day, List<string> into, DeployFile deploy = null)
        {
            into.Clear();
            for (int i = 0; firms != null && i < firms.Firms.Count; i++)
            {
                if (KindAt(now, firms.Firms[i].Place) < 0)
                {
                    Add(into, firms.Firms[i].Place);
                }
            }
            for (int i = 0; firms != null && i < firms.Contracts.Count; i++)
            {
                Contract w = firms.Contracts[i];
                if (w.Stage <= (int)WorkStage.Active && !string.IsNullOrEmpty(w.OwnPlace) && IndexOf(now, w.OwnPlace) < 0)
                {
                    Add(into, w.OwnPlace);
                }
            }
            for (int i = 0; talent != null && i < talent.People.Count; i++)
            {
                Profile p = talent.People[i];
                if (p.Payroll && !string.IsNullOrEmpty(p.Place) && IndexOf(now, p.Place) < 0)
                {
                    Add(into, p.Place);
                }
            }
            for (int i = 0; hiring != null && i < hiring.Ads.Count; i++)
            {
                JobAd ad = hiring.Ads[i];
                if (day <= ad.To && IndexOf(now, ad.Place) < 0)
                {
                    Add(into, ad.Place);
                }
            }
            for (int i = 0; venture != null && i < venture.Caps.Count; i++)
            {
                if (KindAt(now, venture.Caps[i].Place) < 0)
                {
                    Add(into, venture.Caps[i].Place);
                }
            }
            for (int i = 0; deploy != null && i < deploy.Deals.Count; i++)
            {
                Deployment d = deploy.Deals[i];
                if (!d.Over && !string.IsNullOrEmpty(d.ClientPlace) && IndexOf(now, d.ClientPlace) < 0)
                {
                    Add(into, d.ClientPlace);   // an own business that is a client: it follows its move too (the deal ends only when the business is gone)
                }
            }
        }

        private static bool Earlier(MoveSeen a, MoveSeen b) => a.Day < b.Day || (a.Day == b.Day && a.Hour < b.Hour);

        private static bool NotBefore(MoveSeen m, int day, int hour) => m.Day > day || (m.Day == day && m.Hour >= hour);

        /// <summary>True if a move is among those the parts have followed.</summary>
        public static bool Recorded(TalentFile talent, MoveSeen m)
        {
            for (int i = 0; talent != null && i < talent.Moves.Count; i++)
            {
                MoveRecord r = talent.Moves[i];
                if (r.From == m.From && r.To == m.To && r.Day == m.Day && r.Hour == m.Hour)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Whether the data at <paramref name="from"/> follows a move, and where to (through any moves after, to where the business stands
        /// now under its name). A firm's record follows the first move away on or after its founding, to a tech firm of its kind; one the
        /// move replaced is closed. Data with no firm's record follows only the one move away not followed yet, and only while nothing
        /// of the player's stands at the old building. <paramref name="firms"/> is null while the firms part is not running.
        /// </summary>
        public static MoveVerdict Judge(string from, IReadOnlyList<MoveSeen> seen, FirmsFile firms, TalentFile talent, IReadOnlyList<BusinessNow> now,
            out MoveSeen move, out string to)
        {
            move = null;
            to = null;
            if (string.IsNullOrEmpty(from) || seen == null)
            {
                return MoveVerdict.No;
            }
            Firm v = firms != null ? firms.FirmAt(from) : null;
            MoveSeen first = null;
            int open = 0;
            for (int i = 0; i < seen.Count; i++)
            {
                MoveSeen m = seen[i];
                if (m == null || m.From != from || m.To == from || string.IsNullOrEmpty(m.To))
                {
                    continue;
                }
                if (v != null ? m.Day < v.Founded : Recorded(talent, m))
                {
                    continue;
                }
                open++;
                if (first == null || Earlier(m, first))
                {
                    first = m;
                }
            }
            if (first == null || (v == null && open > 1))
            {
                return MoveVerdict.No;
            }
            MoveSeen at = first;
            string place = first.To;
            int here = -1;
            for (int hop = 0; hop <= HopsMost; hop++)
            {
                here = IndexOf(now, place);
                if (here >= 0 && now[here].Name == first.Name)
                {
                    break;
                }
                MoveSeen next = null;
                for (int i = 0; i < seen.Count; i++)
                {
                    MoveSeen m = seen[i];
                    if (m != null && m.From == place && m.To != place && m.Name == first.Name && NotBefore(m, at.Day, at.Hour) && (next == null || Earlier(m, next)))
                    {
                        next = m;
                    }
                }
                here = -1;
                if (next == null)
                {
                    break;
                }
                at = next;
                place = next.To;
            }
            if (here < 0 || place == from)
            {
                return MoveVerdict.No;
            }
            BusinessNow b = now[here];
            if (v != null)
            {
                Firm d = firms.FirmAt(place);
                if (b.Kind != v.Kind || KindAt(now, from) >= 0 || (d != null && d.Founded > at.Day))
                {
                    return MoveVerdict.No;
                }
            }
            else
            {
                if (IndexOf(now, from) >= 0)
                {
                    return MoveVerdict.No;
                }
                if (b.Kind >= 0 && firms == null)
                {
                    return MoveVerdict.Later;
                }
            }
            move = at;
            to = place;
            return MoveVerdict.Yes;
        }

        /// <summary>Every part given follows a move now (a null part is not running). The counts say what went.</summary>
        public static MoveCount Follow(string from, string to, FirmsFile firms, TalentFile talent, HiringFile hiring, VentureFile venture, int day, MoveExtras more = null)
        {
            var n = new MoveCount();
            if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to) || from == to)
            {
                return n;
            }
            Firms(firms, from, to, day, ref n);
            People(talent, from, to, ref n);
            Ads(hiring, from, to, ref n);
            Caps(venture, from, to, n.Firm > 0, n.Closed > 0, ref n, talent);
            Managers(talent, from, to, n.Firm > 0, n.Closed > 0, ref n);
            Campaigns(hiring, from, to, ref n);
            More(more, from, to, n.Firm > 0, n.Closed > 0, ref n);
            return n;
        }

        /// <summary>The firm, its products and contracts, and a contract's own client follow; a firm at the new building before is closed.</summary>
        public static void Firms(FirmsFile f, string from, string to, int day, ref MoveCount n)
        {
            if (f == null)
            {
                return;
            }
            Firm v = f.FirmAt(from);
            if (v != null)
            {
                Firm d = f.FirmAt(to);
                if (d != null && d != v)
                {
                    FirmsRules.Close(f, d, day);
                    n.Closed++;
                }
                v.Place = to;
                n.Firm++;
            }
            for (int i = 0; i < f.Products.Count; i++)
            {
                if (f.Products[i].Place == from)
                {
                    f.Products[i].Place = to;
                    n.Products++;
                }
            }
            for (int i = 0; i < f.Contracts.Count; i++)
            {
                Contract w = f.Contracts[i];
                if (w.Place == from)
                {
                    w.Place = to;
                    n.Contracts++;
                }
                if (w.OwnPlace == from)
                {
                    w.OwnPlace = to;
                    n.Clients++;
                }
            }
        }

        /// <summary>The professionals at the old building follow (the game's own employees are moved by the game; their files follow too).</summary>
        public static void People(TalentFile t, string from, string to, ref MoveCount n)
        {
            for (int i = 0; t != null && i < t.People.Count; i++)
            {
                if (t.People[i].Place == from)
                {
                    t.People[i].Place = to;
                    n.People++;
                }
            }
        }

        /// <summary>The player's job ads for the old building follow, so a hire starts where the business is.</summary>
        public static void Ads(HiringFile h, string from, string to, ref MoveCount n)
        {
            for (int i = 0; h != null && i < h.Ads.Count; i++)
            {
                if (h.Ads[i].Place == from)
                {
                    h.Ads[i].Place = to;
                    n.Ads++;
                }
            }
        }

        /// <summary>
        /// The cap table follows. Where the firm's record moved (<paramref name="whole"/>) it takes the place of one at the new
        /// building, and the cap table of a firm the move replaced (<paramref name="replaced"/>) goes with that firm; otherwise one
        /// already at the new building is kept and the old one is left as it is. The share options of it go with a cap table, whoever of <paramref name="people"/> holds them.
        /// </summary>
        public static void Caps(VentureFile v, string from, string to, bool whole, bool replaced, ref MoveCount n, TalentFile people = null)
        {
            if (v == null)
            {
                return;
            }
            Cap a = v.CapOf(from), b = v.CapOf(to);
            if (b != null && (replaced || (whole && a != null)))
            {
                v.Caps.Remove(b);
                StaffOptions.End(people?.People, to);
                n.CapsDropped++;
                b = null;
            }
            if (a != null && b == null)
            {
                a.Place = to;
                StaffOptions.Follow(people?.People, from, to);
                n.Caps++;
            }
            for (int i = 0; i < v.Caps.Count; i++)
            {
                // a firm a board merger folded into a cap table keeps its place in it when it moves; one the move replaced is not a site of anything any more
                Cap c = v.Caps[i];
                int k = replaced ? c.Sites.IndexOf(to) : -1;
                if (k >= 0)
                {
                    c.Sites.RemoveAt(k);
                    if (k < c.SiteDays.Count)
                    {
                        c.SiteDays.RemoveAt(k);
                    }
                }
                k = c.Sites.IndexOf(from);
                if (k >= 0 && !c.Sites.Contains(to))
                {
                    c.Sites[k] = to;
                }
            }
        }

        /// <summary>Keeps a move the parts followed, with the parts that did; the oldest goes past <see cref="RecordsMost"/>.</summary>
        public static MoveRecord Record(TalentFile talent, string from, string to, int day, int hour, int parts, bool whole, bool replaced)
        {
            if (talent == null)
            {
                return null;
            }
            for (int i = 0; i < talent.Moves.Count; i++)
            {
                MoveRecord r = talent.Moves[i];
                if (r.From == from && r.To == to && r.Day == day && r.Hour == hour)
                {
                    r.Parts |= parts & PartsAll;
                    r.Whole |= whole;
                    r.Replaced |= replaced;
                    return r;
                }
            }
            var made = new MoveRecord { From = from, To = to, Day = day, Hour = hour, Parts = parts & PartsAll, Whole = whole, Replaced = replaced };
            talent.Moves.Add(made);
            while (talent.Moves.Count > RecordsMost)
            {
                talent.Moves.RemoveAt(0);
            }
            return made;
        }

        /// <summary>
        /// A part starting follows the moves made while it was not running, oldest first, and is marked as having followed them.
        /// Pass the starting part's file (the others null). Returns the moves it followed.
        /// </summary>
        public static int CatchUp(TalentFile talent, int part, FirmsFile firms, HiringFile hiring, VentureFile venture, int day, ref MoveCount n)
        {
            int followed = 0;
            for (int i = 0; talent != null && i < talent.Moves.Count; i++)
            {
                MoveRecord r = talent.Moves[i];
                if ((r.Parts & part) != 0)
                {
                    continue;
                }
                if (part == PartFirms)
                {
                    int had = n.Firm, closed = n.Closed;
                    Firms(firms, r.From, r.To, day, ref n);
                    r.Whole |= n.Firm > had;
                    r.Replaced |= n.Closed > closed;
                }
                else if (part == PartHiring)
                {
                    Ads(hiring, r.From, r.To, ref n);
                }
                else if (part == PartVenture)
                {
                    Caps(venture, r.From, r.To, r.Whole, r.Replaced, ref n, talent);
                }
                else if (part == PartPeople)
                {
                    People(talent, r.From, r.To, ref n);
                }
                r.Parts |= part;
                followed++;
            }
            return followed;
        }

        /// <summary>
        /// The latest move the firm was recorded to have made into a place (not one that came from that place or from <paramref name="not"/>), as far back as its moves go; null for none.
        /// </summary>
        public static MoveRecord Into(TalentFile talent, string place, string not)
        {
            MoveRecord found = null;
            for (int i = 0; talent != null && i < talent.Moves.Count; i++)
            {
                MoveRecord r = talent.Moves[i];
                if (r.To == place && r.From != place && r.From != not && (found == null || r.Day > found.Day || (r.Day == found.Day && r.Hour >= found.Hour)))
                {
                    found = r;
                }
            }
            return found;
        }

        /// <summary>
        /// The buildings a firm's business stood in, from the moves recorded, newest first: the first is its place now (from the day it moved in, or as far back as the books go), each after it the
        /// place before the move that came into the one before, up to the day it moved out. The firm's statements of those days are at those addresses. <paramref name="scratch"/> holds the
        /// moves found, at least <see cref="HopsMost"/> and one more.
        /// </summary>
        public static void Spans(TalentFile talent, string place, MoveRecord[] scratch, List<StockBridges.PlaceSpan> into)
        {
            into.Clear();
            int n = 0;
            string at = place;
            int before = int.MaxValue;
            while (n < scratch.Length)
            {
                MoveRecord r = null;   // the latest move into the building before the last one found: a building it came back to is counted for each stay
                for (int i = 0; talent != null && i < talent.Moves.Count; i++)
                {
                    MoveRecord m = talent.Moves[i];
                    if (m.To == at && m.From != at && m.Day < before && (r == null || m.Day > r.Day || (m.Day == r.Day && m.Hour >= r.Hour)))
                    {
                        r = m;
                    }
                }
                if (r == null)
                {
                    break;
                }
                scratch[n++] = r;
                before = r.Day;
                at = r.From;
            }
            into.Add(new StockBridges.PlaceSpan { Place = place, From = n > 0 ? scratch[0].Day : int.MinValue, Until = int.MaxValue });
            for (int i = 0; i < n; i++)
            {
                into.Add(new StockBridges.PlaceSpan { Place = scratch[i].From, From = i + 1 < n ? scratch[i + 1].Day : int.MinValue, Until = scratch[i].Day });
            }
        }
    }
}

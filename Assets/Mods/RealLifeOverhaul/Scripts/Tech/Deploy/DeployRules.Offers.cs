using System;
using System.Collections.Generic;
using RealLifeOverhaul.Markets;

namespace RealLifeOverhaul.Tech
{
    /// <summary>The offers part of the deployments' rules: who offers a product what, the caps, exclusivity, signing, a push at the table, and the mending of the file. Game-free.</summary>
    public static partial class DeployRules
    {
        // The streams of the file's dice.
        private const int StreamChance = 91, StreamClass = 92, StreamBrief = 94, StreamClient = 95, StreamPush = 96;

        /// <summary>
        /// Which class an offer comes from, by a roll (0 to 999): an own business's share when the player has one the brief fits, a department's by
        /// the firm's name unless an audit holds public work back, else a company's.
        /// </summary>
        public static DeployClass ClassOf(int roll, int reputation, bool audit, bool hasOwn)
        {
            int own = hasOwn ? DeployCatalogue.OwnShare : 0;
            int department = audit ? 0 : Math.Min(DeployCatalogue.DepartmentMost, DeployCatalogue.DepartmentBase + Clamp(reputation, 0, 1000) / 8);
            return roll < own ? DeployClass.Own : roll < own + department ? DeployClass.Department : DeployClass.Listed;
        }

        /// <summary>
        /// The day's chance, per mille, that an eligible product of a firm is offered to a client: its base at a reputation of 500 and no sellers,
        /// lifted by the firm's name and its sellers.
        /// </summary>
        public static int OfferChance(int reputation, int selling) =>
            DeployCatalogue.OfferChance * (500 + Clamp(reputation, 0, 1000)) / 1000
            * (1000 + Math.Min(FirmsCatalogue.OfferSellingMost, Math.Max(0, selling) * FirmsCatalogue.OfferSellingPerPoint)) / 1000;

        /// <summary>The deals a product may hold: 3 and one more for each 6 features, at most 8.</summary>
        public static int PerProduct(int features) => Math.Min(DeployCatalogue.PerProductMost, DeployCatalogue.PerProductLeast + Math.Max(0, features) / DeployCatalogue.FeaturesPerExtra);

        // ---------------------------------------------------------------- who is left to ask

        /// <summary>True when a client already has the player's deal in the lane (offered or at work), or one that closed a month ago or less.</summary>
        public static bool Held(DeployFile f, DeployClass cls, int client, string clientPlace, DeployLane lane, int day, int except)
        {
            for (int i = 0; i < f.Deals.Count; i++)
            {
                Deployment d = f.Deals[i];
                if (d.Id == except || d.Class != (int)cls)
                {
                    continue;
                }
                DeployBrief b = DeployCatalogue.BriefOf(d.Brief);
                if (b == null || b.Lane != lane || (cls == DeployClass.Own ? d.ClientPlace != clientPlace : d.Client != client))
                {
                    continue;
                }
                if (!d.Over || (d.Closed > 0 && day - d.Closed < DeployCatalogue.KeepDays))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>True when an exclusive deal of the product already holds a trade (a department's deals are one trade): nobody else is offered the product there.</summary>
        public static bool Barred(DeployFile f, int productId, DeployBrief b)
        {
            for (int i = 0; i < f.Deals.Count; i++)
            {
                Deployment d = f.Deals[i];
                if (d.ProductId == productId && d.Running && d.Exclusive && Scope(d, b))
                {
                    return true;
                }
            }
            return false;
        }

        // Whether a deal and a brief are in one exclusive scope: a department's against any department's, a company's or an own business's against the same trade's.
        private static bool Scope(Deployment d, DeployBrief b)
        {
            DeployBrief of = DeployCatalogue.BriefOf(d.Brief);
            if (of == null)
            {
                return false;
            }
            bool dept = d.K == DeployClass.Department;
            return dept ? b.Class == DeployClass.Department : b.Class != DeployClass.Department && of.Trade == b.Trade;
        }

        /// <summary>Why a deal cannot be exclusive: 0 it can, 1 an own business is the owner and the deal falls back to plain, 2 a small listed company is refused.</summary>
        public static int ExclusiveWhy(Deployment d) => d.K == DeployClass.Own ? 1 : d.K == DeployClass.Listed && d.Size == (int)DeploySize.Small ? 2 : 0;

        /// <summary>The records one firm has in the file, closed ones included: the file is bound firm by firm, never as a whole.</summary>
        private static int Kept(DeployFile f, string place)
        {
            int n = 0;
            for (int i = 0; i < f.Deals.Count; i++)
            {
                n += f.Deals[i].Place == place ? 1 : 0;
            }
            return n;
        }

        private static int Open(DeployFile f, string place)
        {
            int n = 0;
            for (int i = 0; i < f.Deals.Count; i++)
            {
                n += f.Deals[i].Place == place && f.Deals[i].Open ? 1 : 0;
            }
            return n;
        }

        private static int Held(DeployFile f, string place, int productId, out int firm)
        {
            int product = 0;
            firm = 0;
            for (int i = 0; i < f.Deals.Count; i++)
            {
                Deployment d = f.Deals[i];
                if (d.Over || d.Place != place)
                {
                    continue;
                }
                firm++;
                product += d.ProductId == productId ? 1 : 0;
            }
            return product;
        }

        // ---------------------------------------------------------------- the day's offers

        /// <summary>
        /// The day's offers for the firms' products: each eligible product, by the firm's name and sellers, may be put to a client whose brief it meets on every mark. Returns how many were made.
        /// The roll is the file's own: the same seed and day give the same offers. <paramref name="world"/> is the shared market the rivals sell in: a client one of them already serves is not offered
        /// the product outside its shopping window (null: the rival side is off and every client is open).
        /// </summary>
        public static int Offers(DeployFile f, IList<DeployInput> inputs, IList<DeployOwn> own, int day, int govHold, List<DeployNote> notes, SectorFile world = null)
        {
            int made = 0;
            for (int i = 0; i < inputs.Count; i++)
            {
                DeployInput input = inputs[i];
                Product p = input.P;
                if (!Eligible(p, day) || input.Firm == null || input.Moving || Lanes(input.Firm) == 0 || Kept(f, p.Place) >= DeployCatalogue.Most)
                {
                    continue;
                }
                if (TechRandom.Mille(f.Seed, day, StreamChance, p.Id) >= OfferChance(input.Firm.Reputation, input.Selling))
                {
                    continue;
                }
                if (Open(f, p.Place) >= DeployCatalogue.OpenOffersMost)
                {
                    continue;
                }
                int product = Held(f, p.Place, p.Id, out int firm);
                if (product >= PerProduct(p.Features) || firm >= DeployCatalogue.PerFirmMost)
                {
                    continue;
                }
                Deployment deal = MakeOffer(f, input, own, day, govHold, world);
                if (deal != null)
                {
                    made++;
                    notes?.Add(new DeployNote { Deal = deal.Id, Kind = NoteOffered, Day = day });
                }
            }
            return made;
        }

        /// <summary>An offer made now for a product, whatever the day's roll: the caps and the marks still bind. Null when the product is offered to nobody (a test of Options > Tests).</summary>
        public static Deployment OfferNow(DeployFile f, DeployInput input, IList<DeployOwn> own, int day, int govHold)
        {
            Product p = input != null ? input.P : null;
            if (!Eligible(p, day) || input.Firm == null || input.Moving || Lanes(input.Firm) == 0 || Kept(f, p.Place) >= DeployCatalogue.Most || Open(f, p.Place) >= DeployCatalogue.OpenOffersMost)
            {
                return null;
            }
            int product = Held(f, p.Place, p.Id, out int firm);
            if (product >= PerProduct(p.Features) || firm >= DeployCatalogue.PerFirmMost)
            {
                return null;
            }
            // the day's roll says the class first; a test wants an offer wherever one is to be had, so the other classes follow
            int first = (int)ClassOf(TechRandom.Mille(f.Seed, day, StreamClass, p.Id), input.Firm.Reputation, govHold > day, HasOwn(own));
            for (int k = 0; k < (int)DeployClass.Count; k++)
            {
                int cls = (first + k) % (int)DeployClass.Count;
                Deployment made = MakeOffer(f, input, own, day, govHold, null, cls);
                if (made != null)
                {
                    return made;
                }
            }
            return null;
        }

        /// <summary>Whether the product meets the line of any brief its firm's lanes and its kind could take it to: what is left to say when no offer can be made is then not the marks.</summary>
        public static bool MeetsAny(DeployInput input)
        {
            int lanes = Lanes(input.Firm);
            for (int i = 0; i < DeployCatalogue.Briefs.Length; i++)
            {
                DeployBrief b = DeployCatalogue.Briefs[i];
                if ((lanes & (1 << (int)b.Lane)) != 0 && (b.Kinds & (1 << input.P.Kind)) != 0 && Meets(input.Marks, b))
                {
                    return true;
                }
            }
            return false;
        }

        private static Deployment MakeOffer(DeployFile f, DeployInput input, IList<DeployOwn> own, int day, int govHold, SectorFile world, int only = -1)
        {
            Product p = input.P;
            int lanes = Lanes(input.Firm);
            DeployClass cls = only >= 0 ? (DeployClass)only : ClassOf(TechRandom.Mille(f.Seed, day, StreamClass, p.Id), input.Firm.Reputation, govHold > day, HasOwn(own));
            if (only == (int)DeployClass.Department && govHold > day)
            {
                return null;
            }
            int count = 0;
            for (int i = 0; i < DeployCatalogue.Briefs.Length; i++)
            {
                count += Wanted(DeployCatalogue.Briefs[i], cls, lanes, p, input.Marks, own) ? 1 : 0;
            }
            if (count == 0)
            {
                return null;
            }
            int start = TechRandom.Mille(f.Seed, day, StreamBrief, p.Id) * count / 1000;
            for (int k = 0; k < count; k++)
            {
                int pick = (start + k) % count;
                DeployBrief b = null;
                for (int i = 0, n = 0; i < DeployCatalogue.Briefs.Length; i++)
                {
                    if (Wanted(DeployCatalogue.Briefs[i], cls, lanes, p, input.Marks, own) && n++ == pick)
                    {
                        b = DeployCatalogue.Briefs[i];
                        break;
                    }
                }
                if (b == null || Barred(f, p.Id, b))
                {
                    continue;
                }
                Deployment d = Client(f, input, b, cls, own, day, world);
                if (d != null)
                {
                    return d;
                }
            }
            return null;
        }

        // Whether the player has a business that sold something yesterday (the others have nothing a product could lift).
        private static bool HasOwn(IList<DeployOwn> own)
        {
            for (int i = 0; own != null && i < own.Count; i++)
            {
                if (own[i].Year > 0)
                {
                    return true;
                }
            }
            return false;
        }

        // A brief the product could be offered under for a class: its lane served by the firm, its kind taken, every mark at the offer line, and (an own client) a business of its trade.
        private static bool Wanted(DeployBrief b, DeployClass cls, int lanes, Product p, in DeployMarks m, IList<DeployOwn> own)
        {
            if ((b.Class == DeployClass.Department) != (cls == DeployClass.Department) || (lanes & (1 << (int)b.Lane)) == 0 || (b.Kinds & (1 << p.Kind)) == 0 || !Meets(m, b))
            {
                return false;
            }
            if (cls != DeployClass.Own)
            {
                return true;
            }
            if (b.Lane == DeployLane.Shield)
            {
                return false;   // nothing attacks a business of the player's that has no deal, so a security deal there could only cost it: an own business is offered growth products
            }
            for (int i = 0; own != null && i < own.Count; i++)
            {
                if (own[i].Trade == b.Trade && own[i].Year > 0)
                {
                    return true;
                }
            }
            return false;
        }

        // The client for a brief: a department is the brief's own; a listed company is picked from the trade's pool, not too small for the brief and not already held; an own business of the trade.
        private static Deployment Client(DeployFile f, DeployInput input, DeployBrief b, DeployClass cls, IList<DeployOwn> own, int day, SectorFile world)
        {
            Product p = input.P;
            var d = new Deployment { Class = (int)cls, Brief = b.Id };
            if (cls == DeployClass.Department)
            {
                if (Held(f, cls, b.Id, string.Empty, b.Lane, day, 0) || !OpenTo(world, cls, b.Id, b, day))
                {
                    return null;
                }
                d.Client = b.Id;
                d.ClientName = b.Name;
            }
            else if (cls == DeployClass.Own)
            {
                int n = 0;
                for (int i = 0; i < own.Count; i++)
                {
                    n += own[i].Trade == b.Trade && own[i].Year > 0 && !Held(f, cls, 0, own[i].Place, b.Lane, day, 0) ? 1 : 0;
                }
                if (n == 0)
                {
                    return null;
                }
                int at = TechRandom.Range(f.Seed, day, StreamClient, p.Id, 0, n - 1);
                for (int i = 0; i < own.Count; i++)
                {
                    if (own[i].Trade == b.Trade && own[i].Year > 0 && !Held(f, cls, 0, own[i].Place, b.Lane, day, 0) && at-- == 0)
                    {
                        d.ClientPlace = own[i].Place;
                        d.ClientName = own[i].Name;
                        break;
                    }
                }
            }
            else
            {
                CompanyDef[] pool = ClientFilter.Pool(b.Trade);
                int n = 0;
                for (int i = 0; i < pool.Length; i++)
                {
                    n += Fits(f, pool[i], b, day, world) ? 1 : 0;
                }
                if (n == 0)
                {
                    return null;
                }
                int at = TechRandom.Range(f.Seed, day, StreamClient, p.Id, 0, n - 1);
                for (int i = 0; i < pool.Length; i++)
                {
                    if (Fits(f, pool[i], b, day, world) && at-- == 0)
                    {
                        d.Client = pool[i].Id;
                        d.ClientName = pool[i].Name;
                        d.Size = (int)DeployCatalogue.SizeOf(pool[i].Size);
                        break;
                    }
                }
            }
            d.Id = f.Next();
            d.Place = p.Place;
            d.ProductId = p.Id;
            d.Stage = (int)DeployStage.Offered;
            d.Offered = day;
            d.OfferEnd = day + DeployCatalogue.OfferDays;
            d.Lag = LagOf(cls);
            d.Marks0 = input.Marks;
            d.Perf0 = Perf0(input.Marks, b);
            d.Perf = d.Perf0;
            d.Uplift = UpliftOf(b, d.Perf);
            d.Value = ValueOf(cls, d.Size, p.Tier, d.Perf0, b);
            f.Deals.Add(d);
            return d;
        }

        private static bool Fits(DeployFile f, CompanyDef c, DeployBrief b, int day, SectorFile world) =>
            (int)DeployCatalogue.SizeOf(c.Size) >= b.SizeLeast && !Held(f, DeployClass.Listed, c.Id, string.Empty, b.Lane, day, 0) && OpenTo(world, DeployClass.Listed, c.Id, b, day);

        // ---------------------------------------------------------------- the table

        /// <summary>
        /// Pushes for more at the table, once, by the file's dice: 15 per cent of the time the client pays 15 per cent more; otherwise a quarter of
        /// the time it walks away. Returns 1 for more, -1 for a
        /// walk (the deal is declined), 0 for no change.
        /// </summary>
        public static int Push(DeployFile f, Deployment d, int day)
        {
            int roll = TechRandom.Mille(f.Seed, d.Id, StreamPush);
            if (roll < DeployCatalogue.PushMore)
            {
                d.Value = d.Value * (1000 + DeployCatalogue.PushMoreBy) / 1000;
                return 1;
            }
            if (roll < DeployCatalogue.PushMore + (1000 - DeployCatalogue.PushMore) * DeployCatalogue.PushWalk / 1000)
            {
                Close(d, DeployStage.Declined, day);
                return -1;
            }
            return 0;
        }

        /// <summary>
        /// The offer signed at the table: its way of being paid, the exclusive and pilot choices (an exclusive deal that the class or size refuses is plain), its term from today and the first
        /// bill of a flat licence. A renewal ends the deal it renews. Other open offers of the product in an exclusive deal's scope are declined. False when it is not open or its day has passed.
        /// </summary>
        public static bool Sign(DeployFile f, Deployment d, DeployForm form, bool exclusive, bool pilot, in DeployMarks marks, int day, int cycle, Firm firm)
        {
            DeployBrief b = DeployCatalogue.BriefOf(d.Brief);
            if (!d.Open || day > d.OfferEnd || b == null)
            {
                return false;
            }
            int prepaid = 0;
            if (d.Renews > 0)
            {
                Deployment old = f.DealOf(d.Renews);
                if (old != null && old.Running)
                {
                    prepaid = Settle(old, cycle, day, firm);
                    Close(old, DeployStage.Ended, day);
                }
            }
            d.Form = (int)form;
            d.Exclusive = exclusive && ExclusiveWhy(d) == 0 && !Barred(f, d.ProductId, b);
            d.Pilot = pilot;
            d.Stage = (int)(pilot ? DeployStage.Pilot : DeployStage.Active);
            d.Start = day;
            d.End = day + DeployCatalogue.TermDays;
            d.LastBilled = day;
            d.Marks0 = marks;
            d.Perf0 = Perf0(marks, b);
            d.Perf = d.Perf0;
            d.Uplift = UpliftOf(b, d.Perf);
            d.Gave = -1;
            if (form == DeployForm.Flat)
            {
                Bill(d, b, cycle, day, firm, null, FirmsCatalogue.MonthDays - prepaid);   // paid in advance: the first month is billed at the table, less what the licence it renews paid for
            }
            if (d.Exclusive)
            {
                for (int i = 0; i < f.Deals.Count; i++)
                {
                    Deployment other = f.Deals[i];
                    if (other != d && other.Open && other.ProductId == d.ProductId && Scope(d, DeployCatalogue.BriefOf(other.Brief) ?? b))
                    {
                        Close(other, DeployStage.Declined, day);
                    }
                }
            }
            return true;
        }

        // What a renewal owes the deal it replaces when it ends it at the table. A fee for each use and a share are paid in arrears, so the days since the last bill are billed now (their last
        // month would otherwise never be paid); a flat licence was paid in advance, and the days it has paid for beyond today are returned as the number the new licence's first bill is less by.
        private static int Settle(Deployment old, int cycle, int day, Firm firm)
        {
            DeployBrief ob = DeployCatalogue.BriefOf(old.Brief);
            if (ob == null)
            {
                return 0;
            }
            if (old.Form == (int)DeployForm.Flat)
            {
                return Clamp(old.LastBilled + FirmsCatalogue.MonthDays - day, 0, FirmsCatalogue.MonthDays);
            }
            int served = Clamp(day - old.LastBilled, 0, FirmsCatalogue.MonthDays);
            if (served > 0)
            {
                Bill(old, ob, cycle, day, firm, null, served);
            }
            return 0;
        }

        /// <summary>The player declines an offer.</summary>
        public static bool Decline(Deployment d, int day)
        {
            if (!d.Open)
            {
                return false;
            }
            Close(d, DeployStage.Declined, day);
            return true;
        }

        /// <summary>The player ends a deal early: the firm's name falls and the renewal offered on it goes.</summary>
        public static bool EndEarly(DeployFile f, Deployment d, Firm firm, int day)
        {
            if (!d.Running)
            {
                return false;
            }
            d.Told |= Deployment.ToldByPlayer;
            if (firm != null)
            {
                firm.Reputation = Clamp(firm.Reputation + DeployCatalogue.LeaveReputation, 0, 1000);
            }
            Close(d, DeployStage.Ended, day);
            DeclineRenewals(f, d.Id, day);
            return true;
        }

        private static void DeclineRenewals(DeployFile f, int id, int day)
        {
            for (int i = 0; i < f.Deals.Count; i++)
            {
                if (f.Deals[i].Renews == id && f.Deals[i].Open)
                {
                    Close(f.Deals[i], DeployStage.Declined, day);
                }
            }
        }

        // A deal stops: its stage and its day; an early end moves its end up to today.
        internal static void Close(Deployment d, DeployStage stage, int day)
        {
            bool was = d.Running;
            d.Stage = (int)stage;
            d.Closed = Math.Max(1, day);
            if (was && d.End > day)
            {
                d.End = day;
            }
        }

        // ---------------------------------------------------------------- keeping the file

        /// <summary>
        /// Offers past their last day lapse, and closed deals are dropped a month after they closed, once nothing is owed on them. With the rival side on, a company's or a department's offer that
        /// nobody answered goes to the rival that serves its work, or the best that meets its brief (the offer is Lost to it, and says which); a renewal, an own business's offer and an offer with no
        /// such rival simply lapse.
        /// </summary>
        public static void Lapse(DeployFile f, int day, List<DeployNote> notes, SectorFile world = null)
        {
            for (int i = f.Deals.Count - 1; i >= 0; i--)
            {
                Deployment d = f.Deals[i];
                if (d.Open && day > d.OfferEnd)
                {
                    RivalProduct taker = d.Renews == 0 && d.K != DeployClass.Own ? Taker(world, d.K, d.Client, DeployCatalogue.BriefOf(d.Brief), d.OfferEnd) : null;
                    if (taker != null)
                    {
                        d.LostTo = taker.Id;
                        Close(d, DeployStage.Lost, day);
                        notes?.Add(new DeployNote { Deal = d.Id, Kind = NoteLost, Day = day });
                    }
                    else
                    {
                        Close(d, DeployStage.Lapsed, day);
                        notes?.Add(new DeployNote { Deal = d.Id, Kind = NoteLapsed, Day = day });
                    }
                }
                else if (d.Over && d.Owed <= 0 && d.Closed > 0 && day - d.Closed > DeployCatalogue.KeepDays)
                {
                    f.Deals.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// Mending, on every start and each day: a deal whose firm is gone is dropped, a deal whose product is gone ends quietly (an offer is declined), a record this version cannot read (an unknown
        /// brief or class) goes, and the oldest closed deals go when the file holds more than it should. Returns how many records changed.
        /// </summary>
        public static int Mend(DeployFile f, FirmsFile firms, int day)
        {
            int changed = 0;
            for (int i = f.Deals.Count - 1; i >= 0; i--)
            {
                Deployment d = f.Deals[i];
                bool unknown = DeployCatalogue.BriefOf(d.Brief) == null || d.Class < 0 || d.Class >= (int)DeployClass.Count || d.Stage < 0 || d.Stage >= (int)DeployStage.Count;
                if (unknown || firms == null || firms.FirmAt(d.Place) == null)
                {
                    f.Deals.RemoveAt(i);
                    changed++;
                    continue;
                }
                Product p = firms.ProductOf(d.ProductId);
                if (p != null || d.Over)
                {
                    continue;
                }
                Close(d, d.Open ? DeployStage.Declined : DeployStage.Ended, day);
                changed++;
            }
            var perFirm = new Dictionary<string, int>();
            for (int i = 0; i < f.Deals.Count; i++)
            {
                perFirm[f.Deals[i].Place] = (perFirm.TryGetValue(f.Deals[i].Place, out int n) ? n : 0) + 1;
            }
            foreach (KeyValuePair<string, int> firm in perFirm)
            {
                for (int count = firm.Value; count > DeployCatalogue.Most * 2; count--)   // each firm's own bound: the oldest closed deals of that firm go
                {
                    int oldest = -1;
                    for (int i = 0; i < f.Deals.Count; i++)
                    {
                        if (f.Deals[i].Place == firm.Key && f.Deals[i].Over && f.Deals[i].Owed <= 0 && (oldest < 0 || f.Deals[i].Closed < f.Deals[oldest].Closed))
                        {
                            oldest = i;
                        }
                    }
                    if (oldest < 0)
                    {
                        break;
                    }
                    f.Deals.RemoveAt(oldest);
                    changed++;
                }
            }
            return changed;
        }
    }
}

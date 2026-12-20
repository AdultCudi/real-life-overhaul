using System;
using System.Collections.Generic;
using RealLifeOverhaul.Markets;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The support companies' outside clients: the city's companies and the rivals' products that ask a support company to answer for them, the offer, the table, the end. Every roll is a hash of
    /// the file's seed, the day and the firm, so a reload gives the same offers; what a client is in itself (when it shops, the level it buys, whom it is with otherwise) is a hash of the
    /// client alone, the same in every save. Nothing here reads anything from outside the save. Game-free.
    /// </summary>
    public static partial class SupportRules
    {
        private const int StreamOffer = 101, StreamPick = 102, StreamLevel = 103, StreamWindow = 104, StreamBuys = 105, StreamRival = 107, StreamKind = 201, StreamRivalPick = 202;
        public const int WorldSeed = 52052;

        /// <summary>
        /// A month's fee for a client, cents at the start's prices: its tickets at the level (billed at the outside rate), and a retainer for the account. It is money a tech firm takes in
        /// from outside, so it stands at the income option (<see cref="TechProfitRules.OfOther"/>). What a support company bills the player's own firms is a transfer and is left
        /// (<see cref="BillDay"/>).
        /// </summary>
        public static long FeeOf(int volume, int size, int level, int term)
        {
            int l = TalentCatalogue.Clamp(level, 0, SupportCatalogue.Levels - 1), t = TalentCatalogue.Clamp(term, 0, SupportCatalogue.TermMonths.Length - 1);
            long tickets = (long)volume * FirmsCatalogue.MonthDays * SupportCatalogue.TicketFee[l] * SupportCatalogue.OutsidePremium / 1000;
            long retainer = (long)SupportCatalogue.SizeRetainer[TalentCatalogue.Clamp(size, 0, 2)] * SupportCatalogue.LevelRetainer[l] / 1000;
            return TechProfitRules.OfOther((tickets + retainer) * SupportCatalogue.TermFee[t] / 1000);
        }

        /// <summary>What an outside client pays for one ticket at a level on a year's term, cents at the start's prices, at the income option: for the Guide (the fee adds the retainer).</summary>
        public static long OutsideTicket(int level) =>
            TechProfitRules.OfOther((long)SupportCatalogue.TicketFee[TalentCatalogue.Clamp(level, 0, SupportCatalogue.Levels - 1)] * SupportCatalogue.OutsidePremium / 1000);

        /// <summary>
        /// A month of a contract, cents at the start's prices, for a page: a signed one's as it was agreed, and an offer's at what it would be signed for today on the year's term it is
        /// quoted on (the income option may have moved since the client asked), so what a page says and what is signed are the same sum.
        /// </summary>
        public static long FeeNow(SupportContract c) => c == null ? 0 : c.Open ? FeeOf(c.Volume, c.Size, c.Level, 1) : c.Fee;

        /// <summary>Whether a client is shopping for a provider on a day: a window of a few days in each cycle, placed by a hash of the client.</summary>
        public static bool Shopping(int kind, int client, int day)
        {
            int cycle = SupportCatalogue.WindowCycle;
            int phase = (((day + (int)(TechRandom.Hash(WorldSeed, kind, client, StreamWindow) % (uint)cycle)) % cycle) + cycle) % cycle;
            return phase < SupportCatalogue.RivalWindow;
        }

        /// <summary>Whether a rival's product buys its support from outside at all, by a hash of its number, and has the customers to need it.</summary>
        public static bool BuysOutside(RivalProduct r) =>
            r != null && r.Customers >= SupportCatalogue.RivalLeast && TechRandom.Mille(WorldSeed, r.Id, 0, StreamBuys) < SupportCatalogue.RivalShare;

        /// <summary>The tickets a day a rival's product raises.</summary>
        public static int RivalVolume(RivalProduct r) =>
            (int)Math.Max(SupportCatalogue.RivalTicketsLeast, Math.Min(SupportCatalogue.RivalTicketsMost, r.Customers * SupportCatalogue.RivalTicketsPerThousand / 1000));

        /// <summary>The size of a rival product's account by its customers.</summary>
        public static int RivalSize(RivalProduct r) => r.Customers >= 20000 ? 2 : r.Customers >= 3000 ? 1 : 0;

        /// <summary>The size of a company of the city's: 0 small, 1 mid-sized, 2 large (the market catalogue writes large first).</summary>
        public static int SizeOf(MarketSize s) => 2 - (int)s;

        /// <summary>True if a contract holds its client: an offer or a contract at work with it, or one that ended or was lost lately.</summary>
        public static bool Holds(SupportFile f, int kind, int client, int day)
        {
            for (int i = 0; i < f.Contracts.Count; i++)
            {
                SupportContract c = f.Contracts[i];
                if (c.Kind != kind || c.Client != client)
                {
                    continue;
                }
                if (c.Open || c.Running)
                {
                    return true;
                }
                int left = c.Stage == (int)SupportStage.Lapsed || c.Stage == (int)SupportStage.Declined ? c.OfferEnd : c.End;
                if (day - left < SupportCatalogue.OwnRepeat)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>How many of a firm's contracts are offered and how many at work.</summary>
        public static void CountAt(SupportFile f, string place, out int offered, out int running)
        {
            offered = running = 0;
            for (int i = 0; i < f.Contracts.Count; i++)
            {
                SupportContract c = f.Contracts[i];
                if (c.Place == place)
                {
                    offered += c.Open ? 1 : 0;
                    running += c.Running ? 1 : 0;
                }
            }
        }

        /// <summary>
        /// A day of offers. Offers that were not answered in time lapse (the client stays with the provider it has: <see cref="ProviderOf"/>); each support company with a team may be asked for
        /// a contract by one client that is shopping, at a chance that rises with its name, and the day's notes say who asked; the oldest records of the ended are dropped.
        /// <paramref name="world"/> is the rivals' file, null with their side off.
        /// </summary>
        public static void Offers(SupportFile f, SectorFile world, IReadOnlyList<SupportProvider> providers, int day, SupportDay into)
        {
            for (int i = 0; i < f.Contracts.Count; i++)
            {
                SupportContract c = f.Contracts[i];
                if (c.Open && day > c.OfferEnd)
                {
                    c.Stage = (int)SupportStage.Lapsed;
                    c.LostTo = ProviderOf(c.Kind, c.Client, day);
                }
            }
            for (int pi = 0; pi < providers.Count; pi++)
            {
                SupportProvider pv = providers[pi];
                if (!pv.Support || pv.Crew.AgentDays == 0)
                {
                    continue;
                }
                CountAt(f, pv.Place, out int offered, out int running);
                if (offered >= SupportCatalogue.OffersMost || running >= SupportCatalogue.ContractsMost)
                {
                    continue;
                }
                int placeKey = TechRandom.Of(pv.Place);
                int chance = SupportCatalogue.OfferChance + SupportCatalogue.OfferNameLift * (TalentCatalogue.Clamp(pv.Name, 0, 1000) - 500) / 500;
                if (TechRandom.Mille(f.Seed, day, placeKey, StreamOffer) >= Math.Max(SupportCatalogue.OfferChanceLeast, chance))
                {
                    continue;
                }
                SupportContract made = Make(f, world, pv, placeKey, day, false);
                if (made != null)
                {
                    into?.Notes.Add(new SupportDay.Note { Kind = SupportDay.NoteOffer, Contract = made.Id, Place = pv.Place });
                }
            }
            Trim(f, providers);
        }

        // A rival's product that is no longer sold takes its contract with it: the days served are billed and the contract ends; an open offer of its goes.
        private static void Gone(SupportFile f, SectorFile world, int day, SupportDay into)
        {
            if (world == null || world.Rivals.Count == 0)
            {
                return;   // the rivals' side is off, or not read yet: nothing is known to be gone
            }
            for (int i = 0; i < f.Contracts.Count; i++)
            {
                SupportContract c = f.Contracts[i];
                if (c.Kind != 1 || !(c.Open || c.Running) || RivalOf(world, c.Client) != null)
                {
                    continue;
                }
                if (c.Open)
                {
                    c.Stage = (int)SupportStage.Lapsed;
                    c.OfferEnd = Math.Min(c.OfferEnd, day);
                    continue;
                }
                EndEarly(c, day);
                into.Notes.Add(new SupportDay.Note { Kind = SupportDay.NoteGone, Contract = c.Id, Place = c.Place });
            }
        }

        // What an ended contract still owes for the days served (the owner ended it, or its client is sold no more) goes on the bills of the first day its firm is read: a day's bills are the
        // only way a client's money is booked, and until then the sum is on the contract, in the save too.
        private static void Settle(SupportFile f, IReadOnlyList<SupportProvider> providers, int day, SupportDay into)
        {
            for (int i = 0; i < f.Contracts.Count; i++)
            {
                SupportContract c = f.Contracts[i];
                for (int pi = 0; pi < providers.Count && c.Stage == (int)SupportStage.Ended && c.Owed > 0; pi++)
                {
                    if (providers[pi].Place == c.Place)
                    {
                        Bill(c, day, into);
                    }
                }
            }
        }

        /// <summary>
        /// One offer at a firm from a client picked by the dice among those that are shopping and not held. On one day in three of those a firm is asked on, the asker is a rival's product
        /// if any of them is shopping and free (each is tried in turn from the one the dice picked: they are few); otherwise it is a company of the city's, in six picks, so a day often
        /// brings none. With <paramref name="anyTime"/> (a test's) the shopping windows are left aside and every client is tried in turn from the one the dice picked, so there is an offer
        /// unless no client at all is free.
        /// </summary>
        public static SupportContract Make(SupportFile f, SectorFile world, SupportProvider pv, int placeKey, int day, bool anyTime)
        {
            int cities = MarketCatalogue.All.Length;
            int rivals = world != null ? Math.Min(world.Rivals.Count, SectorCatalogue.RivalProductsMost) : 0;
            int total = cities + rivals;
            if (total == 0)
            {
                return null;
            }
            if (anyTime)
            {
                int first = TechRandom.Range(f.Seed, day, placeKey, StreamPick, 0, total - 1);
                for (int tries = 0; tries < total; tries++)
                {
                    SupportContract c = Ask(f, world, pv, (first + tries) % total, cities, day, true);
                    if (c != null)
                    {
                        return c;
                    }
                }
                return null;
            }
            if (rivals > 0 && TechRandom.Mille(f.Seed, day, placeKey, StreamKind) < SupportCatalogue.RivalAsks)
            {
                int first = TechRandom.Range(f.Seed, day, placeKey, StreamRivalPick, 0, rivals - 1);
                for (int tries = 0; tries < rivals; tries++)
                {
                    SupportContract c = Ask(f, world, pv, cities + (first + tries) % rivals, cities, day, false);
                    if (c != null)
                    {
                        return c;
                    }
                }
            }
            for (int tries = 0; cities > 0 && tries < 6; tries++)
            {
                SupportContract c = Ask(f, world, pv, TechRandom.Range(f.Seed, day, placeKey, StreamPick + tries * 7, 0, cities - 1), cities, day, false);
                if (c != null)
                {
                    return c;
                }
            }
            return null;
        }

        // The offer of the client at a place in the list (the city's companies first, then the rivals' products), or null when it is no client, is not shopping today or is held already.
        private static SupportContract Ask(SupportFile f, SectorFile world, SupportProvider pv, int at, int cities, int day, bool anyTime)
        {
            SupportContract c;
            if (at < cities)
            {
                CompanyDef def = MarketCatalogue.All[at];
                if (!CityClient(def) || (!anyTime && !Shopping(0, def.Id, day)) || Holds(f, 0, def.Id, day))
                {
                    return null;
                }
                int size = SizeOf(def.Size);
                c = new SupportContract
                {
                    Kind = 0, Client = def.Id, Name = def.Name, Segment = size == 0 ? SupportCatalogue.SegmentBusinesses : SupportCatalogue.SegmentCompanies, Size = size, Customers = 0,
                    Volume = SupportCatalogue.SizeTickets[size]
                };
            }
            else
            {
                RivalProduct r = world.Rivals[at - cities];
                if (!BuysOutside(r) || (!anyTime && !Shopping(1, r.Id, day)) || Holds(f, 1, r.Id, day))
                {
                    return null;
                }
                c = new SupportContract
                {
                    Kind = 1, Client = r.Id, Name = r.Called, Segment = SectorRules.BuyersOf(r.Market), Size = RivalSize(r), Customers = (int)Math.Min(int.MaxValue, r.Customers),
                    Volume = RivalVolume(r)
                };
            }
            c.Level = ClientLevel(c.Kind, c.Client, c.Size);   // the level it buys wherever it is
            c.Id = f.Next();
            c.Place = pv.Place;
            c.Stage = (int)SupportStage.Offered;
            c.Offered = day;
            c.OfferEnd = day + SupportCatalogue.OfferDays;
            c.Months = SupportCatalogue.TermMonths[1];
            c.Fee = FeeOf(c.Volume, c.Size, c.Level, 1);
            f.Contracts.Add(c);
            return c;
        }

        /// <summary>An offer now, at a firm, whatever the dice and the shopping windows say (a test's). Null when no client is free to ask.</summary>
        public static SupportContract OfferNow(SupportFile f, SectorFile world, SupportProvider pv, int day) => Make(f, world, pv, TechRandom.Of(pv.Place), day, true);

        // The ended, lost, lapsed and declined records beyond what a firm keeps go, the oldest first (the records of a firm that is no support company any more go in Mend).
        private static void Trim(SupportFile f, IReadOnlyList<SupportProvider> providers)
        {
            for (int pi = 0; pi < providers.Count; pi++)
            {
                string place = providers[pi].Place;
                int over = -SupportCatalogue.RecordsMost;
                for (int i = 0; i < f.Contracts.Count; i++)
                {
                    over += f.Contracts[i].Place == place ? 1 : 0;
                }
                for (int i = 0; i < f.Contracts.Count && over > 0; i++)
                {
                    SupportContract c = f.Contracts[i];
                    if (c.Place == place && !c.Open && !c.Running)
                    {
                        f.Contracts.RemoveAt(i--);
                        over--;
                    }
                }
            }
        }

        // ---------------------------------------------------------------- the table

        /// <summary>The reason a contract cannot be signed now (the end of a text key), or null. <paramref name="agentDays"/>: the time of the firm's agents (Crew.AgentDays).</summary>
        public static string CannotSign(SupportFile f, SupportContract c, int agentDays, int day)
        {
            if (c == null || !c.Open)
            {
                return "gone";
            }
            if (day > c.OfferEnd)
            {
                return "late";
            }
            CountAt(f, c.Place, out _, out int running);
            if (running >= SupportCatalogue.ContractsMost)
            {
                return "full";
            }
            return agentDays <= 0 ? "nobody" : null;
        }

        /// <summary>
        /// True when a team has the time for a client beside what is asked of it already: with the client's tickets in the pool it still answers the share the client's level promises.
        /// </summary>
        public static bool Keeps(SupportPool pool, SupportContract c)
        {
            if (pool == null || c == null)
            {
                return false;
            }
            long demand = pool.Demand + Demand(c.Volume * 1000L, c.Level, pool.Cut);
            return demand <= 0 || pool.Capacity * 1000 / demand >= SupportCatalogue.ServiceFloor[TalentCatalogue.Clamp(c.Level, 0, SupportCatalogue.Levels - 1)];
        }

        /// <summary>The level a contract is signed at by the talks' choice: 0 as the client asked, 1 a level up, 2 a level down, held to the levels there are.</summary>
        public static int LevelStep(int asked, int step) => TalentCatalogue.Clamp(asked + (step == 1 ? 1 : step == 2 ? -1 : 0), 0, SupportCatalogue.Levels - 1);

        /// <summary>Signs an offer on a term (an index of <see cref="SupportCatalogue.TermMonths"/>) and, if the player says, at another level.</summary>
        public static void Sign(SupportContract c, int term, int level, int day)
        {
            int t = TalentCatalogue.Clamp(term, 0, SupportCatalogue.TermMonths.Length - 1);
            c.Level = TalentCatalogue.Clamp(level, 0, SupportCatalogue.Levels - 1);
            c.Months = SupportCatalogue.TermMonths[t];
            c.Fee = FeeOf(c.Volume, c.Size, c.Level, t);
            c.Stage = (int)SupportStage.Active;
            c.Start = day;
            c.End = day + c.Months * FirmsCatalogue.MonthDays;
            c.LastBill = day;
            c.Owed = 0;
            c.Missed = 0;
            c.Told = 0;
        }

        /// <summary>Turns an offer down: the client stays with the provider it has.</summary>
        public static void Decline(SupportContract c, int day)
        {
            c.Stage = (int)SupportStage.Declined;
            c.OfferEnd = Math.Min(c.OfferEnd, day);   // the day it was answered: the client does not ask again for a while from here
            c.LostTo = ProviderOf(c.Kind, c.Client, day);
        }

        /// <summary>A contract at work ends before its term and the client leaves. What it owes for the days served stays on it, and the firm's next day bills it (<see cref="Settle"/>).</summary>
        public static void EndEarly(SupportContract c, int day)
        {
            c.Stage = (int)SupportStage.Ended;
            c.End = day;
        }

        /// <summary>The name a firm gains or loses by how a contract ended, thousandths: a good term run out, a client lost, one ended early.</summary>
        public static int NameFor(int note) =>
            note == SupportDay.NoteLost ? -SupportCatalogue.NameLost : note == SupportDay.NoteEnded ? SupportCatalogue.NameGood : 0;
    }
}

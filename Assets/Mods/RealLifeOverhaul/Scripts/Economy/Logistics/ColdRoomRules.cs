using System;
using System.Collections.Generic;
using RealLifeOverhaul.Utilities;

namespace RealLifeOverhaul.Economy
{
    /// <summary>One cold room's whole record at one warehouse or factory: its size and temperature, its last service and any breakdown.</summary>
    public sealed class ColdRoom
    {
        public int Size;          // 0 none, then ColdRoomRules.FloorShare's steps
        public bool Frozen;       // frozen, else chilled
        public int Built;         // the day it was fitted out
        public int Serviced;      // the day it was last serviced (its fitting out counts)
        public int BrokenUntil;   // the first day it works again after a failure; 0 or a day not after today when it works
        public int Failed;        // the day it last failed; 0 when it never did
        public int Told;          // the last day a notice of its breakdown or its cut was given (not a state of the room: stops a second notice that day)
        public int Paid;          // the last day its day was looked at: the failure's roll, and the day before's electricity where the city's power bill does not carry it
        public int Looked = -1;   // not saved: the absolute game hour it was last looked at
        public bool Cut;          // not saved: its power was cut at that look, so the cut is told once
    }

    /// <summary>What a place's cold room keeps cold now: its pieces (0 for a room that has failed or whose power is cut) and whether it is frozen.</summary>
    public struct ColdCover
    {
        public int Pieces;
        public bool Frozen;
    }

    /// <summary>
    /// Cold rooms at the player's warehouses and factories, and the rules around them: how many pieces a room keeps cold by its floor, what
    /// the fitting out and the electricity cost, how often it wants servicing and how it fails, how much room a raw ingredient takes against a
    /// finished piece, and how much more an industrial fridge keeps at a warehouse or a factory than at a shop. Whole numbers and a fixed hash, so
    /// a room is the same on every machine. Game-free; checked offline (EconomyCheck, LogisticsChecks.Cold.cs).
    /// </summary>
    public static class ColdRoomRules
    {
        public const int Sizes = 5;                    // none, then four steps of the floor
        public const int PiecesPerSqm = 150;           // pieces of finished goods a square metre of shelving to the ceiling keeps cold
        public const int FitChilledCents = 6000;       // fitting out a square metre, chilled, at the start's prices
        public const int FitFrozenCents = 12000;       // and frozen
        public const int PowerChilled = 2400;          // thousandths of a kWh a square metre a day, chilled
        public const int PowerFrozen = 5000;           // and frozen
        public const int ServiceEvery = 30;            // days a room goes between services without a risk of failing
        public const int ServiceBaseCents = 3000;      // a service, at the start's prices, and
        public const int ServiceSqmCents = 150;        // so much more a square metre
        public const int RushShare = 2;                // a service of a failed room at once costs this many times a service
        public const int RepairDays = 3;               // days a failed room is out of use before it is mended by itself
        public const int FailMillePerDay = 20;         // thousandths a day of failing for each day past the service's due day
        public const int FailMilleMost = 400;          // and the most that comes to
        public const int FridgeFactor = 4;             // an industrial fridge or freezer keeps this many times as much at a warehouse or a factory (the player asked for four to five)
        public const int RivalPowerMille = 18;         // thousandths of a rival's fresh sales a day that go on cold store electricity: 0.18 kWh a piece of the day's sales at the start's price
        public const int RoomTenths = 10;              // a finished piece takes ten tenths of a place of cold room
        public const long MostTenths = 4000000000L;    // the most room shared out, tenths: beyond any building, and a share's sum stays inside a long

        /// <summary>Each size's share of the building's floor, per cent.</summary>
        public static readonly int[] FloorShare = { 0, 10, 25, 50, 100 };

        // How much cold room a raw ingredient takes against a finished piece, in tenths. A meal's ingredients are many pieces of little each: the game's salad
        // takes 400 pieces that spoil (lettuce, tomato, onion) for 200 salads, its burger 440 for 200, its pizza 500 for 200. By these weights the ingredients of
        // every recipe of the game take less room than the pieces they make (the offline check walks the recipes): leaves and vegetables 3, meat, dough, cheese
        // and potatoes 4, milk 5, butter 6. Everything else, a finished piece too, takes a whole place.
        private static readonly Dictionary<string, int> Weights = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            { "ba:itemname_lettuce", 3 }, { "ba:itemname_tomato", 3 }, { "ba:itemname_onion", 3 }, { "ba:itemname_slicedonions", 3 }, { "ba:itemname_grapes", 3 },
            { "ba:itemname_groundbeef", 4 }, { "ba:itemname_chickenbreast", 4 }, { "ba:itemname_rawsausage", 4 }, { "ba:itemname_dough", 4 },
            { "ba:itemname_cheese", 4 }, { "ba:itemname_russetpotatoes", 4 }, { "ba:itemname_milk", 5 }, { "ba:itemname_butter", 6 }
        };

        /// <summary>
        /// The share of a rival shop's sales, thousandths, that goes on the electricity of the cold store its fresh goods are kept in: its fresh share of sales times
        /// <see cref="RivalPowerMille"/>. A rival has no building of ours to fit out, so it pays as a player's room does, by what it keeps cold, and stands clear of
        /// the weekly spoilage loss (SpoilRules.RivalLoss), which a cold room would only lower.
        /// </summary>
        public static int RivalCold(string businessType) => SpoilRules.RivalFresh(businessType) * RivalPowerMille / 1000;

        /// <summary>The room a piece of a product takes in tenths of a finished piece, 10 for a finished piece or any product not listed.</summary>
        public static int Weight(string item) => item != null && Weights.TryGetValue(item, out int w) ? w : RoomTenths;

        /// <summary>Square metres of cold room at a size in a building of this floor; none below the first size's.</summary>
        public static int Sqm(int floorSqm, int size)
        {
            int i = Math.Max(0, Math.Min(Sizes - 1, size));
            return (int)((long)Math.Max(0, floorSqm) * FloorShare[i] / 100);
        }

        /// <summary>Pieces a room keeps cold at a size.</summary>
        public static int Pieces(int floorSqm, int size) => (int)Math.Min(int.MaxValue / 4, (long)Sqm(floorSqm, size) * PiecesPerSqm);

        /// <summary>The largest size a floor has: the biggest step that still comes to a square metre.</summary>
        public static int MostSize(int floorSqm)
        {
            int most = 0;
            for (int i = 1; i < Sizes; i++)
            {
                if (Sqm(floorSqm, i) > Sqm(floorSqm, most))
                {
                    most = i;
                }
            }
            return most;
        }

        /// <summary>The next size up that adds a square metre, or -1 when there is none.</summary>
        public static int NextSize(int floorSqm, int size)
        {
            for (int i = Math.Max(0, size) + 1; i < Sizes; i++)
            {
                if (Sqm(floorSqm, i) > Sqm(floorSqm, size))
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>The next size down that still comes to a square metre, or 0 when there is none (only taking the room out is left).</summary>
        public static int PreviousSize(int floorSqm, int size)
        {
            for (int i = Math.Min(Sizes - 1, size) - 1; i >= 1; i--)
            {
                int sqm = Sqm(floorSqm, i);
                if (sqm > 0 && sqm < Sqm(floorSqm, size))
                {
                    return i;
                }
            }
            return 0;
        }

        /// <summary>
        /// Cents, at the start's prices, to fit a room out from one state to another: a new room by its floor, more floor at the new temperature's rate,
        /// and a chilled room made frozen at the difference of the rates over what it has already. A smaller room or a warmer one costs nothing and gives nothing back.
        /// </summary>
        public static long FitCents(int floorSqm, int fromSize, bool fromFrozen, int toSize, bool toFrozen)
        {
            int have = Sqm(floorSqm, fromSize), want = Sqm(floorSqm, toSize);
            int rate = toFrozen ? FitFrozenCents : FitChilledCents;
            long cents = want > have ? (long)(want - have) * rate : 0L;
            if (have > 0 && toFrozen && !fromFrozen)
            {
                cents += (long)Math.Min(have, want) * (FitFrozenCents - FitChilledCents);
            }
            return cents;
        }

        /// <summary>Thousandths of a kWh a room uses in a day.</summary>
        public static long PowerMilli(int sqm, bool frozen) => (long)Math.Max(0, sqm) * (frozen ? PowerFrozen : PowerChilled);

        /// <summary>Cents of electricity for so many thousandths of a kWh at a price level, as the city's tariff counts a unit (no standing charge: the building's own meter has that).</summary>
        public static int PowerCents(long milli, int level)
        {
            long cents = (Math.Max(0L, milli) * UtilitiesCatalogue.UnitCents[0] + 500) / 1000;
            cents = cents * Math.Max(PriceRules.Least, Math.Min(PriceRules.Most, level)) / PriceRules.Start;
            return (int)Math.Min(cents, int.MaxValue / 4);
        }

        /// <summary>Cents, at the start's prices, of a service of a room of this many square metres.</summary>
        public static int ServiceCents(int sqm) => (int)Math.Min(int.MaxValue / 4, ServiceBaseCents + (long)Math.Max(0, sqm) * ServiceSqmCents);

        /// <summary>Days past the service's due day on a day; 0 while it is not due.</summary>
        public static int Overdue(ColdRoom r, int day) => Math.Max(0, day - r.Serviced - ServiceEvery);

        /// <summary>Thousandths a day that a room fails, by how long past its service it is.</summary>
        public static int FailMille(ColdRoom r, int day) => Math.Min(FailMilleMost, Overdue(r, day) * FailMillePerDay);

        /// <summary>Whether a room fails on a day: a fixed roll from the place's own seed and the day, so the same on every machine.</summary>
        public static bool Fails(ColdRoom r, int seed, int day)
        {
            int mille = FailMille(r, day);
            return mille > 0 && Roll(seed, day) % 1000 < mille;
        }

        /// <summary>Whether the room is out of use on a day (failed and not yet mended).</summary>
        public static bool Broken(ColdRoom r, int day) => r != null && r.BrokenUntil > day;

        /// <summary>
        /// Whether the goods in the room are still cold on a day: not once it has failed, but the day it fails on counts as kept. The failure is rolled in the same
        /// seconds after midnight as the stock past its life is thrown out, so the player has that day to have it serviced before the next midnight.
        /// </summary>
        public static bool Keeps(ColdRoom r, int day) => r != null && (!Broken(r, day) || r.Failed == day);

        /// <summary>
        /// Whether the room ran on a day, for that day's electricity: fitted by then, and the day not one of those from its last failure until it worked again
        /// (<see cref="ColdRoom.Failed"/> to <see cref="ColdRoom.BrokenUntil"/>, which a service brings forward to the day it is made).
        /// </summary>
        public static bool Ran(ColdRoom r, int day) => r != null && r.Size > 0 && day >= r.Built && !(r.Failed > 0 && day >= r.Failed && day < r.BrokenUntil);

        /// <summary>
        /// The day's look at a room, once a day: a room whose days out are over is mended by itself, which counts as a service, and a room past its service
        /// may fail today (<see cref="Fails"/>), out of use from today for <see cref="RepairDays"/> days. True when it failed today.
        /// </summary>
        public static bool Day(ColdRoom r, int seed, int today)
        {
            if (r.BrokenUntil > 0 && today >= r.BrokenUntil && r.Serviced < r.BrokenUntil)
            {
                r.Serviced = r.BrokenUntil;
            }
            if (Broken(r, today) || !Fails(r, seed, today))
            {
                return false;
            }
            r.Failed = today;
            r.BrokenUntil = today + RepairDays;
            return true;
        }

        /// <summary>A service: the timer starts again, and a room that has failed works again from today.</summary>
        public static void Service(ColdRoom r, int today)
        {
            if (Broken(r, today))
            {
                r.BrokenUntil = today;
            }
            r.Serviced = today;
        }

        /// <summary>The roll of a place's seed and a day, 0 to 2 billion.</summary>
        public static int Roll(int seed, int day)
        {
            unchecked
            {
                uint h = 2166136261u;
                h = (h ^ (uint)seed) * 16777619u;
                h = (h ^ (uint)day) * 16777619u;
                h ^= h >> 15;
                h *= 2246822519u;
                h ^= h >> 13;
                return (int)(h & 0x7fffffff);
            }
        }

        /// <summary>The seed of a place from its key.</summary>
        public static int Seed(string key)
        {
            unchecked
            {
                uint h = 2166136261u;
                for (int i = 0; key != null && i < key.Length; i++)
                {
                    h = (h ^ key[i]) * 16777619u;
                }
                return (int)(h & 0x7fffffff);
            }
        }

        /// <summary>The pieces an industrial fridge's or freezer's room comes to at a place: more at a warehouse or a factory (when the option is on), the game's own count at a shop.</summary>
        public static int FridgeRoom(string furniture, bool store, bool bigger)
        {
            int room = SpoilRules.ColdRoom(furniture);
            bool industrial = furniture == "ba:itemname_industrialfridge" || furniture == "ba:itemname_industrialfreezer" || furniture == "ba:itemname_smallindustrialfreezer";
            return store && bigger && industrial ? (int)Math.Min(int.MaxValue / 4, (long)room * FridgeFactor) : room;
        }

        /// <summary>
        /// Shares a place's cold room, in tenths of a finished piece, over its goods by their stock, in whole pieces, each product taking
        /// <paramref name="weights"/> tenths a piece. Every good gets the same share of its stock (so the shares are fair across a recipe's ingredients), and
        /// the room left over, a piece at a time, goes to the largest remainders (ties to the lower name), so the volumes never pass the room and no machine differs.
        /// Nothing is allocated: it runs each second for the place being settled.
        /// </summary>
        public static void ShareVolume(List<int> stock, List<int> weights, List<string> names, long roomTenths, List<int> into)
        {
            into.Clear();
            long total = 0;
            for (int i = 0; i < stock.Count; i++)
            {
                total += (long)Math.Max(0, stock[i]) * Math.Max(1, weights[i]);
            }
            roomTenths = Math.Max(0L, Math.Min(MostTenths, roomTenths));
            if (total <= roomTenths)
            {
                for (int i = 0; i < stock.Count; i++)
                {
                    into.Add(Math.Max(0, stock[i]));
                }
                return;
            }
            long used = 0;
            for (int i = 0; i < stock.Count; i++)
            {
                int got = (int)(roomTenths * Math.Max(0, stock[i]) / total);
                into.Add(got);
                used += (long)got * Math.Max(1, weights[i]);
            }
            while (true)
            {
                int best = -1;
                long bestRest = -1;
                for (int i = 0; i < stock.Count; i++)
                {
                    long share = roomTenths * Math.Max(0, stock[i]);
                    bool won = into[i] > (int)(share / total);   // each good wins at most one piece: the fractions of a share are under a piece
                    if (!won && into[i] < stock[i] && used + Math.Max(1, weights[i]) <= roomTenths
                        && (share % total > bestRest || (share % total == bestRest && string.CompareOrdinal(names[i], names[best]) < 0)))
                    {
                        best = i;
                        bestRest = share % total;
                    }
                }
                if (best < 0)
                {
                    break;
                }
                into[best]++;
                used += Math.Max(1, weights[best]);
            }
        }
    }
}

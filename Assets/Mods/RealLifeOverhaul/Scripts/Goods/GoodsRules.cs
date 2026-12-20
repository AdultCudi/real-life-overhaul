using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Goods
{
    /// <summary>
    /// The goods' arithmetic, game-free (checked by EconomyCheck): the holidays of the calendar as the year the save has them,
    /// what a good's sales are in a season and at a holiday, and which of a district's rival shops stock which good. Nothing is
    /// random and nothing is kept: a day, a year and the shops' addresses are all it takes, so every machine of a session has the same.
    /// </summary>
    public static class GoodsRules
    {
        public const int Thousand = 1000;
        public const int ValentineDay = 45;       // the day of a 365 day year Valentine's Day falls on
        public const int MothersDay = 133;        // the second Sunday of May
        public const int RunUpDays = 10;          // days of a 365 day year the shops stock up before a holiday
        public const int RunUpLeast = 2;          // days, in a short year
        public const int RunUpStart = 300;        // thousandths of the rise a holiday's first day of run-up already has
        public const int RatioLeast = 250;        // thousandths of a good's own ratio: no season and holiday take more off
        public const int RatioMost = 2500;        // thousandths of it: nor put more on
        public const int ProvidersMost = 7;       // the game's own: the most shops of a district a good is made for (Item.GetOptimalProviders)
        public const int ProvidersPrice = 1300;   // the game's own: a good is made for the square root of this over its price shops, rounded up
        public const int RivalsWide = 2;          // rival shops of a district that stock a good made for the most shops
        public const int RivalsNarrow = 1;        // rival shops of a district that stock a dearer good, made for fewer

        /// <summary>A holiday's day in a year of this many days, 1 to the year.</summary>
        public static int HolidayDay(int fromYear365, int year)
        {
            year = Math.Max(1, year);
            return Math.Max(1, Math.Min(year, (int)Math.Round(fromYear365 * (double)year / 365.0)));
        }

        /// <summary>The days of run-up before a holiday in a year of this many days.</summary>
        public static int RunUp(int year)
        {
            return Math.Max(RunUpLeast, (int)Math.Round(RunUpDays * (double)Math.Max(1, year) / 365.0));
        }

        /// <summary>
        /// How much of a holiday's rise a day of the year has, thousandths: none before the run-up, a start of it on its first day,
        /// the whole rise on the holiday itself, and none the day after.
        /// </summary>
        public static int Rise(int dayOfYear, int holiday, int year)
        {
            int run = RunUp(year);
            int from = holiday - run;
            if (dayOfYear < from || dayOfYear > holiday)
            {
                return 0;
            }
            if (dayOfYear >= holiday)
            {
                return Thousand;
            }
            return RunUpStart + (Thousand - RunUpStart) * (dayOfYear - from) / Math.Max(1, run);
        }

        /// <summary>A holiday's factor for a good, thousandths: its rise at the peak, scaled by how far into the run-up the day is.</summary>
        public static int HolidayFactor(int peak, int dayOfYear, int holiday, int year)
        {
            int rise = Rise(dayOfYear, holiday, year);
            return Thousand + (Math.Max(Thousand, peak) - Thousand) * rise / Thousand;
        }

        /// <summary>The factor on a good's own ratio on a day, thousandths: its season times its holidays, kept within the least and most.</summary>
        public static int Factor(GoodDef good, int season, int dayOfYear, int year)
        {
            long f = good.Seasons != null && season >= 0 && season < good.Seasons.Length ? good.Seasons[season] : Thousand;
            f = f * HolidayFactor(good.Valentine, dayOfYear, HolidayDay(ValentineDay, year), year) / Thousand;
            f = f * HolidayFactor(good.Mothers, dayOfYear, HolidayDay(MothersDay, year), year) / Thousand;
            return (int)Math.Max(RatioLeast, Math.Min(RatioMost, f));
        }

        /// <summary>A good's sales ratio on a day, the game's own (0.5 is half of a district's customers who want it).</summary>
        public static float Ratio(GoodDef good, int season, int dayOfYear, int year)
        {
            return good.Ratio * (long)Factor(good, season, dayOfYear, year) / 1e6f;
        }

        /// <summary>The market's price over the wholesaler's, thousandths: 4000 is four times.</summary>
        public static int Markup(GoodDef good)
        {
            return good.WholesaleCents <= 0 ? 0 : (int)(good.MarketCents * 1000L / good.WholesaleCents);
        }

        /// <summary>The holiday a day is in the run-up to or on, 0 none, 1 Valentine's Day, 2 Mother's Day.</summary>
        public static int HolidayOn(int dayOfYear, int year)
        {
            if (Rise(dayOfYear, HolidayDay(ValentineDay, year), year) > 0)
            {
                return 1;
            }
            return Rise(dayOfYear, HolidayDay(MothersDay, year), year) > 0 ? 2 : 0;
        }

        /// <summary>The shops of a district the game makes a good for, from its market price: the game's own sum (Item.GetOptimalProviders).</summary>
        public static int Providers(int marketCents)
        {
            if (marketCents <= 0)
            {
                return ProvidersMost;
            }
            return Math.Min(ProvidersMost, (int)Math.Ceiling(Math.Sqrt(ProvidersPrice * 100.0 / marketCents)));
        }

        /// <summary>
        /// How many rival shops of a district stock a good. Every shop that offers a good takes a seventh (or more) off what the
        /// district wants of it, the player's own shop too, so the rivals are few: two for a good made for seven shops, one for a
        /// dearer one. A district's demand for a good the player also sells so stays between about 40 and 70 in a hundred.
        /// </summary>
        public static int RivalCap(GoodDef good)
        {
            return Providers(good.MarketCents) >= ProvidersMost ? RivalsWide : RivalsNarrow;
        }

        /// <summary>
        /// Which of a district's shops that could sell a good stock it: the <paramref name="cap"/> with the lowest numbers made from
        /// each shop's address and the good (ties by the address), so the choice is the same at every load and on every machine, a
        /// shop keeps its range while its neighbours stay, and no good is everywhere. Their places in <paramref name="shops"/> are
        /// written to <paramref name="into"/>.
        /// </summary>
        public static void Choose(IReadOnlyList<string> shops, string good, int cap, List<int> into)
        {
            into.Clear();
            for (int pick = 0; pick < cap && pick < shops.Count; pick++)
            {
                int best = -1;
                uint low = 0;
                for (int i = 0; i < shops.Count; i++)
                {
                    if (into.Contains(i))
                    {
                        continue;
                    }
                    uint h = Hash(shops[i], good);
                    if (best < 0 || h < low || (h == low && string.CompareOrdinal(shops[i], shops[best]) < 0))
                    {
                        best = i;
                        low = h;
                    }
                }
                if (best >= 0)
                {
                    into.Add(best);
                }
            }
        }

        /// <summary>
        /// Which of a place's shelves the player buys from by hand show which goods: for each of <paramref name="goods"/> its shelf's
        /// place in the lists, or -1, written to <paramref name="into"/>. <paramref name="sells"/> is what each shelf sells now and
        /// <paramref name="shows"/> the kinds it can show (a bit for each GoodKind), both in an order that is the same on every machine.
        /// Only a shelf to spare is given, so what the place sold before still sells from at least one; a good takes one of the
        /// game's good it stands in for first (a rose a flower stand, a shake an energy drink's fridge), then any that can show it.
        /// </summary>
        public static void Stands(IReadOnlyList<string> sells, IReadOnlyList<int> shows, IReadOnlyList<GoodDef> goods, List<int> into)
        {
            into.Clear();
            for (int g = 0; g < goods.Count; g++)
            {
                into.Add(-1);
            }
            for (int pass = 0; pass < 2; pass++)
            {
                for (int g = 0; g < goods.Count; g++)
                {
                    if (into[g] >= 0 || goods[g] == null)
                    {
                        continue;
                    }
                    int bit = 1 << (int)goods[g].Kind;
                    string own = GoodsCatalogue.StandIn(goods[g]);
                    for (int i = 0; i < sells.Count && i < shows.Count; i++)
                    {
                        if ((shows[i] & bit) != 0 && !into.Contains(i) && (pass > 0 || sells[i] == own) && Spare(sells, into, i))
                        {
                            into[g] = i;
                            break;
                        }
                    }
                }
            }
        }

        // True while another shelf that is not given away sells what this one sells.
        private static bool Spare(IReadOnlyList<string> sells, List<int> given, int shelf)
        {
            for (int j = 0; j < sells.Count; j++)
            {
                if (j != shelf && sells[j] == sells[shelf] && !given.Contains(j))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// The day a good counts as last sold in a district once the goods trade in a city, from the day the save has for it
        /// (<paramref name="was"/>, 0 for never) and the newest such day of all the goods and districts: today for one never sold
        /// there. While the goods are away from a save (it was played without the mod, or with an older version) the game marks no
        /// sale, so every day is moved on by as many as the newest lies behind today: what was sold to the end counts as sold until
        /// today, what had not been sold for ten days still has not been for ten. Left as they are, three weeks away would make
        /// every good in every district a new one in the same night, each with a hype event of its own.
        /// </summary>
        public static int LastSold(int was, int newest, int today)
        {
            return was <= 0 ? today : was + Math.Max(0, today - Math.Max(newest, was));
        }

        /// <summary>True for a shop with a main good to sell (<paramref name="main"/>: its kind's, the goods among them) that is one of the goods, and none of the game's own.</summary>
        public static bool ByGoodsAlone(List<string> sells, HashSet<string> main)
        {
            bool goods = false;
            for (int i = 0; sells != null && i < sells.Count; i++)
            {
                if (sells[i] != null && main.Contains(sells[i]))
                {
                    if (!GoodsCatalogue.Is(sells[i]))
                    {
                        return false;
                    }
                    goods = true;
                }
            }
            return goods;
        }

        /// <summary>A shop's address as the rules name it: the street, a tilde and the number.</summary>
        public static string Key(string street, int number)
        {
            return (street ?? string.Empty) + "~" + number.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// A stable hash of two strings with a bar between them (FNV-1a), not string.GetHashCode, which differs between runs.
        /// Nothing is made for it: it is asked for every shop and good of a district at each day's look at the ranges.
        /// </summary>
        public static uint Hash(string a, string b)
        {
            uint h = 2166136261u;
            for (int i = 0; a != null && i < a.Length; i++)
            {
                h = (h ^ a[i]) * 16777619u;
            }
            h = (h ^ '|') * 16777619u;
            for (int i = 0; b != null && i < b.Length; i++)
            {
                h = (h ^ b[i]) * 16777619u;
            }
            return h;
        }
    }

    /// <summary>
    /// When the rivals' shops are given what they earned with the goods (GoodsGame.Earn), game-free. Once a day, on the entry the
    /// game has just written for the day: so after it has valued every shop, and before the mod's own passes take the day's costs
    /// off the entry, which wait while it is owed (Core/RivalBooks). In play that is a moment after midnight; in the game's skip of
    /// time (a night's sleep) the game's own valuing, some eighty frames, lasts well into the day. What is not given by
    /// <see cref="ToHour"/> is given up for the day, so that nothing keeps those passes waiting for good; and a pass that the next
    /// day finds under way goes no further, as its shops' last entry is another day's.
    /// </summary>
    public sealed class EarnDay
    {
        // Game hours after midnight. A skip of time runs ten game minutes a frame at the most, so the game has a hundred frames
        // until then, and the costs have two of their looks, a second apart, before midnight.
        public const int ToHour = 18;

        private const int None = int.MinValue;

        private int _done = None, _doing = None, _ready = None;

        /// <summary>The goods came to a city, by a load or by the option: the day under way stays as the game valued it.</summary>
        public void Begin(int today)
        {
            _done = today;
            _doing = _ready = None;
        }

        /// <summary>The day's ratios and ranges are made: from here on only the game's own valuing is waited for.</summary>
        public void Ready(int today)
        {
            _ready = today;
        }

        /// <summary>True while the day of the rivals' shops lacks the goods' part.</summary>
        public bool Owed(int today, int hour)
        {
            return _done != today && hour < ToHour;
        }

        /// <summary>True while nothing but the game's own valuing keeps the pass from beginning.</summary>
        public bool Waits(int today, int hour)
        {
            return Owed(today, hour) && _ready == today && _doing != today;
        }

        /// <summary>True once a day: the pass begins now.</summary>
        public bool Start(int today, int hour, bool valuing)
        {
            if (valuing || !Waits(today, hour))
            {
                return false;
            }
            _doing = today;
            return true;
        }

        /// <summary>Asked before each shop: false once the day or its hours are over, and the rest of the shops are let be.</summary>
        public bool Goes(int today, int hour)
        {
            return _doing == today && hour < ToHour;
        }

        /// <summary>The pass ended, whole or let be.</summary>
        public void Done()
        {
            _done = Math.Max(_done, _doing);
            _doing = None;
        }
    }
}

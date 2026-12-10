namespace RealLifeOverhaul.DaySeries
{
    /// <summary>
    /// The one saved daily history the money apps draw, and that Flare and the retail prices append to later. One line of the
    /// save, <see cref="Key"/>. Worth is kept in thousands of dollars so a fortune still fits a whole number. A figure this
    /// version does not know is left for whoever appends it: the ids below are the names, and a later job writes its own.
    /// </summary>
    public static class DaySeriesCatalogue
    {
        public const string Key = "reallife:dayseries";
        public const int Version = 1;
        public const int Days = 120;
        public const int LinesMost = 480;     // money, flare reach, and a retail price for each good the city sells
        public const int NoValue = int.MinValue;
        public const int LoansMost = 48;
        public const int ListMost = LinesMost * 24;   // characters of one space-separated id list in the save line: a sanity cap, far above 480 plan ids of 22 characters
        public const int WorthScale = 1000;   // one stored unit of worth is a thousand dollars

        public const string Cash = "cash";           // whole dollars of cash at the end of the day
        public const string Score = "score";         // the credit score
        public const string Fund = "fund";           // the own bank's fund, whole dollars
        public const string Customers = "bb";        // broadband customers
        public const string WorthYou = "worth.y";    // the player's worth, in thousands of dollars

        // A category's net for the day, whole dollars, money in minus money out: "cat." and CashCategory's number.
        public const string CategoryPrefix = "cat.";

        // A tycoon's worth, in thousands: "worth.t" and their index. A fortune: "worth.f" and its index.
        public const string TycoonPrefix = "worth.t";
        public const string FortunePrefix = "worth.f";

        // flare.{account}  Flare reach for one account. Flare appends this. This job does not write it.
        public const string PricePrefix = "price.";   // the player's own retail price of one good, cents. Only where they sell it. News appends it.
        public const string CityPrefix = "city.";     // the city's shop price of one good, cents, the goods the News pages follow
        public const int CityGoodsMost = 12;
        public const string Unemployment = "city.unemployment";   // the city's unemployment among its people, thousandths of the labour force, from the population. Not a good.

        public static string Price(string good)
        {
            string clean = Clean(good);
            return clean.Length == 0 ? string.Empty : PricePrefix + clean;
        }

        public static string CityPrice(string good)
        {
            string clean = Clean(good);
            return clean.Length == 0 ? string.Empty : CityPrefix + clean;
        }

        /// <summary>True for a city price line: one of the goods the News pages follow (the city's unemployment shares the prefix and is no good).</summary>
        public static bool IsCityGood(string key)
        {
            return key != null && key.Length > CityPrefix.Length && key.StartsWith(CityPrefix, System.StringComparison.Ordinal) && key != Unemployment;
        }

        public static string Category(int index) => CategoryPrefix + index.ToString(System.Globalization.CultureInfo.InvariantCulture);

        public static string Tycoon(int index) => TycoonPrefix + index.ToString(System.Globalization.CultureInfo.InvariantCulture);

        public static string Fortune(int index) => FortunePrefix + index.ToString(System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>The game's item name behind a cleaned one. Clean takes the colon out of "ba:itemname_apple", and the game
        /// knows the item only with it, so the first gap of a name with no other gap is read as that colon.</summary>
        public static string ItemName(string clean)
        {
            if (string.IsNullOrEmpty(clean))
            {
                return string.Empty;
            }
            int gap = clean.IndexOf(' ');
            return gap <= 0 || gap == clean.Length - 1 || clean.IndexOf(' ', gap + 1) >= 0 ? clean : clean.Substring(0, gap) + ":" + clean.Substring(gap + 1);
        }

        /// <summary>A name safe in the save line: the separators are dropped, and an empty name is refused.</summary>
        public static string Clean(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return string.Empty;
            }
            var chars = new char[name.Length];
            int n = 0;
            for (int i = 0; i < name.Length && n < 80; i++)
            {
                char c = name[i];
                if (c == '|' || c == ';' || c == '~' || c == ',' || c == '=' || c == ':')
                {
                    c = ' ';
                }
                chars[n++] = c;
            }
            return new string(chars, 0, n).Trim();
        }

        /// <summary>A space-separated list of ids safe in the save line: the separators are dropped like Clean does, but the length
        /// is not held to one name's 80 characters, which cut the list in the middle of an id. Only <see cref="ListMost"/> stops it, at a whole id.</summary>
        public static string CleanList(string list)
        {
            if (string.IsNullOrEmpty(list))
            {
                return string.Empty;
            }
            var chars = new char[System.Math.Min(list.Length, ListMost)];
            for (int i = 0; i < chars.Length; i++)
            {
                char c = list[i];
                chars[i] = c == '|' || c == ';' || c == '~' || c == ',' || c == '=' || c == ':' ? ' ' : c;
            }
            int n = chars.Length;
            if (n < list.Length && list[n] != ' ')
            {
                while (n > 0 && chars[n - 1] != ' ')
                {
                    n--;
                }
            }
            return new string(chars, 0, n).Trim();
        }
    }
}

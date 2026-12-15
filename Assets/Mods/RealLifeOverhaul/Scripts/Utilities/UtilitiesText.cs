using System.Collections.Generic;
using Extensions;
using Localizor;
using UI.Notification;

namespace RealLifeOverhaul.Utilities
{
    /// <summary>The utilities' words: money as the game writes it, texts with their names filled, a label and value, a notice.</summary>
    public static class UtilitiesText
    {
        public static string Money(float amount)
        {
            return amount.ToCurrencyFormat();
        }

        /// <summary>The game's culture, for counts written as the game writes them (12,500).</summary>
        public static System.Globalization.CultureInfo Culture => CultureHelper.CultureInfo ?? System.Globalization.CultureInfo.InvariantCulture;

        /// <summary>Thousandths as a percentage (231 as 23.1).</summary>
        public static string Percent(int thousandths)
        {
            return (thousandths / 10f).ToString("0.#", Culture);
        }

        public static string T(string key)
        {
            return key.GetLocalization();
        }

        /// <summary>A text with its names filled: pairs of a name and what goes in its place.</summary>
        public static string T(string key, params string[] pairs)
        {
            string text = key.GetLocalization();
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                text = text.Replace("{" + pairs[i] + "}", pairs[i + 1] ?? string.Empty);
            }
            return text;
        }

        /// <summary>A label and its value, as the game's white box writes them.</summary>
        public static string Pair(string labelKey, string value)
        {
            return T(labelKey) + " <b>" + value + "</b>";
        }

        public static void Toast(NotificationType type, string text, float seconds = 8f)
        {
            // the game localises by key: a line already built goes through a key whose text is only {text}
            Notifications.Show(type, "reallife_util_toast", new Dictionary<string, string>(1) { { "text", text } }, seconds);
        }

        /// <summary>
        /// News of the networks, which the Money switch may keep back: the line tenders, a line live or ended, a provider laying fibre.
        /// The bills and cut-offs go through <see cref="Toast"/>.
        /// </summary>
        public static void News(NotificationType type, string text, float seconds = 8f)
        {
            Notifications.Show(type, UtilitiesRules.NewsKey, new Dictionary<string, string>(1) { { "text", text } }, seconds);
        }

        public static string Service(Service service)
        {
            return T(service == Utilities.Service.Power ? "reallife_util_power" : service == Utilities.Service.Water ? "reallife_util_water" : "reallife_util_internet");
        }

        /// <summary>Who supplies an account: the city's for power and water, its own provider for the internet.</summary>
        public static string ProviderOf(Account a)
        {
            if (a.Service == Utilities.Service.Internet)
            {
                Provider p = InternetRules.Get(a.Provider);
                return p != null ? T(p.NameKey) : LeasedLineRules.Has(a) ? LineName(a) : T("reallife_net_none");   // a hall with only a leased line
            }
            return T(a.Service == Utilities.Service.Power ? "reallife_util_provider_power" : "reallife_util_provider_water");
        }

        /// <summary>Who a place's leased line is from: the rival that sells it, the player's own company, or the carriers (the line last ordered).</summary>
        public static string LineName(Account a)
        {
            int index = LeasedLineRules.OrderedIndex(a);
            Provider p = index == InternetCatalogue.OwnLineIndex ? InternetCatalogue.OwnLine : LineProviderRules.IsChallenger(index) ? InternetRules.Get(index) : null;
            return T(p != null ? p.NameKey : "reallife_net_provider_leased");
        }

        /// <summary>The line live at a place on a day in words: its speed, who sells it and what it costs a month at the level; null with none live.</summary>
        public static string LineLive(Account a, int today, int level)
        {
            int live = LeasedLineRules.LiveAt(a, today);
            if (live <= 0)
            {
                return null;
            }
            int maker = LeasedLineRules.LiveMaker(a, today);
            string speed = Gbps(LeasedLineCatalogue.Mbps[live - 1]), price = Money(LeasedLineRules.LineCents(a, today, level) / 100f);
            return maker > 0 ? T("reallife_net_line_live_by", "speed", speed, "provider", T(LineProviderCatalogue.NameKey[maker - 1]), "price", price)
                : T("reallife_net_line_live", "speed", speed, "price", price);
        }

        /// <summary>The line on its way in words (a first line being installed, or a change that takes over when it is live): speed, who, the day and the price; null with none coming.</summary>
        public static string LineComing(Account a, int today, int level)
        {
            int live = LeasedLineRules.LiveAt(a, today), ordered = LeasedLineRules.Ordered(a);
            if (ordered <= 0 || ordered == live && LeasedLineRules.OrderedIndex(a) == LeasedLineRules.LiveIndex(a, today))
            {
                return null;
            }
            int maker = LeasedLineRules.OrderedMaker(a), day = a.LineNext > 0 ? a.LineNextDay : a.LineDay;
            string speed = Gbps(LeasedLineCatalogue.Mbps[ordered - 1]), price = Money(LeasedLineRules.OrderedCents(a, level) / 100f);
            return maker > 0 ? T("reallife_net_line_ordered_by", "speed", speed, "provider", T(LineProviderCatalogue.NameKey[maker - 1]), "day", Day(day), "price", price)
                : T("reallife_net_line_ordered", "speed", speed, "day", Day(day), "price", price);
        }

        /// <summary>The rival line providers' names for the Guide: "A, B and C".</summary>
        public static string LineProviderNames()
        {
            var text = new System.Text.StringBuilder(80);
            for (int i = 0; i < LineProviderCatalogue.Count; i++)
            {
                text.Append(i == 0 ? string.Empty : i == LineProviderCatalogue.Count - 1 ? T("reallife_net_list_last") : ", ").Append(T(LineProviderCatalogue.NameKey[i]));
            }
            return text.ToString();
        }

        /// <summary>What a rival line provider is, with the largest line it sells; for a line provider of the picker, the carriers' and the company's own say theirs elsewhere.</summary>
        public static string LineAbout(int provider)
        {
            int maker = LineProviderRules.Maker(provider);
            if (maker <= 0)
            {
                return null;
            }
            int steps = LineProviderRules.Steps(maker);
            return T(LineProviderCatalogue.AboutKey[maker - 1], "speed", Gbps(LeasedLineCatalogue.Mbps[System.Math.Max(0, steps - 1)]));
        }

        /// <summary>A line provider's service level in words, from its per mille (99.5 percent); the company's own follows its maintenance.</summary>
        public static string LineUptime(int provider)
        {
            return T("reallife_net_line_uptime", "uptime", (LineProviderRules.UptimeAt(provider, InternetCatalogue.Own.OutagePerMille) / 10f).ToString("0.#", Culture));
        }

        /// <summary>The providers' names written as a list for the picker's "not here yet" line; null when none is missing.</summary>
        public static string NameList(IList<string> keys)
        {
            if (keys == null || keys.Count == 0)
            {
                return null;
            }
            var text = new System.Text.StringBuilder(80);
            for (int i = 0; i < keys.Count; i++)
            {
                text.Append(i == 0 ? string.Empty : i == keys.Count - 1 ? T("reallife_net_list_last") : ", ").Append(T(keys[i]));
            }
            return text.ToString();
        }

        /// <summary>The providers for the Guide: each by name and kind, and where it reaches if not everywhere in the city.</summary>
        public static string Providers()
        {
            var text = new System.Text.StringBuilder(200);
            for (int i = 0; i < InternetCatalogue.Providers.Length; i++)
            {
                Provider p = InternetCatalogue.Providers[i];
                text.Append(i == 0 ? string.Empty : i == InternetCatalogue.Providers.Length - 1 ? T("reallife_net_list_last") : ", ");
                text.Append(T(p.NameKey)).Append(" (").Append(T(p.KindKey));
                if (p.Districts.Length < 6)
                {
                    text.Append(", ");
                    for (int d = 0; d < p.Districts.Length; d++)
                    {
                        text.Append(d == 0 ? string.Empty : d == p.Districts.Length - 1 ? T("reallife_net_list_last") : ", ").Append(p.Districts[d].GetLocalization());
                    }
                }
                text.Append(')');
            }
            return text.ToString();
        }

        /// <summary>
        /// The speed tiers for the Guide at a lean, from the same table the work goes by (NetSpeedRules): "under 50 Mbps:
        /// 70%, 50 Mbps: 80%" and so on, each from the least speed it counts at.
        /// </summary>
        public static string SpeedTiers(int lean)
        {
            var text = new System.Text.StringBuilder(160);
            int[] floors = NetSpeedRules.Floors;
            for (int t = 0; t < floors.Length; t++)
            {
                string share = Percent(NetSpeedRules.Factor(floors[t], lean)) + "%";
                text.Append(t == 0 ? string.Empty : ", ");
                text.Append(t == 0 && floors.Length > 1 ? T("reallife_guide_net_under", "mbps", floors[1].ToString(), "share", share)
                    : T("reallife_guide_net_from", "mbps", floors[t].ToString(), "share", share));
            }
            return text.ToString();
        }

        /// <summary>An hour of the day as the game writes it on the player's clock (10:00, or 10:00 AM).</summary>
        public static string Hour(int hour)
        {
            return Ui.UiClock.Hour(hour);
        }

        /// <summary>A speed of a leased line as the plans write it: 5 Gbps, or 2.5 Gbps.</summary>
        public static string Gbps(int mbps)
        {
            return T("reallife_net_gbps", "gbps", (mbps / 1000f).ToString("0.#", Culture));
        }

        public static string Day(int day)
        {
            return T("reallife_util_day", "day", day.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        public static string State(Account a, int day)
        {
            if (a == null)
            {
                return T("reallife_util_state_none");
            }
            switch (a.State)
            {
                case SupplyState.Pending:
                    return T("reallife_util_state_pending", "day", Day(a.ConnectDay));
                case SupplyState.Temporary:
                    return T("reallife_util_state_temporary", "day", Day(a.TemporaryUntil));
                case SupplyState.Cut:
                    return T("reallife_util_state_cut");
                case SupplyState.Closed:
                    return T("reallife_util_state_closed");
                default:
                    return a.Owed > 0 && a.DueDay > 0 && day > a.DueDay ? T("reallife_util_state_late") : T("reallife_util_state_active");
            }
        }
    }
}

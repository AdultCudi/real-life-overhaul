using System;
using System.Collections.Generic;
using System.Globalization;
using Localizor;
using UI.Notification;

namespace RealLifeOverhaul.Utilities
{
    /// <summary>
    /// The utilities' rival line providers part: which of the three has fibre in a data centre's district, what each quotes now, the refusals, and the morning's news of fibre newly
    /// laid. All of it is read from the save's seed and the day (<see cref="LineProviderRules"/>); the one thing kept is the day the rivals began (<see cref="UtilitiesState.LineSince"/>).
    /// Cost a frame: nothing. The city's district list is read once a morning and when a page first asks; a page asks for a few integer sums.
    /// </summary>
    public sealed partial class UtilitiesDirector
    {
        private readonly List<string> _lineCities = new List<string>(12);   // the loaded city's districts, the mod's seven first (UtilitiesGame.CityDistricts)
        private int _lineSeen = -1;                                         // the day the morning last looked for fibre newly laid (not saved: a load tells nothing)

        private bool _lineSession;   // the line tender session is in the desk sessions' registry (the company runs a network, the option is on)

        /// <summary>
        /// Puts the headquarters' line tender session into the desk sessions' registry while the option is on and the company runs a network, and takes it out otherwise (a switch in the options, the
        /// company founded or sold, a save left), so the headquarters' desk offers nothing with the feature off. Looked at once a morning, an hour and on each change; nothing per frame.
        /// </summary>
        internal void LineSync()
        {
            bool want = _loaded && !_failed && _state != null && Settings.Utilities && Settings.UtilitiesLineMarket && _state.Network.Running && _lines != null && _lines.File != null;
            UtilitiesBridges.LineSessions?.Invoke(want);   // the registry takes the same kind in its old place, or none out: asked each time, so a registry cleared and filled again is right
            if (want != _lineSession)
            {
                _lineSession = want;
                Logger?.Info("Utilities: the headquarters' line tender session is " + (want ? "held at its desk" : "taken off its desk") + ".");
            }
        }

        /// <summary>Test: a rival firm puts a line tender out on one of the company's open districts now.</summary>
        public void TestLineTender()
        {
            if (Ready())
            {
                _lines.TestOpen();
            }
        }

        /// <summary>Test: every open line tender closes now and the buyers choose.</summary>
        public void TestLineClose()
        {
            if (Ready())
            {
                _lines.TestClose();
            }
        }

        internal List<string> LineCities()
        {
            if (_lineCities.Count == 0)
            {
                UtilitiesGame.CityDistricts(_lineCities);
            }
            return _lineCities;
        }

        /// <summary>True if a rival provider has fibre in the district of a data centre today, and the rival providers are on: the picker lists it, and an order is taken.</summary>
        public bool LineReaches(PlaceInfo place, int provider)
        {
            int maker = LineProviderRules.Maker(provider);
            return maker > 0 && Settings.UtilitiesLineMarket && _state != null && LineSite(place)
                   && LineProviderRules.Reaches(_state.Seed, maker, _state.LineSince, UtilitiesGame.Today, LineCities(), GameRegistrations.District(place.Reg));
        }

        /// <summary>A rival provider's quote today, thousandths of the carriers' price (held when a line is ordered); 0 for any other provider.</summary>
        public int LineShareNow(int provider)
        {
            int maker = LineProviderRules.Maker(provider);
            return maker > 0 && _state != null ? LineProviderRules.Share(_state.Seed, maker, LineProviderRules.Quarter(_state.Month)) : 0;
        }

        /// <summary>The key of why an order from a rival is refused (it is switched off, it has no fibre in the district yet, it does not sell the size), or null if it is taken.</summary>
        public string LineRefusal(PlaceInfo place, int provider, int step)
        {
            int maker = LineProviderRules.Maker(provider);
            if (maker == 0)
            {
                return null;
            }
            if (!Settings.UtilitiesLineMarket)
            {
                return "reallife_net_line_market_off";
            }
            if (!LineReaches(place, provider))
            {
                return "reallife_net_line_not_here";
            }
            return LineProviderRules.Carries(maker, step) ? null : "reallife_net_line_too_big";
        }

        /// <summary>The name keys of the rival providers with no fibre in a data centre's district yet, for the picker's "not here yet" line; none when they all have, or the rivals are off.</summary>
        public List<string> LineNotYet(PlaceInfo place)
        {
            var missing = new List<string>(LineProviderCatalogue.Count);
            if (Settings.UtilitiesLineMarket && _state != null && LineSite(place))
            {
                for (int maker = 1; maker <= LineProviderCatalogue.Count; maker++)
                {
                    if (!LineReaches(place, LineProviderRules.Index(maker)))
                    {
                        missing.Add(LineProviderCatalogue.NameKey[maker - 1]);
                    }
                }
            }
            return missing;
        }

        /// <summary>The districts a rival has fibre in today and the districts the city has, for the picker's "has fibre in N of M" line; 0 for a provider that is everywhere.</summary>
        public int LineReach(int provider, out int total)
        {
            total = LineCities().Count;
            int maker = LineProviderRules.Maker(provider);
            return maker > 0 && _state != null && !LineProviderCatalogue.Everywhere[maker - 1] ? LineProviderRules.Count(maker, _state.LineSince, UtilitiesGame.Today, total) : 0;
        }

        // The morning's news: each rival that has laid fibre since the last morning looked, told once to a player who has a data centre or runs the company, and a line in the log.
        private void LineDigs(int today)
        {
            UtilitiesGame.CityDistricts(_lineCities);   // read again once a morning: a free update may have added a district
            int seen = _lineSeen < 0 ? today : Math.Min(_lineSeen, today);
            _lineSeen = today;
            if (Settings.UtilitiesLineMarket && seen < today)
            {
                LineNews(seen, _state.LineSince, today, _state.LineSince, false);
            }
        }

        // True if the player has anything a rival's fibre would matter to: a data centre, or the broadband company.
        private bool LineInterest()
        {
            if (_state.Network.Running)
            {
                return true;
            }
            for (int i = 0; i < _places.Count; i++)
            {
                if (LineSite(_places[i]))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Tells what fibre each rival laid between two days (the count then against the count now, which may differ in its start day: a test moves the start): a notice and a log line
        /// for each, the notice only to a player it matters to unless <paramref name="always"/>. Returns how many rivals laid some.
        /// </summary>
        private int LineNews(int dayThen, int sinceThen, int dayNow, int sinceNow, bool always)
        {
            int total = _lineCities.Count, told = 0;
            for (int maker = 1; maker <= LineProviderCatalogue.Count; maker++)
            {
                int before = LineProviderRules.Count(maker, sinceThen, dayThen, total), now = LineProviderRules.Count(maker, sinceNow, dayNow, total);
                if (now <= before || LineProviderCatalogue.Everywhere[maker - 1])
                {
                    continue;
                }
                told++;
                string id = LineProviderRules.Latest(_state.Seed, maker, _lineCities, now);
                bool sound = id != null && LineProviderRules.Reaches(_state.Seed, maker, sinceNow, dayNow, _lineCities, id)
                             && !LineProviderRules.Reaches(_state.Seed, maker, sinceThen, dayThen, _lineCities, id);
                if (id != null && (always || LineInterest()))
                {
                    string[] voices = LineProviderCatalogue.LaidKeys[maker - 1];
                    int voice = InternetRules.Draw(_state.Seed, dayNow, LineProviderRules.Index(maker), LineProviderCatalogue.VariantPurpose, voices.Length);
                    UtilitiesText.Toast(NotificationType.Info, UtilitiesText.T(voices[voice], "provider", UtilitiesText.T(LineProviderCatalogue.NameKey[maker - 1]),
                        "district", id.GetLocalization()), 12f);
                }
                if (Meta.Dev.Verbose)
                {
                    Logger?.Info("Line providers check (day " + dayNow + "): " + LineProviderCatalogue.Id[maker - 1] + " had fibre in " + before + " and now has it in " + now + " of " + total
                                 + " districts, the newest " + (id ?? "none") + " (place " + LineProviderRules.Rank(_state.Seed, maker, _lineCities, id) + "): "
                                 + (sound ? "PASS" : "FAIL (the newest is not newly reached)"));
                }
            }
            return told;
        }

        // One line in the log for a rival's line just ordered: the quote held against the floor and the wait and fee against the carriers'.
        private void LineOrderCheck(PlaceInfo place, int maker, int step, int share, int fee, int days)
        {
            string district = GameRegistrations.District(place.Reg);
            int carriersFee = UtilitiesRules.Money(LeasedLineRules.InstallCents(step, district, Prices.Level)), carriersDays = LeasedLineRules.InstallDays(step, district);
            bool ok = LineProviderRules.WithinFloor(share) && days >= LineProviderCatalogue.DaysLeast && LineProviderRules.Carries(maker, step) && fee >= 0;
            Logger?.Info("Line providers check (order at " + place.Place + "): " + LineProviderCatalogue.Id[maker - 1] + " quoted " + share + " per mille of the carriers' price (wanted "
                         + LineProviderCatalogue.ShareLeast + " to " + LineProviderCatalogue.ShareMost + "), " + days + " days against the carriers' " + carriersDays + ", a fee of " + fee
                         + " against the carriers' " + carriersFee + ": " + (ok ? "PASS" : "FAIL"));
        }

        /// <summary>
        /// Test: the rival that would lay its next district soonest lays it now, as if the days had passed (the rivals' start day moves back by them, which the save keeps). The notice
        /// and a line in the log; says so when every rival has fibre everywhere or the rivals are off.
        /// </summary>
        public void TestLineDig()
        {
            if (!Ready())
            {
                return;
            }
            if (!Settings.UtilitiesLineMarket)
            {
                UtilitiesText.Toast(NotificationType.Warning, UtilitiesText.T("reallife_util_test_line_dig_off"), 8f);
                return;
            }
            UtilitiesGame.CityDistricts(_lineCities);
            int today = UtilitiesGame.Today, total = _lineCities.Count, pick = 0, wait = 0, since = _state.LineSince;
            for (int maker = 1; maker <= LineProviderCatalogue.Count; maker++)
            {
                int every = LineProviderCatalogue.DigEvery[maker - 1];
                if (every <= 0 || LineProviderRules.Count(maker, since, today, total) >= total)
                {
                    continue;
                }
                int days = every - Math.Max(0, today - since) % every;
                if (pick == 0 || days < wait)
                {
                    pick = maker;
                    wait = days;
                }
            }
            if (pick == 0)
            {
                if (Meta.Dev.Verbose)
                {
                    Logger?.Info("Line providers check (dig test): no rival has a district left to lay in " + total + " districts: PASS (nothing to do).");
                }
                UtilitiesText.Toast(NotificationType.Info, UtilitiesText.T("reallife_util_test_line_dig_none"), 8f);
                return;
            }
            _state.LineSince = since - wait == 0 ? -1 : since - wait;   // 0 is "not begun"
            int told = LineNews(today, since, today, _state.LineSince, true);
            int now = LineProviderRules.Count(pick, _state.LineSince, today, total);
            string id = LineProviderRules.Latest(_state.Seed, pick, _lineCities, now);
            UtilitiesText.Toast(NotificationType.Info, UtilitiesText.T("reallife_util_test_line_dig_done", "provider", UtilitiesText.T(LineProviderCatalogue.NameKey[pick - 1]),
                "district", id != null ? id.GetLocalization() : "-", "days", wait.ToString(CultureInfo.InvariantCulture)), 12f);
            Touch();
            if (told == 0 && Meta.Dev.Verbose)
            {
                Logger?.Info("Line providers check (dig test): " + LineProviderCatalogue.Id[pick - 1] + " laid nothing after " + wait + " days: FAIL");
            }
        }
    }
}

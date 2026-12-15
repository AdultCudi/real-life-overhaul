using System;
using System.Collections.Generic;
using UnityEngine;

namespace RealLifeOverhaul.Exchange
{
    /// <summary>
    /// Part of the Exchange House's director: listing day. When a company comes to the market (the market tells through <see cref="PaperDesk.Listed"/>),
    /// from 09:00 to 17:00 that day two squares of pavement beside the house's door hold a crowd of the game's own pedestrians, one more square for each
    /// further listing that day, at most four. The squares are made and taken away when their key changes (a listing day's start and end), never per
    /// frame: once a second the key is three integer operations. Nothing is saved; a load counts the day's listings once from the market's own record, then those it hears.
    /// </summary>
    public sealed partial class ExchangeDirector
    {
        private readonly StationaryAiSpawner[] _crowd = new StationaryAiSpawner[ExchangeCatalogue.CrowdSquaresMost];
        private readonly List<float> _spots = new List<float>(2 * ExchangeCatalogue.CrowdSquaresMost);
        private long _crowdKey;
        private int _listDay = -1;
        private int _listings;
        private bool _listCounted;   // the day's listings read from the market's own record once after a load (it may not be running yet)
        private bool _testDay;

        /// <summary>The squares of people at the door now (a test and the log read it).</summary>
        public int CrowdSquares
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _crowd.Length; i++)
                {
                    n += _crowd[i] != null ? 1 : 0;
                }
                return n;
            }
        }

        /// <summary>True while the crowd's key is not 0: a listing day is on at the door.</summary>
        public bool ListingDay => _crowdKey > 0;

        /// <summary>The market's word that a company came to the market on a day (set into <see cref="PaperDesk.Listed"/>); ignored with no house running.</summary>
        internal static void Listed(int day, int stock)
        {
            ExchangeDirector d = Instance;
            if (d != null)
            {
                d.OnListed(day);
            }
        }

        private void OnListed(int day)
        {
            if (!_loaded || day != ExchangeGame.Today)
            {
                return;   // a load that replays the days before today stands no crowd
            }
            if (day != _listDay)
            {
                _listDay = day;
                _listings = 0;
            }
            _listings++;
            Logger?.Info("Exchange: a company came to the market on day " + day + " (" + _listings + " today); the crowd stands from " + ExchangeCatalogue.CrowdFrom + ":00 to "
                         + ExchangeCatalogue.CrowdTo + ":00.");
        }

        // A save loaded in the middle of a listing day: the listings of today are counted from the stocks the market already holds (their own listing day), once, as soon as it runs.
        private void CountListings()
        {
            Func<int, int> listedOn = PaperDesk.ListedOn;
            int day = ExchangeGame.Today;
            int count = listedOn != null ? listedOn(day) : -1;
            if (count < 0)
            {
                return;
            }
            _listCounted = true;
            if (count > 0)
            {
                _listDay = day;
                _listings = count;   // the market's record holds every listing of the day, those this director heard too
                Logger?.Info("Exchange: " + count + " company(ies) came to the market today before this load; the crowd stands from " + ExchangeCatalogue.CrowdFrom + ":00 to "
                             + ExchangeCatalogue.CrowdTo + ":00.");
            }
        }

        // Once a second: the key of the crowd the door should hold; the squares change only when it does.
        private void Crowds()
        {
            if (!_listCounted)
            {
                CountListings();
            }
            long key = 0;
            if (_office != null && _office.Usable && AtDesk)
            {
                int day = ExchangeGame.Today;
                int listings = _listDay == day ? _listings : 0;
                int hour = ExchangeGame.Hour;
                if (_testDay)
                {
                    listings = Math.Max(1, listings);
                    hour = ExchangeCatalogue.CrowdFrom;
                }
                key = ExchangeRules.CrowdKey(day, hour, listings);
            }
            if (key != _crowdKey)
            {
                MakeCrowd(key);
            }
        }

        // The squares taken away, and made afresh for the key: the game's own pedestrians come to each and stand there.
        private void MakeCrowd(long key)
        {
            ClearCrowd();
            _crowdKey = key;
            if (key <= 0)
            {
                Logger?.Info("Exchange: the listing day's crowd has gone home.");
                return;
            }
            int want = ExchangeRules.CrowdSquareCount(key), made = 0;
            string why = null;
            Vector3 front = _office.Front;
            if (!ExchangeGame.Along(front, out float ax, out float az))
            {
                ax = 1f;
                az = 0f;
                why = "no pavement edge near the door to lay the squares along";
            }
            ExchangeRules.CrowdSpots(front.x, front.z, ax, az, want, _spots);
            float yaw = ExchangeRules.CrowdYaw(ax, az);
            ExchangeRules.CrowdOut(ax, az, ExchangeCatalogue.CrowdOut, out float outX, out float outZ);
            for (int i = 0; i < want && 2 * i + 1 < _spots.Count; i++)
            {
                // The front is the door's point, at the wall, and a square's middle needs a metre of room round it: so out from the wall, to whichever side
                // of the pavement's edge the game's walking ground lies (tried both, whichever way its normal points), and only then on the wall's own line.
                bool stands = false;
                Vector3 spot = default;
                for (int turn = 0; turn < 3 && !stands; turn++)
                {
                    float away = turn == 0 ? 1f : turn == 1 ? -1f : 0f;
                    var place = new Vector3(_spots[2 * i] + outX * away, front.y, _spots[2 * i + 1] + outZ * away);
                    stands = ExchangeGame.Stand(place, out spot);
                }
                if (!stands)
                {
                    why = "no clear pavement for square " + (i + 1);
                    continue;
                }
                StationaryAiSpawner zone = ExchangeGame.Crowd(spot, yaw, out string not);
                if (zone != null)
                {
                    _crowd[i] = zone;
                    made++;
                }
                else
                {
                    why = not;
                }
            }
            string line = "Exchange check (crowd): " + made + " of " + want + " square(s) of pavement beside the door of " + _office.Name + " hold the game's pedestrians on day "
                          + ExchangeRules.CrowdDay(key) + (why != null ? " (" + why + ")" : string.Empty) + ": " + (made == want ? "PASS" : "FAIL") + ".";
            if (made == want)
            {
                Logger?.Info(line);
            }
            else
            {
                Logger?.Warn(line);
            }
        }

        // Every square taken away, its people back to the game's pools; safe when none stand. Also at every stop of the house.
        private void ClearCrowd()
        {
            for (int i = 0; i < _crowd.Length; i++)
            {
                ExchangeGame.NoCrowd(ref _crowd[i]);
            }
            _crowdKey = 0;
        }
    }
}

using System;
using System.Collections.Generic;
using Entities;
using Helpers;
using RealLifeOverhaul.Careers;
using RealLifeOverhaul.Tech;
using UI.Load;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Universities
{
    /// <summary>
    /// Everything the universities read from or do to the game, and nothing else of theirs does: the player's academies read from the save (their
    /// employees and the main skill's mean, the day the business started, the district), the day and the year, the player's money, the transactions
    /// booked at an academy, the destination marker and the game's notices. The desk, the chair and the panel are the desk sessions' own
    /// (Scripts/Sessions); nothing here is a patch. COST: no Update; a pass over the save's registrations and employees when asked (a day's pass, a
    /// click, a page drawn), a few hundred entries.
    /// </summary>
    internal static class UniversityGame
    {
        private static readonly List<BuildingRegistration> Mine = new List<BuildingRegistration>(8);
        private static readonly List<BuildingRegistration> Found = new List<BuildingRegistration>(4);

        private static GameInstance Save => SaveGameManager.Current;

        internal static bool Loading => LoadScene.isLoading || !ModState.Loaded || SaveGameManager.Current == null;

        internal static int Day => TimeHelper.CurrentDay;

        internal static int Year => GameCalendar.DaysPerYear;

        internal static bool InSession => GoingPublic.InSession;

        /// <summary>The player's money, whole.</summary>
        internal static long Cash => Save != null ? WholeMoney.Floor(Save.Money) : 0;

        /// <summary>An amount at the start's prices at today's, whole money, kept within what the game's books hold.</summary>
        internal static int Today(long startPrices)
        {
            long capped = Math.Max(0L, Math.Min(int.MaxValue / 4, startPrices));
            return Prices.At((int)capped);
        }

        /// <summary>
        /// The player's academies into the list (cleared), each with its staff and their main skill's mean read from the game's employees, the day it started and its
        /// district. One pass over the registrations and over the employees for each academy.
        /// </summary>
        internal static int Academies(List<UniAcademy> into, List<UniAcademy> pool)
        {
            for (int i = 0; i < into.Count; i++)
            {
                pool.Add(into[i]);
            }
            into.Clear();
            Mine.Clear();
            TalentGame.Businesses(Mine);
            int day = Day;
            for (int i = 0; i < Mine.Count; i++)
            {
                BuildingRegistration reg = Mine[i];
                if (!AcademyType.Is(reg.businessTypeName))
                {
                    continue;
                }
                UniAcademy a = pool.Count > 0 ? pool[pool.Count - 1] : new UniAcademy();
                if (pool.Count > 0)
                {
                    pool.RemoveAt(pool.Count - 1);
                }
                a.Street = reg.StreetName ?? string.Empty;
                a.Number = reg.StreetNumber;
                a.Place = PlaceRules.Key(reg.StreetName, reg.StreetNumber);
                a.Name = TalentGame.NameOf(reg);
                a.District = GameRegistrations.District(reg) ?? string.Empty;
                int started = FoundingGame.Of(reg);
                a.OpenDays = started > 0 ? Math.Max(0, day - started) : 0;
                Staff(reg, out a.Staff, out a.Skill);
                into.Add(a);
            }
            Mine.Clear();
            return into.Count;
        }

        // The academy's staff: the game's employees assigned to its address who are not candidates, and the mean of each one's first skill.
        private static void Staff(BuildingRegistration reg, out int staff, out int skill)
        {
            List<EmployeeInstance> all = Save != null ? Save.EmployeeInstances : null;
            int n = 0;
            long sum = 0;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                EmployeeInstance e = all[i];
                if (e != null && !e.IsCandidate && e.assignedAddress != null && e.assignedAddress == reg.Address)
                {
                    n++;
                    sum += FirstSkill(e);
                }
            }
            staff = n;
            skill = n > 0 ? (int)Math.Round((double)sum / n, MidpointRounding.AwayFromZero) : 0;
        }

        private static int FirstSkill(EmployeeInstance e)
        {
            return e.characterData != null && e.characterData.skills != null && e.characterData.skills.Count > 0 ? Mathf.Clamp(Mathf.RoundToInt(e.characterData.skills[0].value), 0, 100) : 0;
        }

        /// <summary>The registration of an academy of the player's by its place key; null when none.</summary>
        private static BuildingRegistration RegOf(string place)
        {
            Mine.Clear();
            TalentGame.Businesses(Mine);
            BuildingRegistration found = null;
            for (int i = 0; i < Mine.Count && found == null; i++)
            {
                BuildingRegistration reg = Mine[i];
                if (AcademyType.Is(reg.businessTypeName) && PlaceRules.Key(reg.StreetName, reg.StreetNumber) == place)
                {
                    found = reg;
                }
            }
            Mine.Clear();
            return found;
        }

        // ------------------------------------------------------------------ money and notices

        /// <summary>
        /// Money at today's prices out of the player's account, booked at the academy as capital; false (with the game's own notice) when they cannot pay.
        /// </summary>
        internal static bool Pay(long startPrices, string transaction, string place, string name)
        {
            int amount = Today(startPrices);
            if (amount <= 0)
            {
                return true;
            }
            BuildingRegistration reg = RegOf(place);
            return RealLifeOverhaul.Economy.BizBooks.Book(-amount, Info(transaction, name), null, reg != null ? reg.Address : null, false, true);
        }

        /// <summary>A day's takings at an academy, at today's prices, booked to its books on that day. Returns the whole money booked.</summary>
        internal static int Book(long startPrices, string transaction, string place, string name, int day)
        {
            int amount = Today(startPrices);
            if (amount <= 0)
            {
                return 0;
            }
            BuildingRegistration reg = RegOf(place);
            if (reg == null)
            {
                return 0;
            }
            RealLifeOverhaul.Economy.BizBooks.Book(amount, Info(transaction, name), day, reg.Address, true);
            return amount;
        }

        private static TransactionInfo Info(string key, string name) => new TransactionInfo(key, new Dictionary<string, string>(1) { { "name", name ?? string.Empty } });

        /// <summary>A notice of the game's own, its names filled.</summary>
        internal static void Tell(NotificationType type, string key, params string[] pairs)
        {
            Dictionary<string, string> data = null;
            if (pairs != null && pairs.Length >= 2)
            {
                data = new Dictionary<string, string>(pairs.Length / 2);
                for (int i = 0; i + 1 < pairs.Length; i += 2)
                {
                    data[pairs[i]] = pairs[i + 1] ?? string.Empty;
                }
            }
            Notifications.Show(type, key, data, 10f);
        }

        /// <summary>The game's destination marker on an academy, as "set destination" puts it there; false when it could not be.</summary>
        internal static bool Route(UniAcademy a) => a != null && !string.IsNullOrEmpty(a.Street) && DeskGame.Route(a.Street, a.Number);

        /// <summary>A district's name in the player's language.</summary>
        internal static string District(string district) => GameRegistrations.DistrictWords(district);
    }
}

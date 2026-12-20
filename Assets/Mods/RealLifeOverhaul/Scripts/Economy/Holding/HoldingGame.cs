using System;
using System.Collections.Generic;
using BAModAPI;
using BigAmbitions.Items;
using Entities;
using Helpers;
using Localizor;
using RealLifeOverhaul.Economy.Ventures;
using Streets;
using UI.Notification;
using UnityEngine;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>One of the player's businesses as the group reads it each day: what the game's statements say of it.</summary>
    public sealed class HoldingBiz
    {
        public BuildingRegistration Reg;
        public Address Address;
        public string Place = string.Empty;
        public string Name = string.Empty;
        public string Type = string.Empty;
        public int Days;                // statements of the last UnlockDays days
        public long Takings30;          // their sales added up
        public long Profit30;           // their profit added up
        public long Takings, Profit;    // yesterday's, by the game's statement
        public bool HasBooks;           // the game has a statement for yesterday
        public int Culture;             // the sector of its business type
    }

    /// <summary>An HQ of the player's, with what it has for the group.</summary>
    public sealed class HoldingHq
    {
        public BuildingRegistration Reg;
        public string Place = string.Empty;
        public string Name = string.Empty;
        public int Workstations;
        public int OnRota;              // of those, the ones somebody is rostered at in the week: the desk sessions need one that nobody is
    }

    /// <summary>
    /// The one file of the holding company that touches the game: the player's businesses and their statements, the HQs and their workstations, the HQ diploma, the money lines through the
    /// mod's one booking call, the destination marker and the notices. Nothing per frame: it is read on the day event and when the app opens.
    /// </summary>
    internal static class HoldingGame
    {
        public const string RegisterKey = "reallife_transaction_holding_register";
        public const string HeadKey = "reallife_transaction_holding_head";
        public const string BoardKey = "reallife_transaction_holding_board";
        public const string HallKey = "reallife_transaction_holding_hall";
        public const string MergeKey = "reallife_transaction_holding_merge";
        public const string IntegrationKey = "reallife_transaction_holding_integration";
        public const string DemergeKey = "reallife_transaction_holding_demerge";
        public const string DealKey = "reallife_transaction_holding_deal";
        public const string StartupKey = "reallife_transaction_holding_startup";
        public const string OpinionKey = "reallife_transaction_holding_opinion";
        private const string DeductibleKey = "reallife_hold_deduct";
        private const string HqType = "ba:businesstype_headquarters", EmptyType = "ba:businesstype_empty", Cleaning = "ba:skill_cleaning";

        public static IModLogger Logger;

        private static readonly List<BuildingRegistration> Regs = new List<BuildingRegistration>(32);
        private static readonly Dictionary<Address, HoldingBiz> ByAddress = new Dictionary<Address, HoldingBiz>(32);
        private static readonly List<ItemInstance> Items = new List<ItemInstance>(32);
        private static readonly HashSet<string> Rostered = new HashSet<string>(StringComparer.Ordinal);

        private static GameInstance Save => SaveGameManager.Current;

        public static bool Ready => Save != null;

        public static int Day => Save != null ? Save.Day : 0;

        public static int Hour => Save != null ? Save.Hour : 0;

        public static int Level => Prices.Level;

        /// <summary>The player's cash in whole money, never under nothing.</summary>
        public static long Cash => Save != null ? (long)Math.Floor(Mathf.Max(0f, Mathf.Min(Save.Money, 1e12f))) : 0L;

        public static bool InSession => GoingPublic.InSession;

        /// <summary>True while desk sessions run (Living population and Desk sessions on): every paper of the group is signed, and the board sat, in one.</summary>
        public static bool DesksOn => RealLifeOverhaul.Sessions.SessionDirector.On;

        /// <summary>Owner deduction labels whose mixed costs have no single portable recurrence rule.</summary>
        internal static string[] CompanionUnclassifiedTaxLabels() => new[] { DeductibleKey.GetLocalization() };

        // ------------------------------------------------------------------------------------------------- places

        public static string Place(BuildingRegistration reg)
        {
            return Uri.EscapeDataString(reg.StreetName ?? string.Empty) + "~" + reg.StreetNumber.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        public static Address AddressOf(string place)
        {
            int at = place != null ? place.LastIndexOf('~') : -1;
            if (at <= 0 || !int.TryParse(place.Substring(at + 1), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int number))
            {
                return null;
            }
            try
            {
                return new Address(Uri.UnescapeDataString(place.Substring(0, at)), number);
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>The game's registration of the building at a place; null if there is none.</summary>
        public static BuildingRegistration RegAt(string place)
        {
            try
            {
                Address address = AddressOf(place);
                return address != null ? BuildingHelper.GetBuildingRegistration(address) : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static string AddressWords(string place)
        {
            try
            {
                Address address = AddressOf(place);
                return address != null ? address.ToFormattedString() : string.Empty;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        public static string NameOf(BuildingRegistration reg)
        {
            return reg != null && !string.IsNullOrEmpty(reg.BusinessName) ? reg.BusinessName : "?";
        }

        /// <summary>True while the player's business at a place still stands as theirs, open and named.</summary>
        public static bool Mine(string place)
        {
            BuildingRegistration reg = RegAt(place);
            return reg != null && GoingPublic.Mine(reg) && reg.HasEstablishedBusiness && !string.IsNullOrEmpty(reg.businessTypeName) && reg.businessTypeName != EmptyType;
        }

        /// <summary>The game's destination marker on the building at a place (Careers/DeskGame, as the tech app's "go to the desk" does it).</summary>
        public static bool Route(string place)
        {
            return RealLifeOverhaul.Tech.PlaceRules.Street(place, out string street) && RealLifeOverhaul.Tech.PlaceRules.Number(place, out int number)
                   && RealLifeOverhaul.Careers.DeskGame.Route(street, number);
        }

        // ------------------------------------------------------------------------------------------------- the businesses and their books

        /// <summary>
        /// The player's businesses (not the HQ, not an empty one) with the last <see cref="HoldingCatalogue.UnlockDays"/> days of the game's statements read for each: how many days
        /// there are, the takings and the profit, and yesterday's. One pass over the businesses and one over the statements; the same objects are reused.
        /// </summary>
        public static void ReadBusinesses(List<HoldingBiz> into, List<HoldingBiz> pool, int today)
        {
            for (int i = 0; i < into.Count; i++)
            {
                pool.Add(into[i]);
            }
            into.Clear();
            ByAddress.Clear();
            BusinessMoves.Settle();   // a business the moving company just moved is followed before the places not seen are let go
            Books.Businesses(Regs);
            for (int i = 0; i < Regs.Count; i++)
            {
                BuildingRegistration reg = Regs[i];
                string type = reg.businessTypeName ?? string.Empty;
                if (type == HqType || type == EmptyType || reg.Address == null || ByAddress.ContainsKey(reg.Address))
                {
                    continue;
                }
                HoldingBiz b = pool.Count > 0 ? pool[pool.Count - 1] : new HoldingBiz();
                if (pool.Count > 0)
                {
                    pool.RemoveAt(pool.Count - 1);
                }
                b.Reg = reg;
                b.Address = reg.Address;
                b.Place = Place(reg);
                b.Name = NameOf(reg);
                b.Type = type;
                b.Days = 0;
                b.Takings30 = b.Profit30 = b.Takings = b.Profit = 0;
                b.HasBooks = false;
                b.Culture = (int)VenturesCatalogue.SectorOf(type);
                into.Add(b);
                ByAddress.Add(reg.Address, b);
            }
            Regs.Clear();
            List<FinancialSummary> summaries = Save != null ? Save.financialSummaries : null;
            int from = today - HoldingCatalogue.UnlockDays;
            for (int i = summaries != null ? summaries.Count - 1 : -1; i >= 0; i--)
            {
                FinancialSummary summary = summaries[i];
                if (summary == null || summary.businessIncomeStatements == null || summary.dayNumber >= today)
                {
                    continue;
                }
                if (summary.dayNumber < from)
                {
                    break;   // the game keeps them oldest first
                }
                for (int s = 0; s < summary.businessIncomeStatements.Count; s++)
                {
                    FinancialSummary.BusinessIncomeStatement statement = summary.businessIncomeStatements[s];
                    if (statement == null || ReferenceEquals(statement.Address, null) || !ByAddress.TryGetValue(statement.Address, out HoldingBiz b))
                    {
                        continue;
                    }
                    long sales = (long)Mathf.Round(Mathf.Max(0f, statement.TotalSales));
                    long profit = (long)Mathf.Round(statement.TotalProfit);
                    b.Days++;
                    b.Takings30 += sales;
                    b.Profit30 += profit;
                    if (summary.dayNumber == today - 1)
                    {
                        b.Takings = sales;
                        b.Profit = profit;
                        b.HasBooks = true;
                    }
                }
            }
            ByAddress.Clear();
        }

        // ------------------------------------------------------------------------------------------------- the HQ

        /// <summary>The player's open HQs, each with its computer workstations that have what they need (the game's own assignable items without a missing requirement).</summary>
        public static void ReadHqs(List<HoldingHq> into)
        {
            into.Clear();
            List<BuildingRegistration> all = Save != null ? Save.BuildingRegistrations : null;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                BuildingRegistration reg = all[i];
                if (reg == null || reg.businessTypeName != HqType || !GoingPublic.Mine(reg) || !reg.HasEstablishedBusiness || !reg.HasValidAddress || !GameRegistrations.Found(reg))
                {
                    continue;
                }
                into.Add(new HoldingHq { Reg = reg, Place = Place(reg), Name = NameOf(reg), Workstations = Workstations(reg, out int onRota), OnRota = onRota });
            }
        }

        /// <summary>
        /// The workstations a business has that somebody could be seated at: assignable, not for cleaning, and with their chair and the rest they require. <paramref name="onRota"/> is how
        /// many of them somebody is rostered at in the business's week, as the desk sessions' own desk is looked for (SessionGame.OwnDesk): a desk named in any shift of any day is not free.
        /// </summary>
        public static int Workstations(BuildingRegistration reg, out int onRota)
        {
            int n = 0;
            onRota = 0;
            try
            {
                Rostered.Clear();
                List<ScheduleDay> week = reg.scheduleDays;
                for (int d = 0; week != null && d < week.Count; d++)
                {
                    List<WorkShift> shifts = week[d] != null ? week[d].workShifts : null;
                    for (int s = 0; shifts != null && s < shifts.Count; s++)
                    {
                        if (shifts[s] != null && !string.IsNullOrEmpty(shifts[s].employeeId) && !string.IsNullOrEmpty(shifts[s].itemInstanceId))
                        {
                            Rostered.Add(shifts[s].itemInstanceId);
                        }
                    }
                }
                Items.Clear();
                reg.GetAssignableItems(Items);
                for (int i = 0; i < Items.Count; i++)
                {
                    Item data = Items[i] != null ? Items[i].ItemCached : null;
                    if (data == null || data.suitableSkills == null || Array.IndexOf(data.suitableSkills, Cleaning) >= 0 || ItemHelper.HasAnyMissingRequirements(Items[i]))
                    {
                        continue;
                    }
                    n++;
                    onRota += Rostered.Contains(Items[i].id) ? 1 : 0;
                }
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
            finally
            {
                Items.Clear();
                Rostered.Clear();
            }
            return n;
        }

        /// <summary>The game's own gate for running an HQ: its diploma.</summary>
        public static bool Diploma()
        {
            try
            {
                return EducationHelper.HasCompletedDiploma(DiplomaName.Headquarters);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
                return false;
            }
        }

        // ------------------------------------------------------------------------------------------------- money

        /// <summary>
        /// A cost of the group, taken from the player's cash through the mod's one call, at the HQ's address and marked deductible. Unless <paramref name="force"/>, false and nothing taken
        /// if the cash does not cover it.
        /// </summary>
        public static bool Take(long amount, string key, string name, string hqPlace, bool force, bool deductible = true)
        {
            if (amount <= 0)
            {
                return true;
            }
            if (Save == null || amount > int.MaxValue / 2)
            {
                return false;
            }
            var info = new TransactionInfo(key, new Dictionary<string, string>(2) { { "name", name ?? string.Empty } });
            if (deductible)
            {
                info.SetTaxDeductibleName(DeductibleKey.GetLocalization());
            }
            return BizBooks.Book(-(float)amount, info, null, AddressOf(hqPlace), force, false);
        }

        /// <summary>Money paid back to the player's cash under a key of the group's, the line a purchase that could not be completed is undone with.</summary>
        public static void Give(long amount, string key, string name, string hqPlace)
        {
            if (amount > 0 && Save != null && amount <= int.MaxValue / 2)
            {
                var info = new TransactionInfo(key, new Dictionary<string, string>(2) { { "name", name ?? string.Empty } });
                BizBooks.Book((float)amount, info, null, AddressOf(hqPlace), true, false);
            }
        }

        // ------------------------------------------------------------------------------------------------- notices

        public static string Money(long amount) => FinanceText.Money(amount);

        public static void Tell(NotificationType type, string key, Dictionary<string, string> data, Action click = null)
        {
            Notifications.Show(type, key, data, 12f, null, click != null ? Guard.Wrap(click) : null, true, false);
        }

        public static Dictionary<string, string> Data(params string[] pairs)
        {
            var d = new Dictionary<string, string>(pairs.Length / 2 + 1);
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                d[pairs[i]] = pairs[i + 1] ?? string.Empty;
            }
            return d;
        }
    }
}

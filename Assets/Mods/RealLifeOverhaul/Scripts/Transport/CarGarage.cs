using System.Collections.Generic;
using System.Globalization;
using System.Text;
using BAModAPI;
using Helpers;
using UnityEngine;

namespace RealLifeOverhaul
{
    /// <summary>What the mod remembers about one car the player owns; what the game keeps (fuel, damage, dirt) stays the game's.</summary>
    public sealed class CarRecord
    {
        public string Id;             // the game's vehicle instance id
        public float Km;              // kilometres driven since the mod first saw it
        public float ServicedKm;      // the reading at its last service
        public float Tyres = 1f;      // 1 new, 0 bald
        public float Brakes = 1f;     // 1 new, 0 worn out
        public int InsuredUntil;      // the last day of the paid period; 0 for no policy
        public int Claims;            // claims that still count against the premium
        public int LastClaimDay;
        public int RegisteredDay;     // the day its registration and inspection were last done
        public int Breakdowns;
        public bool Broken;           // it will not go until somebody has seen to it
        public float GraceKm;         // a roadside repair holds until this reading
        public int RemindedDay;       // the last day the player was reminded about its registration
        public float LastDamage = -1f;   // the game's damage figure when last looked at; not saved
    }

    /// <summary>The rules of car ownership: prices as shares of the car's list price within bounds, wear and odds.</summary>
    public static class CarRules
    {
        public const float ServiceShare = 0.012f, ServiceLeast = 120f, ServiceMost = 900f;
        public const float TyresShare = 0.016f, TyresLeast = 180f, TyresMost = 1400f;
        public const float BrakesShare = 0.008f, BrakesLeast = 90f, BrakesMost = 700f;
        public const float RegistrationBase = 60f, RegistrationShare = 0.002f, RegistrationMost = 300f;
        public const float RegistrationLate = 75f;    // the fee for a late renewal, at the start's prices
        public const int RegistrationEarly = 30;      // days before it runs out that it can be renewed
        public const float PremiumShare = 0.006f, PremiumLeast = 40f, PremiumMost = 2500f;   // for four weeks of cover: a policy's is in proportion
        public const float PremiumPerClaim = 0.25f;   // each claim that still counts adds a quarter
        /// <summary>Days of a policy: a month of the player's calendar.</summary>
        public static int PolicyDays => GameCalendar.MonthDays;
        private const float PremiumDays = 28f;        // the days the premium's figures are written for
        public const int ClaimForgottenAfter = 56;    // days without a claim after which one stops counting
        public static float Excess => Prices.At(100f);             // of a repair bill the owner always pays
        public const float Cover = 0.8f;              // of the rest that the insurer pays
        public static float RoadsideCallOut => Prices.At(95f);     // a mechanic to a breakdown (half for an insured car)
        public static float FuelCallOut => Prices.At(34f);         // a can brought to the roadside
        public const float FuelLitres = 10f;
        public static float FuelPerLitre => Prices.At(2.6f);       // twice the pump price
        public static float TowFee => VehicleTow.Fee;
        public const float ReplaceBelow = 0.35f;      // tyres and brakes are changed at a service when this worn
        public const float WarnBelow = 0.2f;          // and the player is told at this
        public const float WearFrom = 0.3f;           // below this they begin to tell
        public const float GripAtBald = 0.88f;        // of the tyre's grip left at 0
        public const float BrakeAtWorn = 0.80f;       // of the brake torque left at 0
        public const float GraceKm = 8f;              // kilometres a roadside repair holds

        public static float Clamp(float price, float share, float least, float most)
        {
            return Mathf.Round(VehicleCostRules.Bill(VehicleCostRules.Price(price) * share, least, most) / 5f) * 5f;   // a price that is no number is the least, never a charge of NaN
        }

        // The car's list price is at the start's prices; Prices.At brings it to today's.
        public static float Service(float price) => Prices.At(Clamp(price, ServiceShare, ServiceLeast, ServiceMost));
        public static float TyreSet(float price) => Prices.At(Clamp(price, TyresShare, TyresLeast, TyresMost));
        public static float BrakeSet(float price) => Prices.At(Clamp(price, BrakesShare, BrakesLeast, BrakesMost));
        public static float Registration(float price) => Prices.At(Mathf.Round(Mathf.Min(RegistrationMost, RegistrationBase + VehicleCostRules.Price(price) * RegistrationShare) / 5f) * 5f);
        public static float RegistrationLateFee => Prices.At(RegistrationLate);

        public static float Premium(float price, int claims)
        {
            float share = VehicleCostRules.Bill(VehicleCostRules.Price(price) * PremiumShare, PremiumLeast, PremiumMost);
            return Prices.At(Mathf.Round(share * PolicyDays / PremiumDays * (1f + PremiumPerClaim * Mathf.Clamp(claims, 0, 6)) / 5f) * 5f);
        }

        /// <summary>
        /// The premium as charged: the policy's, dearer for a car modified at the custom shop (<paramref name="tuning"/>, 0 for
        /// stock), and never more than the car is worth (VehicleCostRules.OneCharge): a premium is a share of the price.
        /// </summary>
        public static float PremiumOf(float price, int claims, float tuning)
        {
            return VehicleCostRules.OneCharge(Premium(price, claims) * (1f + Mathf.Clamp(VehicleCostRules.Finite(tuning, 0f), 0f, 4f)), price, Prices.Level);
        }

        public static float Payout(float bill, bool reported = false)
        {
            return ReportedRepair.Payout(bill, Excess, Cover, reported);
        }

        public static float ServiceEvery(CarKind kind)   // kilometres
        {
            switch (kind)
            {
                case CarKind.Economy: return 70f;
                case CarKind.Sports: return 40f;
                case CarKind.Luxury:
                case CarKind.Truck: return 50f;
                default: return 60f;
            }
        }

        public static float TyreLife(CarKind kind)       // kilometres
        {
            return kind == CarKind.Sports ? 120f : kind == CarKind.Truck || kind == CarKind.Van ? 200f : 180f;
        }

        public static float BrakeLife(CarKind kind)
        {
            return kind == CarKind.Sports ? 110f : kind == CarKind.Truck ? 120f : 150f;
        }

        /// <summary>How thirsty a kind of car is beside the game's one figure for all.</summary>
        public static float Thirst(CarKind kind)
        {
            switch (kind)
            {
                case CarKind.Economy: return 0.8f;
                case CarKind.Luxury: return 1.25f;
                case CarKind.Sports: return 1.4f;
                case CarKind.Utility: return 1.3f;
                case CarKind.Van: return 1.2f;
                case CarKind.Truck: return 1.6f;
                default: return 1f;
            }
        }

        /// <summary>The chance of a breakdown in the next kilometre: none until the service is overdue; more with heavy damage.</summary>
        public static float BreakdownPerKm(float sinceService, float interval, float damage)
        {
            float odds = damage >= 0.7f ? 0.01f : 0f;
            if (sinceService > interval)
            {
                odds += 0.004f + 0.026f * Mathf.Clamp01((sinceService - interval) / interval);
            }
            return odds;
        }

        public static float Grip(float tyres)
        {
            return tyres >= WearFrom ? 1f : Mathf.Lerp(GripAtBald, 1f, Mathf.Clamp01(tyres / WearFrom));
        }

        public static float BrakeForce(float brakes)
        {
            return brakes >= WearFrom ? 1f : Mathf.Lerp(BrakeAtWorn, 1f, Mathf.Clamp01(brakes / WearFrom));
        }
    }

    /// <summary>The records of the player's cars in the save's modData, by vehicle id; a car the save no longer has is dropped.</summary>
    public static class CarGarage
    {
        private const string Key = "reallife:garage";
        private const string ReportKey = "reallife:carreport";   // the day a police report was handed over for the car, 0 for none

        private static readonly Dictionary<string, CarRecord> Records = new Dictionary<string, CarRecord>(8);
        private static readonly List<string> Scratch = new List<string>(8);

        public static bool Loaded { get; private set; }

        /// <summary>The day a police report on a car break-in or an accident was handed over and has not been used yet; 0 for none.</summary>
        public static int ReportedDay { get; private set; }

        public static void Reset()
        {
            Records.Clear();
            ReportedDay = 0;
            Loaded = false;
        }

        /// <summary>A police report was handed over at a front desk: the insurer takes it with the next repair it pays for.</summary>
        public static void Reported(int day)
        {
            ReportedDay = Mathf.Max(0, day);
        }

        /// <summary>True if a report is in hand for a repair paid today. <see cref="Spend"/> uses it up.</summary>
        public static bool Waives(int today)
        {
            return ReportedRepair.Fresh(ReportedDay, today, Law.Bridges.ReportDays);
        }

        public static void Spend()
        {
            ReportedDay = 0;
        }

        /// <summary>The record of a car, made the first time it is asked for.</summary>
        public static CarRecord For(string id, int today)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }
            if (!Records.TryGetValue(id, out CarRecord record))
            {
                record = new CarRecord { Id = id, RegisteredDay = today };   // a car comes registered
                Records[id] = record;
            }
            return record;
        }

        public static bool Has(string id)
        {
            return id != null && Records.ContainsKey(id);
        }

        public static void Load(Dictionary<string, string> data)
        {
            Records.Clear();
            int mended = 0;
            if (data != null && data.TryGetValue(Key, out string text) && !string.IsNullOrEmpty(text))
            {
                foreach (string row in text.Split(';'))
                {
                    string[] f = row.Split('~');
                    if (f.Length < 12 || string.IsNullOrEmpty(f[0]))
                    {
                        continue;
                    }
                    var record = new CarRecord
                    {
                        Id = f[0], Km = F(f[1]), ServicedKm = F(f[2]), Tyres = Mathf.Clamp01(F(f[3])), Brakes = Mathf.Clamp01(F(f[4])),
                        InsuredUntil = I(f[5]), Claims = I(f[6]), LastClaimDay = I(f[7]), RegisteredDay = I(f[8]), Breakdowns = I(f[9]),
                        Broken = f[10] == "1", GraceKm = F(f[11]),
                        RemindedDay = f.Length > 12 ? I(f[12]) : 0   // appended after the first versions: a row without it reads as never reminded
                    };
                    mended += Mend(record);
                    Records[record.Id] = record;
                }
            }
            if (mended > 0)
            {
                Logger?.Info("Car ownership: " + mended + " value(s) in the saved car records were not numbers or were out of range (an old or damaged save); each was put back within its bounds.");
            }
            ReportedDay = data != null && data.TryGetValue(ReportKey, out string reported) ? I(reported) : 0;
            Loaded = true;
        }

        public static IModLogger Logger;

        /// <summary>
        /// Puts a loaded record's numbers within their bounds (VehicleCostRules): the kilometres, the service reading, the grip
        /// of the tyres and brakes, the claims and every day. Returns how many values it changed. An old save's record
        /// that held a number that is none, or a huge one, would otherwise price a service, a breakdown or a premium from it.
        /// </summary>
        public static int Mend(CarRecord r)
        {
            int today = TimeHelper.CurrentDay, year = GameCalendar.DaysPerYear, changed = 0;
            float km = VehicleCostRules.MendKm(r.Km), serviced = Mathf.Min(VehicleCostRules.MendKm(r.ServicedKm), km), grace = VehicleCostRules.MendKm(r.GraceKm);
            changed += km != r.Km || serviced != r.ServicedKm || grace != r.GraceKm ? 1 : 0;
            r.Km = km;
            r.ServicedKm = serviced;
            r.GraceKm = grace;
            float tyres = VehicleCostRules.MendFraction(r.Tyres), brakes = VehicleCostRules.MendFraction(r.Brakes);
            changed += tyres != r.Tyres || brakes != r.Brakes ? 1 : 0;
            r.Tyres = tyres;
            r.Brakes = brakes;
            int claims = Mathf.Clamp(r.Claims, 0, 6), breakdowns = Mathf.Max(0, r.Breakdowns);
            changed += claims != r.Claims || breakdowns != r.Breakdowns ? 1 : 0;
            r.Claims = claims;
            r.Breakdowns = breakdowns;
            int insured = VehicleCostRules.MendDay(r.InsuredUntil, today, year), claim = VehicleCostRules.MendDay(r.LastClaimDay, today, year);
            int registered = VehicleCostRules.MendDay(r.RegisteredDay, today, year), reminded = VehicleCostRules.MendDay(r.RemindedDay, today, year);
            changed += insured != r.InsuredUntil || claim != r.LastClaimDay || registered != r.RegisteredDay || reminded != r.RemindedDay ? 1 : 0;
            r.InsuredUntil = insured;
            r.LastClaimDay = claim;
            r.RegisteredDay = registered == 0 && r.RegisteredDay != 0 ? today : registered;   // a registration in the far future is read as renewed today
            r.RemindedDay = reminded;
            return changed;
        }

        public static void Save(Dictionary<string, string> data, List<VehicleInstance> owned, List<VehicleInstance> lent)
        {
            if (!Loaded || data == null)
            {
                return;
            }
            Prune(owned, lent);
            var text = new StringBuilder(Records.Count * 64);
            foreach (CarRecord r in Records.Values)
            {
                if (text.Length > 0)
                {
                    text.Append(';');
                }
                text.Append(r.Id).Append('~').Append(S(r.Km)).Append('~').Append(S(r.ServicedKm)).Append('~').Append(S(r.Tyres)).Append('~').Append(S(r.Brakes)).Append('~')
                    .Append(r.InsuredUntil).Append('~').Append(r.Claims).Append('~').Append(r.LastClaimDay).Append('~').Append(r.RegisteredDay).Append('~')
                    .Append(r.Breakdowns).Append('~').Append(r.Broken ? '1' : '0').Append('~').Append(S(r.GraceKm))
                    .Append('~').Append(r.RemindedDay);
            }
            data[Key] = text.ToString();
            if (ReportedDay > 0)
            {
                data[ReportKey] = ReportedDay.ToString(CultureInfo.InvariantCulture);
            }
            else
            {
                data.Remove(ReportKey);
            }
        }

        /// <summary>Drops the records of cars the save no longer has; returns how many.</summary>
        public static int Prune(List<VehicleInstance> owned, List<VehicleInstance> lent)
        {
            Scratch.Clear();
            foreach (string id in Records.Keys)
            {
                if (!Contains(owned, id) && !Contains(lent, id))
                {
                    Scratch.Add(id);
                }
            }
            for (int i = 0; i < Scratch.Count; i++)
            {
                Records.Remove(Scratch[i]);
            }
            int gone = Scratch.Count;
            Scratch.Clear();
            return gone;
        }

        private static bool Contains(List<VehicleInstance> cars, string id)
        {
            for (int i = 0; cars != null && i < cars.Count; i++)
            {
                if (cars[i] != null && cars[i].id == id)
                {
                    return true;
                }
            }
            return false;
        }

        private static float F(string text)
        {
            return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) ? value : 0f;
        }

        private static int I(string text)
        {
            return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : 0;
        }

        private static string S(float value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }
    }
}

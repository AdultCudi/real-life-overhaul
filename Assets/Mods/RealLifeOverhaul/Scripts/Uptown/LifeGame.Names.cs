using System;
using System.Collections.Generic;
using Helpers;
using UnityEngine;

namespace RealLifeOverhaul.Uptown
{
    /// <summary>
    /// The names of the city's shops of the mod's own kinds, put into the game's list of its AI businesses. Once a day the game values every business a rival
    /// runs (CompetitionHelper.UpdateDailyValuation) and looks each up in that list by its name, for where its goods come from; for a name it does not know it
    /// stops with a NullReferenceException: one a shop a day, with the rest of that frame's update lost and the shop's worth never worked out. Each name gets
    /// an entry of its own with the goods source of the kind's donor. An entry names no type, no layout and a corporation that is nobody, so what picks from
    /// the list by those (the game's generator and its daily pass, the mod's own mix pass, a sale between rivals) never opens or sells a shop by one.
    /// Nothing is saved: the list is the process's own, so it is looked at at each load. The same on every machine of a session.
    /// COST: nothing per frame; once a load, behind the loading screen.
    /// </summary>
    internal static partial class LifeGame
    {
        private const string Nobody = "reallife:nobody";   // no rival's id: an entry for a name alone is nobody's to open

        private static readonly Dictionary<string, AiBusinessDefault> NameEntries = new Dictionary<string, AiBusinessDefault>(24, StringComparer.Ordinal);

        /// <summary>Puts every name the mod's shops can trade under into the game's list; the names it knows after it, of <paramref name="of"/>, and how many were new to it.</summary>
        public static int KnowShopNames(out int of, out int added)
        {
            of = added = 0;
            IReadOnlyList<DistrictShopKind> shops = ShopKinds();
            AiBusinessDefault[] all = CompetitionHelper.GetAllBusinessDefaults();
            if (shops == null || all == null)
            {
                return 0;
            }
            var more = new List<AiBusinessDefault>(24);
            for (int i = 0; i < shops.Count; i++)
            {
                IReadOnlyList<string> names = MixRules.ShopNames(shops[i].Type);
                for (int k = 0; k < names.Count; k++)
                {
                    of++;
                    if (CompetitionHelper.GetBusinessDefault(names[k]) == null)
                    {
                        more.Add(NameEntry(names[k], shops[i].Donor, all));
                    }
                }
            }
            if (more.Count > 0 && GameContract.AiBusinesses.Field != null)
            {
                var joined = new AiBusinessDefault[all.Length + more.Count];
                all.CopyTo(joined, 0);
                more.CopyTo(joined, all.Length);
                GameContract.AiBusinesses.Field.SetValue(null, joined);
                added = more.Count;
            }
            int known = 0;
            for (int i = 0; i < shops.Count; i++)
            {
                IReadOnlyList<string> names = MixRules.ShopNames(shops[i].Type);
                for (int k = 0; k < names.Count; k++)
                {
                    known += CompetitionHelper.GetBusinessDefault(names[k]) != null ? 1 : 0;
                }
            }
            return known;
        }

        // The entry of one name, made once a run of the game: its goods come from where the donor kind's first ordinary business has them from.
        private static AiBusinessDefault NameEntry(string name, string donor, AiBusinessDefault[] all)
        {
            if (NameEntries.TryGetValue(name, out AiBusinessDefault entry) && entry != null)
            {
                return entry;
            }
            entry = ScriptableObject.CreateInstance<AiBusinessDefault>();
            entry.hideFlags = HideFlags.DontUnloadUnusedAsset;
            entry.name = "RealLifeOverhaul " + name;
            entry.businessName = name;
            entry.businessTypeName = string.Empty;
            entry.buildingLayout = string.Empty;
            entry.corporationRivalId = Nobody;
            entry.schedule = new List<ScheduleDay>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].businessTypeName == donor && string.IsNullOrEmpty(all[i].corporationRivalId))
                {
                    entry.goodsSource = all[i].goodsSource;
                    break;
                }
            }
            NameEntries[name] = entry;
            return entry;
        }
    }
}

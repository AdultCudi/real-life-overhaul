using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using BAModAPI;
using Helpers;
using Player.HUD.ItemInfoOverlays;

namespace RealLifeOverhaul
{
    /// <summary>
    /// "Click to cook" and "Click to make a coffee" on the home's cookers and coffee machines, and "Click to have a glass of water" and
    /// the same coffee on the machines of a business of the player's own or the building of their job (<see cref="WorkBreakRules"/>),
    /// the way the game offers any object's action: a behaviour at the front of CtaManager's list, and ClickToAction on the furniture's
    /// overlay type. The fridge keeps the game's own click (<see cref="HomeFridgeButton"/>).
    /// </summary>
    public static class HomeOffers
    {
        public const string CookKey = "reallife_home_cta_cook";
        public const string CoffeeKey = "reallife_home_cta_coffee";
        public const string WaterKey = "reallife_work_cta_water";

        public static IModLogger Logger;

        private sealed class HomeCta : ICtaBehavior
        {
            private static readonly FeatureGuard FrameGuard = Guard.For("home", "HomeOffers.HomeCta", typeof(HomeCta));   // the game's calls of it (Core/Guard)

            public override bool ShouldShow(EntityController entityController)
            {
                if (FrameGuard.Off)
                {
                    return false;
                }
                try
                {
                    return Offers(entityController);
                }
                catch (Exception fault)
                {
                    return Guard.Failed(FrameGuard, fault, false);
                }
            }

            public override (string, Action) GetCta(EntityController entityController)
            {
                if (FrameGuard.Off)
                {
                    return (string.Empty, (Action)null);
                }
                try
                {
                    var item = entityController as ItemController;
                    HomeWish wish;
                    if (item == null || !Kinds.TryGetValue(item, out wish))
                    {
                        return ("", null);
                    }
                    _pointed = item;
                    return (wish == HomeWish.Coffee ? CoffeeKey : wish == HomeWish.Water ? WaterKey : CookKey, Click);
                }
                catch (Exception fault)
                {
                    return Guard.Failed(FrameGuard, fault, (string.Empty, (Action)null));
                }
            }
        }

        private static readonly Action Click = Clicked;
        private static readonly Dictionary<ItemController, SimpleOverlayType> Marked = new Dictionary<ItemController, SimpleOverlayType>(8);
        private static readonly Dictionary<ItemController, HomeWish> Kinds = new Dictionary<ItemController, HomeWish>(8);   // what a click on it asks for: Cook, Coffee or Water
        private static readonly List<ItemController> Gone = new List<ItemController>(4);
        private static HomeCta _behaviour;
        private static List<ICtaBehavior> _list;
        private static ItemController _pointed;   // what the game last asked about: the one a click is on
        private static bool _failed;
        private static bool _atWork;   // the player is in a workplace (WorkBreaks.AtWork), read once a second by the director

        private static bool Installed => _behaviour != null;

        /// <summary>Whether the player is in a workplace, where the offers on the office's machines are shown (the director says so once a second).</summary>
        public static void Place(bool atWork)
        {
            _atWork = atWork;
        }

        /// <summary>Makes sure the game offers a click on these cookers, coffee machines and water coolers. False if its list could not be reached.</summary>
        public static bool Mark(List<ItemController> cookers, List<ItemController> coffeeMachines, List<ItemController> waterCoolers)
        {
            if (!Installed && !Install())
            {
                return false;
            }
            Add(cookers, HomeWish.Cook);
            Add(coffeeMachines, HomeWish.Coffee);
            Add(waterCoolers, HomeWish.Water);
            if (Marked.Count > cookers.Count + coffeeMachines.Count + waterCoolers.Count)
            {
                Forget(cookers, coffeeMachines, waterCoolers);
            }
            return true;
        }

        private static void Add(List<ItemController> items, HomeWish wish)
        {
            for (int i = 0; i < items.Count; i++)
            {
                ItemController item = items[i];
                if (item != null && !Marked.ContainsKey(item))
                {
                    Marked[item] = item.simpleOverlayType;
                    Kinds[item] = wish;
                    item.simpleOverlayType |= SimpleOverlayType.ClickToAction;
                    if (Meta.Dev.Verbose)
                    {
                        string what = wish == HomeWish.Coffee ? "Click to make a coffee" : wish == HomeWish.Water ? "Click to have a glass of water" : "Click to cook";
                        Logger?.Info("Home check (offer): '" + what + "' is on " + item.itemName + " at "
                                     + item.transform.position.ToString("F1", CultureInfo.InvariantCulture) + ".");
                    }
                }
            }
        }

        // Furniture of a building that has been left is gone with it; a piece that was sold is no longer of this one.
        private static void Forget(List<ItemController> cookers, List<ItemController> coffeeMachines, List<ItemController> waterCoolers)
        {
            Gone.Clear();
            foreach (KeyValuePair<ItemController, SimpleOverlayType> pair in Marked)
            {
                if (pair.Key == null || (!cookers.Contains(pair.Key) && !coffeeMachines.Contains(pair.Key) && !waterCoolers.Contains(pair.Key)))
                {
                    Gone.Add(pair.Key);
                }
            }
            for (int i = 0; i < Gone.Count; i++)
            {
                SimpleOverlayType before;
                if (Gone[i] != null && Marked.TryGetValue(Gone[i], out before))
                {
                    Gone[i].simpleOverlayType = before;
                }
                Marked.Remove(Gone[i]);
                Kinds.Remove(Gone[i]);
            }
            Gone.Clear();
        }

        private static bool Install()
        {
            if (_failed)
            {
                return false;
            }
            try
            {
                FieldInfo field = GameContract.CtaBehaviours.Field;   // (resolved once: Core/GameContract)
                _list = field != null ? field.GetValue(null) as List<ICtaBehavior> : null;
                if (_list == null)
                {
                    _failed = true;
                    Logger?.Warn("Home: the game's list of click actions was not found, so cookers, coffee machines and water coolers cannot be clicked. "
                                 + "Cooking is still a button in the fridge's own panel.");
                    return false;
                }
                _behaviour = new HomeCta();
                _list.Insert(0, _behaviour);   // asked first: it answers only for a cooker or a coffee machine at home, everything else goes on as before
                if (Meta.Dev.Verbose)
                {
                    Logger?.Info("Home check (offer): the home's click actions are in the game's list (" + _list.Count + " entries): PASS.");
                }
                return true;
            }
            catch (Exception e)
            {
                _failed = true;
                _behaviour = null;
                Logger?.Error(e);
                return false;
            }
        }

        public static void Remove()
        {
            try
            {
                if (_list != null && _behaviour != null)
                {
                    _list.Remove(_behaviour);
                }
                foreach (KeyValuePair<ItemController, SimpleOverlayType> pair in Marked)
                {
                    if (pair.Key != null)
                    {
                        pair.Key.simpleOverlayType = pair.Value;
                    }
                }
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
            Marked.Clear();
            Kinds.Clear();
            _behaviour = null;
            _list = null;
            _pointed = null;
            _failed = false;
            _atWork = false;
        }

        // Asked by the game for whatever the pointer is on: one type test and one look-up unless it is one of ours.
        private static bool Offers(EntityController entity)
        {
            var item = entity as ItemController;
            HomeWish wish;
            if (item == null || !Kinds.TryGetValue(item, out wish) || !Settings.HomeLife || HomeDirector.Instance == null || PlayerHelper.IsUsingVehicle)
            {
                return false;
            }
            if (wish != HomeWish.Water && Settings.HomeRoutines && HomeTidy.AtHome())
            {
                return true;   // a cooker or a coffee machine at home
            }
            return wish != HomeWish.Cook && WorkBreakRules.Offered(Settings.HomeWorkBreaks, Settings.HomeLife, _atWork);   // a coffee machine or a water cooler at work
        }

        private static void Clicked()
        {
            ItemController item = _pointed;
            try
            {
                HomeWish wish;
                if (item == null || !Kinds.TryGetValue(item, out wish))
                {
                    return;
                }
                HomeDirector.Instance?.OfferClicked(wish, item);
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }
    }
}

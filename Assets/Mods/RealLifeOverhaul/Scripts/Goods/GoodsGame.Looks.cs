using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BigAmbitions.SaveSystem;
using Helpers;
using UnityEngine;

namespace RealLifeOverhaul.Goods
{
    /// <summary>
    /// The goods' looks. The game makes every item from a prefab it finds by the item's name, and shows it in its lists by a
    /// picture found the same way; a good of the mod's has neither in the game's files, so each is handed over where the game
    /// keeps what it has already found. A good that is put down (a flower, a tub, a bottle) is a copy of the game's own flower
    /// or gift, kept asleep for the whole run and copied by the game each time it makes one; the copy carries
    /// <see cref="GoodsLook"/>, which gives it the good's model. The five shelves that show goods are copies of the game's own
    /// carrying <see cref="GoodsShelf"/>, which stands a good's models on the shelf when it is stocked with one. Without the
    /// models (still being read, or missing) everything stands as the game's own flower, gift or shelf, and works the same.
    /// </summary>
    public static partial class GoodsGame
    {
        private static readonly string[] Donors = { "CheapFlower", "ExpensiveFlower", "CheapGift", "ExpensiveGift" };
        private static readonly Sprite[] Icons = new Sprite[GoodsCatalogue.All.Length];
        private static readonly GameObject[] ItemLooks = new GameObject[GoodsCatalogue.All.Length];
        private static readonly GameObject[] ShelfLooks = new GameObject[GoodsCatalogue.Shelves.Length];
        private static GameObject _holder;
        private static bool _noCache, _noDonor;

        /// <summary>The pictures of the goods the game's lists show.</summary>
        public static int PicturesGiven { get; private set; }

        /// <summary>The prefabs made for the goods and their shelves, and how many there are to make.</summary>
        public static int LooksMade
        {
            get
            {
                int n = 0;
                for (int i = 0; i < ItemLooks.Length; i++)
                {
                    n += ItemLooks[i] != null ? 1 : 0;
                }
                for (int s = 0; s < ShelfLooks.Length; s++)
                {
                    n += ShelfLooks[s] != null ? 1 : 0;
                }
                return n;
            }
        }

        public static int LooksWanted
        {
            get
            {
                int n = GoodsCatalogue.Shelves.Length;
                for (int i = 0; i < GoodsCatalogue.All.Length; i++)
                {
                    n += GoodsCatalogue.Stands(GoodsCatalogue.All[i]) ? 1 : 0;
                }
                return n;
            }
        }

        // ---------------------------------------------------------------- pictures

        // At the game's start: each good's picture read from the PNG the mod ships, kept for the run.
        private static void Pictures()
        {
            for (int i = 0; i < GoodsCatalogue.All.Length; i++)
            {
                GoodDef good = GoodsCatalogue.All[i];
                string path = Path.Combine(_root ?? string.Empty, "Bundles", "goods_icons", good.Id + ".png");
                if (Icons[i] != null || Made[i] == null || !File.Exists(path))
                {
                    continue;
                }
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = "RLO goods icon " + good.Id, hideFlags = HideFlags.DontUnloadUnusedAsset };
                if (!texture.LoadImage(File.ReadAllBytes(path), true))
                {
                    Object.Destroy(texture);
                    continue;
                }
                texture.wrapMode = TextureWrapMode.Clamp;
                Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
                sprite.name = texture.name;
                sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
                Icons[i] = sprite;
                Made[i].icon = sprite;
            }
            PictureKeys();
        }

        // The pictures where the game keeps the icons it has already loaded, by item name, and each one's address among the
        // addresses the game knows: a list of the game's that asks whether an item has a picture then finds this one.
        private static void PictureKeys()
        {
            var cache = GameContract.ItemIcons.Field?.GetValue(null) as Dictionary<string, Sprite>;
            var keys = GameContract.GoodsIconKeys.Field?.GetValue(null) as Dictionary<string, string>;
            int given = 0;
            for (int i = 0; i < GoodsCatalogue.All.Length && cache != null; i++)
            {
                if (Icons[i] == null)
                {
                    continue;
                }
                GoodDef good = GoodsCatalogue.All[i];
                cache[good.Item] = Icons[i];
                if (keys != null)
                {
                    keys["itemicons/" + good.Id + ".png"] = "ItemIcons/" + good.Id + ".png";
                }
                given++;
            }
            PicturesGiven = given;
        }

        // ---------------------------------------------------------------- prefabs

        private static Transform Holder()
        {
            if (_holder == null)
            {
                _holder = new GameObject("RealLifeOverhaul.Goods");
                _holder.SetActive(false);   // what is made under it never wakes: the game only ever copies it
                Object.DontDestroyOnLoad(_holder);
            }
            return _holder.transform;
        }

        // The goods' prefabs and the shelves' under the names the game asks for. Made once a run and put back into the game's
        // lookup whenever it has been emptied (a return to the main menu). A prefab of the game's that is not among its addresses
        // is never asked for: the game would then read every mod's bundles through for it.
        private static void Looks()
        {
            FieldInfo f = GameContract.GoodsPrefabCache.Field;
            IDictionary cache = f != null ? f.GetValue(null) as IDictionary : null;
            if (cache == null)
            {
                if (!_noCache)
                {
                    _noCache = true;
                    Logger?.Warn("Goods: this build of the game keeps its prefabs somewhere else; a good put down cannot be made, and none is sold until an update of the mod.");
                }
                return;
            }
            for (int i = 0; i < GoodsCatalogue.All.Length; i++)
            {
                GoodDef good = GoodsCatalogue.All[i];
                if (Made[i] == null || !GoodsCatalogue.Stands(good))
                {
                    continue;
                }
                if (ItemLooks[i] == null)
                {
                    ItemLooks[i] = MakeItem(good);
                }
                if (ItemLooks[i] != null)
                {
                    Put(cache, "Prefabs/" + good.Id + ".prefab", ItemLooks[i]);
                }
            }
            for (int s = 0; s < GoodsCatalogue.Shelves.Length; s++)
            {
                ShelfPlan plan = GoodsCatalogue.Shelves[s];
                if (ShelfLooks[s] == null)
                {
                    ShelfLooks[s] = MakeShelf(plan);
                }
                if (ShelfLooks[s] != null)
                {
                    Put(cache, "Prefabs/" + plan.Item + ".prefab", ShelfLooks[s]);
                }
            }
        }

        /// <summary>True while every good that can be put down has its prefab: without one the game cannot make the good, so none is offered.</summary>
        public static bool LooksWhole
        {
            get
            {
                for (int i = 0; i < GoodsCatalogue.All.Length; i++)
                {
                    if (Made[i] != null && GoodsCatalogue.Stands(GoodsCatalogue.All[i]) && ItemLooks[i] == null)
                    {
                        return false;
                    }
                }
                return true;
            }
        }

        private static void Put(IDictionary cache, string key, GameObject look)
        {
            if (!ReferenceEquals(cache[key], look))
            {
                cache[key] = look;
            }
        }

        private static GameObject Donor(string name)
        {
            return AddressableResolver.IsValidAddressableKey("Prefabs/" + name + ".prefab") ? PrefabHelper.LoadPrefabAssetByName(name) : null;
        }

        // A good that is put down: the game's own flower or gift copied, named as the good, with the component that dresses it.
        // Should the game's prefab of that name be gone, any other of its flowers and gifts serves.
        private static GameObject MakeItem(GoodDef good)
        {
            GameObject donor = Donor(GoodsCatalogue.PrefabOf(good));
            for (int d = 0; donor == null && d < Donors.Length; d++)
            {
                donor = Donor(Donors[d]);
            }
            if (donor == null || donor.GetComponent<ItemController>() == null)
            {
                if (!_noDonor)
                {
                    _noDonor = true;
                    Logger?.Warn("Goods: the game's flower and gift prefabs are not where they were; a good put down cannot be made, and none is sold until an update of the mod.");
                }
                return null;
            }
            GameObject copy = Object.Instantiate(donor, Holder());
            copy.name = good.Id;
            copy.GetComponent<ItemController>().itemName = good.Item;
            copy.AddComponent<GoodsLook>();
            return copy;
        }

        // A shelf of the game's copied, with the component that stands a good's models on it when it is stocked with one.
        private static GameObject MakeShelf(ShelfPlan plan)
        {
            GameObject donor = Donor(plan.Prefab);
            if (donor == null || donor.GetComponent<ShelfController>() == null || donor.transform.Find(GoodsShelf.Visuals) == null)
            {
                return null;   // the shelf then shows a good as the game shows any it has no places for: its own box
            }
            GameObject copy = Object.Instantiate(donor, Holder());
            copy.name = donor.name;
            copy.AddComponent<GoodsShelf>();
            return copy;
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BigAmbitions.Items;
using Blueprints;
using Entities;
using Helpers;
using RealLifeOverhaul.Photos;
using UI.InteriorDesigner;
using UI.Tasks;

namespace RealLifeOverhaul.Goods
{
    /// <summary>
    /// The goods and blueprints. A blueprint goes to other players, so none leaves with a good's name on a shelf or a sign: the
    /// moment one is saved, whatever the option says, its file is written again with the game's own goods and each good's name kept
    /// beside (<see cref="GoodsBlueprint"/>). The game says that a blueprint is saved once its file is written and before the
    /// panel that saved it can be used again. Where the goods trade, a shop an installation firm has furnished gets its goods
    /// back: the director's look sees that the firm's order is gone, and one walk over that shop's pieces does it; the option
    /// coming on, and a city load, walk all the player's shops once.
    /// </summary>
    public static partial class GoodsGame
    {
        private static readonly UTF8Encoding FileText = new UTF8Encoding(false);   // as the game writes the file: without a mark of its own at the start
        private static readonly Action<bool> BlueprintSaved = Guard.Way<bool>(OnBlueprintSaved);   // never skipped, as what a save keeps out of its file; made once, since the event compares
        private static readonly List<InteriorInstallationFirmContract> Orders = new List<InteriorInstallationFirmContract>(4);   // the firms' orders at the last look

        private static void BlueprintsStart()
        {
            SaveBlueprintUI.onClosed -= BlueprintSaved;
            SaveBlueprintUI.onClosed += BlueprintSaved;
        }

        private static void OnBlueprintSaved(bool saved)
        {
            BuildingManager manager = saved ? InstanceBehavior<BuildingManager>.Instance : null;
            string name = manager != null && manager.buildingRegistration != null ? manager.buildingRegistration.blueprintName : null;
            if (!string.IsNullOrEmpty(name))
            {
                CleanBlueprint(BlueprintsFolderLoader.GetBlueprintFolder(name));
            }
        }

        // One blueprint's folder: its layout written again when it names a good. True when it was.
        private static bool CleanBlueprint(string folder)
        {
            string file = Path.Combine(folder, BlueprintsFolderLoader.LayoutFileName);
            string clean = File.Exists(file) ? GoodsBlueprint.Clean(File.ReadAllText(file)) : null;
            if (clean == null)
            {
                return false;
            }
            byte[] bytes = FileText.GetBytes(clean);
            if (!PhotoStore.WriteWhole(file, bytes, bytes.Length))
            {
                Logger?.Warn("Goods: the blueprint " + Path.GetFileName(folder) + " could not be written again; a game without the mod cannot furnish a shop with it.");
                return false;
            }
            return true;
        }

        /// <summary>
        /// Every blueprint on this machine cleaned of the goods' names, for "prepare this save for removing the mod": those saved
        /// with the first versions that had the goods still hold them. Returns how many were written again.
        /// </summary>
        public static int CleanBlueprints()
        {
            int n = 0;
            string all = Path.GetDirectoryName(BlueprintsFolderLoader.GetBlueprintFolder("x"));   // the game's folder of them: it hands out a blueprint's own only
            string[] folders = string.IsNullOrEmpty(all) || !Directory.Exists(all) ? new string[0] : Directory.GetDirectories(all);
            for (int f = 0; f < folders.Length; f++)
            {
                try
                {
                    n += CleanBlueprint(folders[f]) ? 1 : 0;
                }
                catch (Exception e)
                {
                    Logger?.Error(e);   // one file that cannot be read does not keep the others
                }
            }
            return n;
        }

        /// <summary>
        /// Once a look: an order of an installation firm's that is gone since the last one has furnished its shop, which gets the
        /// goods its blueprint names while they trade. A handful of references compared; nothing is made.
        /// </summary>
        public static void LookAtOrders(GameInstance save, bool on)
        {
            List<InteriorInstallationFirmContract> now = save.interiorInstallationFirmContracts;
            for (int o = Orders.Count - 1; o >= 0; o--)
            {
                InteriorInstallationFirmContract order = Orders[o];
                if (now != null && now.Contains(order))
                {
                    continue;
                }
                Orders.RemoveAt(o);
                if (on)
                {
                    Unwrap(BuildingHelper.GetBuildingRegistration(order.addressToDoTheInstallation));
                }
            }
            for (int o = 0; now != null && o < now.Count; o++)
            {
                if (now[o] != null && !Orders.Contains(now[o]))
                {
                    Orders.Add(now[o]);
                }
            }
        }

        // The goods came to this city: every shop of the player's that was furnished while they were away.
        private static void UnwrapAll(GameInstance save)
        {
            Orders.Clear();   // another city's, or seen again at the next look
            for (int r = 0; save.BuildingRegistrations != null && r < save.BuildingRegistrations.Count; r++)
            {
                Unwrap(save.BuildingRegistrations[r]);
            }
        }

        // One shop: each shelf and sign with a good's name beside it is set to the good, and the game works out what hangs on
        // what a shop's shelves are set to, as it does when a player sets one.
        private static void Unwrap(BuildingRegistration reg)
        {
            if (!GoingPublic.Mine(reg) || reg.itemInstances == null || !GameRegistrations.Found(reg))
            {
                return;
            }
            int set = 0;
            foreach (ItemInstance piece in reg.itemInstances.Values)
            {
                if (piece != null && GoodsCatalogue.Is(piece.worldSpaceTextValue))
                {
                    set += Unwrap(piece) ? 1 : 0;
                    piece.worldSpaceTextValue = string.Empty;
                }
            }
            if (set > 0)
            {
                BusinessHelper.UpdateCustomerCapacity(reg);
                TasksUI.UpdateTasksFromBusiness(reg);
                CustomerDraw.Redraw(reg);
            }
        }

        private static bool Unwrap(ItemInstance piece)
        {
            string shown = GoodsBlueprint.Back(piece.worldSpaceTextValue, piece.linkedItemName, 0);
            if (shown != null)
            {
                piece.linkedItemName = shown;
            }
            CargoInstance stock = piece.cargoInstances != null && piece.cargoInstances.Count == 1 ? piece.cargoInstances[0] : null;
            string sold = stock != null ? GoodsBlueprint.Back(piece.worldSpaceTextValue, stock.itemName, stock.amount) : null;
            if (sold == null)
            {
                return shown != null;
            }
            stock.itemName = sold;
            stock.ResetItemCached();
            if (piece.playerItemPurchaserSettings != null && StandOf(sold) == piece.playerItemPurchaserSettings.itemName)
            {
                piece.playerItemPurchaserSettings.itemName = sold;
            }
            return true;
        }
    }
}

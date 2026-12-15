using System;
using System.Collections.Generic;
using BAModAPI;
using Controllers;
using Helpers;
using Localizor;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Ui;
using TMPro;
using UI;
using UI.Notification;
using UI.PurchaseVehicle;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Vehicles.VehicleTypes;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The one place that touches the game's vehicle purchase panel for the work ordered with a car (<see cref="DealWork"/>): the Custom work
    /// button on the game's own panel (a copy of its Cancel button, made once per city and put beside it), the listeners on Buy and on the delivery
    /// switch, the car on the showcase wearing the order, and the player's vehicle list the new car is found in. The kit's panel presses the
    /// same Buy button and reads this class for its own button. COST: nothing per frame; the panel's events, a click, and from the director's
    /// quarter-second tick one reference comparison and, with an order kept, a pass over the save's vehicle ids.
    /// </summary>
    public static class DealWorkGame
    {
        public static IModLogger Logger;

        private static DealWorkPanel _panel;
        private static GameObject _button;
        private static TMP_Text _label;
        private static Button _buy;
        private static Toggle _delivery;
        private static UnityAction _onBuy;
        private static UnityAction<bool> _onDelivery;
        private static bool _failed;
        private static bool _held;                  // the Buy button was switched off by this order's money check

        private static GarageCar _look;             // the showcase car wearing the order
        private static object _lookOf;              // the showcase it was made for
        private static bool _frameFits;
        private static object _colourSeen;          // the colour the game last gave the showcase: a cell clicked writes over the mod's paint
        private static readonly GarageBuild View = new GarageBuild();

        /// <summary>Puts the button in the game's purchase panel, once per city, beside Cancel. False if the panel is not built as expected (said once in Player.log).</summary>
        public static bool Install()
        {
            if (_panel != null)
            {
                return true;
            }
            if (_failed || !GarageDirector.Working)   // made even with the option off, asleep: a button added after the kit has hidden the panel would stand over it
            {
                return false;
            }
            try
            {
                PurchaseVehicleUI ui = VehicleBuyGame.Ui();
                if (ui == null)
                {
                    return false;   // the interface is not there yet: asked again at the next walk
                }
                GameObject panel = BuyKits.Get<GameObject>(GameContract.CarPanel, ui);
                Button cancel = BuyKits.Get<Button>(GameContract.CarCancel, ui);
                Button buy = BuyKits.Get<Button>(GameContract.CarBuy, ui);
                Toggle delivery = BuyKits.Get<Toggle>(GameContract.CarDelivery, ui);
                if (panel == null || cancel == null || buy == null || delivery == null || cancel.transform.parent == null || cancel.GetComponentInChildren<TMP_Text>(true) == null)
                {
                    _failed = true;
                    UiClone.Fallback("the game's vehicle purchase panel has no Cancel button to copy, so work is ordered at the repair bays only");
                    return false;
                }
                using var piece = SessionWatch.Piece("game UI: the purchase panel's custom work button being copied from the game's own");
                Transform list = cancel.transform.parent;
                Transform holder = UiClone.Dormant(list, "RealLifeOverhaul Custom Work Holder");
                GameObject copy = UiClone.Asleep(cancel.gameObject, holder, "RealLifeOverhaul Custom Work");
                if (copy == null)
                {
                    UnityEngine.Object.DestroyImmediate(holder.gameObject);
                    _failed = true;
                    return false;
                }
                UiClone.Rewire(copy.transform, Clicked);
                _label = copy.GetComponentInChildren<TMP_Text>(true);
                UiClone.Key(_label, "reallife_dealwork_button");
                copy.SetActive(false);
                copy.transform.SetParent(list, false);
                copy.transform.SetSiblingIndex(cancel.transform.GetSiblingIndex() + 1);
                UnityEngine.Object.DestroyImmediate(holder.gameObject);
                _button = copy;
                _buy = buy;
                _delivery = delivery;
                _onBuy = Guard.Listener(OnBuy);
                _onDelivery = Guard.Listener<bool>(OnDelivery);
                _buy.onClick.AddListener(_onBuy);
                _delivery.onValueChanged.AddListener(_onDelivery);
                _panel = panel.AddComponent<DealWorkPanel>();   // on the object the game switches (panel), which OnEnable and OnDisable follow
                if (Meta.Dev.Verbose)
                {
                    Logger?.Info("Garage check (dealership order): 'Custom work' is a button in the game's purchase panel beside Cancel, listening to Buy and to the delivery switch: PASS.");
                }
                if (panel.activeInHierarchy)
                {
                    PanelShown();
                }
                return true;
            }
            catch (Exception e)
            {
                _failed = true;
                Logger?.Error(e);
                UiClone.Fallback("the custom work button could not be put in the game's purchase panel, so work is ordered at the repair bays only");
                Remove();
                return false;
            }
        }

        /// <summary>Everything given back: the order ended, the showcase as the game made it, the button and the listeners off the panel.</summary>
        public static void Remove()
        {
            try
            {
                DealWork.Drop("the dealership order was let go", null);
                Release();
                if (_buy != null && _onBuy != null)
                {
                    _buy.onClick.RemoveListener(_onBuy);
                }
                if (_delivery != null && _onDelivery != null)
                {
                    _delivery.onValueChanged.RemoveListener(_onDelivery);
                }
                if (_button != null)
                {
                    UnityEngine.Object.Destroy(_button);
                }
                if (_panel != null)
                {
                    UnityEngine.Object.Destroy(_panel);
                }
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
            _panel = null;
            _button = null;
            _label = null;
            _buy = null;
            _delivery = null;
            _onBuy = null;
            _onDelivery = null;
            _failed = false;
        }

        // ---- the panel's events

        /// <summary>The game has filled the panel and switched it on: this car is offered work or it is not.</summary>
        internal static void PanelShown()
        {
            try
            {
                _held = false;   // the game gives the Buy button back at every opening
                ShowcaseVehicleController show = Asset() as ShowcaseVehicleController;
                if (DealWork.Order != null && !ReferenceEquals(DealWork.Order.Asset, show))
                {
                    DealWork.Drop("the panel opened on another car", null);
                }
                if (show != null && DealWork.Active && !Delivery() && Offered(show, out string type, out CarKind kind, out int price, out float seconds, out float top))
                {
                    DealWork.Prepare(show, type, type.GetLocalization(), kind, price, seconds, top);
                }
                Refresh();
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        /// <summary>The game has switched the panel off: for good (the order ends) or, while the city map is open, for a moment (it stays).</summary>
        internal static void PanelHidden()
        {
            try
            {
                if (CityMap.IsOpen)
                {
                    return;   // the game hides the panel under the map and gives it back
                }
                if (DealWork.Order != null && DealWork.Order.Source == DealSource.Showcase)
                {
                    DealWork.Drop("the purchase panel was closed", null);   // a stand's order and the showroom's are not the panel's
                }
                Refresh();
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        // The Buy button's own press, after the game's: the order is looked for in the next quarter of a second's tick.
        private static void OnBuy()
        {
            if (!DealWork.Kept)
            {
                return;
            }
            if (Delivery())
            {
                DropForDelivery();
                return;
            }
            DealWork.Arm();
        }

        // The game's own listener runs first and may set the switch back (no warehouse), which calls this again with false: so the switch is read, not the argument.
        private static void OnDelivery(bool _)
        {
            if (Delivery())
            {
                DropForDelivery();
            }
            else if (_panel != null && _panel.isActiveAndEnabled)
            {
                PanelShown();   // back to a car handed over at once: offered work again
            }
            Refresh();
        }

        private static void DropForDelivery()
        {
            DealWork.Drop("delivery was switched on", DealWork.Kept ? "reallife_dealwork_delivery" : null);
            Refresh();
        }

        /// <summary>The Custom work button's click, on either interface.</summary>
        public static void Clicked()
        {
            DealOrder order = DealWork.Order;
            if (order == null || !DealWork.Active || !Showing(order.Asset) || Delivery() || PurchaseVehicleUI.IsShowcaseAnimationRunning)
            {
                return;
            }
            GarageDirector director = GarageDirector.Instance;
            if (director == null || !GarageDirector.Working || director.Shop.IsOrder)
            {
                return;
            }
            if (!director.Shop.OpenOrder(order, LookFor(order)))
            {
                Logger?.Info("Garage check (dealership order): the order's list could not be opened: FAIL.");
            }
        }

        // ---- what the panel is buying

        private static IPurchasableAsset Asset()
        {
            PurchaseVehicleUI ui = VehicleBuyGame.Ui();
            return ui != null ? BuyKits.Get<IPurchasableAsset>(GameContract.CarAsset, ui) : null;
        }

        /// <summary>True while the panel is open on this very car (the city map's hiding it does not count).</summary>
        internal static bool Showing(object asset)
        {
            return PurchaseVehicleUI.IsPanelOpen && asset != null && ReferenceEquals(Asset(), asset);
        }

        /// <summary>The panel's own button for this car is shown for a showcase car of a kind the shop works on, with the option on and no delivery asked.</summary>
        internal static bool Delivery()
        {
            return _delivery != null && _delivery.isOn;
        }

        /// <summary>The player's money, whole units.</summary>
        internal static long Money()
        {
            GameInstance save = SaveGameManager.Current;
            return save != null ? (long)Mathf.FloorToInt(save.Money) : 0L;
        }

        // A showcase car the shop works on: its type, the kind the mod gives it, the game's price and the standard figures of a new one.
        private static bool Offered(ShowcaseVehicleController show, out string type, out CarKind kind, out int price, out float seconds, out float top)
        {
            type = show.vehicleName;
            price = 0;
            if (!Standard(type, out kind, out seconds, out top))
            {
                return false;
            }
            price = Mathf.CeilToInt(show.GetPurchasePrice());
            return true;
        }

        /// <summary>
        /// Whether a car of this type is a car the shop works on, and if so its kind and the standard 0 to 100 km/h time and top speed of a new one (-1 each with car tuning off).
        /// The type is read from the game's own list, as the panel's car is; a car of the mod's own stands as a motor car of the table's kind when the game does not list it yet.
        /// </summary>
        internal static bool Standard(string type, out CarKind kind, out float seconds, out float top)
        {
            kind = CarKind.Untouched;
            seconds = top = -1f;
            VehicleType t = !string.IsNullOrEmpty(type) ? VehicleTypeHelper.GetVehicleType(type) : null;
            CarTraits traits = t != null ? new CarTraits(t.IsMotorVehicle, t.spawnInPlayerObject, t.maxSpeed, t.maxCargoCapacity, t.isLuxuryCar, 1200f)
                : new CarTraits(true, false, 70, 8, false, 1200f);
            if (t == null && !ModCarCatalogue.IsOurs(type))
            {
                return false;
            }
            CarSpec spec = CarCatalogue.For(t != null ? t.vehicleTypeName : type, traits);
            if (!DealWorkRules.Offer(t != null ? t.IsMotorVehicle : true, spec.Kind))
            {
                return false;
            }
            kind = spec.Kind;
            if (Settings.CarTuning)
            {
                CarTuning.Targets(spec, out seconds, out top);
            }
            return true;
        }

        /// <summary>Whether the phone's full menu is open (the Car Showroom's order closes it for its pages and opens it again).</summary>
        internal static bool PhoneUp()
        {
            return UI.Smartphone.FullMenu.IsOpen;
        }

        /// <summary>The phone's full menu closed, so that the order's pages do not close themselves for "another screen came up".</summary>
        internal static void ClosePhone()
        {
            UIs uis = InstanceBehavior<UIs>.Instance;
            if (uis != null && uis.fullMenu != null && UI.Smartphone.FullMenu.IsOpen)
            {
                uis.fullMenu.Toggle(false);
            }
        }

        // ---- the button

        /// <summary>The old interface's button shown or hidden for the car on the panel, and its words; the kit reads <see cref="DealWork.ButtonWords"/> itself.</summary>
        internal static void Refresh()
        {
            if (_button == null)
            {
                return;
            }
            bool show = DealWork.Offering(Asset());
            if (_button.activeSelf != show)
            {
                _button.SetActive(show);
            }
            if (show)
            {
                UiClone.Words(_label, DealWork.ButtonWords());
            }
        }

        /// <summary>
        /// The Buy button switched off while the money does not cover the car and the work, given back when it does or when no work is kept. The player is told once, with
        /// <paramref name="missing"/>, why it went dead. (The game's Interact key buys without the button: the work is then not paid for if the money is short, and the player is told.)
        /// </summary>
        internal static void Hold(bool moneyShort, long missing)
        {
            if (_buy == null || _held == moneyShort)
            {
                return;
            }
            _held = moneyShort;
            _buy.interactable = !moneyShort;
            if (moneyShort)
            {
                Notifications.Show(NotificationType.Warning, "reallife_dealwork_short", new Dictionary<string, string>(1) { { "amount", GarageText.Money(missing) } }, 8f);
            }
        }

        /// <summary>True from the game's Purchase until its showcase animation is over: a car was just bought on the panel, by the Buy button or the Interact key.</summary>
        internal static bool PurchaseRunning => PurchaseVehicleUI.IsShowcaseAnimationRunning;

        // ---- the car on the showcase

        /// <summary>The showcase car wearing the order, made once for the car on the panel and its frame measured against the shop's table.</summary>
        private static GarageCar LookFor(DealOrder order)
        {
            if (_look != null && ReferenceEquals(_lookOf, order.Asset))
            {
                return _look;
            }
            Release();
            var show = order.Asset as ShowcaseVehicleController;
            _look = GarageCar.OfShowcase(show, order.Type, order.Kind);
            _lookOf = order.Asset;
            _frameFits = false;
            _colourSeen = _look != null ? _look.ColourKey : null;
            if (_look == null)
            {
                Logger?.Info("Garage check (dealership order): the showcase of " + order.Type + " has no car features, so it shows nothing of the work and the paint is not offered: PASS.");
                return null;
            }
            _frameFits = Measure(_look, order.Type, out string line);
            if (Meta.Dev.Verbose)
            {
                Logger?.Info("Garage check (dealership order): " + line + ": PASS.");
            }
            return _look;
        }

        // Whether the showcase's body is the body the shop's table describes: measured once, in the space of the object the table's rows are in.
        private static bool Measure(GarageCar look, string type, out string line)
        {
            if (!GarageFit.TryGet(type, out CarFit fit))
            {
                line = "the shop's table has no body for " + type + ", so no fitted part or underglow is drawn on the showcase; they are fitted when the car is handed over";
                return false;
            }
            Transform root = look.Root;
            Renderer[] bodies = look.Bodies;
            float minZ = float.MaxValue, maxZ = float.MinValue, half = 0f;
            bool any = false;
            for (int i = 0; bodies != null && i < bodies.Length; i++)
            {
                Renderer body = bodies[i];
                Mesh mesh = body is SkinnedMeshRenderer skinned ? skinned.sharedMesh : body != null && body.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
                if (mesh == null)
                {
                    continue;
                }
                Matrix4x4 into = root.worldToLocalMatrix * body.localToWorldMatrix;
                Bounds b = mesh.bounds;
                for (int c = 0; c < 8; c++)
                {
                    Vector3 corner = into.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((c & 1) == 0 ? -1f : 1f, (c & 2) == 0 ? -1f : 1f, (c & 4) == 0 ? -1f : 1f)));
                    minZ = Mathf.Min(minZ, corner.z);
                    maxZ = Mathf.Max(maxZ, corner.z);
                    half = Mathf.Max(half, Mathf.Abs(corner.x));
                    any = true;
                }
            }
            Vector3 scale = root.lossyScale;
            bool fits = any && DealWorkRules.FrameFits(fit, minZ, maxZ, half, scale.x, scale.y, scale.z);
            line = "the showcase of " + type + " measures rear " + F2(minZ) + ", front " + F2(maxZ) + ", half width " + F2(half) + ", scale " + F2(scale.x)
                   + " against the table's " + F2(fit.Rear) + ", " + F2(fit.Front) + ", " + F2(fit.HalfWidth)
                   + (fits ? ": the fitted parts and underglow are drawn on it"
                       : ": it is not that body, so no fitted part or underglow is drawn on the showcase; they are fitted when the car is handed over");
            return fits;
        }

        private static string F2(float value)
        {
            return value.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>Shows a cart on the showcase car: paint, finish and lamps always, the fitted parts and the underglow only where the frame fits, never wheels.</summary>
        internal static void Show(GarageCar look, GarageBuild cart)
        {
            if (look == null || cart == null)
            {
                return;
            }
            View.Take(cart);
            View.Wheels = string.Empty;   // wheels need the car's own wheel objects: shown when the car is handed over
            if (!_frameFits)
            {
                View.Spoiler = View.Rack = View.RoofCargo = View.Bar = false;
                View.Glow = -1;
            }
            look.Show(View, true, false, false);
            look.LightGlow(true);
        }

        /// <summary>For the test button: the order shown on the showcase car as it stands (the order's list stays closed).</summary>
        internal static void ShowOrder(DealOrder order)
        {
            Show(LookFor(order), order.Build);
        }

        /// <summary>Whether this cart's fitted parts and underglow are drawn on the showcase (the order's rows say "fitted when handed over" where not).</summary>
        internal static bool Draws => _frameFits;

        /// <summary>The showcase's colour changed (a colour cell was clicked, which the game writes over the mod's paint): the order is put on again.</summary>
        internal static void Watch(DealOrder order)
        {
            if (_look == null)
            {
                return;
            }
            object now = _look.ColourKey;
            if (ReferenceEquals(now, _colourSeen))
            {
                return;
            }
            _colourSeen = now;
            GarageShop shop = GarageDirector.Instance != null ? GarageDirector.Instance.Shop : null;
            GarageBuild build = shop != null && shop.IsOrder ? shop.Cart : order.Kept ? order.Build : null;
            if (build != null)
            {
                _look.Forget();
                Show(_look, build);
            }
        }

        /// <summary>Everything the order put on the showcase taken off again, the Buy button free and the panel's button as the order says.</summary>
        internal static void Release()
        {
            try
            {
                if (_look != null)
                {
                    _look.Clear();
                    UnityEngine.Object.DestroyImmediate(_look);   // now, so a showcase asked for again in this frame finds none
                }
                _look = null;
                _lookOf = null;
                _colourSeen = null;
                _frameFits = false;
                if (_held && _buy != null)
                {
                    _buy.interactable = true;
                }
                _held = false;
                Refresh();
            }
            catch (Exception e)
            {
                Logger?.Error(e);
            }
        }

        // ---- the player's vehicles

        /// <summary>The ids of the player's vehicles now: the snapshot an order is kept against.</summary>
        internal static void Snapshot(HashSet<string> into)
        {
            into.Clear();
            GameInstance save = SaveGameManager.Current;
            List<VehicleInstance> all = save != null ? save.VehicleInstances : null;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                if (all[i] != null && all[i].id != null)
                {
                    into.Add(all[i].id);
                }
            }
        }

        /// <summary>The ids and type names of the player's vehicles now, in the save's order.</summary>
        internal static void Instances(List<string> ids, List<string> types)
        {
            ids.Clear();
            types.Clear();
            GameInstance save = SaveGameManager.Current;
            List<VehicleInstance> all = save != null ? save.VehicleInstances : null;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                if (all[i] != null)
                {
                    ids.Add(all[i].id);
                    types.Add(all[i].vehicleTypeName);
                }
            }
        }

        /// <summary>The kind the made car is, by its real mass, or Untouched if its object is not in the world yet.</summary>
        internal static CarKind KindOfCar(string vehicleId)
        {
            List<VehicleController> all = VehicleHelper.AllPlayerVehicles;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                if (all[i] != null && all[i].vehicleInstance != null && all[i].vehicleInstance.id == vehicleId)
                {
                    return GarageShop.KindOf(all[i]);
                }
            }
            return CarKind.Untouched;
        }

        /// <summary>For the test buttons: whether a vehicle's purchase panel is open.</summary>
        internal static bool PanelIsOpen => PurchaseVehicleUI.IsPanelOpen;

        /// <summary>For the test buttons' check lines: what the showcase car's frame was found to be.</summary>
        internal static string Frame => _look == null ? "no showcase car made yet" : _frameFits ? "the frame fits the shop's table" : "the frame does not fit the shop's table";
    }

    /// <summary>
    /// On the purchase panel's own object, the one the game switches: an opening and a closing of the panel, nothing more. COST: two calls
    /// each time the panel opens or closes, never per frame.
    /// </summary>
    public sealed class DealWorkPanel : MonoBehaviour
    {
        private void OnEnable()
        {
            DealWorkGame.PanelShown();
        }

        private void OnDisable()
        {
            DealWorkGame.PanelHidden();
        }
    }
}

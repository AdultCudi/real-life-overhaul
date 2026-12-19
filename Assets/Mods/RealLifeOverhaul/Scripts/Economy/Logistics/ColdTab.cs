using System;
using System.Collections.Generic;
using System.Reflection;
using Localizor;
using RealLifeOverhaul.BizPace;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Interiors;
using TMPro;
using UI;
using UI.Smartphone;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The Cold store tab of BizMan, for the player's shops, warehouses and factories: the planner on the left (what will spoil before it is
    /// used, and the three presses that prevent it), the cold room and the delivery days on the right (ColdPage writes both). The game shows a
    /// tab only while its name is in BizMan's private "_tabs", made again whenever a business opens, so the tab, a copy of the "Marketing"
    /// button (of "Insight" or "Settings" where a warehouse has none), is put back each time: after the Loyalty, Interior or Marketing tab
    /// where one shows, else before "Settings". The columns are BizMan's own scroll views holding MyEmployees' parts, as the Interior tab's
    /// are. Cost: nothing while BizMan is closed, one flag test a frame while it shows a business.
    /// </summary>
    internal static class ColdTab
    {
        public const string Id = "RealLifeCold";
        private const string InteriorId = "RealLifeInteriors", LoyaltyId = "RealLifeLoyalty";   // the Interior and Loyalty tabs' buttons, where they are there
        private const float BoxWidth = 1150f, BoxGap = 90f;       // pixels: two columns over the 2,390 of the game's Settings page

        private static BizManBusiness _business;
        private static Transform _menu, _containers;
        private static GameObject _button, _page;
        private static InfoBox _left, _right;
        private static FieldInfo _tabsField;
        private static MethodInfo _setTab;
        private static bool _failed;
        internal static bool Dirty;
        internal static int Session;                 // the times BizMan's business view was switched on: a page written in one showing stays while its menu holds the game paused
        private static BuildingRegistration _wroteReg;
        private static string _wroteLocale;
        private static int _wroteSession = -1, _wroteRevision = -1;
        private static readonly int BizWrite = HotSpots.Slot("Trips: ColdTab.Write");
        private static bool _wrote;                  // the boxes hold a page

        /// <summary>A new session (a city loaded): the tab may be put in again.</summary>
        public static void Begin()
        {
            _wrote = false;
            _failed = false;
            Dirty = false;
            ColdPage.Changed = Refresh;
        }

        /// <summary>What the page says has moved (a day's turn, a load, the option): the next showing writes it afresh, and the tab is looked at again.</summary>
        public static void Stale()
        {
            _wrote = false;
            Dirty = true;
        }

        /// <summary>Once a second from the director: the tab is put in BizMan once the game's BizMan is there.</summary>
        public static void Keep()
        {
            if (_failed || (_button != null && _business != null))
            {
                return;
            }
            UIs uis = InstanceBehavior<UIs>.Instance;
            BizManBusiness business = uis != null && uis.fullMenu != null && uis.fullMenu.bizMan != null ? uis.fullMenu.bizMan.business : null;
            if (business == null)
            {
                return;
            }
            try
            {
                Install(business, uis.fullMenu);
            }
            catch (Exception e)
            {
                _failed = true;
                LogisticsDirector.Logger?.Error(e);
                Remove();
            }
        }

        private static void Install(BizManBusiness business, FullMenu menu)
        {
            // BizMan's private pieces, through the game contract
            _menu = GameContract.BizManMenu.Field?.GetValue(business) as Transform;
            _containers = GameContract.BizManContainers.Field?.GetValue(business) as Transform;
            _tabsField = GameContract.BizManTabs.Field;
            _setTab = GameContract.BizManSetTab.Method;
            Transform template = _menu != null ? (_menu.Find("Marketing") ?? _menu.Find("Insight") ?? _menu.Find("Settings")) : null;
            Transform shape = _containers != null ? _containers.Find("Settings") : null;
            Transform source = menu.myEmployees != null ? menu.myEmployees.transform.Find("Layout 30-70/Left/WhiteBox") : null;
            Transform details = GameContract.BizManDetails.Field?.GetValue(business) as Transform;
            Transform scroll = details != null ? details.Find("WhiteBox") : null;   // BizMan's scroll view of a business's details
            if (_menu == null || _containers == null || _tabsField == null || _setTab == null || template == null || shape == null || source == null
                || template.GetComponent<TextMeshProUGUI>() == null)
            {
                UiClone.Fallback("BizMan is not built as expected, so the Cold store tab is not added");
                _failed = true;
                return;
            }
            _business = business;

            // the game's own button, its click ours
            _button = UnityEngine.Object.Instantiate(template.gameObject, _menu, false);
            _button.name = Id;
            _button.SetActive(false);
            UiClone.Key(_button.transform, "reallife_cold_tab");
            UiClone.Rewire(_button.transform, Clicked);
            _button.AddComponent<ColdTabWatch>();

            // the page: the shape of the game's Settings page, with two white boxes
            _page = new GameObject(Id, typeof(RectTransform));
            _page.SetActive(false);
            _page.transform.SetParent(_containers, false);
            var from = (RectTransform)shape;
            var to = (RectTransform)_page.transform;
            to.anchorMin = from.anchorMin;
            to.anchorMax = from.anchorMax;
            to.pivot = from.pivot;
            to.anchoredPosition = from.anchoredPosition;
            to.sizeDelta = from.sizeDelta;
            _left = Column(source, scroll, 0);
            _right = Column(source, scroll, 1);
            if (_left == null || _right == null)
            {
                _failed = true;
                Remove();
                return;
            }
            _page.AddComponent<ColdPageWatch>();
            business.gameObject.AddComponent<ColdTabKeeper>();
            _wrote = false;
            Dirty = true;
            LogisticsDirector.Logger?.Info("Trips: the Cold store tab is in BizMan.");
        }

        // A copy of BizMan's details scroll view, emptied and written with MyEmployees' white box's parts; without that
        // scroll view, the white box itself, which does not scroll.
        private static InfoBox Column(Transform source, Transform scrollSource, int column)
        {
            Transform dormant = UiClone.Dormant(_page.transform, "Templates" + column);
            GameObject parts = UiClone.Asleep(source.gameObject, dormant, "Parts" + column);
            if (parts == null)
            {
                return null;
            }
            UiClone.StripGameScripts(parts, script => Array.IndexOf(AppShell.Harmless, script.GetType().Name) >= 0);
            GameObject scroll = scrollSource != null ? UiClone.Asleep(scrollSource.gameObject, dormant, "Box" + column) : null;
            Transform content = scroll != null ? scroll.transform.Find("Viewport/Content") : null;
            ScrollRect rect = scroll != null ? scroll.GetComponent<ScrollRect>() : null;
            if (content != null && rect != null)
            {
                UiClone.StripGameScripts(scroll, script => Array.IndexOf(AppShell.Harmless, script.GetType().Name) >= 0);
                for (int i = content.childCount - 1; i >= 0; i--)
                {
                    UnityEngine.Object.DestroyImmediate(content.GetChild(i).gameObject);
                }
                var layout = content.GetComponent<VerticalLayoutGroup>();
                if (layout != null)
                {
                    layout.spacing = 30f;   // as MyEmployees' white box spaces its lines
                    layout.childControlWidth = true;
                    layout.childForceExpandWidth = true;
                    layout.childControlHeight = true;
                    layout.childForceExpandHeight = false;
                }
                InfoBox box = InfoBox.Into(parts.transform, dormant, content);
                if (box != null)
                {
                    box.SetAccent(LookRules.Accent("Interior"));
                    UnityEngine.Object.DestroyImmediate(parts);
                    Place(scroll.transform, column);
                    return box;
                }
            }
            if (scroll != null)
            {
                UiClone.Fallback("BizMan's scroll view of a business is not built as expected, so the Cold store tab's columns do not scroll");
                UnityEngine.Object.DestroyImmediate(scroll);
            }
            InfoBox plain = InfoBox.From(parts.transform, dormant);
            if (plain != null)
            {
                plain.SetAccent(LookRules.Accent("Interior"));
                Place(parts.transform, column);
            }
            return plain;
        }

        // The page's whole height, a column wide.
        private static void Place(Transform column, int index)
        {
            column.SetParent(_page.transform, false);
            var rect = (RectTransform)column;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(index * (BoxWidth + BoxGap), 0f);
            rect.sizeDelta = new Vector2(BoxWidth, 0f);
            column.gameObject.SetActive(true);
        }

        /// <summary>The page switched on: written for the business BizMan shows now unless the boxes hold it already (this business, this showing, this language, this state).</summary>
        internal static void Write()
        {
            if (_business == null || _left == null || _right == null)
            {
                return;
            }
            using var timed = BizPaceWatch.Time(BizWrite);   // a step of BizMan's tab change (BizPace)
            if (!Written())
            {
                Rewrite();
            }
        }

        private static int Revision()
        {
            LogisticsDirector d = LogisticsDirector.Instance;
            return d != null ? d.Changes * 31 + d.ColdChanges : -1;
        }

        private static bool Written() =>
            _wrote && _wroteSession == Session && _wroteRevision == Revision() && ReferenceEquals(_business.buildingRegistration, _wroteReg)
            && string.Equals(_wroteLocale, LocalizorManager.LoadedLocale, StringComparison.Ordinal);

        /// <summary>The page written afresh for the business BizMan shows now.</summary>
        internal static void Rewrite()
        {
            if (_business == null || _left == null || _right == null)
            {
                return;
            }
            BuildingRegistration reg = _business.buildingRegistration;
            _wrote = false;
            _left.Clear();
            _right.Clear();
            ColdPage.Lines(reg, new BoxLines(_left), new BoxLines(_right));
            _left.Done();
            _right.Done();
            _wroteReg = reg;
            _wroteSession = Session;
            _wroteRevision = Revision();
            _wroteLocale = LocalizorManager.LoadedLocale;
            _wrote = true;
        }

        // A press on the page (ColdPage.Press): the boxes written afresh if they are showing.
        private static void Refresh()
        {
            if (_page != null && _page.activeInHierarchy)
            {
                UiClone.Safe(Rewrite);
            }
        }

        /// <summary>Opens the tab for the business BizMan shows (the stock page's Cold store button on the RLO interface asks the same).</summary>
        internal static void Open()
        {
            if (_business != null && _page != null)
            {
                Show(Id);
            }
        }

        /// <summary>Everything of the tab's taken out of BizMan.</summary>
        public static void Remove()
        {
            try
            {
                List<string> tabs = Tabs();
                tabs?.Remove(Id);
                if (_business != null)
                {
                    var keeper = _business.GetComponent<ColdTabKeeper>();
                    if (keeper != null)
                    {
                        UnityEngine.Object.Destroy(keeper);
                    }
                }
                if (_page != null && _page.activeSelf)
                {
                    Show(tabs != null && tabs.Count > 1 ? tabs[1] : "Presentation");
                }
                if (_button != null)
                {
                    UnityEngine.Object.Destroy(_button);
                }
                if (_page != null)
                {
                    UnityEngine.Object.Destroy(_page);
                }
            }
            catch (Exception e)
            {
                LogisticsDirector.Logger?.Error(e);
            }
            _button = _page = null;
            _left = _right = null;
            _business = null;
            _wrote = false;
        }

        private static List<string> Tabs()
        {
            return _business != null && _tabsField != null ? _tabsField.GetValue(_business) as List<string> : null;
        }

        private static void Show(string tab)
        {
            if (_business != null && _setTab != null)
            {
                _setTab.Invoke(_business, new object[] { tab });
            }
        }

        private static readonly int BizFix = HotSpots.Slot("Trips: ColdTab.Fix");

        /// <summary>After the game made its list of tabs again: the tab added at its end and its button placed, or taken out.</summary>
        internal static void Fix()
        {
            using var timed = BizPaceWatch.Time(BizFix);   // a step of BizMan's open or switch (BizPace)
            Dirty = false;
            if (_business == null || _button == null)
            {
                return;
            }
            List<string> tabs = Tabs();
            if (tabs == null)
            {
                return;
            }
            bool wanted = ColdPage.Wanted(_business.buildingRegistration);
            if (!wanted)
            {
                tabs.Remove(Id);
                if (_button.activeSelf)
                {
                    _button.SetActive(false);
                }
                if (_page.activeSelf)
                {
                    Show(tabs.Count > 1 ? tabs[1] : "Presentation");
                }
                Dirty = false;
                return;
            }
            if (!tabs.Contains(Id))
            {
                tabs.Add(Id);
            }
            Transform loyalty = _menu.Find(LoyaltyId);
            Transform interior = _menu.Find(InteriorId);
            Transform marketing = _menu.Find("Marketing");
            Transform settings = _menu.Find("Settings");
            Transform before = loyalty != null && loyalty.gameObject.activeSelf ? loyalty : interior != null && interior.gameObject.activeSelf ? interior
                : marketing != null && marketing.gameObject.activeSelf ? marketing : null;
            int at = before != null ? before.GetSiblingIndex() + 1 : settings != null ? settings.GetSiblingIndex() : _menu.childCount - 1;
            if (_button.transform.GetSiblingIndex() != at)
            {
                _button.transform.SetSiblingIndex(at > _button.transform.GetSiblingIndex() ? at - 1 : at);
            }
            if (!_button.activeSelf)
            {
                _button.SetActive(true);
            }
            Dirty = false;   // the button's own switching on is not a change of the game's list
        }

        // As the game's own buttons do, a question first if the settings page has changes not saved.
        private static void Clicked()
        {
            if (_business == null)
            {
                return;
            }
            if (_business.bizManSettings != null && _business.bizManSettings.HasUnsavedChanges)
            {
                GameConfirm.Show(null, "change_character_clothes_unsaved_changes_warning", () => UiClone.Safe(() => Show(Id)), null, null, null, true, true);
                return;
            }
            Show(Id);
        }
    }

    /// <summary>On the game's BizManBusiness: puts the Cold store tab back after the game made its list again. One flag test a frame.</summary>
    internal sealed class ColdTabKeeper : MonoBehaviour
    {
        private static readonly FeatureGuard FrameGuard = Guard.For("trips", "ColdTabKeeper", typeof(ColdTabKeeper));

        private void OnEnable()
        {
            ColdTab.Dirty = true;
            ColdTab.Session++;   // a new showing of the business view: nothing written in the last is taken for this one's
        }

        private static readonly int HotLateUpdate = HotSpots.Slot("Trips: ColdTabKeeper.LateUpdate");
        private void LateUpdate()
        {
            using var hotSpot = HotSpots.Time(HotLateUpdate);
            if (FrameGuard.Off)
            {
                enabled = false;
                return;
            }
            try
            {
                OnLateUpdate();
            }
            catch (Exception e)
            {
                Guard.Fail(FrameGuard, e, this);
            }
        }

        private void OnLateUpdate()
        {
            if (ColdTab.Dirty)
            {
                UiClone.Safe(ColdTab.Fix);
            }
        }
    }

    /// <summary>On the tab's button: the game switching it off is the game making its list of tabs again. No cost a frame.</summary>
    internal sealed class ColdTabWatch : MonoBehaviour
    {
        private void OnDisable()
        {
            ColdTab.Dirty = true;
        }
    }

    /// <summary>On the tab's page: written each time it is shown. No cost a frame.</summary>
    internal sealed class ColdPageWatch : MonoBehaviour
    {
        private void OnEnable()
        {
            UiClone.Safe(ColdTab.Write);
        }
    }
}

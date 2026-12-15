using BAModAPI;
using RealLifeOverhaul.GameUi;
using UnityEngine;

namespace RealLifeOverhaul.Economy.Holding
{
    /// <summary>The Group app on the phone: the game's frame (HoldingApp) for a player with the RLO interface off, the kit's pages (Ui/Ventures/HoldingLive) over it with the interface on.</summary>
    public sealed partial class HoldingDirector
    {
        private PhoneApp _app;
        private HoldingApp _view;
        private bool _gaveUp;           // the game's phone is not built as expected: the app is left off, the rest runs

        private void Install()
        {
            if (!PhoneApp.PhoneUp)
            {
                return;   // the game's phone is not built yet: asked again next time, nothing made for it
            }
            var view = new HoldingApp(this);
            var def = new PhoneAppDef
            {
                Id = AppId,
                TitleKey = "reallife_hold_app",
                Icon = like => AppIconPainter.Paint(like, Glyph(), new Color32(120, 140, 200, 255), new Color32(52, 70, 140, 255), 0.42f, "AppIcon-Holding"),
                Build = view.Build,
                Opened = view.Opened,
                Closed = view.Closed,
                Kit = () => new RealLifeOverhaul.Ui.VentScreen(RealLifeOverhaul.Ui.HoldingLive.Instance, RealLifeOverhaul.Ui.HoldingLive.ScreenId),
                KitScreen = RealLifeOverhaul.Ui.HoldingLive.ScreenId,
                KitIcon = RealLifeOverhaul.Ui.UiIcon.Layout
            };
            _app = PhoneApp.Install(def, out bool tryAgain);
            if (_app == null)
            {
                _gaveUp = !tryAgain;
                if (_gaveUp)
                {
                    Logger?.Warn("Holding: the game's phone is not built as this version expects, so the Group app is left off. The desk sessions, the pool and the Planner's rows still run.");
                }
                return;
            }
            _view = view;
            _app.SetWhy(WhyKeys, WaitingParts);
            PhoneApp.Wants[AppId] = RealLifeOverhaul.Ui.HoldingLive.WantFrom;
            RealLifeOverhaul.Ui.UiShell.Face(_app, def);   // the kit's face over the app, once its switch is on
            Badge();
        }

        private void RemoveApp()
        {
            if (_app != null)
            {
                _app.Remove();
                _app = null;
                _view = null;
            }
        }

        private static Sprite Glyph()
        {
            for (int i = 0; i < AppGlyphs.Length; i++)
            {
                Sprite sprite = GameSprites.Get(AppGlyphs[i]);
                if (sprite != null)
                {
                    return sprite;
                }
            }
            return null;
        }

        /// <summary>Opens the app on a tab (a notice's click, the tests, the Planner).</summary>
        public void Open(int tab)
        {
            RealLifeOverhaul.Ui.HoldingLive.Want(tab, null);
            if (_app != null && _view != null && _running)
            {
                _view.Want(tab);
                _app.Open();
            }
        }

        /// <summary>Something has changed: the Planner's rows, the badge and the pages are written again.</summary>
        internal void Changed(bool alerts = true)
        {
            if (!_running || Save == null)
            {
                return;
            }
            if (alerts)
            {
                BuildAlerts(Save.Day);
            }
            _revision++;
            _offersStale = true;   // what the Deals page offers is read again when it is next written
            Badge();
            if (_view != null)
            {
                _view.Changed();
            }
        }

        private void Badge()
        {
            if (_app != null)
            {
                _app.SetBadge(_app.Showing ? 0 : Waiting());
            }
        }
    }
}

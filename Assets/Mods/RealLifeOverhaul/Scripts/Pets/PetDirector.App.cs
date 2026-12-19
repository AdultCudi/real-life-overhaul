using BAModAPI;
using RealLifeOverhaul.GameUi;
using UnityEngine;

namespace RealLifeOverhaul.Pets
{
    /// <summary>The Pets app on the phone: the game's frame (PetApp) for a player with the RLO interface off, the kit's page (Ui/Ventures/PetsLive) over it with the interface on.</summary>
    public sealed partial class PetDirector
    {
        public const string AppId = "RealLifePets";
        private static readonly string[] AppGlyphs = { "Icon-Heart", "Icon-Family", "Icon-Home" };

        private static int _wantTab = -1;

        private PhoneApp _app;
        private bool _gaveUp;

        private void Install()
        {
            if (!PhoneApp.PhoneUp)
            {
                return;   // the game's phone is not built yet: asked again next time, nothing made for it
            }
            var view = new PetApp();
            var def = new PhoneAppDef
            {
                Id = AppId,
                TitleKey = "reallife_pet_app",
                Icon = like => AppIconPainter.Paint(like, Glyph(), new Color32(214, 150, 84, 255), new Color32(150, 92, 40, 255), 0.42f, "AppIcon-Pets"),
                Build = view.Build,
                Opened = view.Opened,
                Closed = view.Closed,
                Kit = () => new RealLifeOverhaul.Ui.VentScreen(RealLifeOverhaul.Ui.PetsLive.Instance, RealLifeOverhaul.Ui.PetsLive.ScreenId),
                KitScreen = RealLifeOverhaul.Ui.PetsLive.ScreenId,
                KitIcon = RealLifeOverhaul.Ui.UiIcon.TennisBall
            };
            _app = PhoneApp.Install(def, out bool tryAgain);
            if (_app == null)
            {
                _gaveUp = !tryAgain;
                if (_gaveUp)
                {
                    Logger?.Warn("Pets: the game's phone is not built as this version expects, so the Pets app is left off. The pets, their places and the walks go on without it.");
                }
                return;
            }
            RealLifeOverhaul.Ui.UiShell.Face(_app, def);   // the kit's face over the app, once its switch is on
        }

        // The app leaves the phone when the option is switched off; the next look puts it back while the option is on.
        private void RemoveApp()
        {
            if (_app != null)
            {
                _app.Remove();
                _app = null;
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

        /// <summary>Opens the app, on a tab if one is given (PetPages' numbers): for the vet's desk and a notice's click.</summary>
        public static bool OpenApp(int tab = -1)
        {
            _wantTab = tab;
            return PhoneApp.OpenById(AppId);
        }

        /// <summary>The tab the app was asked to open on, once; -1 for none.</summary>
        public static int TakeWantedTab()
        {
            int tab = _wantTab;
            _wantTab = -1;
            return tab;
        }
    }
}

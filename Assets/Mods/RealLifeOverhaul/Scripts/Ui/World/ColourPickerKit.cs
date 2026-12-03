using UI;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.Ui
{
    /// <summary>
    /// The game's custom colour picker (CustomColorPicker, UIs.customColorPicker: a sign's colour, an item's in the
    /// interior designer) framed by the kit while it is open: the game's own colour field (its hue ring, its box and its
    /// hex field) stays as it is and is pressed as it is, the kit's slate drawn round it with the title over it and the
    /// buttons under it. Over the world, taking no key of its own, so the game's Cancel still closes it. Game side.
    /// </summary>
    public sealed class ColourPickerKit : IUiGameScreen
    {
        internal const string Backdrop = "Background", Panel = "Panel", Headline = "Headline", Buttons = "Buttons";

        public string Id => UiWorld.ColourId;

        public string Name => "the colour picker";

        public string Title => UiText.T("custom_color_picker_headline");

        public UiIcon Icon => UiIcon.PaintBrush;

        public UiGameKind Kind => UiGameKind.Overlay;

        public Component Find()
        {
            UIs uis = InstanceBehavior<UIs>.Instance;
            return uis != null ? uis.customColorPicker : null;
        }

        public string Check(Component found)
        {
            if (GameContract.UiWorldColour.Off)
            {
                return GameContract.UiWorldColour.Why;
            }
            Transform panel = found.transform.Find(Panel);
            return found.transform.Find(Backdrop) == null || panel == null || panel.Find(Headline) == null || panel.Find(Buttons) == null
                   || !(GameContract.ColourField.Field?.GetValue(found) is Component)
                ? "its backdrop, its panel's headline and buttons or its colour field are not there" : null;
        }

        public void Conceal(Component found, UiConceal conceal)
        {
            Transform panel = found.transform.Find(Panel);
            conceal.Add(found.transform.Find(Backdrop), true);
            conceal.Add(panel.GetComponent<Image>());   // the panel's own slate only: the colour field on it stays seen
            conceal.Add(panel.Find(Headline));
            conceal.Add(panel.Find(Buttons));
        }

        public IUiScreen Make(Component found) => new ColourPickerScreen((CustomColorPicker)found);
    }

    /// <summary>
    /// The colour picker's frame: the kit's slate round the game's own colour field, the title strip over it with the
    /// close, Cancel and Add under it as the game's own buttons (Cancel puts the colour back as it was; Add keeps it among
    /// the player's colours and uses it). The field itself is never drawn by the kit; what the game leaves open round its
    /// hex box, its hue bar and its colour box is backed with a plain panel of ours (the game's own slate is hidden under the
    /// frame), and the chosen colour shows as a swatch with its hex under the field, which the game's field has no room for.
    /// NPCs pick no colours, so there is no other side. Cost: a layout as the field or the colour moves; four times a second a
    /// read of its place and its colour.
    /// </summary>
    public sealed class ColourPickerScreen : WorldToolScreen, IUiScreen
    {
        private readonly CustomColorPicker _picker;
        private int _buttonsLine = -1;
        private Image _backing;   // the panel's colour behind the game's field, so the world and the designer's panel do not show through it
        private const string BackingName = "RloColourBacking";

        public ColourPickerScreen(CustomColorPicker picker)
        {
            _picker = picker;
        }

        public override string Id => UiWorld.ColourId;

        protected override string Scene => "colour picker";

        private RectTransform Field()
        {
            var field = GameContract.ColourField.Field != null ? GameContract.ColourField.Field.GetValue(_picker) as Component : null;
            return field != null ? field.transform as RectTransform : null;
        }

        protected override long Signature()
        {
            RectTransform f = Field();
            return f == null ? 0 : Mix(Mix(Mix((long)f.position.x, (long)f.position.y), (long)(f.rect.width * 10f + f.rect.height)), Chosen());
        }

        // The colour the game's field holds now as 0xRRGGBB (the hex box's colour, the one Add keeps), or -1 where the field is not read.
        private int Chosen()
        {
            if (GameContract.ColourChosen.Field == null || !(GameContract.ColourChosen.Field.GetValue(_picker) is Color c))
            {
                return -1;
            }
            return UiColourRules.Rgb(c.r, c.g, c.b);
        }

        protected override void Read()
        {
            M.Title = UiText.T("custom_color_picker_headline");
            M.Icon = UiIcon.PaintBrush;
            M.Close = true;
            M.State = null;
            int rgb = Chosen();
            if (rgb >= 0)
            {
                ref UiToolLine shown = ref Add(UiToolKind.Swatches);
                shown.Label = UiColourRules.Hex(rgb);
                shown.Swatches = new[] { UiDraw.SwatchKey(rgb) };
                shown.SwatchCount = 1;
                shown.SwatchChosen = -1;
                shown.Disabled = true;
            }
            _buttonsLine = M.LineCount;
            ref UiToolLine buttons = ref Add(UiToolKind.Buttons);
            buttons.Label = UiText.T("common_add");
            buttons.Icon = UiIcon.Plus;
            buttons.Value = UiText.T("common_cancel");
        }

        protected override void Place(UiFrame frame, float w, float h, out float x, out float y)
        {
            x = y = 0f;   // the frame stands round the game's field, wherever that is
        }

        protected override void Draw(UiScene s, UiFrame frame, bool dark, IUiKeys keys, float x, float y, float w)
        {
            s.Begin(Scene, frame.Width, frame.Height, dark);
            s.Pointer = frame.Pointer;
            s.Floats = true;
            if (Rect(Field(), frame, out float fx, out float fy, out float fw, out float fh))
            {
                Back(dark);
                UiToolPanel.Around(s, UiAt.Screen, M, fx, fy, fw, fh, keys);
            }
        }

        // The panel's colour as the first child of the game's field, so it lies under the field's own parts and over the game's hidden slate; made once, kept
        // out of any layout group the field has, and never taking a press.
        private void Back(bool dark)
        {
            RectTransform field = Field();
            if (field == null)
            {
                return;
            }
            if (_backing == null)
            {
                Transform found = field.Find(BackingName);
                _backing = found != null ? found.GetComponent<Image>() : null;
                if (_backing == null)
                {
                    var go = new GameObject(BackingName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
                    go.transform.SetParent(field, false);
                    go.transform.SetAsFirstSibling();
                    var rect = (RectTransform)go.transform;
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = Vector2.one;
                    rect.offsetMin = rect.offsetMax = Vector2.zero;
                    go.GetComponent<LayoutElement>().ignoreLayout = true;
                    _backing = go.GetComponent<Image>();
                    _backing.raycastTarget = false;
                }
            }
            UiColour c = UiColour.Of(UiRole.Panel, dark);
            _backing.color = new Color(c.R, c.G, c.B, 1f);
            _backing.enabled = true;
        }

        protected override bool Line(int line) => line == _buttonsLine && Press("AddButton");

        protected override bool Second(int line) => line == _buttonsLine && Press("CancelButton");

        protected override bool Closed() => Press("CancelButton");

        // The game's own button under its panel, so its Add keeps the colour and its Cancel puts the old one back.
        private bool Press(string name)
        {
            Transform buttons = _picker.transform.Find(ColourPickerKit.Panel + "/" + ColourPickerKit.Buttons);
            Transform b = buttons != null ? buttons.Find(name) : null;
            if (b != null && UiWidgets.Press(b.GetComponent<Button>()))
            {
                return true;
            }
            if (name == "AddButton")
            {
                _picker.Add();
            }
            else
            {
                _picker.Cancel();
            }
            return true;
        }
    }
}

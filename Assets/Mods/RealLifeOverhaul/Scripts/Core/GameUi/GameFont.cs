using System.Collections.Generic;
using BAModAPI;
using TMPro;
using UI;
using UnityEngine;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// The game's own font, for the mod's lettering in the world and its panels: the face its interface is set in, taken off
    /// the city's own interface while the screen is black (<see cref="Refind"/>), and held. Where that has no such face
    /// (another build of the game) it is looked for by its name among the assets in memory, and last a scene search takes the
    /// font of one of the interface's texts and its name is kept. That search came first until 1.0.50 and gave whichever text
    /// Unity had at hand: a bold face, a plain one or TextMeshPro's default in three sessions of seventeen, two of which went
    /// with the scene they came from and were looked for again in play, a stutter of 90 ms. If the font held goes it is found
    /// again by its name, once, off the interface first. Without a name yet, play gets null (callers keep TextMeshPro's
    /// default) until the next black screen. Costs nothing a frame: a null test, and at most one look until the next load.
    /// </summary>
    public static class GameFont
    {
        public static IModLogger Logger;

        private const string Face = "Rubik-Medium SDF";   // the face of the game's interface (Build 3682: nearly every text of it)

        private static readonly List<TextMeshProUGUI> Texts = new List<TextMeshProUGUI>(1024);   // the interface's, gone through and let go
        private static TMP_FontAsset _font;
        private static string _name;        // the font looked for: the interface's face, or the one a scene search took where that is not there; null until the first black screen
        private static string _said;        // the font last named in the log
        private static bool _none;          // searched behind a black screen, and the interface had no text: not looked for again until a load
        private static bool _lost;          // looked for by name in memory and not there: not looked for again until a load

        /// <summary>The game's font asset; null while it is not known (callers keep TextMeshPro's default).</summary>
        public static TMP_FontAsset Asset
        {
            get
            {
                if (_font == null && !_none)
                {
                    Again();
                    if (_font == null && SceneFinds.Black)
                    {
                        FromBlack();   // the last resort, and only behind a black screen
                    }
                }
                return _font;
            }
        }

        /// <summary>
        /// Behind the loading screen: the held "none" and "lost" forgotten and the font looked for if it is not held. False
        /// while the interface has no text, so the loading screen's work tries again behind the next black screen.
        /// </summary>
        public static bool Refind()
        {
            _none = false;
            _lost = false;
            if (_font == null)
            {
                FromBlack();
            }
            return _font != null;
        }

        // Behind a black screen: the interface's face, and only where it is nowhere the font of whichever text a scene search gives.
        private static void FromBlack()
        {
            _name = Face;
            _lost = false;
            Again();
            if (_font == null)
            {
                FromScene();
            }
        }

        // The font of the name kept, off the interface and then among the assets in memory: no scene search. Once, until a load or a black screen, where neither has it.
        private static void Again()
        {
            if (_name == null || _lost)
            {
                return;
            }
            FromInterface();
            if (_font == null)
            {
                FromMemory();
            }
            _lost = _font == null;
        }

        // Off the city's own interface, whose texts hold the font for as long as the city stands: one pass over them, a few milliseconds.
        private static void FromInterface()
        {
            UIs uis = InstanceBehavior<UIs>.IsInitialized ? InstanceBehavior<UIs>.Instance : null;
            if (uis == null)
            {
                return;
            }
            uis.GetComponentsInChildren(true, Texts);
            for (int i = 0; i < Texts.Count && _font == null; i++)
            {
                TMP_FontAsset font = Texts[i] != null ? Texts[i].font : null;
                if (font != null && font.name == _name)
                {
                    _font = font;
                    Say("off its own texts");
                }
            }
            Texts.Clear();
        }

        // Among the assets in memory: two may carry one name there (the loading screen's copy goes with it), and the look goes through every script object of the city, 90 ms.
        private static void FromMemory()
        {
            foreach (TMP_FontAsset font in SceneFinds.InMemory<TMP_FontAsset>("game UI: the game's font being looked for among the assets by its name"))
            {
                if (font != null && font.name == _name)
                {
                    _font = font;
                    Say("found by its name among the assets");
                    return;
                }
            }
        }

        // The one scene search: a text of the game's interface, whose font is kept with its name. Callers: behind a black screen.
        private static void FromScene()
        {
            var sample = SceneFinds.Any(typeof(TextMeshProUGUI), "game UI: a text of the game's interface being looked for (its font)") as TextMeshProUGUI;
            _font = sample != null ? sample.font : null;
            _none = _font == null;
            if (_font != null)
            {
                _name = _font.name;
                _lost = false;
                Say("the font of one of its texts, as '" + Face + "' is nowhere");
            }
        }

        private static void Say(string how)
        {
            if (_name != _said)
            {
                _said = _name;
                Logger?.Info("Game UI: the game's interface font is '" + _name + "', " + how + ".");
            }
        }
    }
}

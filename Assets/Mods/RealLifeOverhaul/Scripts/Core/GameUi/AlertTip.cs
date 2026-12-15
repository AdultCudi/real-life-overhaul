using System;
using System.Collections.Generic;
using Localizor.LanguageChangeEvent;
using Tooltip;
using UnityEngine;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// The game's own tooltip on one of the mod's app buttons (a TooltipTarget, as the game's BasicTooltip is): after the game's tenth of a
    /// second under the pointer it says the app's name and what each part of the red number is, one line a part, read from the app's live
    /// state at that moment (<see cref="PhoneApp.Why"/>). An app with no number up shows no card. Costs nothing a frame: nothing is built
    /// until the pointer has rested on the button, and the game's TooltipSystem places the card.
    /// </summary>
    internal sealed class AlertTip : TooltipTarget
    {
        private static readonly FeatureGuard TipGuard = Guard.For(null, "AlertTip", typeof(AlertTip));   // the game's tooltip asks it

        private static readonly List<string> Lines = new List<string>(8);   // read at the moment of a hover, one hover at a time

        /// <summary>The app whose number this button carries.</summary>
        public PhoneApp App;

        protected override void ShowTooltip()
        {
            try
            {
                if (TipGuard.Off)
                {
                    return;   // its feature was switched off after its faults
                }
                Lines.Clear();
                if (App != null)
                {
                    App.Why(Lines);
                }
                if (Lines.Count == 0)
                {
                    TooltipSystem.Hide();   // no number up: the game has opened an empty card
                    return;
                }
                TooltipSystem.AddHeader(new LanguageChangeEventDataHolder { Key = App.Title });   // a header that is not a key is written as it is
                TooltipSystem.AddSplitter();
                for (int i = 0; i < Lines.Count; i++)
                {
                    TooltipSystem.AddLabel(Lines[i], Color.white);
                }
            }
            catch (Exception e)
            {
                Guard.Fail(TipGuard, e);
            }
        }
    }
}

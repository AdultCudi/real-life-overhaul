using System;
using BAModAPI;
using UI.Smartphone.Apps.BizMan;
using UnityEngine;

namespace RealLifeOverhaul.Economy.PricePage
{
    /// <summary>
    /// Keeps the lowest market price and the yellow warning on your price current on the game's own pricing page (BizMan's Pricing tab on
    /// the game's interface; the RLO interface looks at the game's figure itself, Ui/BizMan/BizManScreen.Page.cs). The game counts the
    /// figure again on every edit of a price but leaves the mark of an edited row judged against the old figure, and it does not write the
    /// figure again when its cache is cleared with the page open (the full menu pauses the game, so that is rare on one machine): the
    /// watch looks twice a second of real time at the rows on view (<see cref="PricePageGame"/>) and has the
    /// game's own cell write a row again when its figure is out of date. Reads only: no price, no registration, no network. NPC side: none,
    /// the figure is counted by the game from the rivals' and the city's own shop prices. COST: one time comparison a frame; every 0.5 s
    /// while the page is on the Pricing tab, about ten cache reads and a row written only when its figure changed.
    /// </summary>
    public sealed class PricePageWatch : MonoBehaviour
    {
        /// <summary>The mod's log.</summary>
        public static IModLogger Logger;

        private static readonly FeatureGuard FrameGuard = Guard.For("price_page", "PricePageWatch", typeof(PricePageWatch));   // its Update

        private float _next;
        private bool _told;

        private static readonly int HotUpdate = HotSpots.Slot("Economy: PricePageWatch.Update");
        private void Update()
        {
            using var hotSpot = HotSpots.Time(HotUpdate);
            if (FrameGuard.Off)
            {
                enabled = false;   // its feature was switched off after its faults
                return;
            }
            try
            {
                OnUpdate();
            }
            catch (Exception e)
            {
                Guard.Fail(FrameGuard, e, this);
            }
        }

        private void OnUpdate()
        {
            float now = Time.unscaledTime;
            if (now < _next)
            {
                return;
            }
            _next = now + PricePageRules.Every;
            if (!Settings.PricePageLive || Settings.UiInterface || !ModState.Loaded || SaveGameManager.Current == null)
            {
                return;
            }
            BizManBusiness business = PricePageGame.Open();
            if (business == null)
            {
                return;
            }
            int written = PricePageGame.Look(business, PricePageRules.MaxPerLook, out int counted);
            if (written > 0 && !_told)
            {
                _told = true;   // once a session: the first row put right is the proof the watch works
                Say(written, counted);
            }
        }

        private static void Say(int written, int counted)
        {
            Logger?.Info("Lowest price check (the pricing page): the figure and the mark of " + written + " row(s) put right after the game's cache moved (" + counted + " counted again).");
        }
    }
}

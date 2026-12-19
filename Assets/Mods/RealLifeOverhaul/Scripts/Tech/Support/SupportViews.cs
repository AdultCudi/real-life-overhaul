using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>What a button or a step of the support cards asks the director to do (<c>TechDirector.SupportAct</c>).</summary>
    public static class SupportActs
    {
        public const int PickProvider = 1, Level = 2, Hand = 3, Back = 4, Only = 5, Policy = 6, PickOffer = 7, Term = 8, Sign = 9, Decline = 10, PickRunning = 11, End = 12, Mode = 13,
            Desk = 14, Roles = 15, OfferLevel = 16;
    }

    /// <summary>A step of a support card (a choice among a few, one at a time): its label and value as words, and the argument each side asks for.</summary>
    public sealed class SupportStep
    {
        public string Label = string.Empty;
        public string[] Names = Array.Empty<string>();   // every choice as words; the step stands at Index
        public int Index;
        public int After;                 // drawn after this line of the card
        public int Act;                   // what a press asks for: Arg is the index chosen
        public string Value => Index >= 0 && Index < Names.Length ? Names[Index] : string.Empty;
    }

    /// <summary>A button of a support card: its words, what it asks, and the question put first if it is a danger.</summary>
    public sealed class SupportButton
    {
        public string Key = string.Empty;   // the button's text key (the game's buttons take a key alone, so no name is written into it)
        public int Act, Arg;
        public bool Enabled = true, Danger;
        public string ConfirmTitle = string.Empty, ConfirmBody = string.Empty;
    }

    /// <summary>
    /// A card of the support companies as data both interfaces draw: a product's (who answers for it, its service level, what the customers pay and what the support company bills) or a
    /// support company's (its team, its pool and who it answers first, its products, contracts and offers). Reused; written again each time a page is. Game-free.
    /// </summary>
    public sealed class SupportCard
    {
        public bool Shown;
        public string Title = string.Empty;       // the section's text key
        public string Subject = string.Empty;   // the product's number or the firm's place, given back with every act
        public readonly List<ViewLine> Lines = new List<ViewLine>(16);
        public readonly List<SupportStep> Steps = new List<SupportStep>(4);
        public readonly List<SupportButton> Buttons = new List<SupportButton>(6);

        public void Clear()
        {
            Shown = false;
            Title = Subject = string.Empty;
            Lines.Clear();
            Steps.Clear();
            Buttons.Clear();
        }

        public void Say(string key, ViewTone tone, params string[] pairs) => Lines.Add(new ViewLine { Key = key, Pairs = pairs, Tone = tone });

        public void Step(string label, int act, int index, params string[] names) =>
            Steps.Add(new SupportStep { Label = label, Names = names, Index = TalentCatalogue.Clamp(index, 0, Math.Max(0, names.Length - 1)), After = Lines.Count - 1, Act = act });
    }
}

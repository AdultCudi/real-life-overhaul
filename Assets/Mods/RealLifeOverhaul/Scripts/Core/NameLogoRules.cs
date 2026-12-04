using System;
using System.Collections.Generic;

namespace RealLifeOverhaul
{
    /// <summary>
    /// The rules of the logos the mod gives a business of the city that has none (Core/NameLogos), game-free, checked by
    /// NavCheck: which registrations want one and how a name looks, the same on every machine. The game finds a business's
    /// logo by its name, in its own files or a mod's folder; a name the mod gives a shop or a lease (the mix of the districts,
    /// the leases of Uptown, the places the mod makes) has neither, so every billboard and sign that comes to it shows the game's
    /// "not found" picture, a question mark on a white oval.
    /// </summary>
    public static class NameLogoRules
    {
        public const string NoBusiness = "ba:businesstype_empty";
        public const string NotFound = "notfound";
        public const string Fallback = "headquarter1";   // a shape of the game's own, for a game with no list of them
        public const int Looks = 8;
        public const int Fonts = 3;

        // The game's FontFace by number: 0 Exo2, 3 NotoSerif, 4 Rubik.
        private static readonly int[] FontOf = { 0, 3, 4 };

        // Ground, lettering and mark of each look, 0 to 1: the lettering and the mark always read against the ground.
        private static readonly float[][] Palette =
        {
            new[] { 0.96f, 0.95f, 0.90f, 0.12f, 0.14f, 0.20f, 0.70f, 0.20f, 0.15f },   // cream, ink and brick
            new[] { 0.10f, 0.16f, 0.30f, 0.97f, 0.95f, 0.88f, 0.90f, 0.72f, 0.30f },   // navy and brass
            new[] { 0.07f, 0.30f, 0.22f, 0.96f, 0.96f, 0.92f, 0.93f, 0.80f, 0.35f },   // green and gold
            new[] { 0.38f, 0.09f, 0.14f, 0.97f, 0.92f, 0.82f, 0.90f, 0.75f, 0.40f },   // burgundy and gold
            new[] { 1.00f, 1.00f, 1.00f, 0.08f, 0.08f, 0.10f, 0.12f, 0.38f, 0.62f },   // white, black and blue
            new[] { 0.14f, 0.15f, 0.17f, 0.95f, 0.95f, 0.95f, 0.35f, 0.75f, 0.70f },   // charcoal and sea green
            new[] { 0.10f, 0.42f, 0.48f, 1.00f, 1.00f, 1.00f, 0.98f, 0.85f, 0.45f },   // teal and sun
            new[] { 0.93f, 0.76f, 0.25f, 0.13f, 0.12f, 0.10f, 0.55f, 0.15f, 0.12f }    // mustard, ink and rust
        };

        /// <summary>
        /// Whether a registration's business wants a logo of the mod's making if the game has none for its name: a named
        /// business that is not to let, empty or the player's (the game makes a player's own).
        /// </summary>
        public static bool Wants(string name, string businessType, bool rentedByPlayer, bool toLet)
        {
            return !rentedByPlayer && !toLet && !string.IsNullOrWhiteSpace(name) && businessType != NoBusiness;
        }

        /// <summary>A hash of a name for the choices below; the name's own letters, never a language's table.</summary>
        public static uint Hash(string name)
        {
            uint h = 2166136261u;
            string text = name ?? string.Empty;
            for (int i = 0; i < text.Length; i++)
            {
                h = (h ^ text[i]) * 16777619u;
            }
            return (h ^ 0xa5u) * 16777619u;
        }

        /// <summary>Whether a shape is one to draw a logo with: named, and not the game's "not found" stand-in.</summary>
        public static bool Usable(string shape)
        {
            return !string.IsNullOrEmpty(shape) && !string.Equals(shape, NotFound, StringComparison.Ordinal);
        }

        /// <summary>
        /// The look of a name's logo: a ground, lettering and mark from the palette, a font and one of <paramref name="shapes"/>
        /// (the usable ones among them; none leaves the game's own headquarters shape), all picked by the name's hash.
        /// </summary>
        public static FrontStyle Style(string name, IList<string> shapes)
        {
            uint h = Hash(name);
            float[] look = Palette[(int)(h % Looks)];
            var s = new FrontStyle
            {
                Font = FontOf[(int)((h >> 8) % Fonts)],
                BackR = look[0], BackG = look[1], BackB = look[2],
                TextR = look[3], TextG = look[4], TextB = look[5],
                MarkR = look[6], MarkG = look[7], MarkB = look[8],
                Shape = Fallback
            };
            int usable = 0;
            for (int i = 0; shapes != null && i < shapes.Count; i++)
            {
                usable += Usable(shapes[i]) ? 1 : 0;
            }
            if (usable > 0)
            {
                int pick = (int)((h >> 16) % (uint)usable);
                for (int i = 0; i < shapes.Count; i++)
                {
                    if (Usable(shapes[i]) && pick-- == 0)
                    {
                        s.Shape = shapes[i];
                        break;
                    }
                }
            }
            return s;
        }

        /// <summary>The brightness of a colour, 0 to 1, as the eye weighs its channels.</summary>
        public static float Light(float r, float g, float b)
        {
            return 0.2126f * r + 0.7152f * g + 0.0722f * b;
        }
    }
}

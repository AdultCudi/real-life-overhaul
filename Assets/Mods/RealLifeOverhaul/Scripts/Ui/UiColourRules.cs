using System;
using System.Globalization;

namespace RealLifeOverhaul.Ui
{
    /// <summary>A colour's figures as the colour picker's hex box writes them. Game-free.</summary>
    public static class UiColourRules
    {
        /// <summary>Three channels of 0 to 1 as 0xRRGGBB, each rounded to its nearest of 256 and held to the range.</summary>
        public static int Rgb(float r, float g, float b) => (Channel(r) << 16) | (Channel(g) << 8) | Channel(b);

        /// <summary>0xRRGGBB as "#RRGGBB", upper case, as the game's hex box shows it.</summary>
        public static string Hex(int rgb) => "#" + (rgb & 0xFFFFFF).ToString("X6", CultureInfo.InvariantCulture);

        private static int Channel(float v) => Math.Max(0, Math.Min(255, (int)Math.Round(v * 255f)));
    }
}

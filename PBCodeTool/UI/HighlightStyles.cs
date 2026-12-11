using System.Drawing;
using FastColoredTextBoxNS;

namespace PBCodeTool.UI
{
    /// <summary>
    /// Farben für „Alle Vorkommen markieren“ (Hintergrundhervorhebung im Editor).
    /// Bewusst von den Markern in der Randspalte (Lesezeichen) getrennt.
    /// </summary>
    internal static class HighlightStyles
    {
        private static readonly Color[] BackgroundColors =
        {
            Color.FromArgb(0xFF, 0xF3, 0xA3), // Gelb
            Color.FromArgb(0xFF, 0xC7, 0xCE), // Rot
            Color.FromArgb(0xC6, 0xEF, 0xCE), // Grün
            Color.FromArgb(0xD6, 0xE9, 0xFF), // Hellblau
            Color.FromArgb(0xFF, 0xDD, 0xB5)  // Orange
        };

        private static readonly string[] ColorNames = { "Gelb", "Rot", "Grün", "Hellblau", "Orange" };
        private static readonly Image[] Swatches = CreateSwatches();

        /// <summary>Anzahl verfügbarer Markierungsfarben.</summary>
        public static int Count
        {
            get { return BackgroundColors.Length; }
        }

        public static string Describe(int styleIndex)
        {
            return ColorNames[Normalize(styleIndex)];
        }

        /// <summary>16x16-Farbquadrat für das Kontextmenü.</summary>
        public static Image SwatchOf(int styleIndex)
        {
            return Swatches[Normalize(styleIndex)];
        }

        /// <summary>Neuer Textstil mit farbigem Hintergrund für den Editor.</summary>
        public static TextStyle CreateStyle(int styleIndex)
        {
            return new TextStyle(null, new SolidBrush(BackgroundColors[Normalize(styleIndex)]), FontStyle.Regular);
        }

        private static int Normalize(int styleIndex)
        {
            if (styleIndex < 0)
            {
                return 0;
            }

            return styleIndex >= BackgroundColors.Length ? BackgroundColors.Length - 1 : styleIndex;
        }

        private static Image[] CreateSwatches()
        {
            var images = new Image[BackgroundColors.Length];
            for (int i = 0; i < BackgroundColors.Length; i++)
            {
                images[i] = ColorSwatch.Create(BackgroundColors[i]);
            }

            return images;
        }
    }
}

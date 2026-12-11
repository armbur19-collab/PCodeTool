using System.Drawing;

namespace PBCodeTool.UI
{
    /// <summary>
    /// Farben für Marker (Lesezeichen) im Editor – fünf Stile wie in Notepad++.
    /// </summary>
    internal static class MarkerStyles
    {
        private static readonly Color[] StyleColors =
        {
            Color.FromArgb(0x3B, 0x78, 0xC3),
            Color.FromArgb(0x2E, 0x9E, 0x4F),
            Color.FromArgb(0xE0, 0xA8, 0x00),
            Color.FromArgb(0xD9, 0x3F, 0x3F),
            Color.FromArgb(0x8E, 0x5B, 0xD6)
        };

        private static readonly string[] ColorNames = { "Blau", "Grün", "Gold", "Rot", "Violett" };
        private static readonly Image[] Swatches = CreateSwatches();

        /// <summary>Anzahl verfügbarer Marker-Stile.</summary>
        public static int Count
        {
            get { return StyleColors.Length; }
        }

        public static Color ColorOf(int styleIndex)
        {
            return StyleColors[Normalize(styleIndex)];
        }

        /// <summary>Anzeigename, z. B. "Stil 2 · Grün".</summary>
        public static string Describe(int styleIndex)
        {
            int index = Normalize(styleIndex);
            return string.Format("Stil {0} · {1}", index + 1, ColorNames[index]);
        }

        /// <summary>16x16-Farbquadrat für Toolbar und Menü.</summary>
        public static Image SwatchOf(int styleIndex)
        {
            return Swatches[Normalize(styleIndex)];
        }

        /// <summary>Liefert den Stilindex zu einer Farbe oder -1.</summary>
        public static int IndexOf(Color color)
        {
            for (int i = 0; i < StyleColors.Length; i++)
            {
                if (StyleColors[i].ToArgb() == color.ToArgb())
                {
                    return i;
                }
            }

            return -1;
        }

        private static int Normalize(int styleIndex)
        {
            if (styleIndex < 0)
            {
                return 0;
            }

            return styleIndex >= StyleColors.Length ? StyleColors.Length - 1 : styleIndex;
        }

        private static Image[] CreateSwatches()
        {
            var images = new Image[StyleColors.Length];
            for (int i = 0; i < StyleColors.Length; i++)
            {
                images[i] = ColorSwatch.Create(StyleColors[i]);
            }

            return images;
        }
    }
}

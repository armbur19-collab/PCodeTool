using System.Drawing;
using System.Drawing.Drawing2D;

namespace PBCodeTool.UI
{
    /// <summary>
    /// Erzeugt kleine Farbquadrate für Menüs und Toolbars.
    /// </summary>
    internal static class ColorSwatch
    {
        /// <summary>16x16-Symbol mit abgerundetem Farbquadrat.</summary>
        public static Image Create(Color color)
        {
            var bitmap = new Bitmap(16, 16);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.Clear(Color.Transparent);

                var bounds = new RectangleF(1.5f, 1.5f, 13f, 13f);
                using (GraphicsPath path = VsPalette.RoundedRectangle(bounds, 3f))
                {
                    using (var brush = new SolidBrush(color))
                    {
                        graphics.FillPath(brush, path);
                    }

                    using (var pen = new Pen(Blend(color, Color.Black, 0.35f)))
                    {
                        graphics.DrawPath(pen, path);
                    }
                }
            }

            return bitmap;
        }

        private static Color Blend(Color color, Color target, float amount)
        {
            return Color.FromArgb(
                (int)(color.R + (target.R - color.R) * amount),
                (int)(color.G + (target.G - color.G) * amount),
                (int)(color.B + (target.B - color.B) * amount));
        }
    }
}

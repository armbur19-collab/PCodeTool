using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using PBCodeTool.PowerBuilder;

namespace PBCodeTool.UI
{
    /// <summary>Farbpalette im Stil von Visual Studio 2022 (flaches Hell-Design).</summary>
    internal static class VsPalette
    {
        public static readonly Color Surface = Color.White;
        public static readonly Color Window = Color.FromArgb(0xF3, 0xF3, 0xF3);
        public static readonly Color Border = Color.FromArgb(0xE1, 0xE1, 0xE1);
        public static readonly Color Text = Color.FromArgb(0x1E, 0x1E, 0x1E);
        public static readonly Color MutedText = Color.FromArgb(0x60, 0x5E, 0x5C);
        public static readonly Color Hover = Color.FromArgb(0xE8, 0xF1, 0xFB);
        public static readonly Color Pressed = Color.FromArgb(0xD6, 0xE7, 0xF7);
        public static readonly Color Selection = Color.FromArgb(0xCCE8FF);
        public static readonly Color Accent = Color.FromArgb(0x00, 0x67, 0xC0);

        /// <summary>Erzeugt ein einfaches, flaches Anwendungssymbol im VS2022-Look.</summary>
        public static Icon CreateAppIcon()
        {
            using (var bitmap = new Bitmap(32, 32))
            {
                using (Graphics graphics = Graphics.FromImage(bitmap))
                {
                    graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                    var bounds = new RectangleF(1, 1, 30, 30);
                    using (GraphicsPath path = RoundedRectangle(bounds, 6f))
                    using (var brush = new SolidBrush(Accent))
                    {
                        graphics.FillPath(brush, path);
                    }

                    using (var font = new Font("Segoe UI", 13f, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (var textBrush = new SolidBrush(Color.White))
                    using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    {
                        graphics.DrawString("PB", font, textBrush, new RectangleF(0, 0, 32, 32), format);
                    }
                }

                IntPtr handle = bitmap.GetHicon();
                try
                {
                    using (Icon icon = Icon.FromHandle(handle))
                    {
                        return (Icon)icon.Clone();
                    }
                }
                finally
                {
                    DestroyIcon(handle);
                }
            }
        }

        internal static GraphicsPath RoundedRectangle(RectangleF bounds, float radius)
        {
            var path = new GraphicsPath();
            float diameter = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr handle);
    }

    internal sealed class VsColorTable : ProfessionalColorTable
    {
        public override Color MenuStripGradientBegin { get { return VsPalette.Window; } }
        public override Color MenuStripGradientEnd { get { return VsPalette.Window; } }

        public override Color MenuItemSelected { get { return VsPalette.Hover; } }
        public override Color MenuItemSelectedGradientBegin { get { return VsPalette.Hover; } }
        public override Color MenuItemSelectedGradientEnd { get { return VsPalette.Hover; } }
        public override Color MenuItemPressedGradientBegin { get { return VsPalette.Pressed; } }
        public override Color MenuItemPressedGradientEnd { get { return VsPalette.Pressed; } }
        public override Color MenuItemBorder { get { return VsPalette.Border; } }

        public override Color MenuBorder { get { return VsPalette.Border; } }
        public override Color ToolStripDropDownBackground { get { return VsPalette.Surface; } }
        public override Color ToolStripBorder { get { return VsPalette.Border; } }
        public override Color ToolStripGradientBegin { get { return VsPalette.Window; } }
        public override Color ToolStripGradientMiddle { get { return VsPalette.Window; } }
        public override Color ToolStripGradientEnd { get { return VsPalette.Window; } }

        public override Color ImageMarginGradientBegin { get { return VsPalette.Surface; } }
        public override Color ImageMarginGradientMiddle { get { return VsPalette.Surface; } }
        public override Color ImageMarginGradientEnd { get { return VsPalette.Surface; } }

        public override Color ButtonSelectedHighlight { get { return VsPalette.Hover; } }
        public override Color ButtonSelectedGradientBegin { get { return VsPalette.Hover; } }
        public override Color ButtonSelectedGradientEnd { get { return VsPalette.Hover; } }
        public override Color ButtonPressedGradientBegin { get { return VsPalette.Pressed; } }
        public override Color ButtonPressedGradientEnd { get { return VsPalette.Pressed; } }
        public override Color ButtonPressedHighlight { get { return VsPalette.Pressed; } }

        public override Color CheckBackground { get { return VsPalette.Hover; } }
        public override Color CheckSelectedBackground { get { return VsPalette.Pressed; } }

        public override Color SeparatorDark { get { return VsPalette.Border; } }
        public override Color SeparatorLight { get { return VsPalette.Surface; } }

        public override Color StatusStripGradientBegin { get { return VsPalette.Window; } }
        public override Color StatusStripGradientEnd { get { return VsPalette.Window; } }
    }

    internal sealed class VsMenuRenderer : ToolStripProfessionalRenderer
    {
        public VsMenuRenderer()
            : base(new VsColorTable())
        {
            RoundedEdges = false;
        }
    }

    /// <summary>Erzeugt die kleinen Typ-Icons für den Source Explorer.</summary>
    internal sealed class SourceIconList : IDisposable
    {
        /// <summary>Farbe je Objektart (für Icons und Typfilter-Chips).</summary>
        public static Color KindColor(PbSourceKind kind)
        {
            Color color;
            return KindColors.TryGetValue(kind, out color) ? color : Color.Gray;
        }

        private static readonly Dictionary<PbSourceKind, Color> KindColors = new Dictionary<PbSourceKind, Color>
        {
            { PbSourceKind.Application, Color.FromArgb(0xC0, 0x50, 0x4D) },
            { PbSourceKind.Window, Color.FromArgb(0x3F, 0x6E, 0xA8) },
            { PbSourceKind.UserObject, Color.FromArgb(0x7B, 0x5E, 0xA6) },
            { PbSourceKind.Function, Color.FromArgb(0x6D, 0x8E, 0x2B) },
            { PbSourceKind.Structure, Color.FromArgb(0x20, 0x8A, 0x9E) },
            { PbSourceKind.Menu, Color.FromArgb(0xC8, 0x74, 0x1B) },
            { PbSourceKind.DataWindow, Color.FromArgb(0x1F, 0x6F, 0x8B) },
            { PbSourceKind.Query, Color.FromArgb(0x8C, 0x6D, 0x31) },
            { PbSourceKind.Pipeline, Color.FromArgb(0x60, 0x60, 0x60) },
            { PbSourceKind.Project, Color.FromArgb(0x3F, 0x6B, 0x3F) },
            { PbSourceKind.Other, Color.FromArgb(0x7F, 0x7F, 0x7F) }
        };

        public SourceIconList()
        {
            Images = new ImageList
            {
                ImageSize = new Size(16, 16),
                ColorDepth = ColorDepth.Depth32Bit,
                TransparentColor = Color.Transparent
            };

            Images.Images.Add("root", CreateFolderIcon(Color.FromArgb(0xC0, 0x86, 0x2B)));
            Images.Images.Add("folder", CreateFolderIcon(Color.FromArgb(0xDC, 0xB6, 0x7A)));

            // Reihenfolge entspricht den Enum-Werten von PbSourceKind.
            for (int i = 0; i <= (int)PbSourceKind.Other; i++)
            {
                var kind = (PbSourceKind)i;
                Color color;
                if (!KindColors.TryGetValue(kind, out color))
                {
                    color = Color.Gray;
                }

                Images.Images.Add("kind" + i, CreateGlyphIcon(PbSourceKinds.GlyphOf(kind), color));
            }
        }

        public ImageList Images { get; private set; }

        public int RootIndex { get { return 0; } }

        public int FolderIndex { get { return 1; } }

        public int IndexOf(PbSourceKind kind)
        {
            return 2 + (int)kind;
        }

        public void Dispose()
        {
            Images.Dispose();
        }

        private static Bitmap CreateGlyphIcon(string glyph, Color color)
        {
            var bitmap = new Bitmap(16, 16);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                using (GraphicsPath path = VsPalette.RoundedRectangle(new RectangleF(1, 1, 14, 14), 3f))
                using (var brush = new SolidBrush(color))
                {
                    graphics.FillPath(brush, path);
                }

                using (var font = new Font("Segoe UI", 7.5f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var textBrush = new SolidBrush(Color.White))
                using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    graphics.DrawString(glyph, font, textBrush, new RectangleF(0, 0, 16, 16), format);
                }
            }

            return bitmap;
        }

        private static Bitmap CreateFolderIcon(Color color)
        {
            var bitmap = new Bitmap(16, 16);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;

                using (var tab = new SolidBrush(color))
                using (var body = new SolidBrush(Lighten(color, 0.25f)))
                {
                    graphics.FillRectangle(tab, 1, 3, 7, 4);
                    graphics.FillRectangle(body, 1, 5, 14, 9);
                    using (var pen = new Pen(Darken(color, 0.2f)))
                    {
                        graphics.DrawRectangle(pen, 1, 5, 13, 8);
                    }
                }
            }

            return bitmap;
        }

        private static GraphicsPath RoundedRectangle(RectangleF bounds, float radius)
        {
            return VsPalette.RoundedRectangle(bounds, radius);
        }

        private static Color Lighten(Color color, float amount)
        {
            return Color.FromArgb(
                color.A,
                Math.Min(255, (int)(color.R + (255 - color.R) * amount)),
                Math.Min(255, (int)(color.G + (255 - color.G) * amount)),
                Math.Min(255, (int)(color.B + (255 - color.B) * amount)));
        }

        private static Color Darken(Color color, float amount)
        {
            return Color.FromArgb(
                color.A,
                (int)(color.R * (1 - amount)),
                (int)(color.G * (1 - amount)),
                (int)(color.B * (1 - amount)));
        }
    }
}

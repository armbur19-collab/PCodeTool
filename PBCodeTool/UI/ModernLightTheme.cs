using System.Drawing;
using System.Drawing.Drawing2D;
using WeifenLuo.WinFormsUI.Docking;
using WeifenLuo.WinFormsUI.ThemeVS2015;

namespace PBCodeTool.UI
{
    /// <summary>
    /// Modernes, flaches Hell-Theme im Stil von Visual Studio 2022.
    /// Basis ist das VS2015-Light-Theme; es werden nur die Farbschemata
    /// (Paletten und Skin-Verläufe) auf das VS2022-Design umgeschrieben –
    /// Geometrie und Verhalten bleiben unverändert.
    /// </summary>
    internal sealed class ModernLightTheme : VS2015LightTheme
    {
        private static readonly Color Window = Color.FromArgb(0xF3, 0xF3, 0xF3);
        private static readonly Color Surface = Color.White;
        private static readonly Color Text = Color.FromArgb(0x1E, 0x1E, 0x1E);
        private static readonly Color MutedText = Color.FromArgb(0x60, 0x5E, 0x5C);
        private static readonly Color Border = Color.FromArgb(0xDC, 0xDC, 0xDC);
        private static readonly Color Hover = Color.FromArgb(0xE8, 0xF1, 0xFB);
        private static readonly Color InactiveTab = Color.FromArgb(0xE8, 0xE8, 0xE8);

        public ModernLightTheme()
        {
            RecolorPalette(ColorPalette);
            RecolorSkin(Skin);
        }

        private static void RecolorPalette(DockPanelColorPalette palette)
        {
            // Hauptfenster-Fläche hinter den Dokumenten
            palette.MainWindowActive.Background = Window;

            // Dokument-Tabs
            palette.TabSelectedActive.Background = Surface;
            palette.TabSelectedActive.Text = Text;
            palette.TabSelectedActive.Button = Hover;

            palette.TabSelectedInactive.Background = InactiveTab;
            palette.TabSelectedInactive.Text = MutedText;

            palette.TabUnselected.Background = Window;
            palette.TabUnselected.Text = MutedText;

            palette.TabUnselectedHovered.Background = Hover;
            palette.TabUnselectedHovered.Text = Text;

            // Auto-Hide-Leiste
            palette.AutoHideStripDefault.Background = Window;
            palette.AutoHideStripDefault.Border = Border;
            palette.AutoHideStripDefault.Text = MutedText;
            palette.AutoHideStripHovered.Background = Hover;
            palette.AutoHideStripHovered.Text = Text;

            // Werkzeugfenster-Köpfe
            palette.ToolWindowCaptionActive.Background = Surface;
            palette.ToolWindowCaptionActive.Text = Text;
            palette.ToolWindowCaptionInactive.Background = Window;
            palette.ToolWindowCaptionInactive.Text = MutedText;

            palette.ToolWindowBorder = Border;
            palette.ToolWindowSeparator = Border;

            palette.MainWindowStatusBarDefault.Background = Window;
            palette.MainWindowStatusBarDefault.Text = MutedText;
        }

        private static void RecolorSkin(DockPanelSkin skin)
        {
            // Dokument-Tabs
            DockPaneStripGradient docTabs = skin.DockPaneStripSkin.DocumentGradient;
            SetGradient(docTabs.DockStripGradient, Window);
            SetTab(docTabs.ActiveTabGradient, Surface, Text);
            SetTab(docTabs.HoverTabGradient, Hover, Text);
            SetTab(docTabs.InactiveTabGradient, Window, MutedText);

            // Werkzeugfenster-Tabs/Köpfe
            DockPaneStripToolWindowGradient toolWindows = skin.DockPaneStripSkin.ToolWindowGradient;
            SetGradient(toolWindows.DockStripGradient, Window);
            SetTab(toolWindows.ActiveCaptionGradient, Surface, Text);
            SetTab(toolWindows.ActiveTabGradient, Surface, Text);
            SetTab(toolWindows.HoverTabGradient, Hover, Text);
            SetTab(toolWindows.InactiveCaptionGradient, Window, MutedText);
            SetTab(toolWindows.InactiveTabGradient, Window, MutedText);

            // Auto-Hide-Streifen
            AutoHideStripSkin autoHide = skin.AutoHideStripSkin;
            SetGradient(autoHide.DockStripGradient, Window);
            SetTab(autoHide.TabGradient, Window, MutedText);
        }

        private static void SetTab(TabGradient gradient, Color background, Color text)
        {
            gradient.StartColor = background;
            gradient.EndColor = background;
            gradient.LinearGradientMode = LinearGradientMode.Horizontal;
            gradient.TextColor = text;
        }

        private static void SetGradient(DockPanelGradient gradient, Color color)
        {
            gradient.StartColor = color;
            gradient.EndColor = color;
            gradient.LinearGradientMode = LinearGradientMode.Horizontal;
        }
    }
}
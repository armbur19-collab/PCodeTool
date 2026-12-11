using System;
using System.Drawing;
using System.Windows.Forms;
using FastColoredTextBoxNS;

namespace PBCodeTool.UI
{
    /// <summary>Argumente für einen Klick in die linke Randspalte des Editors.</summary>
    internal sealed class GutterClickEventArgs : EventArgs
    {
        public GutterClickEventArgs(int lineIndex)
        {
            LineIndex = lineIndex;
        }

        public int LineIndex { get; private set; }
    }

    /// <summary>
    /// Editor-Steuerelement mit Klickauswertung in der Randspalte (Zeilennummernbereich).
    /// Ein Klick dorthin setzt bzw. entfernt einen Marker, ohne die Einfügemarke zu verschieben.
    /// </summary>
    internal sealed class PbCodeEditor : FastColoredTextBox
    {
        private const int WmLeftButtonDown = 0x0201;
        private const int WmLeftButtonDoubleClick = 0x0203;
        private const int WmRightButtonDown = 0x0204;

        /// <summary>Wird beim Klick in die Randspalte ausgelöst.</summary>
        public event EventHandler<GutterClickEventArgs> GutterClicked;

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmLeftButtonDown || m.Msg == WmLeftButtonDoubleClick)
            {
                int lParam = m.LParam.ToInt32();
                int x = (short)(lParam & 0xFFFF);
                int y = (short)((lParam >> 16) & 0xFFFF);

                if (x >= 0 && x < LeftIndent)
                {
                    // Doppelklick in der Randspalte soll nicht zweimal umschalten.
                    if (m.Msg == WmLeftButtonDown)
                    {
                        if (!Focused)
                        {
                            Focus();
                        }

                        Place place = PointToPlace(new Point(x, y));
                        EventHandler<GutterClickEventArgs> handler = GutterClicked;
                        if (handler != null)
                        {
                            handler(this, new GutterClickEventArgs(place.iLine));
                        }
                    }

                    // Basis nicht aufrufen: Einfügemarke und Auswahl bleiben unverändert.
                    return;
                }
            }

            if (m.Msg == WmRightButtonDown)
            {
                int lParam = m.LParam.ToInt32();
                int x = (short)(lParam & 0xFFFF);
                int y = (short)((lParam >> 16) & 0xFFFF);

                if (x >= LeftIndent && x < ClientSize.Width && y >= 0 && y < ClientSize.Height)
                {
                    // Rechtsklick außerhalb der Auswahl setzt den Cursor dorthin,
                    // innerhalb der Auswahl bleibt sie für das Kontextmenü erhalten.
                    Place place = PointToPlace(new Point(x, y));
                    if (!IsInsideSelection(place))
                    {
                        Selection.Start = place;
                        Selection.End = place;
                    }
                }
            }

            base.WndProc(ref m);
        }

        private bool IsInsideSelection(Place place)
        {
            int position = PlaceToPosition(place);
            int start = PlaceToPosition(Selection.Start);
            int end = PlaceToPosition(Selection.End);

            if (start > end)
            {
                int swap = start;
                start = end;
                end = swap;
            }

            return position >= start && position < end;
        }
    }
}

using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using FastColoredTextBoxNS;
using PBCodeTool.PowerBuilder;
using WeifenLuo.WinFormsUI.Docking;

namespace PBCodeTool.UI
{
    internal sealed class CaretPositionEventArgs : EventArgs
    {
        public CaretPositionEventArgs(int line, int column)
        {
            Line = line;
            Column = column;
        }

        public int Line { get; private set; }

        public int Column { get; private set; }
    }

    /// <summary>
    /// Dokument-Fenster mit Code-Editor. Oberhalb des Editors befindet sich eine
    /// Auswahlliste mit allen Funktionen/Events der Datei; die Auswahl springt zur Definition.
    /// </summary>
    internal sealed class EditorPanel : DockContent
    {
        private const int MaxHighlightedTextLength = 512 * 1024;
        private const int MaxAnalyzedTextLength = 4 * 1024 * 1024;

        private readonly PbSourceFile _file;
        private readonly Encoding _encoding;
        private readonly FastColoredTextBox _editor;
        private readonly ToolStrip _toolStrip;
        private readonly ToolStripComboBox _memberBox;
        private readonly ToolStripLabel _infoLabel;

        private PbDocument _document;
        private bool _suppressMemberSelection;

        public EditorPanel(PbSourceFile file, string text, Encoding encoding)
        {
            _file = file;
            _encoding = encoding ?? new UTF8Encoding(false);

            Text = file.FileName;
            TabText = file.FileName;
            ToolTipText = file.FullPath;
            HideOnClose = false;
            CloseButton = true;
            CloseButtonVisible = true;
            DockAreas = DockAreas.Document | DockAreas.Float;
            Font = new Font("Segoe UI", 9F);
            BackColor = VsPalette.Surface;

            _editor = CreateEditor(text);
            _memberBox = new ToolStripComboBox();
            _infoLabel = new ToolStripLabel();
            _toolStrip = CreateToolStrip();

            Controls.Add(_editor);
            Controls.Add(_toolStrip);

            _editor.TextChanged += EditorTextChanged;
            _editor.TextChangedDelayed += EditorTextChangedDelayed;
            _editor.SelectionChanged += EditorSelectionChanged;
            _editor.KeyDown += EditorKeyDown;

            ParseAndFill();
            UpdateTabText();
        }

        public event EventHandler<CaretPositionEventArgs> CaretPositionChanged;

        public PbSourceFile SourceFile
        {
            get { return _file; }
        }

        public bool IsDirty
        {
            get { return _editor.IsChanged; }
        }

        public int CaretLine
        {
            get { return _editor.Selection.Start.iLine + 1; }
        }

        public int CaretColumn
        {
            get { return _editor.Selection.Start.iChar + 1; }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            EventHandler<CaretPositionEventArgs> handler = CaretPositionChanged;
            if (handler != null)
            {
                handler(this, new CaretPositionEventArgs(CaretLine, CaretColumn));
            }
        }

        public void ShowFind()
        {
            _editor.ShowFindDialog();
        }

        public void ShowReplace()
        {
            _editor.ShowReplaceDialog();
        }

        public void ShowGoTo()
        {
            _editor.ShowGoToDialog();
        }

        public void FocusEditor()
        {
            _editor.Focus();
        }

        public void Reanalyze()
        {
            ParseAndFill();
        }

        public bool TrySave()
        {
            try
            {
                string directory = Path.GetDirectoryName(_file.FullPath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                PbFileIO.WriteText(_file.FullPath, _editor.Text, _encoding);

                var info = new FileInfo(_file.FullPath);
                _file.Size = info.Length;
                _file.Modified = info.LastWriteTime;

                _editor.IsChanged = false;
                _editor.ClearUndo();
                UpdateTabText();
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this,
                    "Die Datei konnte nicht gespeichert werden:\n\n" + ex.Message,
                    "PBCodeTool",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return false;
            }
        }

        private FastColoredTextBox CreateEditor(string text)
        {
            var editor = new FastColoredTextBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                Font = new Font("Consolas", 10.5f),
                BackColor = VsPalette.Surface,
                ForeColor = Color.FromArgb(0x1E, 0x1E, 0x1E),
                SelectionColor = Color.FromArgb(0xAD, 0xD6, 0xFF),
                ShowLineNumbers = true,
                LineNumberColor = Color.FromArgb(0x2B, 0x91, 0xAF),
                WordWrap = false,
                ReadOnly = false,
                HighlightingRangeType = HighlightingRangeType.VisibleRange,
                DelayedTextChangedInterval = 400
            };

            editor.Language = Language.Custom;
            if (text != null && text.Length <= MaxHighlightedTextLength)
            {
                editor.SyntaxHighlighter = new PbSyntaxHighlighter(editor);
            }

            editor.Text = text ?? string.Empty;
            editor.IsChanged = false;
            editor.ClearUndo();
            return editor;
        }

        private ToolStrip CreateToolStrip()
        {
            var toolStrip = new ToolStrip
            {
                GripStyle = ToolStripGripStyle.Hidden,
                RenderMode = ToolStripRenderMode.Professional,
                Renderer = new VsMenuRenderer(),
                BackColor = VsPalette.Surface,
                Padding = new Padding(6, 2, 6, 2),
                Dock = DockStyle.Top
            };

            toolStrip.Items.Add(new ToolStripLabel("Funktion:")
            {
                ForeColor = VsPalette.MutedText,
                Margin = new Padding(0, 0, 4, 0)
            });

            _memberBox.AutoSize = false;
            _memberBox.Width = 380;
            _memberBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _memberBox.FlatStyle = FlatStyle.Flat;
            _memberBox.ToolTipText = "Funktion, Subroutine oder Event auswählen, um zur Definition zu springen";
            _memberBox.SelectedIndexChanged += MemberBoxSelectedIndexChanged;
            toolStrip.Items.Add(_memberBox);

            var reanalyzeButton = new ToolStripButton("Neu analysieren")
            {
                DisplayStyle = ToolStripItemDisplayStyle.Text,
                ToolTipText = "Datei erneut nach Funktionen durchsuchen"
            };
            reanalyzeButton.Click += delegate { ParseAndFill(); };
            toolStrip.Items.Add(reanalyzeButton);

            toolStrip.Items.Add(new ToolStripSeparator());

            _infoLabel.ForeColor = VsPalette.MutedText;
            _infoLabel.Alignment = ToolStripItemAlignment.Right;
            toolStrip.Items.Add(_infoLabel);

            return toolStrip;
        }

        private void ParseAndFill()
        {
            if (_editor.TextLength > MaxAnalyzedTextLength)
            {
                _document = null;
                _suppressMemberSelection = true;
                _memberBox.Items.Clear();
                _suppressMemberSelection = false;
                _infoLabel.Text = "Datei zu groß für die Analyse";
                return;
            }

            _document = PbDocument.Parse(_editor.Text);

            _suppressMemberSelection = true;
            try
            {
                _memberBox.Items.Clear();
                foreach (PbMember member in _document.Members)
                {
                    _memberBox.Items.Add(member);
                }
            }
            finally
            {
                _suppressMemberSelection = false;
            }

            _infoLabel.Text = BuildInfoText();
            UpdateMemberFromCaret();
        }

        private string BuildInfoText()
        {
            int functions = 0;
            int events = 0;
            foreach (PbMember member in _document.Members)
            {
                if (member.Kind == PbMemberKind.Event || member.Kind == PbMemberKind.ControlEvent)
                {
                    events++;
                }
                else
                {
                    functions++;
                }
            }

            string objectInfo = PbSourceKinds.NameOf(_file.Kind);
            if (!string.IsNullOrEmpty(_document.ObjectName))
            {
                objectInfo = _document.ObjectName + "   \u00b7   " + objectInfo;
            }

            return string.Format(
                CultureInfo.CurrentCulture,
                "{0}   \u00b7   {1} Funktionen   \u00b7   {2} Events",
                objectInfo,
                functions,
                events);
        }

        private void UpdateMemberFromCaret()
        {
            if (_document == null)
            {
                SelectMemberIndex(-1);
                return;
            }

            int caretLine = _editor.Selection.Start.iLine + 1;
            PbMember member = _document.FindMemberAtLine(caretLine);
            SelectMemberIndex(member == null ? -1 : _memberBox.Items.IndexOf(member));
        }

        private void SelectMemberIndex(int index)
        {
            if (_memberBox.SelectedIndex == index)
            {
                return;
            }

            _suppressMemberSelection = true;
            try
            {
                _memberBox.SelectedIndex = index;
            }
            finally
            {
                _suppressMemberSelection = false;
            }
        }

        private void JumpToMember(PbMember member)
        {
            int lineIndex = Math.Max(0, Math.Min(member.Line - 1, _editor.LinesCount - 1));
            Place start = new Place(0, lineIndex);
            Place end = new Place(_editor.GetLineLength(lineIndex), lineIndex);

            _editor.Selection.Start = start;
            _editor.Selection.End = end;
            _editor.DoSelectionVisible();
            _editor.Focus();
        }

        private void UpdateTabText()
        {
            if (IsDisposed)
            {
                return;
            }

            string tabText = (_editor.IsChanged ? "*" : string.Empty) + _file.FileName;
            if (!string.Equals(TabText, tabText, StringComparison.Ordinal))
            {
                TabText = tabText;
            }
        }

        private void MemberBoxSelectedIndexChanged(object sender, EventArgs e)
        {
            if (_suppressMemberSelection)
            {
                return;
            }

            var member = _memberBox.SelectedItem as PbMember;
            if (member == null)
            {
                return;
            }

            JumpToMember(member);
        }

        private void EditorTextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateTabText();
        }

        private void EditorTextChangedDelayed(object sender, TextChangedEventArgs e)
        {
            ParseAndFill();
        }

        private void EditorSelectionChanged(object sender, EventArgs e)
        {
            Place caret = _editor.Selection.Start;

            EventHandler<CaretPositionEventArgs> handler = CaretPositionChanged;
            if (handler != null)
            {
                handler(this, new CaretPositionEventArgs(caret.iLine + 1, caret.iChar + 1));
            }

            UpdateMemberFromCaret();
        }

        private void EditorKeyDown(object sender, KeyEventArgs e)
        {
            if (!e.Control)
            {
                return;
            }

            switch (e.KeyCode)
            {
                case Keys.S:
                    TrySave();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    break;
                case Keys.F:
                    ShowFind();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    break;
                case Keys.H:
                    ShowReplace();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    break;
                case Keys.G:
                    ShowGoTo();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    break;
            }
        }
    }
}

using System;
using System.Collections.Generic;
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
        private const int MarkerGutterReservedChars = 3;
        private const int MaxHighlightMatches = 5000;

        private static readonly Color WordHighlightColor = Color.FromArgb(0xC8, 0xEE, 0xC8);

        private readonly PbSourceFile _file;
        private readonly Encoding _encoding;
        private readonly PbCodeEditor _editor;
        private readonly ToolStrip _toolStrip;
        private readonly ToolStripComboBox _memberBox;
        private readonly ToolStripLabel _infoLabel;
        private readonly TextStyle _wordHighlightStyle;
        private readonly StyleIndex _wordHighlightIndex;
        private readonly TextStyle[] _markingStyles;
        private readonly StyleIndex[] _markingIndexes;
        private readonly List<MarkingEntry> _markings = new List<MarkingEntry>();

        private PbDocument _document;
        private bool _suppressMemberSelection;
        private string _highlightWord;
        private string _textSnapshot;
        private int[] _lineStarts;
        private int _activeMarkerStyle;
        private ToolStripSplitButton _markerButton;
        private ToolStripMenuItem[] _markerStyleItems;
        private ContextMenuStrip _contextMenu;
        private ToolStripMenuItem _markOccurrencesMenu;
        private ToolStripMenuItem[] _markColorItems;
        private ToolStripMenuItem _removeMarkingItem;
        private ToolStripMenuItem _clearMarkingsItem;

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

            _editor = CreateEditor();
            _wordHighlightStyle = new TextStyle(null, new SolidBrush(WordHighlightColor), FontStyle.Regular);
            _wordHighlightIndex = (StyleIndex)(1 << _editor.AddStyle(_wordHighlightStyle));

            _markingStyles = new TextStyle[HighlightStyles.Count];
            _markingIndexes = new StyleIndex[HighlightStyles.Count];
            for (int i = 0; i < HighlightStyles.Count; i++)
            {
                _markingStyles[i] = HighlightStyles.CreateStyle(i);
                _markingIndexes[i] = (StyleIndex)(1 << _editor.AddStyle(_markingStyles[i]));
            }

            // Wichtig: Markierungs-Stile zuerst registrieren, damit die
            // Syntaxhervorhebung (spätere Stile) die Hintergründe nicht überdeckt.
            if (text != null && text.Length <= MaxHighlightedTextLength)
            {
                _editor.SyntaxHighlighter = new PbSyntaxHighlighter(_editor);
            }

            _editor.Text = text ?? string.Empty;
            _editor.IsChanged = false;
            _editor.ClearUndo();

            _memberBox = new ToolStripComboBox();
            _infoLabel = new ToolStripLabel();
            _toolStrip = CreateToolStrip();

            Controls.Add(_editor);
            Controls.Add(_toolStrip);

            _editor.TextChanged += EditorTextChanged;
            _editor.TextChangedDelayed += EditorTextChangedDelayed;
            _editor.SelectionChanged += EditorSelectionChanged;
            _editor.KeyDown += EditorKeyDown;
            _editor.MouseDown += EditorMouseDown;
            _editor.MouseDoubleClick += EditorMouseDoubleClick;
            _editor.GutterClicked += EditorGutterClicked;

            _contextMenu = CreateEditorContextMenu();
            _editor.ContextMenuStrip = _contextMenu;

            ParseAndFill();
            UpdateMarkerUi();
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

        private PbCodeEditor CreateEditor()
        {
            var editor = new PbCodeEditor
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                Font = new Font("Consolas", 10.5f),
                BackColor = VsPalette.Surface,
                ForeColor = Color.FromArgb(0x1E, 0x1E, 0x1E),
                SelectionColor = Color.FromArgb(0xAD, 0xD6, 0xFF),
                ShowLineNumbers = true,
                ReservedCountOfLineNumberChars = MarkerGutterReservedChars,
                LineNumberColor = Color.FromArgb(0x2B, 0x91, 0xAF),
                WordWrap = false,
                ReadOnly = false,
                HighlightingRangeType = HighlightingRangeType.VisibleRange,
                DelayedTextChangedInterval = 400
            };

            editor.Language = Language.Custom;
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

            _markerButton = CreateMarkerButton();
            toolStrip.Items.Add(_markerButton);

            toolStrip.Items.Add(new ToolStripSeparator());

            _infoLabel.ForeColor = VsPalette.MutedText;
            _infoLabel.Alignment = ToolStripItemAlignment.Right;
            toolStrip.Items.Add(_infoLabel);

            return toolStrip;
        }

        private ToolStripSplitButton CreateMarkerButton()
        {
            var button = new ToolStripSplitButton
            {
                DisplayStyle = ToolStripItemDisplayStyle.ImageAndText,
                Text = "Marker",
                Image = MarkerStyles.SwatchOf(_activeMarkerStyle),
                ToolTipText = "Marker in der aktuellen Zeile setzen oder entfernen (Ctrl+F2)"
            };
            button.ButtonClick += delegate { ToggleMarkerAtCaret(); };

            _markerStyleItems = new ToolStripMenuItem[MarkerStyles.Count];
            for (int i = 0; i < MarkerStyles.Count; i++)
            {
                int styleIndex = i;
                var item = new ToolStripMenuItem(MarkerStyles.Describe(i))
                {
                    Image = MarkerStyles.SwatchOf(i)
                };
                item.Click += delegate { SetActiveMarkerStyle(styleIndex); };
                _markerStyleItems[i] = item;
                button.DropDownItems.Add(item);
            }

            button.DropDownItems.Add(new ToolStripSeparator());

            var removeItem = new ToolStripMenuItem("Marker entfernen")
            {
                ShortcutKeyDisplayString = "Ctrl+F2"
            };
            removeItem.Click += delegate { ToggleMarkerAtCaret(); };
            button.DropDownItems.Add(removeItem);

            var clearItem = new ToolStripMenuItem("Alle Marker entfernen")
            {
                ShortcutKeyDisplayString = "Ctrl+Shift+F2"
            };
            clearItem.Click += delegate { ClearMarkers(); };
            button.DropDownItems.Add(clearItem);

            button.DropDownItems.Add(new ToolStripSeparator());

            var nextItem = new ToolStripMenuItem("Nächster Marker")
            {
                ShortcutKeyDisplayString = "F2"
            };
            nextItem.Click += delegate { GotoNextMarker(); };
            button.DropDownItems.Add(nextItem);

            var prevItem = new ToolStripMenuItem("Vorheriger Marker")
            {
                ShortcutKeyDisplayString = "Shift+F2"
            };
            prevItem.Click += delegate { GotoPreviousMarker(); };
            button.DropDownItems.Add(prevItem);

            button.DropDown.Opening += delegate { UpdateMarkerUi(); };

            return button;
        }

        private void SetActiveMarkerStyle(int styleIndex)
        {
            _activeMarkerStyle = Math.Max(0, Math.Min(styleIndex, MarkerStyles.Count - 1));
            if (_markerButton != null)
            {
                _markerButton.Image = MarkerStyles.SwatchOf(_activeMarkerStyle);
            }

            UpdateMarkerUi();
        }

        private void UpdateMarkerUi()
        {
            if (_markerButton == null)
            {
                return;
            }

            int count = _editor.Bookmarks.Count;
            _markerButton.Text = count > 0 ? string.Format("Marker ({0})", count) : "Marker";
            _markerButton.ToolTipText = string.Format(
                "Marker setzen oder entfernen (Ctrl+F2) – aktiver Stil: {0}",
                MarkerStyles.Describe(_activeMarkerStyle));

            if (_markerStyleItems != null)
            {
                for (int i = 0; i < _markerStyleItems.Length; i++)
                {
                    _markerStyleItems[i].Checked = i == _activeMarkerStyle;
                }
            }
        }

        public void ToggleMarkerAtCaret()
        {
            ToggleMarker(_editor.Selection.Start.iLine, _activeMarkerStyle);
        }

        private void ToggleMarker(int lineIndex, int styleIndex)
        {
            if (lineIndex < 0 || lineIndex >= _editor.LinesCount)
            {
                return;
            }

            Bookmark existing = FindMarkerAt(lineIndex);
            bool sameStyle = existing != null && MarkerStyles.IndexOf(existing.Color) == styleIndex;

            if (existing != null)
            {
                _editor.Bookmarks.Remove(existing);
            }

            if (!sameStyle)
            {
                var bookmark = new Bookmark(_editor, MarkerStyles.Describe(styleIndex), lineIndex)
                {
                    Color = MarkerStyles.ColorOf(styleIndex)
                };
                _editor.Bookmarks.Add(bookmark);
            }

            _editor.Invalidate();
            UpdateMarkerUi();
        }

        private Bookmark FindMarkerAt(int lineIndex)
        {
            BaseBookmarks bookmarks = _editor.Bookmarks;
            for (int i = 0; i < bookmarks.Count; i++)
            {
                Bookmark bookmark = bookmarks.GetBookmark(i);
                if (bookmark != null && bookmark.LineIndex == lineIndex)
                {
                    return bookmark;
                }
            }

            return null;
        }

        public void ClearMarkers()
        {
            if (_editor.Bookmarks.Count == 0)
            {
                return;
            }

            _editor.Bookmarks.Clear();
            _editor.Invalidate();
            UpdateMarkerUi();
        }

        public void GotoNextMarker()
        {
            if (_editor.Bookmarks.Count == 0)
            {
                return;
            }

            int line = _editor.Selection.Start.iLine;
            if (!_editor.GotoNextBookmark(line) && !_editor.GotoNextBookmark(-1))
            {
                return;
            }

            ShowMarkerLine(_editor.Selection.Start.iLine);
        }

        public void GotoPreviousMarker()
        {
            if (_editor.Bookmarks.Count == 0)
            {
                return;
            }

            int line = _editor.Selection.Start.iLine;
            if (!_editor.GotoPrevBookmark(line) && !_editor.GotoPrevBookmark(_editor.LinesCount))
            {
                return;
            }

            ShowMarkerLine(_editor.Selection.Start.iLine);
        }

        private void ShowMarkerLine(int lineIndex)
        {
            int line = Math.Max(0, Math.Min(lineIndex, _editor.LinesCount - 1));
            _editor.Selection.Start = new Place(0, line);
            _editor.Selection.End = new Place(0, line);
            _editor.DoSelectionVisible();
            _editor.Focus();
        }

        private void EditorGutterClicked(object sender, GutterClickEventArgs e)
        {
            ToggleMarker(e.LineIndex, _activeMarkerStyle);
        }

        private void EditorMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            if (e.Clicks >= 2)
            {
                // Fallback, falls kein MouseDoubleClick-Ereignis ankommt.
                HighlightWordAt(e.Location);
                return;
            }

            // Einfacher Klick hebt die Worthervorhebung auf (wie in Notepad++).
            ClearWordHighlight();
        }

        private void EditorMouseDoubleClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                HighlightWordAt(e.Location);
            }
        }

        private void HighlightWordAt(Point location)
        {
            Place place = _editor.PointToPlace(location);
            if (place.iLine < 0 || place.iLine >= _editor.LinesCount)
            {
                ClearWordHighlight();
                return;
            }

            SetHighlightedWord(ExtractWord(_editor.GetLineText(place.iLine), place.iChar));
        }

        private static string ExtractWord(string line, int charIndex)
        {
            if (string.IsNullOrEmpty(line))
            {
                return null;
            }

            int index = Math.Max(0, Math.Min(charIndex, line.Length - 1));
            if (!IsWordChar(line[index]))
            {
                if (index > 0 && IsWordChar(line[index - 1]))
                {
                    index--;
                }
                else
                {
                    return null;
                }
            }

            int start = index;
            while (start > 0 && IsWordChar(line[start - 1]))
            {
                start--;
            }

            int end = index + 1;
            while (end < line.Length && IsWordChar(line[end]))
            {
                end++;
            }

            return line.Substring(start, end - start);
        }

        private static bool IsWordChar(char c)
        {
            return char.IsLetterOrDigit(c) || c == '_' || c == '$' || c == '#' || c == '%';
        }

        private void SetHighlightedWord(string word)
        {
            string normalized = string.IsNullOrEmpty(word) ? null : word;
            if (string.Equals(normalized, _highlightWord, StringComparison.Ordinal))
            {
                return;
            }

            if (_highlightWord != null)
            {
                ApplyWordStyle(_highlightWord, false);
            }

            _highlightWord = normalized;

            if (_highlightWord != null)
            {
                ApplyWordStyle(_highlightWord, true);
            }

            _editor.Invalidate();
        }

        private void ClearWordHighlight()
        {
            if (_highlightWord == null)
            {
                return;
            }

            ApplyWordStyle(_highlightWord, false);
            _highlightWord = null;
            _editor.Invalidate();
        }

        /// <summary>
        /// Setzt oder entfernt den Hintergrund für alle Vorkommen eines Wortes (Doppelklick).
        /// </summary>
        private void ApplyWordStyle(string word, bool apply)
        {
            ApplyOccurrences(word, _wordHighlightIndex, apply);
        }

        private string GetTextSnapshot()
        {
            if (_textSnapshot == null)
            {
                _textSnapshot = _editor.Text;
            }

            return _textSnapshot;
        }

        /// <summary>
        /// Wendet einen Stil auf alle Vorkommen eines Textes an (oder entfernt ihn).
        /// Sucht linear über den zwischengespeicherten Text; die Fundstellen werden
        /// über PositionToPlace in Editorpositionen umgerechnet.
        /// </summary>
        private void ApplyOccurrences(string text, StyleIndex styleIndex, bool apply)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            string document = GetTextSnapshot();
            if (document.Length == 0 || text.Length > document.Length)
            {
                return;
            }

            int[] lineStarts = GetLineStarts();
            int position = 0;
            int matches = 0;
            int line = 0;

            while (position <= document.Length - text.Length)
            {
                int found = document.IndexOf(text, position, StringComparison.OrdinalIgnoreCase);
                if (found < 0)
                {
                    break;
                }

                if (IsOccurrenceBoundary(document, found, text))
                {
                    // Fundstelle über die (einmalig gebauten) Zeilenanfänge zuordnen.
                    while (line + 1 < lineStarts.Length && lineStarts[line + 1] <= found)
                    {
                        line++;
                    }

                    int endOffset = found + text.Length;
                    int endLine = line;
                    while (endLine + 1 < lineStarts.Length && lineStarts[endLine + 1] < endOffset)
                    {
                        endLine++;
                    }

                    Place start = new Place(found - lineStarts[line], line);
                    Place end = new Place(endOffset - lineStarts[endLine], endLine);
                    Range range = _editor.GetRange(start, end);

                    if (apply)
                    {
                        range.SetStyle(styleIndex);
                    }
                    else
                    {
                        range.ClearStyle(styleIndex);
                    }

                    matches++;
                    if (matches >= MaxHighlightMatches)
                    {
                        break;
                    }
                }

                position = found + text.Length;
            }
        }

        /// <summary>Zeilenanfänge des zwischengespeicherten Textes (einmalig berechnet).</summary>
        private int[] GetLineStarts()
        {
            if (_lineStarts != null)
            {
                return _lineStarts;
            }

            string text = GetTextSnapshot();
            var starts = new List<int>(Math.Max(64, text.Length / 40));
            starts.Add(0);
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '\n')
                {
                    starts.Add(i + 1);
                }
            }

            _lineStarts = starts.ToArray();
            return _lineStarts;
        }

        /// <summary>
        /// Ganze Wörter sollen sich nicht gegenseitig treffen: „kunde“ findet nicht
        /// „kunden“. Beginnt/endet die Auswahl mit einem Sonderzeichen, wird an
        /// dieser Seite keine Wortgrenze verlangt.
        /// </summary>
        private static bool IsOccurrenceBoundary(string document, int found, string text)
        {
            if (IsWordChar(text[0]) && found > 0 && IsWordChar(document[found - 1]))
            {
                return false;
            }

            int end = found + text.Length;
            if (IsWordChar(text[text.Length - 1]) && end < document.Length && IsWordChar(document[end]))
            {
                return false;
            }

            return true;
        }

        // ----------------------------------------------------------- Markierungen

        private ContextMenuStrip CreateEditorContextMenu()
        {
            var menu = new ContextMenuStrip
            {
                Font = new Font("Segoe UI", 9F),
                Renderer = new VsMenuRenderer(),
                BackColor = VsPalette.Surface
            };

            menu.Items.Add(new ToolStripMenuItem("Ausschneiden", null, delegate { _editor.Cut(); })
            {
                ShortcutKeyDisplayString = "Ctrl+X"
            });
            menu.Items.Add(new ToolStripMenuItem("Kopieren", null, delegate { _editor.Copy(); })
            {
                ShortcutKeyDisplayString = "Ctrl+C"
            });
            menu.Items.Add(new ToolStripMenuItem("Einfügen", null, delegate { _editor.Paste(); })
            {
                ShortcutKeyDisplayString = "Ctrl+V"
            });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem("Rückgängig", null, delegate { _editor.Undo(); })
            {
                ShortcutKeyDisplayString = "Ctrl+Z"
            });
            menu.Items.Add(new ToolStripMenuItem("Wiederholen", null, delegate { _editor.Redo(); })
            {
                ShortcutKeyDisplayString = "Ctrl+Y"
            });
            menu.Items.Add(new ToolStripSeparator());

            _markOccurrencesMenu = new ToolStripMenuItem("Alle Vorkommen markieren");
            _markColorItems = new ToolStripMenuItem[HighlightStyles.Count];
            for (int i = 0; i < HighlightStyles.Count; i++)
            {
                int styleIndex = i;
                var item = new ToolStripMenuItem(HighlightStyles.Describe(i))
                {
                    Image = HighlightStyles.SwatchOf(i),
                    Tag = styleIndex
                };
                item.Click += delegate { MarkAllOccurrences(styleIndex); };
                _markOccurrencesMenu.DropDownItems.Add(item);
                _markColorItems[i] = item;
            }

            _removeMarkingItem = new ToolStripMenuItem("Markierung entfernen");
            _removeMarkingItem.Click += delegate { RemoveMarking(); };

            _clearMarkingsItem = new ToolStripMenuItem("Alle Markierungen entfernen");
            _clearMarkingsItem.Click += delegate { ClearAllMarkings(); };

            menu.Items.Add(_markOccurrencesMenu);
            menu.Items.Add(_removeMarkingItem);
            menu.Items.Add(_clearMarkingsItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem("Alles auswählen", null, delegate { _editor.SelectAll(); })
            {
                ShortcutKeyDisplayString = "Ctrl+A"
            });

            menu.Opening += ContextMenuOpening;
            return menu;
        }

        private void ContextMenuOpening(object sender, System.ComponentModel.CancelEventArgs e)
        {
            string key = GetMarkingKey();
            bool hasKey = !string.IsNullOrEmpty(key);
            int markedStyle = hasKey ? FindMarkingStyle(key) : -1;

            _markOccurrencesMenu.Enabled = hasKey;
            _removeMarkingItem.Enabled = markedStyle >= 0;
            _clearMarkingsItem.Enabled = _markings.Count > 0;

            for (int i = 0; i < _markColorItems.Length; i++)
            {
                _markColorItems[i].Checked = i == markedStyle;
            }
        }

        /// <summary>Farbe eines bereits markierten Begriffs oder -1.</summary>
        private int FindMarkingStyle(string text)
        {
            foreach (MarkingEntry entry in _markings)
            {
                if (string.Equals(entry.Text, text, StringComparison.OrdinalIgnoreCase))
                {
                    return entry.StyleIndex;
                }
            }

            return -1;
        }

        /// <summary>Auswahl (getrimmt) oder – ohne Auswahl – das Wort unter dem Cursor.</summary>
        private string GetMarkingKey()
        {
            string selected = _editor.Selection.Text;
            if (selected != null)
            {
                selected = selected.Trim();
                if (selected.Length > 0)
                {
                    return selected;
                }
            }

            Place caret = _editor.Selection.Start;
            if (caret.iLine < 0 || caret.iLine >= _editor.LinesCount)
            {
                return null;
            }

            return ExtractWord(_editor.GetLineText(caret.iLine), caret.iChar);
        }

        private void MarkAllOccurrences(int styleIndex)
        {
            string text = GetMarkingKey();
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            // Ein Begriff hat genau eine Farbe: alten Eintrag samt Stil entfernen.
            RemoveMarkingEntries(text);

            ApplyOccurrences(text, _markingIndexes[styleIndex], true);
            _markings.Add(new MarkingEntry(text, styleIndex));
            _editor.Invalidate();
        }

        private void RemoveMarking()
        {
            string text = GetMarkingKey();
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            RemoveMarkingEntries(text);
            _editor.Invalidate();
        }

        private void RemoveMarkingEntries(string text)
        {
            for (int i = _markings.Count - 1; i >= 0; i--)
            {
                MarkingEntry entry = _markings[i];
                if (!string.Equals(entry.Text, text, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                ApplyOccurrences(entry.Text, _markingIndexes[entry.StyleIndex], false);
                _markings.RemoveAt(i);
            }
        }

        private void ClearAllMarkings()
        {
            if (_markings.Count == 0)
            {
                return;
            }

            var cleared = new bool[HighlightStyles.Count];
            foreach (MarkingEntry entry in _markings)
            {
                int styleIndex = entry.StyleIndex;
                if (styleIndex < 0 || styleIndex >= cleared.Length || cleared[styleIndex])
                {
                    continue;
                }

                _editor.Range.ClearStyle(_markingIndexes[styleIndex]);
                cleared[styleIndex] = true;
            }

            _markings.Clear();
            _editor.Invalidate();
        }

        private sealed class MarkingEntry
        {
            public MarkingEntry(string text, int styleIndex)
            {
                Text = text;
                StyleIndex = styleIndex;
            }

            public string Text { get; private set; }

            public int StyleIndex { get; private set; }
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
            _textSnapshot = null;
            _lineStarts = null;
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

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.F2))
            {
                ToggleMarkerAtCaret();
                return true;
            }

            if (keyData == (Keys.Control | Keys.Shift | Keys.F2))
            {
                ClearMarkers();
                return true;
            }

            if (keyData == Keys.F2)
            {
                GotoNextMarker();
                return true;
            }

            if (keyData == (Keys.Shift | Keys.F2))
            {
                GotoPreviousMarker();
                return true;
            }

            if (keyData == Keys.Escape)
            {
                ClearWordHighlight();
            }

            return base.ProcessCmdKey(ref msg, keyData);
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

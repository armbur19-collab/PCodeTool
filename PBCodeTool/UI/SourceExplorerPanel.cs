using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using PBCodeTool.PowerBuilder;
using WeifenLuo.WinFormsUI.Docking;

namespace PBCodeTool.UI
{
    internal sealed class SourceFileEventArgs : EventArgs
    {
        public SourceFileEventArgs(PbSourceFile file)
        {
            File = file;
        }

        public PbSourceFile File { get; private set; }
    }

    /// <summary>
    /// Andockbares Fenster mit dem Quellbaum des geöffneten PowerBuilder-Projekts.
    /// </summary>
    internal sealed class SourceExplorerPanel : DockContent
    {
        private const int MaxFilterResults = 3000;
        private const int EmSetCueBanner = 0x1501;

        private static readonly Color ActiveChipBack = Color.FromArgb(0xC6, 0xEF, 0xCE);
        private static readonly Color ActiveChipBorder = Color.FromArgb(0x6F, 0xC4, 0x84);

        private readonly TreeView _tree;
        private readonly ToolStrip _toolStrip;
        private readonly TextBox _filterBox;
        private readonly Button _regexButton;
        private readonly ToolTip _toolTip;
        private readonly Panel _filterPanel;
        private readonly FlowLayoutPanel _typeBar;
        private readonly SourceIconList _icons;
        private PbProject _project;
        private bool _regexMode;
        private readonly HashSet<PbSourceKind> _hiddenTypes = new HashSet<PbSourceKind>();

        public SourceExplorerPanel()
        {
            Text = "Source Explorer";
            TabText = "Source Explorer";
            ToolTipText = "Quelldateien des geöffneten PowerBuilder-Projekts";
            HideOnClose = true;
            ShowIcon = false;
            Font = new Font("Segoe UI", 9F);
            BackColor = VsPalette.Surface;
            DockAreas = DockAreas.DockLeft | DockAreas.DockRight | DockAreas.DockBottom | DockAreas.Float;

            _icons = new SourceIconList();

            _tree = new TreeView
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                HideSelection = false,
                FullRowSelect = true,
                ShowLines = false,
                ShowPlusMinus = true,
                ShowRootLines = true,
                ItemHeight = 22,
                Font = new Font("Segoe UI", 9F),
                BackColor = VsPalette.Surface,
                ForeColor = VsPalette.Text,
                ImageList = _icons.Images
            };
            _tree.TreeViewNodeSorter = new ExplorerNodeComparer();
            _tree.NodeMouseClick += TreeMouseClick;
            _tree.NodeMouseDoubleClick += TreeMouseDoubleClick;
            _tree.KeyDown += TreeKeyDown;
            _tree.ContextMenuStrip = CreateContextMenu();

            _filterBox = new TextBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9F)
            };
            _filterBox.TextChanged += FilterChanged;

            // Kleiner Umschalter "*" rechts im Suchfeld: reguläre Ausdrücke an/aus.
            _regexButton = new Button
            {
                Dock = DockStyle.Right,
                Width = 26,
                Text = "*",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                TabStop = false
            };
            _regexButton.FlatAppearance.BorderColor = VsPalette.Border;
            _regexButton.FlatAppearance.MouseOverBackColor = VsPalette.Hover;
            _regexButton.FlatAppearance.MouseDownBackColor = VsPalette.Pressed;
            _regexButton.Click += RegexButtonClicked;

            _toolTip = new ToolTip();
            _toolTip.SetToolTip(_regexButton, string.Empty);

            _filterPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 28,
                Padding = new Padding(4, 3, 4, 3),
                BackColor = VsPalette.Window
            };
            _filterPanel.Controls.Add(_filterBox);
            _filterPanel.Controls.Add(_regexButton);
            UpdateRegexButton();

            // Typfilter-Chips (A/W/U/F/...) direkt unter dem Suchfeld.
            // Umbruch + AutoSize: bei schmalem Explorer zweizeilig statt
            // Rollbalken (würde die Chips abschneiden).
            _typeBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                Padding = new Padding(4, 3, 4, 3),
                BackColor = VsPalette.Window,
                WrapContents = true,
                Visible = false
            };

            _toolStrip = new ToolStrip
            {
                GripStyle = ToolStripGripStyle.Hidden,
                RenderMode = ToolStripRenderMode.Professional,
                Renderer = new VsMenuRenderer(),
                BackColor = VsPalette.Window,
                Padding = new Padding(4, 2, 4, 2),
                CanOverflow = false,
                Dock = DockStyle.Top
            };

            var refreshButton = new ToolStripButton("Aktualisieren")
            {
                DisplayStyle = ToolStripItemDisplayStyle.Text,
                ToolTipText = "Verzeichnis neu einlesen"
            };
            refreshButton.Click += RefreshClicked;
            _toolStrip.Items.Add(refreshButton);

            var collapseButton = new ToolStripButton("Zuklappen")
            {
                DisplayStyle = ToolStripItemDisplayStyle.Text,
                ToolTipText = "Alle Knoten zuklappen"
            };
            collapseButton.Click += delegate { CollapseAll(); };
            _toolStrip.Items.Add(collapseButton);

            Controls.Add(_tree);
            Controls.Add(_typeBar);
            Controls.Add(_filterPanel);
            Controls.Add(_toolStrip);

            ShowPlaceholder();
        }

        /// <summary>Wird ausgelöst, wenn der Benutzer eine Datei öffnen möchte.</summary>
        public event EventHandler<SourceFileEventArgs> FileActivated;

        public PbProject Project
        {
            get { return _project; }
        }

        public void LoadProject(PbProject project)
        {
            _project = project;
            BuildTypeBar();
            Rebuild();
        }

        public void Rebuild()
        {
            string filter = _filterBox.Text.Trim();

            _tree.BeginUpdate();
            try
            {
                _tree.Nodes.Clear();

                if (_project == null)
                {
                    ShowPlaceholder();
                    return;
                }

                List<PbSourceFile> visible = _hiddenTypes.Count == 0
                    ? _project.Files.ToList()
                    : _project.Files.Where(f => !_hiddenTypes.Contains(f.Kind)).ToList();

                var root = new TreeNode()
                {
                    ImageIndex = _icons.RootIndex,
                    SelectedImageIndex = _icons.RootIndex,
                    ToolTipText = _project.RootPath
                };

                if (filter.Length == 0)
                {
                    root.Text = _hiddenTypes.Count == 0
                        ? string.Format("{0}   ({1:N0} Dateien)", _project.Name, _project.Files.Count)
                        : string.Format("{0}   ({1:N0} von {2:N0} Dateien)", _project.Name, visible.Count, _project.Files.Count);
                    BuildFolderTree(root, visible);
                }
                else
                {
                    BuildFilteredList(root, visible, filter);
                }

                _tree.Nodes.Add(root);
                _tree.Sort();
                root.Expand();

                // Trefferlisten direkt sichtbar machen: Verzeichnisknoten aufklappen.
                if (filter.Length > 0)
                {
                    foreach (TreeNode directory in root.Nodes)
                    {
                        ExpandDirectories(directory);
                    }
                }
            }
            finally
            {
                _tree.EndUpdate();
            }
        }

        public void CollapseAll()
        {
            _tree.CollapseAll();
            if (_tree.Nodes.Count > 0)
            {
                _tree.Nodes[0].Expand();
                _tree.SelectedNode = _tree.Nodes[0];
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            SetCueBanner();
        }

        private void SetCueBanner()
        {
            if (_filterBox.IsHandleCreated)
            {
                string text = _regexMode
                    ? "Regex-Muster auf Dateiname oder Pfad anwenden..."
                    : "Nach Dateiname oder Pfad filtern...";
                SendMessage(_filterBox.Handle, EmSetCueBanner, (IntPtr)1, text);
            }
        }

        private void RegexButtonClicked(object sender, EventArgs e)
        {
            _regexMode = !_regexMode;
            UpdateRegexButton();
            SetCueBanner();
            Rebuild();
        }

        private void UpdateRegexButton()
        {
            _regexButton.BackColor = _regexMode ? VsPalette.Accent : VsPalette.Window;
            _regexButton.ForeColor = _regexMode ? Color.White : VsPalette.MutedText;
            _regexButton.FlatAppearance.BorderColor = _regexMode ? VsPalette.Accent : VsPalette.Border;
            _toolTip.SetToolTip(_regexButton, _regexMode
                ? "Regex-Suche ist AKTIV – klicken zum Ausschalten"
                : "Regex-Suche inaktiv – klicken, um nach regulären Ausdrücken zu suchen");
        }

        // ------------------------------------------------------- Typfilter-Chips

        private void BuildTypeBar()
        {
            _typeBar.SuspendLayout();
            try
            {
                _typeBar.Controls.Clear();

                if (_project == null)
                {
                    _typeBar.Visible = false;
                    return;
                }

                var counts = new Dictionary<PbSourceKind, int>();
                foreach (PbSourceFile file in _project.Files)
                {
                    int count;
                    counts.TryGetValue(file.Kind, out count);
                    counts[file.Kind] = count + 1;
                }

                foreach (PbSourceKind kind in (PbSourceKind[])Enum.GetValues(typeof(PbSourceKind)))
                {
                    int count;
                    if (!counts.TryGetValue(kind, out count) || count == 0)
                    {
                        continue;
                    }

                    _typeBar.Controls.Add(CreateTypeChip(kind, count));
                }

                _typeBar.Controls.Add(CreateResetChip());
                _typeBar.Visible = true;
                UpdateTypeChips();
            }
            finally
            {
                _typeBar.ResumeLayout();
            }
        }

        private Button CreateTypeChip(PbSourceKind kind, int count)
        {
            var chip = new Button
            {
                Width = 24,
                Height = 20,
                Margin = new Padding(0, 0, 1, 0),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.25F, FontStyle.Bold),
                TabStop = false,
                Text = PbSourceKinds.GlyphOf(kind),
                Tag = kind
            };
            chip.FlatAppearance.BorderColor = VsPalette.Border;
            chip.FlatAppearance.MouseOverBackColor = VsPalette.Hover;
            chip.FlatAppearance.MouseDownBackColor = VsPalette.Pressed;
            chip.Click += delegate { ToggleType(kind); };

            var menu = new ContextMenuStrip { Renderer = new VsMenuRenderer() };
            var soloItem = new ToolStripMenuItem("Nur diesen Typ anzeigen");
            soloItem.Click += delegate { ShowOnlyType(kind); };
            var allItem = new ToolStripMenuItem("Alle Typen anzeigen");
            allItem.Click += delegate { ShowAllTypes(); };
            menu.Items.Add(soloItem);
            menu.Items.Add(allItem);
            chip.ContextMenuStrip = menu;

            _toolTip.SetToolTip(chip, string.Format("{0} ({1:N0}) – Klick blendet den Typ aus/zun ein",
                PbSourceKinds.NameOf(kind), count));
            return chip;
        }

        private Button CreateResetChip()
        {
            var chip = new Button
            {
                Width = 36,
                Height = 20,
                Margin = new Padding(3, 0, 1, 0),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.25F),
                TabStop = false,
                Text = "Alle",
                Tag = "reset"
            };
            chip.FlatAppearance.BorderColor = VsPalette.Border;
            chip.FlatAppearance.MouseOverBackColor = VsPalette.Hover;
            chip.FlatAppearance.MouseDownBackColor = VsPalette.Pressed;
            chip.Click += delegate { ShowAllTypes(); };
            _toolTip.SetToolTip(chip, "Alle Objektarten wieder anzeigen");
            return chip;
        }

        private void ToggleType(PbSourceKind kind)
        {
            if (!_hiddenTypes.Remove(kind))
            {
                _hiddenTypes.Add(kind);
            }

            UpdateTypeChips();
            Rebuild();
        }

        private void ShowOnlyType(PbSourceKind kind)
        {
            _hiddenTypes.Clear();
            foreach (PbSourceKind other in (PbSourceKind[])Enum.GetValues(typeof(PbSourceKind)))
            {
                if (other != kind)
                {
                    _hiddenTypes.Add(other);
                }
            }

            UpdateTypeChips();
            Rebuild();
        }

        private void ShowAllTypes()
        {
            if (_hiddenTypes.Count == 0)
            {
                return;
            }

            _hiddenTypes.Clear();
            UpdateTypeChips();
            Rebuild();
        }

        private void UpdateTypeChips()
        {
            foreach (Control control in _typeBar.Controls)
            {
                var chip = control as Button;
                if (chip == null)
                {
                    continue;
                }

                if (Equals(chip.Tag, "reset"))
                {
                    bool anyHidden = _hiddenTypes.Count > 0;
                    chip.ForeColor = anyHidden ? VsPalette.Accent : VsPalette.MutedText;
                    chip.Font = new Font("Segoe UI", 8.25F, anyHidden ? FontStyle.Bold : FontStyle.Regular);
                    chip.BackColor = VsPalette.Surface;
                    continue;
                }

                var kind = (PbSourceKind)chip.Tag;
                bool hidden = _hiddenTypes.Contains(kind);
                if (hidden)
                {
                    // Aus: grau in den Hintergrund getaucht.
                    chip.ForeColor = VsPalette.MutedText;
                    chip.BackColor = VsPalette.Window;
                    chip.FlatAppearance.BorderColor = VsPalette.Border;
                    chip.FlatAppearance.BorderSize = 1;
                }
                else
                {
                    // Aktiv: grüner Hintergrund wie ein angekreuztes Kästchen,
                    // damit der Zustand auf einen Blick erkennbar ist.
                    chip.ForeColor = SourceIconList.KindColor(kind);
                    chip.BackColor = ActiveChipBack;
                    chip.FlatAppearance.BorderColor = ActiveChipBorder;
                    chip.FlatAppearance.BorderSize = 2;
                }
            }
        }

        private void ShowPlaceholder()
        {
            var placeholder = new TreeNode("Kein Projekt geöffnet - Datei \u2192 Projektordner öffnen...")
            {
                ForeColor = VsPalette.MutedText
            };
            _tree.Nodes.Add(placeholder);
        }

        private static void ExpandDirectories(TreeNode node)
        {
            if (node.Tag != null)
            {
                return;
            }

            node.Expand();
            foreach (TreeNode child in node.Nodes)
            {
                ExpandDirectories(child);
            }
        }

        private void BuildFolderTree(TreeNode root, IEnumerable<PbSourceFile> files)
        {
            var directoryNodes = new Dictionary<string, TreeNode>(StringComparer.OrdinalIgnoreCase)
            {
                { string.Empty, root }
            };

            foreach (PbSourceFile file in files)
            {
                TreeNode parent = GetOrCreateDirectoryNode(file.DirectoryPath, root, directoryNodes);
                parent.Nodes.Add(CreateFileNode(file));
            }
        }

        private TreeNode GetOrCreateDirectoryNode(string directory, TreeNode root, Dictionary<string, TreeNode> cache)
        {
            if (string.IsNullOrEmpty(directory))
            {
                return root;
            }

            TreeNode node;
            if (cache.TryGetValue(directory, out node))
            {
                return node;
            }

            string parentPath = Path.GetDirectoryName(directory) ?? string.Empty;
            TreeNode parent = GetOrCreateDirectoryNode(parentPath, root, cache);

            node = new TreeNode(Path.GetFileName(directory))
            {
                ImageIndex = _icons.FolderIndex,
                SelectedImageIndex = _icons.FolderIndex,
                ToolTipText = directory
            };

            parent.Nodes.Add(node);
            cache[directory] = node;
            return node;
        }

        private void BuildFilteredList(TreeNode root, IEnumerable<PbSourceFile> files, string filter)
        {
            // TrefferPredicate: Textsuche oder Regex, je nach Modus des "*" Buttons.
            Func<string, bool> predicate;
            if (_regexMode)
            {
                Regex regex;
                try
                {
                    regex = new Regex(filter, RegexOptions.IgnoreCase);
                }
                catch (ArgumentException)
                {
                    root.Text = string.Format("{0}   (ungültiger regulärer Ausdruck)", _project.Name);
                    root.Nodes.Add(new TreeNode("... der eingegebene Ausdruck ist keine gültige Regex.")
                    {
                        ForeColor = VsPalette.MutedText
                    });
                    return;
                }

                predicate = delegate(string value) { return regex.IsMatch(value); };
            }
            else
            {
                predicate = delegate(string value)
                {
                    return value.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;
                };
            }

            var hits = new List<PbSourceFile>();
            int total = 0;
            foreach (PbSourceFile file in files)
            {
                if (!predicate(file.RelativePath))
                {
                    continue;
                }

                total++;
                if (hits.Count < MaxFilterResults)
                {
                    hits.Add(file);
                }
            }

            if (total == 0)
            {
                root.Text = string.Format("{0}   (0 Treffer für \"{1}\")", _project.Name, filter);
                root.Nodes.Add(new TreeNode("... keine Treffer.")
                {
                    ForeColor = VsPalette.MutedText
                });
                return;
            }

            // Treffer wie im normalen Baum gruppieren: Verzeichnis → Kindknoten.
            BuildFolderTree(root, hits);

            root.Text = total > MaxFilterResults
                ? string.Format("{0}   ({1:N0} von {2:N0} Treffern für \"{3}\")", _project.Name, hits.Count, total, filter)
                : string.Format("{0}   ({1:N0} Treffer für \"{2}\")", _project.Name, total, filter);

            if (total > MaxFilterResults)
            {
                root.Nodes.Add(new TreeNode(string.Format("... weitere {0:N0} Treffer werden nicht angezeigt.", total - MaxFilterResults))
                {
                    ForeColor = VsPalette.MutedText
                });
            }
        }

        private TreeNode CreateFileNode(PbSourceFile file)
        {
            int imageIndex = _icons.IndexOf(file.Kind);
            return new TreeNode(file.FileName)
            {
                ImageIndex = imageIndex,
                SelectedImageIndex = imageIndex,
                ToolTipText = string.Format(
                    "{0}{1}{2} \u00b7 {3}",
                    file.RelativePath,
                    Environment.NewLine,
                    PbSourceKinds.NameOf(file.Kind),
                    FormatSize(file.Size)),
                Tag = file
            };
        }

        private ContextMenuStrip CreateContextMenu()
        {
            var menu = new ContextMenuStrip();
            menu.Renderer = new VsMenuRenderer();

            var openItem = new ToolStripMenuItem("Öffnen");
            openItem.Click += delegate { ActivateSelected(); };
            menu.Items.Add(openItem);

            menu.Items.Add(new ToolStripSeparator());

            var copyPathItem = new ToolStripMenuItem("Pfad kopieren");
            copyPathItem.Click += CopyPathClicked;
            menu.Items.Add(copyPathItem);

            var showInExplorerItem = new ToolStripMenuItem("Im Explorer anzeigen");
            showInExplorerItem.Click += ShowInExplorerClicked;
            menu.Items.Add(showInExplorerItem);

            menu.Items.Add(new ToolStripSeparator());

            var refreshItem = new ToolStripMenuItem("Aktualisieren");
            refreshItem.Click += RefreshClicked;
            menu.Items.Add(refreshItem);

            menu.Opening += delegate(object sender, System.ComponentModel.CancelEventArgs e)
            {
                PbSourceFile file = SelectedFile;
                openItem.Enabled = file != null;
                copyPathItem.Enabled = file != null;
                showInExplorerItem.Enabled = file != null;
            };

            return menu;
        }

        private PbSourceFile SelectedFile
        {
            get { return _tree.SelectedNode != null ? _tree.SelectedNode.Tag as PbSourceFile : null; }
        }

        private void ActivateSelected()
        {
            ActivateNode(_tree.SelectedNode);
        }

        private void ActivateNode(TreeNode node)
        {
            PbSourceFile file = node != null ? node.Tag as PbSourceFile : null;
            if (file == null)
            {
                return;
            }

            EventHandler<SourceFileEventArgs> handler = FileActivated;
            if (handler != null)
            {
                handler(this, new SourceFileEventArgs(file));
            }
        }

        private void CopyPathClicked(object sender, EventArgs e)
        {
            PbSourceFile file = SelectedFile;
            if (file == null)
            {
                return;
            }

            try
            {
                Clipboard.SetText(file.FullPath);
            }
            catch (ExternalException)
            {
                // Zwischenablage belegt - ignorieren.
            }
        }

        private void ShowInExplorerClicked(object sender, EventArgs e)
        {
            PbSourceFile file = SelectedFile;
            if (file == null)
            {
                return;
            }

            try
            {
                Process.Start("explorer.exe", "/select,\"" + file.FullPath + "\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this,
                    "Datei konnte nicht im Explorer geöffnet werden:\n\n" + ex.Message,
                    "PBCodeTool",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }

        private void RefreshClicked(object sender, EventArgs e)
        {
            Rebuild();
        }

        private void FilterChanged(object sender, EventArgs e)
        {
            Rebuild();
        }

        private void TreeMouseClick(object sender, TreeNodeMouseClickEventArgs e)
        {
            // Einzelklick auf eine Datei öffnet sie direkt im Code-Fenster.
            if (e.Button == MouseButtons.Left && e.Node != null && e.Node.Tag is PbSourceFile)
            {
                ActivateNode(e.Node);
            }
        }

        private void TreeMouseDoubleClick(object sender, TreeNodeMouseClickEventArgs e)
        {
            ActivateNode(e.Node);
        }

        private void TreeKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                ActivateSelected();
                e.Handled = true;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _icons.Dispose();
                if (_toolTip != null)
                {
                    _toolTip.Dispose();
                }

                if (_toolStrip != null)
                {
                    _toolStrip.Dispose();
                }
            }

            base.Dispose(disposing);
        }

        private static string FormatSize(long bytes)
        {
            if (bytes < 1024)
            {
                return bytes + " B";
            }

            if (bytes < 1024 * 1024)
            {
                return (bytes / 1024.0).ToString("0.0") + " KB";
            }

            return (bytes / (1024.0 * 1024.0)).ToString("0.0") + " MB";
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        private sealed class ExplorerNodeComparer : System.Collections.IComparer
        {
            public int Compare(object x, object y)
            {
                var left = (TreeNode)x;
                var right = (TreeNode)y;

                bool xIsFile = left.Tag is PbSourceFile;
                bool yIsFile = right.Tag is PbSourceFile;

                if (xIsFile != yIsFile)
                {
                    return xIsFile ? 1 : -1;
                }

                return string.Compare(left.Text, right.Text, StringComparison.CurrentCultureIgnoreCase);
            }
        }
    }
}

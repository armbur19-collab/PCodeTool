using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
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

        private readonly TreeView _tree;
        private readonly ToolStrip _toolStrip;
        private readonly TextBox _filterBox;
        private readonly Panel _filterPanel;
        private readonly SourceIconList _icons;
        private PbProject _project;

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

            _filterPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 28,
                Padding = new Padding(4, 3, 4, 3),
                BackColor = VsPalette.Window
            };
            _filterPanel.Controls.Add(_filterBox);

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

                var root = new TreeNode(string.Format("{0}   ({1:N0} Dateien)", _project.Name, _project.Files.Count))
                {
                    ImageIndex = _icons.RootIndex,
                    SelectedImageIndex = _icons.RootIndex,
                    ToolTipText = _project.RootPath
                };

                if (filter.Length == 0)
                {
                    BuildFolderTree(root, _project.Files);
                }
                else
                {
                    BuildFilteredList(root, _project.Files, filter);
                }

                _tree.Nodes.Add(root);
                _tree.Sort();
                root.Expand();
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
                SendMessage(_filterBox.Handle, EmSetCueBanner, (IntPtr)1, "Nach Dateiname oder Pfad filtern...");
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
            int count = 0;
            foreach (PbSourceFile file in files)
            {
                if (file.RelativePath.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                if (count >= MaxFilterResults)
                {
                    root.Nodes.Add(new TreeNode("... weitere Treffer werden nicht angezeigt.")
                    {
                        ForeColor = VsPalette.MutedText
                    });
                    break;
                }

                TreeNode node = CreateFileNode(file);
                node.ToolTipText = file.RelativePath;
                root.Nodes.Add(node);
                count++;
            }

            root.Text = string.Format("{0}   ({1:N0} Treffer für \"{2}\")", _project.Name, count, filter);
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

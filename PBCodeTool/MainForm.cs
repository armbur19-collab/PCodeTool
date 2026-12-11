using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using PBCodeTool.PowerBuilder;
using PBCodeTool.UI;
using WeifenLuo.WinFormsUI.Docking;

namespace PBCodeTool
{
    /// <summary>
    /// Hauptfenster im Stil von Visual Studio: Menüleiste, andockbare Werkzeug- und
    /// Dokumentfenster sowie eine Statusleiste.
    /// </summary>
    public partial class MainForm : Form
    {
        private const string AppTitle = "PBCodeTool";
        private const int MaxFileSize = 8 * 1024 * 1024;

        private readonly Dictionary<string, EditorPanel> _editors = new Dictionary<string, EditorPanel>(StringComparer.OrdinalIgnoreCase);
        private readonly AppSettings _settings = new AppSettings();

        private SourceExplorerPanel _explorer;
        private PbProject _project;
        private bool _isClosing;
        private readonly string[] _initialPaths;

        public MainForm()
            : this(new string[0])
        {
        }

        public MainForm(string[] initialPaths)
        {
            InitializeComponent();
            Icon = VsPalette.CreateAppIcon();
            _initialPaths = initialPaths ?? new string[0];
            _settings.Load();
            InitializeDocking();
            WireEvents();
            BuildRecentMenu();
            UpdateCommandStates();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            foreach (string path in _initialPaths)
            {
                OpenPath(path);
            }
        }

        private void OpenPath(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            if (Directory.Exists(path) || PbProject.IsProjectEntryFile(path))
            {
                OpenProject(path);
            }
            else if (File.Exists(path))
            {
                if (PbSourceKinds.IsSourceFile(path))
                {
                    OpenSingleFile(path);
                }
                else
                {
                    OpenProject(path);
                }
            }
        }

        private EditorPanel ActiveEditor
        {
            get { return dockPanel.ActiveDocument as EditorPanel; }
        }

        private void InitializeDocking()
        {
            dockPanel.Theme = new ModernLightTheme();
            dockPanel.DocumentStyle = DocumentStyle.DockingWindow;
            dockPanel.DocumentTabStripLocation = DocumentTabStripLocation.Top;
            dockPanel.DockLeftPortion = 340;

            _explorer = new SourceExplorerPanel();
            _explorer.FileActivated += ExplorerFileActivated;
            _explorer.Show(dockPanel, DockState.DockLeft);

            EnableFileDrop(this);
            EnableFileDrop(dockPanel);
        }

        private void WireEvents()
        {
            miOpenFolder.Click += delegate { OpenProjectFolderDialog(); };
            miOpenProjectFile.Click += delegate { OpenProjectFileDialog(); };
            miOpenSingleFile.Click += delegate { OpenSingleFileDialog(); };
            miSave.Click += delegate { SaveActiveDocument(); };
            miSaveAll.Click += delegate { SaveAllDocuments(); };
            miExit.Click += delegate { Close(); };
            miShowExplorer.Click += delegate { ShowExplorer(); };
            miResetLayout.Click += delegate { ResetLayout(); };
            miFind.Click += delegate { RunOnActiveEditor(delegate(EditorPanel editor) { editor.ShowFind(); }); };
            miReplace.Click += delegate { RunOnActiveEditor(delegate(EditorPanel editor) { editor.ShowReplace(); }); };
            miGoto.Click += delegate { RunOnActiveEditor(delegate(EditorPanel editor) { editor.ShowGoTo(); }); };
            miToggleMarker.Click += delegate { RunOnActiveEditor(delegate(EditorPanel editor) { editor.ToggleMarkerAtCaret(); }); };
            miNextMarker.Click += delegate { RunOnActiveEditor(delegate(EditorPanel editor) { editor.GotoNextMarker(); }); };
            miPrevMarker.Click += delegate { RunOnActiveEditor(delegate(EditorPanel editor) { editor.GotoPreviousMarker(); }); };
            miClearMarkers.Click += delegate { RunOnActiveEditor(delegate(EditorPanel editor) { editor.ClearMarkers(); }); };
            miAbout.Click += delegate { ShowAbout(); };

            dockPanel.ActiveDocumentChanged += DockPanelActiveDocumentChanged;
            FormClosing += MainFormFormClosing;
        }

        // ---------------------------------------------------------------- Projekt

        private void OpenProjectFolderDialog()
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = "PowerBuilder-Projektordner auswählen (Verzeichnis mit exportierten Quellen bzw. .pbl-Verzeichnissen):";
                dialog.ShowNewFolderButton = false;

                string last = _settings.LastProject;
                if (!string.IsNullOrEmpty(last))
                {
                    string directory = Directory.Exists(last) ? last : Path.GetDirectoryName(last);
                    if (!string.IsNullOrEmpty(directory) && Directory.Exists(directory))
                    {
                        dialog.SelectedPath = directory;
                    }
                }

                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                OpenProject(dialog.SelectedPath);
            }
        }

        private void OpenProjectFileDialog()
        {
            using (var dialog = new OpenFileDialog())
            {
                dialog.Title = "PowerBuilder-Projektdatei öffnen";
                dialog.Filter = "PowerBuilder-Projekt (*.pbsln;*.pbproj;*.pbt;*.pbw)|*.pbsln;*.pbproj;*.pbt;*.pbw|Alle Dateien (*.*)|*.*";
                dialog.InitialDirectory = GetInitialDirectory();

                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                OpenProject(dialog.FileName);
            }
        }

        private void OpenSingleFileDialog()
        {
            using (var dialog = new OpenFileDialog())
            {
                dialog.Title = "PowerBuilder-Quelldatei öffnen";
                dialog.Filter =
                    "PowerBuilder-Quellen (*.sra;*.srw;*.sru;*.srf;*.srs;*.srm;*.srd;*.srq;*.srp;*.srj)|*.sra;*.srw;*.sru;*.srf;*.srs;*.srm;*.srd;*.srq;*.srp;*.srj|Alle Dateien (*.*)|*.*";
                dialog.InitialDirectory = GetInitialDirectory();

                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                OpenSingleFile(dialog.FileName);
            }
        }

        private string GetInitialDirectory()
        {
            string last = _settings.LastProject;
            if (string.IsNullOrEmpty(last))
            {
                return string.Empty;
            }

            string directory = Directory.Exists(last) ? last : Path.GetDirectoryName(last);
            return !string.IsNullOrEmpty(directory) && Directory.Exists(directory) ? directory : string.Empty;
        }

        private void OpenProject(string path)
        {
            PbProject project;
            Cursor previousCursor = Cursor;
            Cursor = Cursors.WaitCursor;
            statusLabelInfo.Text = "Projekt wird geladen...";

            try
            {
                project = PbProject.Open(path);
            }
            catch (Exception ex)
            {
                statusLabelInfo.Text = string.Empty;
                ShowError("Das Projekt konnte nicht geladen werden.", ex);
                return;
            }
            finally
            {
                Cursor = previousCursor;
            }

            _project = project;
            _explorer.LoadProject(project);
            ShowExplorer();

            Text = project.Name + " - " + AppTitle;
            statusLabelProject.Text = string.Format(
                "{0:N0} Quelldateien  \u00b7  {1:N0} Bibliotheken",
                project.Files.Count,
                project.LibraryCount);
            statusLabelInfo.Text = project.Files.Count == 0
                ? "Keine PowerBuilder-Quelldateien gefunden (" + project.RootPath + ")"
                : project.RootPath;

            _settings.AddRecent(path);
            _settings.Save();
            BuildRecentMenu();
        }

        private void OpenSingleFile(string path)
        {
            try
            {
                OpenFile(new PbSourceFile(path, Path.GetDirectoryName(path)));
            }
            catch (Exception ex)
            {
                ShowError("Die Datei konnte nicht geöffnet werden.", ex);
            }
        }

        private void OpenFile(PbSourceFile file)
        {
            if (file == null)
            {
                return;
            }

            EditorPanel existing;
            if (_editors.TryGetValue(file.FullPath, out existing))
            {
                existing.Show(dockPanel, DockState.Document);
                existing.Activate();
                existing.FocusEditor();
                return;
            }

            string text;
            Encoding encoding;

            try
            {
                text = PbFileIO.ReadText(file.FullPath, out encoding);
            }
            catch (Exception ex)
            {
                ShowError("Die Datei konnte nicht gelesen werden.", ex);
                return;
            }

            if (text.Length > MaxFileSize)
            {
                DialogResult result = MessageBox.Show(
                    this,
                    string.Format(
                        "Die Datei ist sehr groß ({0:N0} Zeichen).\nDas Öffnen kann einige Sekunden dauern.\n\nTrotzdem öffnen?",
                        text.Length),
                    AppTitle,
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (result != DialogResult.Yes)
                {
                    return;
                }
            }

            var editor = new EditorPanel(file, text, encoding);
            editor.CaretPositionChanged += EditorCaretPositionChanged;
            editor.FormClosing += EditorPanelFormClosing;
            editor.FormClosed += EditorPanelClosed;

            _editors[file.FullPath] = editor;

            Cursor previousCursor = Cursor;
            Cursor = Cursors.WaitCursor;
            try
            {
                editor.Show(dockPanel, DockState.Document);
            }
            finally
            {
                Cursor = previousCursor;
            }

            editor.FocusEditor();

            statusLabelInfo.Text = file.RelativePath;
            UpdateCommandStates();
        }

        private void ShowExplorer()
        {
            if (_explorer == null)
            {
                return;
            }

            _explorer.Show(dockPanel, DockState.DockLeft);
            _explorer.Activate();
        }

        private void ResetLayout()
        {
            dockPanel.DockLeftPortion = 340;
            ShowExplorer();
        }

        // ------------------------------------------------------------- Dokumente

        private void SaveActiveDocument()
        {
            EditorPanel editor = ActiveEditor;
            if (editor != null)
            {
                editor.TrySave();
            }
        }

        private void SaveAllDocuments()
        {
            foreach (EditorPanel editor in _editors.Values)
            {
                if (editor.IsDirty)
                {
                    editor.TrySave();
                }
            }
        }

        private void RunOnActiveEditor(Action<EditorPanel> action)
        {
            EditorPanel editor = ActiveEditor;
            if (editor != null && action != null)
            {
                action(editor);
            }
        }

        private void ExplorerFileActivated(object sender, SourceFileEventArgs e)
        {
            OpenFile(e.File);
        }

        private void EditorCaretPositionChanged(object sender, CaretPositionEventArgs e)
        {
            if (!ReferenceEquals(sender, ActiveEditor))
            {
                return;
            }

            statusLabelCaret.Text = string.Format("Zeile {0}, Spalte {1}", e.Line, e.Column);
        }

        private void DockPanelActiveDocumentChanged(object sender, EventArgs e)
        {
            EditorPanel editor = ActiveEditor;
            if (editor == null)
            {
                statusLabelCaret.Text = "Zeile -, Spalte -";
            }
            else
            {
                statusLabelCaret.Text = string.Format("Zeile {0}, Spalte {1}", editor.CaretLine, editor.CaretColumn);
                statusLabelInfo.Text = editor.SourceFile.RelativePath;
            }

            UpdateCommandStates();
        }

        private void EditorPanelFormClosing(object sender, FormClosingEventArgs e)
        {
            if (_isClosing)
            {
                return;
            }

            var editor = sender as EditorPanel;
            if (editor == null || !editor.IsDirty)
            {
                return;
            }

            DialogResult result = MessageBox.Show(
                this,
                string.Format("Die Datei \"{0}\" wurde geändert.\n\nÄnderungen speichern?", editor.SourceFile.FileName),
                AppTitle,
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question);

            if (result == DialogResult.Cancel)
            {
                e.Cancel = true;
                return;
            }

            if (result == DialogResult.Yes && !editor.TrySave())
            {
                e.Cancel = true;
            }
        }

        private void EditorPanelClosed(object sender, FormClosedEventArgs e)
        {
            var editor = sender as EditorPanel;
            if (editor == null)
            {
                return;
            }

            editor.CaretPositionChanged -= EditorCaretPositionChanged;
            _editors.Remove(editor.SourceFile.FullPath);
            UpdateCommandStates();
        }

        private void UpdateCommandStates()
        {
            bool hasEditor = ActiveEditor != null;

            miSave.Enabled = hasEditor;
            miSaveAll.Enabled = _editors.Count > 0;
            miFind.Enabled = hasEditor;
            miReplace.Enabled = hasEditor;
            miGoto.Enabled = hasEditor;
            miMarker.Enabled = hasEditor;
            miToggleMarker.Enabled = hasEditor;
            miNextMarker.Enabled = hasEditor;
            miPrevMarker.Enabled = hasEditor;
            miClearMarkers.Enabled = hasEditor;
        }

        private bool ConfirmSaveChanges()
        {
            foreach (EditorPanel editor in _editors.Values)
            {
                if (!editor.IsDirty)
                {
                    continue;
                }

                DialogResult result = MessageBox.Show(
                    this,
                    string.Format("Die Datei \"{0}\" wurde geändert.\n\nÄnderungen speichern?", editor.SourceFile.FileName),
                    AppTitle,
                    MessageBoxButtons.YesNoCancel,
                    MessageBoxIcon.Question);

                if (result == DialogResult.Cancel)
                {
                    return false;
                }

                if (result == DialogResult.Yes && !editor.TrySave())
                {
                    return false;
                }
            }

            return true;
        }

        // ------------------------------------------------------------------ Menü

        private void BuildRecentMenu()
        {
            miRecent.DropDownItems.Clear();

            if (_settings.Recent.Count == 0)
            {
                var emptyItem = new ToolStripMenuItem("(keine Einträge)") { Enabled = false };
                miRecent.DropDownItems.Add(emptyItem);
                return;
            }

            foreach (string path in _settings.Recent)
            {
                string capturedPath = path;
                var item = new ToolStripMenuItem(path);
                item.Click += delegate { OpenProject(capturedPath); };
                miRecent.DropDownItems.Add(item);
            }
        }

        private void ShowAbout()
        {
            string projectInfo = _project == null
                ? "Kein Projekt geöffnet."
                : "Projekt: " + _project.Name + Environment.NewLine + _project.RootPath;

            MessageBox.Show(
                this,
                "PBCodeTool " + Application.ProductVersion + "\n\nWerkzeug zur Analyse von PowerBuilder-Quellcode.\n\n" +
                projectInfo + "\n\n" +
                "Docking: DockPanelSuite\nEditor: FastColoredTextBox",
                "Über PBCodeTool",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void ShowError(string message, Exception exception)
        {
            MessageBox.Show(
                this,
                message + "\n\n" + exception.Message,
                AppTitle,
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        // ------------------------------------------------------- Drag & Drop

        private void EnableFileDrop(Control control)
        {
            control.AllowDrop = true;
            control.DragEnter += FileDragEnter;
            control.DragDrop += FileDragDrop;
        }

        private void FileDragEnter(object sender, DragEventArgs e)
        {
            e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        }

        private void FileDragDrop(object sender, DragEventArgs e)
        {
            var paths = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (paths == null || paths.Length == 0)
            {
                return;
            }

            string path = paths[0];

            if (Directory.Exists(path) || PbProject.IsProjectEntryFile(path))
            {
                OpenProject(path);
            }
            else if (File.Exists(path) && PbSourceKinds.IsSourceFile(path))
            {
                OpenSingleFile(path);
            }
        }

        private void MainFormFormClosing(object sender, FormClosingEventArgs e)
        {
            if (!_isClosing)
            {
                if (!ConfirmSaveChanges())
                {
                    e.Cancel = true;
                    return;
                }

                _isClosing = true;
            }

            _settings.Save();
        }
    }
}

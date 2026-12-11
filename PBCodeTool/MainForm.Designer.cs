namespace PBCodeTool
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;

        private System.Windows.Forms.MenuStrip menuStrip;
        private System.Windows.Forms.ToolStripMenuItem menuFile;
        private System.Windows.Forms.ToolStripMenuItem miOpenFolder;
        private System.Windows.Forms.ToolStripMenuItem miOpenProjectFile;
        private System.Windows.Forms.ToolStripMenuItem miOpenSingleFile;
        private System.Windows.Forms.ToolStripMenuItem miSave;
        private System.Windows.Forms.ToolStripMenuItem miSaveAll;
        private System.Windows.Forms.ToolStripMenuItem miRecent;
        private System.Windows.Forms.ToolStripMenuItem miExit;
        private System.Windows.Forms.ToolStripMenuItem menuView;
        private System.Windows.Forms.ToolStripMenuItem miShowExplorer;
        private System.Windows.Forms.ToolStripMenuItem miResetLayout;
        private System.Windows.Forms.ToolStripMenuItem menuTools;
        private System.Windows.Forms.ToolStripMenuItem miFind;
        private System.Windows.Forms.ToolStripMenuItem miReplace;
        private System.Windows.Forms.ToolStripMenuItem miGoto;
        private System.Windows.Forms.ToolStripMenuItem miMarker;
        private System.Windows.Forms.ToolStripMenuItem miToggleMarker;
        private System.Windows.Forms.ToolStripMenuItem miNextMarker;
        private System.Windows.Forms.ToolStripMenuItem miPrevMarker;
        private System.Windows.Forms.ToolStripMenuItem miClearMarkers;
        private System.Windows.Forms.ToolStripMenuItem menuHelp;
        private System.Windows.Forms.ToolStripMenuItem miAbout;

        private WeifenLuo.WinFormsUI.Docking.DockPanel dockPanel;

        private System.Windows.Forms.StatusStrip statusStrip;
        private System.Windows.Forms.ToolStripStatusLabel statusLabelProject;
        private System.Windows.Forms.ToolStripStatusLabel statusLabelInfo;
        private System.Windows.Forms.ToolStripStatusLabel statusLabelCaret;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }

            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.menuStrip = new System.Windows.Forms.MenuStrip();
            this.menuFile = new System.Windows.Forms.ToolStripMenuItem();
            this.miOpenFolder = new System.Windows.Forms.ToolStripMenuItem();
            this.miOpenProjectFile = new System.Windows.Forms.ToolStripMenuItem();
            this.miOpenSingleFile = new System.Windows.Forms.ToolStripMenuItem();
            this.miSave = new System.Windows.Forms.ToolStripMenuItem();
            this.miSaveAll = new System.Windows.Forms.ToolStripMenuItem();
            this.miRecent = new System.Windows.Forms.ToolStripMenuItem();
            this.miExit = new System.Windows.Forms.ToolStripMenuItem();
            this.menuView = new System.Windows.Forms.ToolStripMenuItem();
            this.miShowExplorer = new System.Windows.Forms.ToolStripMenuItem();
            this.miResetLayout = new System.Windows.Forms.ToolStripMenuItem();
            this.menuTools = new System.Windows.Forms.ToolStripMenuItem();
            this.miFind = new System.Windows.Forms.ToolStripMenuItem();
            this.miReplace = new System.Windows.Forms.ToolStripMenuItem();
            this.miGoto = new System.Windows.Forms.ToolStripMenuItem();
            this.miMarker = new System.Windows.Forms.ToolStripMenuItem();
            this.miToggleMarker = new System.Windows.Forms.ToolStripMenuItem();
            this.miNextMarker = new System.Windows.Forms.ToolStripMenuItem();
            this.miPrevMarker = new System.Windows.Forms.ToolStripMenuItem();
            this.miClearMarkers = new System.Windows.Forms.ToolStripMenuItem();
            this.menuHelp = new System.Windows.Forms.ToolStripMenuItem();
            this.miAbout = new System.Windows.Forms.ToolStripMenuItem();
            this.dockPanel = new WeifenLuo.WinFormsUI.Docking.DockPanel();
            this.statusStrip = new System.Windows.Forms.StatusStrip();
            this.statusLabelProject = new System.Windows.Forms.ToolStripStatusLabel();
            this.statusLabelInfo = new System.Windows.Forms.ToolStripStatusLabel();
            this.statusLabelCaret = new System.Windows.Forms.ToolStripStatusLabel();
            this.menuStrip.SuspendLayout();
            this.statusStrip.SuspendLayout();
            this.SuspendLayout();
            // 
            // menuStrip
            // 
            this.menuStrip.BackColor = System.Drawing.Color.FromArgb(245, 246, 247);
            this.menuStrip.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.menuStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.menuFile,
            this.menuView,
            this.menuTools,
            this.menuHelp});
            this.menuStrip.Location = new System.Drawing.Point(0, 0);
            this.menuStrip.Name = "menuStrip";
            this.menuStrip.Padding = new System.Windows.Forms.Padding(6, 2, 0, 2);
            this.menuStrip.RenderMode = System.Windows.Forms.ToolStripRenderMode.Professional;
            this.menuStrip.Renderer = new PBCodeTool.UI.VsMenuRenderer();
            this.menuStrip.Size = new System.Drawing.Size(1200, 26);
            this.menuStrip.TabIndex = 0;
            // 
            // menuFile
            // 
            this.menuFile.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.miOpenFolder,
            this.miOpenProjectFile,
            this.miOpenSingleFile,
            new System.Windows.Forms.ToolStripSeparator(),
            this.miSave,
            this.miSaveAll,
            new System.Windows.Forms.ToolStripSeparator(),
            this.miRecent,
            new System.Windows.Forms.ToolStripSeparator(),
            this.miExit});
            this.menuFile.Name = "menuFile";
            this.menuFile.Size = new System.Drawing.Size(46, 22);
            this.menuFile.Text = "&Datei";
            // 
            // miOpenFolder
            // 
            this.miOpenFolder.Name = "miOpenFolder";
            this.miOpenFolder.ShortcutKeys = ((System.Windows.Forms.Keys)((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.O)));
            this.miOpenFolder.Size = new System.Drawing.Size(282, 22);
            this.miOpenFolder.Text = "Projektordner öffnen...";
            // 
            // miOpenProjectFile
            // 
            this.miOpenProjectFile.Name = "miOpenProjectFile";
            this.miOpenProjectFile.ShortcutKeys = ((System.Windows.Forms.Keys)(((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift) 
            | System.Windows.Forms.Keys.O)));
            this.miOpenProjectFile.Size = new System.Drawing.Size(282, 22);
            this.miOpenProjectFile.Text = "Projektdatei öffnen (.pbsln/.pbproj)...";
            // 
            // miOpenSingleFile
            // 
            this.miOpenSingleFile.Name = "miOpenSingleFile";
            this.miOpenSingleFile.Size = new System.Drawing.Size(282, 22);
            this.miOpenSingleFile.Text = "Einzelne Quelldatei öffnen...";
            // 
            // miSave
            // 
            this.miSave.Name = "miSave";
            this.miSave.ShortcutKeys = ((System.Windows.Forms.Keys)((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.S)));
            this.miSave.Size = new System.Drawing.Size(282, 22);
            this.miSave.Text = "Speichern";
            // 
            // miSaveAll
            // 
            this.miSaveAll.Name = "miSaveAll";
            this.miSaveAll.ShortcutKeys = ((System.Windows.Forms.Keys)(((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift) 
            | System.Windows.Forms.Keys.S)));
            this.miSaveAll.Size = new System.Drawing.Size(282, 22);
            this.miSaveAll.Text = "Alle speichern";
            // 
            // miRecent
            // 
            this.miRecent.Name = "miRecent";
            this.miRecent.Size = new System.Drawing.Size(282, 22);
            this.miRecent.Text = "Zuletzt geöffnet";
            // 
            // miExit
            // 
            this.miExit.Name = "miExit";
            this.miExit.Size = new System.Drawing.Size(282, 22);
            this.miExit.Text = "Beenden";
            // 
            // menuView
            // 
            this.menuView.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.miShowExplorer,
            new System.Windows.Forms.ToolStripSeparator(),
            this.miResetLayout});
            this.menuView.Name = "menuView";
            this.menuView.Size = new System.Drawing.Size(57, 22);
            this.menuView.Text = "&Ansicht";
            // 
            // miShowExplorer
            // 
            this.miShowExplorer.Name = "miShowExplorer";
            this.miShowExplorer.ShortcutKeys = System.Windows.Forms.Keys.F4;
            this.miShowExplorer.Size = new System.Drawing.Size(245, 22);
            this.miShowExplorer.Text = "Source Explorer";
            // 
            // miResetLayout
            // 
            this.miResetLayout.Name = "miResetLayout";
            this.miResetLayout.Size = new System.Drawing.Size(245, 22);
            this.miResetLayout.Text = "Fensterlayout zurücksetzen";
            // 
            // menuTools
            // 
            this.menuTools.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.miFind,
            this.miReplace,
            this.miGoto,
            new System.Windows.Forms.ToolStripSeparator(),
            this.miMarker});
            this.menuTools.Name = "menuTools";
            this.menuTools.Size = new System.Drawing.Size(51, 22);
            this.menuTools.Text = "&Extras";
            // 
            // miMarker
            // 
            this.miMarker.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.miToggleMarker,
            this.miNextMarker,
            this.miPrevMarker,
            new System.Windows.Forms.ToolStripSeparator(),
            this.miClearMarkers});
            this.miMarker.Name = "miMarker";
            this.miMarker.Size = new System.Drawing.Size(211, 22);
            this.miMarker.Text = "Marker";
            // 
            // miToggleMarker
            // 
            this.miToggleMarker.Name = "miToggleMarker";
            this.miToggleMarker.ShortcutKeys = ((System.Windows.Forms.Keys)((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.F2)));
            this.miToggleMarker.Size = new System.Drawing.Size(220, 22);
            this.miToggleMarker.Text = "Marker setzen/entfernen";
            // 
            // miNextMarker
            // 
            this.miNextMarker.Name = "miNextMarker";
            this.miNextMarker.ShortcutKeys = System.Windows.Forms.Keys.F2;
            this.miNextMarker.Size = new System.Drawing.Size(220, 22);
            this.miNextMarker.Text = "Nächster Marker";
            // 
            // miPrevMarker
            // 
            this.miPrevMarker.Name = "miPrevMarker";
            this.miPrevMarker.ShortcutKeys = ((System.Windows.Forms.Keys)((System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.F2)));
            this.miPrevMarker.Size = new System.Drawing.Size(220, 22);
            this.miPrevMarker.Text = "Vorheriger Marker";
            // 
            // miClearMarkers
            // 
            this.miClearMarkers.Name = "miClearMarkers";
            this.miClearMarkers.ShortcutKeys = ((System.Windows.Forms.Keys)(((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift) 
            | System.Windows.Forms.Keys.F2)));
            this.miClearMarkers.Size = new System.Drawing.Size(220, 22);
            this.miClearMarkers.Text = "Alle Marker entfernen";
            // 
            // miFind
            // 
            this.miFind.Name = "miFind";
            this.miFind.ShortcutKeys = ((System.Windows.Forms.Keys)((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.F)));
            this.miFind.Size = new System.Drawing.Size(211, 22);
            this.miFind.Text = "Suchen...";
            // 
            // miReplace
            // 
            this.miReplace.Name = "miReplace";
            this.miReplace.ShortcutKeys = ((System.Windows.Forms.Keys)((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.H)));
            this.miReplace.Size = new System.Drawing.Size(211, 22);
            this.miReplace.Text = "Ersetzen...";
            // 
            // miGoto
            // 
            this.miGoto.Name = "miGoto";
            this.miGoto.ShortcutKeys = ((System.Windows.Forms.Keys)((System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.G)));
            this.miGoto.Size = new System.Drawing.Size(211, 22);
            this.miGoto.Text = "Gehe zu Zeile...";
            // 
            // menuHelp
            // 
            this.menuHelp.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.miAbout});
            this.menuHelp.Name = "menuHelp";
            this.menuHelp.Size = new System.Drawing.Size(44, 22);
            this.menuHelp.Text = "&Hilfe";
            // 
            // miAbout
            // 
            this.miAbout.Name = "miAbout";
            this.miAbout.Size = new System.Drawing.Size(173, 22);
            this.miAbout.Text = "Über PBCodeTool...";
            // 
            // dockPanel
            // 
            this.dockPanel.BackColor = System.Drawing.Color.FromArgb(245, 246, 247);
            this.dockPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dockPanel.Location = new System.Drawing.Point(0, 26);
            this.dockPanel.Name = "dockPanel";
            this.dockPanel.Size = new System.Drawing.Size(1200, 672);
            this.dockPanel.TabIndex = 1;
            // 
            // statusStrip
            // 
            this.statusStrip.BackColor = System.Drawing.Color.FromArgb(245, 246, 247);
            this.statusStrip.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.statusLabelProject,
            this.statusLabelInfo,
            this.statusLabelCaret});
            this.statusStrip.Location = new System.Drawing.Point(0, 698);
            this.statusStrip.Name = "statusStrip";
            this.statusStrip.RenderMode = System.Windows.Forms.ToolStripRenderMode.Professional;
            this.statusStrip.Renderer = new PBCodeTool.UI.VsMenuRenderer();
            this.statusStrip.Size = new System.Drawing.Size(1200, 22);
            this.statusStrip.TabIndex = 2;
            // 
            // statusLabelProject
            // 
            this.statusLabelProject.Name = "statusLabelProject";
            this.statusLabelProject.Size = new System.Drawing.Size(141, 17);
            this.statusLabelProject.Text = "Kein Projekt geöffnet";
            // 
            // statusLabelInfo
            // 
            this.statusLabelInfo.Name = "statusLabelInfo";
            this.statusLabelInfo.Size = new System.Drawing.Size(0, 17);
            this.statusLabelInfo.Spring = true;
            this.statusLabelInfo.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // statusLabelCaret
            // 
            this.statusLabelCaret.Alignment = System.Windows.Forms.ToolStripItemAlignment.Right;
            this.statusLabelCaret.Name = "statusLabelCaret";
            this.statusLabelCaret.Size = new System.Drawing.Size(90, 17);
            this.statusLabelCaret.Text = "Zeile -, Spalte -";
            // 
            // MainForm
            // 
            this.AllowDrop = true;
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.ClientSize = new System.Drawing.Size(1200, 720);
            this.Controls.Add(this.dockPanel);
            this.Controls.Add(this.statusStrip);
            this.Controls.Add(this.menuStrip);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.MainMenuStrip = this.menuStrip;
            this.MinimumSize = new System.Drawing.Size(800, 500);
            this.Name = "MainForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "PBCodeTool";
            this.menuStrip.ResumeLayout(false);
            this.menuStrip.PerformLayout();
            this.statusStrip.ResumeLayout(false);
            this.statusStrip.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}

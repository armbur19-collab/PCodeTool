using System;
using System.Collections.Generic;
using System.IO;

namespace PBCodeTool
{
    /// <summary>
    /// Sehr einfache, dateibasierte Anwendungseinstellungen (zuletzt geöffnete Projekte).
    /// </summary>
    internal sealed class AppSettings
    {
        private const int MaxRecentEntries = 10;

        private readonly List<string> _recent = new List<string>();

        private static string FilePath
        {
            get
            {
                string folder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "PBCodeTool");
                return Path.Combine(folder, "settings.txt");
            }
        }

        public IList<string> Recent
        {
            get { return _recent; }
        }

        public string LastProject
        {
            get { return _recent.Count > 0 ? _recent[0] : null; }
        }

        public void Load()
        {
            try
            {
                if (!File.Exists(FilePath))
                {
                    return;
                }

                foreach (string rawLine in File.ReadAllLines(FilePath))
                {
                    string line = rawLine.Trim();
                    if (line.Length > 0 && !_recent.Exists(p => string.Equals(p, line, StringComparison.OrdinalIgnoreCase)))
                    {
                        _recent.Add(line);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Einstellungen konnten nicht geladen werden: " + ex.Message);
            }
        }

        public void Save()
        {
            try
            {
                string directory = Path.GetDirectoryName(FilePath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllLines(FilePath, _recent.ToArray());
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Einstellungen konnten nicht gespeichert werden: " + ex.Message);
            }
        }

        public void AddRecent(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return;
            }

            _recent.RemoveAll(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase));
            _recent.Insert(0, path);

            while (_recent.Count > MaxRecentEntries)
            {
                _recent.RemoveAt(_recent.Count - 1);
            }
        }
    }
}

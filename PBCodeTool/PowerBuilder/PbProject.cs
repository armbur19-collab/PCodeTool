using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace PBCodeTool.PowerBuilder
{
    /// <summary>
    /// Ein geöffnetes PowerBuilder-Projekt bzw. ein Ordner mit exportierten Quellen.
    /// Unterstützt:
    ///  - Verzeichnisse (z.B. "pbls" oder ein Ordner mit exportierten .sr*-Dateien)
    ///  - Solution-Dateien (.pbsln)
    ///  - Projektdateien (.pbproj)
    ///  - ältere Projektdateien (.pbt/.pbw) - Auswertung erfolgt über das Verzeichnis
    /// </summary>
    public sealed class PbProject
    {
        private static readonly string[] ProjectEntryExtensions = { ".pbsln", ".pbproj", ".pbt", ".pbw" };

        private static readonly HashSet<string> IgnoredDirectories = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "bin",
            "obj",
            "packages",
            "node_modules",
            "deployment"
        };

        private PbProject()
        {
            Libraries = new List<string>();
            Files = new List<PbSourceFile>();
            Name = string.Empty;
            RootPath = string.Empty;
        }

        /// <summary>Wurzelverzeichnis, das gescannt wurde.</summary>
        public string RootPath { get; private set; }

        /// <summary>Anzeigename des Projekts.</summary>
        public string Name { get; private set; }

        /// <summary>Die Datei bzw. das Verzeichnis, über das das Projekt geöffnet wurde.</summary>
        public string EntryPath { get; private set; }

        /// <summary>Application-Name aus der .pbproj (falls vorhanden).</summary>
        public string ApplicationName { get; private set; }

        /// <summary>In der .pbproj deklarierte Bibliotheken (relative Pfade).</summary>
        public IList<string> Libraries { get; private set; }

        /// <summary>Alle gefundenen Quelldateien.</summary>
        public IList<PbSourceFile> Files { get; private set; }

        public int LibraryCount
        {
            get { return Files.Select(f => f.LibraryName).Where(n => !string.IsNullOrEmpty(n)).Distinct(StringComparer.OrdinalIgnoreCase).Count(); }
        }

        public static bool IsProjectEntryFile(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return false;
            }

            string extension = Path.GetExtension(path) ?? string.Empty;
            return ProjectEntryExtensions.Any(e => string.Equals(e, extension, StringComparison.OrdinalIgnoreCase));
        }

        public static PbProject Open(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("Es wurde kein Pfad angegeben.", "path");
            }

            path = Path.GetFullPath(path);
            var project = new PbProject();

            if (Directory.Exists(path))
            {
                project.RootPath = path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                project.EntryPath = project.RootPath;
                project.Name = new DirectoryInfo(project.RootPath).Name;
            }
            else if (File.Exists(path))
            {
                project.EntryPath = path;
                project.RootPath = Path.GetDirectoryName(path) ?? string.Empty;
                project.Name = Path.GetFileNameWithoutExtension(path);

                string extension = (Path.GetExtension(path) ?? string.Empty).ToLowerInvariant();
                switch (extension)
                {
                    case ".pbsln":
                        ReadSolution(project, path);
                        break;
                    case ".pbproj":
                        ReadProjectFile(project, path);
                        break;
                }
            }
            else
            {
                throw new FileNotFoundException("Der Pfad wurde nicht gefunden.", path);
            }

            if (string.IsNullOrEmpty(project.Name))
            {
                project.Name = "PowerBuilder-Projekt";
            }

            foreach (PbSourceFile file in ScanSourceFiles(project.RootPath))
            {
                project.Files.Add(file);
            }

            return project;
        }

        private static void ReadSolution(PbProject project, string solutionPath)
        {
            try
            {
                XDocument document = XDocument.Load(solutionPath);
                if (document.Root == null)
                {
                    return;
                }

                XElement projectsElement = document.Root.Elements().FirstOrDefault(e => e.Name.LocalName == "Projects");
                string defaultPath = projectsElement != null ? (string)projectsElement.Attribute("Default") : null;

                List<string> projectPaths = document.Root
                    .Descendants()
                    .Where(e => e.Name.LocalName == "Project")
                    .Select(e => (string)e.Attribute("Path"))
                    .Where(p => !string.IsNullOrEmpty(p))
                    .ToList();

                string chosen = defaultPath;
                if (string.IsNullOrEmpty(chosen) || !projectPaths.Any(p => string.Equals(p, defaultPath, StringComparison.OrdinalIgnoreCase)))
                {
                    chosen = projectPaths.FirstOrDefault();
                }

                if (string.IsNullOrEmpty(chosen))
                {
                    return;
                }

                string projectFile = Path.Combine(Path.GetDirectoryName(solutionPath) ?? string.Empty, chosen);
                if (File.Exists(projectFile))
                {
                    string projectDirectory = Path.GetDirectoryName(projectFile);
                    if (!string.IsNullOrEmpty(projectDirectory) && Directory.Exists(projectDirectory))
                    {
                        project.RootPath = projectDirectory;
                    }

                    ReadProjectFile(project, projectFile);
                    string applicationName = project.ApplicationName;
                    project.Name = Path.GetFileNameWithoutExtension(solutionPath);
                    project.ApplicationName = applicationName;
                }
            }
            catch (Exception ex) when (ex is IOException || ex is System.Xml.XmlException || ex is UnauthorizedAccessException)
            {
                // Solution-Datei ist optional - der Ordner wird trotzdem gescannt.
            }
        }

        private static void ReadProjectFile(PbProject project, string projectPath)
        {
            try
            {
                XDocument document = XDocument.Load(projectPath);
                if (document.Root == null)
                {
                    return;
                }

                foreach (XElement library in document.Root.Descendants().Where(e => e.Name.LocalName == "Library"))
                {
                    var pathAttribute = library.Attribute("Path");
                    if (pathAttribute != null && !string.IsNullOrEmpty(pathAttribute.Value))
                    {
                        project.Libraries.Add(pathAttribute.Value);
                    }
                }

                XElement application = document.Root.Descendants().FirstOrDefault(e => e.Name.LocalName == "Application");
                if (application != null)
                {
                    string name = (string)application.Attribute("Name");
                    if (!string.IsNullOrEmpty(name))
                    {
                        project.ApplicationName = name;
                        project.Name = name;
                    }
                }
            }
            catch (Exception ex) when (ex is IOException || ex is System.Xml.XmlException || ex is UnauthorizedAccessException)
            {
                // Projektdatei nicht lesbar - der Ordner wird trotzdem gescannt.
            }
        }

        private static IEnumerable<PbSourceFile> ScanSourceFiles(string rootPath)
        {
            var result = new List<PbSourceFile>();
            if (string.IsNullOrEmpty(rootPath) || !Directory.Exists(rootPath))
            {
                return result;
            }

            var pending = new Stack<string>();
            pending.Push(rootPath);

            while (pending.Count > 0)
            {
                string directory = pending.Pop();

                try
                {
                    var directoryInfo = new DirectoryInfo(directory);
                    foreach (FileInfo file in directoryInfo.EnumerateFiles())
                    {
                        if (PbSourceKinds.IsSourceFile(file.Name))
                        {
                            result.Add(new PbSourceFile(file, rootPath));
                        }
                    }
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    continue;
                }

                try
                {
                    foreach (string subDirectory in Directory.EnumerateDirectories(directory))
                    {
                        string name = Path.GetFileName(subDirectory);
                        if (name.StartsWith(".", StringComparison.Ordinal) || IgnoredDirectories.Contains(name))
                        {
                            continue;
                        }

                        try
                        {
                            var info = new DirectoryInfo(subDirectory);
                            if ((info.Attributes & FileAttributes.ReparsePoint) == FileAttributes.ReparsePoint)
                            {
                                continue;
                            }
                        }
                        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                        {
                            continue;
                        }

                        pending.Push(subDirectory);
                    }
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    continue;
                }
            }

            result.Sort((left, right) => string.Compare(left.RelativePath, right.RelativePath, StringComparison.OrdinalIgnoreCase));
            return result;
        }
    }
}

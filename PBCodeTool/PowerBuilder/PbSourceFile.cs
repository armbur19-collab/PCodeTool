using System;
using System.IO;

namespace PBCodeTool.PowerBuilder
{
    /// <summary>
    /// Eine einzelne PowerBuilder-Quelldatei innerhalb eines Projekts.
    /// </summary>
    public sealed class PbSourceFile
    {
        public PbSourceFile(string fullPath, string rootPath)
            : this(new FileInfo(fullPath), rootPath)
        {
        }

        public PbSourceFile(FileInfo fileInfo, string rootPath)
        {
            FullPath = fileInfo.FullName;
            FileName = fileInfo.Name;
            ObjectName = Path.GetFileNameWithoutExtension(FullPath);
            Kind = PbSourceKinds.FromPath(FullPath);

            if (!string.IsNullOrEmpty(rootPath) && FullPath.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase))
            {
                RelativePath = FullPath.Substring(rootPath.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            }
            else
            {
                RelativePath = FileName;
            }

            LibraryName = FindLibraryName(RelativePath);

            try
            {
                Size = fileInfo.Length;
                Modified = fileInfo.LastWriteTime;
            }
            catch (IOException)
            {
                Size = 0;
                Modified = DateTime.MinValue;
            }
        }

        /// <summary>Absoluter Pfad der Datei.</summary>
        public string FullPath { get; private set; }

        /// <summary>Pfad relativ zum Projektwurzelverzeichnis (mit "\" als Trenner).</summary>
        public string RelativePath { get; private set; }

        public string FileName { get; private set; }

        /// <summary>Objektname ohne Dateiendung, z.B. "w_abgang".</summary>
        public string ObjectName { get; private set; }

        public PbSourceKind Kind { get; private set; }

        /// <summary>Name der PBL-Bibliothek (Verzeichnis mit Endung .pbl) oder leer.</summary>
        public string LibraryName { get; private set; }

        public long Size { get; set; }

        public DateTime Modified { get; set; }

        public string DirectoryPath
        {
            get { return Path.GetDirectoryName(RelativePath) ?? string.Empty; }
        }

        private static string FindLibraryName(string relativePath)
        {
            string[] segments = relativePath.Split(new[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = segments.Length - 2; i >= 0; i--)
            {
                if (segments[i].EndsWith(".pbl", StringComparison.OrdinalIgnoreCase))
                {
                    return segments[i];
                }
            }

            return string.Empty;
        }

        public override string ToString()
        {
            return FileName;
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;

namespace PBCodeTool.PowerBuilder
{
    /// <summary>
    /// Art einer PowerBuilder-Quelldatei, abgeleitet aus der Dateiendung.
    /// </summary>
    public enum PbSourceKind
    {
        Application = 0,
        Window = 1,
        UserObject = 2,
        Function = 3,
        Structure = 4,
        Menu = 5,
        DataWindow = 6,
        Query = 7,
        Pipeline = 8,
        Project = 9,
        Other = 10
    }

    public static class PbSourceKinds
    {
        private static readonly Dictionary<string, PbSourceKind> ExtensionMap =
            new Dictionary<string, PbSourceKind>(StringComparer.OrdinalIgnoreCase)
            {
                { ".sra", PbSourceKind.Application },
                { ".srw", PbSourceKind.Window },
                { ".sru", PbSourceKind.UserObject },
                { ".srf", PbSourceKind.Function },
                { ".srs", PbSourceKind.Structure },
                { ".srm", PbSourceKind.Menu },
                { ".srd", PbSourceKind.DataWindow },
                { ".srq", PbSourceKind.Query },
                { ".srp", PbSourceKind.Pipeline },
                { ".srj", PbSourceKind.Project },
                { ".sry", PbSourceKind.Other }
            };

        public static PbSourceKind FromPath(string path)
        {
            PbSourceKind kind;
            string extension = Path.GetExtension(path) ?? string.Empty;
            return ExtensionMap.TryGetValue(extension, out kind) ? kind : PbSourceKind.Other;
        }

        public static bool IsSourceFile(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return false;
            }

            return ExtensionMap.ContainsKey(Path.GetExtension(path) ?? string.Empty);
        }

        /// <summary>Anzeigename (Einzahl) für eine Objektart.</summary>
        public static string NameOf(PbSourceKind kind)
        {
            switch (kind)
            {
                case PbSourceKind.Application: return "Anwendung";
                case PbSourceKind.Window: return "Fenster";
                case PbSourceKind.UserObject: return "User Object";
                case PbSourceKind.Function: return "Funktion";
                case PbSourceKind.Structure: return "Struktur";
                case PbSourceKind.Menu: return "Menü";
                case PbSourceKind.DataWindow: return "DataWindow";
                case PbSourceKind.Query: return "Query";
                case PbSourceKind.Pipeline: return "Pipeline";
                case PbSourceKind.Project: return "Projektobjekt";
                default: return "Sonstige";
            }
        }

        /// <summary>Kurzes Kürzel, das im Explorer-Icon angezeigt wird.</summary>
        public static string GlyphOf(PbSourceKind kind)
        {
            switch (kind)
            {
                case PbSourceKind.Application: return "A";
                case PbSourceKind.Window: return "W";
                case PbSourceKind.UserObject: return "U";
                case PbSourceKind.Function: return "F";
                case PbSourceKind.Structure: return "S";
                case PbSourceKind.Menu: return "M";
                case PbSourceKind.DataWindow: return "D";
                case PbSourceKind.Query: return "Q";
                case PbSourceKind.Pipeline: return "P";
                case PbSourceKind.Project: return "J";
                default: return "?";
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace PBCodeTool.PowerBuilder
{
    public enum PbMemberKind
    {
        Function = 0,
        Subroutine = 1,
        Event = 2,
        ControlEvent = 3
    }

    /// <summary>
    /// Eine Funktion, Subroutine oder ein Event, wie sie in einer PB-Quelldatei definiert sind.
    /// </summary>
    public sealed class PbMember
    {
        public string Name { get; set; }

        /// <summary>Kontroll-/Objektname bei Control-Events (z.B. "dw_1" bei "on dw_1.clicked").</summary>
        public string Owner { get; set; }

        public PbMemberKind Kind { get; set; }

        /// <summary>Zeilennummer (1-basiert) der Definition.</summary>
        public int Line { get; set; }

        public string Signature { get; set; }

        /// <summary>True, wenn der Eintrag aus einem forward/prototypes-Block stammt.</summary>
        public bool IsPrototype { get; set; }

        public string FullName
        {
            get { return string.IsNullOrEmpty(Owner) ? Name : Owner + "." + Name; }
        }

        public string KindLabel
        {
            get
            {
                switch (Kind)
                {
                    case PbMemberKind.Subroutine: return "Subroutine";
                    case PbMemberKind.Event: return "Event";
                    case PbMemberKind.ControlEvent: return "Kontrollevent";
                    default: return "Funktion";
                }
            }
        }

        public string DisplayText
        {
            get
            {
                return string.Format(
                    "{0}   \u00b7   {1}, Zeile {2}{3}",
                    FullName,
                    KindLabel,
                    Line,
                    IsPrototype ? " (Prototyp)" : string.Empty);
            }
        }

        public override string ToString()
        {
            return DisplayText;
        }
    }

    /// <summary>Eine im Objekt deklarierte Kontrolle (nur Name/Basistyp, für spätere Objekt-Explorer).</summary>
    public sealed class PbControl
    {
        public string Name { get; set; }
        public string BaseType { get; set; }
        public string Owner { get; set; }
        public int Line { get; set; }
    }

    /// <summary>Analyseergebnis einer einzelnen Quelldatei.</summary>
    public sealed class PbDocument
    {
        public PbDocument()
        {
            Members = new List<PbMember>();
            Controls = new List<PbControl>();
        }

        public string ObjectName { get; set; }

        public string InheritedFrom { get; set; }

        public IList<PbMember> Members { get; private set; }

        public IList<PbControl> Controls { get; private set; }

        public static PbDocument Parse(string text)
        {
            return PbParser.Parse(text);
        }

        /// <summary>Liefert das Member, in dessen Bereich die Zeile liegt (nächstes davor).</summary>
        public PbMember FindMemberAtLine(int line)
        {
            PbMember result = null;
            foreach (PbMember member in Members)
            {
                if (member.Line <= line)
                {
                    result = member;
                }
                else
                {
                    break;
                }
            }

            return result;
        }
    }

    /// <summary>
    /// Zeilenbasierter Parser für exportierten PowerBuilder-Quellcode.
    /// Erkennt Funktions-, Subroutinen- und Event-Definitionen inklusive Zeilennummer.
    /// </summary>
    public static class PbParser
    {
        private static readonly Regex FunctionPattern = new Regex(
            @"^(?:(?:global|public|private|protected|local)\s+)?function\s+(?:([A-Za-z_][A-Za-z0-9_]*(?:\s*\[\s*\])?)\s+)?([A-Za-z_][A-Za-z0-9_]*)\s*\(",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex SubroutinePattern = new Regex(
            @"^(?:(?:global|public|private|protected|local)\s+)?subroutine\s+([A-Za-z_][A-Za-z0-9_]*)\s*\(",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex EventPattern = new Regex(
            @"^event\s+(?:([A-Za-z_][A-Za-z0-9_]*)\s*::\s*)?([A-Za-z_][A-Za-z0-9_]*)\s*[;(]?",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex OnPattern = new Regex(
            @"^on\s+([A-Za-z_][A-Za-z0-9_]*)\.([A-Za-z_][A-Za-z0-9_]*)\s*[;(]?",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex ControlTypePattern = new Regex(
            @"^type\s+([A-Za-z_][A-Za-z0-9_]*)\s+from\s+(\S+)\s+within\s+([A-Za-z_][A-Za-z0-9_]*)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex GlobalTypePattern = new Regex(
            @"^global\s+type\s+([A-Za-z_][A-Za-z0-9_]*)\s+from\s+(\S+)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex GlobalInstancePattern = new Regex(
            @"^global\s+([A-Za-z_][A-Za-z0-9_]*)\s+([A-Za-z_][A-Za-z0-9_]*)\s*$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static PbDocument Parse(string text)
        {
            var document = new PbDocument();
            if (string.IsNullOrEmpty(text))
            {
                return document;
            }

            var seen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            string[] lines = text.Split('\n');
            bool inForwardBlock = false;
            bool inPrototypeBlock = false;

            for (int index = 0; index < lines.Length; index++)
            {
                string line = lines[index].Trim();
                if (line.Length == 0)
                {
                    continue;
                }

                int lineNumber = index + 1;

                if (line.Equals("forward", StringComparison.OrdinalIgnoreCase))
                {
                    inForwardBlock = true;
                    continue;
                }

                if (line.Equals("end forward", StringComparison.OrdinalIgnoreCase))
                {
                    inForwardBlock = false;
                    continue;
                }

                if (line.StartsWith("forward prototypes", StringComparison.OrdinalIgnoreCase))
                {
                    inPrototypeBlock = true;
                    continue;
                }

                if (line.Equals("end prototypes", StringComparison.OrdinalIgnoreCase))
                {
                    inPrototypeBlock = false;
                    continue;
                }

                Match match = FunctionPattern.Match(line);
                if (match.Success)
                {
                    AddMember(document, seen, new PbMember
                    {
                        Name = match.Groups[2].Value,
                        Kind = PbMemberKind.Function,
                        Line = lineNumber,
                        Signature = line,
                        IsPrototype = inForwardBlock || inPrototypeBlock
                    });
                    continue;
                }

                match = SubroutinePattern.Match(line);
                if (match.Success)
                {
                    AddMember(document, seen, new PbMember
                    {
                        Name = match.Groups[1].Value,
                        Kind = PbMemberKind.Subroutine,
                        Line = lineNumber,
                        Signature = line,
                        IsPrototype = inForwardBlock || inPrototypeBlock
                    });
                    continue;
                }

                match = EventPattern.Match(line);
                if (match.Success)
                {
                    string owner = match.Groups[1].Success ? match.Groups[1].Value : null;
                    AddMember(document, seen, new PbMember
                    {
                        Name = match.Groups[2].Value,
                        Owner = owner,
                        Kind = owner == null ? PbMemberKind.Event : PbMemberKind.ControlEvent,
                        Line = lineNumber,
                        Signature = line,
                        IsPrototype = inForwardBlock || inPrototypeBlock
                    });
                    continue;
                }

                match = OnPattern.Match(line);
                if (match.Success)
                {
                    AddMember(document, seen, new PbMember
                    {
                        Name = match.Groups[2].Value,
                        Owner = match.Groups[1].Value,
                        Kind = PbMemberKind.ControlEvent,
                        Line = lineNumber,
                        Signature = line,
                        IsPrototype = inForwardBlock || inPrototypeBlock
                    });
                    continue;
                }

                match = GlobalTypePattern.Match(line);
                if (match.Success)
                {
                    if (string.IsNullOrEmpty(document.ObjectName))
                    {
                        document.ObjectName = match.Groups[1].Value;
                        document.InheritedFrom = StripQualifier(match.Groups[2].Value);
                    }

                    continue;
                }

                match = GlobalInstancePattern.Match(line);
                if (match.Success)
                {
                    if (string.IsNullOrEmpty(document.ObjectName))
                    {
                        document.ObjectName = match.Groups[2].Value;
                    }

                    continue;
                }

                match = ControlTypePattern.Match(line);
                if (match.Success)
                {
                    document.Controls.Add(new PbControl
                    {
                        Name = match.Groups[1].Value,
                        BaseType = StripQualifier(match.Groups[2].Value),
                        Owner = match.Groups[3].Value,
                        Line = lineNumber
                    });
                }
            }

            return document;
        }

        private static void AddMember(PbDocument document, Dictionary<string, int> seen, PbMember member)
        {
            if (string.IsNullOrEmpty(member.Name))
            {
                return;
            }

            int existingIndex;
            if (seen.TryGetValue(member.FullName, out existingIndex))
            {
                // Prototyp durch die echte Implementierung ersetzen.
                if (document.Members[existingIndex].IsPrototype && !member.IsPrototype)
                {
                    document.Members[existingIndex] = member;
                }

                return;
            }

            seen[member.FullName] = document.Members.Count;
            document.Members.Add(member);
        }

        private static string StripQualifier(string typeName)
        {
            if (string.IsNullOrEmpty(typeName))
            {
                return typeName;
            }

            int backtick = typeName.IndexOf('`');
            return backtick > 0 ? typeName.Substring(0, backtick) : typeName;
        }
    }
}

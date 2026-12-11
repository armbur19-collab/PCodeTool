using System.Drawing;
using System.Text.RegularExpressions;
using FastColoredTextBoxNS;

namespace PBCodeTool.UI
{
    /// <summary>
    /// Syntaxhervorhebung für PowerBuilder-Skripte (und DataWindow-Syntax).
    /// Farben orientieren sich am hellen Visual-Studio-Schema.
    /// </summary>
    internal sealed class PbSyntaxHighlighter : SyntaxHighlighter
    {
        private static readonly Color KeywordColor = Color.FromArgb(0x00, 0x00, 0xFF);
        private static readonly Color TypeColor = Color.FromArgb(0x2B, 0x91, 0xAF);
        private static readonly Color FunctionColor = Color.FromArgb(0x79, 0x5E, 0x26);
        private static readonly Color NumberColor = Color.FromArgb(0x09, 0x86, 0x58);
        private static readonly Color StringColor = Color.FromArgb(0xA3, 0x15, 0x15);
        private static readonly Color CommentColor = Color.FromArgb(0x00, 0x80, 0x00);

        private const string Keywords =
            "if|then|else|elseif|end|do|loop|while|until|for|to|step|next|case|choose|return|goto|call|" +
            "try|catch|finally|throw|create|destroy|halt|yield|super|parent|this|and|or|not|exists|" +
            "sqlca|sqlsa|sqlda|message|error|transaction|of|event|function|subroutine|on|forward|prototypes|type|" +
            "variables|global|public|private|protected|local|indirect|within|from|static|readonly|ref|" +
            "update|delete|insert|select|set|commit|rollback|connect|disconnect|using|into|values|declare|cur" +
            "open|cursor|fetch|close|execute|prepare|describe|print|retrieve|reset|modify|accepttext|" +
            "true|false|null|isnull";

        private const string Types =
            "any|blob|boolean|byte|char|character|date|datetime|decimal|dec|double|integer|int|long|longlong|" +
            "real|string|time|unsignedinteger|uint|unsignedlong|ulong|uo|window|userobject|menu|application|" +
            "datawindow|datastore|dynamicdescriptionarea|dynamicstagingarea|environment|graphicobject|" +
            "nonvisualobject|powerscript|structure|dragobject|transaction";

        private const string SystemFunctions =
            "messagebox|isnull|len|trim|midt|mid|left|right|upper|lower|pos|replace|string|integer|long|" +
            "dec|date|datetime|time|now|today|year|month|day|hour|minute|second|abs|ceiling|floor|mod|round|" +
            "sqrt|max|min|rgb|getrow|setrow|getcolumn|gettext|settext|getitemstring|setitem|isvalid|isnumber|" +
            "isdatetime|isdate|istime|isnullvar|trigger|post|send|setfocus|getfocus|scrolltorow|selectrow|" +
            "insertrow|deleterow|rowcount|message|beep|sleep|yield|classname|this|parentwindow|" +
            "fileopen|fileclose|fileread|filewrite|filedelete|fileexists|filerename|" +
            "run|send|setnull|settransobject|settrans|create|destroy|seteredraw|setredraw";

        private readonly TextStyle _keywordStyle;
        private readonly TextStyle _typeStyle;
        private readonly TextStyle _functionStyle;
        private readonly TextStyle _numberStyle;
        private readonly TextStyle _stringStyle;
        private readonly TextStyle _commentStyle;
        private readonly TextStyle _preprocessorStyle;

        public PbSyntaxHighlighter(FastColoredTextBox textBox)
            : base(textBox)
        {
            _keywordStyle = new TextStyle(new SolidBrush(KeywordColor), null, FontStyle.Regular);
            _typeStyle = new TextStyle(new SolidBrush(TypeColor), null, FontStyle.Regular);
            _functionStyle = new TextStyle(new SolidBrush(FunctionColor), null, FontStyle.Regular);
            _numberStyle = new TextStyle(new SolidBrush(NumberColor), null, FontStyle.Regular);
            _stringStyle = new TextStyle(new SolidBrush(StringColor), null, FontStyle.Regular);
            _commentStyle = new TextStyle(new SolidBrush(CommentColor), null, FontStyle.Regular);
            _preprocessorStyle = new TextStyle(new SolidBrush(Color.FromArgb(0x80, 0x80, 0x80)), null, FontStyle.Italic);
        }

        public override void HighlightSyntax(Language language, Range range)
        {
            ApplyHighlighting(range);
        }

        public override void HighlightSyntax(string language, Range range)
        {
            ApplyHighlighting(range);
        }

        private void ApplyHighlighting(Range range)
        {
            range.SetStyle(_keywordStyle, @"\b(" + Keywords + @")\b", RegexOptions.IgnoreCase);
            range.SetStyle(_typeStyle, @"\b(" + Types + @")\b", RegexOptions.IgnoreCase);
            range.SetStyle(_functionStyle, @"\b(" + SystemFunctions + @")\s*(?=\()", RegexOptions.IgnoreCase);
            range.SetStyle(_numberStyle, @"\b\d+(\.\d+)?\b");

            // Kommentare und Strings zuletzt, damit sie Schlüsselwörter überdecken.
            range.SetStyle(_stringStyle, @"""([^""~\n]|~.)*""");
            range.SetStyle(_commentStyle, @"//.*$", RegexOptions.Multiline);
            range.SetStyle(_preprocessorStyle, @"^\$PBExport.*$", RegexOptions.Multiline);
        }
    }
}

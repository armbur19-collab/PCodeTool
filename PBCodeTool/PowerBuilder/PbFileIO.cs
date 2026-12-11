using System;
using System.IO;
using System.Text;

namespace PBCodeTool.PowerBuilder
{
    /// <summary>
    /// Liest und schreibt PowerBuilder-Quellen mit möglichst originalgetreuer Kodierung.
    /// PowerBuilder exportiert je nach Version UTF-8 (meist mit BOM) oder ANSI (Windows-1252).
    /// </summary>
    public static class PbFileIO
    {
        private static readonly Encoding AnsiEncoding = Encoding.GetEncoding(1252);
        private static readonly Encoding Utf8Strict = new UTF8Encoding(false, true);
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        public static string ReadText(string path, out Encoding encoding)
        {
            byte[] bytes = File.ReadAllBytes(path);

            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            {
                encoding = new UTF8Encoding(true);
                return Utf8NoBom.GetString(bytes, 3, bytes.Length - 3);
            }

            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            {
                encoding = Encoding.Unicode;
                return encoding.GetString(bytes, 2, bytes.Length - 2);
            }

            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            {
                encoding = Encoding.BigEndianUnicode;
                return encoding.GetString(bytes, 2, bytes.Length - 2);
            }

            try
            {
                string text = Utf8Strict.GetString(bytes);
                encoding = Utf8NoBom;
                return text;
            }
            catch (DecoderFallbackException)
            {
                encoding = AnsiEncoding;
                return AnsiEncoding.GetString(bytes);
            }
        }

        public static void WriteText(string path, string text, Encoding encoding)
        {
            if (encoding == null)
            {
                encoding = Utf8NoBom;
            }

            File.WriteAllText(path, text, encoding);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace Klarion
{
    [Flags]
    public enum TextStyle
    {
        Plain = 0, Bold = 1, Italic = 2, Underline = 4, Subheading = 8, Code = 16,
        Bullet = 32, Number = 64
    }

    // Positions are UTF-16 offsets into the searchable plain text, including CRLFs.
    public struct StyleRange
    {
        public int Start;
        public int Length;
        public TextStyle Style;
    }

    internal static class NoteText
    {
        internal const double Size = 15.5, SubheadingSize = 21;
        static readonly FontFamily Symbols = new FontFamily("Segoe UI Symbol");
        internal static readonly FontFamily Mono = new FontFamily("Consolas");
        internal static readonly Brush CodeBackground = Ui.Brush("#33808080");

        internal static bool Valid(Note note)
        {
            if (note.Formatting == null) return true;
            int end = 0;
            foreach (var range in note.Formatting)
            {
                if (range.Start < end || range.Length <= 0 || range.Length > note.Body.Length - range.Start)
                    return false;
                end = range.Start + range.Length;
            }
            return true;
        }

        internal static bool HasCheckbox(string text, int start)
        {
            return start + 1 < text.Length && (text[start] == '☐' || text[start] == '☑') && text[start + 1] == ' ';
        }

        internal static Run Checkbox(string glyph)
        {
            return new Run(glyph) { FontFamily = Symbols, FontSize = 18 };
        }

        internal static bool StartsWithList(Note note)
        {
            if (HasCheckbox(note.Body, 0)) return true;
            if (note.Formatting == null || note.Formatting.Count == 0) return false;
            var first = note.Formatting[0];
            return first.Start == 0 && (first.Style == TextStyle.Number || first.Style == TextStyle.Bullet);
        }

        internal static void Save(FlowDocument document, Note note)
        {
            var text = new StringBuilder();
            var ranges = new List<StyleRange>();
            bool first = true;
            var counters = new Dictionary<List, int>();
            const LogicalDirection forward = LogicalDirection.Forward;
            for (var p = document.ContentStart; p != null; p = p.GetNextContextPosition(forward))
            {
                if (p.GetPointerContext(forward) != TextPointerContext.ElementStart) continue;
                var element = p.GetAdjacentElement(forward);
                if (element is Paragraph || element is LineBreak)
                {
                    if (!first) text.Append("\r\n");
                    first = false;
                    // WPF draws list markers outside the runs. Keep a readable marker in the
                    // body for search and previews, tagged so ordinary typed numbers stay text.
                    var paragraph = element as Paragraph;
                    var item = paragraph == null ? null : paragraph.Parent as ListItem;
                    if (item != null && item.Blocks.FirstBlock == paragraph)
                    {
                        var list = (List)item.Parent;
                        int number;
                        if (!counters.TryGetValue(list, out number)) number = list.StartIndex;
                        counters[list] = number + 1;
                        bool ordered = list.MarkerStyle == TextMarkerStyle.Decimal;
                        string marker = ordered ? number + ". " : "• ";
                        ranges.Add(new StyleRange { Start = text.Length, Length = marker.Length,
                            Style = ordered ? TextStyle.Number : TextStyle.Bullet });
                        text.Append(marker);
                    }
                    continue;
                }
                var run = element as Run;
                if (run == null || run.Text.Length == 0) continue;
                var style = TextStyle.Plain;
                if (run.FontWeight >= FontWeights.SemiBold) style |= TextStyle.Bold;
                if (run.FontStyle == FontStyles.Italic) style |= TextStyle.Italic;
                if (run.TextDecorations != null && run.TextDecorations.Count > 0) style |= TextStyle.Underline;
                if (run.FontSize == SubheadingSize) style |= TextStyle.Subheading;
                if (Mono.Equals(run.FontFamily)) style |= TextStyle.Code;
                if (style != TextStyle.Plain)
                    ranges.Add(new StyleRange { Start = text.Length, Length = run.Text.Length, Style = style });
                text.Append(run.Text);
            }
            note.Body = text.ToString();
            note.Formatting = ranges.Count == 0 ? null : ranges;
        }

        internal static FlowDocument Document(Note note)
        {
            var document = new FlowDocument { PagePadding = new Thickness(0), FontFamily = Ui.BodyFont, FontSize = Size };
            // Pressing Enter and pasting multiple lines create fresh paragraphs in WPF.
            var paragraph = new Style(typeof(Paragraph));
            paragraph.Setters.Add(new Setter(Block.MarginProperty, new Thickness(0)));
            document.Resources.Add(typeof(Paragraph), paragraph);
            var listStyle = new Style(typeof(List));
            listStyle.Setters.Add(new Setter(Block.MarginProperty, new Thickness(0)));
            listStyle.Setters.Add(new Setter(Block.PaddingProperty, new Thickness(26, 0, 0, 0)));
            document.Resources.Add(typeof(List), listStyle);
            int index = 0, start = 0;
            List list = null;
            for (int i = 0; i <= note.Body.Length; i++)
            {
                if (i < note.Body.Length && note.Body[i] != '\r' && note.Body[i] != '\n') continue;
                var line = new Paragraph();
                var ranges = note.Formatting;
                while (ranges != null && index < ranges.Count && ranges[index].Start + ranges[index].Length <= start)
                    index++;
                var marker = ranges != null && index < ranges.Count ? ranges[index] : new StyleRange();
                if (marker.Start == start && marker.Length <= i - start &&
                    (marker.Style == TextStyle.Bullet || marker.Style == TextStyle.Number))
                {
                    var kind = marker.Style == TextStyle.Number ? TextMarkerStyle.Decimal : TextMarkerStyle.Disc;
                    if (list == null || list.MarkerStyle != kind)
                    {
                        list = new List { MarkerStyle = kind };
                        document.Blocks.Add(list);
                    }
                    list.ListItems.Add(new ListItem(line));
                    start += marker.Length;
                    index++;
                }
                else
                {
                    list = null;
                    document.Blocks.Add(line);
                }
                Fill(line.Inlines, note, start, i, ref index, false);
                if (i + 1 < note.Body.Length && note.Body[i] == '\r' && note.Body[i + 1] == '\n') i++;
                start = i + 1;
            }
            return document;
        }

        internal static void Preview(Note note, TextBlock target, string preview)
        {
            if (note.Formatting == null && !preview.Contains("☐") && !preview.Contains("☑"))
            {
                target.Text = preview;
                return;
            }
            // A titleless card may have already used the first line for its heading.
            int index = 0, end = note.Body.TrimEnd().Length;
            int start = end - preview.Length;
            while (start < end)
            {
                int next = note.Body.IndexOf('\n', start, end - start);
                int limit = next < 0 ? end : next + 1;
                Fill(target.Inlines, note, start, limit, ref index, true);
                start = limit;
            }
        }

        static void Fill(InlineCollection inlines, Note note, int start, int end, ref int index, bool preview)
        {
            if (start < end && HasCheckbox(note.Body, start))
            {
                inlines.Add(Checkbox(note.Body.Substring(start, 1)));
                start++;
            }
            while (start < end)
            {
                var style = TextStyle.Plain;
                int limit = end;
                var ranges = note.Formatting;
                if (ranges != null && index < ranges.Count)
                {
                    var range = ranges[index];
                    if (range.Start + range.Length <= start) { index++; continue; }
                    if (range.Start > start) limit = Math.Min(end, range.Start);
                    else
                    {
                        limit = Math.Min(end, range.Start + range.Length);
                        style = range.Style;
                    }
                }
                var run = new Run(note.Body.Substring(start, limit - start));
                if (style.HasFlag(TextStyle.Bold)) run.FontWeight = FontWeights.Bold;
                if (style.HasFlag(TextStyle.Italic)) run.FontStyle = FontStyles.Italic;
                if (style.HasFlag(TextStyle.Underline)) run.TextDecorations = TextDecorations.Underline;
                if (style.HasFlag(TextStyle.Subheading)) run.FontSize = preview ? 17 : SubheadingSize;
                if (style.HasFlag(TextStyle.Code)) { run.FontFamily = Mono; run.Background = CodeBackground; }
                inlines.Add(run);
                start = limit;
            }
        }
    }
}

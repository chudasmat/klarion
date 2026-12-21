using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Documents;

namespace Klarion
{
    internal partial class Tests
    {
        static void FormattingTest()
        {
            var store = NewStore();
            var library = store.Load();
            var note = library.Create();
            const string body = "Heading\r\nMix 🍰 and 雪\r\n\r\nif (x)\r\n    return;\r\n";
            note.Body = body;
            store.Save(library);
            File.WriteAllText(store.FilePath, File.ReadAllText(store.FilePath).Replace("\"Formatting\":null", "\"Doodle\":3"));
            library = store.Load();
            note = library.Notes.First();
            Check(note.Formatting == null && note.Body == body, "Load a legacy note with its original text");
            var editor = new NoteEditor(note, delegate {});
            var lines = editor.Document.Blocks.Cast<Paragraph>().ToArray();
            editor.CaretPosition = lines[0].ContentStart;
            editor.Format(TextStyle.Subheading);
            var start = lines[1].Inlines.FirstInline.ContentStart;
            editor.Selection.Select(start, start.GetPositionAtOffset(3));
            editor.Format(TextStyle.Bold);
            editor.Format(TextStyle.Italic);
            editor.Format(TextStyle.Underline);
            editor.Selection.Select(lines[3].ContentStart, lines[4].ContentEnd);
            editor.Format(TextStyle.Code);
            Check(note.Body == body && note.Formatting.Count == 4 &&
                note.Formatting[0].Style == TextStyle.Subheading &&
                note.Formatting[1].Style == (TextStyle.Bold | TextStyle.Italic | TextStyle.Underline) &&
                note.Formatting[1].Length == 3 && note.Formatting[2].Style == TextStyle.Code &&
                note.Formatting[3].Style == TextStyle.Code, "Combine styles, heading and multiline code without altering text");
            Check(library.Visible(null, "mix 🍰").Single() == note, "Search across a formatting boundary");
            store.Save(library);
            var saved = store.Load();
            var copy = saved.Create(saved.Notes.First());
            editor = new NoteEditor(copy, delegate {});
            lines = editor.Document.Blocks.Cast<Paragraph>().ToArray();
            var mix = (Run)lines[1].Inlines.FirstInline;
            Check(copy.Formatting != saved.Notes[1].Formatting && mix.Text == "Mix" &&
                mix.FontWeight == FontWeights.Bold && mix.FontStyle == FontStyles.Italic &&
                mix.TextDecorations.Count == 1 && lines[0].Inlines.FirstInline.FontSize == NoteText.SubheadingSize &&
                NoteText.Mono.Equals(lines[4].Inlines.FirstInline.FontFamily), "Reload and duplicate formatted Unicode notes");
            editor.Selection.Select(mix.ContentStart, mix.ContentEnd);
            editor.Format(TextStyle.Underline);
            Check(copy.Formatting[1].Style == (TextStyle.Bold | TextStyle.Italic), "Toggle underline independently");
            editor.Selection.Select(lines[3].ContentStart, lines[4].ContentEnd);
            editor.Format(TextStyle.Code);
            Check(copy.Formatting.Count == 2, "Toggle code off across lines");
            editor.SelectAll();
            editor.Format(TextStyle.Plain);
            Check(copy.Formatting == null && copy.Body == body && saved.Notes[1].Formatting.Count == 4,
                "Clear formatting independently on a copy");
            editor.Selection.Text = "New text";
            Check(copy.Body == "New text", "Replacing text updates the saved body");
        }
    }
}

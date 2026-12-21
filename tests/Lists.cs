using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;

namespace Klarion
{
    internal partial class Tests
    {
        static void ListTest(Sticky sticky, Note note)
        {
            var editor = Find<NoteEditor>(sticky);
            var menu = Descendants<Button>(sticky).Single(x => Equals(x.ToolTip, "Format text"));
            menu.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            sticky.Width = sticky.MinWidth;
            Render();
            Check(editor.Toolbar.ActualWidth <= sticky.Width - 12 && Descendants<Button>(editor.Toolbar).Count() == 9,
                "All nine formatting buttons fit the narrowest sticky");
            editor.SelectAll();
            editor.Selection.Text = "Review\r\nPublish";
            editor.SelectAll();
            editor.Format(TextStyle.Bold);
            Descendants<Button>(editor.Toolbar).Single(x => x.ToolTip.ToString().StartsWith("Bullet points"))
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(note.Body == "• Review\r\n• Publish", "Convert selected paragraphs into bullet points");
            editor.SelectAll();
            editor.ToggleList(ListKind.Numbers);
            Check(note.Body == "1. Review\r\n2. Publish", "Switch bullets to a numbered list");
            var store = NewStore();
            var library = new Library();
            library.Notes.Add(note);
            store.Save(library);
            var restored = NoteText.Document(store.Load().Notes.Single());
            var list = restored.Blocks.FirstBlock as List;
            Check(list != null && list.ListItems.Count == 2 && list.MarkerStyle == TextMarkerStyle.Decimal &&
                ((Paragraph)list.ListItems.FirstListItem.Blocks.FirstBlock).Inlines.FirstInline.FontWeight == FontWeights.Bold,
                "Restore numbering and rich text together");
            editor.SelectAll();
            editor.ToggleList(ListKind.Tasks);
            Check(note.Body == "☐ Review\r\n☐ Publish", "Convert numbering to checkboxes");
            var first = (Paragraph)editor.Document.Blocks.FirstBlock;
            Render();
            var start = first.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
            var rect = start.GetCharacterRect(LogicalDirection.Forward);
            var target = editor.TaskAt(new Point(rect.Left + 5, rect.Top + rect.Height / 2));
            Check(target == first && editor.TaskAt(new Point(rect.Left + 30, rect.Top + rect.Height / 2)) == null,
                "Only the checkbox is a click target");
            editor.ToggleTask(target);
            Check(note.Body == "☑ Review\r\n☐ Publish", "Check one task independently");
            editor.Undo();
            Check(note.Body == "☐ Review\r\n☐ Publish", "Undo a checkmark");
            editor.Redo();
            editor.CaretPosition = editor.Document.Blocks.LastBlock.ContentEnd;
            editor.EditTask(Key.Return);
            Check(note.Body == "☑ Review\r\n☐ Publish\r\n☐ ", "Enter continues a checklist");
            editor.EditTask(Key.Return);
            Check(note.Body == "☑ Review\r\n☐ Publish\r\n", "Enter on an empty task ends a checklist");
            store.Save(library);
            var copy = store.Load().Notes.Single();
            var reopened = new NoteEditor(copy, delegate {});
            Check(copy.Body == "☑ Review\r\n☐ Publish\r\n" && reopened.ToggleTask((Paragraph)reopened.Document.Blocks.FirstBlock)
                && copy.Body == "☐ Review\r\n☐ Publish\r\n", "Reopen a checklist and uncheck a saved task");
            editor.SelectAll();
            editor.Selection.Text = "";
            editor.ToggleList(ListKind.Tasks);
            Check(note.Body == "☐ ", "Start a checklist in a blank sticky");
            var tail = (Paragraph)editor.Document.Blocks.LastBlock;
            Check(tail.Inlines.LastInline.FontFamily.Equals(Ui.BodyFont), "New task text inherits the body font");
            editor.EditTask(Key.Back);
            Check(note.Body == "", "Backspace removes the checkbox");
            editor.ToggleList(ListKind.Numbers);
            Check(note.Body == "1. ", "Start a numbered list on a blank line");
            editor.Selection.Text = "One";
            editor.CaretPosition = editor.Document.ContentEnd;
            EditingCommands.EnterParagraphBreak.Execute(null, editor);
            Check(note.Body == "1. One\r\n2. ", "Number the next line automatically");
            EditingCommands.EnterParagraphBreak.Execute(null, editor);
            Check(note.Body == "1. One\r\n", "Leave numbering on an empty line");
            editor.Selection.Text = "Two";
            editor.SelectAll();
            editor.ToggleList(ListKind.Tasks);
            Check(note.Body == "☐ One\r\n☐ Two", "Turn a mix of numbered and plain lines into tasks");
            editor.ToggleList(ListKind.Tasks);
            Check(note.Body == "One\r\nTwo", "Remove task markers from the same selection");
        }
    }
}

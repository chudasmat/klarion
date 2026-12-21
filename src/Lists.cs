using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;

namespace Klarion
{
    internal enum ListKind { None, Bullets, Numbers, Tasks }

    internal sealed partial class NoteEditor
    {
        const string Unchecked = "☐ ", Checked = "☑ ";
        readonly Dictionary<ListKind, Button> listButtons = new Dictionary<ListKind, Button>();

        void AddList(ListKind kind, string icon, string label, string keys)
        {
            var button = Ui.Tool(icon, label, delegate { ToggleList(kind); }, 28, 17);
            button.ToolTip = label + "  (" + keys + ")";
            button.Focusable = false;
            listButtons.Add(kind, button);
            Toolbar.Children.Add(button);
        }

        static ListKind Kind(Paragraph line)
        {
            if (line == null) return ListKind.None;
            var item = line.Parent as ListItem;
            if (item != null)
                return ((List)item.Parent).MarkerStyle == TextMarkerStyle.Decimal ? ListKind.Numbers : ListKind.Bullets;
            var text = new TextRange(line.ContentStart, line.ContentEnd).Text;
            return NoteText.HasCheckbox(text, 0) ? ListKind.Tasks : ListKind.None;
        }

        IEnumerable<Paragraph> SelectedLines()
        {
            var first = Selection.Start.Paragraph;
            if (first != null) yield return first;
            if (Selection.IsEmpty) yield break;
            const LogicalDirection forward = LogicalDirection.Forward;
            for (var p = Selection.Start; p != null && p.CompareTo(Selection.End) < 0; p = p.GetNextContextPosition(forward))
            {
                if (p.GetPointerContext(forward) != TextPointerContext.ElementStart) continue;
                var line = p.GetAdjacentElement(forward) as Paragraph;
                if (line != null && line != first && line.ContentStart.CompareTo(Selection.End) < 0) yield return line;
            }
        }

        // Store tasks as plain text so they also work in search, previews and the clipboard.
        // Only replace the prefix, leaving all formatting on the item itself intact.
        static TextRange TaskPrefix(Paragraph line)
        {
            var start = line.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
            var end = start.GetNextInsertionPosition(LogicalDirection.Forward)
                .GetNextInsertionPosition(LogicalDirection.Forward);
            return new TextRange(start, end);
        }

        static void SetTask(Paragraph line, string prefix)
        {
            if (Kind(line) == ListKind.Tasks) TaskPrefix(line).Text = prefix;
            else if (prefix.Length != 0)
            {
                // Keep the space in the body font so new typing inherits it.
                var space = new Run(" ");
                if (line.Inlines.FirstInline == null) line.Inlines.Add(space);
                else line.Inlines.InsertBefore(line.Inlines.FirstInline, space);
                line.Inlines.InsertBefore(space, NoteText.Checkbox(prefix.Substring(0, 1)));
            }
        }

        internal void ToggleList(ListKind kind)
        {
            Focus();
            using (DeclareChangeBlock())
            {
                // A select-all deletion can leave the FlowDocument without a paragraph.
                if (Document.Blocks.Count == 0)
                {
                    var empty = new Paragraph();
                    Document.Blocks.Add(empty);
                    CaretPosition = empty.ContentStart;
                }
                var lines = SelectedLines().ToArray();
                if (lines.Length == 0) return;
                if (kind == ListKind.Tasks)
                {
                    bool remove = lines.All(p => Kind(p) == ListKind.Tasks);
                    bool single = Selection.IsEmpty;
                    // WPF can leave markers behind if one selection crosses a list boundary.
                    // Unwrap from the end so earlier list items keep their original positions.
                    for (int i = lines.Length - 1; i >= 0; i--)
                    {
                        var line = lines[i];
                        if (!(line.Parent is ListItem)) continue;
                        var command = Kind(line) == ListKind.Numbers ?
                            EditingCommands.ToggleNumbering : EditingCommands.ToggleBullets;
                        CaretPosition = line.ContentStart;
                        command.Execute(null, this);
                        lines[i] = CaretPosition.Paragraph;
                    }
                    foreach (var line in lines)
                    {
                        if (remove) SetTask(line, "");
                        else if (Kind(line) != ListKind.Tasks) SetTask(line, Unchecked);
                    }
                    if (single && !remove) CaretPosition = lines[0].ContentEnd;
                    else if (!single) Selection.Select(lines.First().ContentStart, lines.Last().ContentEnd);
                }
                else
                {
                    foreach (var line in lines)
                        if (Kind(line) == ListKind.Tasks) SetTask(line, "");
                    var command = kind == ListKind.Numbers ? EditingCommands.ToggleNumbering : EditingCommands.ToggleBullets;
                    command.Execute(null, this);
                }
            }
            RefreshButtons();
        }

        internal bool ToggleTask(Paragraph line)
        {
            if (Kind(line) != ListKind.Tasks) return false;
            var prefix = TaskPrefix(line);
            var glyph = new TextRange(prefix.Start, prefix.Start.GetNextInsertionPosition(LogicalDirection.Forward));
            glyph.Text = prefix.Text == Checked ? "☐" : "☑";
            return true;
        }

        internal bool EditTask(Key key)
        {
            var line = CaretPosition.Paragraph;
            if (Kind(line) != ListKind.Tasks) return false;
            var prefix = TaskPrefix(line);
            var before = new TextRange(line.ContentStart, CaretPosition).Text.Length;
            if (key == Key.Back && before > Unchecked.Length) return false;
            using (DeclareChangeBlock())
            {
                if (key == Key.Back || new TextRange(prefix.End, line.ContentEnd).Text.Length == 0)
                {
                    prefix.Text = "";
                    CaretPosition = line.ContentStart;
                }
                else
                {
                    var next = (before < Unchecked.Length ? prefix.End : CaretPosition).InsertParagraphBreak().Paragraph;
                    SetTask(next, Unchecked);
                    CaretPosition = TaskPrefix(next).End;
                }
            }
            return true;
        }

        internal Paragraph TaskAt(Point point)
        {
            if (!IsLoaded || !Document.ContentStart.HasValidLayout) return null;
            var hit = GetPositionFromPoint(point, false);
            if (hit == null || Kind(hit.Paragraph) != ListKind.Tasks) return null;
            var line = hit.Paragraph;
            var start = line.ContentStart.GetInsertionPosition(LogicalDirection.Forward);
            var box = start.GetCharacterRect(LogicalDirection.Forward);
            box.Union(start.GetNextInsertionPosition(LogicalDirection.Forward).GetCharacterRect(LogicalDirection.Backward));
            box.Inflate(2, 0);
            return box.Contains(point) ? line : null;
        }

        void ClickTask(object sender, MouseButtonEventArgs e)
        {
            var line = TaskAt(e.GetPosition(this));
            if (line == null) return;
            Focus();
            CaretPosition = line.ContentEnd;
            ToggleTask(line);
            e.Handled = true;
        }

        void TaskCursor(object sender, QueryCursorEventArgs e)
        {
            if (TaskAt(e.GetPosition(this)) == null) return;
            e.Cursor = Cursors.Hand;
            e.Handled = true;
        }
    }
}

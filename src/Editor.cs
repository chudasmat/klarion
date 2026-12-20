using AvaloniaEdit;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;
using System.Text.RegularExpressions;

namespace Klarion;

internal sealed class Editor : TextEditor
{
    protected override Type StyleKeyOverride => typeof(TextEditor);
    readonly Note note;
    readonly Action notify;
    readonly Dictionary<TextStyle, Button> buttons = new();
    public readonly StackPanel Toolbar = Row();
    bool dark;
    TextStyle? typing;
    int typingAt = -1;
    const TextStyle Inline = TextStyle.Bold | TextStyle.Italic | TextStyle.Underline | TextStyle.Code | TextStyle.Subheading;
    static readonly Regex Prefix = new(@"^(?:(?<bullet>•)|(?<number>[1-9]\d{0,6})\.|(?<task>[☐☑])) ", RegexOptions.CultureInvariant);

    public Editor(Note note, bool dark, Action notify)
    {
        this.note = note;
        this.notify = notify;
        Text = note.Body;
        WordWrap = true;
        FontFamily = Body;
        FontSize = 16;
        Background = Ui.Clear;
        BorderThickness = new Thickness(0);
        Padding = new Thickness(0);
        Watermark = "Write a note…";
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        TextArea.TextView.LineTransformers.Add(new Painter(this));
        Document.Changed += (_, change) =>
        {
            string previous = note.Body;
            note.Body = Text;
            if (Document.UndoStack.AcceptChanges)
            {
                var styles = Expand(previous.Length);
                var inserted = typingAt == change.Offset && typing.HasValue ? typing.Value :
                    styles.Count == 0 ? TextStyle.Plain : styles[Math.Clamp(change.Offset - 1, 0, styles.Count - 1)] & Inline;
                if (change.InsertedText.Text is "☑" or "☐" || Prefix.IsMatch(change.InsertedText.Text.TrimStart('\r', '\n')))
                    inserted = TextStyle.Plain;
                styles.RemoveRange(change.Offset, change.RemovalLength);
                styles.InsertRange(change.Offset, Enumerable.Repeat(inserted, change.InsertionLength));
                if (typing.HasValue && change.Offset == typingAt) typingAt += change.InsertionLength;
                Record(Pack(styles), true);
            }
            note.Changed();
            notify();
        };
        TextArea.Caret.PositionChanged += (_, _) =>
        {
            if (CaretOffset != typingAt) typing = null;
            Refresh();
        };
        TextArea.SelectionChanged += (_, _) => Refresh();
        AddHandler(PointerPressedEvent, TaskClick, RoutingStrategies.Tunnel);
        AddHandler(KeyDownEvent, Shortcut, RoutingStrategies.Tunnel);
        Toolbar.IsVisible = false;
        Recolour(dark);
    }

    public void Recolour(bool night)
    {
        dark = night;
        Foreground = TextArea.CaretBrush = Ink(dark);
        buttons.Clear();
        Toolbar.Children.Clear();
        Add(TextStyle.Bold, "B", "Bold", "B");
        Add(TextStyle.Italic, "I", "Italic", "I");
        Add(TextStyle.Underline, "U", "Underline", "U");
        Add(TextStyle.Subheading, "H₂", "Subheading", "Shift+H");
        Add(TextStyle.Code, "</>", "Code", "Shift+C");
        foreach (var (key, label, num) in new[] { ("bullets", "Bullet points", 8), ("numbers", "Numbered list", 7), ("tasks", "Checklist", 9) })
        {
            var b = Tool(key, label + "  (" + ShortcutPrefix + "Shift+" + num + ")", () => List(num), dark, 29, size: 17);
            b.Focusable = false;
            Toolbar.Children.Add(b);
        }
        Add(TextStyle.Plain, "Tₓ", "Clear formatting", "Space");
        Refresh();
        TextArea.TextView.Redraw();
    }
    static string ShortcutPrefix => OperatingSystem.IsMacOS() ? "⌘+" : "Ctrl+";
    void Add(TextStyle type, string glyph, string label, string shortcut)
    {
        var text = Txt(glyph, 16, Ink(dark), type == TextStyle.Code ? Mono : Body, true);
        if (type == TextStyle.Bold) text.FontWeight = FontWeight.Bold;
        if (type == TextStyle.Italic) text.FontStyle = FontStyle.Italic;
        if (type == TextStyle.Underline) text.TextDecorations = TextDecorations.Underline;
        var b = Btn(text, label + "  (" + ShortcutPrefix + shortcut + ")", () => Format(type), 29);
        b.Focusable = false;
        buttons[type] = b;
        Toolbar.Children.Add(b);
    }
    public void Refresh()
    {
        if (!Toolbar.IsVisible) return;
        int pos = SelectionLength > 0 ? SelectionStart : Math.Max(0, CaretOffset - 1);
        var current = typing ?? note.Formatting?.FirstOrDefault(r => r.Start <= pos && pos < r.Start + r.Length).Style ?? 0;
        foreach (var (key, b) in buttons) b.Background = (current & key) != 0 ? Tint(dark) : Ui.Clear;
    }

    List<TextStyle> Expand(int length)
    {
        var data = new TextStyle[length];
        foreach (var r in note.Formatting ?? [])
            Array.Fill(data, r.Style, r.Start, r.Length);
        return data.ToList();
    }

    static List<StyleRange> Pack(List<TextStyle> data)
    {
        var result = new List<StyleRange>();
        for (int i = 0; i < data.Count;)
        {
            int j = i + 1;
            while (j < data.Count && data[j] == data[i]) j++;
            if (data[i] != 0) result.Add(new StyleRange { Start = i, Length = j - i, Style = data[i] });
            i = j;
        }
        return result.Count == 0 ? null : result;
    }

    // Keep formatting in the same undo group as the document change that shifted it.
    sealed class StyleEdit(Editor editor, List<StyleRange> before, List<StyleRange> after) : IUndoableOperation
    {
        public void Undo() => editor.Apply(before);
        public void Redo() => editor.Apply(after);
    }
    void Apply(List<StyleRange> ranges)
    {
        note.Formatting = ranges;
        note.Changed();
        TextArea.TextView.Redraw();
        Refresh();
        notify();
    }
    void Record(List<StyleRange> ranges, bool textEdit = false)
    {
        if (note.Formatting == null && ranges == null) return;
        var history = new StyleEdit(this, note.Formatting, ranges);
        if (textEdit) Document.UndoStack.PushOptional(history);
        else Document.UndoStack.Push(history);
        Apply(ranges);
    }

    public void Format(TextStyle type)
    {
        Focus();
        int start = SelectionStart, count = SelectionLength;
        if (count == 0 && type is TextStyle.Subheading or TextStyle.Plain)
        {
            var line = Document.GetLineByOffset(CaretOffset);
            start = line.Offset;
            count = line.Length;
        }
        var data = Expand(Document.TextLength);
        if (count == 0)
        {
            typingAt = CaretOffset;
            var prior = typing ?? (typingAt == 0 ? 0 : data[typingAt - 1] & Inline);
            typing = type == 0 ? 0 : prior ^ type;
            Refresh();
            return;
        }
        bool remove = data.GetRange(start, count).All(value => (value & type) != 0);
        for (int i = start; i < start + count; i++)
            data[i] = type == 0 ? data[i] & ~Inline : remove ? data[i] & ~type : data[i] | type;
        typing = null;
        Record(Pack(data));
    }

    internal static bool IsList(string text) => Prefix.IsMatch(text);
    Match Marker(DocumentLine line) => Prefix.Match(Document.GetText(line));
    static int Kind(Match m) => !m.Success ? 0 : m.Groups["task"].Success ? 9 : m.Groups["bullet"].Success ? 8 : 7;
    static string Label(int kind, int num = 1) => kind switch { 7 => num + ". ", 8 => "• ", 9 => "☐ ", _ => "" };
    int NextNumber(int line)
    {
        if (line <= 1) return 1;
        var prev = Marker(Document.GetLineByNumber(line - 1));
        return Kind(prev) == 7 ? int.Parse(prev.Groups["number"].Value) + 1 : 1;
    }

    public void List(int kind)
    {
        Focus();
        int first = Document.GetLineByOffset(SelectionStart).LineNumber;
        int last = Document.GetLineByOffset(SelectionStart + Math.Max(0, SelectionLength - 1)).LineNumber;
        bool selected = SelectionLength > 0;
        var items = Enumerable.Range(first, last - first + 1).Select(n => Marker(Document.GetLineByNumber(n))).ToArray();
        bool remove = items.All(m => Kind(m) == kind);
        int number = NextNumber(first);
        using (Document.RunUpdate())
        {
            for (int i = items.Length - 1; i >= 0; i--)
            {
                var line = Document.GetLineByNumber(first + i);
                string prefix = remove ? "" : kind == 9 && Kind(items[i]) == 9 ? items[i].Value : Label(kind, number + i);
                Document.Replace(line.Offset, items[i].Length, prefix);
            }
            Renumber(last + 1);
        }
        var start = Document.GetLineByNumber(first);
        int end = Document.GetLineByNumber(last).EndOffset;
        Select(selected ? start.Offset : end, selected ? end - start.Offset : 0);
    }

    void Renumber(int start)
    {
        int n = NextNumber(start);
        for (int i = start; i <= Document.LineCount; i++)
        {
            var line = Document.GetLineByNumber(i);
            var m = Marker(line);
            if (Kind(m) != 7) break;
            string prefix = Label(7, n++);
            if (m.Value != prefix) Document.Replace(line.Offset, m.Length, prefix);
        }
    }

    public bool ToggleTask(int lineNumber)
    {
        var line = Document.GetLineByNumber(lineNumber);
        var m = Marker(line);
        if (Kind(m) != 9) return false;
        Document.Replace(line.Offset, 1, m.Value[0] == '☐' ? "☑" : "☐");
        return true;
    }

    void TaskClick(object sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        var pos = GetPositionFromPoint(e.GetPosition(this));
        if (pos is { Column: <= 2 } p && ToggleTask(p.Line))
        {
            Focus();
            Select(Document.GetLineByNumber(p.Line).EndOffset, 0);
            e.Handled = true;
        }
    }

    public bool ContinueList(bool backspace)
    {
        if (SelectionLength != 0) return false;
        var line = Document.GetLineByOffset(CaretOffset);
        var match = Marker(line);
        int kind = Kind(match);
        if (kind == 0 || CaretOffset < line.Offset + match.Length || backspace && CaretOffset != line.Offset + match.Length) return false;
        using (Document.RunUpdate())
        {
            int next = line.LineNumber + 1;
            if (backspace || match.Length == line.Length)
            {
                Document.Remove(line.Offset, match.Length);
                Renumber(next);
            }
            else
            {
                var text = "\r\n" + Label(kind, NextNumber(next));
                int at = CaretOffset;
                Document.Insert(at, text);
                CaretOffset = at + text.Length;
                Renumber(next + 1);
            }
        }
        return true;
    }

    void Shortcut(object sender, KeyEventArgs e)
    {
        if (e.KeyModifiers == KeyModifiers.None && e.Key is Key.Enter or Key.Back)
        {
            e.Handled = ContinueList(e.Key == Key.Back);
            return;
        }
        if (!Primary(e.KeyModifiers)) return;
        if (e.KeyModifiers.HasFlag(KeyModifiers.Shift))
        {
            if (e.Key == Key.H) Format(TextStyle.Subheading);
            else if (e.Key == Key.C) Format(TextStyle.Code);
            else if (e.Key is Key.D7 or Key.D8 or Key.D9) List((int)e.Key - (int)Key.D0);
            else return;
        }
        else if (e.Key == Key.B) Format(TextStyle.Bold);
        else if (e.Key == Key.I) Format(TextStyle.Italic);
        else if (e.Key == Key.U) Format(TextStyle.Underline);
        else if (e.Key == Key.Space) Format(TextStyle.Plain);
        else if (e.Key == Key.Enter) ToggleTask(Document.GetLineByOffset(CaretOffset).LineNumber);
        else return;
        e.Handled = true;
    }

    sealed class Painter(Editor editor) : DocumentColorizingTransformer
    {
        protected override void ColorizeLine(DocumentLine line)
        {
            foreach (var r in editor.note.Formatting ?? [])
            {
                if (r.Start >= line.EndOffset) break;
                int lo = Math.Max(line.Offset, r.Start), hi = Math.Min(line.EndOffset, r.Start + r.Length);
                if (hi <= lo || (r.Style & Inline) == 0) continue;
                ChangeLinePart(lo, hi, element =>
                {
                    var p = element.TextRunProperties;
                    bool code = r.Style.HasFlag(TextStyle.Code);
                    p.SetTypeface(new Typeface(code ? Mono : Body,
                        r.Style.HasFlag(TextStyle.Italic) ? FontStyle.Italic : FontStyle.Normal,
                        r.Style.HasFlag(TextStyle.Bold) ? FontWeight.Bold : FontWeight.Normal));
                    if (code) p.SetBackgroundBrush(Tint(editor.dark));
                    if (r.Style.HasFlag(TextStyle.Underline)) p.SetTextDecorations(TextDecorations.Underline);
                    if (r.Style.HasFlag(TextStyle.Subheading)) p.SetFontRenderingEmSize(21);
                });
            }
            if (editor.Marker(line).Value == "☑ ")
                ChangeLinePart(line.Offset, line.EndOffset, e => e.TextRunProperties.SetForegroundBrush(Sub(editor.dark)));
        }
    }
}

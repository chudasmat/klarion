namespace Klarion;

internal sealed partial class Board
{
    Window Dialog(Window owner, string heading, Control content)
    {
        var w = new Window
        {
            Title = heading,
            Width = 410,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ShowInTaskbar = false,
            Topmost = owner.Topmost
        };
        Init(w, night);
        var stack = new StackPanel { Spacing = 16, Margin = new Thickness(22) };
        stack.Children.Add(Txt(heading, 26, Ink(night), Ui.Page));
        stack.Children.Add(content);
        w.Content = stack;
        w.KeyDown += (_, e) => { if (e.Key == Key.Escape) w.Close(); };
        return w;
    }

    void Present(Window w, Window parent)
    {
        if (data.Invisible && !Capture.Apply(w, true))
        {
            w.Close();
            var error = new Window
            {
                Title = "Klarion",
                Width = 415,
                Height = 140,
                Content = new TextBlock
                {
                    Text = "Windows could not exclude this dialog from capture. The action was cancelled.",
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(24)
                }
            };
            error.Show();
            return;
        }
        if (parent.IsVisible) _ = w.ShowDialog(parent);
        else w.Show();
    }

    internal void Alert(string text, Action closed = null)
    {
        var stack = new StackPanel { Spacing = 18 };
        var w = Dialog(this, "Klarion", stack);
        stack.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap });
        stack.Children.Add(ActionButton("OK", w.Close, night, true).Right());
        w.Closed += (_, _) => closed?.Invoke();
        Present(w, this);
    }

    internal void Confirm(Window parent, string title, string message, string action, Action ok)
    {
        var stack = new StackPanel { Spacing = 20 };
        var w = Dialog(parent, title, stack);
        stack.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap });
        stack.Children.Add(Row(ActionButton("Cancel", w.Close, night), ActionButton(action, () => { w.Close(); ok(); }, night, true).Pad(8)).Right());
        Present(w, parent);
    }

    void Options(Note note)
    {
        var stack = new StackPanel { Spacing = 6 };
        var w = Dialog(this, "Note options", stack);
        void Item(string icon, string label, Action act) =>
            stack.Children.Add(ActionButton(label, () => { w.Close(); act(); }, night, false, icon));
        if (session.Stickies.TryGetValue(note, out var sticky)) Item("close", "Close on desktop", sticky.Close);
        Item("tag", "Edit tags", () => Assign(this, note));
        Item("copy", "Duplicate", () => session.New(note));
        Item("trash", "Delete note", () => session.Delete(note, this));
        Present(w, this);
    }

    void TagsChanged()
    {
        foreach (var sticky in session.Stickies.Values) sticky.RefreshBar();
        Change();
        session.Flush();
    }

    void EditTag(string original)
    {
        var stack = new StackPanel { Spacing = 12 };
        var w = Dialog(this, original == null ? "Create tag" : "Edit tag", stack);
        var input = new TextBox { Text = original ?? "", PlaceholderText = "Tag name", MaxLength = 40 };
        stack.Children.Add(input);
        var error = Txt("", 13, Paint(night ? "#FF9C98" : "#AB3434"));
        stack.Children.Add(error);
        stack.Children.Add(Txt("Choose notes", 14, Ink(night), strong: true));
        var notes = new StackPanel();
        var chosen = new HashSet<Note>(data.Notes.Where(n => n.Tags.Contains(original)));
        foreach (var n in data.Notes)
        {
            var box = new CheckBox { Content = Txt(n.Heading, 14, Ink(night)), IsChecked = chosen.Contains(n) };
            box.IsCheckedChanged += (_, _) => { if (box.IsChecked == true) chosen.Add(n); else chosen.Remove(n); };
            notes.Children.Add(box);
        }
        stack.Children.Add(new ScrollViewer { MaxHeight = 225, Content = notes });
        void Save()
        {
            string name = input.Text?.Trim() ?? "";
            string problem = data.TagError(name, original);
            if (problem != null) { error.Text = problem; return; }
            data.SaveTag(original, name, chosen);
            ActiveTag = name; w.Close(); TagsChanged();
        }
        var actions = Row();
        if (original != null) actions.Children.Add(ActionButton("Remove tag", () =>
        {
            w.Close();
            Confirm(this, "Remove tag?", "Your notes will stay in the library.", "Remove", () =>
            {
                data.RemoveTag(original); ActiveTag = null; TagsChanged();
            });
        }, night));
        actions.Children.Add(ActionButton("Cancel", w.Close, night).Pad(8));
        actions.Children.Add(ActionButton(original == null ? "Create tag" : "Save", Save, night, true).Pad(8));
        stack.Children.Add(actions.Right());
        input.KeyDown += (_, e) => { if (e.Key == Key.Enter) Save(); };
        w.Opened += (_, _) => input.Focus();
        Present(w, this);
    }

    internal void Assign(Window owner, Note note)
    {
        var stack = new StackPanel { Spacing = 13 };
        var w = Dialog(owner, "Edit tags", stack);
        var list = new StackPanel();
        var chosen = new HashSet<string>(note.Tags);
        foreach (var tag in data.Tags)
        {
            var cb = new CheckBox { Content = tag, IsChecked = chosen.Contains(tag) };
            cb.IsCheckedChanged += (_, _) => { if (cb.IsChecked == true) chosen.Add(tag); else chosen.Remove(tag); };
            list.Children.Add(cb);
        }
        stack.Children.Add(new ScrollViewer { Content = list, MaxHeight = 220 });
        var input = new TextBox { PlaceholderText = "New tag (optional)", MaxLength = 40 };
        var error = Txt("", 13, Paint(night ? "#FF9C98" : "#AB3434"));
        stack.Children.Add(input); stack.Children.Add(error);
        void Save()
        {
            string name = input.Text?.Trim() ?? "";
            if (name != "")
            {
                string problem = data.TagError(name);
                if (problem != null) { error.Text = problem; return; }
                data.Tags.Add(name); chosen.Add(name);
            }
            note.Tags = data.Tags.Where(chosen.Contains).ToList();
            w.Close(); TagsChanged();
        }
        stack.Children.Add(Row(ActionButton("Cancel", w.Close, night), ActionButton("Save", Save, night, true).Pad(8)).Right());
        input.KeyDown += (_, e) => { if (e.Key == Key.Enter) Save(); };
        Present(w, owner);
    }
}

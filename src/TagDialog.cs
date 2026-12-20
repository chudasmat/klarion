using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Klarion
{
    // A single editor supports both choosing notes for a tag and tags for a note.
    // Keep the checked rows private to the dialog until the user saves.
    internal sealed class TagDialog : Window
    {
        readonly Library data;
        readonly Note note;
        readonly string original;
        readonly HashSet<Note> members = new HashSet<Note>();
        readonly HashSet<string> chosen = new HashSet<string>();
        readonly List<string> added = new List<string>();
        readonly TextBox input = new TextBox { FontSize = 15, VerticalContentAlignment = VerticalAlignment.Center };
        readonly TextBlock error = Ui.Text("", 13, "Danger");
        readonly TextBlock section = Ui.Text("", 13, Ui.Muted, true);
        readonly StackPanel choices = new StackPanel();
        readonly ScrollViewer scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        internal string SelectedTag { get; private set; }

        internal TagDialog(Window owner, Library data, Note note, string original)
        {
            this.data = data;
            this.note = note;
            this.original = original;
            Owner = owner;
            Title = "Tags · Klarion";
            Icon = Ui.Logo;
            ShowInTaskbar = false;
            Topmost = owner.Topmost;
            Desktop.Frame(this);
            ResizeMode = ResizeMode.NoResize;
            Theme.Apply(this, data.DarkMode);
            FontFamily = Ui.BodyFont;
            this.Tint(BackgroundProperty, "Base").Tint(ForegroundProperty, Ui.Ink);
            var centre = owner.PointToScreen(new Point(owner.ActualWidth / 2, owner.ActualHeight / 2));
            double scale = Desktop.Scale;
            double x = centre.X / scale, y = centre.Y / scale;
            Rect area = Desktop.WorkArea(x, y);
            Width = Math.Min(396, area.Width);
            Height = Math.Min(426, area.Height);
            Left = Desktop.Clamp(x - Width / 2, area.Left, area.Right - Width);
            Top = Desktop.Clamp(y - Height / 2, area.Top, area.Bottom - Height);

            var layout = Ui.Rows(70, 40, 0, 42, -1, 72);
            layout.Margin = new Thickness(22, 0, 22, 0);
            Content = layout;
            var header = layout.Add(new Grid { Background = Brushes.Transparent }, 0);
            header.Add(Ui.PageTitle(note != null ? "Note tags" : original == null ? "New tag" : "Edit tag", 33).Left(), 0);
            header.Add(Ui.Tool("close", "Cancel", Close).Right(), 0);
            Ui.Drag(this, header);

            var entry = new Grid();
            entry.Add(Art.Icon("tag", 17, Ui.Muted).Left(), 0, 12);
            input.Text = original ?? "";
            entry.Add(Ui.Field(input, note == null ? "Tag name" : "New tag name"), 0, 36, 0, note == null ? 10 : 47);
            var field = new Border { CornerRadius = new CornerRadius(9), BorderThickness = new Thickness(1), Child = entry }
                .Tint(Border.BackgroundProperty, "Surface").Tint(Border.BorderBrushProperty, "InputEdge");
            layout.Add(field, 1);
            input.GotKeyboardFocus += delegate { field.Tint(Border.BorderBrushProperty, "InputFocus"); };
            input.LostKeyboardFocus += delegate { field.Tint(Border.BorderBrushProperty, "InputEdge"); };
            input.TextChanged += delegate { Error(null); };
            input.PreviewKeyDown += delegate(object s, KeyEventArgs e) {
                if (e.Key != Key.Return) return;
                e.Handled = true;
                if (note == null || String.IsNullOrWhiteSpace(input.Text)) Save();
                else AddTag();
            };
            layout.Add(error, 2, 2, 6);
            Error(null);
            layout.Add(section, 3, 2);
            scroll.Content = choices;
            layout.Add(new Border { Child = scroll, BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10), Padding = new Thickness(4) }
                .Tint(Border.BackgroundProperty, "Surface").Tint(Border.BorderBrushProperty, Ui.Edge), 4);
            if (note == null)
            {
                foreach (var n in data.Notes)
                {
                    if (original != null && n.Tags.Contains(original)) members.Add(n);
                    var dot = new Ellipse { Fill = Ui.Brush(Palette.Paper[n.Colour]), Width = 14, Height = 14,
                        Stroke = Ui.Brush("#447F7F7F"), StrokeThickness = 1 };
                    choices.Children.Add(Choice(n.Heading, dot, n, members));
                }
                if (choices.Children.Count == 0) Empty("Create a note in this tab to tag it.");
            }
            else
            {
                chosen.UnionWith(note.Tags);
                entry.Add(Ui.Tool("plus", "Add tag", delegate { AddTag(); }).Right(), 0, 0, 0, 4);
                ListTags();
            }
            Count();
            var footer = layout.Add(new Grid(), 5);
            if (original != null)
                footer.Add(Ui.Tool("trash", "Delete tag", Delete, 34, 18, "Danger").Left(), 0);
            var cancel = Ui.LabelButton("Cancel", Close);
            var save = Ui.LabelButton(note == null && original == null ? "Create tag" : "Save", Save, null, true);
            footer.Add(Ui.Row(cancel, save.Space(6)).Right(), 0);
            PreviewKeyDown += delegate(object s, KeyEventArgs e) {
                if (e.Key == Key.Escape) { e.Handled = true; Close(); }
            };
            ContentRendered += delegate { input.Focus(); input.SelectAll(); };
        }

        internal bool Run()
        {
            new WindowInteropHelper(this).EnsureHandle();
            if (data.Invisible && !Desktop.SetHidden(this, true))
            {
                var parent = Owner;
                Close();
                MessageBox.Show(parent, "Windows couldn't hide the tag editor from capture. It has stayed closed.", "Klarion");
                return false;
            }
            return ShowDialog() == true;
        }

        void Count()
        {
            section.Text = note == null ? "Notes  ·  " + members.Count + " selected" : "Tags  ·  " + chosen.Count + " selected";
        }

        Button Choice<T>(string label, FrameworkElement icon, T value, HashSet<T> selection)
        {
            var row = new Grid();
            row.Add(icon.Left(), 0, 10);
            row.Add(Ui.Text(label, 14), 0, 36, 0, 40);
            var tick = Art.Icon("check", 14, "OnPrimary");
            var box = row.Add(new Border { CornerRadius = new CornerRadius(5), Width = 19, Height = 19,
                BorderThickness = new Thickness(1), Child = tick }.Right(), 0, 0, 0, 10);
            Button button = null;
            Action reflect = delegate {
                bool on = selection.Contains(value);
                tick.Visibility = on ? Visibility.Visible : Visibility.Hidden;
                box.Tint(Border.BackgroundProperty, on ? "Primary" : "Surface");
                box.Tint(Border.BorderBrushProperty, on ? "Primary" : "InputFocus");
                AutomationProperties.SetItemStatus(button, on ? "Selected" : "");
            };
            button = Ui.Button(row, label, delegate {
                if (!selection.Remove(value)) selection.Add(value);
                reflect();
                Count();
            }, Double.NaN, 39);
            button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            reflect();
            return button;
        }

        void Empty(string text)
        {
            var hint = Ui.Text(text, 14, Ui.Muted).Middle();
            hint.Margin = new Thickness(0, 24, 0, 0);
            choices.Children.Add(hint);
        }

        void ListTags()
        {
            choices.Children.Clear();
            foreach (var tag in data.Tags.Concat(added))
                choices.Children.Add(Choice(tag, Art.Icon("tag", 16, Ui.Muted), tag, chosen));
            if (choices.Children.Count == 0) Empty("Type a name above to create your first tag.");
        }

        bool Error(string text)
        {
            error.Text = text;
            error.Visibility = text == null ? Visibility.Collapsed : Visibility.Visible;
            if (text != null) input.Focus();
            return text != null;
        }

        bool AddTag()
        {
            string name = input.Text.Trim();
            if (Error(data.TagError(name))) return false;
            if (added.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                Error("That tag already exists.");
                return false;
            }
            added.Add(name);
            chosen.Add(name);
            input.Clear();
            ListTags();
            Count();
            scroll.ScrollToBottom();
            input.Focus();
            return true;
        }

        void Save()
        {
            if (note == null)
            {
                string name = input.Text.Trim();
                if (Error(data.TagError(name, original))) return;
                data.SaveTag(original, name, members);
                SelectedTag = name;
            }
            else
            {
                if (!String.IsNullOrWhiteSpace(input.Text) && !AddTag()) return;
                data.Tags.AddRange(added);
                if (!chosen.SetEquals(note.Tags)) note.Starter = false;
                note.Tags = data.Tags.Where(chosen.Contains).ToList();
            }
            DialogResult = true;
        }

        void Delete()
        {
            if (MessageBox.Show(this, "Remove this tag from all notes? Your notes will stay in the library.",
                "Delete tag", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            data.RemoveTag(original);
            DialogResult = true;
        }
    }
}

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Klarion
{
    internal sealed partial class Board : Window
    {
        readonly Session session;
        readonly Library data;
        readonly Grid shell = Ui.Rows(54, -1);
        readonly Grid home = Ui.Rows(82, 52, -1, 46);
        readonly TextBox search = new TextBox { FontSize = 14, VerticalContentAlignment = VerticalAlignment.Center };
        readonly NoteGrid cards = new NoteGrid();
        readonly ScrollViewer scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        readonly TextBlock status = Ui.Text("");
        readonly StackPanel filters = Ui.Row();
        readonly StackPanel tools = Ui.Row();
        readonly List<Action> clocks = new List<Action>();
        readonly Button settings, remove, privacy, maximise;
        readonly string[] sortNames = { "Last edited", "Title", "Colour" };
        string activeTag;
        Grid preferences;
        bool ready;
        const double Pad = 32;

        internal Board(Session session)
        {
            this.session = session;
            data = session.Data;
            Title = "Klarion";
            Icon = Ui.Logo;
            Desktop.Frame(this);
            Theme.Apply(this, data.DarkMode);
            FontFamily = Ui.BodyFont;
            this.Tint(BackgroundProperty, "Base").Tint(ForegroundProperty, Ui.Ink);
            Width = Math.Min(900, SystemParameters.WorkArea.Width);
            Height = Math.Min(data.Notes.Count > 3 ? 798 : 532, SystemParameters.WorkArea.Height - 20);
            MinWidth = 646;
            MinHeight = 425;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Content = shell;
            var bar = shell.Add(new Grid { Background = Brushes.Transparent }, 0);
            var logo = new Image { Source = Ui.Logo, Width = 30, Height = 30 };
            RenderOptions.SetBitmapScalingMode(logo, BitmapScalingMode.HighQuality);
            bar.Add(Ui.Row(logo, Ui.PageTitle("Klarion", 22).Space(9)).Left(), 0, 28);
            settings = Ui.Tool("settings", "Settings  (Ctrl+,)", ShowSettings, 36, 20);
            privacy = Ui.Tool("hidden", "Invisibility is on", ShowSettings);
            maximise = Ui.Tool("max", "Maximise", ToggleMaximise, 40, 15);
            var controls = Ui.Row(privacy, settings, Ui.Divider(),
                Ui.Tool("minus", "Minimise", delegate { WindowState = WindowState.Minimized; }, 40, 18),
                maximise, Ui.Tool("close", "Close library", Close, 40, 19));
            bar.Add(controls.Right(), 0, 0, 0, 9);
            Ui.Drag(this, bar, ToggleMaximise);
            StateChanged += delegate {
                bool full = WindowState == WindowState.Maximized;
                maximise.Content = Art.Icon(full ? "restore" : "max", 15);
                maximise.ToolTip = full ? "Restore" : "Maximise";
                shell.Margin = new Thickness(full ? 7 : 0);
            };
            shell.Add(home, 1);
            var heading = Ui.PageTitle("My notes", 38);
            home.Add(heading.Left(), 0, Pad, 0, 0, 4);
            var create = Ui.LabelButton("New note", CreateNote, "plus", true);
            var searchBox = BuildSearch();
            home.Add(Ui.Row(searchBox.Space(0, 12), create).Right(), 0, 0, 0, Pad);
            home.Add(new Border { Height = 1, VerticalAlignment = VerticalAlignment.Bottom }.Tint(Border.BackgroundProperty, Ui.Edge), 1);
            var navigation = home.Add(new DockPanel(), 1, Pad, 0, Pad);
            DockPanel.SetDock(tools, Dock.Right);
            navigation.Children.Add(tools);
            navigation.Children.Add(TagBar());
            home.Add(new Border().Tint(Border.BackgroundProperty, "Dots"), 2);
            home.Add(scroll, 2);
            scroll.Content = cards;
            cards.Margin = new Thickness(Pad - 9, 14, Pad - 9, 7);
            var footer = home.Add(new Grid(), 3, Pad, 0, Pad - 4, 4);
            status.FontSize = 12.5;
            footer.Add(Ui.Row(Art.Icon("saved", 15, Ui.Muted), status.Space(6)).Left(), 0);
            remove = Ui.Button(Ui.Text("Remove starter notes", 12.5, Ui.Muted), "Remove starter notes", session.ClearStarters);
            remove.Padding = new Thickness(6, 0, 6, 0);
            footer.Add(remove.Right(), 0);
            PreviewKeyDown += Shortcuts;
            var refreshTime = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
            refreshTime.Tick += delegate { if (IsVisible) foreach (var update in clocks) update(); };
            refreshTime.Start();
            ready = true;
            UpdateStatus();
            Rebuild();
        }

        Border BuildSearch()
        {
            var border = new Border { CornerRadius = new CornerRadius(9), Height = 38,
                BorderThickness = new Thickness(1), Width = 225 }
                .Tint(Border.BackgroundProperty, "Surface").Tint(Border.BorderBrushProperty, "InputEdge");
            var field = new Grid();
            field.Add(Art.Icon("search", 18, "Hint").Left(), 0, 11);
            field.Add(Ui.Field(search, "Search notes"), 0, 36, 0, 30);
            var clear = field.Add(Ui.Tool("close", "Clear search", delegate { search.Clear(); search.Focus(); }, 26, 15).Right(), 0, 0, 0, 3);
            clear.Visibility = Visibility.Collapsed;
            border.Child = field;
            search.TextChanged += delegate {
                clear.Visibility = search.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
                scroll.ScrollToHome();
                Rebuild();
            };
            search.GotKeyboardFocus += delegate { border.Tint(Border.BorderBrushProperty, "InputFocus"); };
            search.LostKeyboardFocus += delegate { border.Tint(Border.BorderBrushProperty, "InputEdge"); };
            border.MouseLeftButtonDown += delegate { search.Focus(); };
            return border;
        }

        internal void UpdateStatus()
        {
            status.Text = session.Status + (data.Invisible ? "    ·    Invisibility on" : "");
            status.Tint(TextBlock.ForegroundProperty, session.Status == "Save failed" ? "Danger" : Ui.Muted);
            privacy.Visibility = data.Invisible ? Visibility.Visible : Visibility.Collapsed;
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (session.Quitting) return;
            e.Cancel = true;
            if (session.Windows.Count == 0)
                Dispatcher.BeginInvoke(new Action(session.Quit));
            else
            {
                session.Flush();
                ShowHome();
                Hide();
            }
        }

        void ToggleMaximise()
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        void Shortcuts(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                if (preferences != null) ShowHome();
                else search.Clear();
                e.Handled = true;
            }
            if (Keyboard.Modifiers != ModifierKeys.Control) return;
            if (e.Key == Key.N) CreateNote();
            else if (e.Key == Key.F) { ShowHome(); search.Focus(); search.SelectAll(); }
            else if (e.Key == Key.OemComma) ShowSettings();
            else if (e.Key == Key.Q) session.Quit();
            else return;
            e.Handled = true;
        }

        void Toolbar()
        {
            BuildFilters();
            tools.Children.Clear();
            var sort = MenuTrigger(Ui.Row(Art.Icon("sort", 16, Ui.Muted), Ui.Text(sortNames[data.Sort], 13, Ui.Muted).Space(6, 6),
                Art.Icon("down", 13, Ui.Muted)), "Sort notes", delegate(StackPanel panel) {
                for (int i = 0; i < sortNames.Length; i++)
                {
                    int mode = i;
                    MenuItem(panel, data.Sort == i ? "check" : null, sortNames[i], delegate {
                        data.Sort = mode; session.Changed(false); Rebuild();
                    });
                }
            });
            tools.Children.Add(sort);
            tools.Children.Add(Ui.Divider());
            var grid = Ui.Tool("grid", "Grid view", delegate { View(false); }, 33, 18, data.ListView ? Ui.Muted : Ui.Ink);
            var list = Ui.Tool("list", "List view", delegate { View(true); }, 33, 18, data.ListView ? Ui.Ink : Ui.Muted);
            (data.ListView ? list : grid).Tint(BackgroundProperty, "Selected");
            tools.Children.Add(grid);
            tools.Children.Add(list.Space(3));
        }

        void View(bool list)
        {
            data.ListView = list;
            session.Changed(false);
            scroll.ScrollToHome();
            Rebuild();
        }

        Button MenuTrigger(UIElement child, string label, Action<StackPanel> build)
        {
            Button button = null;
            button = Ui.Button(child, label, delegate {
                var panel = new StackPanel();
                var border = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(5), Child = panel }
                    .Tint(Border.BackgroundProperty, "Surface").Tint(Border.BorderBrushProperty, "InputEdge");
                Theme.Apply(border, data.DarkMode);
                TextElement.SetFontFamily(border, Ui.BodyFont);
                var popup = new Popup { PlacementTarget = button, Placement = PlacementMode.Bottom,
                    StaysOpen = false, AllowsTransparency = true, VerticalOffset = 3, Child = border };
                build(panel);
                panel.AddHandler(Button.ClickEvent, new RoutedEventHandler(delegate { popup.IsOpen = false; }), true);
                popup.PreviewKeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Escape) popup.IsOpen = false; };
                popup.IsOpen = true;
                panel.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
            });
            button.ToolTip = label;
            return button;
        }

        static void MenuItem(StackPanel panel, string icon, string text, Action action, string colour = Ui.Ink)
        {
            var row = Ui.Row(icon == null ? (UIElement)new Border { Width = 16 } : Art.Icon(icon, 16, colour),
                Ui.Text(text, 13.5, colour).Space(10));
            var b = Ui.Button(row, text, action, 162, 35);
            b.HorizontalContentAlignment = HorizontalAlignment.Left;
            b.Padding = new Thickness(10, 0, 0, 0);
            panel.Children.Add(b);
        }

        internal void Rebuild()
        {
            if (!ready) return;
            Toolbar();
            remove.Visibility = data.Notes.Any(n => n.Starter) ? Visibility.Visible : Visibility.Collapsed;
            cards.Children.Clear();
            clocks.Clear();
            var results = data.Visible(activeTag, search.Text.Trim()).ToList();
            foreach (var note in results) cards.Children.Add(Card(note));
            if (results.Count == 0)
            {
                bool searching = !String.IsNullOrWhiteSpace(search.Text);
                string title = searching ? "No matching notes" :
                    activeTag != null ? "No notes with this tag" : "Room for an idea";
                string hint = searching ? "Try a different word or clear the search." :
                    activeTag != null ? "Create a note here or choose existing notes to tag." : "Choose New note or press Ctrl+N to get started.";
                var empty = Ui.Rows(70, 40, 28, 46);
                empty.Add(Art.Doodle(5, 78).Middle(), 0);
                empty.Add(Ui.PageTitle(title, 28).Middle(), 1);
                empty.Add(Ui.Text(hint, 14, Ui.Muted).Middle(), 2);
                if (!searching && activeTag != null)
                    empty.Add(Ui.LabelButton("Choose notes", EditActiveTag, "tag").Middle(), 3);
                cards.Children.Add(empty);
            }
            cards.SingleColumn = data.ListView || results.Count == 0;
            cards.ItemHeight = results.Count == 0 ? 190 : data.ListView ? 94 : 264;
            cards.InvalidateMeasure();
        }

        Button Card(Note note)
        {
            bool list = data.ListView, doodle = note.Doodle > 0;
            var grid = new Grid();
            var face = Ui.Button(grid, note.Heading, delegate { session.Open(note); }, Double.NaN, Double.NaN);
            Theme.Apply(face, note.Colour == Palette.Charcoal);
            face.Style = (Style)Application.Current.FindResource("Paper");
            face.VerticalAlignment = VerticalAlignment.Stretch;
            face.Margin = new Thickness(9, list ? 5 : 9, 9, list ? 5 : 9);
            face.Background = Ui.Brush(Palette.Paper[note.Colour]);
            if (doodle)
            {
                var art = Art.Doodle(note.Doodle, list ? 52 : 73);
                art.VerticalAlignment = list ? VerticalAlignment.Center : VerticalAlignment.Top;
                grid.Add(art, 0, 18, list ? 0 : 18);
            }
            double left = list && doodle ? 86 : 21;
            bool paragraph = String.IsNullOrWhiteSpace(note.Title) && note.Heading.Length > 24;
            var heading = Ui.Heading(note.Heading, list ? 17 : 20);
            heading.VerticalAlignment = VerticalAlignment.Top;
            double y = list ? 13 : doodle ? 78 : 17;
            if (!paragraph) grid.Add(heading, 0, left, y, list ? 225 : doodle ? 17 : 53);
            var body = Ui.Text(paragraph ? note.Body.Trim() : note.Preview, list ? 14 : 14.5, "PaperText");
            body.TextWrapping = list && !paragraph ? TextWrapping.NoWrap : TextWrapping.Wrap;
            body.LineHeight = 21;
            body.VerticalAlignment = VerticalAlignment.Top;
            body.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
            body.MaxHeight = list ? (paragraph ? 44 : 22) : doodle ? 116 : 176;
            grid.Add(body, 0, left, y + (paragraph ? 0 : list ? 29 : 36),
                list ? 225 : paragraph && !doodle ? 52 : 20, list ? 8 : 48);
            var time = Ui.Text("", 12.5, "PaperTime");
            Action update = delegate { time.Text = Ui.Time(note.Edited); };
            clocks.Add(update);
            update();
            time.ToolTip = DateTimeOffset.FromUnixTimeMilliseconds(note.Edited).LocalDateTime.ToString("f");
            var actions = new Grid { Height = 32, VerticalAlignment = list ? VerticalAlignment.Center : VerticalAlignment.Bottom };
            grid.Add(actions, 0, list ? 0 : 20, 0, 13, list ? 0 : 12);
            var tagButton = TagButton(note);
            if (list) actions.Add(tagButton.Right(), 0, 0, 0, 102);
            else actions.Add(note.Tags.Count == 0 ? tagButton.Right() : tagButton.Left(), 0, 0, 0, 68);
            if (note.Tags.Count == 0)
            {
                if (list) actions.Add(time.Right(), 0, 0, 0, 140);
                else actions.Add(time.Left(), 0, 0, 0, 102);
            }
            var pin = Ui.Tool("pin", note.Pinned ? "Unpin" : "Pin on top", delegate { session.Pin(note); }, 32, 19);
            if (note.Pinned) pin.Content = Art.Icon("pin", 19, Ui.Ink, true);
            if (list) actions.Add(pin.Right(), 0, 0, 0, 68);
            else
            {
                pin.VerticalAlignment = VerticalAlignment.Top;
                grid.Add(pin.Right(), 0, 0, 13, 13);
            }
            var pop = Ui.Tool(note.Open ? "desktop" : "out", note.Open ? "Bring to front" : "Pop out onto desktop",
                delegate { session.Open(note); }, 32, 17);
            if (note.Open) pop.Tint(BackgroundProperty, "PaperActive");
            var menu = MenuTrigger(Art.Icon("more", 19), "More options", delegate(StackPanel panel) {
                if (note.Open) MenuItem(panel, "close", "Close on desktop", delegate { session.Windows[note].Close(); });
                else MenuItem(panel, "out", "Pop out", delegate { session.Open(note); });
                MenuItem(panel, "tag", "Edit tags", delegate { session.EditTags(this, note); });
                MenuItem(panel, "copy", "Duplicate", delegate { session.New(note); });
                MenuItem(panel, "trash", "Delete note", delegate { session.Delete(note, this); }, "Danger");
            });
            menu.Width = 32;
            actions.Add(Ui.Row(pop, menu.Space(2)).Right(), 0);
            return face;
        }
    }

    // The ScrollViewer measures twice when its scrollbar appears. Choose columns
    // from the space it actually offers, including at fractional DPI scales.
    internal sealed class NoteGrid : Panel
    {
        internal bool SingleColumn;
        internal double ItemHeight;
        int columns = 1;

        protected override Size MeasureOverride(Size available)
        {
            columns = SingleColumn ? 1 : Math.Max(1, (int)(available.Width / 251));
            var cell = new Size(available.Width / columns, ItemHeight);
            foreach (UIElement child in InternalChildren) child.Measure(cell);
            return new Size(available.Width, Math.Ceiling((double)InternalChildren.Count / columns) * ItemHeight);
        }

        protected override Size ArrangeOverride(Size size)
        {
            double width = size.Width / columns;
            for (int i = 0; i < InternalChildren.Count; i++)
                InternalChildren[i].Arrange(new Rect(i % columns * width, i / columns * ItemHeight, width, ItemHeight));
            return size;
        }
    }
}

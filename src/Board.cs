using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Controls.Documents;

namespace Klarion;

internal sealed partial class Board : Window
{
    readonly Session session;
    Library data => session.Data;
    bool night => data.DarkMode;
    readonly Grid root = Rows("54,*");
    readonly Grid home = Rows("78,52,*");
    readonly TextBox search = new()
    {
        PlaceholderText = "Search notes",
        Width = 215,
        Height = 38,
        CornerRadius = new CornerRadius(9),
        FontSize = 14,
        VerticalContentAlignment = VerticalAlignment.Center
    };
    readonly Grid tools = new() { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
    readonly Grid cards = new();
    readonly ScrollViewer scroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    int columns;
    bool preferences;
    internal string ActiveTag { get; private set; }
    internal Board(Session s)
    {
        session = s;
        Init(this, night);
        Title = "Klarion";
        Width = 908; Height = data.Notes.Count > 3 ? 705 : 508;
        MinWidth = 660; MinHeight = 418;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        WindowDecorations = WindowDecorations.None;
        Content = root;
        scroll.Content = cards;
        cards.Margin = new Thickness(24, 14, 24, 14);
        scroll.SizeChanged += (_, _) => { if (CountColumns() != columns) Rebuild(); };
        search.TextChanged += (_, _) => { scroll.ScrollToHome(); Rebuild(); };
        AddHandler(KeyDownEvent, (_, e) =>
        {
            if (session.Hidden) { session.Keys(e); return; }
            if (e.Key == Key.Escape) { if (preferences) Home(); else search.Clear(); }
            else if (Primary(e.KeyModifiers) && e.Key == Key.F) { if (preferences) Home(); search.Focus(); search.SelectAll(); }
            else if (Primary(e.KeyModifiers) && e.Key == Key.OemComma) { if (preferences) Home(); else Settings(); }
            else { session.Keys(e); return; }
            e.Handled = true;
        }, RoutingStrategies.Tunnel);
        Closing += (_, e) =>
        {
            if (session.Quitting) return;
            e.Cancel = true;
            if (session.Hidden || session.Stickies.Count == 0) Dispatcher.UIThread.Post(session.Quit);
            else { session.Flush(); Hide(); }
        };
        Home();
    }

    void Shell(Control page)
    {
        root.Children.Clear();
        RequestedThemeVariant = night ? ThemeVariant.Dark : ThemeVariant.Light;
        root.Background = Background = Base(night);
        Foreground = Ink(night);
        var bar = root.Put(new Grid { Background = Clear });
        using var stream = AssetLoader.Open(new Uri("avares://Klarion/assets/Klarion.png"));
        var logo = new Image { Source = new Bitmap(stream), Width = 30, Height = 30 };
        bar.Put(Row(logo, Txt("Klarion", 22, Ink(night), Ui.Page).Pad(9)).Left().Pad(28));
        var buttons = Row();
        if (data.Invisible) buttons.Children.Add(Tool("hidden", "Invisibility on", Settings, night));
        buttons.Children.Add(Tool("settings", "Settings", () => { if (preferences) Home(); else Settings(); }, night, 36, preferences, 20));
        buttons.Children.Add(new Border { Height = 18, Width = 1, Background = Edge(night) }.Pad(10, 0, 10));
        buttons.Children.Add(Tool("minus", "Minimise", () => WindowState = WindowState.Minimized, night, 38));
        void Maximise() => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        buttons.Children.Add(Tool("max", "Maximise or restore", Maximise, night, 38, size: 15));
        buttons.Children.Add(Tool("close", "Close library", Close, night, 38));
        bar.Put(buttons.Right().Pad(0, 0, 10));
        bar.DoubleTapped += (_, _) => Maximise();
        Drag(this, bar);
        root.Put(page, 1);
        var grip = new Border
        {
            Width = 18,
            Height = 18,
            Background = Clear,
            Child = Art.Icon("resize", Sub(night), 12),
            Cursor = new Cursor(StandardCursorType.BottomRightCorner),
            VerticalAlignment = VerticalAlignment.Bottom
        };
        grip.PointerPressed += (_, e) => BeginResizeDrag(WindowEdge.SouthEast, e);
        root.Put(grip.Right(), 1);
    }

    internal void Shelter()
    {
        preferences = true;
        root.Children.Clear();
        var panel = new StackPanel
        {
            Spacing = 18,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        panel.Children.Add(Art.Icon("hidden", Sub(night), 34));
        panel.Children.Add(Txt("Notes hidden", 30, Ink(night), Ui.Page));
        panel.Children.Add(ActionButton("Show notes", session.ShowLibrary, night, true));
        panel.Children.Add(ActionButton("Quit Klarion", session.Quit, night));
        root.Put(panel, 1);
    }

    internal void Home()
    {
        preferences = false;
        if (search.Parent is Panel old) old.Children.Remove(search);
        home.Children.Clear();
        home.Put(Txt("My notes", 38, Ink(night), Ui.Page).Left().Pad(32));
        home.Put(Row(search.Pad(0, 0, 12), ActionButton("New note", () => session.New(), night, true, "plus")).Right().Pad(0, 0, 32));
        home.Put(tools.Pad(32, 0, 32), 1);
        home.Put(new Border { Height = 1, VerticalAlignment = VerticalAlignment.Bottom, Background = Edge(night) }, 1);
        home.Put(new DotField(night), 2);
        home.Put(scroll, 2);
        Shell(home);
        Rebuild();
    }

    sealed class DotField(bool dark) : Control
    {
        public override void Render(DrawingContext dc)
        {
            var brush = Paint(dark ? "#23B8B9CC" : "#1970665C");
            for (int x = 9; x < Bounds.Width; x += 19)
                for (int y = 9; y < Bounds.Height; y += 19) dc.DrawEllipse(brush, null, new Point(x, y), .87, .87);
        }
    }

    void Filters()
    {
        tools.Children.Clear();
        var tabs = Row();
        Button active = null;
        void Add(string tag)
        {
            var caption = tag ?? "All notes";
            var b = Btn(Txt(caption, 14, ActiveTag == tag ? Ink(night) : Sub(night), strong: ActiveTag == tag).Pad(12, 0, 12),
                caption, () => { ActiveTag = tag; scroll.ScrollToHome(); Rebuild(); }, tip: false);
            b.MaxWidth = 160;
            if (ActiveTag == tag) { active = b; b.Background = Tint(night); }
            tabs.Children.Add(b);
            if (ActiveTag == tag && tag != null) tabs.Children.Add(Tool("edit", "Edit tag", () => EditTag(tag), night, 27, size: 15));
        }
        Add(null);
        foreach (var tag in data.Tags) Add(tag);
        var track = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto"), HorizontalAlignment = HorizontalAlignment.Left };
        var view = new ScrollViewer
        {
            Content = tabs,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden
        };
        var left = Tool("left", "Previous tags", () => view.Offset = new Vector(view.Offset.X - 138, 0), night, 24);
        var right = Tool("right", "More tags", () => view.Offset = new Vector(view.Offset.X + 138, 0), night, 24);
        track.Put(left); track.Put(view, 0, 1); track.Put(right, 0, 2);
        track.Put(Tool("plus", "Create tag", () => EditTag(null), night), 0, 3);
        left.IsVisible = right.IsVisible = false;
        view.ScrollChanged += (_, _) => left.IsVisible = right.IsVisible = view.Extent.Width > view.Viewport.Width + 1;
        tools.Put(track.Pad(0, 0, 10));
        Dispatcher.UIThread.Post(() => active?.BringIntoView(), DispatcherPriority.Loaded);
        string[] sorts = ["Last edited", "Title", "Colour"];
        var sort = Btn(Row(Art.Icon("sort", Sub(night), 16), Txt(sorts[data.Sort], 13, Sub(night)).Pad(6, 0, 6),
            Art.Icon("down", Sub(night), 13)), "Sort notes", () =>
            {
                var list = new StackPanel { Spacing = 5 };
                var w = Dialog(this, "Sort notes", list);
                foreach (string name in sorts)
                    list.Children.Add(ActionButton(name, () => { data.Sort = Array.IndexOf(sorts, name); w.Close(); Change(); },
                        night, sorts[data.Sort] == name, sorts[data.Sort] == name ? "check" : null));
                Present(w, this);
            }, 127);
        tools.Put(Row(sort, new Border { Height = 18, Width = 1, Background = Edge(night) }.Pad(8, 0, 8),
            Tool("grid", "Grid view", () => { data.ListView = false; Change(); }, night, 33, !data.ListView),
            Tool("list", "List view", () => { data.ListView = true; Change(); }, night, 33, data.ListView)).Right(), 0, 1);
    }

    void Change() { session.Changed(false); Rebuild(); }
    int CountColumns() => data.ListView ? 1 : Math.Max(1, (int)((scroll.Bounds.Width > 0 ? scroll.Bounds.Width - 60 : Width - 60) / 260));
    internal void Rebuild()
    {
        if (preferences) return;
        Filters();
        columns = CountColumns();
        cards.Children.Clear();
        cards.ColumnDefinitions.Clear();
        cards.RowDefinitions.Clear();
        var results = data.Visible(ActiveTag, search.Text?.Trim() ?? "").ToList();
        if (results.Count == 0)
        {
            var empty = new StackPanel { Spacing = 9, HorizontalAlignment = HorizontalAlignment.Center };
            bool looking = !string.IsNullOrWhiteSpace(search.Text);
            empty.Children.Add(Art.Icon(looking ? "search" : ActiveTag == null ? "note" : "tag", Sub(night), 42).Pad(0, 45));
            empty.Children.Add(Txt(looking ? "No matching notes" : ActiveTag == null ? "Room for an idea" : "No notes with this tag", 27, Ink(night), Ui.Page));
            if (!looking && ActiveTag != null) empty.Children.Add(ActionButton("Choose notes", () => EditTag(ActiveTag), night, false, "tag"));
            cards.Put(empty);
            return;
        }
        for (int i = 0; i < columns; i++) cards.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        for (int i = 0; i < results.Count; i++)
        {
            if (i % columns == 0) cards.RowDefinitions.Add(new RowDefinition(data.ListView ? 92 : 228, GridUnitType.Pixel));
            cards.Put(Card(results[i]), i / columns, i % columns);
        }
    }

    Control Card(Note n)
    {
        bool list = data.ListView, dark = n.Colour == Palette.Charcoal;
        var grid = new Grid { Background = Clear };
        var face = new Border
        {
            Background = Paint(Palette.Paper[n.Colour]),
            CornerRadius = new CornerRadius(14),
            BorderBrush = Edge(dark),
            BorderThickness = new Thickness(1),
            Child = grid,
            Cursor = new Cursor(StandardCursorType.Hand)
        }.Pad(8, list ? 5 : 8, 8, list ? 5 : 8);
        face.PointerEntered += (_, _) => face.BorderBrush = Sub(dark);
        face.PointerExited += (_, _) => face.BorderBrush = Edge(dark);
        grid.PointerReleased += (_, e) => { if (!e.Handled && e.InitialPressMouseButton == MouseButton.Left) session.Open(n); };
        bool bodyOnly = string.IsNullOrWhiteSpace(n.Title) && (n.Heading.Length > 24 || Editor.IsList(n.Body));
        if (!bodyOnly)
        {
            var title = Txt(n.Heading, list ? 17 : 20, Ink(dark), Heading);
            title.FontWeight = FontWeight.Medium;
            title.VerticalAlignment = VerticalAlignment.Top;
            grid.Put(title.Pad(20, 14, list ? 240 : 52));
        }
        string text = bodyOnly ? n.Body.Trim() : n.Preview;
        var preview = Txt(text, list ? 14 : 14.5, Ink(dark));
        preview.TextWrapping = TextWrapping.Wrap;
        preview.MaxLines = list ? (bodyOnly ? 2 : 1) : bodyOnly ? 6 : 5;
        preview.LineHeight = 21;
        preview.VerticalAlignment = VerticalAlignment.Top;
        if (n.Formatting?.Count > 0 && text.Length > 0)
        {
            int start = n.Body.TrimEnd().Length - text.Length;
            int end = Math.Min(start + text.Length, start + 800);
            if (end < n.Body.Length && char.IsLowSurrogate(n.Body[end])) end++;
            preview.Text = null;
            foreach (var r in n.Formatting)
            {
                int lo = Math.Max(start, r.Start), hi = Math.Min(end, r.Start + r.Length);
                if (lo >= hi) continue;
                if (lo > start) preview.Inlines.Add(new Run(n.Body[start..lo]));
                var run = new Run(n.Body[lo..hi]);
                if (r.Style.HasFlag(TextStyle.Bold)) run.FontWeight = FontWeight.Bold;
                if (r.Style.HasFlag(TextStyle.Italic)) run.FontStyle = FontStyle.Italic;
                if (r.Style.HasFlag(TextStyle.Underline)) run.TextDecorations = TextDecorations.Underline;
                if (r.Style.HasFlag(TextStyle.Code)) run.FontFamily = Mono;
                if (r.Style.HasFlag(TextStyle.Subheading)) run.FontSize = 17;
                preview.Inlines.Add(run); start = hi;
            }
            if (start < end) preview.Inlines.Add(new Run(n.Body[start..end]));
        }
        grid.Put(preview.Pad(20, bodyOnly ? 17 : list ? 43 : 52, list ? 248 : bodyOnly ? 46 : 18, list ? 8 : 48));
        var pin = Tool("pin", n.Pinned ? "Unpin" : "Pin on top", () => session.Pin(n), dark, 32, n.Pinned);
        var actions = Row();
        if (!list) { pin.VerticalAlignment = VerticalAlignment.Top; grid.Put(pin.Right().Pad(0, 11, 12)); }
        var tag = n.Tags.Count == 0 ? Tool("tag", "Add tags", () => Assign(this, n), dark) :
            Btn(Row(Art.Icon("tag", Ink(dark), 15), Txt(n.Tags[0] + (n.Tags.Count > 1 ? " +" + (n.Tags.Count - 1) : ""), 12, Ink(dark)).Pad(5)),
            "Edit tags", () => Assign(this, n), h: 28);
        tag.MaxWidth = list ? 99 : 125;
        if (n.Tags.Count > 0) { tag.Background = Tint(dark); tag.Padding = new Thickness(8, 0); }
        if (list || n.Tags.Count == 0) actions.Children.Add(tag);
        if (list) actions.Children.Add(pin);
        actions.Children.Add(Tool(n.Open ? "desktop" : "out", n.Open ? "Bring to front" : "Pop out", () => session.Open(n), dark, 32, n.Open, 17));
        actions.Children.Add(Tool("more", "Note options", () => Options(n), dark));
        actions.VerticalAlignment = list ? VerticalAlignment.Center : VerticalAlignment.Bottom;
        grid.Put(actions.Right().Pad(0, 0, 12, list ? 0 : 10));
        Control info = n.Tags.Count == 0 ? Txt(Age(n.Edited), 12.5, Sub(dark)) : list ? null : tag;
        if (info != null)
        {
            info.VerticalAlignment = list ? VerticalAlignment.Center : VerticalAlignment.Bottom;
            grid.Put(list ? info.Right().Pad(0, 0, 148) : info.Left().Pad(20, 0, 0, n.Tags.Count > 0 ? 12 : 18));
        }
        return face;
    }
}

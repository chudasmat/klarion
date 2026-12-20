namespace Klarion;

internal sealed class Sticky : Window
{
    readonly Session session;
    readonly Note note;
    readonly Grid layout = Rows("42,Auto,42,*,Auto,46");
    readonly Border sheet = new() { CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1) };
    readonly Grid top = new(), bottom = new(), opacity = new() { Height = 38, IsVisible = false };
    readonly TextBox title;
    public readonly Editor Editor;
    bool night => note.Colour == Palette.Charcoal;

    public Sticky(Session session, Note note)
    {
        this.session = session;
        this.note = note;
        Init(this, night);
        Title = "Sticky note · Klarion";
        Background = Clear;
        WindowDecorations = WindowDecorations.None;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
        MinWidth = 290; MinHeight = 218;
        Width = double.IsFinite(note.Width) ? Math.Clamp(note.Width, MinWidth, 2000) : 310;
        Height = double.IsFinite(note.Height) ? Math.Clamp(note.Height, MinHeight, 1500) : 310;
        sheet.Child = layout;
        sheet.Opacity = note.Opacity / 100d;
        Content = sheet;
        layout.Put(top);
        layout.Put(opacity.Pad(16, 0, 16), 1);
        title = new TextBox
        {
            Text = note.Title,
            PlaceholderText = "Title",
            Background = Clear,
            BorderThickness = new Thickness(0),
            FontFamily = Heading,
            FontSize = 22,
            FontWeight = FontWeight.Medium,
            Padding = new Thickness(0),
            VerticalContentAlignment = VerticalAlignment.Center
        };
        title.Classes.Add("clear");
        title.TextChanged += (_, _) => { if (note.Title != (title.Text ?? "")) { note.Title = title.Text ?? ""; Edited(); } };
        layout.Put(title.Pad(16, 0, 15), 2);
        Editor = new Editor(note, night, () => session.Changed());
        layout.Put(Editor.Pad(16, 2, 12, 5), 3);
        Editor.Toolbar.HorizontalAlignment = HorizontalAlignment.Center;
        layout.Put(Editor.Toolbar, 4);
        layout.Put(bottom, 5);
        Drag(this, top);
        Drag(this, bottom);
        RefreshBar();
        AddHandler(KeyDownEvent, Keys, RoutingStrategies.Tunnel);
        ShownPosition();
        Opened += (_, _) =>
        {
            PositionChanged += (_, _) => Remember();
            SizeChanged += (_, _) => Remember();
            Remember();
        };
    }

    void ShownPosition()
    {
        var screen = Screens.ScreenFromWindow(session.Board) ?? Screens.Primary;
        if (screen == null) return;
        int i = session.Stickies.Count;
        var a = screen.WorkingArea;
        int x = (int)(note.Left.HasValue ? note.Left.Value * screen.Scaling :
            (i % 2 == 0 ? a.Right - Width * screen.Scaling - 16 : a.X + 16) + i / 4 * 30);
        int y = (int)(note.Top.HasValue ? note.Top.Value * screen.Scaling : a.Y + 20 + i / 2 * Height * screen.Scaling);
        a = (Screens.ScreenFromPoint(new PixelPoint(x + 32, y + 20)) ?? screen).WorkingArea;
        Position = new PixelPoint(Math.Clamp(x, a.X, Math.Max(a.X, a.Right - (int)(Width * screen.Scaling))),
            Math.Clamp(y, a.Y, Math.Max(a.Y, a.Bottom - (int)(Height * screen.Scaling))));
    }

    void Remember()
    {
        if (session.Quitting || WindowState != WindowState.Normal || !IsVisible) return;
        note.Width = Bounds.Width; note.Height = Bounds.Height;
        note.Left = Position.X / DeskScale; note.Top = Position.Y / DeskScale;
        session.Changed(false);
    }
    double DeskScale => (Screens.ScreenFromWindow(session.Board) ?? Screens.Primary)?.Scaling ?? 1;
    void Edited() { note.Changed(); session.Changed(); }

    void Options(bool shade)
    {
        Editor.Toolbar.IsVisible = !shade && !Editor.Toolbar.IsVisible;
        opacity.IsVisible = shade && !opacity.IsVisible;
        RefreshBar();
        Editor.Focus();
        Editor.Refresh();
    }

    public void RefreshBar()
    {
        Topmost = note.Pinned;
        RequestedThemeVariant = night ? ThemeVariant.Dark : ThemeVariant.Light;
        sheet.Background = Paint(Palette.Paper[note.Colour]);
        sheet.BorderBrush = Edge(night);
        title.Foreground = Ink(night);
        title.CaretBrush = Ink(night);
        title.PlaceholderForeground = Sub(night);
        top.Children.Clear();
        bottom.Children.Clear();
        top.Background = bottom.Background = Clear;
        top.Put(Row(Tool("plus", "New note", () => session.New(), night),
            Tool("grid", "My notes", session.ShowLibrary, night),
            Tool("tag", "Edit tags", () => session.Board.Assign(this, note), night, 30, note.Tags.Count > 0)).Left().Pad(6));
        if (session.Data.Invisible) top.Put(Art.Icon("hidden", Sub(night), 15).Left().Pad(105));
        top.Put(Art.Icon("grip", Sub(night), 20));
        top.Put(Row(Tool("opacity", "Window opacity", () => Options(true), night, 32, opacity.IsVisible),
            Tool("pin", note.Pinned ? "Unpin" : "Pin on top", () => session.Pin(note), night, 32, note.Pinned),
            Tool("close", "Close note", Close, night)).Right().Pad(0, 0, 6));
        top.Put(new Border { Height = 1, Background = Edge(night), VerticalAlignment = VerticalAlignment.Bottom }.Pad(12, 0, 12));
        opacity.Children.Clear();
        var percent = opacity.Put(Txt(note.Opacity + "%", 13, Ink(night)).Right());
        opacity.Put(Txt("Opacity", 13, Ink(night), strong: true).Left());
        opacity.Put(OpacityBar(note.Opacity, v => { note.Opacity = v; sheet.Opacity = v / 100d; percent.Text = v + "%"; Edited(); }).Pad(64, 0, 48));
        bottom.Put(Colours(note.Colour, i =>
        {
            note.Colour = i;
            Editor.Recolour(night);
            RefreshBar();
            Edited();
        }, 25).Left().Pad(9));
        var more = Tool("more", "Format text", () => Options(false), night, 32, Editor.Toolbar.IsVisible);
        more.Focusable = false;
        bottom.Put(Row(more, Tool("trash", "Delete note", () => session.Delete(note, this), night, 30)).Right().Pad(0, 0, 13));
        var grip = new Border
        {
            Width = 16,
            Height = 16,
            Child = Art.Icon("resize", Sub(night), 12),
            Background = Clear,
            Cursor = new Cursor(StandardCursorType.BottomRightCorner),
            VerticalAlignment = VerticalAlignment.Bottom
        };
        grip.PointerPressed += (_, e) => { BeginResizeDrag(WindowEdge.SouthEast, e); e.Handled = true; };
        bottom.Put(grip.Right());
    }

    void Keys(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            opacity.IsVisible = Editor.Toolbar.IsVisible = false;
            RefreshBar(); Editor.Focus();
        }
        else if (title.IsFocused && e.Key == Key.Enter) Editor.Focus();
        else if (Primary(e.KeyModifiers) && e.Key == Key.P) session.Pin(note);
        else if (Primary(e.KeyModifiers) && e.Key == Key.W) Close();
        else { session.Keys(e); return; }
        e.Handled = true;
    }
}

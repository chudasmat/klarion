using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shell;

namespace Klarion
{
    internal sealed class Sticky : Window
    {
        readonly Note note;
        readonly Session session;
        readonly Border paper = new Border { CornerRadius = new CornerRadius(13), BorderThickness = new Thickness(1) };
        readonly Button pin, shade, more, tags;
        readonly TextBox title;
        readonly NoteEditor body;
        readonly Grid layout = Ui.Rows(42, 0, 42, -1, 0, 46);
        readonly Grid opacityRow = Ui.Rows(36);
        readonly FrameworkElement hidden = Art.Icon("hidden", 15, "PaperTime");
        bool positioned;

        internal Sticky(Session session, Note note)
        {
            this.session = session;
            this.note = note;
            Title = "Sticky note · Klarion";
            Icon = Ui.Logo;
            Desktop.Frame(this, true);
            FontFamily = Ui.BodyFont;
            Background = Brushes.Transparent;
            MinWidth = 283;
            MinHeight = 218;
            Topmost = note.Pinned;
            Opacity = note.Opacity / 100d;
            Place();
            var outer = new Grid { Background = Brushes.Transparent };
            Content = outer;
            var shadow = new Border { CornerRadius = paper.CornerRadius, Background = Brushes.Black,
                Effect = new DropShadowEffect { Direction = 270, ShadowDepth = 2, BlurRadius = 9, Opacity = .24 } };
            outer.Add(shadow, 0, 5, 5, 5, 5);
            outer.Add(paper, 0, 5, 5, 5, 5);
            outer.Add(layout, 0, 6, 6, 6, 6);
            paper.Tint(Border.BorderBrushProperty, "PaperEdge");
            ApplyPaper();

            var bar = layout.Add(new Grid { Background = Brushes.Transparent }, 0);
            var add = Ui.Tool("plus", "New note  (Ctrl+N)", delegate { session.New(); }, 32, 21);
            var library = Ui.Tool("grid", "My notes  (Ctrl+L)", session.ShowLibrary, 32, 18);
            tags = Ui.Tool("tag", "Edit note tags", delegate { session.EditTags(this, note); }, 30, 17);
            RefreshTags();
            bar.Add(Ui.Row(add, library, tags, hidden.Space(2)).Left(), 0, 6);
            bar.Add(Art.Icon("grip", 20, "PaperGrip").Middle(), 0);
            shade = Ui.Tool("opacity", "Window opacity", delegate { Options(true); }, 32, 18);
            pin = Ui.Tool("pin", "Pin on top", delegate { session.Pin(note); }, 32, 19);
            var close = Ui.Tool("close", "Close note and keep it in My notes  (Ctrl+W)", Close, 32, 19);
            bar.Add(Ui.Row(shade, pin, close).Right(), 0, 0, 0, 6);
            bar.Add(new Border { Height = 1, VerticalAlignment = VerticalAlignment.Bottom }
                .Tint(Border.BackgroundProperty, "PaperEdge"), 0, 12, 0, 12);
            Ui.Drag(this, bar);
            RefreshPin();
            RefreshPrivacy();

            layout.Add(opacityRow, 1, 16, 2, 16);
            opacityRow.Visibility = Visibility.Collapsed;
            opacityRow.Add(Ui.Text("Opacity", 13, Ui.Ink, true).Left(), 0);
            var opacity = opacityRow.Add(new Slider { Value = note.Opacity }, 0, 63, 0, 50);
            AutomationProperties.SetName(opacity, "Window opacity");
            var percent = opacityRow.Add(Ui.Text(note.Opacity + "%", 13).Right(), 0);
            opacity.ValueChanged += delegate {
                note.Opacity = (int)opacity.Value;
                percent.Text = note.Opacity + "%";
                Opacity = note.Opacity / 100d;
                Edited();
            };
            title = new TextBox { FontFamily = Ui.TitleFont, FontWeight = FontWeights.Medium, FontSize = 22,
                VerticalContentAlignment = VerticalAlignment.Center, Text = note.Title, IsUndoEnabled = true };
            body = new NoteEditor(note, Edited);
            layout.Add(Ui.Field(title, "Title", "PaperHint"), 2, 15, 0, 15);
            layout.Add(Ui.Field(body, "Write a note…", "PaperHint", () => note.Body.Length > 0), 3, 15, 0, 13, 4);
            layout.Add(body.Toolbar.Middle(), 4, 0, 3, 0, 2);
            title.TextChanged += delegate { note.Title = title.Text; Edited(); };
            title.PreviewKeyDown += delegate(object s, KeyEventArgs e) {
                if (e.Key == Key.Return) { FocusBody(); e.Handled = true; }
            };
            var bottom = layout.Add(new Grid(), 5);
            var palette = new Palette(note.Colour, delegate(int choice) {
                note.Colour = choice;
                ApplyPaper();
                Edited();
            }, 26);
            bottom.Add(new Viewbox { Child = palette, StretchDirection = StretchDirection.DownOnly }
                .Left(), 0, 11, 0, 78);
            more = Ui.Tool("more", "Format text", delegate { Options(false); });
            more.Focusable = false;
            var remove = Ui.Tool("trash", "Delete note", delegate { session.Delete(note, this); }, 30, 17);
            bottom.Add(Ui.Row(more, remove).Right(), 0, 0, 0, 12);
            var grip = new Border { Width = 17, Height = 17, Background = Brushes.Transparent,
                Child = Art.Icon("resize", 12, "PaperGrip"), VerticalAlignment = VerticalAlignment.Bottom };
            WindowChrome.SetResizeGripDirection(grip, ResizeGripDirection.BottomRight);
            bottom.Add(grip.Right(), 0);
            SizeChanged += delegate { Remember(); };
            LocationChanged += delegate { Remember(); };
            Loaded += delegate { positioned = true; Remember(); };
            Closed += delegate { session.Closed(note); };
            PreviewKeyDown += Shortcuts;
        }

        internal void FocusBody() { body.Focus(); }

        internal void RefreshTags()
        {
            tags.Tint(BackgroundProperty, note.Tags.Count == 0 ? "#00000000" : "PaperActive");
            tags.ToolTip = note.Tags.Count == 0 ? "Add tags" : "Edit tags (" + note.Tags.Count + ")";
        }

        void ApplyPaper()
        {
            Theme.Apply(this, note.Colour == Palette.Charcoal);
            paper.Background = Ui.Brush(Palette.Paper[note.Colour]);
        }

        internal void RefreshPin()
        {
            Topmost = note.Pinned;
            pin.Content = Art.Icon("pin", 19, Ui.Ink, Topmost);
            pin.Tint(BackgroundProperty, Topmost ? "PaperActive" : "#00000000");
            pin.ToolTip = Topmost ? "Unpin  (Ctrl+P)" : "Pin on top  (Ctrl+P)";
            AutomationProperties.SetName(pin, (string)pin.ToolTip);
        }

        internal void RefreshPrivacy()
        {
            hidden.Visibility = session.Data.Invisible ? Visibility.Visible : Visibility.Collapsed;
            hidden.ToolTip = "Invisibility is on";
        }

        void Options(bool opacity)
        {
            bool showOpacity = opacity && opacityRow.Visibility != Visibility.Visible;
            bool showFormat = !opacity && body.Toolbar.Visibility != Visibility.Visible;
            opacityRow.Visibility = showOpacity ? Visibility.Visible : Visibility.Collapsed;
            body.Toolbar.Visibility = showFormat ? Visibility.Visible : Visibility.Collapsed;
            shade.Tint(BackgroundProperty, showOpacity ? "PaperActive" : "#00000000");
            more.Tint(BackgroundProperty, showFormat ? "PaperActive" : "#00000000");
            if (showFormat) body.Focus();
        }

        void Edited()
        {
            note.Changed();
            session.Changed();
        }

        void Shortcuts(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                if (opacityRow.IsVisible) Options(true);
                else if (body.Toolbar.IsVisible) Options(false);
                else FocusBody();
                e.Handled = true;
            }
            if (Keyboard.Modifiers != ModifierKeys.Control) return;
            if (e.Key == Key.N) session.New();
            else if (e.Key == Key.L) session.ShowLibrary();
            else if (e.Key == Key.P) session.Pin(note);
            else if (e.Key == Key.W) Close();
            else if (e.Key == Key.Q) session.Quit();
            else if (e.Key == Key.S) session.Flush();
            else return;
            e.Handled = true;
        }

        void Place()
        {
            var board = session.Board;
            var centre = board.WindowState == WindowState.Normal ? new Point(board.Left + board.Width / 2, board.Top + board.Height / 2)
                : new Point(SystemParameters.WorkArea.Width / 2, SystemParameters.WorkArea.Height / 2);
            bool saved = note.Left.HasValue && note.Top.HasValue;
            var area = saved ? Desktop.WorkArea(note.Left.Value + 40, note.Top.Value + 25) :
                Desktop.WorkArea(centre.X, centre.Y);
            Width = Desktop.Clamp(note.Width, MinWidth, area.Width);
            Height = Desktop.Clamp(note.Height, MinHeight, area.Height);
            double x, y;
            if (saved) { x = note.Left.Value; y = note.Top.Value; }
            else
            {
                // Fill the edges first, leaving the library accessible in the middle.
                double start = area.Top + 12;
                if (board.IsVisible && board.WindowState == WindowState.Normal &&
                    (area.Right - Width - 10 < board.Left + board.Width || area.Left + Width + 10 > board.Left) &&
                    start + Height > board.Top && board.Top + 54 + Height < area.Bottom)
                    start = board.Top + 54;
                int rows = Math.Max(1, (int)((area.Bottom - start - 4) / Height));
                x = y = 0;
                for (int i = 0; i < session.Windows.Count + 1; i++)
                {
                    int column = i / rows;
                    double offset = (column / 2) * 38;
                    x = column % 2 == 0 ? area.Right - Width - 10 - offset : area.Left + 10 + offset;
                    y = start + (i % rows) * Height + offset % (Height / 2);
                    if (!session.Windows.Values.Any(w => Math.Abs(x - w.Left) < 30 && Math.Abs(y - w.Top) < 30))
                        break;
                }
            }
            Left = Desktop.Clamp(x, area.Left, area.Right - Width);
            Top = Desktop.Clamp(y, area.Top, area.Bottom - Height);
        }

        void Remember()
        {
            if (!positioned || WindowState != WindowState.Normal || session.Quitting) return;
            if (note.Left == Left && note.Top == Top && note.Width == Width && note.Height == Height) return;
            note.Left = Left;
            note.Top = Top;
            note.Width = Width;
            note.Height = Height;
            session.Changed(false);
        }
    }
}

global using Avalonia;
global using Avalonia.Controls;
global using Avalonia.Controls.Primitives;
global using Avalonia.Input;
global using Avalonia.Interactivity;
global using Avalonia.Layout;
global using Avalonia.Media;
global using Avalonia.Styling;
global using Avalonia.Threading;
global using static Klarion.Ui;
using Avalonia.Automation;
using Avalonia.Platform;

namespace Klarion;

internal static class Palette
{
    internal const int Count = 8, Charcoal = 7;
    internal static readonly string[] Paper = ["#FFEDA4", "#FFCFB2", "#C0EED8", "#C3E4FE", "#E0D5FF", "#FFD1DF", "#F8F6F0", "#2B2C32"];
    internal static readonly string[] Dots = ["#FFDA53", "#FFA875", "#72D9AE", "#80C5FF", "#B69BFF", "#FF91B5", "#FFFFFF", "#24252A"];
    internal static readonly string[] Names = ["Butter", "Peach", "Mint", "Sky", "Lavender", "Rose", "Chalk", "Charcoal"];
}

internal static class Ui
{
    public static readonly FontFamily Body = new("avares://Klarion/fonts#Instrument Sans");
    public static readonly FontFamily Heading = new("avares://Klarion/fonts#Oswald");
    public static readonly FontFamily Page = new("avares://Klarion/fonts#Vollkorn");
    public static readonly FontFamily Mono = new(OperatingSystem.IsWindows() ? "Consolas" : OperatingSystem.IsMacOS() ? "Menlo" : "DejaVu Sans Mono");
    public static readonly IBrush Clear = Brushes.Transparent;
    public static IBrush Paint(string color) => Brush.Parse(color);
    public static IBrush Ink(bool dark) => Paint(dark ? "#F5F4F2" : "#252528");
    public static IBrush Sub(bool dark) => Paint(dark ? "#BEBFC8" : "#626267");
    public static IBrush Edge(bool dark) => Paint(dark ? "#34FFFFFF" : "#1B171421");
    public static IBrush Tint(bool dark) => Paint(dark ? "#30FFFFFF" : "#1C302323");
    public static IBrush Surface(bool dark) => Paint(dark ? "#25262C" : "#FFFFFF");
    public static IBrush Base(bool dark) => Paint(dark ? "#191A1E" : "#FAFAF8");
    public static bool Primary(KeyModifiers mods) => mods.HasFlag(OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control);
    public static TextBlock Txt(string text, double size, IBrush color, FontFamily family = null, bool strong = false)
        => new()
        {
            Text = text,
            Foreground = color,
            FontFamily = family ?? Body,
            FontSize = size,
            FontWeight = strong ? FontWeight.SemiBold : FontWeight.Normal,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
    public static StackPanel Row(params Control[] items)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (var item in items) row.Children.Add(item);
        return row;
    }
    public static T Pad<T>(this T c, double l, double t = 0, double r = 0, double b = 0) where T : Control
    { c.Margin = new Thickness(l, t, r, b); return c; }
    public static T Right<T>(this T c) where T : Control
    { c.HorizontalAlignment = HorizontalAlignment.Right; return c; }
    public static T Left<T>(this T c) where T : Control
    { c.HorizontalAlignment = HorizontalAlignment.Left; return c; }
    public static Grid Rows(string sizes) => new() { RowDefinitions = new RowDefinitions(sizes) };
    public static T Put<T>(this Grid panel, T c, int row = 0, int col = 0) where T : Control
    { Grid.SetRow(c, row); Grid.SetColumn(c, col); panel.Children.Add(c); return c; }
    public static Button Btn(Control child, string label, Action click, double w = double.NaN, double h = 32, bool tip = true)
    {
        var b = new Button
        {
            Content = child,
            Background = Clear,
            Width = w,
            Height = h,
            Padding = new Thickness(0),
            CornerRadius = new CornerRadius(8),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        b.Classes.Add("flat");
        AutomationProperties.SetName(b, label);
        if (tip) ToolTip.SetTip(b, label);
        b.Click += (_, e) => { e.Handled = true; click(); };
        return b;
    }
    public static Button Tool(string icon, string label, Action click, bool dark, double width = 32, bool active = false, double size = 18)
    {
        var b = Btn(Art.Icon(icon, Ink(dark), size, active && icon == "pin"), label, click, width);
        if (active) b.Background = Tint(dark);
        return b;
    }
    public static Button ActionButton(string text, Action click, bool dark, bool primary = false, string icon = null)
    {
        var fg = primary ? Paint(dark ? "#242316" : "#FFFFFF") : Ink(dark);
        var label = Txt(text, 14, fg, strong: true);
        var b = Btn(icon == null ? label : Row(Art.Icon(icon, fg, 19), label.Pad(6)), text, click, h: 38, tip: false);
        b.Padding = new Thickness(14, 0);
        b.Background = primary ? Paint(dark ? "#FFDF75" : "#252528") : Tint(dark);
        return b;
    }
    public static StackPanel Colours(int selected, Action<int> choose, double width = 26)
    {
        var row = Row();
        for (int i = 0; i < Palette.Count; i++)
        {
            int id = i;
            var circle = new Border
            {
                Background = Paint(Palette.Dots[i]),
                BorderBrush = Paint("#45757580"),
                BorderThickness = new Thickness(1),
                Width = width - 5,
                Height = width - 5,
                CornerRadius = new CornerRadius(width)
            };
            if (selected == id) circle.Child = Art.Icon("check", Ink(i == 7), 14);
            row.Children.Add(Btn(circle, Palette.Names[i], () => choose(id), width, width));
        }
        return row;
    }
    public static Slider OpacityBar(int initial, Action<int> change)
    {
        var bar = new Slider { Minimum = 20, Maximum = 100, Value = initial, TickFrequency = 1, IsSnapToTickEnabled = true, MinHeight = 20 };
        AutomationProperties.SetName(bar, "Window opacity");
        bar.ValueChanged += (_, _) => change((int)bar.Value);
        return bar;
    }
    public static void Init(Window w, bool dark)
    {
        using var stream = AssetLoader.Open(new Uri("avares://Klarion/assets/Klarion.png"));
        w.Icon = new WindowIcon(stream);
        w.FontFamily = Body;
        w.RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light;
        w.Background = Base(dark);
        w.Foreground = Ink(dark);
    }
    public static void Drag(Window w, Control surface)
    {
        surface.PointerPressed += (_, e) =>
        {
            if (!e.Handled && e.GetCurrentPoint(surface).Properties.IsLeftButtonPressed)
                w.BeginMoveDrag(e);
        };
    }
    public static string Age(long ms)
    {
        var dt = DateTimeOffset.FromUnixTimeMilliseconds(ms).LocalDateTime;
        var elapsed = DateTime.Now - dt;
        if (elapsed.TotalMinutes < 1) return "Just now";
        if (elapsed.TotalMinutes < 60) return (int)elapsed.TotalMinutes + " min ago";
        return dt.ToString(dt.Date == DateTime.Today ? "HH:mm" : "d MMM");
    }
}

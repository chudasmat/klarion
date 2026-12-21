using System;
using System.Collections.Generic;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Klarion
{
    internal static class Ui
    {
        internal const string Ink = "Ink", Muted = "Muted", Edge = "Edge";
        internal static FontFamily BodyFont, TitleFont, PageFont;
        static readonly Dictionary<string, SolidColorBrush> Brushes = new Dictionary<string, SolidColorBrush>();
        internal static BitmapFrame Logo;

        internal static void Initialise()
        {
            var asm = Assembly.GetExecutingAssembly();
            using (var stream = asm.GetManifestResourceStream("Theme.xaml"))
                Application.Current.Resources = (ResourceDictionary)XamlReader.Load(stream);
            var root = new Uri("pack://application:,,,/");
            BodyFont = new FontFamily(root, "./fonts/#Instrument Sans");
            TitleFont = new FontFamily(root, "./fonts/#Oswald");
            PageFont = new FontFamily(root, "./fonts/#Vollkorn");
            using (var stream = asm.GetManifestResourceStream("Klarion.ico"))
            {
                var decoder = new IconBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                Logo = decoder.Frames[decoder.Frames.Count - 1];
            }
        }

        internal static SolidColorBrush Brush(string hex)
        {
            SolidColorBrush value;
            if (!Brushes.TryGetValue(hex, out value))
            {
                value = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
                value.Freeze();
                Brushes.Add(hex, value);
            }
            return value;
        }

        internal static TextBlock Text(string value, double size = 14, string colour = Ink, bool bold = false)
        {
            return new TextBlock { Text = value, FontSize = size,
                FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
                VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis }
                .Tint(TextBlock.ForegroundProperty, colour);
        }

        internal static TextBlock PageTitle(string value, double size)
        {
            var text = Text(value, size);
            text.FontFamily = PageFont;
            return text;
        }

        internal static TextBlock Heading(string value, double size)
        {
            var text = Text(value, size);
            text.FontFamily = TitleFont;
            text.FontWeight = FontWeights.Medium;
            return text;
        }

        internal static StackPanel Row(params UIElement[] children)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            foreach (var child in children) row.Children.Add(child);
            return row;
        }

        internal static Grid Rows(params double[] sizes)
        {
            var grid = new Grid();
            foreach (var size in sizes)
                grid.RowDefinitions.Add(new RowDefinition { Height = size < 0 ? new GridLength(1, GridUnitType.Star)
                    : size == 0 ? GridLength.Auto : new GridLength(size) });
            return grid;
        }

        internal static T Add<T>(this Grid grid, T child, int row, double left = 0, double top = 0,
            double right = 0, double bottom = 0) where T : FrameworkElement
        {
            child.Margin = new Thickness(left, top, right, bottom);
            Grid.SetRow(child, row);
            grid.Children.Add(child);
            return child;
        }

        internal static T Right<T>(this T child) where T : FrameworkElement
        { child.HorizontalAlignment = HorizontalAlignment.Right; return child; }
        internal static T Left<T>(this T child) where T : FrameworkElement
        { child.HorizontalAlignment = HorizontalAlignment.Left; return child; }
        internal static T Middle<T>(this T child) where T : FrameworkElement
        { child.HorizontalAlignment = HorizontalAlignment.Center; return child; }
        internal static T Space<T>(this T child, double left, double right = 0) where T : FrameworkElement
        { child.Margin = new Thickness(left, 0, right, 0); return child; }

        internal static Button Button(object child, string label, Action action, double width = Double.NaN, double height = 32)
        {
            var button = new Button { Content = child, Width = width, Height = height, VerticalAlignment = VerticalAlignment.Center };
            AutomationProperties.SetName(button, label);
            button.Click += delegate(object sender, RoutedEventArgs args) { args.Handled = true; action(); };
            return button;
        }

        internal static Button Tool(string key, string label, Action action, double width = 32,
            double size = 18, string colour = Ink)
        {
            var button = Button(Art.Icon(key, size, colour), label, action, width);
            button.ToolTip = label;
            return button;
        }

        internal static Button LabelButton(string label, Action action, string icon = null, bool primary = false)
        {
            string colour = primary ? "OnPrimary" : Ink;
            var text = Text(label, 14, colour, true);
            var content = icon == null ? Row(text) : Row(Art.Icon(icon, 18, colour), text.Space(7));
            var b = Button(content, label, action, Double.NaN, 38);
            b.Padding = new Thickness(15, 0, 15, 0);
            if (primary) b.Tint(Control.BackgroundProperty, "Primary");
            return b;
        }

        internal static Border Divider()
        { return new Border { Width = 1, Height = 18 }.Tint(Border.BackgroundProperty, Edge).Space(10, 10); }

        internal static Grid Field(TextBox input, string placeholder, string hintColour = "Hint")
        {
            return Field(input, placeholder, hintColour, () => input.Text.Length > 0);
        }

        internal static Grid Field(System.Windows.Controls.Primitives.TextBoxBase input, string placeholder,
            string hintColour, Func<bool> hasText)
        {
            AutomationProperties.SetName(input, placeholder);
            var grid = new Grid();
            var hint = Text(placeholder, input.FontSize, hintColour);
            if (input.ReadLocalValue(Control.FontFamilyProperty) != DependencyProperty.UnsetValue)
                hint.FontFamily = input.FontFamily;
            hint.FontWeight = input.FontWeight;
            hint.Margin = new Thickness(2, 0, 0, 0);
            hint.VerticalAlignment = input.VerticalContentAlignment;
            hint.IsHitTestVisible = false;
            hint.Visibility = hasText() ? Visibility.Collapsed : Visibility.Visible;
            input.TextChanged += delegate { hint.Visibility = hasText() ? Visibility.Collapsed : Visibility.Visible; };
            grid.Children.Add(hint);
            grid.Children.Add(input);
            return grid;
        }

        internal static void Drag(Window window, UIElement surface, Action doubleClick = null)
        {
            surface.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                if (e.ClickCount == 2 && doubleClick != null) doubleClick();
                else if (e.LeftButton == MouseButtonState.Pressed) window.DragMove();
                e.Handled = true;
            };
        }

        internal static string Time(long millis)
        {
            DateTime edited = DateTimeOffset.FromUnixTimeMilliseconds(millis).LocalDateTime;
            var age = DateTime.Now - edited;
            if (age.TotalSeconds < 60) return "Just now";
            if (age.TotalMinutes < 60) return (int)age.TotalMinutes + " min ago";
            if (edited.Date == DateTime.Today) return "Today, " + edited.ToString("HH:mm");
            if (edited.Date == DateTime.Today.AddDays(-1)) return "Yesterday";
            return edited.ToString(edited.Year == DateTime.Now.Year ? "d MMM" : "d MMM yyyy");
        }
    }

    internal sealed class Palette : StackPanel
    {
        internal const int Charcoal = 7;
        internal static readonly string[] Paper = { "#FFEDA4", "#FFCFB2", "#C0EED8", "#C3E4FE", "#E0D5FF", "#FFD1DF", "#F8F6F0", "#2B2C32" };
        internal static int Count { get { return Paper.Length; } }
        static readonly string[] Swatches = { "#FFDA53", "#FFA875", "#72D9AE", "#80C5FF", "#B69BFF", "#FF91B5", "#FFFFFF", "#24252A" };
        static readonly string[] Names = { "Butter", "Peach", "Mint", "Sky", "Lavender", "Rose", "Chalk", "Charcoal" };
        readonly List<Grid> dots = new List<Grid>();

        internal Palette(int selected, Action<int> choose, int size = 28)
        {
            Orientation = Orientation.Horizontal;
            VerticalAlignment = VerticalAlignment.Center;
            for (int i = 0; i < Count; i++)
            {
                int index = i;
                var dot = new Grid { Width = size - 5, Height = size - 5 };
                dot.Children.Add(new Ellipse { Fill = Ui.Brush(Swatches[i]),
                    Stroke = Ui.Brush(i == Charcoal ? "#898A92" : "#292E2420"), StrokeThickness = 1 });
                dot.Children.Add(Art.Icon("check", size * .5, i == Charcoal ? "#FFFFFF" : "#252528"));
                var b = Ui.Button(dot, Names[i], delegate { Select(index); choose(index); }, size, size);
                b.ToolTip = Names[i];
                Children.Add(b);
                dots.Add(dot);
            }
            Select(selected);
        }

        internal void Select(int index)
        {
            for (int i = 0; i < Count; i++)
            {
                dots[i].Children[1].Visibility = index == i ? Visibility.Visible : Visibility.Collapsed;
                AutomationProperties.SetItemStatus(Children[i], index == i ? "Selected" : "");
            }
        }
    }
}

using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Klarion
{
    internal sealed partial class Board
    {
        void ShowHome()
        {
            if (preferences == null) return;
            shell.Children.Remove(preferences);
            preferences = null;
            home.Visibility = Visibility.Visible;
            settings.Background = Brushes.Transparent;
            Rebuild();
        }

        static Button Switch(string label, Func<bool> get, Action<bool> set)
        {
            var dot = new Ellipse { Width = 16, Height = 16, Fill = Brushes.White, Margin = new Thickness(3) };
            var track = new Border { Width = 42, Height = 22, CornerRadius = new CornerRadius(11), Child = dot };
            Button toggle = null;
            Action reflect = delegate {
                bool on = get();
                track.Tint(Border.BackgroundProperty, on ? "SwitchOn" : "SwitchOff");
                dot.Tint(Shape.FillProperty, on ? "Thumb" : "#FFFFFF");
                dot.HorizontalAlignment = on ? HorizontalAlignment.Right : HorizontalAlignment.Left;
                AutomationProperties.SetItemStatus(toggle, on ? "On" : "Off");
            };
            toggle = Ui.Button(track, label, delegate { set(!get()); reflect(); }, 50);
            reflect();
            return toggle;
        }

        static Grid Setting(string title, string description, UIElement control, double reserve, bool line = true, string icon = null)
        {
            var item = new Grid { MinHeight = 56 };
            var details = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            details.Children.Add(Ui.Text(title, 15, Ui.Ink, true));
            if (description != null)
            {
                var hint = Ui.Text(description, 13.5, Ui.Muted);
                hint.TextWrapping = TextWrapping.Wrap;
                hint.Margin = new Thickness(0, 4, 0, 0);
                details.Children.Add(hint);
            }
            item.Add(details, 0, icon == null ? 21 : 60, 11, reserve + 40, 11);
            if (icon != null) item.Add(Art.Icon(icon, 22).Left(), 0, 21);
            item.Add(((FrameworkElement)control).Right(), 0, 0, 0, 18);
            if (line) item.Add(new Border { Height = 1,
                VerticalAlignment = VerticalAlignment.Bottom }.Tint(Border.BackgroundProperty, Ui.Edge), 0, 20, 0, 20);
            return item;
        }

        static Border Group(params UIElement[] items)
        {
            var stack = new StackPanel();
            foreach (var item in items) stack.Children.Add(item);
            return new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14),
                Child = stack, Margin = new Thickness(0, 0, 0, 12) }
                .Tint(Border.BackgroundProperty, "Surface").Tint(Border.BorderBrushProperty, Ui.Edge);
        }

        internal void SetDarkMode(bool enabled)
        {
            data.DarkMode = enabled;
            Theme.Apply(this, enabled);
            session.Changed(false);
        }

        internal void ShowSettings()
        {
            if (preferences != null) { ShowHome(); return; }
            home.Visibility = Visibility.Collapsed;
            settings.Tint(BackgroundProperty, "Selected");
            preferences = shell.Add(Ui.Rows(76, -1), 1);
            var back = Ui.Tool("back", "Back to notes", ShowHome, 34, 23);
            preferences.Add(Ui.Row(back, Ui.PageTitle("Settings", 39).Space(10)).Left(), 0, Pad - 4, 0, 0, 7);
            var body = new StackPanel { Margin = new Thickness(Pad, 0, Pad, 10) };
            preferences.Add(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = body }, 1);
            var dark = Switch("Dark mode", () => data.DarkMode, SetDarkMode);
            var appearance = Setting("Dark mode", null, dark, 60, true, "moon");
            bool supported = Desktop.CaptureSupported;
            var invisible = Switch("Invisibility", () => data.Invisible, value => session.Invisibility(value));
            invisible.IsEnabled = supported || data.Invisible;
            var privacyRow = Setting("Invisibility", supported ?
                "Hide notes and the library from supported screen recordings and screenshots. Some recorders can still capture them. Test yours before sharing." :
                "Requires Windows 10 version 2004 or later with desktop composition enabled.", invisible, 60, false, "hidden");
            body.Children.Add(Group(appearance, privacyRow));

            var palette = new Palette(data.DefaultColour, delegate(int choice) {
                data.DefaultColour = choice; session.Changed(false);
            }, 32);
            var opacity = new Slider { Value = data.DefaultOpacity, Width = 160 };
            AutomationProperties.SetName(opacity, "New note opacity");
            var valueLabel = Ui.Text(data.DefaultOpacity + "%");
            valueLabel.Width = 45;
            valueLabel.TextAlignment = TextAlignment.Right;
            opacity.ValueChanged += delegate {
                data.DefaultOpacity = (int)opacity.Value;
                valueLabel.Text = data.DefaultOpacity + "%";
                session.Changed(false);
            };
            var pin = Switch("Pin new notes", () => data.PinNew, delegate(bool on) {
                data.PinNew = on; session.Changed(false);
            });
            body.Children.Add(Group(
                Setting("New note colour", null, palette, 256),
                Setting("New note opacity", null, Ui.Row(opacity, valueLabel.Space(10)), 225),
                Setting("Pin new notes", "Keep new notes above other windows.", pin, 60, false)));

            body.Children.Add(Ui.LabelButton("Quit Klarion", session.Quit, "exit").Right());
            back.Focus();
        }
    }
}

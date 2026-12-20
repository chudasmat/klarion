namespace Klarion;

internal sealed partial class Board
{
    internal void Settings()
    {
        preferences = true;
        var panel = Rows("75,*");
        panel.Put(Row(Tool("back", "Back to notes", Home, night, 34, size: 22), Txt("Settings", 38, Ink(night), Ui.Page).Pad(10)).Left().Pad(28));
        var stack = new StackPanel { Spacing = 12 };
        panel.Put(new ScrollViewer { Content = stack, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }.Pad(32, 0, 32, 12), 1);
        Control Switch(bool state, Action<bool> apply)
        {
            var s = new ToggleSwitch { IsChecked = state, OnContent = "", OffContent = "", MinWidth = 0, Width = 52 };
            s.IsCheckedChanged += (_, _) => apply(s.IsChecked == true);
            return s;
        }
        Control Item(string name, Control value, string hint = "")
        {
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), MinHeight = 60 };
            var labels = new StackPanel { Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
            labels.Children.Add(Txt(name, 15, Ink(night), strong: true));
            if (hint != "") labels.Children.Add(new TextBlock { Text = hint, TextWrapping = TextWrapping.Wrap, Foreground = Sub(night), FontSize = 13 });
            g.Put(labels.Pad(20, 12, 24, 12));
            g.Put(value.Right().Pad(0, 0, 18), 0, 1);
            return g;
        }
        void Group(params Control[] controls)
        {
            var group = new StackPanel();
            foreach (var item in controls)
            {
                if (group.Children.Count != 0) group.Children.Add(new Border { Height = 1, Background = Edge(night) }.Pad(18, 0, 18));
                group.Children.Add(item);
            }
            stack.Children.Add(new Border
            {
                Background = Surface(night),
                BorderBrush = Edge(night),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Child = group
            });
        }
        var privacy = Switch(data.Invisible, session.Privacy);
        privacy.IsEnabled = Capture.Available;
        Group(Item("Dark mode", Switch(data.DarkMode, b => { data.DarkMode = b; session.Changed(false); Settings(); })),
            Item("Invisibility", privacy, Capture.Available ?
                "Exclude Klarion from supported Windows captures. Test your recorder before sharing." :
                "Capture exclusion is unavailable here. Hide all windows before recording instead."),
            Item("Quick hide", ActionButton("Hide now", session.HideNotes, night),
                (OperatingSystem.IsMacOS() ? "⌘" : "Ctrl+") + "Shift+M hides notes and minimises the library. Choose Show notes to restore them."));
        var value = Txt(data.DefaultOpacity + "%", 14, Ink(night));
        value.Width = 46;
        var slider = OpacityBar(data.DefaultOpacity, n => { data.DefaultOpacity = n; value.Text = n + "%"; session.Changed(false); });
        slider.Width = 155;
        Group(Item("New note colour", Colours(data.DefaultColour, i => { data.DefaultColour = i; session.Changed(false); Settings(); }, 31)),
            Item("New note opacity", Row(slider, value.Pad(12))),
            Item("Pin new notes", Switch(data.PinNew, b => { data.PinNew = b; session.Changed(false); })));
        stack.Children.Add(ActionButton("Quit Klarion", session.Quit, night, false, "exit").Right());
        Shell(panel);
    }
}

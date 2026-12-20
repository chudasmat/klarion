using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace Klarion
{
    internal sealed partial class Board
    {
        readonly Grid allNotes = new Grid();
        readonly ScrollViewer tagScroll = new ScrollViewer {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
        bool revealTag;

        void CreateNote()
        {
            search.Clear();
            scroll.ScrollToHome();
            session.New(null, activeTag);
        }

        internal void SelectTag(string tag, bool resetSearch = false)
        {
            activeTag = tag;
            if (resetSearch) search.Clear();
            revealTag = true;
            scroll.ScrollToHome();
            Rebuild();
        }

        void EditActiveTag() { session.EditTags(this, null, activeTag); }

        Grid TagBar()
        {
            var strip = new Grid { HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 12, 0) };
            var previous = Ui.Tool("left", "Previous tags", delegate { tagScroll.PageLeft(); }, 24, 18);
            var next = Ui.Tool("right", "More tags", delegate { tagScroll.PageRight(); }, 24, 18);
            previous.Visibility = next.Visibility = Visibility.Collapsed;
            var add = Ui.Tool("plus", "Create tag", delegate { session.EditTags(this); }, 31, 19);
            add.Height = 30;
            add.Tint(BackgroundProperty, "Selected");
            var parts = new FrameworkElement[] { allNotes.Space(0, 10), previous, tagScroll, next, add.Space(5) };
            for (int i = 0; i < parts.Length; i++)
            {
                strip.ColumnDefinitions.Add(new ColumnDefinition { Width = i == 2 ?
                    new GridLength(1, GridUnitType.Star) : GridLength.Auto });
                Grid.SetColumn(parts[i], i);
                strip.Children.Add(parts[i]);
            }
            tagScroll.Content = filters;
            tagScroll.PreviewMouseWheel += delegate(object s, MouseWheelEventArgs e) {
                tagScroll.ScrollToHorizontalOffset(tagScroll.HorizontalOffset - e.Delta);
                e.Handled = true;
            };
            tagScroll.ScrollChanged += delegate {
                double fullWidth = tagScroll.ViewportWidth + (previous.Visibility == Visibility.Visible ? 48 : 0);
                bool overflow = tagScroll.ExtentWidth > fullWidth + 1;
                previous.Visibility = next.Visibility = overflow ? Visibility.Visible : Visibility.Collapsed;
                previous.IsEnabled = tagScroll.HorizontalOffset > 0;
                next.IsEnabled = tagScroll.HorizontalOffset < tagScroll.ScrollableWidth;
            };
            return strip;
        }

        Grid Filter(string tag)
        {
            bool active = activeTag == tag;
            string label = tag ?? "All notes";
            string colour = active ? Ui.Ink : Ui.Muted;
            var text = Ui.Text(label, 14, colour, active);
            text.MaxWidth = 116;
            var row = Ui.Row(Art.Icon(tag == null ? "note" : "tag", 17, colour), text.Space(7));
            if (tag == null)
                row.Children.Add(new Border { CornerRadius = new CornerRadius(9),
                    Child = Ui.Text(data.Notes.Count.ToString(), 11.5, Ui.Ink, true), Padding = new Thickness(6, 1, 6, 2) }
                    .Tint(Border.BackgroundProperty, "Selected").Space(7));
            var button = Ui.Button(row, label, delegate { SelectTag(tag); });
            AutomationProperties.SetItemStatus(button, active ? "Selected" : "");
            var content = Ui.Row(button);
            if (tag != null && active) content.Children.Add(Ui.Tool("edit", "Edit tag", EditActiveTag, 25, 15).Space(3));
            var item = new Grid { Height = 52 };
            item.Add(content, 0, 3, 0, 3, 2);
            if (active) item.Add(new Border { Height = 2, VerticalAlignment = VerticalAlignment.Bottom,
                CornerRadius = new CornerRadius(1) }.Tint(Border.BackgroundProperty, "Accent"), 0);
            if (tag != null && !data.Invisible) button.ToolTip = label;
            return item;
        }

        void BuildFilters()
        {
            allNotes.Children.Clear();
            allNotes.Children.Add(Filter(null));
            filters.Children.Clear();
            foreach (string tag in data.Tags)
            {
                var item = Filter(tag).Space(2, 7);
                filters.Children.Add(item);
                if (revealTag && activeTag == tag)
                    item.Loaded += delegate { item.BringIntoView(); };
            }
            if (revealTag && activeTag == null) tagScroll.ScrollToLeftEnd();
            revealTag = false;
        }

        Button TagButton(Note note)
        {
            Action edit = delegate { session.EditTags(this, note); };
            if (note.Tags.Count == 0) return Ui.Tool("tag", "Add tags", edit, 30, 17);
            var row = Ui.Row(Art.Icon("tag", 14));
            var name = Ui.Text(activeTag ?? note.Tags.First(), 12.5, Ui.Ink, true);
            name.MaxWidth = note.Tags.Count > 1 ? 56 : 80;
            row.Children.Add(name.Space(5));
            if (note.Tags.Count > 1) row.Children.Add(Ui.Text("+" + (note.Tags.Count - 1), 12, "PaperTime").Space(4));
            var button = Ui.Button(row, "Edit tags", edit, Double.NaN, 27);
            button.Padding = new Thickness(8, 0, 8, 0);
            button.Tint(BackgroundProperty, "PaperActive");
            button.ToolTip = data.Invisible ? "Edit tags" : String.Join(", ", note.Tags);
            return button;
        }
    }
}

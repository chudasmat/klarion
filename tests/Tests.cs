using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Klarion
{
    internal partial class Tests
    {
        static int failures;
        static void Check(bool ok, string name)
        {
            Console.WriteLine("{0}  {1}", ok ? "PASS" : "FAIL", name);
            if (!ok) failures++;
        }

        [STAThread]
        static int Main()
        {
            try
            {
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                Ui.Initialise();
                CaptureTest();
                LibraryTest();
                FormattingTest();
                TagsTest();
                WindowTest();
                app.Shutdown();
                return failures;
            }
            catch (Exception e) { Console.Error.WriteLine(e); return 1; }
        }

        static Store NewStore()
        {
            return new Store(Path.Combine("build", "tests", Guid.NewGuid().ToString("N")));
        }

        static void LibraryTest()
        {
            var store = NewStore();
            var library = store.Load();
            var note = library.Create();
            note.Body = "Cake 🍰\r\n雪 \"sugar\"";
            note.Pinned = true;
            note.Open = true;
            note.Opacity = 37;
            note.Colour = 3;
            note.Left = -500;
            library.Invisible = true;
            store.Save(library);
            var loaded = store.Load();
            var copy = loaded.Notes.First(n => n.Id == note.Id);
            Check(copy.Body == note.Body && copy.Pinned && copy.Open && copy.Opacity == 37 &&
                copy.Colour == 3 && copy.Left == -500 && loaded.Invisible, "Round trip Unicode, placement and preferences");
            Check(loaded.Visible(null, "cAkE").Single() == copy && loaded.Visible(null, "雪").Single() == copy,
                "Case-insensitive and Unicode search");
            Check(copy.Heading == "Cake 🍰" && copy.Preview == "雪 \"sugar\"", "Note without a title");
            store.Save(loaded);
            File.WriteAllText(store.FilePath, "broken");
            var recovered = store.Load();
            Check(store.Recovered && recovered.Notes[0].Body == note.Body, "Recover from previous save");
            store.Save(recovered);
            Check(File.ReadAllText(store.FilePath + ".damaged") == "broken", "Preserve unreadable copy");
            loaded.DefaultColour = Palette.Charcoal;
            loaded.DarkMode = true;
            loaded.Create();
            store.Save(loaded);
            var again = store.Load();
            Check(again.DarkMode && again.Notes.First().Colour == Palette.Charcoal &&
                again.Notes.First(n => n.Id == note.Id).Colour == 3, "Persist dark mode and the independent charcoal default");
        }

        static void TagsTest()
        {
            var first = NewStore();
            var data = first.Load();
            first.Save(data);
            var oldFormat = File.ReadAllText(first.FilePath).Replace("\"Tags\":[],", "");
            File.WriteAllText(first.FilePath, oldFormat);
            data = first.Load();
            Check(!oldFormat.Contains("\"Tags\"") && data.Tags.Count == 0 &&
                data.Notes.All(n => n.Tags.Count == 0), "Open a library from before tags");
            var note = data.Notes[0];
            var another = data.Notes[1];
            data.SaveTag(null, "Work", new HashSet<Note> { note, another });
            data.SaveTag(null, "Ideas", new HashSet<Note> { note });
            Check(data.Visible("Ideas", "").Single() == note &&
                data.Visible("Work", "ideas").Single() == note && data.Visible(null, "").Count() == 3,
                "One note in multiple tabs, searchable by tag without duplicates");
            Check(data.TagError("WORK") != null && data.TagError("  ") != null &&
                data.TagError("All notes") != null, "Reject blank, duplicate and reserved tags");
            data.SaveTag("Work", "Studio", new HashSet<Note> { note });
            Check(!another.Tags.Any() && note.Tags.SequenceEqual(new[] { "Studio", "Ideas" }),
                "Rename and reassign tags without changing other tags");
            var direct = data.Create(null, "Studio");
            var duplicate = data.Create(note);
            Check(direct.Tags.Single() == "Studio" && duplicate.Tags.Count == 2 &&
                duplicate.Tags != note.Tags, "New and duplicated notes inherit appropriate tags");
            data.RemoveTag("Studio");
            first.Save(data);
            var reopened = first.Load();
            Check(reopened.Tags.Single() == "Ideas" && reopened.Notes.Count == 5 &&
                reopened.Visible("Ideas", "").Count() == 2 && reopened.Notes.All(n => !n.Tags.Contains("Studio")),
                "Tag deletion retains notes and remaining memberships across restarts");
            var second = NewStore().Load();
            Check(second.Tags.Count == 0 && second.Notes.Count == 3 &&
                !second.Notes.Any(n => reopened.Notes.Any(other => other.Id == n.Id)),
                "A separate data folder starts with independent example notes");
        }

        static void WindowTest()
        {
            var store = NewStore();
            var data = store.Load();
            var session = new Session(store, data);
            Check(session.Start(), "Start library");
            Render();
            Check(UsesFont(Ui.PageFont, FontWeights.Normal, "Vollkorn"), "Embedded Vollkorn for page titles");
            Check(UsesFont(Ui.TitleFont, FontWeights.SemiBold, "Oswald") &&
                UsesFont(Ui.TitleFont, FontWeights.Medium, "Oswald"), "Embedded Oswald title faces");
            Check(UsesFont(session.Board.FontFamily, FontWeights.Normal, "Instrument Sans") &&
                UsesFont(session.Board.FontFamily, FontWeights.SemiBold, "Instrument Sans"), "Embedded Instrument Sans text faces");
            var a = data.Notes[0];
            a.Colour = Palette.Charcoal;
            var b = data.Notes[1];
            b.Opacity = 65;
            session.Open(a);
            session.Pin(a);
            session.Open(b);
            session.Open(b);
            Render();
            Check(UsesFont(Find<TextBox>(session.Windows[a]).FontFamily, FontWeights.Medium, "Oswald") &&
                UsesFont(session.Windows[a].FontFamily, FontWeights.Normal, "Instrument Sans"),
                "Sticky editor uses Oswald and Instrument Sans");
            Check(session.Windows.Count == 2 && session.Windows[a].Topmost && !session.Windows[b].Topmost &&
                session.Windows[b].Opacity == 0.65 && !Double.IsNaN(session.Windows[a].Left), "Independent desktop notes");
            var editor = Find<NoteEditor>(session.Windows[a]);
            var more = Descendants<Button>(session.Windows[a]).Single(x => Equals(x.ToolTip, "Format text"));
            editor.SelectAll();
            more.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Render();
            var bold = Descendants<Button>(editor.Toolbar).First();
            bold.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(editor.Toolbar.IsVisible && editor.Selection.Text.Trim() == a.Body &&
                a.Formatting.Single().Style == TextStyle.Bold, "Three-dot toolbar formats the selection");
            editor.Format(TextStyle.Code);
            Check(editor.Undo() && a.Formatting.Single().Style == TextStyle.Bold, "Undo code in one step");
            Check(((SolidColorBrush)editor.Background).Color.A == 0,
                "Rich editor shows the note paper");
            ListTest(session.Windows[b], b);
            session.Board.ShowSettings();
            Render();
            var light = session.Board.Background;
            session.Board.SetDarkMode(true);
            Render();
            var dark = session.Board.Background;
            Check(dark != light && ((SolidColorBrush)dark).Color.R < 50, "Apply dark mode in place");
            var ink = Find<TextBox>(session.Windows[a]).Foreground;
            var otherInk = Find<TextBox>(session.Windows[b]).Foreground;
            Check(((SolidColorBrush)ink).Color.R > 230 && ((SolidColorBrush)otherInk).Color.R < 60,
                "Editors use paper-specific contrast");
            session.Board.SetDarkMode(false);
            Render();
            Check(session.Board.Background == light && Find<TextBox>(session.Windows[a]).Foreground == ink,
                "Restore light mode independently of paper");
            session.Board.SetDarkMode(true);
            Check(session.Invisibility(true), "Enable Invisibility across all windows");
            var dialog = new TagDialog(session.Board, data, null, null);
            bool protectedDialog = false;
            dialog.ContentRendered += delegate {
                uint affinity;
                protectedDialog = Desktop.GetWindowDisplayAffinity(Desktop.Handle(dialog), out affinity) &&
                    affinity == Desktop.Exclude;
                dialog.Close();
            };
            Check(!dialog.Run() && protectedDialog && data.Tags.Count == 0, "Tag editor honours Invisibility and cancellation");
            session.New();
            Render();
            var fresh = data.Notes.First();
            var freshEditor = Find<NoteEditor>(session.Windows[fresh]);
            freshEditor.ToggleList(ListKind.Tasks);
            freshEditor.Selection.Text = "Finish";
            freshEditor.ToggleTask(freshEditor.CaretPosition.Paragraph);
            Check(fresh.Body == "☑ Finish", "Type and complete the first task in a new note");
            LayoutTest(session);
            uint actual;
            Check(session.Windows.Values.Cast<Window>().Concat(new[] { session.Board }).All(w =>
                Desktop.GetWindowDisplayAffinity(Desktop.Handle(w), out actual) && actual == Desktop.Exclude),
                "Library, existing notes and new notes excluded");
            session.Windows[b].Close();
            Check(!b.Open && data.Notes.Contains(b), "Close retains a saved note");
            session.Board.Close();
            Check(!session.Board.IsVisible && session.Windows[a].IsVisible, "Library closes independently");
            session.ShowLibrary();
            session.Flush();
            session.Quitting = true;
            foreach (var w in session.Windows.Values) w.Close();
            session.Board.Close();
            var restart = new Session(store, store.Load());
            Check(restart.Start(), "Reopen with Invisibility enabled");
            Render();
            Check(restart.Board.Background == dark && restart.Data.DarkMode, "Restore dark mode on launch");
            Check(restart.Windows.Count == 2 && restart.Windows.Values.Count(w => w.Topmost) == 1 &&
                restart.Windows.Values.All(w => Desktop.GetWindowDisplayAffinity(Desktop.Handle(w), out actual)
                    && actual == Desktop.Exclude), "Restore open, pinned and hidden notes");
            var reopened = Find<NoteEditor>(restart.Windows.Single(x => x.Key.Id == a.Id).Value);
            reopened.SelectAll();
            Check(Equals(reopened.Selection.GetPropertyValue(Control.FontWeightProperty), FontWeights.Bold),
                "Sticky retains its formatting after an app restart");
            Check(restart.Windows.Keys.Single(n => n.Id == fresh.Id).Body == "☑ Finish",
                "Completed task survives an app restart");
            Check(restart.Invisibility(false), "Disable Invisibility for all windows");
            restart.Quitting = true;
            foreach (var w in restart.Windows.Values) w.Close();
            restart.Board.Close();
        }

        static bool UsesFont(FontFamily family, FontWeight weight, string name)
        {
            GlyphTypeface actual;
            var face = new Typeface(family, FontStyles.Normal, weight, FontStretches.Normal);
            if (!face.TryGetGlyphTypeface(out actual)) return false;
            Console.WriteLine("Font {0} ({1}) from {2}", actual.FamilyNames.Values.First(), actual.Weight, actual.FontUri);
            return actual.FamilyNames.Values.Contains(name) && actual.Weight == weight && actual.FontUri.Scheme == "pack";
        }

        static T Find<T>(DependencyObject root) where T : DependencyObject
        {
            if (root is T) return (T)root;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            {
                var hit = Find<T>(VisualTreeHelper.GetChild(root, i));
                if (hit != null) return hit;
            }
            return null;
        }

        static void LayoutTest(Session session)
        {
            session.Board.ShowSettings();
            session.Board.Width = 900;
            session.Board.Height = 532;
            Render();
            var panel = Find<NoteGrid>(session.Board);
            var cells = panel.Children.Cast<Button>().ToList();
            Check(cells.Count == 4 && VisualTreeHelper.GetOffset(cells[2]).Y == VisualTreeHelper.GetOffset(cells[0]).Y &&
                VisualTreeHelper.GetOffset(cells[3]).Y > VisualTreeHelper.GetOffset(cells[0]).Y,
                "Three grid columns with a visible scrollbar");
            session.Data.ListView = true;
            session.Board.Rebuild();
            Render();
            cells = panel.Children.Cast<Button>().ToList();
            Check(cells.All(c => VisualTreeHelper.GetOffset(c).X == VisualTreeHelper.GetOffset(cells[0]).X) &&
                cells.Select(c => VisualTreeHelper.GetOffset(c).Y).Distinct().Count() == 4, "Four distinct list rows");
            session.Data.ListView = false;
            session.Board.Rebuild();
            for (int i = 0; i < 16; i++)
                session.Data.Tags.Add("Long project tag " + i);
            session.Board.Width = session.Board.MinWidth;
            session.Board.SelectTag(session.Data.Tags.Last());
            Render();
            Render();
            var slider = Descendants<ScrollViewer>(session.Board).FirstOrDefault(s => s.Content is StackPanel &&
                s.HorizontalScrollBarVisibility == ScrollBarVisibility.Hidden);
            Check(slider != null && slider.ScrollableWidth > 0 && slider.HorizontalOffset > 0 &&
                slider.ActualWidth < session.Board.Width / 2, "Many tags scroll inside the narrowest library");
            session.Data.Tags.Clear();
            session.Board.SelectTag(null);
            Render();
        }

        static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                if (child is T) yield return (T)child;
                foreach (var item in Descendants<T>(child)) yield return item;
            }
        }
    }
}

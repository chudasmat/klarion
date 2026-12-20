using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using Klarion;

internal static class Program
{
    static bool render;
    static int count;
    static void Check(bool success, string name)
    {
        if (!success) throw new Exception(name);
        Console.WriteLine($"PASS {++count}  {name}");
    }

    [STAThread]
    static int Main(string[] args)
    {
        render = args.Contains("--render");
        App.TestRoot = Directory.CreateTempSubdirectory("klarion-tests-").FullName;
        try
        {
            App.Test = Test;
            return App.Launch([]);
        }
        finally
        {
            if (Path.GetDirectoryName(App.TestRoot) == Path.TrimEndingDirectorySeparator(Path.GetTempPath())
                && Path.GetFileName(App.TestRoot).StartsWith("klarion-tests-"))
                Directory.Delete(App.TestRoot, true);
        }
    }

    static void Snapshot(Window w, string name)
    {
        if (!render) return;
        Directory.CreateDirectory("build");
        var target = (Control)w.Content;
        using var bitmap = new RenderTargetBitmap(new PixelSize((int)target.Bounds.Width, (int)target.Bounds.Height));
        bitmap.Render(target);
        bitmap.Save("build/" + name + ".png", new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
    }

    static async Task Test(Session s)
    {
        await Task.Delay(320);
        Check(s.Board.IsVisible && s.Data.Notes.Count == 3, "Fresh library");
        Snapshot(s.Board, "board");
        var data = s.Data;
        var a = data.Create();
        a.Title = "Release plan";
        a.Body = "Review the notes\r\nShip Klarion";
        a.Colour = 7;
        a.Pinned = true;
        var b = data.Notes.Last();
        b.Opacity = 68;
        s.Open(a); s.Open(b);
        await Task.Delay(200);
        var w = s.Stickies[a];
        var e = w.Editor;
        Check(w.Topmost && s.Stickies.Count == 2 && !s.Stickies[b].Topmost, "Independent pop-outs");
        e.Select(0, 6);
        e.Format(TextStyle.Bold);
        e.Format(TextStyle.Italic);
        e.Format(TextStyle.Underline);
        Check(a.Formatting[0].Style == (TextStyle.Bold | TextStyle.Italic | TextStyle.Underline), "Combined inline formatting");
        e.Document.Insert(0, "New ");
        Check(a.Formatting.Any(r => r.Start <= 4 && r.Start + r.Length >= 10), "Formatting shifts with edits");
        e.Document.UndoStack.Undo();
        Check(a.Body.StartsWith("Review") && a.Formatting[0].Length == 6, "Undo text and styles");
        e.SelectAll(); e.List(8);
        Check(a.Body == "• Review the notes\r\n• Ship Klarion", "Bullets");
        e.SelectAll(); e.List(7);
        Check(a.Body == "1. Review the notes\r\n2. Ship Klarion", "Numbers");
        e.SelectAll(); e.List(9);
        Check(a.Body == "☐ Review the notes\r\n☐ Ship Klarion", "Checklist");
        e.ToggleTask(1);
        Check(a.Body.StartsWith("☑ Review"), "Toggle task");
        e.Select(e.Text.Length, 0);
        Check(e.ContinueList(false) && a.Body.EndsWith("☐ "), "Continue list");
        Check(e.ContinueList(false) && a.Body.EndsWith("\r\n"), "End list");
        e.Document.Insert(e.Text.Length, "Next steps\r\nshow(notes);");
        e.Select(e.Text.IndexOf("Next"), 10); e.Format(TextStyle.Subheading);
        e.Select(e.Text.IndexOf("show"), 12); e.Format(TextStyle.Code);
        e.Select(e.Text.Length, 0);
        e.Toolbar.IsVisible = true;
        await Task.Delay(300);
        Snapshot(w, "note");
        Snapshot(s.Stickies[b], "plain");
        data.SaveTag(null, "Work", new HashSet<Note> { a });
        Check(data.Visible("Work", "Klarion").Single() == a, "Tag search");
        var copy = data.Create(a);
        Check(copy.Formatting != a.Formatting && copy.Tags.SequenceEqual(a.Tags), "Independent duplicate");
        s.Board.Assign(w, a);
        await Task.Delay(100);
        var tagEditor = w.OwnedWindows.Single();
        Check(tagEditor.IsVisible, "Open tag editor");
        tagEditor.Close();
        s.Board.Settings();
        await Task.Delay(100);
        Snapshot(s.Board, "settings");
        data.DarkMode = true; s.Board.Home(); s.Pin(b); s.Changed();
        await Task.Delay(200);
        Snapshot(s.Board, "dark");
        if (Capture.Available)
        {
            s.Privacy(true);
            Check(data.Invisible, "Set and verify Windows capture exclusion");
            var c = data.Create();
            s.Open(c);
            Check(s.Stickies.ContainsKey(c) && Capture.Apply(s.Stickies[c], true), "New sticky protected before first display");
            s.Stickies[c].Close();
            s.Privacy(false);
            Check(!data.Invisible, "Restore visibility");
        }
        s.Board.Home();
        s.HideNotes();
        await Task.Delay(200);
        s.Board.WindowState = WindowState.Normal;
        await Task.Delay(200);
        Check(s.Hidden && s.Stickies.Values.All(window => !window.IsVisible), "Quick hide hides every sticky");
        s.HideNotes();
        Check(!s.Hidden && s.Stickies.Values.All(window => window.IsVisible), "Restore quick-hidden notes");
        var previous = s.Board.Width;
        s.Board.Width = s.Board.MinWidth;
        for (int i = 0; i < 14; i++) data.Tags.Add("Long tag " + i);
        s.Board.Rebuild();
        await Task.Delay(180);
        Snapshot(s.Board, "tags");
        data.ListView = true;
        s.Board.Rebuild();
        await Task.Delay(180);
        Snapshot(s.Board, "list");
        s.Board.Width = previous;
        s.Stickies[b].Close();
        s.Flush();
        var store = new Store(App.TestRoot);
        var again = store.Load();
        var saved = again.Notes.Single(n => n.Id == a.Id);
        Check(saved.Formatting.SequenceEqual(a.Formatting) && saved.Body == a.Body && saved.Open && again.DarkMode,
            "JSON round trip with formatting, tasks, open windows and preferences");
        Check(!again.Notes.Single(n => n.Id == b.Id).Open, "Closing keeps notes");
        var tmp = Path.Combine(App.TestRoot, "test");
        var recovery = new Store(tmp);
        recovery.Save(data); recovery.Save(data);
        File.WriteAllText(recovery.FilePath, "broken");
        Check(recovery.Load().Notes.Count == data.Notes.Count && recovery.Recovered, "Backup recovery");
        if (OperatingSystem.IsWindows())
        {
            var orig = Path.Combine(tmp, "Klarion Notes", "library.json");
            Directory.CreateDirectory(Path.GetDirectoryName(orig));
            File.Copy(store.FilePath, orig);
            var v1 = File.ReadAllText(orig);
            var next = new Store(tmp);
            File.Delete(next.FilePath); File.Delete(next.FilePath + ".bak");
            var migrated = next.Load();
            migrated.Notes.Clear();
            next.Save(migrated);
            Check(File.ReadAllText(orig) == v1 && next.Load().Notes.Count == 0, "Copy legacy data once and leave the original untouched");
        }
        Console.WriteLine("Tests finished");
    }
}

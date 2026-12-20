using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Klarion.Tests")]
namespace Klarion;

public sealed partial class App : Application
{
    internal static Func<Session, Task> Test;
    internal static string TestRoot;

    [STAThread]
    public static int Main(string[] args)
    {
        using var single = new Mutex(true, OperatingSystem.IsWindows() ? @"Local\Klarion.StickyNotes.v2" : "Klarion.StickyNotes.v2", out bool owner);
        if (!owner)
        {
            try
            {
                using var client = new NamedPipeClientStream(".", "klarion-v2", PipeDirection.Out, PipeOptions.CurrentUserOnly);
                client.Connect(1500);
            }
            catch (IOException) { }
            catch (TimeoutException) { }
            return 0;
        }
        return Launch(args);
    }

    internal static int Launch(string[] args) => AppBuilder.Configure<App>().UsePlatformDetect()
        .StartWithClassicDesktopLifetime(args, ShutdownMode.OnExplicitShutdown);

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime life) return;
        try
        {
            string root = TestRoot ?? Environment.GetFolderPath(OperatingSystem.IsMacOS() ?
                Environment.SpecialFolder.ApplicationData : Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(root)) throw new IOException("No local application data directory.");
            var store = new Store(root);
            var data = store.Load();
            var session = new Session(life, store, data);
            session.Start();
            if (Test != null) Dispatcher.UIThread.Post(async () =>
            {
                try { await Test(session); session.Quit(); }
                catch (Exception e) { Console.Error.WriteLine(e); session.Quitting = true; life.Shutdown(1); }
            });
            else _ = Listen(session);
        }
        catch (Exception ex)
        {
            if (Test != null) throw;
            var win = new Window { Title = "Klarion", Width = 490, Height = 210, WindowStartupLocation = WindowStartupLocation.CenterScreen };
            Init(win, false);
            win.Content = new TextBlock
            {
                Text = "Klarion could not open your library. Your files have been left in place.\n\n" + ex.Message,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(24)
            };
            win.Closed += (_, _) => life.Shutdown(1);
            win.Show();
        }
        base.OnFrameworkInitializationCompleted();
    }

    static async Task Listen(Session session)
    {
        try
        {
            while (!session.Quitting)
            {
                using var server = new NamedPipeServerStream("klarion-v2", PipeDirection.In, 1, PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await server.WaitForConnectionAsync().ConfigureAwait(false);
                Dispatcher.UIThread.Post(session.ShowLibrary);
            }
        }
        catch (IOException) { /* A second launch cannot reactivate this window. */ }
    }
}

internal static class Capture
{
    [DllImport("user32.dll")] static extern bool SetWindowDisplayAffinity(IntPtr window, uint value);
    [DllImport("user32.dll")] static extern bool GetWindowDisplayAffinity(IntPtr window, out uint value);
    public static bool Available => OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041);
    public static bool Apply(Window window, bool enabled)
    {
        if (!Available) return !enabled;
        var handle = window.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
        uint mode = enabled ? 0x11u : 0;
        return handle != IntPtr.Zero && SetWindowDisplayAffinity(handle, mode)
            && GetWindowDisplayAffinity(handle, out uint actual) && actual == mode;
    }
}

internal sealed class Session
{
    readonly IClassicDesktopStyleApplicationLifetime life;
    readonly Store store;
    internal readonly Library Data;
    internal readonly Dictionary<Note, Sticky> Stickies = new();
    internal readonly Board Board;
    internal bool Quitting;
    bool dirty, refresh, hidden, warning;
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(330) };

    public Session(IClassicDesktopStyleApplicationLifetime life, Store store, Library data)
    {
        this.life = life;
        this.store = store;
        Data = data;
        timer.Tick += (_, _) => Flush();
        Board = new Board(this);
    }

    public void Start()
    {
        if (Data.Invisible && !Capture.Apply(Board, true))
            throw new InvalidOperationException("Capture exclusion is unavailable. No notes were displayed. Open this library on a supported Windows desktop or disable Invisibility there.");
        life.MainWindow = Board;
        life.ShutdownRequested += (_, e) => { if (!Quitting) { e.Cancel = !Flush(); Quitting = !e.Cancel; } };
        life.Exit += (_, _) => { if (dirty) Flush(); };
        Board.Show();
        foreach (var note in Data.Notes.Where(n => n.Open)) Open(note, true);
        if (!File.Exists(store.FilePath) || store.Recovered) Changed(false);
        if (store.Recovered) Board.Alert("Recovered your library from the previous backup. The unreadable file will be preserved.");
    }

    public void Changed(bool redraw = true)
    {
        dirty = true;
        refresh |= redraw;
        timer.Stop();
        timer.Start();
    }

    public bool Flush()
    {
        timer.Stop();
        if (refresh && Board.IsVisible) Board.Rebuild();
        refresh = false;
        if (!dirty) return true;
        try { store.Save(Data); dirty = false; return true; }
        catch (Exception ex)
        {
            if (!warning)
            {
                warning = true;
                Board.Alert("Could not save your edits. Check free space and folder permissions.\n" + ex.Message, () => warning = false);
            }
            return false;
        }
    }

    internal bool Hidden => hidden;

    public void ShowLibrary()
    {
        if (Quitting) return;
        if (hidden) { hidden = false; foreach (var w in Stickies.Values) w.Show(); }
        Board.Home();
        if (!Board.IsVisible) Board.Show();
        if (Board.WindowState == WindowState.Minimized) Board.WindowState = WindowState.Normal;
        Board.Activate();
    }

    public void HideNotes()
    {
        if (hidden) { ShowLibrary(); return; }
        hidden = true;
        foreach (var w in Stickies.Values) w.Hide();
        Board.Shelter();
        if (!Board.IsVisible) Board.Show();
        Board.WindowState = WindowState.Minimized;
    }

    public void New(Note copy = null)
    {
        var n = Data.Create(copy, Board.ActiveTag);
        Changed();
        Open(n);
    }

    public void Open(Note note, bool restoring = false)
    {
        if (hidden) ShowLibrary();
        if (!Stickies.TryGetValue(note, out var w))
        {
            w = new Sticky(this, note);
            if (Data.Invisible && !Capture.Apply(w, true))
            {
                w.Close();
                Board.Alert("Could not exclude this window from capture. The note stayed closed.");
                return;
            }
            Stickies[note] = w;
            note.Open = true;
            w.Closed += (_, _) =>
            {
                if (Quitting) return;
                Stickies.Remove(note);
                note.Open = false;
                Changed();
                Flush();
                if (!Board.IsVisible && Stickies.Count == 0) ShowLibrary();
            };
            w.Show();
            if (!restoring) { Board.Rebuild(); Changed(false); }
        }
        if (!restoring) { w.Activate(); w.Editor.Focus(); }
    }

    public void Pin(Note n)
    {
        n.Pinned = !n.Pinned;
        if (Stickies.TryGetValue(n, out var w)) w.RefreshBar();
        else if (n.Pinned) Open(n);
        Changed();
        Board.Rebuild();
    }

    public void Delete(Note n, Window parent) => Board.Confirm(parent, "Delete this note?",
        "This removes the note from your library and desktop.", "Delete", () =>
        {
            Data.Notes.Remove(n);
            if (Stickies.TryGetValue(n, out var w)) w.Close();
            Changed(); Flush();
        });

    public void Privacy(bool enabled)
    {
        var all = Stickies.Values.Cast<Window>().Append(Board).ToList();
        if (!all.All(w => Capture.Apply(w, enabled)))
        {
            foreach (var w in all)
                if (!Capture.Apply(w, Data.Invisible) && Data.Invisible) w.Hide();
            Board.Alert("Windows could not change capture protection. Check your recorder before sharing.");
            Board.Settings();
            return;
        }
        Data.Invisible = enabled;
        foreach (var w in Stickies.Values) w.RefreshBar();
        Changed(false);
        Board.Settings();
    }

    public void Quit()
    {
        if (Quitting || !Flush()) return;
        Quitting = true;
        life.Shutdown();
    }

    public void Keys(KeyEventArgs e)
    {
        if (!Primary(e.KeyModifiers)) return;
        if (e.Key == Key.N) New();
        else if (e.Key == Key.Q) Quit();
        else if (e.Key == Key.S) Flush();
        else if (e.Key == Key.L) ShowLibrary();
        else if (e.Key == Key.M && e.KeyModifiers.HasFlag(KeyModifiers.Shift)) HideNotes();
        else return;
        e.Handled = true;
    }
}

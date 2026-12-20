using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

[assembly: AssemblyTitle("Klarion")]
[assembly: AssemblyDescription("Klarion desktop sticky notes")]
[assembly: AssemblyVersion("1.3.0.0")]

namespace Klarion
{
    internal static class Program
    {
        [STAThread]
        public static int Main()
        {
            bool first;
            using (var mutex = new Mutex(true, @"Local\Klarion.StickyNotes.v1", out first))
            using (var wake = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\Klarion.StickyNotes.Show"))
            {
                if (!first) { wake.Set(); return 0; }
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                var store = new Store(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
                Library data;
                try { data = store.Load(); }
                catch (Exception ex)
                {
                    MessageBox.Show("Klarion couldn't read your notes. Your files have been left untouched.\n\n" +
                        store.FilePath + "\n\n" + ex.Message, "Klarion", MessageBoxButton.OK, MessageBoxImage.Error);
                    return 1;
                }
                Ui.Initialise();
                var session = new Session(store, data);
                if (!session.Start()) return 1;
                var registration = ThreadPool.RegisterWaitForSingleObject(wake,
                    delegate { app.Dispatcher.BeginInvoke(new Action(session.ShowLibrary)); },
                    null, Timeout.Infinite, false);
                app.SessionEnding += delegate(object sender, SessionEndingCancelEventArgs e) {
                    if (!session.CanExit()) e.Cancel = true;
                    else session.Quitting = true;
                };
                app.Exit += delegate { session.Flush(); registration.Unregister(null); };
                return app.Run();
            }
        }
    }

    internal sealed class Session
    {
        internal readonly Store Store;
        internal readonly Library Data;
        internal readonly Dictionary<Note, Sticky> Windows = new Dictionary<Note, Sticky>();
        internal Board Board { get; private set; }
        internal bool Quitting;
        internal string Status { get; private set; }
        readonly DispatcherTimer pending = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(330) };
        bool dirty, refresh;

        internal Session(Store store, Library library)
        {
            Store = store;
            Data = library;
            Status = "Saved locally";
            pending.Tick += delegate { Flush(); };
        }

        internal bool Start()
        {
            Board = new Board(this);
            new WindowInteropHelper(Board).EnsureHandle();
            if (Data.Invisible && !Desktop.SetHidden(Board, true))
            {
                if (MessageBox.Show("Windows couldn't enable Invisibility. Open your notes with Invisibility off?",
                    "Klarion", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
                    return false;
                Data.Invisible = false;
            }
            Board.Show();
            if (Store.Recovered)
                MessageBox.Show(Board, "The latest save was unreadable. Klarion restored the previous backup and will keep the damaged file separately.", "Klarion");
            foreach (var note in Data.Notes.Where(n => n.Open).ToArray()) Open(note, true);
            if (!File.Exists(Store.FilePath) || Store.Recovered) Changed(false);
            Board.Rebuild();
            Board.UpdateStatus();
            return true;
        }

        internal void ShowLibrary()
        {
            if (Quitting) return;
            if (!Board.IsVisible)
            {
                Board.Rebuild();
                Board.Show();
            }
            if (Board.WindowState == WindowState.Minimized) Board.WindowState = WindowState.Normal;
            Board.Activate();
            Board.Focus();
        }

        internal void Changed(bool redraw = true)
        {
            dirty = true;
            refresh |= redraw;
            pending.Stop();
            pending.Start();
            SetStatus("Saving…");
        }

        void SetStatus(string value)
        {
            Status = value;
            Board.UpdateStatus();
        }

        internal bool Flush()
        {
            pending.Stop();
            if (refresh && !Quitting && Board.IsVisible) Board.Rebuild();
            refresh = false;
            if (!dirty) return true;
            try { Store.Save(Data); }
            catch (Exception ex)
            {
                SetStatus("Save failed");
                if (MessageBox.Show("Couldn't save your notes.\n\n" + ex.Message + "\n\nTry again?",
                    "Klarion", MessageBoxButton.YesNo, MessageBoxImage.Error) == MessageBoxResult.Yes)
                    pending.Start();
                return false;
            }
            dirty = false;
            SetStatus("Saved locally");
            return true;
        }

        internal bool CanExit()
        {
            return Flush() || MessageBox.Show("Quit without saving your latest changes?", "Klarion",
                MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;
        }

        internal void Quit()
        {
            if (Quitting || !CanExit()) return;
            Quitting = true;
            Application.Current.Shutdown();
        }

        internal void New(Note copy = null, string tag = null)
        {
            var note = Data.Create(copy, tag);
            Changed(false);
            Open(note);
        }

        internal void EditTags(Window owner, Note note = null, string tag = null)
        {
            var dialog = new TagDialog(owner, Data, note, tag);
            if (!dialog.Run()) return;
            foreach (var window in Windows.Values) window.RefreshTags();
            Changed();
            Flush();
            if (note == null) Board.SelectTag(dialog.SelectedTag, true);
        }

        internal void Open(Note note, bool restoring = false)
        {
            Sticky window;
            if (Windows.TryGetValue(note, out window))
            {
                if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
                window.Activate();
                window.FocusBody();
                return;
            }
            window = new Sticky(this, note);
            new WindowInteropHelper(window).EnsureHandle();
            if (Data.Invisible && !Desktop.SetHidden(window, true))
            {
                window.Close();
                note.Open = false;
                Changed();
                MessageBox.Show("Windows couldn't hide this note from capture. It has stayed in your library.", "Klarion");
                return;
            }
            Windows.Add(note, window);
            note.Open = true;
            window.ShowActivated = !restoring;
            window.Show();
            if (!restoring)
            {
                window.Activate();
                window.FocusBody();
                Changed(false);
                if (Board.IsVisible) Board.Rebuild();
            }
        }

        internal void Closed(Note note)
        {
            if (Quitting || !Windows.Remove(note)) return;
            note.Open = false;
            Changed();
            Flush();
            if (Windows.Count == 0 && !Board.IsVisible) ShowLibrary();
        }

        internal void Pin(Note note)
        {
            note.Pinned = !note.Pinned;
            note.Starter = false;
            Sticky window;
            if (Windows.TryGetValue(note, out window)) window.RefreshPin();
            else if (note.Pinned) { Open(note); return; }
            Changed(false);
            if (Board.IsVisible) Board.Rebuild();
        }

        internal void Delete(Note note, Window owner)
        {
            if (MessageBox.Show(owner, "Delete this note from your library and desktop?", "Delete note",
                MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            Data.Notes.Remove(note);
            Sticky window;
            if (Windows.TryGetValue(note, out window)) window.Close();
            Changed();
            Flush();
        }

        internal void ClearStarters()
        {
            if (MessageBox.Show(Board, "Remove all unedited starter notes?", "Klarion",
                MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            foreach (var note in Data.Notes.Where(n => n.Starter).ToArray())
            {
                Data.Notes.Remove(note);
                if (Windows.ContainsKey(note)) Windows[note].Close();
            }
            Changed();
            Flush();
        }

        internal bool Invisibility(bool hidden)
        {
            var all = Windows.Values.Cast<Window>().Concat(new Window[] { Board }).ToArray();
            foreach (var w in all)
            {
                if (Desktop.SetHidden(w, hidden)) continue;
                bool restored = true;
                foreach (var other in all) restored &= Desktop.SetHidden(other, Data.Invisible);
                MessageBox.Show(Board, restored ? "Windows couldn't change Invisibility. The previous setting is still in use."
                    : "Windows could not confirm capture protection for all windows. Stop recording and restart Klarion.",
                    "Klarion", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            Data.Invisible = hidden;
            foreach (var w in Windows.Values) w.RefreshPrivacy();
            Board.UpdateStatus();
            Changed(false);
            Flush();
            return true;
        }
    }
}

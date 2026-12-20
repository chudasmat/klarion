using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;

namespace Klarion
{
    public sealed class Note
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Body { get; set; }
        public List<string> Tags { get; set; }
        public long Edited { get; set; }
        public int Colour { get; set; }
        public List<StyleRange> Formatting { get; set; }
        public int Opacity { get; set; }
        public bool Pinned { get; set; }
        public bool Open { get; set; }
        public double? Left { get; set; }
        public double? Top { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }

        public Note()
        {
            Id = Guid.NewGuid().ToString("N");
            Title = Body = "";
            Tags = new List<string>();
            Edited = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            Opacity = 100;
            Width = 308;
            Height = 308;
        }

        internal void Changed()
        {
            Edited = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        }

        internal string Heading
        {
            get
            {
                if (!String.IsNullOrWhiteSpace(Title)) return Title.Trim();
                var content = Body.TrimStart();
                if (content.Length == 0) return "Untitled note";
                int end = content.IndexOfAny(new[] { '\r', '\n' });
                return end < 0 ? content : content.Substring(0, end);
            }
        }

        internal string Preview
        {
            get
            {
                var content = Body.Trim();
                if (!String.IsNullOrWhiteSpace(Title)) return content;
                int end = content.IndexOfAny(new[] { '\r', '\n' });
                return end < 0 ? "" : content.Substring(end).TrimStart();
            }
        }
    }

    public sealed class Library
    {
        public int Version { get; set; }
        public List<Note> Notes { get; set; }
        public List<string> Tags { get; set; }
        public bool Invisible { get; set; }
        public int DefaultColour { get; set; }
        public int DefaultOpacity { get; set; }
        public bool PinNew { get; set; }
        public bool ListView { get; set; }
        public int Sort { get; set; }
        public bool DarkMode { get; set; }

        public Library()
        {
            Version = 1;
            Notes = new List<Note>();
            Tags = new List<string>();
            DefaultOpacity = 100;
        }

        internal static Library FirstUse()
        {
            var library = new Library();
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            library.Notes.Add(new Note
            {
                Title = "Welcome to Klarion",
                Body = "Click a note to edit it. Select text and open the three-dot menu to format it.",
                Edited = now
            });
            library.Notes.Add(new Note
            {
                Title = "Make it stick",
                Colour = 2,
                Body = "Pop out as many notes as you like. Use the pin to keep a note on top.",
                Edited = now
            });
            library.Notes.Add(new Note
            {
                Title = "Go invisible",
                Colour = 4,
                Body = "Turn on Invisibility in Settings to hide notes from supported screen recordings.",
                Edited = now
            });
            return library;
        }

        internal Note Create(Note copy = null, string tag = null)
        {
            var note = new Note { Colour = DefaultColour, Pinned = PinNew, Opacity = DefaultOpacity };
            if (copy != null)
            {
                note.Title = copy.Title;
                note.Body = copy.Body;
                note.Colour = copy.Colour;
                if (copy.Formatting != null) note.Formatting = new List<StyleRange>(copy.Formatting);
                note.Opacity = copy.Opacity;
                note.Tags.AddRange(copy.Tags);
            }
            else if (tag != null && Tags.Contains(tag)) note.Tags.Add(tag);
            Notes.Insert(0, note);
            return note;
        }

        internal string TagError(string name, string original = null)
        {
            if (String.IsNullOrWhiteSpace(name)) return "Enter a tag name.";
            if (name.Length > 40) return "Use up to 40 characters.";
            if (name.Any(Char.IsControl)) return "Use a single line for the name.";
            if (name.Equals("All notes", StringComparison.OrdinalIgnoreCase)) return "All notes is already a tab.";
            if (Tags.Any(t => t != original && t.Equals(name, StringComparison.OrdinalIgnoreCase)))
                return "That tag already exists.";
            return null;
        }

        internal void SaveTag(string original, string name, ISet<Note> members)
        {
            name = name.Trim();
            var error = TagError(name, original);
            if (error != null) throw new ArgumentException(error);
            if (original == null) Tags.Add(name);
            else Tags[Tags.IndexOf(original)] = name;
            foreach (var note in Notes)
            {
                int index = original == null ? -1 : note.Tags.IndexOf(original);
                if (members.Contains(note))
                {
                    if (index < 0) note.Tags.Add(name);
                    else note.Tags[index] = name;
                }
                else if (index >= 0) note.Tags.RemoveAt(index);
            }
        }

        internal void RemoveTag(string name)
        {
            Tags.Remove(name);
            foreach (var note in Notes) note.Tags.Remove(name);
        }

        internal IEnumerable<Note> Visible(string tag, string search)
        {
            var result = Notes.Where(n => (tag == null || n.Tags.Contains(tag)) &&
                (n.Title.IndexOf(search, StringComparison.CurrentCultureIgnoreCase) >= 0 ||
                 n.Body.IndexOf(search, StringComparison.CurrentCultureIgnoreCase) >= 0 ||
                 n.Tags.Any(t => t.IndexOf(search, StringComparison.CurrentCultureIgnoreCase) >= 0)));
            if (Sort == 1) return result.OrderBy(n => n.Heading, StringComparer.CurrentCultureIgnoreCase);
            if (Sort == 2) return result.OrderBy(n => n.Colour).ThenByDescending(n => n.Edited);
            return result.OrderByDescending(n => n.Edited);
        }
    }

    internal sealed class Store
    {
        internal readonly string FilePath;
        readonly string legacy;
        internal bool Recovered { get; private set; }

        internal Store(string root)
        {
            legacy = Path.Combine(root, "Klarion Notes", "library.json");
            FilePath = Path.Combine(root, "Klarion 2", "library.json");
        }

        private static T Read<T>(string path)
        {
            using (var stream = File.OpenRead(path))
                return (T)new DataContractJsonSerializer(typeof(T)).ReadObject(stream);
        }

        private static Library ReadLibrary(string path)
        {
            var library = Read<Library>(path);
            if (library == null || library.Notes == null || library.Version != 1)
                throw new InvalidDataException("Unrecognised library format.");
            // Libraries saved before tags were introduced have no Tags fields.
            if (library.Tags == null) library.Tags = new List<string>();
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var tag in library.Tags)
                if (String.IsNullOrWhiteSpace(tag) || !names.Add(tag))
                    throw new InvalidDataException("Invalid tag.");
            var ids = new HashSet<string>();
            foreach (var note in library.Notes)
            {
                if (note == null || String.IsNullOrEmpty(note.Id) || !ids.Add(note.Id) ||
                    note.Title == null || note.Body == null || note.Colour < 0 || note.Colour >= Palette.Count ||
                    note.Opacity < 20 || note.Opacity > 100)
                    throw new InvalidDataException("Invalid note.");
                DateTimeOffset.FromUnixTimeMilliseconds(note.Edited);
                if (!NoteText.Valid(note)) note.Formatting = null;
                if (note.Tags == null) note.Tags = new List<string>();
                if (note.Tags.Any(t => !library.Tags.Contains(t)) || note.Tags.Distinct().Count() != note.Tags.Count)
                    throw new InvalidDataException("Invalid note tags.");
            }
            if (library.DefaultColour < 0 || library.DefaultColour >= Palette.Count ||
                library.DefaultOpacity < 20 || library.DefaultOpacity > 100 ||
                library.Sort < 0 || library.Sort > 2)
                throw new InvalidDataException("Invalid preferences.");
            return library;
        }

        internal Library Load()
        {
            string backup = FilePath + ".bak";
            if (!File.Exists(FilePath) && !File.Exists(backup))
            {
                if (OperatingSystem.IsWindows() && File.Exists(legacy))
                {
                    var copy = ReadLibrary(legacy);
                    Save(copy);
                    return copy;
                }
                return Library.FirstUse();
            }
            try { return ReadLibrary(FilePath); }
            catch (Exception)
            {
                if (!File.Exists(backup)) throw;
                var library = ReadLibrary(backup);
                Recovered = true;
                return library;
            }
        }

        // The existing file remains readable even if a write is interrupted.
        internal void Save(Library library)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            string temp = FilePath + ".tmp";
            using (var stream = File.Create(temp))
            {
                new DataContractJsonSerializer(typeof(Library)).WriteObject(stream, library);
                stream.Flush(true);
            }
            if (File.Exists(FilePath))
                File.Replace(temp, FilePath, Recovered ? FilePath + ".damaged" : FilePath + ".bak");
            else File.Move(temp, FilePath);
            Recovered = false;
        }

    }
}

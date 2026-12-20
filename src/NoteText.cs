namespace Klarion
{
    [Flags]
    public enum TextStyle
    {
        Plain = 0, Bold = 1, Italic = 2, Underline = 4, Subheading = 8, Code = 16,
        Bullet = 32, Number = 64
    }

    // Positions are UTF-16 offsets into the searchable plain text, including CRLFs.
    public struct StyleRange
    {
        public int Start;
        public int Length;
        public TextStyle Style;
    }

    internal static class NoteText
    {
        internal static bool Valid(Note note)
        {
            if (note.Formatting == null) return true;
            int end = 0;
            foreach (var range in note.Formatting)
            {
                if (range.Start < end || range.Length <= 0 || range.Length > note.Body.Length - range.Start)
                    return false;
                end = range.Start + range.Length;
            }
            return true;
        }

    }
}

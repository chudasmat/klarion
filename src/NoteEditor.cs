using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;

namespace Klarion
{
    internal sealed partial class NoteEditor : RichTextBox
    {
        internal readonly StackPanel Toolbar = Ui.Row();
        readonly Dictionary<TextStyle, Button> buttons = new Dictionary<TextStyle, Button>();

        internal NoteEditor(Note note, Action changed) : base(NoteText.Document(note))
        {
            Style = (Style)Application.Current.FindResource(typeof(RichTextBox));
            Document.SetResourceReference(FlowDocument.ForegroundProperty, Ui.Ink);
            FontFamily = Ui.BodyFont;
            FontSize = NoteText.Size;
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            VerticalContentAlignment = VerticalAlignment.Top;
            AcceptsReturn = true;
            AllowDrop = false;
            // Only import text. External document objects and colours do not belong on the paper.
            DataObject.AddPastingHandler(this, delegate(object sender, DataObjectPastingEventArgs e) {
                if (e.SourceDataObject.GetDataPresent(DataFormats.UnicodeText)) e.FormatToApply = DataFormats.UnicodeText;
                else e.CancelCommand();
            });
            Toolbar.Visibility = Visibility.Collapsed;
            Add(TextStyle.Bold, "B", "Bold", "Ctrl+B");
            Add(TextStyle.Italic, "I", "Italic", "Ctrl+I");
            Add(TextStyle.Underline, "U", "Underline", "Ctrl+U");
            Toolbar.Children.Add(Ui.Divider().Space(3, 3).Tint(Border.BackgroundProperty, "PaperEdge"));
            Add(TextStyle.Subheading, "H₂", "Subheading", "Ctrl+Shift+H");
            Add(TextStyle.Code, "</>", "Code", "Ctrl+Shift+C");
            Toolbar.Children.Add(Ui.Divider().Space(3, 3).Tint(Border.BackgroundProperty, "PaperEdge"));
            AddList(ListKind.Bullets, "bullets", "Bullet points", "Ctrl+Shift+8");
            AddList(ListKind.Numbers, "numbers", "Numbered list", "Ctrl+Shift+7");
            AddList(ListKind.Tasks, "tasks", "Checklist", "Ctrl+Shift+9");
            Add(TextStyle.Plain, "Tₓ", "Clear formatting", "Ctrl+Space");
            TextChanged += delegate {
                NoteText.Save(Document, note);
                changed();
            };
            SelectionChanged += delegate { RefreshButtons(); };
            Toolbar.IsVisibleChanged += delegate { RefreshButtons(); };
            PreviewKeyDown += Shortcut;
            PreviewMouseLeftButtonDown += ClickTask;
            QueryCursor += TaskCursor;
        }

        void Add(TextStyle style, string glyph, string label, string keys)
        {
            var icon = Ui.Text(glyph, 16, Ui.Ink, true);
            if (style == TextStyle.Bold) icon.FontWeight = FontWeights.Bold;
            if (style == TextStyle.Italic) icon.FontStyle = FontStyles.Italic;
            if (style == TextStyle.Underline) icon.TextDecorations = TextDecorations.Underline;
            if (style == TextStyle.Code) icon.FontFamily = NoteText.Mono;
            var button = Ui.Button(icon, label, delegate { Format(style); }, 28, 31);
            button.Focusable = false;
            button.ToolTip = label + "  (" + keys + ")";
            buttons.Add(style, button);
            Toolbar.Children.Add(button);
        }

        bool Active(TextStyle style)
        {
            switch (style)
            {
                case TextStyle.Bold: return Equals(Selection.GetPropertyValue(TextElement.FontWeightProperty), FontWeights.Bold);
                case TextStyle.Italic: return Equals(Selection.GetPropertyValue(TextElement.FontStyleProperty), FontStyles.Italic);
                case TextStyle.Underline:
                    var lines = Selection.GetPropertyValue(Inline.TextDecorationsProperty) as TextDecorationCollection;
                    return lines != null && lines.Count > 0;
                case TextStyle.Subheading: return Equals(Selection.GetPropertyValue(TextElement.FontSizeProperty), NoteText.SubheadingSize);
                case TextStyle.Code: return Equals(Selection.GetPropertyValue(TextElement.FontFamilyProperty), NoteText.Mono);
                default: return false;
            }
        }

        void RefreshButtons()
        {
            if (!Toolbar.IsVisible) return;
            var current = Kind(Selection.Start.Paragraph);
            foreach (var pair in listButtons)
                pair.Value.Tint(BackgroundProperty, current == pair.Key ? "PaperActive" : "#00000000");
            foreach (var pair in buttons)
                pair.Value.Tint(BackgroundProperty, Active(pair.Key) ? "PaperActive" : "#00000000");
        }

        internal void Format(TextStyle style)
        {
            Focus();
            var caret = CaretPosition;
            var line = caret.Paragraph;
            bool wholeLine = Selection.IsEmpty && line != null && (style == TextStyle.Subheading || style == TextStyle.Plain)
                && new TextRange(line.ContentStart, line.ContentEnd).Text.Length > 0;
            if (wholeLine) Selection.Select(line.ContentStart, line.ContentEnd);

            bool apply = !Active(style);
            using (DeclareChangeBlock())
            {
                switch (style)
                {
                    case TextStyle.Bold:
                        Selection.ApplyPropertyValue(TextElement.FontWeightProperty, apply ? FontWeights.Bold : FontWeights.Normal);
                        break;
                    case TextStyle.Italic:
                        Selection.ApplyPropertyValue(TextElement.FontStyleProperty, apply ? FontStyles.Italic : FontStyles.Normal);
                        break;
                    case TextStyle.Underline:
                        Selection.ApplyPropertyValue(Inline.TextDecorationsProperty, apply ? TextDecorations.Underline : null);
                        break;
                    case TextStyle.Subheading:
                        Selection.ApplyPropertyValue(TextElement.FontSizeProperty, apply ? NoteText.SubheadingSize : NoteText.Size);
                        break;
                    case TextStyle.Code:
                        Selection.ApplyPropertyValue(TextElement.FontFamilyProperty, apply ? NoteText.Mono : Ui.BodyFont);
                        Selection.ApplyPropertyValue(TextElement.BackgroundProperty, apply ? NoteText.CodeBackground : null);
                        break;
                    case TextStyle.Plain:
                        Selection.ClearAllProperties();
                        break;
                }
            }
            if (wholeLine) CaretPosition = caret;
            RefreshButtons();
        }

        void Shortcut(object sender, KeyEventArgs e)
        {
            var modifiers = Keyboard.Modifiers;
            if (e.Key == Key.Return && modifiers == ModifierKeys.Control && ToggleTask(CaretPosition.Paragraph))
            {
                e.Handled = true;
                return;
            }
            if (modifiers == ModifierKeys.None && Selection.IsEmpty &&
                (e.Key == Key.Return || e.Key == Key.Back) && EditTask(e.Key))
            {
                e.Handled = true;
                return;
            }
            if (e.Key == Key.Return && modifiers == ModifierKeys.None && Selection.IsEmpty &&
                Active(TextStyle.Subheading) && CaretPosition.Paragraph != null &&
                new TextRange(CaretPosition, CaretPosition.Paragraph.ContentEnd).Text.Length == 0)
            {
                using (DeclareChangeBlock())
                {
                    CaretPosition = CaretPosition.InsertParagraphBreak();
                    Selection.ApplyPropertyValue(TextElement.FontSizeProperty, NoteText.Size);
                }
                e.Handled = true;
                return;
            }
            if (modifiers == ModifierKeys.Control)
            {
                if (e.Key == Key.B) Format(TextStyle.Bold);
                else if (e.Key == Key.I) Format(TextStyle.Italic);
                else if (e.Key == Key.U) Format(TextStyle.Underline);
                else if (e.Key == Key.Space) Format(TextStyle.Plain);
                else return;
            }
            else if (modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
            {
                if (e.Key == Key.H) Format(TextStyle.Subheading);
                else if (e.Key == Key.C) Format(TextStyle.Code);
                else if (e.Key == Key.D8) ToggleList(ListKind.Bullets);
                else if (e.Key == Key.D7) ToggleList(ListKind.Numbers);
                else if (e.Key == Key.D9) ToggleList(ListKind.Tasks);
                else return;
            }
            else return;
            e.Handled = true;
        }
    }
}

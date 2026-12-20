using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Klarion
{
    // All toolbar glyphs use the same 24-unit coordinate space.
    internal static class Art
    {
        static readonly Dictionary<string, string> Paths = new Dictionary<string, string> {
            { "plus", "M12 5V19 M5 12H19" },
            { "tag", "M3 4Q3 3 4 3H12L21 12Q22 13 21 14L14 21Q13 22 12 21L3 12Z M9.2 7.6A1.5 1.5 0 1 1 6.2 7.6A1.5 1.5 0 1 1 9.2 7.6Z" },
            { "edit", "M4 16L16 4Q17 3 18 4L20 6Q21 7 20 8L8 20L3 21Z M14 6L18 10" },
            { "left", "M15 6L9 12L15 18" },
            { "right", "M9 6L15 12L9 18" },
            { "minus", "M5 12H19" },
            { "close", "M6 6L18 18M18 6L6 18" },
            { "max", "M5 5H19V19H5Z" },
            { "restore", "M8 8V5H19V16H16 M5 8H16V19H5Z" },
            { "settings", "M10 3L10.5 2H13.5L14 3L14.6 5L16.7 6.2L19.3 5.7L21.3 9.1L19.4 11V13L21.3 14.9L19.3 18.3L16.7 17.8L14.6 19L13.5 22H10.5L9.4 19L7.3 17.8L4.7 18.3L2.7 14.9L4.6 13V11L2.7 9.1L4.7 5.7L7.3 6.2L9.4 5Z M15.4 12A3.4 3.4 0 1 1 8.6 12A3.4 3.4 0 1 1 15.4 12" },
            { "search", "M17.5 10.5A7 7 0 1 1 3.5 10.5A7 7 0 1 1 17.5 10.5M16 16L21 21" },
            { "note", "M5 3H19Q21 3 21 5V14L14 21H5Q3 21 3 19V5Q3 3 5 3Z M14 21V16Q14 14 16 14H21" },
            { "desktop", "M4 3.5H20Q22 3.5 22 5.5V15Q22 17 20 17H4Q2 17 2 15V5.5Q2 3.5 4 3.5Z M12 17V21M8 21H16" },
            { "pin", "M15 2.8L21.2 9Q22 10 20.8 10.4L18 10.9L14 15Q14.7 18 12.4 19L5 11.6Q6 9.3 9 10L13.1 6L13.6 3.2Q14 2 15 2.8Z M8.5 15.5L3 21" },
            { "out", "M11 4H5Q3.5 4 3.5 5.5V19Q3.5 20.5 5 20.5H18.5Q20 20.5 20 19V13 M14.5 3.5H20.5V9.5 M20 4L11 13" },
            { "more", "M5 12H5.15 M12 12H12.15 M19 12H19.15" },
            { "back", "M20 12H4 M11 5L4 12L11 19" },
            { "grid", "M4 4H10V10H4Z M14 4H20V10H14Z M4 14H10V20H4Z M14 14H20V20H14Z" },
            { "list", "M4 5H5 M9 5H20 M4 12H5 M9 12H20 M4 19H5 M9 19H20" },
            { "sort", "M3 6H14M3 11H11M3 16H8 M18 4V20M14 16L18 20L22 16" },
            { "down", "M6 9L12 15L18 9" },
            { "check", "M4.5 12L10 17.5L20 6.5" },
            { "saved", "M22 12A10 10 0 1 1 2 12A10 10 0 1 1 22 12 M7.5 12L10.5 15L16.5 9" },
            { "trash", "M3 6H21M9 6V3H15V6 M5.5 6L6.5 19Q6.6 21 8 21H16Q17.4 21 17.5 19L18.5 6M10 10V17 M14 10V17" },
            { "copy", "M11 8H19Q21 8 21 10V19Q21 21 19 21H11Q9 21 9 19V10Q9 8 11 8Z M15 5V4Q15 3 13 3H5Q3 3 3 5V13Q3 15 5 15H6" },
            { "opacity", "M12 2.5A9.5 9.5 0 1 1 12 21.5A9.5 9.5 0 1 1 12 2.5Z M12 3V21 M12 9L16.7 4.3 M12 15L20.3 6.7M12 21L21 12" },
            { "hidden", "M3 3L21 21 M9.5 5.5Q17 3.5 22 12Q21 14.5 19 16 M15 18Q8 21 2 12Q3 9.7 5.5 7.5M9 9A4 4 0 0 0 15 15" },
            { "smile", "M22 12A10 10 0 1 1 2 12A10 10 0 1 1 22 12 M8.5 9V10M15.5 9V10M8 14Q12 19 16 14" },
            { "grip", "M6 9H6.1 M12 9H12.1 M18 9H18.1 M6 15H6.1 M12 15H12.1 M18 15H18.1" },
            { "exit", "M10 4H5Q3 4 3 6V18Q3 20 5 20H10M10 12H22M17 7L22 12L17 17" },
            { "moon", "M20.8 14.1A9.2 9.2 0 0 1 9.9 3.2A9.2 9.2 0 1 0 20.8 14.1Z M17 2.5V9.5M13.5 6H20.5" },
            { "resize", "M5 20L20 5 M13 20L20 13" }
        };

        static Path Line(string data, string colour, double width, string fill)
        {
            var path = new Path { Data = Geometry.Parse(data), StrokeThickness = width,
                StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round };
            if (fill != null) path.Tint(Shape.FillProperty, fill);
            return path.Tint(Shape.StrokeProperty, colour);
        }

        internal static Viewbox Icon(string key, double size = 18, string colour = Ui.Ink, bool filled = false)
        {
            var canvas = new Canvas { Width = 24, Height = 24 };
            canvas.Children.Add(Line(Paths[key], colour, key == "more" || key == "grip" ? 3.4 :
                key == "check" || key == "plus" ? 2.3 : 1.75, filled ? colour : null));
            return new Viewbox { Child = canvas, Height = size, Width = size };
        }

        internal const int Count = 6;
        internal static readonly string[] Names = { "No doodle", "Sun", "Paper plane", "Ghost", "Heart", "Sprout", "Coffee" };
        internal static FrameworkElement Doodle(int index, double width)
        {
            var c = new Canvas { Width = 88, Height = 64 };
            const string ink = "#343030";
            switch (index)
            {
                case 1:
                    c.Children.Add(Line("M22 32C20 19 31 12 43 13C55 13 63 22 62 35C61 47 52 53 40 52C28 51 21 44 22 32Z", ink, 2.5, "#FFCA48"));
                    c.Children.Add(Line("M41 7L40 1 M55 10L59 4 M66 19L73 14 M69 32L77 31 M67 44L73 48 M55 55L58 61 M42 58V63 M29 55L26 61 M18 46L11 50 M15 32L7 32 M17 19L10 14 M28 10L24 4", Ui.Ink, 2.5, null));
                    c.Children.Add(Line("M34 37Q42 47 50 36", ink, 2.5, null));
                    c.Children.Add(Line("M35 28L35.2 31 M48 28L48.2 31", ink, 3.4, null));
                    c.Children.Add(Line("M29 35H31 M53 34H55", "#F68956", 4, null));
                    break;
                case 2:
                    c.Children.Add(Line("M16 43C5 28 -5 53 11 53C30 54 26 31 16 43 M5 62Q27 66 39 49", Ui.Ink, 2.1, null));
                    c.Children.Add(Line("M16 22L82 3L60 55L46 40L35 49L35 32Z", ink, 2.6, "#F9FFF9"));
                    c.Children.Add(Line("M35 32L82 3L43 36L35 49Z", ink, 2.2, "#62D3B1"));
                    c.Children.Add(Line("M35 49L43 36L47 40Z", ink, 2, "#46B59B"));
                    c.Children.Add(Line("M22 11L19 6 M30 10L31 2 M77 39L84 37 M74 46L81 50", Ui.Ink, 2.2, null));
                    break;
                case 3:
                    c.Children.Add(Line("M15 48C21 39 18 20 29 11C42 -1 61 7 63 22L64 31Q71 26 74 31Q78 37 65 42L69 53Q71 63 60 57L52 53Q48 64 41 58L34 53Q28 63 23 55L21 53Q11 59 15 48Z", ink, 2.6, "#FCF9FF"));
                    c.Children.Add(Line("M35 26V29 M50 24V27", ink, 4.2, null));
                    c.Children.Add(Line("M40 31Q44 36 47 30 M30 38Q20 25 13 31Q9 37 21 43", ink, 2.4, "#FCF9FF"));
                    c.Children.Add(Line("M31 33H33 M54 31H56", "#FDADA9", 4, null));
                    c.Children.Add(Line("M10 9Q10 16 4 17Q10 17 10 24Q11 18 17 17Q11 16 10 9 M76 4Q75 12 69 13Q76 14 76 21Q77 13 84 13Q77 12 76 4", ink, 2, "#FFD663"));
                    break;
                case 4:
                    c.Children.Add(Line("M44 58C-8 27 23 -10 43 14C65 -11 98 21 44 58Z", ink, 2.7, "#FF9494"));
                    c.Children.Add(Line("M34 23V26 M52 23V26 M38 31Q44 38 49 31", ink, 2.7, null));
                    c.Children.Add(Line("M13 13L7 9 M73 43L80 47 M10 30H3 M79 19L85 17", Ui.Ink, 2.7, null));
                    break;
                case 5:
                    c.Children.Add(Line("M44 35C18 36 12 20 12 10Q41 9 44 35 M44 28Q46 3 76 4Q68 30 44 28", ink, 2.6, "#7BD39B"));
                    c.Children.Add(Line("M27 21Q44 30 44 38V56M44 35Q51 22 64 13 M20 58Q44 48 68 58", Ui.Ink, 2.5, null));
                    break;
                case 6:
                    c.Children.Add(Line("M56 24Q81 19 74 36Q69 45 57 43 M14 19H61Q62 55 40 55Q14 55 14 19Z", ink, 2.7, "#FFFAEB"));
                    c.Children.Add(Line("M29 32V35 M47 32V35 M34 39Q38 44 42 39", ink, 2.6, null));
                    c.Children.Add(Line("M11 58Q42 62 73 56 M31 13C36 10 26 7 31 2 M43 12Q48 8 44 4", Ui.Ink, 2.6, null));
                    break;
            }
            return new Viewbox { Child = c, Width = width, Height = width * 64 / 88, HorizontalAlignment = HorizontalAlignment.Left };
        }
    }
}

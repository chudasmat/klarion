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
            { "bullets", "M9 5H21 M9 12H21 M9 19H21 M3 5H4 M3 12H4 M3 19H4" },
            { "numbers", "M10 7H21 M10 17H21 M2.5 5L4.5 3.5V10 M2.5 10H6.5 M2 15Q2.5 13 4.5 13.5Q7 14 5.5 16.5L2 20H6.5" },
            { "tasks", "M5 3H19Q21 3 21 5V19Q21 21 19 21H5Q3 21 3 19V5Q3 3 5 3Z M7 12L10.5 15.5L17 8.5" },
            { "trash", "M3 6H21M9 6V3H15V6 M5.5 6L6.5 19Q6.6 21 8 21H16Q17.4 21 17.5 19L18.5 6M10 10V17 M14 10V17" },
            { "copy", "M11 8H19Q21 8 21 10V19Q21 21 19 21H11Q9 21 9 19V10Q9 8 11 8Z M15 5V4Q15 3 13 3H5Q3 3 3 5V13Q3 15 5 15H6" },
            { "opacity", "M12 2.5A9.5 9.5 0 1 1 12 21.5A9.5 9.5 0 1 1 12 2.5Z M12 3V21 M12 9L16.7 4.3 M12 15L20.3 6.7M12 21L21 12" },
            { "hidden", "M3 3L21 21 M9.5 5.5Q17 3.5 22 12Q21 14.5 19 16 M15 18Q8 21 2 12Q3 9.7 5.5 7.5M9 9A4 4 0 0 0 15 15" },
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
    }
}

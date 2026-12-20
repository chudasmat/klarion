using System.Windows;
using System.Windows.Media;

namespace Klarion
{
    // The library and each sheet of paper have independent resource scopes.
    // Dynamic resources change in place, preserving focus, selection and undo.
    internal static class Theme
    {
        static readonly ResourceDictionary Light = Colours(false);
        static readonly ResourceDictionary Dark = Colours(true);

        static ResourceDictionary Colours(bool dark)
        {
            var resources = new ResourceDictionary();
            System.Action<string, string, string> pair = (key, light, night) =>
                resources[key] = Ui.Brush(dark ? night : light);
            pair("Base", "#FAFAF8", "#191A1E");
            pair("Surface", "#FFFFFF", "#24252B");
            pair("Edge", "#E5E4E0", "#383940");
            pair("InputEdge", "#DDDDDA", "#46474F");
            pair("InputFocus", "#858387", "#D7D7E2");
            pair("Ink", "#252528", "#F5F4F2");
            pair("Muted", "#66666A", "#BBBBC4");
            pair("Hint", "#79797F", "#A9A9B5");
            pair("Selected", "#EAEAE7", "#393A42");
            pair("Primary", "#252528", "#FFDF75");
            pair("OnPrimary", "#FFFFFF", "#242316");
            pair("Accent", "#252528", "#FFDF75");
            pair("Danger", "#AB3434", "#FF9C98");
            pair("SwitchOn", "#2B674F", "#68C6A2");
            pair("SwitchOff", "#AAAAAC", "#60616C");
            pair("Hover", "#10221D19", "#18FFFFFF");
            pair("Pressed", "#21221D19", "#2CFFFFFF");
            pair("Track", "#35242221", "#45FFFFFF");
            pair("Thumb", "#FFFFFF", "#25262B");
            pair("ScrollThumb", "#55262529", "#70DBDBE6");
            pair("PaperText", "#403F41", "#E0E0E6");
            pair("PaperTime", "#59585A", "#C0C0CB");
            pair("PaperHint", "#94514B43", "#AFAFBE");
            pair("PaperGrip", "#80000000", "#92FFFFFF");
            pair("PaperEdge", "#162B1708", "#30FFFFFF");
            pair("PaperFocus", "#7736230D", "#ADFFFFFF");
            pair("PaperActive", "#1C302323", "#30FFFFFF");
            var dot = new GeometryDrawing(Ui.Brush(dark ? "#23B8B9CC" : "#1970665C"), null,
                new EllipseGeometry(new Point(9, 9), .87, .87));
            var dots = new DrawingBrush(dot) { TileMode = TileMode.Tile,
                Viewport = new Rect(0, 0, 19, 19), ViewportUnits = BrushMappingMode.Absolute,
                Viewbox = new Rect(0, 0, 19, 19), ViewboxUnits = BrushMappingMode.Absolute };
            dots.Freeze();
            resources["Dots"] = dots;
            return resources;
        }

        internal static void Apply(FrameworkElement root, bool dark)
        {
            var dictionaries = root.Resources.MergedDictionaries;
            var active = dark ? Dark : Light;
            if (dictionaries.Contains(active)) return;
            dictionaries.Add(active);
            dictionaries.Remove(dark ? Light : Dark);
        }

        internal static T Tint<T>(this T element, DependencyProperty property, string colour)
            where T : FrameworkElement
        {
            if (colour.StartsWith("#")) element.SetValue(property, Ui.Brush(colour));
            else element.SetResourceReference(property, colour);
            return element;
        }
    }
}

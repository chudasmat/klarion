using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Render the same vector mark at each common Windows icon size.
class MakeIcon
{
    [STAThread]
    static void Main()
    {
        Viewbox mark;
        using (var source = File.OpenRead("tools/Mark.xaml"))
            mark = (Viewbox)XamlReader.Load(source);
        int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 128, 256 };
        using (var file = new BinaryWriter(File.Create("build/Klarion.ico")))
        using (var images = new MemoryStream())
        {
            file.Write((short)0);
            file.Write((short)1);
            file.Write((short)sizes.Length);
            foreach (int size in sizes)
            {
                mark.Measure(new Size(size, size));
                mark.Arrange(new Rect(0, 0, size, size));
                mark.UpdateLayout();
                var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
                bitmap.Render(mark);
                if (size == 40) SetupBanner(bitmap);
                if (size == 128) FinishPanel(bitmap);
                var png = new PngBitmapEncoder();
                png.Frames.Add(BitmapFrame.Create(bitmap));
                int offset = (int)images.Position;
                png.Save(images);
                file.Write((byte)size);
                file.Write((byte)size);
                file.Write((short)0);
                file.Write((short)1);
                file.Write((short)32);
                file.Write((int)images.Position - offset);
                file.Write(6 + sizes.Length * 16 + offset);
            }
            file.Write(images.ToArray());
        }
    }

    static void SetupBanner(BitmapSource mark)
    {
        var graphic = new DrawingVisual();
        using (var dc = graphic.RenderOpen())
        {
            dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, 150, 57));
            dc.DrawImage(mark, new Rect(94, 8, 40, 40));
        }
        SavePanel(graphic, 150, 57, "build/Header.bmp");
    }

    static void FinishPanel(BitmapSource mark)
    {
        var graphic = new DrawingVisual();
        using (var dc = graphic.RenderOpen())
        {
            var paper = new SolidColorBrush(Color.FromRgb(255, 244, 192));
            var dot = new SolidColorBrush(Color.FromRgb(221, 207, 153));
            dc.DrawRectangle(paper, null, new Rect(0, 0, 164, 314));
            for (int x = 10; x < 164; x += 16)
                for (int y = 12; y < 314; y += 16)
                    dc.DrawEllipse(dot, null, new Point(x, y), 1, 1);
            dc.DrawImage(mark, new Rect(36, 96, 92, 92));
        }
        SavePanel(graphic, 164, 314, "build/Finish.bmp");
    }

    static void SavePanel(DrawingVisual graphic, int width, int height, string path)
    {
        var banner = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        banner.Render(graphic);
        var encoder = new BmpBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(new FormatConvertedBitmap(banner, PixelFormats.Bgr24, null, 0)));
        using (var stream = File.Create(path)) encoder.Save(stream);
    }
}

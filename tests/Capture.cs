using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Drawing = System.Drawing;

namespace Klarion
{
    internal partial class Tests
    {
        [DllImport("dwmapi.dll")] static extern int DwmFlush();

        static void Render()
        {
            Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(delegate {}));
            DwmFlush();
            DwmFlush();
        }

        // Only read one pixel in the centre of the test swatch. Blue is the
        // underlying test window, red the note, and purple a translucent note.
        static Drawing.Color Sample(Window window)
        {
            Render();
            var p = window.PointToScreen(new Point(window.ActualWidth / 2, window.ActualHeight / 2));
            using (var image = new Drawing.Bitmap(1, 1))
            using (var graphics = Drawing.Graphics.FromImage(image))
            {
                graphics.CopyFromScreen((int)p.X, (int)p.Y, 0, 0, image.Size,
                    Drawing.CopyPixelOperation.SourceCopy);
                return image.GetPixel(0, 0);
            }
        }

        static void CaptureTest()
        {
            var back = new Window { Left = 60, Top = 60, Width = 220, Height = 220,
                Background = Brushes.Blue, ShowInTaskbar = false, Topmost = true, ShowActivated = false };
            var front = new Window { Left = 90, Top = 90, Width = 160, Height = 160,
                Background = Brushes.Red, ShowInTaskbar = false, Topmost = true, ShowActivated = false };
            Desktop.Frame(back);
            Desktop.Frame(front, true);
            try
            {
                back.Show();
                Render();
                front.Show();
                var visible = Sample(front);
                Console.WriteLine("Opaque sample {0}", visible);
                Check(visible.R > 230 && visible.B < 20, "Opaque note visible in capture");
                Check(Desktop.SetHidden(front, true), "Set and verify capture exclusion");
                var hidden = Sample(front);
                Console.WriteLine("Hidden sample {0}", hidden);
                Check(hidden.B > 230 && hidden.R < 20, "Underlying test window visible instead");
                front.Opacity = 0.5;
                Check(Desktop.SetHidden(front, true), "Set and verify exclusion at 50%");
                hidden = Sample(front);
                Console.WriteLine("Hidden translucent sample {0}", hidden);
                Check(hidden.B > 230 && hidden.R < 20, "Translucent note excluded");
                Check(Desktop.SetHidden(front, false), "Disable exclusion");
                var blended = Sample(front);
                Console.WriteLine("Translucent sample {0}", blended);
                Check(blended.B > 100 && blended.B < 155 && blended.R > 100 && blended.R < 155,
                    "Translucent note visible again");
            }
            finally { front.Close(); back.Close(); }
        }
    }
}

using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Shell;
using System.Windows.Media;
using Forms = System.Windows.Forms;

namespace Klarion
{
    internal static class Desktop
    {
        internal const uint Exclude = 0x11;

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool SetWindowDisplayAffinity(IntPtr hwnd, uint affinity);
        [DllImport("user32.dll", SetLastError = true)]
        internal static extern bool GetWindowDisplayAffinity(IntPtr hwnd, out uint affinity);
        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
        [DllImport("dwmapi.dll")]
        static extern int DwmIsCompositionEnabled(out bool enabled);

        internal static void Frame(Window window, bool note = false)
        {
            window.WindowStyle = WindowStyle.None;
            window.AllowsTransparency = note;
            window.ResizeMode = ResizeMode.CanResize;
            window.UseLayoutRounding = true;
            window.FontFamily = new FontFamily("Segoe UI");
            TextOptions.SetTextFormattingMode(window, TextFormattingMode.Display);
            WindowChrome.SetWindowChrome(window, new WindowChrome {
                CaptionHeight = 0, ResizeBorderThickness = new Thickness(note ? 10 : 6), CornerRadius = new CornerRadius(0),
                GlassFrameThickness = new Thickness(0), UseAeroCaptionButtons = false
            });
            window.SourceInitialized += delegate {
                int round = 2;
                DwmSetWindowAttribute(Handle(window), 33, ref round, 4);
            };
        }

        internal static IntPtr Handle(Window window) { return new WindowInteropHelper(window).Handle; }

        internal static bool CaptureSupported
        {
            get
            {
                bool enabled;
                return Environment.OSVersion.Version.Build >= 19041 &&
                    DwmIsCompositionEnabled(out enabled) == 0 && enabled;
            }
        }

        internal static bool SetHidden(Window window, bool hidden)
        {
            if (hidden && !CaptureSupported) return false;
            IntPtr hwnd = Handle(window);
            uint value = hidden ? Exclude : 0, actual;
            return SetWindowDisplayAffinity(hwnd, value) &&
                GetWindowDisplayAffinity(hwnd, out actual) && actual == value;
        }

        internal static double Scale
        {
            get
            {
                using (var g = System.Drawing.Graphics.FromHwnd(IntPtr.Zero)) return g.DpiX / 96.0;
            }
        }

        internal static Rect WorkArea(double x, double y)
        {
            double dpi = Scale;
            var screen = Forms.Screen.FromPoint(new System.Drawing.Point((int)(x * dpi), (int)(y * dpi)));
            var rect = screen.WorkingArea;
            return new Rect(rect.X / dpi, rect.Y / dpi, rect.Width / dpi, rect.Height / dpi);
        }

        internal static double Clamp(double value, double low, double high)
        {
            if (Double.IsNaN(value)) return low;
            return Math.Max(low, Math.Min(value, high));
        }
    }
}

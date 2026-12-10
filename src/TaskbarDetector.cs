using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Leia
{
    internal sealed class DesktopSurface
    {
        public Rectangle Screen, Rail, Taskbar;
        public string Device;
        public bool AutoHide, FullScreen, HasTaskbar;
        public float Dpi;
        public int Edge;
    }

    internal static class TaskbarDetector
    {
        public static DesktopSurface Read(string preferred, int petHeight, double widthRatio)
        {
            Screen chosen = Screen.PrimaryScreen;
            foreach (Screen screen in Screen.AllScreens)
                if (screen.DeviceName == preferred) { chosen = screen; break; }

            var area = chosen.Bounds;
            var data = new Native.AppBar { Size = (uint)Marshal.SizeOf(typeof(Native.AppBar)) };
            IntPtr shell = IntPtr.Zero;
            Rectangle bar = Rectangle.Empty;
            Native.EnumWindows(delegate(IntPtr hwnd, IntPtr unused)
            {
                string kind = Native.ClassName(hwnd);
                if (kind != "Shell_TrayWnd" && kind != "Shell_SecondaryTrayWnd") return true;
                Native.Rect rect;
                if (!Native.GetWindowRect(hwnd, out rect)) return true;
                var test = rect.Rectangle;
                if (Screen.FromRectangle(test).DeviceName != chosen.DeviceName) return true;
                shell = hwnd;
                bar = test;
                return false;
            }, IntPtr.Zero);
            Rectangle official = Rectangle.Empty;
            if (chosen.Primary && Native.SHAppBarMessage(Native.AppBarGetTaskbar, ref data) != UIntPtr.Zero)
                official = data.Bounds.Rectangle;
            if (bar.IsEmpty && !official.IsEmpty) bar = official;

            int edge = bar.IsEmpty ? 3 : GetEdge(area, bar);
            bool autoHide = false;
            for (int i = 0; i < 4; i++)
            {
                data.Edge = (uint)i;
                data.Bounds = new Native.Rect(area);
                ulong handle = Native.SHAppBarMessage(Native.AppBarAutoHide, ref data).ToUInt64();
                IntPtr autoWindow = new IntPtr(unchecked((long)handle));
                string kind = autoWindow == IntPtr.Zero ? "" : Native.ClassName(autoWindow);
                if (autoWindow != IntPtr.Zero && (autoWindow == shell ||
                    kind == "Shell_TrayWnd" || kind == "Shell_SecondaryTrayWnd"))
                {
                    Native.Rect autoBounds;
                    if (Native.GetWindowRect(autoWindow,out autoBounds)) bar = autoBounds.Rectangle;
                    edge = i;
                    autoHide = true;
                    break;
                }
            }

            float dpi = DpiFor(area);
            int ownHeight = (int)Math.Ceiling(petHeight*dpi);
            int padding = (int)Math.Ceiling(ownHeight*widthRatio)+3;
            int margin = Math.Min(padding, Math.Max(0, area.Width/2-5));
            int left = area.Left+margin;
            int right = area.Right-margin;
            int y = area.Bottom-Math.Max(5, (int)Math.Round(6*dpi));
            if (!bar.IsEmpty)
            {
                var visible = Rectangle.Intersect(bar, area);
                if (edge == 3 && visible.Height > 4)
                    y = visible.Top;
                else if (edge == 1 && visible.Height > 4)
                    y = Math.Min(y, visible.Bottom + ownHeight+4);
                else if (edge == 0 && visible.Width > 4)
                    left = Math.Min(right-1, left+visible.Width);
                else if (edge == 2 && visible.Width > 4)
                    right = Math.Max(left+1, right-visible.Width);
            }
            else if (chosen.WorkingArea.Bottom < area.Bottom)
                y = chosen.WorkingArea.Bottom;

            return new DesktopSurface {
                Screen = area, Rail = new Rectangle(left,y,Math.Max(1,right-left),1),
                Device = chosen.DeviceName, AutoHide = autoHide, Dpi = dpi,
                FullScreen = ForegroundCovers(area), HasTaskbar = !bar.IsEmpty, Taskbar = bar, Edge = edge
            };
        }

        private static int GetEdge(Rectangle monitor, Rectangle bar)
        {
            if (bar.Width >= bar.Height)
                return bar.Top + (long)bar.Bottom < monitor.Top + (long)monitor.Bottom ? 1 : 3;
            return bar.Left + (long)bar.Right < monitor.Left + (long)monitor.Right ? 0 : 2;
        }

        internal static float DpiFor(Rectangle area)
        {
            IntPtr handle = Native.MonitorFromPoint(new Native.Pt(area.Left+area.Width/2, area.Top+area.Height/2), 2);
            uint x, y;
            return Native.GetDpiForMonitor(handle,0,out x,out y) == 0 && x > 0 ? x/96f : 1f;
        }

        internal static bool ForegroundCovers(Rectangle screen)
        {
            return WindowCovers(screen,Native.GetForegroundWindow());
        }

        internal static bool WindowCovers(Rectangle screen, IntPtr window)
        {
            if (window == IntPtr.Zero || Native.IsIconic(window) || !Native.IsWindowVisible(window)) return false;
            switch (Native.ClassName(window))
            {
                case "Progman": case "WorkerW": case "Shell_TrayWnd": case "Shell_SecondaryTrayWnd": return false;
            }
            Native.Rect rect;
            int cloaked;
            if (Native.DwmGetWindowAttribute(window,14,out cloaked,4) == 0 && cloaked != 0) return false;
            if (Native.DwmGetWindowAttribute(window,9,out rect,16) != 0 && !Native.GetWindowRect(window,out rect)) return false;
            var bounds = rect.Rectangle;
            long style = Native.GetWindowLongPtr(window,-16).ToInt64();
            if ((style & 0x01c00000L) == 0x01c00000L) return false;  // A maximized, captioned window.
            return bounds.Left <= screen.Left+2 && bounds.Top <= screen.Top+2 &&
                bounds.Right >= screen.Right-2 && bounds.Bottom >= screen.Bottom-2;
        }
    }
}

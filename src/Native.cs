using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

namespace Leia
{
    internal static class Native
    {
        internal const int WsExTopmost = 0x8, WsExTransparent = 0x20, WsExToolWindow = 0x80,
            WsExLayered = 0x80000, WsExNoActivate = 0x08000000;
        internal static readonly IntPtr Topmost = new IntPtr(-1);
        internal const uint SwpNoSize = 1, SwpNoMove = 2, SwpNoZOrder = 4,
            SwpNoActivate = 0x10, SwpShow = 0x40, SwpHide = 0x80;
        internal const int WmMouseActivate = 0x21, WmCaptureChanged = 0x215, WmCancelMode = 0x1f;
        internal const int WmLeftDown = 0x201, WmLeftUp = 0x202, WmRightUp = 0x205;
        internal const int WmDisplayChange = 0x7e, WmDpiChanged = 0x02e0, WmSettingChange = 0x1a;
        internal const uint AppBarGetTaskbar = 5, AppBarAutoHide = 11;

        [StructLayout(LayoutKind.Sequential)] internal struct Pt
        {
            public int X, Y;
            public Pt(int x, int y) { X = x; Y = y; }
            public Point Point { get { return new Point(X,Y); } }
        }
        [StructLayout(LayoutKind.Sequential)] internal struct Rect
        {
            public int Left, Top, Right, Bottom;
            public Rect(Rectangle r) { Left=r.Left; Top=r.Top; Right=r.Right; Bottom=r.Bottom; }
            public Rectangle Rectangle { get { return Rectangle.FromLTRB(Left,Top,Right,Bottom); } }
        }
        [StructLayout(LayoutKind.Sequential)] internal struct Blend
        {
            public byte Operation, Flags, Alpha, Format;
        }
        [StructLayout(LayoutKind.Sequential)] internal struct BitmapInfo
        {
            public uint Size;
            public int Width, Height;
            public ushort Planes, BitCount;
            public uint Compression, SizeImage;
            public int XResolution, YResolution;
            public uint ColorsUsed, ColorsImportant;
        }
        [StructLayout(LayoutKind.Sequential)] internal struct AppBar
        {
            public uint Size;
            public IntPtr Window;
            public uint Message, Edge;
            public Rect Bounds;
            public IntPtr Param;
        }

        internal delegate bool EnumWindowsProc(IntPtr window, IntPtr param);
        [DllImport("user32.dll")] internal static extern bool EnumWindows(EnumWindowsProc callback, IntPtr param);
        [DllImport("user32.dll", CharSet=CharSet.Unicode)] internal static extern int GetClassName(IntPtr hwnd, StringBuilder name, int count);
        [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);
        [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll", EntryPoint="GetWindowLongPtrW")] internal static extern IntPtr GetWindowLongPtr(IntPtr hwnd, int index);
        [DllImport("user32.dll")] internal static extern IntPtr MonitorFromPoint(Pt point, uint flags);
        [DllImport("user32.dll")] internal static extern bool GetCursorPos(out Pt point);
        [DllImport("user32.dll")] internal static extern IntPtr SetCapture(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern bool ReleaseCapture();
        [DllImport("user32.dll")] internal static extern IntPtr GetCapture();
        [DllImport("user32.dll")] internal static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] internal static extern IntPtr GetThreadDpiAwarenessContext();
        [DllImport("user32.dll")] internal static extern bool SetProcessDpiAwarenessContext(IntPtr context);
        [DllImport("user32.dll")] internal static extern bool AreDpiAwarenessContextsEqual(IntPtr first, IntPtr second);
        [DllImport("user32.dll", SetLastError=true)] internal static extern bool SetWindowPos(IntPtr hwnd, IntPtr order, int x, int y, int w, int h, uint flags);
        [DllImport("user32.dll")] internal static extern IntPtr GetDC(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);
        [DllImport("user32.dll", SetLastError=true)]
        internal static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr dest, ref Pt position, ref Pt size,
            IntPtr source, ref Pt zero, uint key, ref Blend blend, uint flags);
        [DllImport("gdi32.dll")] internal static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] internal static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapInfo info, uint colors, out IntPtr bits, IntPtr mapping, uint offset);
        [DllImport("gdi32.dll")] internal static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("gdi32.dll")] internal static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")] internal static extern bool DeleteDC(IntPtr dc);
        [DllImport("shell32.dll")] internal static extern UIntPtr SHAppBarMessage(uint message, ref AppBar data);
        [DllImport("shcore.dll")] internal static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint x, out uint y);
        [DllImport("dwmapi.dll")] internal static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out Rect data, int bytes);
        [DllImport("dwmapi.dll")] internal static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out int data, int bytes);
        [DllImport("user32.dll")] internal static extern IntPtr WindowFromPoint(Pt point);
        [DllImport("user32.dll")] internal static extern uint GetGuiResources(IntPtr process, uint flags);
        [DllImport("user32.dll")] internal static extern uint GetMessagePos();

        internal static string ClassName(IntPtr window)
        {
            var name = new StringBuilder(128);
            GetClassName(window, name, name.Capacity);
            return name.ToString();
        }
        internal static Point Cursor()
        {
            Pt point;
            GetCursorPos(out point);
            return point.Point;
        }

        internal static Point MessagePoint()
        {
            uint value = GetMessagePos();
            return new Point(unchecked((short)value), unchecked((short)(value >> 16)));
        }
    }
}

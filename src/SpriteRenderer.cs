using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Leia
{
    internal sealed class LayeredSprite : NativeWindow, IDisposable
    {
        private IntPtr dc, dib, original;
        private Bitmap pixels;
        private Graphics graphics;
        private Point origin;
        private Size size;
        public bool Shown { get; private set; }
        public event System.Action<int> MouseMessage;
        public event System.Action DisplayChanged;

        public LayeredSprite(string name, bool passThrough)
        {
            CreateHandle(new CreateParams {
                Caption = name, Width = 1, Height = 1, Style = unchecked((int)0x80000000),
                ExStyle = Native.WsExLayered | Native.WsExNoActivate | Native.WsExToolWindow |
                          Native.WsExTopmost | (passThrough ? Native.WsExTransparent : 0)
            });
        }

        protected override void WndProc(ref Message message)
        {
            switch (message.Msg)
            {
                case Native.WmMouseActivate:
                    message.Result = new IntPtr(3); // MA_NOACTIVATE
                    return;
                case Native.WmLeftDown: case Native.WmLeftUp: case Native.WmRightUp:
                case Native.WmCancelMode: case Native.WmCaptureChanged:
                    if (MouseMessage != null) MouseMessage(message.Msg);
                    break;
                case Native.WmDpiChanged: case Native.WmDisplayChange: case Native.WmSettingChange:
                    if (DisplayChanged != null) DisplayChanged();
                    if (message.Msg == Native.WmDpiChanged) return;
                    break;
            }
            base.WndProc(ref message);
        }

        public void Update(Point location, Size dimensions, System.Action<Graphics> paint)
        {
            if (size != dimensions) Resize(dimensions);
            graphics.Clear(Color.Transparent);
            paint(graphics);
            graphics.Flush();
            var position = new Native.Pt(location.X,location.Y);
            var extent = new Native.Pt(size.Width,size.Height);
            var source = new Native.Pt(0,0);
            var blend = new Native.Blend { Alpha = 255, Format = 1 };
            IntPtr screen = Native.GetDC(IntPtr.Zero);
            try
            {
                if (!Native.UpdateLayeredWindow(Handle,screen,ref position,ref extent,dc,ref source,0,ref blend,2))
                    throw new Win32Exception(Marshal.GetLastWin32Error());
            }
            finally { Native.ReleaseDC(IntPtr.Zero,screen); }
            origin = location;
        }

        public void Move(Point location)
        {
            if (origin != location && Native.SetWindowPos(Handle,IntPtr.Zero,location.X,location.Y,0,0,
                    Native.SwpNoSize | Native.SwpNoZOrder | Native.SwpNoActivate))
                origin = location;
        }

        public void Show(bool shown)
        {
            if (shown == Shown) return;
            Native.SetWindowPos(Handle,Native.Topmost,0,0,0,0,Native.SwpNoMove | Native.SwpNoSize |
                Native.SwpNoActivate | (shown ? Native.SwpShow : Native.SwpHide));
            Shown = shown;
        }

        private void Resize(Size newSize)
        {
            ReleaseBuffer();
            var info = new Native.BitmapInfo {
                Size = (uint)Marshal.SizeOf(typeof(Native.BitmapInfo)), Width = newSize.Width, Height = -newSize.Height,
                Planes = 1, BitCount = 32
            };
            dc = Native.CreateCompatibleDC(IntPtr.Zero);
            IntPtr storage;
            dib = Native.CreateDIBSection(dc,ref info,0,out storage,IntPtr.Zero,0);
            if (dc == IntPtr.Zero || dib == IntPtr.Zero)
            {
                ReleaseBuffer();
                throw new Win32Exception("Impossibile creare la superficie di Leia.");
            }
            original = Native.SelectObject(dc,dib);
            pixels = new Bitmap(newSize.Width,newSize.Height,newSize.Width*4,PixelFormat.Format32bppPArgb,storage);
            graphics = Graphics.FromImage(pixels);
            graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            graphics.PixelOffsetMode = PixelOffsetMode.Half;
            size = newSize;
        }

        private void ReleaseBuffer()
        {
            if (graphics != null) { graphics.Dispose(); graphics = null; }
            if (pixels != null) { pixels.Dispose(); pixels = null; }
            if (original != IntPtr.Zero) { Native.SelectObject(dc,original); original = IntPtr.Zero; }
            if (dib != IntPtr.Zero) { Native.DeleteObject(dib); dib = IntPtr.Zero; }
            if (dc != IntPtr.Zero) { Native.DeleteDC(dc); dc = IntPtr.Zero; }
        }

        public void Dispose()
        {
            DestroyHandle();
            ReleaseBuffer();
        }
    }

    internal sealed class SpriteRenderer : IDisposable
    {
        private readonly Bitmap atlas, hat, butterfly;
        private readonly AnimationEngine animation;
        private LayeredSprite effect;
        private bool mirrored, party;
        private Cel last;
        private float scale;
        private DateTime butterflyFrame;
        private Rectangle currentSource;
        private float headX, headY;
        private const int HatRoom = 32;
        public readonly LayeredSprite Pet;
        public int Updates { get; private set; }

        public SpriteRenderer(string folder, AnimationEngine engine)
        {
            animation = engine;
            atlas = new Bitmap(Path.Combine(folder,"leia-atlas.png"));
            hat = new Bitmap(Path.Combine(folder,"party.png"));
            butterfly = new Bitmap(Path.Combine(folder,"butterfly.png"));
            foreach (var cel in animation.Data.cels.Values)
                if (cel.Length < 2 || !new Rectangle(Point.Empty,atlas.Size).Contains(
                    new Rectangle(cel[0],cel[1],animation.Data.cellWidth,animation.Data.cellHeight)))
                    throw new InvalidDataException("Cella esterna all'atlante.");
            Pet = new LayeredSprite("Leia • Desktop Companion", false);
        }

        public void Present(double x, int railY, int facing, int height, float dpi, bool hatOn, PointF? effectPoint)
        {
            Cel frame = animation.Frame;
            float factor = dpi*height/animation.Data.nominalHeight;
            bool mirror = (facing == 1) != animation.FacingRight;
            int width = Pixels(animation.Data.cellWidth,factor);
            int totalHeight = Pixels(animation.Data.cellHeight+HatRoom,factor);
            int anchor = mirror ? animation.Data.cellWidth-frame.anchor[0] : frame.anchor[0];
            var origin = new Point((int)Math.Round(x)-Pixels(anchor,factor),
                railY-Pixels(frame.anchor[1]+HatRoom,factor));
            if (last == null || last.cel != frame.cel || scale != factor || mirrored != mirror || party != hatOn)
            {
                currentSource = animation.Source(frame);
                scale = factor;
                mirrored = mirror;
                party = hatOn;
                if (party) FindHead();
                Pet.Update(origin,new Size(width,totalHeight),PaintPet);
                Updates++;
                last = frame;
            }
            else Pet.Move(origin);
            Pet.Show(true);
            DrawEffect(effectPoint,factor);
        }

        private static int Pixels(int value, float factor) { return (int)Math.Round(value*factor); }

        private void PaintPet(Graphics canvas)
        {
            int w = Pixels(animation.Data.cellWidth,scale), y = Pixels(HatRoom,scale);
            int h = Pixels(animation.Data.cellHeight+HatRoom,scale)-y;
            if (mirrored)
            {
                canvas.TranslateTransform(w,0);
                canvas.ScaleTransform(-1,1);
            }
            canvas.DrawImage(atlas,new Rectangle(0,y,w,h),currentSource,GraphicsUnit.Pixel);
            if (party)
                canvas.DrawImage(hat,new Rectangle((int)(headX*scale),(int)(headY*scale),
                    Pixels(hat.Width,scale),Pixels(hat.Height,scale)),new Rectangle(Point.Empty,hat.Size),GraphicsUnit.Pixel);
            canvas.ResetTransform();
        }

        private void FindHead()
        {
            for (int y = currentSource.Top; y < currentSource.Bottom; y++)
                for (int x = currentSource.Left; x < currentSource.Right; x++)
                    if (atlas.GetPixel(x,y).A > 0)
                    {
                        headX = x-currentSource.X-12;
                        headY = y-currentSource.Y+HatRoom-27;
                        return;
                    }
        }

        private void DrawEffect(PointF? point, float factor)
        {
            if (!point.HasValue) { if (effect != null) effect.Show(false); return; }
            if (effect == null) effect = new LayeredSprite("Leia • Farfalla",true);
            int w = Math.Max(1,Pixels(butterfly.Width,factor)), h = Math.Max(1,Pixels(butterfly.Height,factor));
            var pos = new Point((int)point.Value.X-w/2,(int)point.Value.Y-h/2);
            var now = DateTime.UtcNow;
            if (!effect.Shown || (now-butterflyFrame).TotalMilliseconds >= 90)
            {
                int wing = (now.Ticks/900000) % 2 == 0 ? 1 : Math.Max(1,w/5);
                effect.Update(pos,new Size(w,h),delegate(Graphics canvas) {
                    canvas.DrawImage(butterfly,new Rectangle(wing,0,Math.Max(1,w-2*wing),h),
                        new Rectangle(Point.Empty,butterfly.Size),GraphicsUnit.Pixel);
                });
                butterflyFrame = now;
            }
            else effect.Move(pos);
            effect.Show(true);
        }

        public void Hide()
        {
            Pet.Show(false);
            if (effect != null) effect.Show(false);
        }

        public void Dispose()
        {
            Pet.Dispose();
            if (effect != null) effect.Dispose();
            atlas.Dispose();
            hat.Dispose();
            butterfly.Dispose();
        }
    }
}

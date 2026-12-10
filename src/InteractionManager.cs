using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Leia
{
    internal sealed class InteractionManager
    {
        private readonly LayeredSprite pet;
        private readonly BehaviorEngine behavior;
        private readonly Queue<double> contacts = new Queue<double>();
        private readonly System.Action menu;
        private bool pressed, dragging, pending, rapidConsumed;
        private Point start, lastClick, priorCursor;
        private double time, singleAt, offset, pointerSpeed;
        private float dpi = 1;
        private Settings settings;
        private bool enabled;

        public InteractionManager(LayeredSprite window, BehaviorEngine engine, System.Action contextMenu)
        {
            pet = window;
            behavior = engine;
            menu = contextMenu;
            priorCursor = Native.Cursor();
            pet.MouseMessage += OnMessage;
        }

        public void Cancel()
        {
            enabled = pending = pressed = dragging = rapidConsumed = false;
            contacts.Clear();
            if (Native.GetCapture() == pet.Handle) Native.ReleaseCapture();
        }

        private void OnMessage(int message)
        {
            if (message == Native.WmRightUp) { Cancel(); menu(); return; }
            if (message == Native.WmCancelMode)
            {
                pressed = dragging = false;
                return;
            }
            if (!enabled) return;
            var cursor = Native.MessagePoint();
            if (message == Native.WmLeftDown)
            {
                pressed = true;
                dragging = false;
                start = cursor;
                offset = behavior.X-cursor.X;
                Native.SetCapture(pet.Handle);
                return;
            }
            if (message == Native.WmLeftUp && pressed) Release(cursor);
        }

        private void Release(Point cursor)
        {
            bool moved = dragging || Moved(cursor,start,7*dpi);
            pressed = dragging = false;
            if (Native.GetCapture() == pet.Handle) Native.ReleaseCapture();
            if (moved) { pending = false; behavior.Drag(cursor.X+offset); }
            else Register(cursor);
        }

        internal void Register(Point cursor)
        {
            while (contacts.Count > 0 && time-contacts.Peek() > 2.0) contacts.Dequeue();
            if (contacts.Count < 2) rapidConsumed = false;
            contacts.Enqueue(time);
            if (contacts.Count >= 4)
            {
                pending = false;
                if (!rapidConsumed) { behavior.Contact(false,true,settings.Intensity); rapidConsumed = true; }
                return;
            }
            if (pending && time <= singleAt && !Moved(lastClick,cursor,
                Math.Max(5,Math.Max(SystemInformation.DoubleClickSize.Width,SystemInformation.DoubleClickSize.Height))*dpi))
            {
                pending = false;
                behavior.Contact(true,false,settings.Intensity);
            }
            else
            {
                pending = true;
                lastClick = cursor;
                singleAt = time + SystemInformation.DoubleClickTime/1000.0;
            }
        }

        public bool Tick(double dt, Settings preferences, float factor, bool canInteract)
        {
            time += dt;
            settings = preferences;
            enabled = canInteract;
            dpi = factor;
            if (!enabled) return false;
            var cursor = Native.Cursor();
            if (pressed)
            {
                // A background window can lose capture outside its own visible area.
                int button = SystemInformation.MouseButtonsSwapped ? 2 : 1;
                if (Native.GetAsyncKeyState(button) >= 0) { Release(cursor); return false; }
                if (!dragging && Moved(cursor,start,7*dpi)) dragging = true;
                if (dragging) { pending = false; behavior.Drag(cursor.X+offset); return true; }
            }
            if (pending && time >= singleAt)
            {
                pending = false;
                behavior.Contact(false,false,settings.Intensity);
            }
            double dx = cursor.X-priorCursor.X, dy = cursor.Y-priorCursor.Y;
            pointerSpeed = .5*pointerSpeed + .5*Math.Sqrt(dx*dx+dy*dy)/Math.Max(.01,dt);
            priorCursor = cursor;
            if (!pressed) behavior.Cursor(cursor,pointerSpeed,settings.Intensity,settings.Profile);
            return false;
        }

        private static bool Moved(Point a, Point b, double threshold)
        {
            return Math.Abs(a.X-b.X) >= threshold || Math.Abs(a.Y-b.Y) >= threshold;
        }
    }
}

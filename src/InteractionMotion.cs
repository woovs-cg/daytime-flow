using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace GradientWallpaper
{
    // Animate paint only. Hit testing, clicks and slider positions stay synchronous.
    internal sealed class InteractionMotion
    {
        private readonly Control owner;
        private readonly Timer timer = new Timer { Interval = 15 };
        private readonly Stopwatch clock = new Stopwatch();
        private bool held, completingPress, expanded;
        private double hover, press;

        public bool Inside { get; private set; }
        public double Hover { get { return MainWindow.Ease(hover); } }
        public double Press { get { return MainWindow.Ease(press); } }

        public InteractionMotion(Control owner)
        {
            this.owner = owner;
            timer.Tick += (s, e) => Advance();
            owner.Disposed += (s, e) => timer.Dispose();
            owner.MouseEnter += (s, e) => { Inside = true; Update(); };
            owner.MouseLeave += (s, e) => { Inside = false; Update(); };
            owner.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) SetPressed(true); };
            owner.MouseUp += (s, e) => { if (e.Button == MouseButtons.Left) SetPressed(false); };
            owner.MouseCaptureChanged += (s, e) => { if (!owner.Capture) SetPressed(false); };
            owner.LostFocus += (s, e) => SetPressed(false);
            owner.EnabledChanged += (s, e) => Update();
            owner.VisibleChanged += (s, e) => Update();
            owner.KeyDown += (s, e) => { if (IsActionKey(e.KeyCode)) SetPressed(true); };
            owner.KeyUp += (s, e) => { if (IsActionKey(e.KeyCode)) SetPressed(false); };
        }

        private bool IsActionKey(Keys key)
        {
            if (owner is ButtonBase) return key == Keys.Space || (owner is Button && key == Keys.Enter);
            return key == Keys.Left || key == Keys.Right || key == Keys.Up || key == Keys.Down ||
                key == Keys.Home || key == Keys.End || key == Keys.PageUp || key == Keys.PageDown;
        }

        public void SetExpanded(bool value)
        {
            expanded = value;
            Update();
        }

        private void SetPressed(bool value)
        {
            if (held == value) return;
            held = value;
            // A quick tap may finish before the first timer tick.
            if (value) completingPress = true;
            Update();
        }

        private void Update()
        {
            if (owner.IsDisposed || owner.Disposing) return;
            if (!owner.Enabled || !owner.Visible)
            {
                Inside = held = completingPress = expanded = false;
                hover = press = 0;
            }
            else if (!MainWindow.AnimationsEnabled)
            {
                completingPress = false;
                hover = Inside || expanded ? 1 : 0;
                press = held ? 1 : 0;
            }
            else if (completingPress || hover != (Inside || expanded ? 1 : 0) || press != (held ? 1 : 0))
            {
                if (!timer.Enabled) { clock.Restart(); timer.Start(); }
                return;
            }
            timer.Stop();
            owner.Invalidate();
        }

        private void Advance()
        {
            double ms = clock.Elapsed.TotalMilliseconds;
            clock.Restart();
            bool hot = Inside || expanded;
            hover = hot ? Math.Min(1, hover + ms / 150) : Math.Max(0, hover - ms / 180);
            press = held || completingPress ? Math.Min(1, press + ms / 75) : Math.Max(0, press - ms / 140);
            if (press == 1) completingPress = false;
            if (hover == (hot ? 1 : 0) && press == (held ? 1 : 0)) timer.Stop();
            owner.Invalidate();
        }

        public Color Tint(Color normal, Color highlight, Color down)
        {
            return MainWindow.MixColor(MainWindow.MixColor(normal, highlight, Hover), down, Press);
        }
    }
}

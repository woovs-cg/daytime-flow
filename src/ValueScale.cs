using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace GradientWallpaper
{
    internal sealed class ValueScale : Control
    {
        private readonly InteractionMotion motion;
        private readonly bool percent;
        private int Step { get { return percent ? 1 : 25; } }
        private int Minimum { get { return percent ? 0 : 25; } }
        private int LastStop { get { return percent ? 100 : 11; } }
        private Language language = Language.Default;
        private int value = 100;
        private int dragX = -1;

        public ValueScale(bool percent = false)
        {
            motion = new InteractionMotion(this);
            this.percent = percent;
            SetStyle(ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
            DoubleBuffered = true;
            TabStop = true;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.Slider;
            Font = new Font("Segoe UI", 8);
        }

        public event EventHandler ValueChanged;

        public int Value
        {
            get { return value; }
            set
            {
                int snapped = percent ? Math.Max(0, Math.Min(100, value)) : SnapSpeed(value);
                if (this.value == snapped) return;
                this.value = snapped;
                Invalidate();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
                AccessibilityNotifyClients(AccessibleEvents.ValueChange, -1);
            }
        }

        public static int SnapSpeed(int value)
        {
            const int Step = 25, LastStop = 11;
            int bounded = Math.Max(Step, Math.Min(Step * (LastStop + 1), value));
            return ((bounded + Step / 2) / Step) * Step;
        }

        public void SetLanguage(Language selected)
        {
            language = selected;
            AccessibleName = language[percent ? TextKey.Strength : TextKey.Speed];
            Invalidate();
        }

        public string Format(int value)
        {
            if (percent) return value.ToString(language.Culture) + "%";
            return (value / 100m).ToString("0.##", language.Culture) + "×";
        }

        private int Inset { get { return percent ? Height / 2 : Height * 19 / 47; } }
        private int RailWidth { get { return Math.Max(1, Width - 2 * Inset); } }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color rail = Enabled ? motion.Tint(Color.FromArgb(108, 105, 132), Color.FromArgb(147, 141, 176), Color.FromArgb(164, 157, 196)) : Color.FromArgb(73, 75, 88);
            Color active = Enabled ? motion.Tint(ForeColor, Color.FromArgb(228, 219, 255), Color.White) : Color.FromArgb(123, 125, 138);
            Color text = Enabled ? Color.FromArgb(200, 198, 218) : Color.FromArgb(146, 148, 161);
            int y = percent ? Height / 2 : Height * 11 / 47;
            int knob = dragX >= 0 ? dragX :
                Inset + (int)Math.Round(RailWidth * (double)(value - Minimum) / (Step * LastStop));
            int radius = Math.Max(4, percent ? Height * 8 / 28 : Height * 8 / 47);

            using (var railPen = new Pen(rail, Math.Max(2, radius / 2f)))
            using (var activePen = new Pen(active, railPen.Width))
            using (var tickPen = new Pen(active))
            {
                railPen.StartCap = railPen.EndCap = LineCap.Round;
                activePen.StartCap = activePen.EndCap = LineCap.Round;
                graphics.DrawLine(railPen, Inset, y, Width - Inset, y);
                if (Enabled) graphics.DrawLine(activePen, Inset, y, knob, y);
                for (int i = 0; !percent && i <= LastStop; i++)
                {
                    int x = Inset + RailWidth * i / LastStop;
                    graphics.DrawLine(tickPen, x, y + Height * 7 / 47, x, y + Height * 13 / 47);
                    int stop = (i + 1) * Step;
                    var box = new Rectangle(x - Inset, Height * 28 / 47, Inset * 2 + 1, Height * 18 / 47);
                    TextRenderer.DrawText(graphics, Format(stop), Font, box, stop == value ? active : text,
                        TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            }
            DrawThumb(graphics, knob, y, radius, active, Focused && ShowFocusCues, motion);
        }

        internal static void DrawThumb(Graphics g, int x, int y, int radius, Color color, bool focused, InteractionMotion motion)
        {
            float glow = (float)Math.Max(motion.Hover, motion.Press);
            float outer = radius * 1.32f;
            if (glow > 0)
            {
                using (var halo = new SolidBrush(Color.FromArgb((int)(glow * 55 + motion.Press * 40), color)))
                    g.FillEllipse(halo, x - outer, y - outer, outer * 2, outer * 2);
            }
            float r = radius * (float)(1 + .16 * motion.Hover - .28 * motion.Press);
            var bounds = new RectangleF(x - r, y - r, r * 2, r * 2);
            using (var fill = new SolidBrush(color))
            using (var edge = new Pen(focused ? Color.White : Color.FromArgb(17, 19, 28),
                Math.Max(1, radius / 5f)))
            {
                g.FillEllipse(fill, bounds);
                g.DrawEllipse(edge, bounds);
            }
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if (!Capture && dragX >= 0)
            {
                dragX = -1;
                Invalidate();
            }
            base.OnMouseCaptureChanged(e);
        }

        private void SelectAt(int x)
        {
            if (percent && Capture)
            {
                // Track the pointer at pixel precision while the displayed value stays integral.
                dragX = Math.Max(Inset, Math.Min(Width - Inset, x));
                Invalidate();
            }
            int stop = (int)Math.Round((x - Inset) * (double)LastStop / RailWidth, MidpointRounding.AwayFromZero);
            Value = Minimum + stop * Step;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Focus();
            Capture = true;
            SelectAt(e.X);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (Capture && e.Button == MouseButtons.Left) SelectAt(e.X);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (Capture && e.Button == MouseButtons.Left) SelectAt(e.X);
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left) Capture = false;
        }

        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Left: case Keys.Right: case Keys.Up: case Keys.Down:
                case Keys.Home: case Keys.End: return true;
                default: return base.IsInputKey(keyData);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            switch (e.KeyCode)
            {
                case Keys.Left: case Keys.Down: Value -= Step; break;
                case Keys.Right: case Keys.Up: Value += Step; break;
                case Keys.Home: Value = Minimum; break;
                case Keys.End: Value = Minimum + Step * LastStop; break;
                default: return;
            }
            e.Handled = true;
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

        protected override AccessibleObject CreateAccessibilityInstance() { return new ScaleAccess(this); }

        private sealed class ScaleAccess : ControlAccessibleObject
        {
            private readonly ValueScale scale;
            public ScaleAccess(ValueScale scale) : base(scale) { this.scale = scale; }
            public override string Value
            {
                get { return scale.Format(scale.Value); }
                set
                {
                    if (scale.percent)
                    {
                        int number;
                        if (scale.Enabled && value != null && int.TryParse(value.TrimEnd('%'), out number))
                            scale.Value = number;
                        return;
                    }
                    decimal multiplier;
                    if (scale.Enabled && value != null && decimal.TryParse(value.TrimEnd('×'),
                        NumberStyles.Number, scale.language.Culture, out multiplier) && multiplier >= 0.25m && multiplier <= 3m)
                        scale.Value = (int)Math.Round(multiplier * 100);
                }
            }
        }
    }
}

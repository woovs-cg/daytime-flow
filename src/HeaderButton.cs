using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace GradientWallpaper
{
    internal enum HeaderGlyph { Theme, Flag, Document, Minimize, Close }

    internal class HeaderButton : Button
    {
        private static Color Accent { get { return MainWindow.Accent; } }
        private readonly HeaderGlyph glyph;
        protected readonly InteractionMotion motion;
        private bool notify;

        public bool Notify
        {
            get { return notify; }
            set { if (notify != value) { notify = value; Invalidate(); } }
        }

        public HeaderButton(HeaderGlyph glyph)
        {
            this.glyph = glyph;
            motion = new InteractionMotion(this);
            FlatStyle = FlatStyle.Flat;
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
        }

        protected virtual bool Expanded { get { return false; } }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool focus = Focused && ShowFocusCues || Expanded;
            bool close = glyph == HeaderGlyph.Close;
            Color hover = close ? Color.FromArgb(196, 43, 28) : MainWindow.Hover;
            Color pressed = close ? Color.FromArgb(151, 42, 62) : MainWindow.Edge;
            Color tint = motion.Tint(BackColor, hover, pressed);
            using (var shape = MainWindow.Rounded(Rectangle.Inflate(ClientRectangle, -1, -1), Height / 10))
            using (var fill = new SolidBrush(tint))
            {
                g.FillPath(fill, shape);
                if (focus)
                    using (var edge = new Pen(Accent, 2))
                        g.DrawPath(edge, shape);
            }
            var state = g.Save();
            g.TranslateTransform(Width / 2f, Height / 2f);
            float scale = Height / 42f * (float)(1 - .12 * motion.Press);
            g.ScaleTransform(scale, scale);
            DrawGlyph(g);
            g.Restore(state);
            if (Notify)
                using (var dot = new SolidBrush(Accent))
                    g.FillEllipse(dot, Width * .72f, Height * .1f, Height * .18f, Height * .18f);
        }

        protected virtual void DrawGlyph(Graphics g)
        {
            using (var pen = new Pen(glyph == HeaderGlyph.Close && motion.Hover > .5 ? Color.White : MainWindow.Ink, 1.65f))
            {
                pen.LineJoin = LineJoin.Round;
                pen.StartCap = pen.EndCap = LineCap.Round;
                if (glyph == HeaderGlyph.Theme)
                {
                    if (MainWindow.Light)
                    {
                        g.DrawArc(pen, -9, -9, 18, 18, 0, 270);
                        g.DrawArc(pen, -2, -16, 18, 18, 77, 116);
                    }
                    else
                    {
                        g.DrawEllipse(pen, -4, -4, 8, 8);
                        for (int i = 0; i < 8; i++)
                        {
                            g.RotateTransform(45);
                            g.DrawLine(pen, 0, 7, 0, 10);
                        }
                    }
                }
                else if (glyph == HeaderGlyph.Minimize) g.DrawLine(pen, -6, 0, 6, 0);
                else if (glyph == HeaderGlyph.Close)
                {
                    g.DrawLine(pen, -5, -5, 5, 5);
                    g.DrawLine(pen, -5, 5, 5, -5);
                }
                else
                {
                    g.DrawPolygon(pen, new[] { new Point(-7, -9), new Point(2, -9), new Point(7, -4),
                        new Point(7, 9), new Point(-7, 9) });
                    g.DrawLines(pen, new[] { new Point(2, -9), new Point(2, -4), new Point(7, -4) });
                    g.DrawLine(pen, -3, 0, 3, 0);
                    g.DrawLine(pen, -3, 4, 2, 4);
                }
            }
        }
    }
}

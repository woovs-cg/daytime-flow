using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace GradientWallpaper
{
    internal sealed class AnimatedMenu : ContextMenuStrip
    {
        internal enum Glyph { None, Window, Play, Pause, Update, Info, Exit }

        internal sealed class Entry : ToolStripMenuItem
        {
            public double HighlightLevel;
            public Glyph Icon;
            public bool Notify;
            public double Target { get { return Enabled && Selected ? 1 : 0; } }
            public Entry(string text, Image image) : base(text, image) { }
            public Entry(Glyph icon) { Icon = icon; }
        }

        private static Color Surface { get { return MainWindow.Surface; } }
        private static Color Highlight { get { return MainWindow.Hover; } }
        private static Color Edge { get { return MainWindow.Edge; } }
        private static Color TextColor { get { return MainWindow.Ink; } }
        private static Color Accent { get { return MainWindow.Accent; } }
        private readonly Timer animation = new Timer { Interval = 15 };
        private readonly Stopwatch elapsed = new Stopwatch();
        private double expansion;
        private bool animate;
        private bool closing;
        private ToolStripDropDownCloseReason closeReason;

        private double Expansion { get { return MainWindow.Ease(expansion); } }
        private int CornerRadius { get { return Math.Max(6, Font.Height / 2); } }

        public AnimatedMenu()
        {
            ForeColor = TextColor;
            BackColor = Surface;
            AllowTransparency = true;
            DropShadowEnabled = true;
            Renderer = new MenuColors(this);
            animation.Tick += (sender, args) => Advance();
            Opening += (sender, args) =>
            {
                ForeColor = TextColor;
                BackColor = Surface;
                animate = MainWindow.AnimationsEnabled;
                expansion = animate ? 0 : 1;
                Opacity = animate ? .01 : 1;
            };
            Opened += (sender, args) =>
            {
                if (animate) StartAnimation();
            };
            Closing += BeginClose;
            Closed += (sender, args) =>
            {
                animation.Stop();
                expansion = 0;
                closing = false;
                foreach (ToolStripItem item in Items)
                    if (item is Entry) ((Entry)item).HighlightLevel = 0;
            };
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (Width < 2 * CornerRadius || Height < 2 * CornerRadius) return;
            using (var shape = MainWindow.Rounded(ClientRectangle, CornerRadius))
                Region = new Region(shape);
        }

        protected override void OnItemClicked(ToolStripItemClickedEventArgs e)
        {
            if (!closing && e.ClickedItem is Entry) base.OnItemClicked(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) animation.Dispose();
            base.Dispose(disposing);
        }

        private void StartAnimation()
        {
            if (animation.Enabled) return;
            elapsed.Restart();
            animation.Start();
        }

        private void BeginClose(object sender, ToolStripDropDownClosingEventArgs args)
        {
            // Never keep the menu above another application during deactivation.
            if (!animate || expansion <= 0 || Disposing || !Visible ||
                args.CloseReason == ToolStripDropDownCloseReason.AppFocusChange) return;
            args.Cancel = true;
            if (closing) return;
            closing = true;
            closeReason = args.CloseReason;
            StartAnimation();
        }

        private void Advance()
        {
            double ms = elapsed.Elapsed.TotalMilliseconds;
            elapsed.Restart();
            if (closing || expansion < 1)
            {
                expansion = closing ? Math.Max(0, expansion - ms / 135) : Math.Min(1, expansion + ms / 180);
                if (closing && expansion == 0)
                {
                    Close(closeReason);
                    return;
                }
                Opacity = Math.Max(.01, Expansion);
            }

            bool moving = closing || expansion < 1;
            foreach (ToolStripItem child in Items)
            {
                var item = child as Entry;
                if (item == null) continue;
                double target = item.Target;
                if (item.HighlightLevel == target) continue;
                item.HighlightLevel = target > 0 ? Math.Min(1, item.HighlightLevel + ms / 120)
                    : Math.Max(0, item.HighlightLevel - ms / 150);
                item.Invalidate();
                moving |= item.HighlightLevel != target;
            }
            if (!moving) animation.Stop();
        }

        private sealed class MenuColors : ToolStripProfessionalRenderer
        {
            private readonly AnimatedMenu menu;

            public MenuColors(AnimatedMenu menu) : base(new DropDownColors())
            {
                this.menu = menu;
                RoundedEdges = false;
            }

            private Rectangle RowBounds(Entry item)
            {
                int inset = Math.Max(3, item.Height / 9);
                int gap = Math.Max(1, item.Height / 36);
                int top = gap, bottom = gap;
                if (item.Icon == Glyph.None)
                {
                    // Account for the native padding above and below the language list.
                    top = Math.Max(gap, inset - item.Bounds.Top);
                    bottom = Math.Max(gap, inset - (menu.Height - item.Bounds.Bottom));
                }
                return new Rectangle(inset, top, item.Width - 2 * inset, item.Height - top - bottom);
            }

            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
            {
                var item = (Entry)e.Item;
                double target = item.Target;
                if (!menu.animate) item.HighlightLevel = target;
                else if (item.HighlightLevel != target && menu.Visible) menu.StartAnimation();

                double level = MainWindow.Ease(item.HighlightLevel);
                if (level == 0) return;
                var bounds = RowBounds(item);
                var state = e.Graphics.Save();
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var shape = MainWindow.Rounded(bounds, bounds.Left))
                using (var fill = new SolidBrush(MainWindow.MixColor(Surface, Highlight, level)))
                    e.Graphics.FillPath(fill, shape);
                e.Graphics.Restore(state);
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                var entry = (Entry)e.Item;
                if (entry.Icon != Glyph.None)
                {
                    DrawCommand(e.Graphics, entry);
                    return;
                }
                e.TextColor = TextColor;
                int h = entry.Height;
                var row = RowBounds(entry);
                e.TextRectangle = new Rectangle(2 * h, row.Top, entry.Width - 2 * h - h / 2, row.Height);
                e.TextFormat = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                    TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
                base.OnRenderItemText(e);
            }

            private static void DrawCommand(Graphics g, Entry entry)
            {
                int h = entry.Height;
                var state = g.Save();
                g.SmoothingMode = SmoothingMode.AntiAlias;
                double hover = MainWindow.Ease(entry.HighlightLevel);
                Color text = entry.Enabled ? TextColor : MainWindow.Muted;
                Color icon = entry.Enabled ? MainWindow.MixColor(TextColor, Accent, hover) : text;
                g.TranslateTransform(h * .67f, h * .5f);
                g.ScaleTransform(h / 38f, h / 38f);
                using (var pen = new Pen(icon, 1.5f))
                {
                    pen.StartCap = pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    switch (entry.Icon)
                    {
                        case Glyph.Window:
                            g.DrawRectangle(pen, -8, -6, 16, 12);
                            g.DrawLine(pen, -8, -2, 8, -2);
                            break;
                        case Glyph.Play:
                            g.DrawPolygon(pen, new[] { new Point(-5,-7), new Point(6,0), new Point(-5,7) });
                            break;
                        case Glyph.Pause:
                            pen.Width = 2;
                            g.DrawLine(pen, -4, -6, -4, 6);
                            g.DrawLine(pen, 4, -6, 4, 6);
                            break;
                        case Glyph.Update:
                            g.DrawLine(pen, 0, -8, 0, 3);
                            g.DrawLines(pen, new[] { new Point(-5,-2), new Point(0,3), new Point(5,-2) });
                            g.DrawLine(pen, -7, 7, 7, 7);
                            break;
                        case Glyph.Info:
                            g.DrawPolygon(pen, new[] { new Point(-6,-8), new Point(2,-8), new Point(6,-4),
                                new Point(6,8), new Point(-6,8) });
                            g.DrawLines(pen, new[] { new Point(2,-8), new Point(2,-4), new Point(6,-4) });
                            g.DrawLine(pen, -3, 0, 3, 0);
                            g.DrawLine(pen, -3, 4, 1, 4);
                            break;
                        case Glyph.Exit:
                            g.DrawArc(pen, -7, -7, 14, 14, -55, 290);
                            g.DrawLine(pen, 0, -8, 0, 0);
                            break;
                    }
                }
                if (entry.Notify)
                    using (var dot = new SolidBrush(Accent)) g.FillEllipse(dot, 5, -11, 7, 7);
                g.Restore(state);
                int left = h * 7 / 6;
                var bounds = new Rectangle(left, 0, entry.Width - left - h / 2, h);
                TextRenderer.DrawText(g, entry.Text, entry.Font, bounds, text,
                    TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix |
                    TextFormatFlags.EndEllipsis);
            }

            protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
            {
                int inset = e.Item.Font.Height * 2 / 3;
                using (var pen = new Pen(Edge))
                    e.Graphics.DrawLine(pen, inset, e.Item.Height / 2, e.Item.Width - inset, e.Item.Height / 2);
            }

            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
            {
                var bounds = new Rectangle(0, 0, menu.Width - 1, menu.Height - 1);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = MainWindow.Rounded(bounds, menu.CornerRadius))
                using (var pen = new Pen(Edge))
                    e.Graphics.DrawPath(pen, path);
            }

            protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
            {
                if (e.Image == null) return;
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                int h = e.Item.Height;
                var row = RowBounds((Entry)e.Item);
                int top = row.Top + (row.Height - h / 2) / 2;
                LanguagePicker.DrawFlag(e.Graphics, e.Image, new Rectangle(h, top, h * 2 / 3, h / 2));
            }

            protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
            {
                // The native check rectangle is fixed at small icon size even on scaled displays.
                float h = e.Item.Height;
                var row = RowBounds((Entry)e.Item);
                float center = row.Top + row.Height / 2f;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var pen = new Pen(Accent, h / 16f))
                {
                    pen.StartCap = pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    e.Graphics.DrawLines(pen, new[] { new PointF(h * .36f, center),
                        new PointF(h * .49f, center + h * .13f), new PointF(h * .75f, center - h * .13f) });
                }
            }
        }

        private sealed class DropDownColors : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground { get { return Surface; } }
            public override Color ImageMarginGradientBegin { get { return Surface; } }
            public override Color ImageMarginGradientMiddle { get { return Surface; } }
            public override Color ImageMarginGradientEnd { get { return Surface; } }
            public override Color MenuBorder { get { return Edge; } }
            public override Color MenuItemSelected { get { return Highlight; } }
            public override Color MenuItemBorder { get { return Edge; } }
        }
    }
}

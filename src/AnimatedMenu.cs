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
            public Entry(string text, Image image) : base(text, image) { }
            public Entry(Glyph icon) { Icon = icon; }
        }

        private static readonly Color Surface = Color.FromArgb(26, 29, 42);
        private static readonly Color Highlight = Color.FromArgb(49, 44, 69);
        private static readonly Color Edge = Color.FromArgb(76, 75, 102);
        private static readonly Color TextColor = Color.FromArgb(247, 245, 255);
        private static readonly Color Accent = Color.FromArgb(206, 191, 255);
        private readonly Timer animation = new Timer { Interval = 15 };
        private readonly Stopwatch elapsed = new Stopwatch();
        private double expansion;
        private bool animate;
        private bool closing;
        private ToolStripDropDownCloseReason closeReason;

        public event Action ExpansionChanged;
        public double Expansion { get { return MainWindow.Ease(expansion); } }
        private int CornerRadius { get { return Math.Max(6, Font.Height / 2); } }

        public AnimatedMenu()
        {
            ForeColor = TextColor;
            BackColor = Surface;
            AllowTransparency = true;
            Renderer = new MenuColors(this);
            animation.Tick += (sender, args) => Advance();
            Opening += (sender, args) =>
            {
                animate = MainWindow.AnimationsEnabled;
                expansion = animate ? 0 : 1;
                Opacity = animate ? .01 : 1;
            };
            Opened += (sender, args) =>
            {
                NotifyExpansion();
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
                NotifyExpansion();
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

        private void NotifyExpansion()
        {
            if (ExpansionChanged != null) ExpansionChanged();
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
                NotifyExpansion();
            }

            bool moving = closing || expansion < 1;
            foreach (ToolStripItem child in Items)
            {
                var item = child as Entry;
                if (item == null) continue;
                double target = item.Selected ? 1 : 0;
                if (item.HighlightLevel == target) continue;
                item.HighlightLevel = item.Selected ? Math.Min(1, item.HighlightLevel + ms / 120)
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

            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
            {
                var item = (Entry)e.Item;
                double target = item.Selected ? 1 : 0;
                if (!menu.animate) item.HighlightLevel = target;
                else if (item.HighlightLevel != target && menu.Visible) menu.StartAnimation();

                double level = MainWindow.Ease(item.HighlightLevel);
                if (level == 0) return;
                int gap = Math.Max(2, item.Height / 16);
                var bounds = new Rectangle(gap, gap / 2, menu.Width - 2 * gap, item.Height - gap);
                var state = e.Graphics.Save();
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var shape = MainWindow.Rounded(bounds, item.Height / 5))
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
                var bounds = e.TextRectangle;
                bounds.Y = (e.Item.Height - bounds.Height) / 2;
                e.TextRectangle = bounds;
                base.OnRenderItemText(e);
            }

            private static void DrawCommand(Graphics g, Entry entry)
            {
                int h = entry.Height;
                var state = g.Save();
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TranslateTransform(h * .57f, h * .5f);
                g.ScaleTransform(h / 38f, h / 38f);
                using (var pen = new Pen(Accent, 1.65f))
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
                            pen.Width = 3;
                            g.DrawLine(pen, -4, -6, -4, 6);
                            g.DrawLine(pen, 4, -6, 4, 6);
                            break;
                        case Glyph.Update:
                            g.DrawLine(pen, 0, -8, 0, 3);
                            g.DrawLines(pen, new[] { new Point(-5,-2), new Point(0,3), new Point(5,-2) });
                            g.DrawLine(pen, -7, 7, 7, 7);
                            break;
                        case Glyph.Info:
                            g.DrawEllipse(pen, -8, -8, 16, 16);
                            g.DrawLine(pen, 0, -1, 0, 4);
                            g.DrawLine(pen, 0, -4, 0, -4.3f);
                            break;
                        case Glyph.Exit:
                            g.DrawArc(pen, -7, -7, 14, 14, -55, 290);
                            g.DrawLine(pen, 0, -8, 0, 0);
                            break;
                    }
                }
                g.Restore(state);
                TextRenderer.DrawText(g, entry.Text, entry.Font, new Rectangle(h, 0, entry.Width - h, h),
                    TextColor, TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
            {
                int inset = e.Item.Font.Height / 2;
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
                LanguagePicker.DrawFlag(e.Graphics, e.Image, e.ImageRectangle);
            }

            protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
            {
                var box = e.ImageRectangle;
                box.Y = (e.Item.Height - box.Height) / 2;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var pen = new Pen(Accent, Math.Max(1.5f, box.Height / 8f)))
                    e.Graphics.DrawLines(pen, new[] { new Point(box.X + box.Width / 4, box.Y + box.Height / 2),
                        new Point(box.X + box.Width * 2 / 5, box.Y + box.Height * 2 / 3),
                        new Point(box.X + box.Width * 3 / 4, box.Y + box.Height / 3) });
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

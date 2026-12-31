using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;

namespace GradientWallpaper
{
    internal sealed class LanguagePicker : Button
    {
        private static readonly Color Surface = Color.FromArgb(26, 29, 42);
        private static readonly Color Highlight = Color.FromArgb(49, 44, 69);
        private static readonly Color Edge = Color.FromArgb(76, 75, 102);
        private static readonly Color TextColor = Color.FromArgb(247, 245, 255);
        private static readonly Color Accent = Color.FromArgb(206, 191, 255);
        private readonly AnimatedMenu options;
        private readonly Dictionary<Language, Bitmap> flags = new Dictionary<Language, Bitmap>();
        private Language selected;
        private readonly InteractionMotion motion;

        public LanguagePicker()
        {
            motion = new InteractionMotion(this);
            FlatStyle = FlatStyle.Flat;
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.ButtonDropDown;
            options = new AnimatedMenu { ShowImageMargin = true, ShowCheckMargin = true };
            options.ExpansionChanged += () => Invalidate();
            options.Opened += (sender, args) => motion.SetExpanded(true);
            options.Closed += (sender, args) => motion.SetExpanded(false);
            options.ItemClicked += (sender, args) =>
            {
                if (LanguageChosen != null) LanguageChosen((Language)args.ClickedItem.Tag);
            };
            foreach (Language language in Language.All)
            {
                string resource = "Flags." + language.Flag + ".png";
                using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
                using (var source = Image.FromStream(stream))
                    flags.Add(language, new Bitmap(source));
                var option = new AnimatedMenu.Entry(language.Name, flags[language])
                {
                    Tag = language,
                    ForeColor = TextColor,
                    AccessibleName = language.Name
                };
                options.Items.Add(option);
            }
            SelectLanguage(Language.Default);
        }

        public event Action<Language> LanguageChosen;

        public void SelectLanguage(Language language)
        {
            selected = language;
            Text = language.Name;
            AccessibleName = language[TextKey.Language] + " · " + language.Name;
            foreach (ToolStripMenuItem option in options.Items) option.Checked = option.Tag == language;
            Invalidate();
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (options.Visible) { options.Close(); return; }
            int unit = Math.Max(1, Height * 20 / 44);
            options.MinimumSize = new Size(Width, 0);
            options.ImageScalingSize = new Size(unit + unit / 3, unit);
            foreach (ToolStripMenuItem option in options.Items)
            {
                option.AutoSize = false;
                option.Size = new Size(Width - 2, Math.Max(31, Height * 36 / 44));
            }
            options.Show(this, new Point(Width, Height + Height / 9), ToolStripDropDownDirection.BelowLeft);
            foreach (ToolStripMenuItem option in options.Items)
                if (option.Checked && !motion.Inside) option.Select();
            Invalidate();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Down || keyData == Keys.F4)
            {
                OnClick(EventArgs.Empty);
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics graphics = e.Graphics;
            graphics.Clear(BackColor);
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            bool emphasized = Focused && ShowFocusCues || options.Visible;
            int radius = Math.Max(4, Height * 10 / 44);
            using (var shape = MainWindow.Rounded(Rectangle.Inflate(ClientRectangle, -1, -1), radius))
            using (var fill = new SolidBrush(motion.Tint(Surface, Highlight, Color.FromArgb(69, 61, 95))))
            using (var edge = new Pen(emphasized ? Accent : motion.Tint(Edge, Color.FromArgb(140, 129, 177), Accent), emphasized ? 2 : 1))
            {
                graphics.FillPath(fill, shape);
                graphics.DrawPath(edge, shape);
            }

            int left = Height / 3;
            var flagBox = new Rectangle(left, Height / 4, Height * 3 / 5, Height / 2);
            DrawFlag(graphics, flags[selected], flagBox);
            var label = new Rectangle(flagBox.Right + Height / 5, 0, Width - flagBox.Right - Height, Height);
            TextRenderer.DrawText(graphics, Text, Font, label, TextColor, TextFormatFlags.Left |
                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            int x = Width - Height * 2 / 5;
            int y = Height / 2 + (int)Math.Round(Height * .06 * motion.Press);
            int delta = Math.Max(3, Height / 10);
            graphics.TranslateTransform(x, y);
            graphics.RotateTransform((float)(180 * options.Expansion));
            using (var arrow = new Pen(Accent, Math.Max(1.5f, Height / 26f)))
            {
                arrow.StartCap = arrow.EndCap = LineCap.Round;
                arrow.LineJoin = LineJoin.Round;
                graphics.DrawLines(arrow, new[] { new PointF(-delta, -delta / 2f),
                    new PointF(0, delta / 2f), new PointF(delta, -delta / 2f) });
            }
        }

        internal static void DrawFlag(Graphics graphics, Image image, Rectangle box)
        {
            double ratio = Math.Min((double)box.Width / image.Width, (double)box.Height / image.Height);
            var size = new Size((int)Math.Round(image.Width * ratio), (int)Math.Round(image.Height * ratio));
            graphics.DrawImage(image, new Rectangle(box.X + (box.Width - size.Width) / 2,
                box.Y + (box.Height - size.Height) / 2, size.Width, size.Height));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (options != null) options.Dispose();
                foreach (Bitmap flag in flags.Values) flag.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}

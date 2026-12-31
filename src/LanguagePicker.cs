using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;

namespace GradientWallpaper
{
    internal sealed class LanguagePicker : HeaderButton
    {
        private readonly AnimatedMenu options;
        private readonly Dictionary<Language, Bitmap> flags = new Dictionary<Language, Bitmap>();
        private Language selected;

        public LanguagePicker() : base(HeaderGlyph.Flag)
        {
            AccessibleRole = AccessibleRole.ButtonDropDown;
            options = new AnimatedMenu { ShowImageMargin = true, ShowCheckMargin = true };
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
            AccessibleName = language[TextKey.Language] + " · " + language.Name;
            foreach (ToolStripMenuItem option in options.Items) option.Checked = option.Tag == language;
            Invalidate();
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (options.Visible) { options.Close(); return; }
            int unit = Math.Max(1, Height * 20 / 44);
            int menuWidth = Height * 182 / 42;
            foreach (ToolStripMenuItem item in options.Items)
                menuWidth = Math.Max(menuWidth, TextRenderer.MeasureText(item.Text, item.Font).Width + 4 * unit);
            options.MinimumSize = new Size(menuWidth, 0);
            options.ImageScalingSize = new Size(unit + unit / 3, unit);
            foreach (ToolStripMenuItem option in options.Items)
            {
                option.AutoSize = false;
                option.Size = new Size(menuWidth - 2, Math.Max(31, Height * 36 / 44));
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

        protected override bool Expanded { get { return options.Visible; } }

        protected override void DrawGlyph(Graphics graphics)
        {
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            DrawFlag(graphics, flags[selected], new Rectangle(-12, -9, 24, 18));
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

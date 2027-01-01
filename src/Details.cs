using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace GradientWallpaper
{
    internal sealed partial class MainWindow
    {
        private bool detailsOpen;

        private void ShowAbout()
        {
            if (ShowDetails(null)) CheckUpdates(true);
        }

        private bool ShowDetails(AppUpdate update)
        {
            if (detailsOpen || exiting || !Enabled) return false;
            detailsOpen = true;
            try
            {
                using (var dialog = CreateDetails(update))
                    return dialog.ShowDialog(this) == (update == null ? DialogResult.Retry : DialogResult.OK);
            }
            finally { detailsOpen = false; updates = null; }
        }

        private static string InstalledNotes(bool russian)
        {
            string name = russian ? "CHANGELOG.md" : "CHANGELOG.en.md";
            using (var reader = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(name)))
            {
                string[] sections = reader.ReadToEnd().Replace("\r", "").Split(
                    new[] { "\n## " }, StringSplitOptions.None);
                if (sections.Length < 2) return "";
                string first = sections[1];
                return AppUpdate.PlainText(first.Substring(first.IndexOf('\n') + 1));
            }
        }

        private Form CreateDetails(AppUpdate update)
        {
            bool installingUpdate = update != null;
            bool russian = language.Culture.TwoLetterISOLanguageName == "ru";
            string notes = installingUpdate ? update.Notes(russian) : InstalledNotes(russian);
            Version version = installingUpdate ? update.Version : AppUpdate.Current;
            var dialog = new Form();
            dialog.SuspendLayout();
            dialog.AutoScaleMode = AutoScaleMode.Dpi;
            dialog.AutoScaleDimensions = new SizeF(96, 96);
            dialog.ClientSize = new Size(560, 486);
            dialog.FormBorderStyle = FormBorderStyle.None;
            RoundWindow(dialog);
            dialog.StartPosition = FormStartPosition.CenterParent;
            dialog.MinimizeBox = dialog.MaximizeBox = dialog.ShowInTaskbar = false;
            dialog.BackColor = Canvas;
            dialog.ForeColor = Ink;
            dialog.Font = Font;
            dialog.Icon = appIcon;
            dialog.Text = language[installingUpdate ? TextKey.Updates : TextKey.About];
            var header = new Panel { Bounds = new Rectangle(0, 0, 560, 56), TabIndex = 3 };
            header.SuspendLayout();
            dialog.Controls.Add(header);
            var title = AddLabel(header, dialog.Text, 22, 8, 460, 40, 10.5f, Ink, FontStyle.Bold);
            SetSymbol(title, installingUpdate ? "\uE895" : "\uE946");
            title.MouseDown += DragWindow;
            header.MouseDown += DragWindow;
            var closeButton = new HeaderButton(HeaderGlyph.Close)
            {
                Bounds = new Rectangle(506, 8, 46, 40), AccessibleName = language[TextKey.Close],
                DialogResult = DialogResult.Cancel
            };
            header.Controls.Add(closeButton);
            header.ResumeLayout(false);

            var summary = new RoundedPanel
            {
                Bounds = new Rectangle(24, 56, 512, 96), BackColor = Surface, TabIndex = 1
            };
            summary.SuspendLayout();
            dialog.Controls.Add(summary);
            summary.Controls.Add(new BrandIcon
            {
                Bounds = new Rectangle(18, 24, 48, 48), Image = brandImage, TabStop = false
            });
            AddLabel(summary, AppInfo.DisplayName, 80, 12, 232, 36, 16, Ink, FontStyle.Bold);
            var number = AddLabel(summary, "v" + version, 316, 12, 178, 36, 10.5f, Accent, FontStyle.Bold);
            number.TextAlign = ContentAlignment.MiddleRight;
            if (installingUpdate)
            {
                AddLabel(summary, String.Format(language[TextKey.ConfirmUpdate], AppUpdate.Current, version),
                    80, 46, 414, 44, 10, Muted);
            }
            else
            {
                AddLabel(summary, language[TextKey.Author] + "  ·  woovs-cg", 80, 48, 286, 30, 10, Muted);
                var link = new RoundedButton
                {
                    Text = "GitHub", Symbol = "\uE8A7", Bounds = new Rectangle(380, 46, 120, 34),
                    AccessibleDescription = AppUpdate.ProjectUrl, Cursor = Cursors.Hand, TabIndex = 0
                };
                link.Click += (sender, args) =>
                {
                    try { Process.Start(new ProcessStartInfo(AppUpdate.ProjectUrl) { UseShellExecute = true }); }
                    catch (System.ComponentModel.Win32Exception)
                    {
                        MessageBox.Show(dialog, language[TextKey.LinkFailed] + Environment.NewLine + AppUpdate.ProjectUrl,
                            AppInfo.DisplayName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                };
                summary.Controls.Add(link);
            }

            summary.ResumeLayout(false);

            var panel = new RoundedPanel
            {
                Bounds = new Rectangle(24, 164, 512, 244), BackColor = Surface, TabIndex = 2
            };
            panel.SuspendLayout();
            dialog.Controls.Add(panel);
            var changes = AddLabel(panel, language[TextKey.Changes], 16, 10, 480, 32, 10.5f, Ink, FontStyle.Bold);
            SetSymbol(changes, "\uE81C");
            var history = new TextBox
            {
                Bounds = new Rectangle(18, 50, 476, 178), BorderStyle = BorderStyle.None,
                BackColor = Surface, ForeColor = Ink, Font = Font, ReadOnly = true, WordWrap = true,
                Multiline = true, AccessibleName = language[TextKey.Changes],
                Text = String.IsNullOrWhiteSpace(notes) ? language[TextKey.NoNotes] :
                    notes.Replace("\n• ", "\n\n• ").Replace("\n", Environment.NewLine)
            };
            panel.Controls.Add(history);
            panel.ResumeLayout(false);

            var cancel = new RoundedButton
            {
                Text = language[installingUpdate ? TextKey.Later : TextKey.Close],
                Bounds = new Rectangle(installingUpdate ? 184 : 368, 426, 168, 38),
                Primary = !installingUpdate, BackColor = Canvas, Cursor = Cursors.Hand,
                DialogResult = DialogResult.Cancel, TabIndex = 0
            };
            dialog.Controls.Add(cancel);
            dialog.CancelButton = cancel;
            if (installingUpdate)
                dialog.Controls.Add(new RoundedButton
                {
                    Text = language[TextKey.InstallNow], Symbol = "\uE896", Bounds = new Rectangle(368, 426, 168, 38),
                    Primary = true, BackColor = Canvas, Cursor = Cursors.Hand, DialogResult = DialogResult.OK, TabIndex = 4
                });
            else
            {
                updates = new RoundedButton
                {
                    Bounds = new Rectangle(24, 426, 308, 38), Symbol = "\uE895", BackColor = Canvas,
                    Cursor = Cursors.Hand, TabIndex = 4
                };
                updates.Click += (sender, args) => CheckUpdates(true, dialog);
                dialog.Controls.Add(updates);
                UpdateButton();
            }
            dialog.Load += (sender, args) =>
            {
                // Keep the actions visible on short screens by shrinking the scrollable notes first.
                var area = Screen.FromControl(this).WorkingArea;
                int height = Math.Min(dialog.Height, area.Height);
                int excess = Math.Max(0, cancel.Bottom + summary.Left - height);
                int shrink = Math.Min(excess, Math.Max(0, history.Height - 3 * Font.Height));
                if (shrink > 0)
                {
                    history.Height -= shrink;
                    panel.Height -= shrink;
                    foreach (Control control in dialog.Controls)
                        if (control is RoundedButton) control.Top -= shrink;
                }
                if ((history.GetLineFromCharIndex(history.TextLength) + 1) * history.Font.Height > history.ClientSize.Height)
                    history.ScrollBars = ScrollBars.Vertical;
                dialog.AutoScroll = shrink < excess || summary.Right > area.Width;
                dialog.Size = new Size(Math.Min(dialog.Width, area.Width), height);
                dialog.Location = new Point(
                    Math.Max(area.Left, Math.Min(area.Right - dialog.Width, Left + (Width - dialog.Width) / 2)),
                    Math.Max(area.Top, Math.Min(area.Bottom - dialog.Height, Top + (Height - dialog.Height) / 2)));
            };
            dialog.ResumeLayout(false);
            return dialog;
        }
    }
}

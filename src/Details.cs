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
            dialog.ClientSize = new Size(548, 432);
            dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
            dialog.StartPosition = FormStartPosition.CenterParent;
            dialog.MinimizeBox = dialog.MaximizeBox = dialog.ShowInTaskbar = false;
            dialog.BackColor = Canvas;
            dialog.ForeColor = Ink;
            dialog.Font = Font;
            dialog.Icon = appIcon;
            dialog.Text = language[installingUpdate ? TextKey.Updates : TextKey.About];
            dialog.HandleCreated += (sender, args) =>
            {
                if (SystemInformation.HighContrast) return;
                int dark = Light ? 0 : 1;
                DwmSetWindowAttribute(dialog.Handle, 20, ref dark, sizeof(int));
            };
            dialog.Load += (sender, args) =>
            {
                Rectangle area = Screen.FromControl(this).WorkingArea;
                if (dialog.Height <= area.Height && dialog.Width <= area.Width) return;
                dialog.AutoScroll = true;
                dialog.Size = new Size(Math.Min(dialog.Width, area.Width), Math.Min(dialog.Height, area.Height));
            };
            dialog.Controls.Add(new BrandIcon { Bounds = new Rectangle(24, 23, 48, 48), Image = brandImage });
            AddLabel(dialog, AppInfo.DisplayName + "  " + version, 84, 16, 442, 39, 18, Ink, FontStyle.Bold);
            if (installingUpdate)
            {
                AddLabel(dialog, String.Format(language[TextKey.ConfirmUpdate], AppUpdate.Current, version),
                    86, 55, 438, 51, 10, Muted);
            }
            else
            {
                AddLabel(dialog, language[TextKey.Author] + "  ·  woovs-cg", 86, 53, 430, 24, 10, Muted);
                var link = new LinkLabel
                {
                    Text = AppUpdate.ProjectUrl, Bounds = new Rectangle(86, 79, 438, 26),
                    LinkColor = Accent, ActiveLinkColor = Ink, VisitedLinkColor = Accent, TabIndex = 1
                };
                link.LinkClicked += (sender, args) =>
                {
                    try { Process.Start(new ProcessStartInfo(AppUpdate.ProjectUrl) { UseShellExecute = true }); }
                    catch (System.ComponentModel.Win32Exception)
                    {
                        MessageBox.Show(dialog, language[TextKey.LinkFailed] + Environment.NewLine + AppUpdate.ProjectUrl,
                            AppInfo.DisplayName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                };
                dialog.Controls.Add(link);
            }

            AddLabel(dialog, language[TextKey.Changes], 22, 113, 502, 31, 12, Ink, FontStyle.Bold);
            var panel = new RoundedPanel { Bounds = new Rectangle(24, 150, 500, 198), BackColor = Surface };
            panel.SuspendLayout();
            dialog.Controls.Add(panel);
            panel.Controls.Add(new TextBox
            {
                Bounds = new Rectangle(14, 12, 472, 174), BorderStyle = BorderStyle.None,
                BackColor = Surface, ForeColor = Ink, Font = Font, ReadOnly = true, Multiline = true, WordWrap = true,
                ScrollBars = ScrollBars.Vertical, AccessibleName = language[TextKey.Changes],
                Text = String.IsNullOrWhiteSpace(notes) ? language[TextKey.NoNotes] : notes.Replace("\n• ", "\n\n• ").Replace("\n", Environment.NewLine)
            });
            panel.ResumeLayout(false);

            var cancel = new RoundedButton
            {
                Text = language[installingUpdate ? TextKey.Later : TextKey.Close],
                Bounds = new Rectangle(installingUpdate ? 168 : 352, 366, 172, 42),
                Primary = !installingUpdate, BackColor = Canvas, Cursor = Cursors.Hand,
                DialogResult = DialogResult.Cancel, TabIndex = 0
            };
            dialog.Controls.Add(cancel);
            dialog.CancelButton = cancel;
            if (installingUpdate)
                dialog.Controls.Add(new RoundedButton
                {
                    Text = language[TextKey.InstallNow], Bounds = new Rectangle(352, 366, 172, 42),
                    Primary = true, BackColor = Canvas, Cursor = Cursors.Hand, DialogResult = DialogResult.OK, TabIndex = 2
                });
            else
            {
                updates = new RoundedButton
                {
                    Bounds = new Rectangle(24, 366, 292, 42), BackColor = Canvas,
                    Cursor = Cursors.Hand, TabIndex = 2
                };
                updates.Click += (sender, args) => CheckUpdates(true, dialog);
                dialog.Controls.Add(updates);
                UpdateButton();
            }
            dialog.ResumeLayout(false);
            return dialog;
        }
    }
}

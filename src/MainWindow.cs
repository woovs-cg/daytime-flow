using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GradientWallpaper
{
    internal sealed partial class MainWindow : Form
    {
        private static readonly Color Canvas = Color.FromArgb(17, 19, 28);
        private static readonly Color Surface = Color.FromArgb(26, 29, 42);
        private static readonly Color White = Color.FromArgb(247, 245, 255);
        private static readonly Color Muted = Color.FromArgb(182, 184, 205);
        private static readonly Color Accent = Color.FromArgb(206, 191, 255);
        private static readonly Color Alert = Color.FromArgb(255, 174, 183);

        private readonly Label filterTitle;
        private readonly Label intensityLabel;
        private readonly Label intensityValue;
        private readonly ValueScale intensity;
        private readonly FilterTile[] tiles = new FilterTile[Enum.GetValues(typeof(Filter)).Length];
        private FilterSettings appearance = new FilterSettings(Filter.Original, 100);
        private readonly Stopwatch filterTransition = new Stopwatch();
        private FilterMix currentMix, previousMix, targetMix;
        private int tileMinute = -1;
        private readonly Preview preview;
        private readonly DayTrack track;
        private readonly Button live;
        private readonly Button toggle;
        private readonly CheckBox startup;
        private readonly CheckBox energySaver;
        private readonly ValueScale speed;
        private readonly Label speedValue;
        private readonly Label status;
        private readonly Label subtitle;
        private readonly Label dayCycle;
        private readonly LanguagePicker languagePicker;
        private readonly RoundedButton about;
        private readonly AnimatedMenu.Entry trayAbout;
        private readonly RoundedButton updates;
        private readonly AnimatedMenu.Entry trayUpdates;
        private DateTime nextUpdateCheck = DateTime.UtcNow.AddSeconds(4);
        private AppUpdate availableUpdate;
        private bool checking, downloading, installing;
        private readonly NotifyIcon tray;
        private readonly AnimatedMenu.Entry trayToggle;
        private readonly AnimatedMenu.Entry trayOpen;
        private readonly AnimatedMenu.Entry trayExit;
        private readonly Timer timer;
        private readonly Timer frameTimer;
        private readonly Timer trayTimer = new Timer { Interval = 15 };
        private readonly Stopwatch trayClock = new Stopwatch();
        private Point windowOrigin;
        private Size trayOffset;
        private double trayProgress;
        private bool hidingToTray;
        private readonly Timer filterTimer = new Timer { Interval = 16 };
        private bool filterPending;
        private readonly AnimatedMenu menu;
        private readonly Icon appIcon;
        private readonly Bitmap brandImage;

        private Language language = Language.Default;
        private bool enabled;
        private bool animated;
        private LiveWallpaper liveWallpaper;
        private DateTime nextLiveAttempt;
        private bool liveUnavailable;
        private readonly Stopwatch motionTime = Stopwatch.StartNew();
        private double phaseAtChange;
        private int motionSpeed = 100;
        private bool applying;
        private bool exiting;
        private bool followsClock = true;
        private DateTime? appliedMinute;
        private DateTime retryAt;
        private TextKey? error;
        private int revision;
        private bool syncingSettings;

        public MainWindow()
        {
            SuspendLayout();
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96, 96);
            ClientSize = new Size(864, 700);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Canvas;
            ForeColor = White;
            Font = new Font("Segoe UI", 10);
            Text = AppInfo.DisplayName;
            appIcon = CreateIcon();
            Icon = appIcon;

            brandImage = appIcon.ToBitmap();
            Controls.Add(new BrandIcon
            {
                Bounds = new Rectangle(32, 32, 49, 49), Image = brandImage,
                SizeMode = PictureBoxSizeMode.Zoom, TabStop = false
            });
            AddLabel(this, AppInfo.DisplayName, 96, 21, 340, 53, 29, White, FontStyle.Bold);
            subtitle = AddLabel(this, "", 98, 73, 540, 25, 10.5f, Muted);
            updates = new RoundedButton
            {
                Bounds = new Rectangle(448, 28, 190, 42), BackColor = Canvas,
                Cursor = Cursors.Hand, TabIndex = 6
            };
            updates.Click += (sender, args) => CheckUpdates(true);
            Controls.Add(updates);
            languagePicker = new LanguagePicker
            {
                Bounds = new Rectangle(650, 28, 182, 42), BackColor = Canvas, TabIndex = 0
            };
            languagePicker.LanguageChosen += ChangeLanguage;
            Controls.Add(languagePicker);

            preview = new Preview { Bounds = new Rectangle(32, 106, 800, 174), TabStop = false };
            Controls.Add(preview);

            // Keep nested layouts suspended during construction so WinForms scales labels only once.
            var panel = new RoundedPanel { Bounds = new Rectangle(32, 290, 800, 99), BackColor = Surface, TabIndex = 1 };
            panel.SuspendLayout();
            Controls.Add(panel);
            dayCycle = AddLabel(panel, "", 18, 10, 420, 30, 12, White, FontStyle.Bold, autoSize: true);
            live = new RoundedButton
            {
                Bounds = new Rectangle(553, 4, 229, 34),
                BackColor = Surface, Cursor = Cursors.Hand
            };
            live.Click += (sender, args) => { followsClock = true; RefreshPreview(); };
            panel.Controls.Add(live);
            track = new DayTrack { Bounds = new Rectangle(18, 38, 764, 58), TabIndex = 0 };
            live.TabIndex = 1;
            track.Scrubbed += () => { followsClock = false; RefreshPreview(); };
            panel.Controls.Add(track);

            var filters = new RoundedPanel { Bounds = new Rectangle(32, 399, 800, 126), BackColor = Surface, TabIndex = 2 };
            filters.SuspendLayout();
            Controls.Add(filters);
            filterTitle = AddLabel(filters, "", 18, 6, 240, 30, 12, White, FontStyle.Bold);
            intensityLabel = AddLabel(filters, "", 262, 6, 182, 30, 10, White);
            intensityLabel.TextAlign = ContentAlignment.MiddleRight;
            intensityValue = AddLabel(filters, "", 723, 6, 59, 30, 10, Accent, FontStyle.Bold);
            intensityValue.TextAlign = ContentAlignment.MiddleRight;
            intensity = new ValueScale(true) {
                Bounds = new Rectangle(450, 7, 271, 28), ForeColor = Accent, TabIndex = tiles.Length
            };
            filters.Controls.Add(intensity);
            for (int i = 0; i < tiles.Length; i++)
            {
                var tile = new FilterTile((Filter)i) {
                    Bounds = new Rectangle(14 + i * 111, 40, 106, 79), TabIndex = i
                };
                tiles[i] = tile;
                filters.Controls.Add(tile);
            }

            var settings = new RoundedPanel { Bounds = new Rectangle(32, 535, 800, 87), BackColor = Surface, TabIndex = 3 };
            settings.SuspendLayout();
            Controls.Add(settings);
            energySaver = new ToggleSwitch
            {
                Bounds = new Rectangle(18, 25, 291, 38),
                ForeColor = White, TabIndex = 0
            };
            settings.Controls.Add(energySaver);

            speedValue = AddLabel(settings, "", 333, 5, 450, 26, 10, White, FontStyle.Bold, autoSize: true);
            speed = new ValueScale
            {
                Bounds = new Rectangle(320, 29, 468, 47), BackColor = Surface,
                ForeColor = Accent, TabIndex = 1
            };
            settings.Controls.Add(speed);

            startup = new ToggleSwitch
            {
                Location = new Point(32, 631),
                Size = new Size(340, 29),
                ForeColor = White,
                TabIndex = 4
            };
            Controls.Add(startup);
            about = new RoundedButton
            {
                Bounds = new Rectangle(416, 626, 192, 34), BackColor = Canvas,
                Cursor = Cursors.Hand, TabIndex = 7
            };
            about.Click += (sender, args) => ShowDetails(null);
            Controls.Add(about);
            status = AddLabel(this, "", 33, 662, 578, 23, 9.5f, Muted);
            toggle = new RoundedButton
            {
                Bounds = new Rectangle(624, 637, 208, 47), Primary = true,
                BackColor = Canvas, Cursor = Cursors.Hand
            };
            toggle.Font = new Font(Font, FontStyle.Bold);
            toggle.TabIndex = 5;
            toggle.Click += (sender, args) => Toggle();
            Controls.Add(toggle);

            menu = new AnimatedMenu { ShowImageMargin = false, ShowCheckMargin = false, Font = Font };
            trayOpen = new AnimatedMenu.Entry(AnimatedMenu.Glyph.Window);
            trayToggle = new AnimatedMenu.Entry(AnimatedMenu.Glyph.Play);
            trayUpdates = new AnimatedMenu.Entry(AnimatedMenu.Glyph.Update);
            trayAbout = new AnimatedMenu.Entry(AnimatedMenu.Glyph.Info);
            trayExit = new AnimatedMenu.Entry(AnimatedMenu.Glyph.Exit);
            menu.Items.AddRange(new ToolStripItem[] { trayOpen, trayToggle, trayUpdates, trayAbout, new ToolStripSeparator(), trayExit });

            // Wait for the fade to finish before activating or disposing the window.
            ToolStripItem pendingCommand = null;
            menu.ItemClicked += (sender, args) => pendingCommand = args.ClickedItem;
            menu.Closed += (sender, args) =>
            {
                var command = pendingCommand;
                pendingCommand = null;
                if (command == null || exiting || IsDisposed || Disposing) return;
                BeginInvoke(new Action(() =>
                {
                    if (exiting) return;
                    if (command == trayOpen) Open();
                    else if (command == trayToggle) Toggle();
                    else if (command == trayAbout) { Open(); ShowDetails(null); }
                    else if (command == trayUpdates) { Open(); CheckUpdates(true); }
                    else if (command == trayExit && !installing) { exiting = true; Close(); }
                }));
            };
            trayTimer.Tick += (sender, args) => AdvanceTrayTransition();
            tray = new NotifyIcon { Icon = appIcon, Visible = true, ContextMenuStrip = menu };
            tray.BalloonTipClicked += (sender, args) => { if (availableUpdate != null) Open(); };
            tray.MouseClick += (sender, args) => { if (args.Button == MouseButtons.Left) Open(); };

            try
            {
                enabled = Desktop.Enabled;
                animated = Desktop.Animated;
                motionSpeed = Desktop.MotionSpeed;
                appearance = Desktop.Appearance;
                startup.Checked = Desktop.StartWithWindows;
                language = Language.Find(Desktop.LanguageCode);
            }
            catch (Exception ex) { SetError(TextKey.SettingsRead, ex); }
            currentMix = targetMix = new FilterMix(appearance);
            tiles[(int)appearance.Kind].Checked = true;
            intensity.Value = appearance.Strength;
            filterTimer.Tick += (sender, args) => RefreshFilter();
            intensity.ValueChanged += (sender, args) => ChangeFilter(appearance.Kind);
            intensity.MouseCaptureChanged += (sender, args) =>
            {
                if (!intensity.Capture && filterPending) CommitFilter();
            };
            foreach (FilterTile tile in tiles)
                tile.CheckedChanged += (sender, args) => { if (tile.Checked) ChangeFilter(tile.Kind); };
            track.SetFilter(currentMix);
            energySaver.Checked = !animated;
            speed.Value = motionSpeed;
            startup.CheckedChanged += (sender, args) => ChangeStartup();
            energySaver.CheckedChanged += (sender, args) => ChangeMode();
            speed.ValueChanged += (sender, args) => ChangeSpeed();
            ApplyLanguage(language);

            frameTimer = new Timer { Interval = 40 };
            frameTimer.Tick += (sender, args) => Animate();
            timer = new Timer { Interval = 2000 };
            timer.Tick += (sender, args) => Tick();
            timer.Start();
            settings.ResumeLayout(false);
            filters.ResumeLayout(false);
            panel.ResumeLayout(false);
            ResumeLayout(false);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Rectangle available = Screen.FromControl(this).WorkingArea;
            if (Width <= available.Width && Height <= available.Height) return;
            AutoScroll = true;
            Size = new Size(Math.Min(Width, available.Width), Math.Min(Height, available.Height));
            CenterToScreen();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (SystemInformation.HighContrast) return;

            const int useImmersiveDarkMode = 20;
            const int captionColor = 35;
            const int textColor = 36;
            int dark = 1;
            int caption = ColorTranslator.ToWin32(Canvas);
            int text = ColorTranslator.ToWin32(White);
            DwmSetWindowAttribute(Handle, useImmersiveDarkMode, ref dark, sizeof(int));
            DwmSetWindowAttribute(Handle, captionColor, ref caption, sizeof(int));
            DwmSetWindowAttribute(Handle, textColor, ref text, sizeof(int));
        }

        public void ShowInitial()
        {
            Show();
            RefreshPreview();
            SyncFrameTimer();
            Activate();
        }

        public void Open()
        {
            if (exiting) return;
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            if (!Visible || hidingToTray) TransitionToTray(false);
            RefreshPreview();
            SyncFrameTimer();
            Activate();
        }

        protected override void WndProc(ref Message m)
        {
            const int systemCommand = 0x0112, minimize = 0xF020, move = 0xF010;
            if (m.Msg == systemCommand && !exiting)
            {
                int command = (int)(m.WParam.ToInt64() & 0xFFF0);
                if (command == minimize && Visible)
                {
                    TransitionToTray(true);
                    return;
                }
                if (command == move && trayTimer.Enabled) FinishTrayTransition(false);
            }
            base.WndProc(ref m);
        }

        private void TransitionToTray(bool hide)
        {
            if (trayTimer.Enabled && hidingToTray == hide) return;
            if (!trayTimer.Enabled && Visible != hide) return;
            hidingToTray = hide;
            if (!trayTimer.Enabled)
            {
                bool animate = AnimationsEnabled && !SystemInformation.HighContrast;
                if (!hide)
                {
                    // Let OnLoad finish DPI scaling and centering before measuring the path.
                    if (animate) Opacity = 0;
                    Show();
                }
                windowOrigin = Location;
                if (!animate)
                {
                    FinishTrayTransition(hide);
                    return;
                }
                trayOffset = OffsetTowardTray();
                trayProgress = hide ? 0 : 1;
                if (!hide) Location = windowOrigin + trayOffset;
            }
            // Reverse from the last painted frame if another request arrives mid-flight.
            trayClock.Restart();
            trayTimer.Start();
        }

        private Size OffsetTowardTray()
        {
            var screen = Screen.PrimaryScreen;
            var area = screen.WorkingArea;
            var bounds = screen.Bounds;
            // The notification area normally sits at the trailing end of the taskbar.
            int x = area.Left > bounds.Left ? bounds.Left : bounds.Right;
            int y = area.Top > bounds.Top ? bounds.Top : bounds.Bottom;
            double dx = x - (Left + Width / 2.0);
            double dy = y - (Top + Height / 2.0);
            double scale = Math.Min(.25, Width * .09 / Math.Max(1, Math.Sqrt(dx * dx + dy * dy)));
            return new Size((int)Math.Round(dx * scale), (int)Math.Round(dy * scale));
        }

        private void AdvanceTrayTransition()
        {
            double ms = trayClock.Elapsed.TotalMilliseconds;
            trayClock.Restart();
            trayProgress += hidingToTray ? ms / 220 : -ms / 260;
            if (trayProgress <= 0 || trayProgress >= 1)
            {
                FinishTrayTransition(hidingToTray);
                return;
            }
            double t = Ease(trayProgress);
            Location = new Point(windowOrigin.X + (int)Math.Round(trayOffset.Width * t),
                windowOrigin.Y + (int)Math.Round(trayOffset.Height * t));
            Opacity = 1 - t;
        }

        private void FinishTrayTransition(bool hide)
        {
            trayTimer.Stop();
            trayClock.Reset();
            hidingToTray = false;
            if (hide) Hide();
            Location = windowOrigin;
            Opacity = 1;
            SyncFrameTimer();
        }

        private void UpdateButton()
        {
            string label = language[checking ? TextKey.Checking : downloading ? TextKey.Downloading :
                availableUpdate != null ? TextKey.Install : TextKey.Updates];
            if (availableUpdate != null && !checking && !downloading) label += " " + availableUpdate.Version;
            updates.Primary = availableUpdate != null;
            updates.Enabled = trayUpdates.Enabled = !checking && !downloading;
            updates.Text = trayUpdates.Text = label;
        }

        private async void CheckUpdates(bool manual)
        {
            if (checking || downloading || detailsOpen || exiting) return;
            nextUpdateCheck = DateTime.UtcNow.AddHours(12);
            if (!manual || availableUpdate == null)
            {
                checking = true;
                UpdateButton();
                try
                {
                    var result = await Task.Run(() => AppUpdate.Check());
                    if (exiting || IsDisposed) return;
                    if (!manual && result != null && (availableUpdate == null || availableUpdate.Version != result.Version))
                        tray.ShowBalloonTip(6000, AppInfo.DisplayName, language[TextKey.Install] + " " + result.Version, ToolTipIcon.Info);
                    availableUpdate = result;
                }
                catch (Exception ex)
                {
                    Trace.TraceError(ex.ToString());
                    if (manual && !exiting && !IsDisposed) UpdateMessage(TextKey.CheckFailed);
                    return;
                }
                finally
                {
                    checking = false;
                    if (!exiting && !IsDisposed) UpdateButton();
                }
            }
            if (!manual || exiting || IsDisposed) return;
            if (availableUpdate == null) { UpdateMessage(TextKey.UpToDate); return; }
            var update = availableUpdate;
            if (!ShowDetails(update) || exiting || IsDisposed) return;

            downloading = true;
            UpdateButton();
            try
            {
                byte[] data = await Task.Run(() => update.Download());
                if (exiting || IsDisposed) return;
                bool inTray = !Visible || hidingToTray;
                installing = true;
                trayExit.Enabled = false;
                await Task.Run(() => update.Install(data, inTray));
                if (exiting || IsDisposed) return;
                exiting = true;
                Close();
            }
            catch (Exception ex)
            {
                Trace.TraceError(ex.ToString());
                if (exiting || IsDisposed) return;
                availableUpdate = null;
                if (!Visible) Open();
                UpdateMessage(ex is UnauthorizedAccessException ? TextKey.NoWrite : TextKey.UpdateFailed);
            }
            finally
            {
                installing = downloading = false;
                if (!exiting && !IsDisposed)
                {
                    trayExit.Enabled = true;
                    UpdateButton();
                }
            }
        }

        private void UpdateMessage(TextKey key)
        {
            MessageBox.Show(this, String.Format(language[key], AppUpdate.Current), AppInfo.DisplayName,
                MessageBoxButtons.OK, key == TextKey.UpToDate ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }

        private void Tick()
        {
            if (DateTime.UtcNow >= nextUpdateCheck) CheckUpdates(false);
            if (PreviewVisible && !animated && followsClock) RefreshPreview();
            if (animated && enabled)
            {
                try
                {
                    if (liveWallpaper != null && !liveWallpaper.RefreshPlacement()) StopLive();
                    if (liveWallpaper == null && DateTime.UtcNow >= nextLiveAttempt)
                    {
                        liveWallpaper = LiveWallpaper.Attach(DateTime.Now.TimeOfDay.TotalMinutes, MotionPhase, currentMix);
                        liveUnavailable = false;
                        error = null;
                        revision++;
                        UpdateState();
                    }
                }
                catch (Exception ex) { LiveFailed(ex); }
            }
            SyncFrameTimer();
            UpdateWallpaper();
        }

        private bool PreviewVisible { get { return Visible && WindowState != FormWindowState.Minimized; } }
        private double MotionPhase
        {
            get { return (phaseAtChange + motionTime.Elapsed.TotalSeconds * 2 * Math.PI * motionSpeed / 3200) % (2 * Math.PI); }
        }

        private void Animate()
        {
            if (filterTransition.IsRunning)
            {
                double t = Math.Min(1, filterTransition.Elapsed.TotalMilliseconds / 320);
                if (t >= 1)
                {
                    filterTransition.Stop();
                    currentMix = targetMix;
                    SyncFrameTimer();
                }
                else currentMix = new FilterMix(previousMix, targetMix, Ease(t));
                track.SetFilter(currentMix);
            }
            double phase = MotionPhase;
            try
            {
                if (liveWallpaper != null) liveWallpaper.DrawFrame(DateTime.Now.TimeOfDay.TotalMinutes, phase, currentMix);
            }
            catch (Exception ex) { LiveFailed(ex); }
            if (PreviewVisible) RefreshPreview();
        }

        private void SyncFrameTimer()
        {
            if (frameTimer == null) return;
            frameTimer.Interval = filterTransition.IsRunning ? 15 : 40;
            frameTimer.Enabled = !exiting && (filterTransition.IsRunning ||
                (animated && (liveWallpaper != null || PreviewVisible)));
        }

        private void StopLive()
        {
            if (liveWallpaper == null) return;
            liveWallpaper.Dispose();
            liveWallpaper = null;
            appliedMinute = null;
        }

        private void LiveFailed(Exception exception)
        {
            StopLive();
            Trace.TraceError(exception.ToString());
            liveUnavailable = true;
            nextLiveAttempt = DateTime.UtcNow.AddSeconds(10);
            UpdateState();
        }

        private void RefreshPreview()
        {
            double minute = followsClock ? DateTime.Now.TimeOfDay.TotalMinutes : track.Minute;
            track.Minute = (int)minute;
            preview.ShowTime(animated ? minute : (int)minute, followsClock, animated, animated ? MotionPhase : 0, currentMix);
            if (tileMinute != track.Minute)
            {
                tileMinute = track.Minute;
                foreach (FilterTile tile in tiles) tile.ShowTime(tileMinute);
            }
            live.Enabled = !followsClock;
        }

        private void ChangeLanguage(Language requested)
        {
            if (requested == language) return;
            try
            {
                Desktop.LanguageCode = requested.Culture.Name;
                if (error == TextKey.LanguageSave) error = null;
            }
            catch (Exception ex) { SetError(TextKey.LanguageSave, ex); }
            ApplyLanguage(requested);
        }

        private void ApplyLanguage(Language selected)
        {
            language = selected;
            languagePicker.SelectLanguage(selected);
            subtitle.Text = language[TextKey.Subtitle];
            dayCycle.Text = language[TextKey.DayCycle];
            live.Text = language[TextKey.BackToNow];
            energySaver.Text = language[TextKey.EnergySaver];
            startup.Text = language[TextKey.Startup];
            trayOpen.Text = String.Format(language.Culture, language[TextKey.Open], AppInfo.DisplayName);
            trayExit.Text = language[TextKey.Exit];
            about.Text = trayAbout.Text = language[TextKey.About];
            UpdateButton();
            int rowHeight = Font.Height * 2;
            int textWidth = 0;
            foreach (TextKey key in new[] { TextKey.Enable, TextKey.Pause, TextKey.Exit, TextKey.About, TextKey.Updates, TextKey.Checking, TextKey.Downloading })
                textWidth = Math.Max(textWidth, TextRenderer.MeasureText(language[key], Font).Width);
            textWidth = Math.Max(textWidth, TextRenderer.MeasureText(trayOpen.Text, Font).Width);
            textWidth = Math.Max(textWidth, TextRenderer.MeasureText(language[TextKey.Install] + " 00.00.00", Font).Width);
            menu.MinimumSize = new Size(textWidth + rowHeight * 3 / 2, 0);
            foreach (var command in new[] { trayOpen, trayToggle, trayUpdates, trayAbout, trayExit })
            {
                command.AutoSize = false;
                command.Size = new Size(menu.MinimumSize.Width, rowHeight);
            }
            track.SetLanguage(language);
            filterTitle.Text = language[TextKey.Filters];
            intensityLabel.Text = language[TextKey.Strength];
            intensity.SetLanguage(language);
            foreach (FilterTile tile in tiles)
                tile.Text = language[(TextKey)Enum.Parse(typeof(TextKey), tile.Kind.ToString())];
            speed.SetLanguage(language);
            preview.SetLanguage(language);
            RefreshPreview();
            UpdateState();
        }

        private void ChangeFilter(Filter kind)
        {
            bool switching = kind != appearance.Kind;
            appearance = new FilterSettings(kind, intensity.Value);
            targetMix = new FilterMix(appearance);
            if (switching && PreviewVisible && AnimationsEnabled)
            {
                previousMix = currentMix;
                filterTransition.Restart();
                SyncFrameTimer();
            }
            else if (!filterTransition.IsRunning) currentMix = targetMix;
            revision++;
            filterPending = true;
            if (intensity.Capture)
            {
                intensityValue.Text = intensity.Format(appearance.Strength);
                // Coalesce mouse moves without restarting the frame deadline.
                if (!filterTimer.Enabled) filterTimer.Start();
                return;
            }
            CommitFilter();
        }

        private void RefreshFilter()
        {
            filterTimer.Stop();
            track.SetFilter(currentMix);
            // Animated previews already consume the latest settings on each frame.
            if (!animated) RefreshPreview();
        }

        private void CommitFilter()
        {
            filterPending = false;
            RefreshFilter();
            try
            {
                Desktop.Appearance = appearance;
                if (error == TextKey.EnabledSave) error = null;
            }
            catch (Exception ex) { SetError(TextKey.EnabledSave, ex); }
            appliedMinute = null;
            retryAt = DateTime.MinValue;
            UpdateState();
            UpdateWallpaper();
        }

        private void ChangeMode()
        {
            if (syncingSettings) return;
            try
            {
                bool requested = !energySaver.Checked;
                Desktop.Animated = requested;
                animated = requested;
                ResetWallpaperUpdate();
            }
            catch (Exception ex)
            {
                SetError(TextKey.ModeSave, ex);
                syncingSettings = true;
                energySaver.Checked = !animated;
                syncingSettings = false;
            }
            RefreshPreview();
            UpdateState();
            Tick();
        }

        private void ChangeSpeed()
        {
            if (syncingSettings) return;
            try
            {
                Desktop.MotionSpeed = speed.Value;
                phaseAtChange = MotionPhase;
                motionTime.Restart();
                motionSpeed = speed.Value;
                error = null;
            }
            catch (Exception ex)
            {
                SetError(TextKey.SpeedSave, ex);
                syncingSettings = true;
                speed.Value = motionSpeed;
                syncingSettings = false;
            }
            UpdateState();
        }

        private void ChangeStartup()
        {
            if (syncingSettings) return;
            try
            {
                Desktop.StartWithWindows = startup.Checked;
                error = null;
            }
            catch (Exception ex)
            {
                SetError(TextKey.StartupSave, ex);
                syncingSettings = true;
                startup.Checked = !startup.Checked;
                syncingSettings = false;
            }
            UpdateState();
        }

        private void Toggle()
        {
            try
            {
                Desktop.Enabled = !enabled;
                enabled = !enabled;
                ResetWallpaperUpdate();
            }
            catch (Exception ex) { SetError(TextKey.EnabledSave, ex); }
            UpdateState();
            Tick();
        }

        private void ResetWallpaperUpdate()
        {
            StopLive();
            revision++;
            appliedMinute = null;
            retryAt = DateTime.MinValue;
            nextLiveAttempt = DateTime.MinValue;
            liveUnavailable = false;
            error = null;
        }

        private async void UpdateWallpaper()
        {
            DateTime now = DateTime.Now;
            var stamp = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMinute));
            if (exiting || filterPending || !enabled || liveWallpaper != null || applying ||
                appliedMinute == stamp || DateTime.UtcNow < retryAt) return;

            int generation = revision;
            applying = true;
            UpdateState();
            try
            {
                var display = Screen.PrimaryScreen.Bounds.Size;
                string path = Desktop.NextPath();
                FilterSettings snapshot = appearance;
                await Task.Run(() => Desktop.Render(path, Sky.Minute(stamp), display, snapshot));
                if (exiting || generation != revision) return;
                Desktop.Apply(path);
                appliedMinute = stamp;
                error = null;
            }
            catch (Exception ex)
            {
                if (exiting || generation != revision) return;
                SetError(TextKey.WallpaperError, ex);
                retryAt = DateTime.UtcNow.AddMinutes(1);
                if (!Visible)
                    tray.ShowBalloonTip(5000, AppInfo.DisplayName, language[TextKey.WallpaperError], ToolTipIcon.Warning);
            }
            finally
            {
                applying = false;
                if (!exiting) UpdateState();
                if (generation != revision) UpdateWallpaper();
            }
        }

        private void SetError(TextKey message, Exception exception)
        {
            error = message;
            System.Diagnostics.Trace.TraceError(exception.ToString());
        }

        private void UpdateState()
        {
            string action = language[enabled ? TextKey.Pause : TextKey.Enable];
            toggle.Text = action;
            trayToggle.Icon = enabled ? AnimatedMenu.Glyph.Pause : AnimatedMenu.Glyph.Play;
            trayToggle.Text = action;
            intensity.Enabled = appearance.Kind != Filter.Original;
            intensityLabel.ForeColor = intensity.Enabled ? White : Muted;
            intensityValue.Text = intensity.Enabled ? intensity.Format(appearance.Strength) : "—";
            speed.Enabled = animated;
            speedValue.ForeColor = animated ? White : Muted;
            string speedLabel = language[TextKey.Speed];
            speedValue.Text = animated ? speedLabel + "  ·  " + speed.Format(motionSpeed) : speedLabel;
            status.ForeColor = error != null || liveUnavailable ? Alert : Muted;
            status.Text = language[error ?? (liveUnavailable
                ? TextKey.LiveFallback
                : enabled
                    ? liveWallpaper != null ? TextKey.LiveActive
                        : appliedMinute.HasValue ? TextKey.EcoActive : TextKey.Pending
                    : TextKey.Disabled)];
            tray.Text = enabled ? AppInfo.DisplayName + " · " + language[TextKey.On] : AppInfo.DisplayName;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (filterPending) CommitFilter();
            if (!exiting && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                TransitionToTray(true);
            }
            else
            {
                exiting = true;
                trayTimer.Stop();
                tray.Visible = false;
                timer.Stop();
                frameTimer.Stop();
                StopLive();
            }
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                trayTimer.Dispose();
                filterTimer.Dispose();
                if (timer != null) timer.Dispose();
                if (frameTimer != null) frameTimer.Dispose();
                StopLive();
                if (tray != null) tray.Dispose();
                if (menu != null) menu.Dispose();
            }
            base.Dispose(disposing);
            if (disposing)
            {
                if (appIcon != null) appIcon.Dispose();
                if (brandImage != null) brandImage.Dispose();
            }
        }

        private static Label AddLabel(Control parent, string text, int x, int y, int w, int h,
            float size, Color color, FontStyle style = FontStyle.Regular, bool autoSize = false)
        {
            var label = new Label
            {
                Text = text, Bounds = new Rectangle(x, y, w, h),
                Font = new Font("Segoe UI", size, style), ForeColor = color,
                AutoSize = autoSize, AutoEllipsis = !autoSize, TextAlign = ContentAlignment.MiddleLeft
            };
            parent.Controls.Add(label);
            return label;
        }

        private sealed class BrandIcon : PictureBox
        {
            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = Rounded(ClientRectangle, Width / 4))
                using (var brush = new TextureBrush(Image))
                {
                    brush.ScaleTransform((float)Width / Image.Width, (float)Height / Image.Height);
                    e.Graphics.FillPath(brush, path);
                }
            }
        }

        [DllImport("user32.dll")]
        private static extern bool SystemParametersInfo(uint action, uint param, out int value, uint flags);

        internal static bool AnimationsEnabled
        {
            get
            {
                const uint getClientAreaAnimation = 0x1042;
                int enabled;
                return !SystemParametersInfo(getClientAreaAnimation, 0, out enabled, 0) || enabled != 0;
            }
        }

        internal static double Ease(double t) { return t * t * (3 - 2 * t); }

        internal static Color MixColor(Color from, Color to, double t)
        {
            return Color.FromArgb((int)(from.R + (to.R - from.R) * t),
                (int)(from.G + (to.G - from.G) * t),
                (int)(from.B + (to.B - from.B) * t));
        }

        // Keep native CheckBox keyboard, accessibility and CheckedChanged behavior.
        private sealed class ToggleSwitch : CheckBox
        {
            private readonly Timer animation = new Timer { Interval = 15 };
            private readonly Stopwatch elapsed = new Stopwatch();
            private double position;
            private double start;
            private readonly InteractionMotion motion;

            public ToggleSwitch()
            {
                motion = new InteractionMotion(this);
                DoubleBuffered = true;
                Cursor = Cursors.Hand;
                animation.Tick += (sender, args) =>
                {
                    double t = Math.Min(1, elapsed.Elapsed.TotalMilliseconds / 180);
                    double eased = Ease(t);
                    position = start + ((Checked ? 1 : 0) - start) * eased;
                    if (t >= 1) animation.Stop();
                    Invalidate();
                };
            }

            protected override void OnCheckedChanged(EventArgs e)
            {
                base.OnCheckedChanged(e);
                animation.Stop();
                start = position;
                double target = Checked ? 1 : 0;
                if (IsHandleCreated && Visible && start != target && AnimationsEnabled)
                {
                    elapsed.Restart();
                    animation.Start();
                }
                else position = target;
                Invalidate();
            }


            private Color Blend(Color off, Color on)
            {
                return MixColor(off, on, position);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(BackColor);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int h = 2 * (int)Math.Round(10 * g.DpiX / 96);
                int margin = Math.Max(3, h / 6);
                var rail = new Rectangle(margin, (Height - h) / 2, h * 2, h);
                Color active = motion.Tint(Accent, Color.FromArgb(220, 208, 255), Color.FromArgb(182, 164, 240));
                Color inactive = motion.Tint(Color.FromArgb(37, 40, 53), Color.FromArgb(54, 56, 70), Color.FromArgb(66, 64, 85));
                using (var path = Rounded(rail, h / 2))
                using (var fill = new SolidBrush(Blend(inactive, active)))
                using (var edge = new Pen(Blend(motion.Tint(Muted, White, Accent), active), h / 20f))
                {
                    g.FillPath(fill, path);
                    g.DrawPath(edge, path);
                }
                float diameter = h * (float)(.6 + .1 * motion.Hover - .16 * motion.Press);
                float center = rail.Left + h * (.5f + (float)position);
                var knob = new RectangleF(center - diameter / 2, rail.Top + (h - diameter) / 2, diameter, diameter);
                using (var thumb = new SolidBrush(Blend(White, Canvas)))
                using (var shadow = new Pen(Color.FromArgb(90, Canvas), h / 20f))
                {
                    g.FillEllipse(thumb, knob);
                    g.DrawEllipse(shadow, knob);
                }
                if (Focused && ShowFocusCues)
                {
                    var focus = Rectangle.Inflate(rail, margin - 1, margin - 1);
                    using (var path = Rounded(focus, focus.Height / 2))
                    using (var outline = new Pen(White, h / 16f))
                        g.DrawPath(outline, path);
                }
                int left = rail.Right + h / 2;
                TextRenderer.DrawText(g, Text, Font, new Rectangle(left, 0, Width - left, Height), ForeColor,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing) animation.Dispose();
                base.Dispose(disposing);
            }
        }

        private sealed class RoundedPanel : Panel
        {
            public RoundedPanel()
            {
                DoubleBuffered = true;
                ResizeRedraw = true;
            }

            protected override void OnPaintBackground(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(Canvas);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = Rounded(ClientRectangle, Width * 16 / 800))
                using (var fill = new SolidBrush(BackColor))
                    g.FillPath(fill, path);
            }
        }

        internal static GraphicsPath Rounded(Rectangle r, int radius)
        {
            int d = Math.Max(2, radius * 2);
            var path = new GraphicsPath();
            path.AddArc(r.Left, r.Top, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private sealed class RoundedButton : Button
        {
            private readonly InteractionMotion motion;

            public bool Primary { get; set; }

            public RoundedButton()
            {
                motion = new InteractionMotion(this);
                FlatStyle = FlatStyle.Flat;
                DoubleBuffered = true;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics graphics = e.Graphics;
                graphics.Clear(BackColor);
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var bounds = Rectangle.Inflate(ClientRectangle, -1, -1);
                int inset = (int)Math.Round(Height * .045 * motion.Press);
                bounds.Inflate(-inset, -inset);
                Color fill = Enabled
                    ? motion.Tint(Color.FromArgb(43, 39, 62), Color.FromArgb(60, 53, 87), Color.FromArgb(78, 68, 110))
                    : Color.FromArgb(32, 35, 50);
                bool keyboardFocus = Focused && ShowFocusCues;
                Color border = keyboardFocus ? Accent
                    : Enabled ? motion.Tint(Color.FromArgb(126, 113, 167), Accent, White) : Color.FromArgb(69, 72, 94);
                if (Primary)
                {
                    fill = motion.Tint(Accent, Color.FromArgb(228, 219, 255), Color.FromArgb(176, 155, 239));
                    border = keyboardFocus ? White : fill;
                }
                using (var shape = Rounded(bounds, Math.Max(4, Height * 10 / (Primary ? 47 : 34))))
                using (var background = new SolidBrush(fill))
                using (var outline = new Pen(border, keyboardFocus ? 2 : 1))
                {
                    graphics.FillPath(background, shape);
                    graphics.DrawPath(outline, shape);
                }
                TextRenderer.DrawText(graphics, Text, Font, bounds, Primary ? Canvas : Enabled ? Accent : Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }
        }

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr icon);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        private static Icon CreateIcon()
        {
            using (Bitmap bitmap = Sky.Render(32, 32, 1100))
            {
                IntPtr handle = bitmap.GetHicon();
                try { using (Icon original = Icon.FromHandle(handle)) return (Icon)original.Clone(); }
                finally { DestroyIcon(handle); }
            }
        }

        internal sealed class Preview : Control
        {
            private Bitmap image;
            private int minute = -1;
            private bool live;
            private bool animated;
            private Language language = Language.Default;
            private string caption = "";
            private int captionWidth;
            private readonly Font clockFont = new Font("Segoe UI", 30, FontStyle.Bold);
            private readonly Font captionFont = new Font("Segoe UI", 10);

            public Preview()
            {
                DoubleBuffered = true;
                AccessibleRole = AccessibleRole.Graphic;
            }

            public void SetLanguage(Language selected)
            {
                language = selected;
                AccessibleName = selected[TextKey.Preview];
                if (minute >= 0) UpdateCaption();
                Invalidate();
            }

            private FilterMix renderedFilter;

            public void ShowTime(double value, bool followsClock, bool animate, double phase, FilterMix filter)
            {
                int displayedMinute = (int)value;
                if (minute != displayedMinute || animated != animate || animate ||
                    renderedFilter != filter)
                    Sky.Paint(image ?? (image = new Bitmap(480, 105, PixelFormat.Format24bppRgb)), value, phase, filter);
                else if (live == followsClock) return;
                renderedFilter = filter;
                animated = animate;
                if (minute != displayedMinute || live != followsClock)
                {
                    live = followsClock;
                    minute = displayedMinute;
                    UpdateCaption();
                }
                Invalidate();
            }

            private void UpdateCaption()
            {
                string phase = language[Sky.Phase(minute)];
                caption = phase + "  ·  " + language[live ? TextKey.Now : TextKey.Preview];
                captionWidth = TextRenderer.MeasureText(caption, captionFont).Width;
                AccessibleDescription = Sky.Clock(minute) + " · " + phase;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                if (image == null) return;
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
                using (var shape = Rounded(bounds, Scaled(16)))
                {
                    GraphicsState state = g.Save();
                    g.SetClip(shape);
                    g.DrawImage(image, ClientRectangle);
                    g.Restore(state);
                    using (var edge = new Pen(Color.FromArgb(85, Color.White)))
                        g.DrawPath(edge, shape);
                }
                var ticket = new Rectangle(Scaled(22), Height - Scaled(105),
                    Math.Min(Width - Scaled(44), Math.Max(Scaled(224), captionWidth + Scaled(30))), Scaled(83));
                using (var shape = Rounded(ticket, Scaled(12)))
                using (var shade = new SolidBrush(Color.FromArgb(225, 18, 19, 35)))
                    g.FillPath(shade, shape);
                TextRenderer.DrawText(g, Sky.Clock(minute), clockFont,
                    new Point(ticket.Left + Scaled(12), ticket.Top + Scaled(2)), White);
                TextRenderer.DrawText(g, caption, captionFont,
                    new Point(ticket.Left + Scaled(13), ticket.Top + Scaled(52)), White);
            }

            private int Scaled(int size) { return size * Width / 800; }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    if (image != null) image.Dispose();
                    clockFont.Dispose();
                    captionFont.Dispose();
                }
                base.Dispose(disposing);
            }
        }

        private sealed class FilterTile : RadioButton
        {
            public Filter Kind { get; private set; }
            private readonly Bitmap sample = new Bitmap(120, 58, PixelFormat.Format24bppRgb);
            private readonly Timer animation = new Timer { Interval = 15 };
            private readonly Stopwatch elapsed = new Stopwatch();
            private readonly FilterMix sampleMix;
            private bool hovered;
            private double hover, selection, startHover, startSelection;

            public FilterTile(Filter kind)
            {
                Kind = kind;
                sampleMix = new FilterMix(new FilterSettings(kind, 100));
                animation.Tick += (sender, args) =>
                {
                    double t = Math.Min(1, elapsed.Elapsed.TotalMilliseconds / 160);
                    hover = startHover + ((hovered ? 1 : 0) - startHover) * Ease(t);
                    selection = startSelection + ((Checked ? 1 : 0) - startSelection) * Ease(t);
                    if (t >= 1) animation.Stop();
                    Invalidate();
                };
                AutoSize = false;
                DoubleBuffered = true;
                Cursor = Cursors.Hand;
                Font = new Font("Segoe UI", 9);
                SetStyle(ControlStyles.ResizeRedraw, true);
            }

            public void ShowTime(int minute)
            {
                Sky.Paint(sample, minute, 0, sampleMix);
                Invalidate();
            }

            private void AnimateTile()
            {
                if (!IsHandleCreated || !Visible || !AnimationsEnabled)
                {
                    animation.Stop();
                    hover = hovered ? 1 : 0;
                    selection = Checked ? 1 : 0;
                    Invalidate();
                    return;
                }
                startHover = hover;
                startSelection = selection;
                elapsed.Restart();
                animation.Start();
            }

            protected override void OnCheckedChanged(EventArgs e) { base.OnCheckedChanged(e); AnimateTile(); }
            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; AnimateTile(); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; AnimateTile(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                // RadioButton can skip background painting when the shared buffer is reused.
                g.Clear(BackColor);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int inset = Math.Max(3, Width * 4 / 106);
                var bounds = new Rectangle(inset, inset, Width - 2*inset, Height * 49 / 79);
                using (var shape = Rounded(bounds, inset * 2))
                {
                    GraphicsState state = g.Save();
                    g.SetClip(shape);
                    float zoom = (float)hover * Width * .035f;
                    var imageBounds = (RectangleF)bounds;
                    imageBounds.Inflate(zoom, zoom * bounds.Height / bounds.Width);
                    g.DrawImage(sample, imageBounds);
                    using (var light = new SolidBrush(Color.FromArgb((int)(hover * 22), White)))
                        g.FillRectangle(light, bounds);
                    g.Restore(state);
                }
                if (selection > 0 || hover > 0)
                {
                    bounds.Inflate(inset - 2, inset - 2);
                    int opacity = (int)(255 * selection + 150 * hover * (1 - selection));
                    var outline = Color.FromArgb(opacity, MixColor(Muted, Accent, selection));
                    using (var edge = new Pen(outline, (float)(inset * (.25 + .25 * selection))))
                    using (var shape = Rounded(bounds, inset * 2 + inset - 2))
                        g.DrawPath(edge, shape);
                }
                int y = Height * 56 / 79;
                TextRenderer.DrawText(g, Text, Font, new Rectangle(0, y, Width, Height-y),
                    MixColor(MixColor(Muted, White, hover), Accent, selection), TextFormatFlags.HorizontalCenter |
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, ClientRectangle, Accent, Surface);
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing) { animation.Dispose(); sample.Dispose(); }
                base.Dispose(disposing);
            }
        }

        internal sealed class DayTrack : Control
        {
            private static readonly int[] Ticks = { 0, 360, 720, 1080, 1440 };
            private readonly InteractionMotion motion;
            private readonly ColorBlend strip = new ColorBlend(145);
            private int minute;
            public event Action Scrubbed;

            public DayTrack()
            {
                motion = new InteractionMotion(this);
                SetStyle(ControlStyles.Selectable, true);
                DoubleBuffered = true;
                TabStop = true;
                Cursor = Cursors.Hand;
                AccessibleRole = AccessibleRole.Slider;
                BackColor = Surface;
                Font = new Font("Segoe UI", 9);
            }

            public void SetLanguage(Language language)
            {
                AccessibleName = language[TextKey.PreviewTime];
                AccessibleDescription = language[TextKey.PreviewHelp];
            }

            public int Minute
            {
                get { return minute; }
                set
                {
                    if (value == minute) return;
                    minute = value;
                    Invalidate();
                }
            }

            private int Inset { get { return Math.Max(10, Height * 20 / 58); } }
            private int Range { get { return Math.Max(1, Width - 2 * Inset - 1); } }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                int y = Height * 8 / 58;
                int depth = Height * 10 / 58;
                int center = y + Height * 7 / 58;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var rail = new Rectangle(Inset, center - depth / 2, Range, depth);
                using (var shape = Rounded(rail, depth / 2))
                using (var brush = new LinearGradientBrush(rail, Color.Black, Color.White, 0f))
                using (var edge = new Pen(motion.Tint(Color.FromArgb(119, 113, 145), Accent, White)))
                {
                    brush.InterpolationColors = strip;
                    g.FillPath(brush, shape);
                    g.DrawPath(edge, shape);
                }

                foreach (int tick in Ticks)
                {
                    int x = Inset + Range * tick / 1440;
                    var labelBounds = new Rectangle(x - Inset, Height / 2, Inset * 2, Height / 2);
                    TextRenderer.DrawText(g, Sky.Clock(tick), Font, labelBounds, Muted,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                        TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                }

                int markerX = Inset + Range * minute / 1440;
                ValueScale.DrawThumb(g, markerX, center, Height * 8 / 58, White, Focused && ShowFocusCues, motion);
            }

            public void SetFilter(FilterMix filter)
            {
                for (int i = 0; i < strip.Colors.Length; i++)
                {
                    strip.Positions[i] = i / (float)(strip.Colors.Length - 1);
                    strip.Colors[i] = Sky.TimelineColor(i * 10, filter);
                }
                Invalidate();
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                if (e.Button != MouseButtons.Left) return;
                Focus();
                Capture = true;
                Scrub((e.X - Inset) * 1440 / Range);
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                if (Capture && e.Button == MouseButtons.Left) Scrub((e.X - Inset) * 1440 / Range);
            }

            protected override void OnMouseUp(MouseEventArgs e)
            {
                base.OnMouseUp(e);
                if (e.Button == MouseButtons.Left) Capture = false;
            }

            protected override bool IsInputKey(Keys keyData)
            {
                switch (keyData)
                {
                    case Keys.Left: case Keys.Right: case Keys.Up: case Keys.Down:
                    case Keys.PageUp: case Keys.PageDown: case Keys.Home: case Keys.End: return true;
                    default: return base.IsInputKey(keyData);
                }
            }

            protected override void OnKeyDown(KeyEventArgs e)
            {
                base.OnKeyDown(e);
                switch (e.KeyCode)
                {
                    case Keys.Left: case Keys.Down: Scrub(minute - 15); break;
                    case Keys.Right: case Keys.Up: Scrub(minute + 15); break;
                    case Keys.PageUp: Scrub(minute + 60); break;
                    case Keys.PageDown: Scrub(minute - 60); break;
                    case Keys.Home: Scrub(0); break;
                    case Keys.End: Scrub(1439); break;
                    default: return;
                }
                e.Handled = true;
            }

            protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
            protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

            protected override AccessibleObject CreateAccessibilityInstance() { return new TimeAccess(this); }

            private sealed class TimeAccess : ControlAccessibleObject
            {
                private readonly DayTrack track;
                public TimeAccess(DayTrack track) : base(track) { this.track = track; }
                public override string Value
                {
                    get { return Sky.Clock(track.Minute); }
                    set
                    {
                        TimeSpan time;
                        if (TimeSpan.TryParse(value, out time) && time.TotalMinutes >= 0 && time.TotalMinutes < 1440)
                            track.Scrub((int)time.TotalMinutes);
                    }
                }
            }

            private void Scrub(int value)
            {
                Minute = Math.Max(0, Math.Min(1439, value));
                if (Scrubbed != null) Scrubbed();
                AccessibilityNotifyClients(AccessibleEvents.ValueChange, -1);
            }
        }
    }
}

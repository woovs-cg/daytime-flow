# Daytime Flow

[Русский](README.md) · **English** · [Changelog](CHANGELOG.en.md)

## About

Daytime Flow is a portable wallpaper app for Windows 10 and 11. Its gradient follows your local clock, shifting from deep night colours through a warm sunrise and a blue afternoon to a pink and violet sunset. It uses a fixed daily schedule and needs no location data. Wallpapers work offline.

![One cycle of the sunset gradient at 3× speed](docs/media/live-gradient.gif)

## Getting started

1. Download and run [DaytimeFlow.exe](https://github.com/woovs-cg/daytime-flow/releases/latest/download/DaytimeFlow.exe). No installation or administrator privileges are required.
2. Leave **Energy-saving mode** on for a static wallpaper that refreshes once a minute. Turn it off for continuous motion behind your desktop icons. Select **Enable wallpaper**.
3. Minimise or close the window to send it to the system tray. Click the tray icon to restore the window. Right-click it to pause the wallpaper, check for updates or exit.

![Daytime Flow showing the day cycle, filter previews and motion controls in Russian](docs/media/interface.png)

### Preview and filters

Drag **Day cycle** to preview a different time. The arrow keys move by 15 minutes and Page Up or Page Down moves by an hour. Select **Back to current time** to return to the system clock.

Daytime Flow uses OKLCH for gradients and transitions between times of day. The tiles show **Vivid**, **Muted**, **Sepia**, **Contrast**, **Cool** and **Mono** at full strength. Adjust **Intensity** from 0% to 100% in 1% steps. **Original** removes the effect without resetting the slider. The app remembers the filter and intensity.

### Motion and startup

**Motion speed** ranges from 0.25× to 3× in steps of 0.25×. One cycle takes 32 seconds at 1×. If Windows cannot display the live layer, the app switches to minute-by-minute updates and retries automatically. Pausing or exiting live mode reveals your system wallpaper. In energy-saving mode, the last gradient stays on the desktop.

**Start with Windows** launches the app in the tray when you sign in. Wallpaper updates resume if they were enabled.

Drag the top bar to move the window. Select the flag at the top right to change the language of both the window and the tray menu. Choose English, Russian, Serbian (Cyrillic), Kazakh, German, French, Japanese or Simplified Chinese. Flags are from [Flagpedia](https://flagpedia.net/download).

Use the sun or moon button to the left of the flag to switch the window and tray menu between light and dark themes. Daytime Flow starts with your Windows app theme and remembers your choice once you switch.

## Updates

Open **About** in the main window or system tray to see the version, the author [woovs-cg](https://github.com/woovs-cg), the project link and the installed release notes. These notes work offline.

**How to update.** In 0.3.1, choose Updates from the tray menu. If you use the withdrawn 0.4.0 build, the updater skips this release because the version numbers match. Choose Exit from the tray menu, replace the old file with [DaytimeFlow.exe](https://github.com/woovs-cg/daytime-flow/releases/download/v0.4.0/DaytimeFlow.exe) and run it. Your settings are preserved.

Daytime Flow checks GitHub for the latest stable release at startup and every 12 hours, including while in the tray. To check manually, select the paper icon beside the flag, then **Check for updates** below the release notes. You can also select **Updates** in the tray menu.

Select **Update to …** to read the release notes. Choose **Install update** to download and restart, or **Later** to postpone. The app verifies the file size, SHA-256 digest and assembly version before replacing the executable in its original location. You need write access to that folder. Your settings and startup path are preserved.

The previous executable is saved alongside the new one as a `.bak` file. If the new process fails to confirm startup, the app attempts to restore the backup. You can delete the backup once the update succeeds.

## Build and test

Run `./build.ps1` in PowerShell from the repository root. The script uses the .NET Framework compiler supplied with Windows and writes `dist/DaytimeFlow.exe`.

Run `./tests/update.ps1` to test installation and rollback offline with two temporary executables in `dist`.

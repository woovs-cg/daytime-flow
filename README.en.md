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

The language menu changes both the window and the tray menu. Choose English, Russian, Serbian (Cyrillic), Kazakh, German, French, Japanese or Simplified Chinese. Flags are from [Flagpedia](https://flagpedia.net/download).

## Updates

**Upgrading from 0.3.0 or earlier?** Choose **Exit** in the tray menu, replace the old executable with [the latest DaytimeFlow.exe](https://github.com/woovs-cg/daytime-flow/releases/latest/download/DaytimeFlow.exe) and run it. Starting with 0.4.0, you can install future updates from the app.

Daytime Flow checks GitHub for the latest stable release at startup and every 12 hours, including while in the tray. Select **Updates** in the window or tray menu to check manually.

Select **Update to …** and confirm to download the new executable and restart. The app verifies the file size, SHA-256 digest and assembly version before replacing the executable in its original location. You need write access to that folder. Your settings and startup path are preserved.

The previous executable is saved alongside the new one as a `.bak` file. If the new process fails to confirm startup, the app attempts to restore the backup. You can delete the backup once the update succeeds.

## Build and test

Run `./build.ps1` in PowerShell from the repository root. The script uses the .NET Framework compiler supplied with Windows and writes `dist/DaytimeFlow.exe`.

Run `./tests/update.ps1` to test installation and rollback offline with two temporary executables in `dist`.

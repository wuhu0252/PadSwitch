# PadSwitch

PadSwitch is a small Windows tray application that disables a Windows Precision Touchpad while an external mouse is connected and enables it again after the last external mouse is removed.

It is fully offline, does not collect telemetry, and does not require administrator privileges.

Chinese documentation: [README.zh-CN.md](README.zh-CN.md)

## Features

- Supports wired USB mice, 2.4 GHz USB receivers, and Bluetooth mice.
- Ignores built-in pointing sticks, touchscreens, pens, Precision Touchpads, keyboard auxiliary HID collections, remote desktop devices, and common virtual input devices.
- Lets users mark a misidentified entry as **Not a mouse**. Corrections are stored locally and can be restored individually or all at once.
- Handles multiple mice: the touchpad remains disabled until the final mouse is removed.
- Re-evaluates devices after sleep or hibernation resume.
- Restores a touchpad disabled by PadSwitch when automation is paused or the app exits.
- Recovers the touchpad state after an unexpected shutdown on the next launch.
- Includes a system tray menu and a compact Chinese/English dashboard.
- Supports system, light, and dark themes.
- Starts silently with Windows after the first launch; this can be disabled in Settings.
- Shows optional desktop notifications, enabled by default.
- Stores privacy-filtered local diagnostics with a 30-day and 20 MB limit.
- Offers a guarded clean-up and self-delete flow that never recursively deletes a user-selected parent folder.

## Compatibility

- Windows 10 version 1607 or later, and Windows 11
- x64 laptops
- Windows Precision Touchpad only
- One primary Windows account per laptop

Unsupported vendor-specific touchpads are detected at startup. PadSwitch then offers to exit or clean up and delete itself.

## Hardware validation status

Version 1.0.0 has been tested on a Lenovo 83JJ running Windows 11 24H2 (build 26100.6584) with a Logitech G102 LIGHTSYNC wired USB mouse.

The USB receiver and Bluetooth paths use the same standard Windows device APIs and are covered by classification tests, but they have **not yet been validated with dedicated physical mouse hardware**. This limitation is intentional and must remain visible in derivative documentation until those tests are completed.

Some keyboards expose a secondary HID mouse collection even though no mouse is present. PadSwitch ignores high-numbered auxiliary collections and interfaces whose friendly names explicitly identify a keyboard. This has been verified with the `VID_3554&PID_FA09` 2.4 GHz keyboard receiver and a directly connected `VID_258A&PID_010C` Gaming Keyboard on the test laptop. Other false positives can be marked **Not a mouse** and later restored one at a time or all at once.

## Running PadSwitch

1. Download `PadSwitch.exe` from a release.
2. Move it to a stable folder before first launch.
3. Double-click it. No .NET installation is required for the published portable build.
4. If Microsoft Defender SmartScreen appears for the unsigned build, select **More info**, verify the file source, then select **Run anyway**.

The first launch opens the dashboard and enables startup by default. Later Windows sign-ins start PadSwitch silently in the notification area.

If `PadSwitch.exe` is moved, startup still points to its old location. Open Settings, switch **Start with Windows** off, then on again.

## Behavior details

- PadSwitch changes the touchpad only at startup, after resume, when automation resumes, or when the external mouse set actually changes.
- If the user changes the touchpad manually in Windows Settings, PadSwitch does not continuously force it back. The next real mouse connect/disconnect event or app restart applies automation again.
- Pausing automation immediately enables a touchpad previously disabled by PadSwitch. Pause is not retained after restart.
- **Not a mouse** changes only PadSwitch's correction list for the current Windows account; it never uninstalls or disables the device. The correction key remains stable when the device is moved to another USB port.
- Closing the dashboard can ask whether to hide to the tray or exit. A remembered choice can be changed later in Settings.
- Exiting does not disable the startup preference. Use the dashboard switch to change startup.

## Privacy and storage

PadSwitch never connects to a network. Settings are stored under `%LocalAppData%\PadSwitch`. Logs are stored under `%LocalAppData%\PadSwitch\PadSwitch Logs` by default; the log parent folder can be changed in Settings. PadSwitch always creates a dedicated `PadSwitch Logs` child folder.

Diagnostic exports remove the current Windows username and user-profile path. Device serial values are not shown in exported summaries.

## Safe removal

Use **About > Clean up and delete PadSwitch**. After a second confirmation, PadSwitch:

1. Enables a touchpad it disabled.
2. Removes its current-user startup entry.
3. Deletes only known configuration files.
4. Deletes only `padswitch-*.log` files inside directories carrying a PadSwitch marker.
5. Attempts to delete the currently running executable after exit.

If executable deletion is blocked, File Explorer opens with the exact file selected. No unknown file and no custom log parent directory is recursively deleted.

## Build and test

Requirements:

- Windows 10/11 x64
- .NET 8 SDK
- PowerShell

Run the offline build and test suite:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1
```

Create the self-contained single-file executable:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\publish.ps1
```

The publish step downloads only official .NET Windows runtime packs from NuGet.org. The resulting application remains offline.

## Viewing the source

Open `PadSwitch.sln` in Visual Studio 2022, JetBrains Rider, or VS Code with the C# Dev Kit. The main areas are:

- `src/PadSwitch.Core`: testable policies, settings, and device classification
- `src/PadSwitch.App/Windows`: documented Windows device and touchpad interop
- `src/PadSwitch.App/Services`: automation, tray, logging, startup, and clean-up
- `src/PadSwitch.App/MainWindow.xaml`: dashboard layout
- `tests/PadSwitch.Tests`: offline automated test runner and local read-only device probes

See [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) for the execution flow.

## Attribution and derivative works

Copyright 2026 CongNing-Shi.

PadSwitch is licensed under the Apache License 2.0. Modified versions and redistributed copies must preserve the license, copyright, and `NOTICE` file, identify PadSwitch and CongNing-Shi as the original project and author, link to the original repository, and mark modified files as required by the license.

- Original GitHub repository: [https://github.com/wuhu0252/PadSwitch](https://github.com/wuhu0252/PadSwitch)
- Original Gitee repository: link pending

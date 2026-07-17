# Testing

Run `scripts/build.ps1` from PowerShell. It restores using an empty package-source list, builds with warnings treated as errors, and executes the console test runner.

The suite covers:

- startup and hot-plug decisions;
- multiple mouse and pause/exit behavior;
- USB and Bluetooth classification;
- internal I2C, touchpad, remote, and virtual exclusions;
- settings persistence;
- log retention and deletion whitelisting;
- read-only Precision Touchpad detection on the local Windows machine;
- read-only SetupAPI mouse enumeration on the local Windows machine.

Before a release, manually verify:

1. First launch shows the dashboard and enables startup.
2. Later `--autostart` launch stays in the tray.
3. Connect/disconnect each supported mouse type.
4. Connect two mice and remove them one at a time.
5. Pause and resume automation.
6. Manually change the touchpad in Windows Settings and confirm no continuous override.
7. Sleep/resume with and without a mouse.
8. Close-window choice and remembered behavior.
9. Language, theme, notifications, and custom log location.
10. Safe cleanup with unrelated files placed in the selected log parent and managed log child.


# Architecture

PadSwitch separates policy from Windows integration so that safety behavior is testable without changing a real touchpad.

```text
Windows device/power messages
          |
          v
WindowsEventWindow --debounce--> WindowsMouseDeviceScanner
                                      |
                                      v
                               MouseDeviceClassifier
                                      |
                                      v
AutomationController --> AutomationPolicy --> PrecisionTouchpadController
          |                                      |
          +--> user correction filter            +--> Windows Settings DataModel
          +--> TrayService / MainWindow                Setting GetValue/SetValue
          +--> AppLogger
          +--> SettingsStore
```

## Device classification

`WindowsMouseDeviceScanner` enumerates present `GUID_DEVINTERFACE_MOUSE` interfaces with SetupAPI. It walks each Configuration Manager parent chain and accepts only physical USB or Bluetooth ancestry. `MouseDeviceClassifier` rejects known internal, keyboard, touch, pen, remote, and virtual identifiers. Physical container IDs deduplicate multiple HID collections from the same mouse.

The dashboard's **Not a mouse** action stores a stable VID/PID/interface correction key in the current user's settings. `AutomationController` filters those keys before computing the mouse signature. Ignored entries can be restored individually or all at once; this changes only PadSwitch classification and never changes the device driver.

A USB wireless receiver remains a connected mouse while it is inserted, even if the mouse is sleeping. This is intentional because many receivers do not expose reliable power-state information.

## Event semantics

`WM_DEVICECHANGE` is emitted for many non-mouse devices. The controller computes a stable signature from current mouse physical group IDs and changes the touchpad only when that signature changes. This preserves a manual touchpad change until a real mouse connect/disconnect, app restart, resume, or explicit automation resume.

## Touchpad safety

Writing only the Precision Touchpad registry value does not apply the change immediately on every laptop. `WindowsTouchpadSettingsApi` therefore uses the same current-user `SystemSettings.DataModel` Setting as the Windows Settings touchpad master switch and verifies the value after each write. It never disables a PnP device, writes vendor-specific HID reports, or requests elevation. Systems without the required Precision Touchpad marker and Settings interface are reported as unsupported.

Before disabling, the app persists `TouchpadDisabledByApp=true`. A normal exit or pause restores only a touchpad that PadSwitch owns. A later launch detects a stale marker and restores the touchpad before re-evaluating devices.

## Cleanup safety

Cleanup operates on explicit filenames and marker-owned log directories. A custom log parent is never deleted. Unknown files prevent a managed child folder from being removed. The current executable is validated by its PadSwitch product metadata before a temporary post-exit script receives its exact path.

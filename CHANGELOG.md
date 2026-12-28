# Changelog

All notable changes to G7 InputBridge, newest first.

## [1.1.1] - 2026-12-28

### 🐛 Fixed

- **Amber Flame edition:** the bridge recognizes the G7 Pro Tri-mode Amber Flame after its receiver switches from
  `3537:100A` to `3537:10C3`, instead of going back to waiting. Not tested on that controller yet
  ([#5](https://github.com/Rayekkk/G7InputBridge/issues/5)).

## [1.1.0] - 2026-12-27

### ✨ Added

- **Wuchang edition:** the G7 Pro Wuchang edition works on its receiver (`3537:10A8`) and its cable (`3537:10A7`).
  Thanks to [@dGstone18](https://github.com/dGstone18)
  ([PR #1](https://github.com/Rayekkk/G7InputBridge/pull/1)).

### 🐛 Fixed

- **Start:** the bridge could wait about five minutes at "Waiting for the controller service" while Windows listed
  controllers.
- **Service:** a damaged `service.json` no longer keeps the service from starting. The file is set aside and the
  defaults are used.
- **Virtual controller:** one that hangs while closing no longer blocks the bridge, and one that is created too late is
  closed instead of staying next to the physical controller.
- **Reopening:** opening the app while it is still closing starts it again instead of doing nothing.
- **Settings:** a preference changed during the update check at start no longer jumps back, the mouse wheel no longer
  changes the value you just chose, and long check box texts wrap.
- **Tray icon:** it keeps updating after a change of the display scaling, and appears even when the app starts before the
  taskbar.
- **Setup:** a HidHide installer that hangs is reported after five minutes instead of blocking Setup, an update from the
  app gives it time to close first, and Setup takes ownership of the data folder.
- **Logs:** the last Dutch service messages are in English.

## [1.0.0] - 2026-11-30

### ✨ Added

- **App:** first release, a fork of [G7 Bridge](https://github.com/link007113/G7Bridge) by link007113, based on
  1.3.0-rc.2. It turns a GameSir G7 Pro into a virtual Steam Controller with gyro and all four extra buttons in Steam
  Input. It replaces G7 Bridge, so Steam sees a new controller and Steam Input layouts have to be set up again.
- **Gyro:** correct axes and scale, aligned to the accelerometer, smooth at the controller's 62.5 Hz, with a smoothing
  setting and a calibration wizard.
- **Connection:** the USB cable and newer receivers. Bluetooth is not supported.
- **Stored in the controller:** polling rate, motor strength, sleep, dock light and wake on lift.
- **Daily use:** pause with View + Menu, vibration strength, English, Polish and Dutch, app updates from GitHub.
- **System:** Windows 11 24H2 or newer, x64 only.

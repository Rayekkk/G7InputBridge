# Changelog

All notable changes to G7 InputBridge, newest first.

## [1.2.1] - 2026-12-29

### ✨ Added

- **Double input from Steam's Xbox driver:** the app says when Steam's Xbox Extended Feature Support driver is installed, because Steam
  can then read the physical controller past HidHide. The [guide](docs/GUIDE.md#two-controllers-in-steam) explains how to remove it.
  The saved diagnostics show whether the driver is there.

### 🐛 Fixed

- Steam or a game kept the physical controller when it was on before the bridge started or resumed, which gave double input. The bridge now
  reconnects the controller once after hiding it, which takes about 10 seconds. Tested on the white G7 Pro's receiver (`3537:1004`);
  not tested yet on the USB cable, after a Windows restart or after a pause.

## [1.2.0] - 2026-12-29

### ✨ Added

- **More G7 Pro editions:** the bridge recognizes the receiver and the cable of Shadow Ember (`3537:109C`, `3537:109B`),
  Golden Ombre (`3537:10BB`, `3537:10BA`) and Zenless Zone Zero (`3537:105E`, `3537:105D`), and the cable of the
  black and yellow Dragon's Dogma 2 edition (`3537:106A`). It also knows the IDs that GameSir Nexus lists for Sunset Boulevard, Ocean Breeze, Aimlabs, Purple,
  Silver, Blue, Black and red, Black and pink, Gradient Silver, Pink and Gray, RuLong and MechaBreak, and for the Amber Flame cable:
  see [Supported editions](docs/GUIDE.md#supported-editions). Not tested on those controllers yet
  ([#3](https://github.com/Rayekkk/G7InputBridge/issues/3), [#6](https://github.com/Rayekkk/G7InputBridge/issues/6)).
- **Editions not listed yet:** any other G7 Pro is recognized by its USB name and its Xbox (GIP) mode, so a new edition
  no longer needs its own update. Not tested on such a controller yet.
- **Wrong mode:** when the G7 Pro is in advanced driver (HID) mode (`3537:6700`, `3537:6701`), in native HID mode
  (`3537:1022`) or its receiver in 1000 Hz mode (`3537:10A9` on Wuchang), the app says how to switch the mode instead of only waiting
  ([#2](https://github.com/Rayekkk/G7InputBridge/issues/2), [#7](https://github.com/Rayekkk/G7InputBridge/issues/7)).
- **Clear messages:** the app says when it cannot connect to a controller that is on, and when HidHide is set up for another
  program, instead of only **Waiting for the G7 Pro** or an advice to restart Windows.
- **Diagnostics:** the saved file has the app and Windows versions, the connected GameSir USB devices, the last 200 lines of the
  service log and the setup error, also when the service is not running.

### 🔧 Changed

- The update check runs once a day while the app is open, also in the tray, and tries again when the network is not up yet.
  A new version is announced from the tray.
- The bridge remembers the last four connections, so switching between dock and cable keeps the controller hidden from games.
  The first connection after this update pairs again once.
- .NET runtime 10.0.16 with Microsoft's December security fixes.
- A download of an update stops after a minute without data instead of ten minutes in total.

### 🐛 Fixed

- The window opened with its title bar above the screen on laptops with 150-200 % scaling.
- A slow answer from Windows about a `100A` receiver no longer freezes the service or blocks turning the bridge off.
- The hiding rule could survive a Windows shutdown, a HidHide reinstall or a power loss, and a leftover rule could block the service
  and setup.
- An input device that Windows added after the first pairing stayed visible to games, which gave double input.
- A dock <-> cable switch could fail while Windows still reported the previous connection.
- A channel that failed after working is reopened instead of losing gyro and extra buttons.
- Buttons could lose their faster path when telemetry showed a press before Windows did.
- Gyro calibration failed on a controller whose accelerometer is a few percent off, or after one odd first sample.
- Controller settings changed in quick succession were refused.
- A GameSir T4 Kaleid (also `3537:1004`) is no longer taken for the white G7 Pro.
- Deleting `%PROGRAMDATA%\G7InputBridge` no longer stops the service from starting.
- Setup reports a failed driver or service configuration on its last page and in its exit code.
- An error from a slow start stayed on screen, the reason of a failed start was missing, notifications were not shown for a
  minimized window, and starting the app next to one started as administrator crashed.
- The lists in Settings have names for screen readers.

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

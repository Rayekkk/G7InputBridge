# Changelog

## 1.1.0 - 2026-12-27

- Support for the G7 Pro Wuchang edition on its receiver (`3537:10A8`) and its cable (`3537:10A7`), contributed by dGstone18
- Fixed a start that could stall for about five minutes at "Waiting for the controller service" while Windows listed controllers
- Fixed a preference that could jump back when it was changed while the start-up update check was still running
- A damaged `service.json` no longer keeps the controller service from starting; it is set aside and the defaults are used
- Closing the virtual controller is now time-limited as well, and one that is created too late is closed instead of staying next to the physical controller
- Setup reports a HidHide installer that hangs instead of waiting forever, and takes ownership of its data folder
- Opening the app while it is still closing now starts it again instead of doing nothing
- Scrolling the settings page no longer changes the value that was just chosen, and long check box texts wrap
- An in-app update waits for the app to close instead of asking you to close it
- The tray icon keeps updating after a display scaling change and appears even when the app starts before the taskbar
- Removed unused code and translated the remaining Dutch log messages

## 1.0.0 - 2026-11-30

First release of G7 InputBridge, a fork of [G7 Bridge](https://github.com/link007113/G7Bridge) by link007113 (based on 1.3.0-rc.2). It turns a GameSir G7 Pro into a virtual Steam Controller with gyro and all four extra buttons in Steam Input, over the 2.4 GHz receiver or the USB cable.

- Gyro with correct axes and scale, aligned to the accelerometer, smooth at the controller's 62.5 Hz, with a smoothing setting and a calibration wizard
- USB cable support and newer receivers
- Controller settings stored in the pad: polling rate, motor strength, sleep, dock light, wake on lift
- Pause with View + Menu, vibration strength, Polish, English and Dutch UI, built-in updater

It replaces G7 Bridge, so Steam sees a new controller and Steam Input layouts have to be set up again. Windows 11 24H2 or newer, x64 only. Bluetooth is not supported.

# Changelog

## Unreleased

- Support for the G7 Pro Wuchang edition on its receiver (`3537:10A8`) and its cable (`3537:10A7`), contributed by dGstone18
- Fixed a start that could stall for about five minutes at "Waiting for the controller service" while Windows listed controllers

## 1.0.0 - 2026-11-30

First release of G7 InputBridge, a fork of [G7 Bridge](https://github.com/link007113/G7Bridge) by link007113 (based on 1.3.0-rc.2). It turns a GameSir G7 Pro into a virtual Steam Controller with gyro and all four extra buttons in Steam Input, over the 2.4 GHz receiver or the USB cable.

- Gyro with correct axes and scale, aligned to the accelerometer, smooth at the controller's 62.5 Hz, with a smoothing setting and a calibration wizard
- USB cable support and newer receivers
- Controller settings stored in the pad: polling rate, motor strength, sleep, dock light, wake on lift
- Pause with View + Menu, vibration strength, Polish, English and Dutch UI, built-in updater

It replaces G7 Bridge, so Steam sees a new controller and Steam Input layouts have to be set up again. Windows 11 24H2 or newer, x64 only. Bluetooth is not supported.

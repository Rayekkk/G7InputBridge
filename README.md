<p><img src="docs/banner.png" alt="G7 InputBridge: GameSir G7 Pro as a virtual Steam Controller" width="100%"></p>

<div align="center">

[![Release](https://img.shields.io/github/v/release/Rayekkk/G7InputBridge?label=release&style=flat-square&logoColor=white&logo=github&color=C2410C)](https://github.com/Rayekkk/G7InputBridge/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/Rayekkk/G7InputBridge/total?label=downloads&style=flat-square&logoColor=white&color=15803D&logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAyNCAyNCIgZmlsbD0iI2ZmZiI%2BPHBhdGggZD0iTTkgMmg2djhoNWwtOCA4LTgtOGg1ek0zIDIwaDE4djJIM3oiLz48L3N2Zz4%3D)](https://github.com/Rayekkk/G7InputBridge/releases)
[![Last commit](https://img.shields.io/github/last-commit/Rayekkk/G7InputBridge?label=last%20commit&style=flat-square&logoColor=white&logo=git&color=0969DA)](https://github.com/Rayekkk/G7InputBridge/commits/main)
[![License](https://img.shields.io/badge/license-MIT-9A6700?style=flat-square&logoColor=white&logo=opensourceinitiative)](LICENSE)<br>
[![Tested on](https://img.shields.io/badge/tested_on-GameSir_G7_Pro-6E40C9?style=flat-square)](#requirements)
[![Windows 11 24H2 or newer](https://img.shields.io/badge/Windows-11_24H2%2B-0E7490?style=flat-square&logoColor=white&logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAyNCAyNCIgZmlsbD0iI2ZmZiI%2BPHBhdGggZD0iTTIgMmg5djlIMnpNMTMgMmg5djloLTl6TTIgMTNoOXY5SDJ6TTEzIDEzaDl2OWgtOXoiLz48L3N2Zz4%3D)](#requirements)

**Windows app that turns the GameSir G7 Pro into a virtual Steam Controller.** Steam Input gets the gyro, the four extra buttons, rumble and battery, over the 2.4 GHz receiver or the USB cable. No GameSir Nexus running, no firmware changes, no Developer Mode.

[Features](#features) · [Requirements](#requirements) · [Installation](#installation) · [Quick start](#quick-start) · [Common problems](#common-problems) · [Documentation](#documentation)

</div>

> [!IMPORTANT]
> **This is a fork** of [link007113/G7Bridge](https://github.com/link007113/G7Bridge), maintained separately by Rayek. link007113 built the core: the GIP vendor channel, the virtual Steam Controller path and the service design. G7 InputBridge has its own name, installer, Windows service and virtual controller, and replaces G7 Bridge rather than running next to it. Report problems [here](https://github.com/Rayekkk/G7InputBridge/issues), not in the original repository. See [what is different](docs/GUIDE.md#whats-different-from-the-original).

<table>
<tr>
<td align="center" width="50%"><a href="docs/screenshots/main.png"><img src="docs/screenshots/main.png" alt="Controller view: bridge status, Pause and Turn off, every button, both sticks, triggers and the gyro live"></a><br><a href="docs/GUIDE.md#controller-view">Controller view</a></td>
<td align="center" width="50%"><a href="docs/screenshots/settings.png"><img src="docs/screenshots/settings.png" alt="Settings: vibration, gyro smoothing, gyro calibration, settings stored in the controller, updates and diagnostics"></a><br><a href="docs/GUIDE.md#settings">Settings</a></td>
</tr>
</table>

## Features

| Feature | What you can do |
|---|---|
| **[Gyro you can aim with](docs/GUIDE.md#gyro-calibration-and-steam-settings)** | Aim with the gyro in Steam Input: correct axes and scale, smooth at the controller's 62.5 Hz, with **Gyro smoothing** and a calibration wizard |
| **[Extra buttons and Share](docs/GUIDE.md#controller-view)** | Bind L4, R4, L5, R5 and Share as separate inputs in Steam Input |
| **[Rumble and battery](docs/GUIDE.md#settings)** | Use both grip motors with **Vibration strength**, and see the battery in the window and the tray, with alerts at 20 % and 10 % |
| **[Stored in the controller](docs/GUIDE.md#settings)** | Set polling rate, motor strength, sleep timer, dock light and wake on lift without Nexus |
| **[Pause](docs/GUIDE.md#daily-use)** | Hold **View + Menu** for 2 s to give the controller back to games outside Steam |
| **[Updates](docs/GUIDE.md#updates)** | An optional daily check of this repository's releases, with the installer's SHA-256 checked |
| **[Languages](docs/GUIDE.md#using-g7-inputbridge)** | English, Polish and Dutch, following Windows or picked in **Settings** |

Minimizing the window keeps the bridge running; closing it stops the bridge and gives the controller back.

**Safety:** the bridge never flashes firmware and never changes button mappings. It writes only the settings stored in
the controller, one value at a time, and reads each back. After repeated virtual-output failures it releases the
physical controller. Uninstalling stops the service and removes its hiding rules; HidHide and the USB backend stay.

## Requirements

| Requirement | Details |
|---|---|
| **System** | Windows 11 24H2 or newer, x64 |
| **Controller** | **GameSir G7 Pro**, also the Wuchang edition, on its 2.4 GHz receiver or its USB cable. Tested on the G7 Pro White Trimode, firmware 2.5.1. Bluetooth and other GameSir models are not supported |
| **USB identities** | Receivers `3537:106B` and `3537:1004`, cable `3537:1003`, XInput mode `3537:100A`. Wuchang edition: receiver `3537:10A8`, cable `3537:10A7`. Amber Flame: receiver `3537:10C3` (not tested yet) |
| **Steam** | A Steam version with the Steam Controller (2026), and Steam Input enabled for the game |
| **Installed by Setup** | HidHide, HIDMaestro with usbip-win2, and Microsoft GameInput when it is missing. .NET is bundled |

Not checked yet: the final 1.1.0 on the Wuchang edition. Its contributor tested the support [before my later changes](docs/GUIDE.md#what-was-tested).

## Installation

1. Download `G7InputBridge-<version>-Setup-x64.exe` from [Releases](https://github.com/Rayekkk/G7InputBridge/releases/latest).
2. Exit G7 Bridge from the tray if you use it. Setup removes it first.
3. Run Setup. It needs administrator rights once, for the service and the drivers, and asks you to accept the Microsoft GameInput terms. Restart Windows if Setup asks.
4. Close GameSir Nexus, plug in the receiver or the USB cable, turn on the controller and open **G7 InputBridge**.

Setup is not code-signed, so Windows SmartScreen may warn on the first run: choose **More info → Run anyway**.

### Updating and uninstalling

- **Update:** when the app offers a new release, choose **Download and install**, or press **Settings → Updates → Check now**. Your settings and calibration stay.
- **Uninstall:** exit the app from the tray, then remove **G7 InputBridge** in Windows **Settings → Apps → Installed apps**. HidHide, the USB backend and your settings in `%PROGRAMDATA%\G7InputBridge` [stay](docs/GUIDE.md#uninstalling).

## Quick start

1. Open **G7 InputBridge** and wait until the top card says **Ready to play**.
2. In **Steam → Settings → Controller** you now see a **Steam Controller**.
3. Enable Steam Input for your game and bind the gyro, L4, R4, L5, R5 and Share in its layout.
4. Minimize the window to keep playing. Closing it stops the bridge and gives the controller back.

## Common problems

| What you see | What to do |
|---|---|
| **Waiting for the G7 Pro** | Turn the controller on, keep the receiver or cable plugged in, close Nexus |
| **Close GameSir Nexus…** | Exit Nexus completely, including its tray icon |
| Gyro or extra buttons do nothing in a game | Enable Steam Input for that game and bind them in its layout |
| Gyro drifts at rest | Run **Calibrate at rest**, then Steam's own calibration |
| A game outside Steam sees no controller | Pause the bridge (**View + Menu** for 2 s) or add the game to Steam |

More answers are in the [full guide](docs/GUIDE.md#troubleshooting). Still stuck? Use **Settings → Save diagnostics** and attach the file to a [new issue](https://github.com/Rayekkk/G7InputBridge/issues). It contains device IDs, so look through it before posting it.

## Documentation

- [Guide](docs/GUIDE.md): the [controller view](docs/GUIDE.md#controller-view), [settings](docs/GUIDE.md#settings), [daily use](docs/GUIDE.md#daily-use) and [troubleshooting](docs/GUIDE.md#troubleshooting)
- [Gyro calibration and Steam settings](docs/GUIDE.md#gyro-calibration-and-steam-settings): smoothing, calibration and recommended Steam Input values
- [What's different from the original](docs/GUIDE.md#whats-different-from-the-original) and [what was tested](docs/GUIDE.md#what-was-tested)
- [What setup installs](docs/GUIDE.md#what-setup-installs) and [how it works](docs/GUIDE.md#how-it-works): service, drivers, gyro reconstruction
- [Building from source](docs/GUIDE.md#development), [build details](docs/BUILD.md), [changelog](CHANGELOG.md)

## AI disclosure

Most of my changes were written by AI. What I tested, and what I haven't, is listed under [Requirements](#requirements), and every release is in the [changelog](CHANGELOG.md). I'm an IT engineer, I know what this code does, and I run it on my own hardware. Bugs are on me, not the AI.

## About this project

Released under the [MIT](LICENSE) license, which keeps the copyright of both G7 InputBridge (Rayek) and G7 Bridge (link007113). Bundled components keep their own licenses, listed in [DEPENDENCIES](DEPENDENCIES.md) and [NOTICE](NOTICE.md). Thanks to the [people and projects](docs/GUIDE.md#credits) it builds on. Not affiliated with or endorsed by GameSir, Valve, Microsoft or Nefarius.

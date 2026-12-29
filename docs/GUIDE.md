# G7 InputBridge guide

Everything that does not fit in the [README](../README.md). New here? Start with [Installation](../README.md#installation) and [Quick start](../README.md#quick-start).

**Use it:** [Every screen](#using-g7-inputbridge) · [Gyro](#gyro-calibration-and-steam-settings) · [Troubleshooting](#troubleshooting) · [Updates](#updates)<br>
**Go deeper:** [What's different](#whats-different-from-the-original) · [What was tested](#what-was-tested) · [What setup installs](#what-setup-installs) · [How it works](#how-it-works) · [Development](#development) · [Credits](#credits)

## What's different from the original

G7 Bridge proved the idea: a G7 Pro on its receiver can become a virtual Steam Controller, so Steam Input sees the back buttons and the gyro. G7 InputBridge keeps that core and builds on it, mostly to make the gyro usable for aiming and the controller configurable without Nexus.

### Gyro you can aim with
- **Correct axes and scale**: a flat turn of the controller is now yaw in Steam (it used to arrive as roll), at 14.29 counts per °/s (the sensor's ±2000 °/s range, confirmed with measured 360° turns) instead of an assumed 16, so a 360° turn is a 360° turn in Steam.
- **Aligned with the accelerometer**: the gyro is rotated by the measured 8.1° tilt, so turning and gravity agree in Player Space and World Space.
- **Smooth at 62.5 Hz**: the controller sends motion 62.5 times a second. Instead of holding each sample (a staircase you feel as jumps), the bridge moves to every new sample over one sample period and keeps the total rotation within 0.1 %.
- **Gyro smoothing setting**: 0 to 12 ms, default 4 ms.
- **Calibration wizard**: drift at rest and scale from three 360° turns, kept by the service, with the measured values as the default preset.

### More of the controller
- **USB cable support**: the controller on its cable (`3537:1003`) works like the receiver. With both plugged in, the bridge uses the one the controller is on.
- **Newer receivers**: the GIP identity `3537:1004` of the White Trimode dock.
- **Other editions**: every G7 Pro edition except the G7 Pro 8K, see [Supported editions](#supported-editions).
- **Controller settings stored in the pad**: polling rate, motor strength, sleep timer, dock light, wake on lift and firmware version, read and written the way Nexus does, each change read back to confirm it.
- **Faster input**: sticks are read every 2 ms (about 500 reports a second to Steam instead of 125), and standard buttons that your profile does not remap come from the Windows reading, 5 to 12 ms earlier.

### Easier daily use
- **Pause**: give the physical controller back to games without closing the app, from the window, the tray or by **holding View + Menu for 2 s**.
- **Vibration strength**: off, 25, 50, 75 or 100 %.
- **New interface**: WPF with the Windows 11 Fluent look, following light/dark mode and the accent colour; settings live in the main window; native tray icon with a status dot.
- **Polish UI** next to English and Dutch, with a language picker.
- **Built-in updater**: checks this repository's releases (about once a day, can be turned off) and verifies the installer's SHA-256 before running it.
- **Steam check**: the window tells you when Steam is not running.

### Reliability
- The physical controller is released after repeated virtual-output failures, input is neutralised after 500 ms of silence, and a timestamp overflow after about 10 days of uptime is fixed.
- The Windows pad keeps working when the vendor channel is denied; creating and closing the virtual controller is time-limited; rumble writes are retried instead of disabled; hiding records and settings are written atomically.
- Updated components: .NET 10.0.16, HIDMaestro 2.4.1, GameInput 4.1.315. The unused UsbDk/libusb transports are gone, and dropping WinForms and the WinRT projection makes the package about 60 MB smaller.

### Removed or changed
- The separate Dutch manual is gone; the README and this guide are the only manual. The Dutch interface stays.
- The tray icon is the app icon with a status dot instead of a battery drawing; the battery level is in the tray menu and the window.
- Steam sees G7 InputBridge as a **new controller**, so Steam Input layouts made with G7 Bridge have to be set up again.

## Using G7 InputBridge

| Feature | What you get |
| --- | --- |
| **Sticks, D-pad, buttons, triggers** | Forwarded to a virtual Steam Controller; triggers use the physical 256-step position |
| **L4, R4, L5, R5 and Share** | Independent inputs you can bind to anything in Steam Input |
| **Gyro and accelerometer** | Real degrees per second, aligned to the controller, smoothed without losing rotation |
| **Gyro calibration** | Drift at rest and scale from three flat 360° turns; reset to the preset at any time |
| **Controller settings** | Polling rate (250 / 500 Hz), motor strength, sleep after 5 / 10 / 20 min, dock light, wake on lift, firmware version |
| **Rumble** | Both grip motors, with adjustable strength and a 0.4 s test |
| **Battery** | In the window and the tray, with alerts at 20 % and 10 % |
| **Pause** | View + Menu for 2 s, or from the window or the tray; the controller then works in games directly |
| **Nexus aware** | While GameSir Nexus runs, the bridge steps aside and asks you to close it |
| **Updater** | Optional daily check of GitHub releases, SHA-256 verified |
| **Languages** | English, Polish and Dutch, following Windows or picked in Settings |

Not implemented: trigger vibration and trackpad haptics (the G7 Pro has no trackpads).

### Controller view

<a href="screenshots/main.png"><img src="screenshots/main.png" alt="Controller view: bridge status, Pause and Turn off, every button, both sticks, triggers and the gyro live" width="760"></a>

The top card shows what the bridge is doing, for example **Waiting for the G7 Pro** or **Ready to play**, with **Pause** and **Turn off**. Below it, the controller view shows what Steam receives from the virtual controller: every button, both sticks, the triggers, the four extra buttons **L4**, **L5**, **R5** and **R4**, and the gyro in degrees per second. **Last press** names the last button pressed. The battery level is in the top bar.

### Settings

<a href="screenshots/settings.png"><img src="screenshots/settings.png" alt="Settings: vibration, gyro smoothing, gyro calibration, settings stored in the controller, updates and diagnostics" width="760"></a>

- **Controller:** **Vibration strength**, **Gyro smoothing** and **Test rumble (0.4 s)**, which briefly vibrates both main motors.
- **Gyro calibration:** see [below](#gyro-calibration-and-steam-settings).
- **Stored in the controller:** polling rate, motor strength, sleep timer, dock light and wake on lift. These are kept by the controller itself.
- **Updates:** the installed version, the daily check and **Check now**.
- **Diagnostics:** **Save diagnostics** and **Open log folder**.

**Gyro calibration** and **Stored in the controller** are available while the bridge is active and the controller is on.

### Daily use

- **Minimize** keeps the bridge running; **closing the window** or **Exit G7 InputBridge** in the tray stops it and gives the controller back.
- **Start with Windows** starts the app in the tray when you sign in; turn it off in Settings if you only want the bridge now and then.
- **Pause** for games outside Steam, or add them to Steam as non-Steam games.
- While GameSir Nexus is open, the bridge releases the controller and waits until you close it.

## Gyro calibration and Steam settings

The G7 Pro measures motion **62.5 times a second**, on the receiver and on the cable alike. The bridge moves to every new sample over one sample period (16 ms) and then smooths by the **Gyro smoothing** setting. A 360° turn of the controller stays a 360° turn in Steam, within 0.1 %.

| Gyro smoothing | Feels like |
| --- | --- |
| **0 ms** | Fastest, a little rougher |
| **4 ms** (default) | Smooth and direct |
| **8 to 12 ms** | Steadiest, for relaxed single-player aiming |

At 62.5 Hz the gyro is good for single-player and casual aiming. By estimate (half a sample period of waiting, the ramp and the smoothing), it follows your hand roughly 15 to 20 ms later than a high-rate gyro would, so it is not meant for competitive multiplayer.

The preset values were measured on a G7 Pro: **14.29 counts per °/s** and an **8.1° gyro tilt**. Most people never need to change them. **Settings → Gyro calibration** offers:

- **Calibrate at rest**: lay the controller flat on a table and leave it for 2 seconds. It measures drift. Moving it restarts the measurement; nothing changes if it fails.
- **Measure scale (3 turns)**: lay the controller flat against a straight edge and turn it exactly 360° on the table, three times, holding it still for a second after each turn. **Apply** appears once the three turns agree within 1.5 %.
- **Reset to defaults**: back to the preset.

After any calibration, run Steam's own gyro calibration with the controller flat (**Steam → Settings → Controller → Calibration**), because Steam keeps its own drift values.

Recommended Steam Input gyro settings:
- **Pixels per 360°** for the same real-world sensitivity in every game;
- **Acceleration off**;
- **Player Space** (or World Space);
- small precision speed and dead zone, and little extra smoothing in Steam.

## Troubleshooting

| What you see | What to do |
| --- | --- |
| **Waiting for the G7 Pro** | Turn the controller on, keep the receiver or cable plugged in, close Nexus |
| **The G7 Pro is in a mode without gyro and extra buttons…** | See [Controller mode](#controller-mode) |
| **Close GameSir Nexus…** | Exit Nexus completely, including its tray icon |
| **More than one GameSir receiver or cabled controller…** | Unplug the one you do not use |
| **Ready, start Steam** | Start Steam; the virtual controller is ready |
| **The bridge cannot connect to the controller…** | Turn the controller off and on, or reconnect the receiver or cable; if it persists, use **Settings → Save diagnostics** |
| **HidHide is set up for another program…** | In HidHide Configuration Client, turn off the inverse application list; then turn on device hiding, or remove the devices listed there |
| **The bridge could not connect three times…** | Turn the controller off and on to retry; the physical controller works normally meanwhile |
| **The controller drivers are not ready…** | Restart Windows; if it persists, use **Settings → Save diagnostics** |
| **The physical controller is still hidden…** | Turn the bridge on once and off again |
| Gyro or extra buttons do nothing in a game | Enable Steam Input for that game and bind them in its layout |
| Gyro drifts at rest | Run **Calibrate at rest**, then Steam's calibration |
| **Ready, but Steam can see two controllers** | See [Two controllers in Steam](#two-controllers-in-steam) |
| Every button works twice in a game | The game opened the controller before the bridge hid it and Windows could not reconnect it. Turn the controller off and on (unplug and replug the cable), or restart the game. If Steam lists two controllers, see [Two controllers in Steam](#two-controllers-in-steam) |
| **XBOX Synthetic Gamepad Bus** shows Code 10 in Device Manager | A known [HidHide issue](https://github.com/nefarius/HidHide/issues/223); the bridge does not use that device |
| A game outside Steam sees no controller | Pause the bridge (View + Menu for 2 s) or add the game to Steam |
| Setup fails | Read `%PROGRAMDATA%\G7InputBridge\setup-error.txt` and the Inno Setup log in `%TEMP%` |

**Reporting a problem:** use **Settings → Save diagnostics** and attach the file to an [issue](https://github.com/Rayekkk/G7InputBridge/issues). It contains the app and Windows versions, the connected GameSir USB devices, the latest service log, device IDs and file paths, so look through it before posting it publicly.

### Two controllers in Steam

Steam's optional **Xbox Extended Feature Support** driver (`steamxbox.sys`) connects to the G7 Pro below HidHide. With Steam Input for Xbox controllers on, Steam then reads the physical controller next to the virtual one, and every button works twice. The app shows a notice while that driver is installed; it cannot tell whether Steam is using it.

1. In Steam, open **Settings → Controller** and uninstall **Xbox Extended Feature Support** (it can be under the advanced settings).
2. Restart Windows.
3. Turn the bridge and the controller on again.

Other Xbox controllers on the PC lose the extra features of that driver in Steam. On a PC with this problem, Steam stopped reading the receiver directly after these steps, and with 1.2.1 it listed only the virtual controller.

### Controller mode

The bridge needs the controller's Xbox (GIP) mode. The G7 Pro leaves it when the active profile uses 1000 Hz or keyboard and mouse bindings, or when GameSir's advanced driver mode (HID) is on. In Device Manager, that mode shows as `3537:6700` on the cable or `3537:6701` on the receiver, on every edition reported so far. Its native HID mode shows as `3537:1022`.

Try these shortcuts in order. The controller reconnects when the mode changes:

1. Hold **View + X** for 3 seconds. It switches between advanced and standard mode; [Bulwark](https://github.com/TheElevatedOne/bulwark/blob/main/REBUILD.md#usb-modes) confirmed it on the cable with firmware 2.5.5.
2. Hold **Xbox + Share** for 3 seconds. It switches between Xbox and XInput mode.
3. Hold **Xbox + M** for about 4 seconds, until the Xbox button blinks twice. It resets the USB identity.
4. Only if Device Manager shows `3537:1022`: hold **Share + Menu**, which switches that mode. It also resets the active profile's remaps and Shift layer.

Shortcuts 2 and 3 are from GameSir's [manual](https://gamesir.com/support/manuals/gamesir-g7-pro).

If the mode comes back, open GameSir Nexus, set the polling rate to 500 Hz or lower, remove keyboard and mouse bindings from the active profile, and close Nexus.

## Updates

The app checks for a new release once a day while it runs, also from the tray, and offers **Download and install**. You can also run a newer installer over the old one. Your settings and calibration are kept.

### Uninstalling

**Windows Settings → Apps → Installed apps → G7 InputBridge.** Exit the app first (**Exit G7 InputBridge** in the tray menu). Uninstall stops the service and removes the bridge's own hiding rules before deleting any file, and removes your Start with Windows entry. HidHide and the USB backend stay installed, because other programs may use them. Your settings and calibration in `%PROGRAMDATA%\G7InputBridge` and your app preferences in `%LOCALAPPDATA%\G7InputBridge` are kept.

## What was tested

I tested G7 InputBridge 1.0.0 on my GameSir G7 Pro White Trimode, firmware 2.5.1, on Windows 11:

- on its `1004` dock, on the USB cable and on the `100A` and `106B` receiver identities;
- sticks, buttons, triggers, the four extra buttons, Share, gyro and rumble in Steam Input;
- gyro calibration and the settings stored in the controller;
- **Start with Windows** and an update from the app.

A 1.1.0 test build also works on the same controller.

I tested a 1.2.0 test build on the same controller, now with firmware 2.4.3: buttons, gyro and rumble on the `1004` dock, switching from the dock to the cable and back, pause with View + Menu, and a Windows restart with the bridge on. Not checked on 1.2.0: the `100A` and `106B` receiver identities, and the dock and the cable connected at the same time.

The G7 Pro Wuchang edition was tested by its contributor, dGstone18, on its receiver (`10A8`) and its cable (`10A7`). That was before my later changes to it; 1.1.0 and newer are not checked on that edition yet.

The owner of a G7 Pro Tri-mode Amber Flame confirmed that 1.1.1 works on its receiver (`10C3`).

### Supported editions

| Edition | Receiver | Cable | Bridge tested |
| --- | --- | --- | --- |
| White | `3537:1004` | `3537:1003` | Yes |
| Wuchang: Fallen Feathers | `3537:10A8` | `3537:10A7` | By its contributor |
| Amber Flame (Orange) | `3537:10C3` | `3537:10C2` | By its owner, on the receiver |
| Dragon's Dogma 2, black and yellow | `3537:106B` | `3537:106A` | Receiver only |
| Shadow Ember | `3537:109C` | `3537:109B` | Not yet |
| Golden Ombre | `3537:10BB` | `3537:10BA` | Not yet |
| Zenless Zone Zero | `3537:105E` | `3537:105D` | Not yet |
| Sunset Boulevard | `3537:0924` | `3537:0923` | Not yet |
| Ocean Breeze | `3537:0926` | `3537:0925` | Not yet |
| Aimlabs | `3537:10DF` | `3537:10DE` | Not yet |
| Purple | `3537:10C1` | `3537:10BF` | Not yet |
| Silver | `3537:10F7` | `3537:10F6` | Not yet |
| Blue | `3537:10FA` | `3537:10F9` | Not yet |
| Black and red | `3537:0931` | `3537:0930` | Not yet |
| Black and pink | `3537:092F` | `3537:092E` | Not yet |
| Gradient Silver | `3537:10E3` | `3537:10E2` | Not yet |
| Gradient Pink | `3537:1021`, `3537:1085` | `3537:1019`, `3537:107D` by name | Not yet |
| Gradient Gray | `3537:090C` | `3537:090B` | Not yet |
| RuLong | `3537:0920` | `3537:091F` | Not yet |
| MechaBreak | `3537:10CC` | `3537:10CB` | Not yet |
| Any other G7 Pro | By name | By name | Not yet |

The IDs come from user reports, [PCGamingWiki](https://www.pcgamingwiki.com/wiki/Controller:GameSir_G7), [Deadband](https://github.com/broroeror/deadband) and, from Sunset Boulevard down and for the Amber Flame cable, the device table inside GameSir Nexus 2.6.7. Those names are the ones Nexus uses, so the shop name can differ. An edition outside the list, such as Yakuza: Like a Dragon, is recognized when Windows reports the name `GameSir-G7 Pro` and the compatible ID `USB\MS_COMP_XGIP10`. The G7 Pro 8K is a different controller and is not supported.

Bluetooth is not supported. Other GameSir models are not supported yet. The checks of the original G7 Bridge, up to 1.3.0-rc.2, are in its [VALIDATION.md](https://github.com/link007113/G7Bridge/blob/main/docs/VALIDATION.md).

## What setup installs

| Item | Details |
| --- | --- |
| **App** | `C:\Program Files\G7 InputBridge` |
| **Service** | `G7InputBridge`, runs as LocalSystem; local users may only query, start, stop and pause it and change the settings shown in the app |
| **Settings and logs** | `%PROGRAMDATA%\G7InputBridge` (`service.json` with the calibration, `service.log`, `status.json`); app preferences in `%LOCALAPPDATA%\G7InputBridge` |
| **HidHide** | Hides only the controller's legacy XInput/HID devices while the bridge is active, so games do not see two controllers; the bridge removes its own rule when it stops |
| **HIDMaestro + usbip-win2** | Creates the virtual Steam Controller |
| **Microsoft GameInput** | Installed only when the PC does not have it |

The bridge never flashes firmware and never changes button mappings. It writes only the controller settings listed above, and only when you change them. The only network access is the optional update check.

## How it works

### From the controller to Steam

The G7 Pro connects to Windows as an Xbox (GIP) device, on the receiver and on the cable. The bridge's service opens the controller through Microsoft GameInput and the GameSir vendor channel, keeps the vendor session alive and reads the controller's own telemetry report: sticks, raw buttons, triggers, battery and the 6-axis IMU. It builds one input state from that and from the Windows reading, and sends it to a virtual Steam Controller (2026 model) created by HIDMaestro. Steam Input then treats the G7 Pro like a Steam Controller, extra buttons and gyro included.

While the bridge is active, HidHide hides the controller's legacy XInput/HID devices from games, so they do not see the same controller twice. HidHide does not close a connection that is already open, so a controller that was on before the bridge is reconnected once, as if you unplugged it and plugged it in. Pause, Exit, Nexus or a failed connection removes that rule again.

### Gyro reconstruction

The IMU delivers a new sample every 16 ms. Sending it as it comes would turn every sample into a small jump. The bridge instead ramps from the previous sample to the new one over one sample period and follows it with a short first-order lag (the **Gyro smoothing** value). The ramp has an exact closed form, so the area under the rate curve, which is the rotation Steam integrates, matches the controller's own to within 0.1 %. The raw readings are corrected for drift, scaled to degrees per second and rotated by the measured tilt before they reach Steam.

### Controller settings

Polling rate, motor strength, sleep timer, dock light and wake on lift live in the controller, not in the bridge. The bridge reads them over the vendor channel, writes one value at a time and reads it back to confirm. Only the documented values are allowed. 1000 Hz polling is left to Nexus, because it changes how the receiver appears in Windows and the gyro stays at 62.5 Hz anyway.

## Development

You need Windows x64, PowerShell, the .NET 10 SDK, the MSVC x64 build tools, Windows SDK 10.0.26100 or newer with C++/WinRT, and Inno Setup 6.7.3.

```powershell
./Restore-Vendor.ps1
./Build.ps1 -RunUnitTests
./Build-Installer.ps1 -RunUnitTests
```

`Restore-Vendor.ps1` downloads HIDMaestro and checks its hashes, `Build.ps1` builds the app and runs the offline tests (output in `artifacts/package`), and `Build-Installer.ps1` compiles the installer into `artifacts/installer` without running it. Details are in [BUILD.md](BUILD.md).

## Credits

- **[link007113](https://github.com/link007113)** and [G7 Bridge](https://github.com/link007113/G7Bridge) - the project this fork is based on: the GIP vendor channel, the virtual Steam Controller path and the service design.
- **[HIDMaestro](https://github.com/hifihedgehog/HIDMaestro)** by hifihedgehog - the virtual Steam Controller.
- **[Nefarius](https://github.com/nefarius)** and HidHide - hiding the physical controller from games.
- **[g7ctl](https://github.com/questionablesyntax/g7ctl)** - the documented G7 Pro vendor protocol, telemetry layout and controller settings.
- **[gamesir-linux-tools](https://github.com/broroeror/gamesir-linux-tools)** - G7 Pro button fields and the dock sleep timer.
- **Valve** and [SDL](https://github.com/libsdl-org/SDL) - the Steam Controller report layout and sensor scaling.

Component licences are listed in [DEPENDENCIES.md](../DEPENDENCIES.md), and the GameInput redistribution terms are in [NOTICE.md](../NOTICE.md).

GameSir, Steam, Steam Controller, Xbox and Windows are trademarks of their respective owners.

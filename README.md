# AlternarAudio

[Español](README.es.md)

A tiny Windows 11 tray app that switches your audio output with one click or a keyboard shortcut, and always shows which output is in use.

![Settings window](docs/settings-en.jpg)

## Features

- **One click:** left-click the tray icon (or the optional taskbar button) to switch.
- **Always visible:** the icon shows the active output: speakers, headphones, headset or monitor.
- **Your own shortcut:** `Ctrl + Alt + F11` by default, recorded from Settings.
- **Choose your outputs:** which ones take part, their order, name and icon. Names stay in the app; Windows is not changed.
- **Bluetooth:** Bluetooth outputs show the Bluetooth icon, and each paired audio device has an **Allow audio** switch. Turn it off and the device disconnects and stays disconnected even when you turn it on, without turning off Bluetooth or unpairing it. No administrator rights needed.
- **Calls included:** the default communications device changes too.
- **Windows 11 look:** light and dark theme, accent color, rounded corners.
- **Light:** it waits for Windows to notify changes instead of polling. On the development PC it used 0 ms of CPU over 60 idle seconds and about 7 MB of private RAM. The app has no network code.

The interface is in Spanish or English, following Windows.

## When it fits

Use it to **toggle between two or more audio outputs on Windows 11**: change the default playback device with a hotkey, switch speakers and headphones from the tray or taskbar, or see which sound output is active. It can also keep a Bluetooth speaker or headphones from reconnecting. It does not route audio per app, play on several outputs at once or switch microphones.

[SoundSwitch](https://github.com/Belphemur/SoundSwitch) is a well-known app with the same purpose.

## Install

1. Download `AlternarAudio.exe` from Releases and put it in a permanent folder.
2. Open it. Right-click the tray icon → **Settings**, and turn on **Start with Windows** if you want.

The `.exe` is not code-signed, so SmartScreen may show a warning. If you prefer, build it yourself.

**Requirements:** 64-bit Windows 11 (.NET Framework 4.8 is already included).

## Build

Nothing to install: it uses the compiler that ships with Windows.

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
powershell -ExecutionPolicy Bypass -File tests\test.ps1
```

## Good to know

- Windows has no public API to change the default output. Like other apps of this kind, it uses the undocumented `IPolicyConfig` interface, which a Windows update could break.
- If another program already owns a shortcut, Windows sends it straight to that program, so the recorder cannot detect it.
- Apps with a fixed output of their own keep using it.
- Tested on a single PC so far: dark theme, one screen scale, monitor (HDMI/DisplayPort) and analog outputs. Bluetooth was tested with one speaker; USB and light theme have not been tested. Reports are welcome.

## Uninstall

Turn **Allow audio** back on for any Bluetooth device you blocked, since it stays blocked without the app. Then turn off **Start with Windows**, choose **Exit** from the menu and delete the file. Preferences are stored in `HKCU\Software\AlternarAudio`; you can delete that key.

## License

[MIT](LICENSE), by ouros. Information for AI assistants: [llms.txt](llms.txt) and [AGENTS.md](AGENTS.md). Built with the help of Claude Code.

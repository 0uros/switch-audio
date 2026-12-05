# AGENTS.md

Windows 11 tray app that switches the default audio output. C# WinForms on .NET Framework 4.8, compiled with the `csc.exe` that ships with Windows: **C# 5 syntax only** (no `?.`, `$""`, `nameof`, expression-bodied members), no NuGet packages, no SDK.

## Build and test

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
powershell -ExecutionPolicy Bypass -File tests\test.ps1
```

Close the running app before building, or the `.exe` is locked. Tests load the built `.exe`, so build first; they exit with 1 on failure. They cover rotation, profile saving and hotkeys, not the UI or the audio devices.

## Code map

- `AlternarAudio.cs`: Core Audio interop and `IPolicyConfig`, `Audio`, `Ui`, `Osd`, `Flyout`, `TaskButton`, `App` (tray icon, hotkey, menu).
- `Perfiles.cs`: `Dev`, `Profile`, `Rotation`, `Hotkey`, `Config` (preferences in `HKCU\Software\AlternarAudio`), `L.T(es, en)` (translations).
- `Bluetooth.cs`: `Bt` lists paired audio devices and blocks or allows their audio services (`BluetoothSetServiceState`, no admin rights).
- `Ajustes.cs`: `SettingsForm` and its controls.

## Rules

- Bluetooth outputs are saved by `Profile.Id` = `BT:address:bus`, because Windows gives them a new endpoint id when their audio reconnects. Use `Profile.Endpoint` to talk to Windows.
- Every visible text goes through `L.T("español", "English")`.
- Device changes arrive through `IMMNotificationClient`; do not poll.
- Do not add network code or dependencies.
- Keep support for dark and light theme.
- Keep `README.md`, `README.es.md` and `llms.txt` in sync when features or limits change.

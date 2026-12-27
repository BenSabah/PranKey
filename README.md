<p align="center">
  <img src="Assets/logo.png" alt="PranKey logo" />
</p>

# PranKey

A lean, zero-install Windows background utility (**.NET Framework 4.8**, built into Windows 10/11) that hooks global keystrokes and occasionally plays subtle typing pranks.

## Features

- Runs silently in the Windows system tray with no startup window.
- Single tiny `.exe` with **no external dependencies** and no .NET install prompt on Windows 10/11.
- Intercepts keystrokes globally using a low-level Win32 keyboard hook (`WH_KEYBOARD_LL`).
- Only affects regular printable characters on whichever keyboard layout is active (`MapVirtualKeyEx` / `GetKeyboardLayout`), skipping dead keys, control keys, and any modifier combination (`Shift`, `Ctrl`, `Alt`, `Win`, `AltGr`).
- Three toggleable pranks (picked at random on each trigger, defaulting to every **50–70** keys):
  - **Repeat key** *(on by default)* — double-taps the pressed key.
  - **Miss key** — swallows the keypress so it appears not to register.
  - **Nearby key typo** — swaps the key for a random adjacent physical key (e.g. `e` → `r`).
- Ignores injected events (`LLKHF_INJECTED`) and its own `dwExtraInfo` marker to avoid feedback loops.
- Persists settings in the Windows Registry at `HKEY_CURRENT_USER\Software\NextHex\Prankey`.

## Build & Run

```powershell
dotnet build PranKey.sln -c Release
```

Output executable: `PranKey\bin\Release\net48\PranKey.exe`

Double-click or right-click the **PranKey** tray icon to open **Show Controls**, **Pause / Start**, or **Exit**.

## Releases

Tagged commits (`v*`) trigger `.github/workflows/release.yml` to build the `net48` Release `.exe` with `Assets/icon.ico` and attach it to a GitHub Release.

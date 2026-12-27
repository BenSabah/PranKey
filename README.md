<p align="center">
  <img src="Assets/logo.png" alt="PranKey logo" />
</p>

# PranKey

A lean, zero-install Windows background utility (**.NET Framework 4.8**, built into Windows 10/11) that hooks global keystrokes and occasionally plays subtle typing pranks.

## Features

- Runs silently in the Windows system tray with no startup window (single-instance enforced via a named mutex).
- Single tiny `.exe` with **no external dependencies**, system DPI awareness (`app.manifest`), and no .NET install prompt on Windows 10/11.
- Intercepts keystrokes globally using a low-level Win32 keyboard hook (`WH_KEYBOARD_LL`).
- Type **`prankey`** anywhere (case-insensitive, supports `Shift` and `Backspace`) to pause or resume pranking on the fly—even while paused.
- Only affects regular printable characters on whichever keyboard layout is active (`MapVirtualKeyEx` / `GetKeyboardLayout`), skipping dead keys, control keys, and any modifier combination (`Shift`, `Ctrl`, `Alt`, `Win`, `AltGr`).
- Three toggleable pranks (picked at random on each trigger, defaulting to every **50–70** keys):
  - **Repeat key** *(on by default)* — double-taps the pressed key.
  - **Miss key** — swallows the keypress so it appears not to register.
  - **Nearby key typo** — swaps the key for a random adjacent physical key (e.g. `e` → `r`).
- Ignores injected events (`LLKHF_INJECTED`) and its own `dwExtraInfo` marker to avoid feedback loops.
- Tracks overlapping suppressed keys cleanly (including `WM_SYSKEYUP`), keeps the counter armed when **Nearby** is the only enabled mode and hits an unmapped key, and falls back randomly between remaining modes otherwise.
- Persists settings in the Windows Registry at `HKEY_CURRENT_USER\Software\NextHex\Prankey` (written on change with clamped fallbacks on load).

## Build & Run

```powershell
dotnet build PranKey.sln -c Release
```

Output executable: `PranKey\bin\Release\net48\PranKey.exe`

Double-click or right-click the **PranKey** tray icon to open **Show Controls**, **Pause / Start**, or **Exit**—or simply type **`prankey`** anywhere to toggle it on/off.

## Releases

Tagged commits (`v*`) trigger `.github/workflows/release.yml` to build the `net48` Release `.exe` with `Assets/icon.ico` and attach it to a GitHub Release.

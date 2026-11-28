# Changelog

All notable changes to OrchidUI are recorded here. Versions follow [Semantic Versioning](https://semver.org/).

## 1.0.2 (2026-11-28)

- Fixed the window being see-through on Windows 10, and on Windows 11 with transparency effects turned off. The Mica tint now only goes on when Windows actually draws Mica behind it; otherwise the window uses the theme's solid background.

## 1.0.1 (2026-11-28)

- Fixed the window not opening on some Windows PCs ("Could not create the session file for orchid-host: Object reference not set to an instance of an object"). A leftover `Software\Wine` registry key made OrchidUI think it was running under Wine. Wine is now detected from Wine's own `ntdll.dll` instead.
- Under Wine, the Wine version now shows in the log instead of "unknown".
- If no session folder can be found under Wine, the log now says to set `ORCHIDUI_SESSION_DIR` instead of showing an error that doesn't explain anything.

## 1.0.0 (2026-10-28)

First release.

- `OrchidUI.dll` for Streamer.bot C# actions, with text, choice, number, duration, colour, list, table, file, folder and image fields, buttons, conditions, validation and auto-save.
- `orchid-host`, which draws the window natively on Windows (x64), Linux (x64 and arm64) and macOS (Apple Silicon), including when Streamer.bot runs under Wine.
- Six themes, theme files and full window customisation.
- Import, export and reset to defaults from the window, plus dialogs and toasts from your code.
- `orchid-host --watch` for Wine versions with a broken `start /unix`.
- `orchid-sandbox` and `build/testkit.sh` for testing without Streamer.bot.

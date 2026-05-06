<p align="center">
  <img src="Assets/Square44x44Logo.altform-unplated_targetsize-256.png" width="80" alt="autoclick. logo" />
</p>

<h1 align="center">autoclick.</h1>

<p align="center">
  A simple yet powerful native automation tool designed with WinUI 3 and .NET 8.
</p>

<p align="center">
  <a href="#features">Features</a> &middot;
  <a href="#install">Install</a> &middot;
  <a href="#build">Build</a> &middot;
  <a href="#license">License</a>
</p>

---

## Features

- **Simple clicker** — single, double, or hold clicks with left/right/middle button support
- **Interval or CPS** — set click speed in milliseconds or clicks-per-second with precise high-resolution timing
- **Sequences** — build ordered multi-position click sequences with drag-to-reorder
- **Block editor** — visual block-based automation with click, delay, loop, conditional, and UI Automation blocks
- **UI Automation** — target specific UI elements by name or AutomationId using FlaUI, with a live element picker overlay
- **Global hotkeys** — fully configurable start/stop, pause, emergency stop, and position lock keybinds
- **Always-on-top** — pin the window above everything with one click
- **Status overlay** — compact floating overlay showing live click count and CPS while running
- **Profiles** — save, load, export, and import configurations as shareable `.acprofile` files
- **Lightweight** — single external dependency (FlaUI.UIA3), native Win32 interop for mouse input and hotkeys

## Requirements

- Windows 10 19041+ or Windows 11
- [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Windows App SDK 2.0 Runtime](https://learn.microsoft.com/windows/apps/windows-app-sdk/downloads)

## Install

Grab the latest MSIX package from [Releases](../../releases), or build from source.

## Build

```
git clone https://github.com/cryptofyre/autoclick.git
cd autoclick
dotnet build
```

To run:

```
dotnet run
```

## Tech

| | |
|---|---|
| **Framework** | WinUI 3 / Windows App SDK 2.0 |
| **Runtime** | .NET 8 |
| **UI Automation** | FlaUI.UIA3 |
| **Mouse input** | Win32 `SendInput` via P/Invoke |
| **Hotkeys** | Win32 `RegisterHotKey` + `SetWindowSubclass` |
| **Persistence** | `System.Text.Json` to `%LocalAppData%\autoclick` |
| **Packaging** | MSIX |

## License

[AGPL-3.0](LICENSE.txt) &copy; cryptofyre 2026

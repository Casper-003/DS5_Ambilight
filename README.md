# DS5 Ambilight

A lightweight Windows background app that reads the dominant color from your screen and maps it to the DualSense (PS5) controller lightbar in real time.

Built with C# and WinUI 3.

![screenshot](docs/screenshot.png)

## Features

- Real-time screen color capture → DualSense lightbar
- Android Palette-style color algorithm (K-means + Vibrant scoring)
- Scene change detection to avoid unnecessary updates
- Per-channel RGB gain sliders (compensate for LED brightness differences)
- Auto-yields control when a lightbar-aware game is running
- Runs in the system tray, minimal UI

## Requirements

- Windows 10 (19041+) or Windows 11
- DualSense controller connected via USB
- [Windows App SDK Runtime](https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/downloads)

## Usage

1. Connect your DualSense via USB
2. Launch `DS5Ambilight.exe`
3. The app runs in the system tray — right-click the icon to open settings or exit
4. Adjust brightness, smoothing, and RGB gain sliders as needed
5. Click **Save** to persist settings

## Lightbar-aware games

When any of the following processes are detected, the app automatically releases control of the lightbar:

- Returnal, God of War, Death Stranding, Horizon Forbidden West, Demon's Souls, Ratchet & Clank, Astro's Playroom

You can edit the list in `ds5_ambilight_config.json`.

## Building

Requirements: Visual Studio 2022, .NET 8 SDK, Windows App SDK

```
git clone https://github.com/Casper-003/DS5_Ambilight.git
cd DS5_Ambilight
start DS5Ambilight\DS5Ambilight.sln
```

Build and run from Visual Studio (x64, Debug or Release).

## License

MIT

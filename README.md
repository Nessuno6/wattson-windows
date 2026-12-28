# Wattson for Windows

A lightweight Windows system-tray power, battery, USB-C, and Thunderbolt / USB4 monitor — a Windows port of [Wattson for macOS by TheFilip](https://github.com/TheFilipcom4607/wattson) (MIT).

## Features

- **Live Power & USB-C Load Monitoring**: Real-time battery flow, total USB-C power draw (system load + battery charging when plugged in), CPU/iGPU/DRAM RAPL energy breakdown, NVIDIA GPU power via NVML, and live wattage sparkline.
- **CPU Throttling & Power Modes**: Tracks live CPU clock, thermal zones, Windows performance limits, active power plan, energy saver, and effective power mode.
- **USB / USB-C / Thunderbolt 4 / USB4 Diagnostics**: Inspects connected USB hubs, devices, negotiated link speeds, USB-C alternate modes (DisplayPort, Billboard), USB4 host/device routers, and warns on link bottlenecks or faults without falsely flagging Thunderbolt 4 ports as USB 2.0-only.
- **External Displays & Storage**: Lists connected monitors (resolution, refresh rate, color depth, data rate) and mounted removable volumes with safe eject.
- **Crisp HiDPI Tray & Panel UI**: Per-Monitor V2 DPI-aware custom-rendered flyout panel, light/dark theme support, customizable tray icons (wattage, battery level, battery flow, dual icons), and tray notices.
- **Built-in Auto-Updater**: Checks GitHub Releases automatically every 24 hours (and manually from the tray menu or Settings), displays release notes, and downloads/installs updates seamlessly.

## Requirements

- Windows 10 / Windows 11 (x64)
- [.NET 9 Desktop Runtime (x64)](https://dotnet.microsoft.com/download/dotnet/9.0)

## Building from Source

```powershell
dotnet build Wattson.sln -c Release
```

To publish a portable release folder:

```powershell
dotnet publish src/Wattson/Wattson.csproj -c Release -r win-x64 --no-self-contained -o dist/Wattson
```

## License

MIT — see [LICENSE](LICENSE). Original macOS app by [TheFilip](https://github.com/TheFilipcom4607/wattson).

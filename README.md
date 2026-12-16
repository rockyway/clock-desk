<img src="docs/design/logo.png" width="96" alt="">

# ZoneFloat

A small floating Windows widget that shows the time in several cities at once. It stays on top of other
windows, including windowed Remote Desktop sessions, and works offline.

![Digital clocks](docs/design/screenshot-digital.png)

![Analog clocks](docs/design/screenshot-analog.png)

## Use it

Run `ZoneFloat.exe`. Keep the DLLs next to it. Nothing needs installing, and it needs no administrator rights.

- **Add a clock:** press `+`, type a city (`lon`, `saigon`, `london canada`, `japan`), and press Enter.
- **Move it:** drag it anywhere. It remembers the spot, and returns there when a disconnected monitor comes back.
- **Resize it:** hold Ctrl and turn the mouse wheel.
- **Change a clock:** right-click it to change its city, colour or analog face, or to move or remove it.
  Rename clocks in Settings.
- **Mark where you are:** right-click a clock and choose "I am here (main clock)". It gets a pin, and the other
  clocks then show "Tomorrow", "Yesterday" and hours ahead or behind compared with it, not with the computer.
- **Day or night:** a sun means 06:00 to 18:00 there, and a moon means night.
- **Show the buttons:** they appear while the mouse is over the widget. To keep the title bar visible, change
  it in Settings under Behavior.
- **Find it again:** closing the widget keeps it in the system tray. Click the tray icon, or run the exe again.

| Shortcut | Action |
|---|---|
| Ctrl+N | Add clock |
| Ctrl+, | Settings |
| Ctrl+T | Always on top |
| Ctrl+D | Digital or analog |
| Ctrl+M | Compact mode |
| Esc | Close the dialog |

Showing seconds uses more CPU, because the clocks redraw every second instead of every minute. You can turn
seconds off in Settings under Appearance.

Settings are stored in `%LOCALAPPDATA%\ZoneFloat\settings.json`. "Start with Windows" is a per-user registry
entry. ZoneFloat collects no data and never uses the network.

Windows cannot show the widget above a full-screen Remote Desktop session reliably. Run ZoneFloat inside the
remote session as well, or use a windowed session.

## Build it

You need the .NET 10 SDK and the Visual Studio C++ build tools ("Desktop development with C++").

```powershell
dotnet test
.\tools\publish.ps1   # Native AOT build: artifacts\win-x64 and artifacts\ZoneFloat-win-x64.zip
```

To run a development build without touching your real settings, set `ZONEFLOAT_DATA` to another folder first.

To refresh the city list, download `cities5000.txt`, `countryInfo.txt` and `admin1CodesASCII.txt` from
[GeoNames](https://download.geonames.org/export/dump/) and run `python tools/build_cities.py <folder>`.

## Licences

City data © [GeoNames](https://www.geonames.org), CC BY 4.0. See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

ZoneFloat: a Windows desktop widget showing a team's local times. C# / .NET 10 / Avalonia 12, compiled with Native AOT. Code-built UI (no XAML). Solution: `ZoneFloat.slnx`; app in `src/ZoneFloat`, xUnit tests in `tests/ZoneFloat.Tests` (a single `CoreTests.cs`). `src/ZoneFloat` exposes internals to the tests.

Needs the .NET 10 SDK and the Visual Studio C++ build tools (for AOT).

## Commands

```powershell
dotnet test                                   # all tests
dotnet test --filter "FullyQualifiedName~Name" # a single test
.\tools\publish.ps1                           # AOT build + Velopack MSI/update files in artifacts\installer
.\tools\publish.ps1 -Sign                     # Azure Trusted Signing; needs signing\.env + metadata.json (gitignored, never commit)
python tools/build_cities.py <folder>         # rebuild Assets/cities.tsv.gz from GeoNames dumps
python tools/build_icon.py                    # regenerate icon/logo (needs Pillow); edit SPECS, not outputs
```

No linter is configured. See `docs/guides/development.md` for update-testing against a local feed.

Run a test copy alongside your everyday install by setting `ZONEFLOAT_DATA` to an empty folder before launching; otherwise settings go to `%APPDATA%\ZoneFloat\settings.json`.

## Architecture

- `App.cs` owns settings, tray icon and the single `WidgetWindow`. A second launched copy signals the first (`ShowRequested` wait handle) and exits.
- `Models/AppSettings.cs` is the persisted state; `Services/SettingsStore.cs` loads/saves it (saves are debounced by a 400 ms timer in `App`).
- `Services/` holds non-UI logic: `ClockService` (time zones, day difference vs. the "I am here" reference zone, fixed 06:00–18:00 day/night), `CitySearch` (offline search over the embedded `cities.tsv.gz`, ~65k cities), `UpdateService` (Velopack, feed URL baked in as assembly metadata `UpdateFeed`), `WindowsBehind` (detects windows behind the widget for the see-through mode), `ChimeService` (hourly chime through `PlaySound`; `ChimeSound` synthesizes it, no audio files), `StartupRegistration`, `Placement`, `MemoryTrimmer`.
- `UI/` is all code: `WidgetWindow`, `ClockCell`, `AnalogFace` (nine faces, largest file), `SettingsWindow`, `AddClockWindow`, `TitleBarTabs`/`Segments` (custom controls), `Theme.cs` (palette; colors documented in `docs/design/README.md` with contrast ratios).
- `site/` is the static marketing website, deployed by `.github/workflows/pages.yml` on pushes touching `site/**`.

## Gotchas

- Settings must stay in `%APPDATA%\ZoneFloat`. Never move them under `%LOCALAPPDATA%`: uninstalling the MSI deletes `%LOCALAPPDATA%\<packId>` and `%LOCALAPPDATA%\ZoneFloat`.
- Native AOT: avoid reflection-based patterns (e.g. reflection JSON serialization, runtime XAML loading).
- Zones Windows can't map are handled by the `Equivalents` table in `ClockService`.
- Release version lives in `<Version>` in `src/ZoneFloat/ZoneFloat.csproj` (`publish.ps1` reads it). Never use `-UpdateFeed`/`-PackId` for a real release.
- `bin/`, `obj/` and `artifacts/` contain build output; ignore them when searching.

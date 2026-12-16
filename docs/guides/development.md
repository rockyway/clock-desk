# Development guide

You need the .NET 10 SDK and the Visual Studio C++ build tools ("Desktop development with C++").

```powershell
dotnet test
.\tools\publish.ps1
```

`publish.ps1` makes the Native AOT build in `artifacts\app` and packs it with [Velopack](https://docs.velopack.io) into
`artifacts\installer`:

- `PMTLabs.ZoneFloat-win.msi`, the installer people download. It installs for the current user, in
  `%LOCALAPPDATA%\PMTLabs.ZoneFloat`.
- `PMTLabs.ZoneFloat-win-Setup.exe`, the same installer as a single exe, published next to the MSI.
- `PMTLabs.ZoneFloat-<version>-full.nupkg` and `releases.win.json`, which installed copies use to update themselves.
  Every release on GitHub needs them.

Settings are in `%APPDATA%\ZoneFloat`. Never move them to `%LOCALAPPDATA%\ZoneFloat`: uninstalling the MSI deletes the
folder named after the app's title there, as well as the install folder.

## Sign a release

`.\tools\publish.ps1 -Sign` signs the app and the installer with Azure Trusted Signing, and stops if a file isn't
validly signed. It needs:

- `signing\.env` with `AZURE_CLIENT_ID`, `AZURE_CLIENT_SECRET` and `AZURE_TENANT_ID`
- `signing\metadata.json` with the endpoint, account and certificate profile

Git ignores the `signing` folder. Never commit it.

## Test an update

Build two versions with a test pack ID and a local folder as the feed. Use absolute paths.

```powershell
$feed = "$PWD\artifacts\testfeed"
.\tools\publish.ps1 -PackId PMTLabs.ZoneFloatTest -Version 0.9.1 -UpdateFeed $feed -Installer $feed
# Install the MSI from that folder and start it with ZONEFLOAT_DATA set, then:
.\tools\publish.ps1 -PackId PMTLabs.ZoneFloatTest -Version 0.9.2 -UpdateFeed $feed -Installer $feed
```

Choose **Check now** in Settings, under Behavior. An installed copy takes over the "Start with Windows" entry, so set it
back when you're done.

## Run a test copy

Set `ZONEFLOAT_DATA` to an empty folder before you start the app. The copy then keeps its settings there and runs
alongside the ZoneFloat you use every day. Without it, settings go to `%APPDATA%\ZoneFloat\settings.json`.

To test something that depends on the time, such as the hourly chime, also set `ZONEFLOAT_NOW` to a time of day on this
computer. The copy starts at that time and its clocks run on from there:

```powershell
$env:ZONEFLOAT_DATA = "$env:TEMP\zonefloat-test"
$env:ZONEFLOAT_NOW = '14:59:50'   # three o'clock comes after 10 seconds
dotnet run --project src\ZoneFloat
```

"Start with Windows" is a registry entry for the current user, so a test copy shares it with your everyday one.

## Update the city list

Download `cities5000.zip` (and extract it), `countryInfo.txt` and `admin1CodesASCII.txt` from
[GeoNames](https://download.geonames.org/export/dump/) into one folder, then run:

```powershell
python tools/build_cities.py <folder>
```

## Artwork and screenshots

The icon, colors and clock faces are described in [docs/design](../design/README.md). Screenshots are in
[docs/assets/screenshots](../assets/screenshots/README.md).

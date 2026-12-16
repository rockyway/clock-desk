# Development guide

You need the .NET 10 SDK and the Visual Studio C++ build tools ("Desktop development with C++").

```powershell
dotnet test
.\tools\publish.ps1
```

`publish.ps1` makes the Native AOT build in `artifacts\win-x64` and packs it as `artifacts\ZoneFloat-win-x64.zip`.
Close ZoneFloat first, or pass `-Output <folder>` to build somewhere else. The zip goes next to that folder.

## Sign a release

`.\tools\publish.ps1 -Sign` signs the exe and any unsigned DLL with Azure Trusted Signing before packing, and stops if
a file isn't validly signed. It needs:

- `signing\.env` with `AZURE_CLIENT_ID`, `AZURE_CLIENT_SECRET` and `AZURE_TENANT_ID`
- `signing\metadata.json` with the endpoint, account and certificate profile
- the Windows SDK, for `signtool`
- the Velopack tool, which includes Azure's signing library: `dotnet tool install -g vpk`

Git ignores the `signing` folder. Never commit it.

## Run a test copy

Set `ZONEFLOAT_DATA` to an empty folder before you start the app. The copy then keeps its settings there and runs
alongside the ZoneFloat you use every day. Without it, settings go to `%LOCALAPPDATA%\ZoneFloat\settings.json`.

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

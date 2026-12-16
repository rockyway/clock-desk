<#
Builds ZoneFloat with Native AOT and packs the installer and update files into artifacts\installer.
-Sign needs the signing folder; see docs/guides/development.md.
-UpdateFeed and -PackId are for testing updates from a local folder. Never use them for a release.
#>
param([switch]$Sign, [string]$Version, [string]$UpdateFeed, [string]$PackId = 'PMTLabs.ZoneFloat', [string]$Installer)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
Set-Location $root
# The AOT linker finds the C++ tools through vswhere.exe.
$env:PATH += ";${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer"
if (-not $Version) { $Version = ([xml](Get-Content 'src\ZoneFloat\ZoneFloat.csproj')).SelectSingleNode('//Version').InnerText }
if (-not $Installer) { $Installer = 'artifacts\installer' }
$app = "artifacts\app\$PackId"
if (Test-Path $app) { Remove-Item $app -Recurse -Force }
$publish = 'publish', 'src\ZoneFloat', '-c', 'Release', '-r', 'win-x64', '-o', $app, "-p:Version=$Version"
if ($UpdateFeed) { $publish += "-p:UpdateFeed=$UpdateFeed" }
dotnet @publish
if ($LASTEXITCODE) { exit $LASTEXITCODE }

# The pack ID is also the install folder under %LOCALAPPDATA%, and Velopack empties that folder when it
# uninstalls. It must never be "ZoneFloat", which is where the user's settings are.
if ($PackId -eq 'ZoneFloat') { throw 'This pack ID would delete user settings on uninstall.' }
dotnet tool restore | Out-Null
$pack = 'vpk', 'pack', '--packId', $PackId, '--packVersion', $Version, '--packDir', $app, '--mainExe', 'ZoneFloat.exe',
    '--packTitle', 'ZoneFloat', '--packAuthors', 'PMT Labs LLC', '--icon', 'src\ZoneFloat\Assets\zonefloat.ico',
    '--runtime', 'win-x64', '--outputDir', $Installer, '--shortcuts', 'StartMenuRoot', '--noPortable',
    '--msi', '--instLocation', 'PerUser', '--instLicense', 'LICENSE.md'
Copy-Item LICENSE "$app.LICENSE.md" -Force
$pack[-1] = "$app.LICENSE.md"
if ($Sign) {
    foreach ($line in Get-Content 'signing\.env') {
        if ($line -match '^\s*([^#=]+)=(.*)$') { Set-Item "env:$($Matches[1].Trim())" $Matches[2].Trim() }
    }
    $pack += '--azureTrustedSignFile', 'signing\metadata.json'
}
dotnet @pack
if ($LASTEXITCODE) { exit $LASTEXITCODE }
# vpk always makes Setup.exe too. We ship the MSI, so keep only that and the update files.
Remove-Item "$Installer\$PackId-win-Setup.exe", "$Installer\assets.win.json", "$Installer\RELEASES" -ErrorAction Ignore

if ($Sign) {
    # Check what users will actually run: the installers, and the exe inside the update package.
    $check = Join-Path ([IO.Path]::GetTempPath()) "zonefloat-$([guid]::NewGuid())"
    Expand-Archive "$Installer\$PackId-$Version-full.nupkg" $check
    $files = @(Get-ChildItem $Installer -Include *.msi, *.exe -Recurse) + @(Get-ChildItem $check -Include *.exe, *.dll -Recurse)
    foreach ($file in $files) {
        $signature = Get-AuthenticodeSignature $file
        if ($signature.Status -ne 'Valid') { throw "$($file.Name) is not validly signed: $($signature.Status)" }
        '{0}: {1}' -f $file.Name, ($signature.SignerCertificate.Subject -split ',')[0]
    }
    Remove-Item $check -Recurse -Force
}
Get-ChildItem $Installer | ForEach-Object { '{0}  {1:n1} MB' -f $_.Name, ($_.Length / 1MB) }

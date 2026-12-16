# Builds the Native AOT exe and the portable zip. Close ZoneFloat first, or pass another -Output.
param([string]$Output)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
# The AOT linker finds the C++ tools through vswhere.exe.
$env:PATH += ";${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer"
$out = if ($Output) { $Output } else { Join-Path $root 'artifacts\win-x64' }
if (Test-Path $out) { Remove-Item $out -Recurse -Force }
dotnet publish (Join-Path $root 'src\ZoneFloat') -c Release -r win-x64 -o $out
if ($LASTEXITCODE) { exit $LASTEXITCODE }
if ($Output) { exit }
$zip = Join-Path $root 'artifacts\ZoneFloat-win-x64.zip'
Compress-Archive (Join-Path $out '*') $zip -Force
"{0}  {1:n1} MB" -f $zip, ((Get-Item $zip).Length / 1MB)

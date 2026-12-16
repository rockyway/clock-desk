<#
Builds the Native AOT exe and the portable zip, which is written next to the output folder.
Close ZoneFloat first, or pass another -Output. -Sign needs the signing folder; see docs/guides/development.md.
#>
param([string]$Output, [switch]$Sign)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$programs = ${env:ProgramFiles(x86)}
# The AOT linker finds the C++ tools through vswhere.exe.
$env:PATH += ";$programs\Microsoft Visual Studio\Installer"
$out = if ($Output) { [IO.Path]::GetFullPath($Output, $PWD.Path) } else { Join-Path $root 'artifacts\win-x64' }
if (Test-Path $out) { Remove-Item $out -Recurse -Force }
dotnet publish (Join-Path $root 'src\ZoneFloat') -c Release -r win-x64 -o $out
if ($LASTEXITCODE) { exit $LASTEXITCODE }

if ($Sign) {
    $signing = Join-Path $root 'signing'
    foreach ($line in Get-Content (Join-Path $signing '.env')) {
        if ($line -match '^\s*([^#=]+)=(.*)$') { Set-Item "env:$($Matches[1].Trim())" $Matches[2].Trim() }
    }
    $signtool = Get-ChildItem "$programs\Windows Kits\10\bin\10.*\x64\signtool.exe" | Sort-Object FullName | Select-Object -Last 1
    $dlib = Get-ChildItem "$HOME\.dotnet\tools\.store\vpk\*\vpk\*\vendor\signing\Azure.CodeSigning.Dlib.dll" | Select-Object -Last 1
    if (-not $signtool -or -not $dlib) { throw 'Signing needs the Windows SDK and "dotnet tool install -g vpk".' }

    # Libraries that their own publisher has signed keep that signature.
    $binaries = Get-ChildItem $out -Recurse -Include *.exe, *.dll
    $unsigned = @($binaries | Where-Object { (Get-AuthenticodeSignature $_).Status -ne 'Valid' })
    & $signtool sign /v /fd SHA256 /tr http://timestamp.acs.microsoft.com /td SHA256 `
        /dlib $dlib /dmdf (Join-Path $signing 'metadata.json') $unsigned.FullName | Select-String 'Successfully|Error'
    if ($LASTEXITCODE) { throw 'Signing failed.' }
    foreach ($file in $binaries) {
        $signature = Get-AuthenticodeSignature $file
        if ($signature.Status -ne 'Valid') { throw "$($file.Name) is not validly signed: $($signature.Status)" }
        '{0}: {1}' -f $file.Name, $signature.SignerCertificate.Subject
    }
}

$zip = Join-Path (Split-Path $out) 'ZoneFloat-win-x64.zip'
Compress-Archive (Join-Path $out '*') $zip -Force
'{0}  {1:n1} MB' -f $zip, ((Get-Item $zip).Length / 1MB)

# Builds the plugin for x64 and ARM64 and writes the zip files, the setup (if Inno Setup is there) and checksums.txt to dist.
# Usage: ./scripts/pack.ps1
$ErrorActionPreference = 'Stop'

$root = Split-Path $PSScriptRoot
$project = Join-Path $root 'src/Community.PowerToys.Run.Plugin.Winget'
$dist = Join-Path $root 'dist'
$version = (Get-Content (Join-Path $project 'plugin.json') -Raw | ConvertFrom-Json).Version

if (Test-Path $dist) { Remove-Item $dist -Recurse -Force }

foreach ($platform in 'x64', 'ARM64') {
    # The zip must contain one folder "Winget" with plugin.json directly in it.
    $folder = Join-Path $dist "$platform/Winget"
    dotnet build $project -c Release -p:Platform=$platform -o $folder
    if ($LASTEXITCODE) { throw "The $platform build failed." }
    Remove-Item (Join-Path $folder '*') -Include '*.pdb', '*.runtimeconfig.json'
    Copy-Item (Join-Path $root 'LICENSE') $folder

    $zip = Join-Path $dist "winget-powertoys-$version-$($platform.ToLower()).zip"
    Compress-Archive $folder $zip
    & (Join-Path $PSScriptRoot 'check-package.ps1') -Zip $zip -Version $version
}

$iscc = @(Get-Command iscc -ErrorAction Ignore | ForEach-Object Source) + "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe" |
    Where-Object { Test-Path $_ } | Select-Object -First 1
if ($iscc) {
    & $iscc /Qp "/DVersion=$version" (Join-Path $root 'setup/setup.iss')
    if ($LASTEXITCODE) { throw 'The setup build failed.' }
}
else {
    Write-Warning 'Inno Setup 6 is not installed, so there is no setup file.'
}

Get-ChildItem $dist -File | Sort-Object Name |
    ForEach-Object { "$((Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLower())  $($_.Name)" } |
    Set-Content (Join-Path $dist 'checksums.txt')
Get-Content (Join-Path $dist 'checksums.txt')

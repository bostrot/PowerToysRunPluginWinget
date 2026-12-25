# Installs a PowerToys release for the current user, for the load check in CI. Checks the SHA256 that GitHub lists for the file.
# Usage: ./scripts/get-powertoys.ps1 -Tag latest
param([Parameter(Mandatory)] [string] $Tag)
$ErrorActionPreference = 'Stop'

$platform = if ($env:PROCESSOR_ARCHITECTURE -eq 'ARM64') { 'arm64' } else { 'x64' }
$path = if ($Tag -eq 'latest') { 'latest' } else { "tags/$Tag" }
$release = gh api "repos/microsoft/PowerToys/releases/$path" | ConvertFrom-Json
$asset = $release.assets | Where-Object name -like "PowerToysUserSetup-*-$platform.exe"
if (-not $asset) { throw "PowerToys $Tag has no setup for $platform." }

$setup = Join-Path ([IO.Path]::GetTempPath()) $asset.name
gh release download $release.tag_name -R microsoft/PowerToys -p $asset.name -O $setup --clobber
if ("sha256:$((Get-FileHash $setup -Algorithm SHA256).Hash)" -ne $asset.digest) { throw "Wrong checksum for $($asset.name)." }

$process = Start-Process $setup '/install /quiet /norestart' -Wait -PassThru
if ($process.ExitCode -notin 0, 3010) { throw "The PowerToys setup ended with $($process.ExitCode)." }

$folder = "$env:LOCALAPPDATA\PowerToys"
if (-not (Test-Path "$folder\PowerToys.PowerLauncher.exe")) { throw "PowerToys is not in $folder." }
Write-Output "Installed $($release.tag_name) in $folder."

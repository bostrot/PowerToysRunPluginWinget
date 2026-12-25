# Installs or updates the winget plugin for PowerToys Run.
# Usage: .\installer.ps1                       newest release from GitHub
#        .\installer.ps1 -Zip .\plugin.zip     a zip file you already have
param([string] $Zip)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

$plugins = "$env:LOCALAPPDATA\Microsoft\PowerToys\PowerToys Run\Plugins"
$target = "$plugins\Winget"
$temp = Join-Path ([IO.Path]::GetTempPath()) "winget-powertoys-$([Guid]::NewGuid())"
New-Item $temp -ItemType Directory | Out-Null

try {
    if (-not $Zip) {
        # The registry has the real processor, also when PowerShell itself is emulated.
        $machine = (Get-ItemProperty 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Environment').PROCESSOR_ARCHITECTURE
        $platform = if ($machine -eq 'ARM64') { 'arm64' } else { 'x64' }

        [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
        $release = Invoke-RestMethod 'https://api.github.com/repos/bostrot/PowerToysRunPluginWinget/releases/latest'
        $asset = $release.assets | Where-Object name -like "*-$platform.zip"
        $checksums = $release.assets | Where-Object name -eq 'checksums.txt'
        if (-not $asset -or -not $checksums) { throw "Release $($release.tag_name) has no files for $platform." }

        $Zip = Join-Path $temp $asset.name
        Invoke-WebRequest $asset.browser_download_url -OutFile $Zip -UseBasicParsing
        Invoke-WebRequest $checksums.browser_download_url -OutFile "$temp\checksums.txt" -UseBasicParsing

        $hash = (Get-FileHash $Zip -Algorithm SHA256).Hash
        if (-not (Select-String "$temp\checksums.txt" -Pattern "$hash  $($asset.name)" -SimpleMatch)) {
            throw "The checksum of $($asset.name) is wrong. Nothing was installed."
        }
    }

    Expand-Archive $Zip "$temp\files"
    if (-not (Test-Path "$temp\files\Winget\plugin.json")) { throw "$Zip is not a package of this plugin." }

    # PowerToys Run keeps the DLL open. Only this one process is restarted, with the same arguments.
    $run = Get-CimInstance Win32_Process -Filter "Name = 'PowerToys.PowerLauncher.exe'" | Select-Object -First 1
    if ($run) {
        Stop-Process -Id $run.ProcessId -Force
        Wait-Process -Id $run.ProcessId -Timeout 15 -ErrorAction SilentlyContinue
    }

    try {
        if (Test-Path $target) { Remove-Item $target -Recurse -Force }
        New-Item $plugins -ItemType Directory -Force | Out-Null
        Copy-Item "$temp\files\Winget" $target -Recurse
    }
    finally {
        if ($run -and $run.ExecutablePath) {
            $arguments = $run.CommandLine -replace '^\s*("[^"]*"|\S+)\s*', ''
            $start = @{ FilePath = $run.ExecutablePath; WorkingDirectory = Split-Path $run.ExecutablePath }
            if ($arguments) { $start.ArgumentList = $arguments }
            Start-Process @start
        }
    }

    $version = (Get-Content "$target\plugin.json" -Raw | ConvertFrom-Json).Version
    Write-Output "Winget plugin $version is installed. Open PowerToys Run and type: winget firefox"
}
finally {
    Remove-Item $temp -Recurse -Force -ErrorAction SilentlyContinue
}

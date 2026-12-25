# Starts the real PowerToys Run of an installed PowerToys and reads in its log whether the winget plugin started.
# Usage: ./scripts/check-in-powertoys.ps1
$ErrorActionPreference = 'Stop'

$launcher = "$env:LOCALAPPDATA\PowerToys\PowerToys.PowerLauncher.exe"
$logs = "$env:LOCALAPPDATA\Microsoft\PowerToys\PowerToys Run\Logs"

Get-Process PowerToys, PowerToys.PowerLauncher -ErrorAction Ignore | Stop-Process -Force
if (Test-Path $logs) { Remove-Item $logs -Recurse -Force }
$process = Start-Process $launcher -PassThru
$text = @()
for ($i = 0; $i -lt 120 -and -not ($text -match 'End PowerToys Run startup'); $i++) {
    Start-Sleep 1
    $text = @(Get-ChildItem $logs -Recurse -File -ErrorAction Ignore | ForEach-Object {
            # PowerToys still writes to the file, so it has to be opened in shared mode.
            $stream = [IO.File]::Open($_.FullName, 'Open', 'Read', 'ReadWrite')
            $reader = [IO.StreamReader]::new($stream)
            $reader.ReadToEnd() -split "`r?`n"
            $reader.Dispose()
        })
}
$process | Stop-Process -Force -ErrorAction Ignore

$text | Where-Object { $_ -match 'winget' }
if (-not ($text -match 'Total initialize cost for <Winget>')) {
    $text | Select-Object -Last 60
    throw 'PowerToys Run did not start the winget plugin.'
}
Write-Output 'PowerToys Run started the winget plugin.'

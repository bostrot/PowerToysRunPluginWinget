# For CI: runs a PowerShell script block text as a new normal user and shows the output.
# CI jobs have administrator rights, PowerToys Run normally has not, and winget only answers programs without them.
# Usage: ./scripts/run-as-user.ps1 -Folder C:\check -Command 'whoami'
param(
    [Parameter(Mandatory)] [string] $Folder,
    [Parameter(Mandatory)] [string] $Command,
    [int] $TimeoutSeconds = 180
)
$ErrorActionPreference = 'Stop'

New-Item $Folder -ItemType Directory -Force | Out-Null
icacls $Folder /grant '*S-1-5-32-545:(OI)(CI)F' /T /Q | Out-Null
$output = "$Folder\output.txt"
$done = "$Folder\exit.txt"
$script = "$Folder\run.ps1"
Remove-Item $output, $done -ErrorAction Ignore

# The new process gets the environment of the CI user, so the folders have to be set again.
Set-Content $script @"
`$env:USERPROFILE = [Environment]::GetFolderPath('UserProfile')
`$env:LOCALAPPDATA = [Environment]::GetFolderPath('LocalApplicationData')
`$env:APPDATA = [Environment]::GetFolderPath('ApplicationData')
`$env:TEMP = `$env:TMP = "`$env:LOCALAPPDATA\Temp"
`$env:PATH = "`$env:LOCALAPPDATA\Microsoft\WindowsApps;`$env:PATH"
Add-AppxPackage -RegisterByFamilyName -MainPackage Microsoft.DesktopAppInstaller_8wekyb3d8bbwe
$Command
Set-Content '$done' `$LASTEXITCODE
"@

$password = ConvertTo-SecureString "aA1!$([Guid]::NewGuid())" -AsPlainText -Force
if (Get-LocalUser plugin-check -ErrorAction Ignore) { Set-LocalUser plugin-check -Password $password }
else {
    New-LocalUser plugin-check -Password $password | Out-Null
    Add-LocalGroupMember -SID S-1-5-32-545 -Member plugin-check
}

$start = @{
    FilePath         = 'powershell.exe'
    ArgumentList     = "-NoProfile -ExecutionPolicy Bypass -Command `"& '$script' *> '$output'`""
    Credential       = [pscredential]::new('plugin-check', $password)
    WorkingDirectory = $Folder
    WindowStyle      = 'Hidden'
}
$process = Start-Process @start -PassThru
for ($i = 0; $i -lt $TimeoutSeconds -and -not (Test-Path $done); $i++) { Start-Sleep 1 }
if (Test-Path $output) { Get-Content $output }
if (-not (Test-Path $done)) {
    Stop-Process $process -Force -ErrorAction Ignore
    throw "Not finished after $TimeoutSeconds seconds."
}
$code = "$(Get-Content $done)".Trim()
if ($code -ne '0') { throw "Ended with exit code $code." }

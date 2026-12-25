# Runs a program without administrator rights and shows its output. CI jobs have administrator rights, PowerToys Run normally has not,
# and winget does not talk to programs with administrator rights.
# Usage: ./scripts/run-as-user.ps1 'C:\path\program.exe' 'arguments'
param([Parameter(Mandatory)] [string] $Program, [string] $Arguments = '', [int] $TimeoutSeconds = 300)
$ErrorActionPreference = 'Stop'

$folder = Join-Path ([IO.Path]::GetTempPath()) "run-as-user-$([Guid]::NewGuid())"
New-Item $folder -ItemType Directory | Out-Null
Set-Content "$folder\run.cmd" @"
@cd /d "$PWD"
@"$Program" $Arguments > "$folder\output.txt" 2>&1
@echo %ERRORLEVEL% > "$folder\exit.tmp"
@ren "$folder\exit.tmp" exit.txt
"@

# 0x20000 is the trust level of a normal user.
runas /trustlevel:0x20000 "cmd /c $folder\run.cmd"
if ($LASTEXITCODE) { throw "runas ended with $LASTEXITCODE." }

for ($i = 0; $i -lt $TimeoutSeconds -and -not (Test-Path "$folder\exit.txt"); $i++) { Start-Sleep 1 }
if (Test-Path "$folder\output.txt") { Get-Content "$folder\output.txt" }
if (-not (Test-Path "$folder\exit.txt")) { throw "$Program did not end in $TimeoutSeconds seconds." }
$code = [int](Get-Content "$folder\exit.txt")
if ($code) { throw "$Program ended with $code." }

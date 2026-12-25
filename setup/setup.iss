; Setup for the winget plugin, built by scripts/pack.ps1. One file for x64 and ARM64, no administrator rights.
#define Name "Winget plugin for PowerToys Run"
#define Url "https://github.com/bostrot/PowerToysRunPluginWinget"

[Setup]
AppId={{7C0C8E0B-4B0B-4B53-9E0D-3C1E4F0B7A52}
AppName={#Name}
AppVersion={#Version}
AppPublisher=bostrot
AppPublisherURL={#Url}
VersionInfoVersion={#Version}
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible or arm64
MinVersion=10.0.19041
DefaultDirName={localappdata}\Microsoft\PowerToys\PowerToys Run\Plugins\Winget
DisableDirPage=yes
DisableProgramGroupPage=yes
DirExistsWarning=no
UsePreviousAppDir=no
UninstallFilesDir={localappdata}\Programs\WingetPowerToysRunPlugin
CloseApplications=no
LicenseFile=..\LICENSE
OutputDir=..\dist
OutputBaseFilename=winget-powertoys-{#Version}-setup
SolidCompression=yes
WizardStyle=modern

[InstallDelete]
Type: filesandordirs; Name: "{app}"

[Files]
Source: "..\dist\x64\Winget\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs; Check: not IsArm64
Source: "..\dist\ARM64\Winget\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs; Check: IsArm64

[Code]
var
  RunPath, RunArguments: String;

{ PowerToys Run keeps the DLL open. Stop only this one process and remember how it was started. }
procedure StopPowerToysRun();
var
  Locator, Service, Processes, Process: Variant;
  CommandLine: String;
  Position, I: Integer;
begin
  RunPath := '';
  try
    Locator := CreateOleObject('WbemScripting.SWbemLocator');
    Service := Locator.ConnectServer('.', 'root\cimv2');
    Processes := Service.ExecQuery('SELECT * FROM Win32_Process WHERE Name = ''PowerToys.PowerLauncher.exe''');
    for I := 0 to Processes.Count - 1 do
    begin
      Process := Processes.ItemIndex(I);
      if not VarIsNull(Process.ExecutablePath) then
      begin
        RunPath := Process.ExecutablePath;
        CommandLine := Process.CommandLine;
        Position := Pos('.exe', Lowercase(CommandLine));
        RunArguments := Copy(CommandLine, Position + 4, Length(CommandLine));
        if Copy(RunArguments, 1, 1) = '"' then
          Delete(RunArguments, 1, 1);
        RunArguments := Trim(RunArguments);
      end;
      Process.Terminate();
    end;
    if RunPath <> '' then
      Sleep(1500);
  except
    Log('Could not stop PowerToys Run: ' + GetExceptionMessage);
  end;
end;

procedure StartPowerToysRun();
var
  Code: Integer;
begin
  if RunPath <> '' then
    Exec(RunPath, RunArguments, ExtractFileDir(RunPath), SW_SHOWNORMAL, ewNoWait, Code);
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssInstall then
    StopPowerToysRun();
  if CurStep = ssPostInstall then
    StartPowerToysRun();
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
    StopPowerToysRun();
  if CurUninstallStep = usPostUninstall then
    StartPowerToysRun();
end;

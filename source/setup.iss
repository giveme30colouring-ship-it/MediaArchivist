[Setup]
SetupIconFile=MediaArchivist.ico
AppName=MediaArchivist Beta
AppId=New Shit for Jellyfin
AppVersion=0.3.6-beta.2
DefaultDirName={localappdata}\Programs\NewShit
DefaultGroupName=MediaArchivist
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=installer
OutputBaseFilename=MediaArchivist-Setup-v0.3.6-beta.2
UninstallDisplayIcon={app}\MediaArchivist.exe
AppMutex=Local\NewShitDesktop
[InstallDelete]
Type: files; Name: "{app}\NewShit.exe"
Type: files; Name: "{userdesktop}\New Shit.lnk"
Type: files; Name: "{group}\New Shit.lnk"
Type: files; Name: "{userstartup}\New Shit.lnk"
[Files]
Source: "publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Tasks]
Name: startup; Description: "Start with Windows"; Flags: unchecked
[Icons]
Name: "{group}\MediaArchivist"; Filename: "{app}\MediaArchivist.exe"
Name: "{userdesktop}\MediaArchivist"; Filename: "{app}\MediaArchivist.exe"
Name: "{userstartup}\MediaArchivist"; Filename: "{app}\MediaArchivist.exe"; Check: CreateStartupShortcut
[Run]
Filename: "{app}\MediaArchivist.exe"; Description: "Launch MediaArchivist"; Flags: nowait postinstall skipifsilent

[Code]
var
  StartupWasEnabled: Boolean;
procedure InitializeWizard();
begin
  StartupWasEnabled := FileExists(ExpandConstant('{userstartup}\New Shit.lnk')) or
    FileExists(ExpandConstant('{userstartup}\MediaArchivist.lnk'));
  if StartupWasEnabled then WizardSelectTasks('startup');
end;
function CreateStartupShortcut(): Boolean;
begin
  Result := StartupWasEnabled or WizardIsTaskSelected('startup');
end;
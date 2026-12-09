[Setup]
SetupIconFile=NewShit.ico
AppName=New Shit for Jellyfin
AppVersion=0.2.1.1
DefaultDirName={localappdata}\Programs\NewShit
DefaultGroupName=New Shit
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=installer
OutputBaseFilename=NewShit-Setup-v0.2.1.1
UninstallDisplayIcon={app}\NewShit.exe
[Files]
Source: "publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Tasks]
Name: startup; Description: "Start with Windows"; Flags: unchecked
[Icons]
Name: "{group}\New Shit"; Filename: "{app}\NewShit.exe"
Name: "{userdesktop}\New Shit"; Filename: "{app}\NewShit.exe"
Name: "{userstartup}\New Shit"; Filename: "{app}\NewShit.exe"; Tasks: startup
[Run]
Filename: "{app}\NewShit.exe"; Description: "Launch New Shit"; Flags: nowait postinstall skipifsilent

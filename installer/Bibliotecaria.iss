#ifndef AppVersion
  #error AppVersion must match Directory.Build.props
#endif

[Setup]
AppId=RSecosystem.Bibliotecaria
AppName=Bibliotecaria
AppVersion={#AppVersion}
AppPublisher=RS ecosystem
VersionInfoVersion={#AppVersion}.0
VersionInfoProductVersion={#AppVersion}
DefaultDirName={localappdata}\Programs\Bibliotecaria
UsePreviousAppDir=yes
DefaultGroupName=Bibliotecaria
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
OutputDir=..\build\setup
OutputBaseFilename=Bibliotecaria-Setup-{#AppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\Bibliotecaria.exe
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "italian"; MessagesFile: "compiler:Languages\Italian.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[Files]
Source: "..\build\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Bibliotecaria"; Filename: "{app}\Bibliotecaria.exe"
Name: "{autodesktop}\Bibliotecaria"; Filename: "{app}\Bibliotecaria.exe"; Tasks: desktopicon

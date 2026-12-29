[Setup]
AppId=Flanred.AurumRemnants
AppName=Aurum Remnants
AppVersion={#MyVersion}
VersionInfoVersion={#MyVersion}.0
AppPublisher=Flanred
AppPublisherURL=https://github.com/Flanred/Aurum-Remnants
AppUpdatesURL=https://github.com/Flanred/Aurum-Remnants/releases
DefaultDirName={localappdata}\Programs\Aurum Remnants
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
MinVersion=10.0.22000
SetupIconFile=Aurum.ico
WizardStyle=modern
UninstallDisplayIcon={app}\Aurum-Remnants.exe
OutputBaseFilename=Aurum-Remnants-Setup
OutputDir=out
Compression=lzma2
SolidCompression=yes
AppMutex=Local\AurumPoE2_v1
CloseApplications=no
RestartApplications=no
[Languages]
Name: "polish"; MessagesFile: "compiler:Languages\Polish.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"
[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
[Files]
Source: "out\app\*"; DestDir: "{app}"; Excludes: "Source\*"; Flags: ignoreversion recursesubdirs
Source: "out\app\START.txt"; DestDir: "{app}"; DestName: "installed.txt"; Flags: ignoreversion
[Icons]
Name: "{userprograms}\Aurum Remnants"; Filename: "{app}\Aurum-Remnants.exe"; WorkingDir: "{app}"
Name: "{userdesktop}\Aurum Remnants"; Filename: "{app}\Aurum-Remnants.exe"; WorkingDir: "{app}"; Tasks: desktopicon
[Run]
Filename: "{app}\Aurum-Remnants.exe"; Description: "{cm:LaunchProgram,Aurum Remnants}"; Flags: nowait postinstall skipifsilent

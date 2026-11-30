; MStudio Dock v2.0.0 — Inno Setup
; Quy trình chuẩn MstudioTB: Welcome -> License -> Destination -> Tasks -> Ready -> Completing (Launch)

#define MyAppName "MStudio Dock"
#define MyAppVersion "2.0.0"
#define MyAppPublisher "MstudioTB"
#define MyAppExeName "MStudioDock.exe"

[Setup]
AppId={{7C4E9A21-5B3D-4F08-A6C1-9E2D5B8F3A70}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\MstudioTB\MStudio Dock
DefaultGroupName=MstudioTB\MStudio Dock
DisableProgramGroupPage=yes
LicenseFile=EULA.txt
OutputDir=Output
OutputBaseFilename=MStudioDock-Setup-v2.0.0
Compression=lzma
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\{#MyAppExeName}
SetupIconFile=src\MStudioDock\Assets\hub.ico

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional shortcuts:"; Flags: checked
Name: "startup"; Description: "Khởi động cùng Windows"; GroupDescription: "Additional shortcuts:"; Flags: unchecked

[Files]
Source: "publish\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "publish\Assets\*"; DestDir: "{app}\Assets"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\MStudio Dock"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\MStudio Dock"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon
Name: "{userstartup}\MStudio Dock"; Filename: "{app}\{#MyAppExeName}"; Tasks: startup

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch MStudio Dock"; Flags: nowait postinstall skipifsilent checked

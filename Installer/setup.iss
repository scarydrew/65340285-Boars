; Inno Setup 6 Installer Script for 65,340,285 Boars + Scarydrew Game Launcher
; Built automatically via Installer\build_installer.ps1

#ifndef MyAppVersion
  #define MyAppVersion "0.4.0"
#endif

#define MyAppName "65,340,285 Boars"
#define MyAppPublisher "Scarydrew Studio"
#define MyAppURL "https://github.com/scarydrew/65340285-Boars"
#define MyLauncherExe "Launcher\GameLauncher.exe"

[Setup]
AppId={{B7F4E29A-6534-4285-9B0A-865340285B0A}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} v{#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}/issues
AppUpdatesURL={#MyAppURL}/releases
DefaultDirName=C:\Games\65340285 Boars
DefaultGroupName=65,340,285 Boars
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
OutputDir=..\Builds\Installer
OutputBaseFilename=65340285_Boars_Setup_v{#MyAppVersion}
SetupIconFile=..\Launcher\launcher.ico
UninstallDisplayIcon={app}\{#MyLauncherExe}
UninstallDisplayName={#MyAppName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a &Desktop shortcut for 65,340,285 Boars Launcher"; GroupDescription: "Additional shortcuts:"

[Files]
; Native Game Launcher + Custom Icon + Cover Art + Clean Default games.json
Source: "..\Launcher\GameLauncher.exe"; DestDir: "{app}\Launcher"; Flags: ignoreversion
Source: "..\Launcher\launcher.ico"; DestDir: "{app}\Launcher"; Flags: ignoreversion
Source: "..\Launcher\Covers\*"; DestDir: "{app}\Launcher\Covers"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\Temp\InstallerStaging\games.json"; DestDir: "{app}\Launcher"; Flags: ignoreversion

; Standalone Unity 6 Game Build (excluding debug/DoNotShip folders!)
Source: "..\Builds\65340285Boars\*"; DestDir: "{app}\Builds\65340285Boars"; Excludes: "*_DoNotShip*,*_BackUpThisFolder*,*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{app}\65,340,285 Boars Launcher"; Filename: "{app}\{#MyLauncherExe}"; WorkingDir: "{app}\Launcher"; IconFilename: "{app}\Launcher\launcher.ico"
Name: "{group}\65,340,285 Boars"; Filename: "{app}\{#MyLauncherExe}"; WorkingDir: "{app}\Launcher"; IconFilename: "{app}\Launcher\launcher.ico"
Name: "{group}\Uninstall 65,340,285 Boars"; Filename: "{uninstallexe}"
Name: "{autodesktop}\65,340,285 Boars"; Filename: "{app}\{#MyLauncherExe}"; WorkingDir: "{app}\Launcher"; IconFilename: "{app}\Launcher\launcher.ico"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyLauncherExe}"; WorkingDir: "{app}\Launcher"; Description: "Launch 65,340,285 Boars Launcher"; Flags: nowait postinstall skipifsilent

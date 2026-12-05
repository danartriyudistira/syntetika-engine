; SPDX-License-Identifier: AGPL-3.0-only
; Inno Setup script for the Syntetika Audio Windows installer. Driven by
; scripts/package-win.ps1, which passes /DAppVersion=<semver> and /DPubDir=<publish dir>.
; The internal executable stays Nota.App.exe; only the product identity is Syntetika Audio.

#define AppName "Syntetika Audio"
#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef Arch
  #define Arch "x64"
#endif
#ifndef PubDir
  #define PubDir "..\dist\publish-" + Arch
#endif

[Setup]
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=Syntetika
AppId={{8FDA9044-5B1D-4E87-99AA-A3487B90C8C0}
DefaultDirName={autopf}\Syntetika Audio
DefaultGroupName=Syntetika Audio
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\Nota.App.exe
OutputDir=..\dist
OutputBaseFilename=Syntetika-Audio-Setup-{#AppVersion}-{#Arch}
Compression=lzma2
SolidCompression=yes
#if Arch == "arm64"
ArchitecturesAllowed=arm64
ArchitecturesInstallIn64BitMode=arm64
#else
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
#endif
WizardStyle=modern

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional icons:"

[Files]
Source: "{#PubDir}\*"; DestDir: "{app}"; Flags: recursesubdirs createallsubdirs ignoreversion

[Icons]
Name: "{group}\Syntetika Audio"; Filename: "{app}\Nota.App.exe"
Name: "{commondesktop}\Syntetika Audio"; Filename: "{app}\Nota.App.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\Nota.App.exe"; Description: "Launch Syntetika Audio"; Flags: nowait postinstall skipifsilent
; In-app update (AppUpdater): the installer runs /SILENT with /relaunch=1 after "Restart
; now": start Syntetika Audio again, un-elevated, once the files are in place.
Filename: "{app}\Nota.App.exe"; Flags: nowait runasoriginaluser; Check: RelaunchAfterUpdate

[Code]
function RelaunchAfterUpdate: Boolean;
begin
  Result := WizardSilent and (ExpandConstant('{param:relaunch|0}') = '1');
end;

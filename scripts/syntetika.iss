; SPDX-License-Identifier: AGPL-3.0-only
; Inno Setup script for the Syntetika Engine Windows installer. Driven by
; scripts/package-win-syntetika.ps1, which passes /DAppVersion, /DArch and /DPubDir.
; Kept separate from nota.iss so the fork's installer can live beside a stock Nota.
;
; Installs for all users by default (Program Files, one UAC prompt); a user can still pick
; a per-user install on the privileges page or with /CURRENTUSER on the command line.
; The Start Menu, associations and post-install launch use the product-named launcher
; `Syntetika Engine.exe`, which starts Nota.App.exe with the same arguments.

#define AppName "Syntetika Engine"
#define AppExe "Syntetika Engine.exe"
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
AppVerName={#AppName} {#AppVersion}
AppPublisher=Syntetika
AppPublisherURL=https://github.com/danartriyudistira/syntetika-engine
AppSupportURL=https://github.com/danartriyudistira/syntetika-engine/issues
AppId={{7B2E9A54-3C61-4E8F-9D32-5A0C81F4E6D7}
DefaultDirName={autopf}\Syntetika Engine
DefaultGroupName=Syntetika Engine
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
OutputDir=..\dist
OutputBaseFilename=Syntetika-Engine-Setup-{#AppVersion}-{#Arch}
SetupIconFile=..\src\nota\assets\icons\windows\syntetika.ico
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
; All users by default: Program Files and one UAC prompt. The privileges page (and
; /CURRENTUSER) still offers a per-user install for locked-down machines.
PrivilegesRequired=admin
PrivilegesRequiredOverridesAllowed=dialog commandline
; Close a running Syntetika Engine before replacing files and restart applications the
; Restart Manager closed. Explorer loads the .nota shell handler, so an update can close it;
; leaving the shell down hides the taskbar and Alt+Tab and strands the user on a fullscreen
; window. Restarting is mandatory, not cosmetic. DLLs are excluded from the close filter and
; the shell handler is renamed aside in [Code], so a loaded handler never forces Explorer to
; close (or aborts the update when Explorer cannot close).
CloseApplications=yes
CloseApplicationsFilter=*.exe,*.chm,*.ocx,*.scr,*.sys
RestartApplications=yes
; Keep the previous install's folder when upgrading.
UsePreviousAppDir=yes
SetupLogging=yes
InfoBeforeFile={#PubDir}\licenses\SOURCE.txt
#if Arch == "arm64"
ArchitecturesAllowed=arm64
ArchitecturesInstallIn64BitMode=arm64
#else
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
#endif

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional icons:"
Name: "associate"; Description: "Open .syntetika projects with {#AppName}"; GroupDescription: "Explorer:"
Name: "folderopen"; Description: "Add ""Open with {#AppName}"" to legacy .nota folders"; GroupDescription: "Explorer:"

[Files]
Source: "{#PubDir}\*"; DestDir: "{app}"; Flags: recursesubdirs createallsubdirs ignoreversion

[Code]
function FindWindowW(ClassName, WindowName: String): THandle;
  external 'FindWindowW@user32.dll stdcall';

// The installer replaces SyntetikaShell.dll, which Explorer may have loaded, so Restart
// Manager can close Explorer. Never leave the user without a shell: if the taskbar is still
// missing after the restart window, start Explorer ourselves.
procedure EnsureShellRestarted;
var
  ResultCode: Integer;
begin
  if FindWindowW('Shell_TrayWnd', '') <> 0 then
    Exit;
  Sleep(2000);
  if FindWindowW('Shell_TrayWnd', '') <> 0 then
    Exit;
  Exec(ExpandConstant('{win}\explorer.exe'), '', '', SW_SHOWNORMAL, ewNoWait, ResultCode);
end;

// Explorer keeps the shell handler DLL mapped even after the menu closes. Rename it aside
// before [Files] so an update never needs Explorer to close; the old file is removed on a
// later update once Explorer has restarted. No-op on a fresh install.
procedure DetachShellDll;
var
  FindRec: TFindRec;
  Dir, Old: String;
begin
  Dir := AddBackslash(ExpandConstant('{app}'));
  if FindFirst(Dir + 'SyntetikaShell.old*.dll', FindRec) then
  try
    repeat
      DeleteFile(Dir + FindRec.Name);
    until not FindNext(FindRec);
  finally
    FindClose(FindRec);
  end;
  if FileExists(Dir + 'SyntetikaShell.dll') then
  begin
    Old := Dir + 'SyntetikaShell.old-' + GetDateTimeString('yyyymmddhhnnss', '-', '-') + '.dll';
    if not RenameFile(Dir + 'SyntetikaShell.dll', Old) then
      DeleteFile(Dir + 'SyntetikaShell.dll');
  end;
end;

// 1.0.3 installed everything flat. Remove that legacy layout before the new files land,
// but only when it is really the old layout (Nota.App.dll beside the app): a fresh install,
// or a user-chosen folder with unrelated DLLs, must never be swept.
procedure DeleteLegacyLayout;
var
  FindRec: TFindRec;
  Dir: String;
begin
  Dir := AddBackslash(ExpandConstant('{app}'));
  // Files that moved into engine\ (or disappeared from the root) go even when the old flat
  // layout is not present; these names belong to this app only.
  DeleteFile(Dir + 'nota_engine.dll');
  DeleteFile(Dir + 'nota-scanworker.exe');
  DeleteFile(Dir + 'createdump.exe');
  if not FileExists(Dir + 'Nota.App.dll') then
    Exit;
  if FindFirst(Dir + '*.dll', FindRec) then
  try
    repeat
      DeleteFile(Dir + FindRec.Name);
    until not FindNext(FindRec);
  finally
    FindClose(FindRec);
  end;
  DeleteFile(Dir + 'syntetika-visual.exe');
  DeleteFile(Dir + 'ffmpeg.exe');
  DeleteFile(Dir + 'ffprobe.exe');
  DeleteFile(Dir + 'Nota.App.deps.json');
  DeleteFile(Dir + 'Nota.App.runtimeconfig.json');
  DeleteFile(Dir + 'licenses\README.md');
end;

procedure DeinitializeSetup;
begin
  // Also runs after an aborted/rolled-back install: never leave the taskbar down.
  EnsureShellRestarted;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssInstall then
  begin
    DetachShellDll;
    DeleteLegacyLayout;
  end
  else if CurStep = ssPostInstall then
  begin
    // The engine lives in engine\ now. A root copy left by an older install (or a file that
    // was in use during ssInstall) is removed after the new files are in place.
    if FileExists(AddBackslash(ExpandConstant('{app}')) + 'engine\nota_engine.dll') then
    begin
      DeleteFile(AddBackslash(ExpandConstant('{app}')) + 'nota_engine.dll');
      DeleteFile(AddBackslash(ExpandConstant('{app}')) + 'nota-scanworker.exe');
    end;
    DeleteFile(AddBackslash(ExpandConstant('{app}')) + 'createdump.exe');
    EnsureShellRestarted;
  end;
end;

[Icons]
Name: "{autoprograms}\Syntetika Engine"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\Syntetika Engine"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Registry]
; A project is one file (`.syntetika`, 0.1.6) or a legacy `.nota` folder. The file gets a real
; association; the folder gets a context entry, because Windows always opens a folder in
; Explorer whatever its extension is. HKA follows the install mode: HKCU or HKLM.
Root: HKA; Subkey: "Software\Classes\.syntetika"; ValueType: string; ValueName: ""; ValueData: "SyntetikaEngine.Project"; Flags: uninsdeletevalue; Tasks: associate
Root: HKA; Subkey: "Software\Classes\SyntetikaEngine.Project"; ValueType: string; ValueName: ""; ValueData: "Syntetika Engine Project"; Flags: uninsdeletekey; Tasks: associate
Root: HKA; Subkey: "Software\Classes\SyntetikaEngine.Project"; ValueType: string; ValueName: "FriendlyTypeName"; ValueData: "Syntetika Engine Project"; Tasks: associate
Root: HKA; Subkey: "Software\Classes\SyntetikaEngine.Project\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: "{app}\{#AppExe},0"; Tasks: associate
Root: HKA; Subkey: "Software\Classes\SyntetikaEngine.Project\shell\open"; ValueType: string; ValueName: "FriendlyAppName"; ValueData: "{#AppName}"; Tasks: associate
Root: HKA; Subkey: "Software\Classes\SyntetikaEngine.Project\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#AppExe}"" ""%1"""; Tasks: associate
Root: HKA; Subkey: "Software\Classes\.syntetika\OpenWithProgids"; ValueType: string; ValueName: "SyntetikaEngine.Project"; ValueData: ""; Flags: uninsdeletevalue; Tasks: associate

Root: HKA; Subkey: "Software\Classes\Directory\shell\SyntetikaEngine"; ValueType: string; ValueName: ""; ValueData: "Open with {#AppName}"; Flags: uninsdeletekey; Tasks: folderopen
Root: HKA; Subkey: "Software\Classes\Directory\shell\SyntetikaEngine"; ValueType: string; ValueName: "AppliesTo"; ValueData: "System.ItemNameDisplay:~="".nota"""; Tasks: folderopen
Root: HKA; Subkey: "Software\Classes\Directory\shell\SyntetikaEngine"; ValueType: string; ValueName: "Icon"; ValueData: "{app}\{#AppExe},0"; Tasks: folderopen
Root: HKA; Subkey: "Software\Classes\Directory\shell\SyntetikaEngine\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#AppExe}"" ""%1"""; Tasks: folderopen

; Windows 11 shows an IExplorerCommand handler in its modern context menu. The .nota verb
; points at this handler; the classic menu activates the same object. GetState also hides it
; for anything that is not a *.nota folder, so both menus stay consistent.
Root: HKA; Subkey: "Software\Classes\CLSID\{{0881DCDD-FA72-47BC-B452-10A11777985F}"; ValueType: string; ValueName: ""; ValueData: "Syntetika Engine .nota context menu"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\CLSID\{{0881DCDD-FA72-47BC-B452-10A11777985F}\InprocServer32"; ValueType: string; ValueName: ""; ValueData: "{app}\SyntetikaShell.dll"
Root: HKA; Subkey: "Software\Classes\CLSID\{{0881DCDD-FA72-47BC-B452-10A11777985F}\InprocServer32"; ValueType: string; ValueName: "ThreadingModel"; ValueData: "Apartment"
Root: HKA; Subkey: "Software\Classes\Directory\shell\SyntetikaEngine"; ValueType: string; ValueName: "ExplorerCommandHandler"; ValueData: "{{0881DCDD-FA72-47BC-B452-10A11777985F}"; Tasks: folderopen

[Run]
Filename: "{app}\{#AppExe}"; Description: "Launch Syntetika Engine"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; Leftovers of the in-app updater/telemetry-free logs are not deleted: user projects and
; settings live in %APPDATA%\Syntetika Engine, which an uninstall keeps.

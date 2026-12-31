; Builds dist\Minevisam-Setup.exe from the published app: ISCC /DAppFiles=<publish folder> Minevisam.iss
#ifndef AppFiles
  #define AppFiles "..\publish"
#endif

#define AppTitle "Minevisam"

[Setup]
AppId={{6C0B6E5C-6B1E-4E0B-9C36-5F1B7B6A0E11}
AppName={#AppTitle}
AppVersion=3.5.0
AppVerName={#AppTitle}
VersionInfoVersion=3.5.0
AppPublisher=Minevisam
DefaultDirName={localappdata}\Programs\Minevisam
UsePreviousAppDir=no
DisableDirPage=yes
DisableProgramGroupPage=yes
DisableReadyPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
OutputDir=..\..\dist
OutputBaseFilename=Minevisam-Setup
SetupIconFile=..\Minevisam\Assets\minevisam.ico
UninstallDisplayIcon={app}\Minevisam.exe
Compression=lzma2/max
SolidCompression=yes
; the colours and the face of the app, light or dark as the user's Windows is
WizardStyle=modern dynamic windows11 hidebevels
WizardBackColor=#FFFFFF
WizardBackColorDynamicDark=#0E1512
WizardImageFile=art\side-light.png
WizardImageFileDynamicDark=art\side-dark.png
WizardSmallImageFile=art\small.png
WizardSmallImageFileDynamicDark=art\small.png
WizardSmallImageBackColor=#FFFFFF
WizardSmallImageBackColorDynamicDark=#0E1512
CloseApplications=force

[Messages]
ButtonNext=&Install
WizardSelectTasks=Almost there
SelectTasksDesc=It takes less than a minute, and needs no internet.
SelectTasksLabel2=Choose what you like, then click Install.
WizardInstalling=Installing
InstallingLabel=One moment, [name] is being installed.
FinishedHeadingLabel=[name] is ready
FinishedLabelNoIcons=Click into any text field, click the little microphone, and speak.
FinishedLabel=Click into any text field, click the little microphone, and speak.
ClickFinish=

[Tasks]
Name: autostart; Description: "Start with Windows"
Name: desktop; Description: "Put a shortcut on the desktop"

; its shortcuts had the Persian name until 2.5. The app was called Benevis («بنویس») until 1.1 and Minevisim («می‌نویسیم») until 1.3: this replaces both. The app itself takes
; over the old settings.
[InstallDelete]
Type: files; Name: "{autoprograms}\می‌نویسم.lnk"
Type: files; Name: "{autodesktop}\می‌نویسم.lnk"
Type: filesandordirs; Name: "{localappdata}\Programs\Benevis"
Type: filesandordirs; Name: "{localappdata}\Programs\Minevisim"
Type: files; Name: "{autoprograms}\می‌نویسیم.lnk"
Type: files; Name: "{autodesktop}\می‌نویسیم.lnk"
Type: files; Name: "{autoprograms}\بنویس.lnk"
Type: files; Name: "{autodesktop}\بنویس.lnk"

[Files]
Source: "{#AppFiles}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs; Excludes: "*.pdb"

[Icons]
Name: "{autoprograms}\{#AppTitle}"; Filename: "{app}\Minevisam.exe"
Name: "{autodesktop}\{#AppTitle}"; Filename: "{app}\Minevisam.exe"; Tasks: desktop

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "Benevis"; Flags: deletevalue
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "Minevisim"; Flags: deletevalue
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "Minevisam"; ValueData: """{app}\Minevisam.exe"" --background"; Tasks: autostart
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "Minevisam"; Flags: uninsdeletevalue

[Run]
Filename: "{app}\Minevisam.exe"; Description: "Open Minevisam now"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{sys}\taskkill.exe"; Parameters: "/f /im Minevisam.exe"; Flags: runhidden; RunOnceId: "stop"

[UninstallDelete]
Type: filesandordirs; Name: "{userappdata}\Minevisam"
Type: filesandordirs; Name: "{userappdata}\Minevisim"
Type: filesandordirs; Name: "{userappdata}\Benevis"

[Code]
procedure InitializeWizard;
begin
  WizardForm.PageNameLabel.Font.Size := 14;
  WizardForm.PageNameLabel.Top := ScaleY(10);
  WizardForm.PageNameLabel.Height := ScaleY(28);
  WizardForm.PageDescriptionLabel.Left := WizardForm.PageNameLabel.Left;
  WizardForm.PageDescriptionLabel.Top := ScaleY(38);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Code: Integer;
begin
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/f /im Benevis.exe /im Minevisim.exe', '', SW_HIDE, ewWaitUntilTerminated, Code);
  Result := '';
end;

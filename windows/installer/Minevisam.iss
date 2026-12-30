; Builds dist\Minevisam-Setup.exe from the published app: ISCC /DAppFiles=<publish folder> Minevisam.iss
#ifndef AppFiles
  #define AppFiles "..\publish"
#endif

; the app's name, taken from the built app (app-name.txt)
#define AppTitle GetStringFileInfo(AppFiles + "\Minevisam.exe", "ProductName")

[Setup]
AppId={{6C0B6E5C-6B1E-4E0B-9C36-5F1B7B6A0E11}
AppName={#AppTitle}
AppVersion=2.5.0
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
WizardStyle=modern
CloseApplications=force

[LangOptions]
LanguageName=فارسی
LanguageID=$0429
RightToLeft=yes
DialogFontName=Tahoma

[Messages]
SetupAppTitle=نصب
SetupWindowTitle=نصب %1
UninstallAppTitle=حذف
UninstallAppFullTitle=حذف %1
ButtonNext=ادامه
ButtonInstall=نصب
ButtonBack=برگشت
ButtonCancel=انصراف
ButtonFinish=پایان
ButtonYes=بله
ButtonNo=نه
WizardSelectTasks=انتخاب‌ها
SelectTasksDesc=چه کارهای دیگری انجام شود؟
SelectTasksLabel2=هرکدام را می‌خواهی انتخاب کن و «نصب» را بزن.
WizardInstalling=در حال نصب
InstallingLabel=کمی صبر کن تا [name] نصب شود.
FinishedHeadingLabel=[name] نصب شد
FinishedLabelNoIcons=آماده است.
FinishedLabel=آماده است. دکمهٔ فیروزه‌ای را بزن و حرف بزن.
ClickFinish=برای بستن این پنجره «پایان» را بزن.
ExitSetupTitle=خروج از نصب
ExitSetupMessage=نصب کامل نشده است. خارج می‌شوی؟
StatusExtractFiles=در حال کپی فایل‌ها…
StatusCreateIcons=در حال ساخت میان‌برها…
StatusRunProgram=در حال پایان نصب…
ConfirmUninstall=%1 از این کامپیوتر حذف شود؟
UninstalledAll=%1 حذف شد.
UninstallStatusLabel=کمی صبر کن تا %1 حذف شود.
StatusUninstalling=در حال حذف %1…

[Tasks]
Name: autostart; Description: "با روشن شدن ویندوز اجرا شود"
Name: desktop; Description: "میان‌بر روی دسکتاپ"

; the app was called Benevis («بنویس») until 1.1 and Minevisim («می‌نویسیم») until 1.3: this replaces both. The app itself takes
; over the old settings.
[InstallDelete]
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
Filename: "{app}\Minevisam.exe"; Description: "همین حالا اجرا شود"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{sys}\taskkill.exe"; Parameters: "/f /im Minevisam.exe"; Flags: runhidden; RunOnceId: "stop"

[UninstallDelete]
Type: filesandordirs; Name: "{userappdata}\Minevisam"
Type: filesandordirs; Name: "{userappdata}\Minevisim"
Type: filesandordirs; Name: "{userappdata}\Benevis"

[Code]
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Code: Integer;
begin
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/f /im Benevis.exe /im Minevisim.exe', '', SW_HIDE, ewWaitUntilTerminated, Code);
  Result := '';
end;

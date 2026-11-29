<<<<<<< HEAD
; Inno Setup: Windows kurulum paketi (C# + C++ surumu). ISCC /DAppVersion=2.1.2 packaging\installer.iss
#ifndef AppVersion
  #define AppVersion "2.1.2"
=======
; Inno Setup: Windows kurulum paketi (C# + C++ surumu). ISCC /DAppVersion=2.1.5 packaging\installer.iss
#ifndef AppVersion
  #define AppVersion "2.1.5"
>>>>>>> cb51ee9 (LiquidGlassRiven 2.1.5 zor)
#endif
[Setup]
AppName=Riven Launcher
AppVersion={#AppVersion}
AppId={{B7E0C6A4-5E31-4B1F-9C55-0A1B2C3D4E5F}
DefaultDirName={autopf}\Riven Launcher
DefaultGroupName=Riven Launcher
OutputDir=..\build\installer
OutputBaseFilename=RivenLauncher-{#AppVersion}-Setup
SetupIconFile=..\riven.ico
UninstallDisplayIcon={app}\riven.ico
ChangesAssociations=no
WizardStyle=modern
WizardImageFile=..\installer_assets\wizard.bmp
WizardSmallImageFile=..\installer_assets\small.bmp
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
CloseApplications=yes
[InstallDelete]
Type: files; Name: "{autodesktop}\Riven Launcher.lnk"
Type: files; Name: "{group}\Riven Launcher.lnk"
[Files]
Source: "..\build\win\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion
[Icons]
Name: "{group}\Riven Launcher"; Filename: "{app}\RivenLauncher.exe"; IconFilename: "{app}\riven.ico"
Name: "{autodesktop}\Riven Launcher"; Filename: "{app}\RivenLauncher.exe"; IconFilename: "{app}\riven.ico"; Tasks: desktopicon
[Tasks]
Name: "desktopicon"; Description: "Masaüstü kısayolu"; Flags: unchecked
[Run]
Filename: "{sys}\ie4uinit.exe"; Parameters: "-show"; Flags: runhidden skipifdoesntexist; StatusMsg: "Simge önbelleği yenileniyor..."
Filename: "{app}\RivenLauncher.exe"; Description: "Riven Launcher'ı başlat"; Flags: nowait postinstall skipifsilent
; Otomatik güncellemede (sessiz kurulum) launcher kurulum bitince kendiliğinden yeniden açılır
Filename: "{app}\RivenLauncher.exe"; Flags: nowait runasoriginaluser; Check: WizardSilent

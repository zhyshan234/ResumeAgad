; Inno Setup script. Installer.csproj runs it and passes in AppVersion and AppFolder.

#define AppName "ResumeAgad"
#define AppExe "ResumeAgad.App.exe"

[Setup]
; Never change AppId. Windows uses it to know that a new version replaces the old one.
AppId={{8E0C5C0B-6C2B-4F0E-9B7E-2A4D5B1F7C36}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=zhyshan
AppPublisherURL=https://github.com/zhyshan234/ResumeAgad
VersionInfoVersion={#AppVersion}

; Install for the current user only, which needs no administrator password.
PrivilegesRequired=lowest
DefaultDirName={autopf}\{#AppName}
DisableProgramGroupPage=yes

; The app includes 64-bit .NET.
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

; App.xaml.cs creates this mutex, so setup and uninstall can ask the user to close the app first.
AppMutex=ResumeAgad.Running

OutputBaseFilename={#AppName}-{#AppVersion}-setup
UninstallDisplayIcon={app}\{#AppExe}
WizardStyle=modern
Compression=lzma2
SolidCompression=yes

[Tasks]
Name: desktopicon; Description: "Create a &desktop shortcut"; Flags: unchecked

[Files]
; .pdb files are only for debugging, and SkiaSharp's is about 100 MB.
Source: "{#AppFolder}\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: recursesubdirs ignoreversion

[InstallDelete]
; Remove licenses of libraries that an older version used.
Type: filesandordirs; Name: "{app}\licenses"

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "Open {#AppName}"; Flags: nowait postinstall skipifsilent

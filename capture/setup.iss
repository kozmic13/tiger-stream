[Setup]
AppId=TigerStream.Cosmic13.Windows
AppName=Tiger Stream
AppVersion=0.6.0
AppPublisher=Tiger Stream
AppPublisherURL=https://kozmic13.github.io/tiger-stream/
AppSupportURL=https://github.com/kozmic13/tiger-stream/issues
DefaultDirName={localappdata}\Programs\Tiger Stream
DefaultGroupName=Tiger Stream
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
MinVersion=10.0.22000
OutputDir=..\release
OutputBaseFilename=TigerStream_Setup
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\TigerStream.exe
SetupIconFile=TigerStream.ico
AppMutex=Local\TigerStream.Capture
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Tasks]
Name: "desktopicon"; Description: "Criar um atalho na área de trabalho"; GroupDescription: "Atalhos"

[Files]
Source: "..\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Tiger Stream"; Filename: "{app}\TigerStream.exe"; WorkingDir: "{app}"
Name: "{autodesktop}\Tiger Stream"; Filename: "{app}\TigerStream.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Classes\tigerstream"; ValueType: string; ValueName: ""; ValueData: "URL:Tiger Stream"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\tigerstream"; ValueType: string; ValueName: "URL Protocol"; ValueData: ""
Root: HKCU; Subkey: "Software\Classes\tigerstream\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: """{app}\TigerStream.exe"",0"
Root: HKCU; Subkey: "Software\Classes\tigerstream\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\TigerStream.exe"" ""%1"""

[Run]
Filename: "{app}\TigerStream.exe"; Description: "Abrir Tiger Stream"; Flags: postinstall nowait skipifsilent unchecked

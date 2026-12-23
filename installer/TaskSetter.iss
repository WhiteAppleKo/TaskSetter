; TaskSetter 설치 파일 스크립트 (Inno Setup 6 이상)
; 직접 컴파일하지 말고 build.ps1을 실행한다. 버전(AppVersion)을 csproj에서 읽어 넘겨 준다.

#ifndef AppVersion
  #error build.ps1로 실행하세요. AppVersion이 필요합니다.
#endif

[Setup]
; AppId는 바꾸지 않는다. 바꾸면 새 버전이 업데이트가 아니라 다른 앱으로 설치된다.
AppId=WhiteAppleKo.TaskSetter
AppName=TaskSetter
AppVersion={#AppVersion}
AppPublisher=WhiteAppleKo
AppPublisherURL=https://github.com/WhiteAppleKo/TaskSetter
; 설정을 실행 폴더의 Data\Storage에 저장하므로 관리자 권한 없이 쓸 수 있는 사용자 폴더에 설치한다.
DefaultDirName={localappdata}\Programs\TaskSetter
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
; App.xaml.cs가 만드는 Mutex. 앱이 켜져 있으면 먼저 종료하라고 안내한다.
AppMutex=TaskSetter_Running
UninstallDisplayIcon={app}\TaskSetter.exe
OutputDir=output
OutputBaseFilename=TaskSetter-Setup-{#AppVersion}
WizardStyle=modern
Compression=lzma2
SolidCompression=yes

[Languages]
Name: "korean"; MessagesFile: "compiler:Languages\Korean.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[Files]
Source: "publish\*"; DestDir: "{app}"; Flags: recursesubdirs createallsubdirs ignoreversion

[Icons]
Name: "{userprograms}\TaskSetter"; Filename: "{app}\TaskSetter.exe"
Name: "{userdesktop}\TaskSetter"; Filename: "{app}\TaskSetter.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\TaskSetter.exe"; Description: "{cm:LaunchProgram,TaskSetter}"; Flags: nowait postinstall skipifsilent

[Code]
const
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';

// 제거할 때 이 설치본이 등록한 시작 프로그램 항목을 지운다. 다른 위치의 TaskSetter가 등록한 것은 둔다.
// 유저 설정(Data\Storage)은 지우지 않는다. 다시 설치하면 그대로 이어서 쓴다.
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Command: String;
begin
  if (CurUninstallStep = usPostUninstall)
    and RegQueryStringValue(HKEY_CURRENT_USER, RunKey, 'TaskSetter', Command)
    and (Pos(Lowercase(ExpandConstant('{app}\TaskSetter.exe')), Lowercase(Command)) > 0) then
    RegDeleteValue(HKEY_CURRENT_USER, RunKey, 'TaskSetter');
end;

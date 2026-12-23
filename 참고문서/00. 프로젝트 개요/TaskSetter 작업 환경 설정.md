# TaskSetter 작업 환경 설정

Dec 7, 2026 · 갱신 Dec 22, 2026 · @KWT

## 개요

TaskSetter는 Windows PC의 편의 기능을 모아 두는 트레이 상주형 데스크톱 프로그램이다. 첫 기능은 단축키로 여는 바로가기 모음 런처(Quick UI)다.

UI 프레임워크는 MAUI가 아니라 WPF를 쓴다. 전역 단축키, 트레이 아이콘, 커서 위치 팝업 같은 Windows 전용 기능을 다루기 쉽기 때문이다.

## 개발 환경

Rider와 .NET 10 SDK만 있으면 개발을 시작할 수 있다. 솔루션과 프로젝트는 서로 다른 폴더에 생성한다.

| 항목 | 값 | 비고 |
| --- | --- | --- |
| OS | Windows | WPF는 Windows에서만 실행된다 |
| IDE | JetBrains Rider (최신 버전) | .NET 10 프로젝트를 인식하려면 최신 버전을 유지한다 |
| SDK | .NET 10 SDK (LTS) | 2028년 11월까지 지원된다 |
| 언어 | C# |  |
| UI 프레임워크 | WPF | 트레이 아이콘(`NotifyIcon`)에만 Windows Forms를 함께 쓴다 |
| 버전 관리 | Git | 프로젝트를 만들 때 저장소도 같이 생성한다 |
| 솔루션 폴더 | `C:\Users\kot77\RiderProjects\TaskSetter` | `TaskSetter.sln`이 있는 곳 |
| 프로젝트 폴더 | `C:\Users\kot77\RiderProjects\TaskSetter\TaskSetter` | `TaskSetter.csproj`와 소스 코드가 있는 곳 |

.NET 8과 .NET 9는 2026년 11월 10일에 지원이 끝나서 쓰지 않는다 ([.NET 지원 정책](https://dotnet.microsoft.com/platform/support/policy/dotnet-core)).

- `TaskSetter.csproj`에 `UseWPF`와 `UseWindowsForms`를 같이 켠다. 이름이 겹치는 `System.Windows.Forms`와 `System.Drawing`은 자동 using에서 뺀다. Windows Forms는 트레이 코드(`Visual/Tray`)에서만 직접 using해서 쓴다.

## 폴더 구조

프로젝트 폴더는 데이터(Data), 동작(Logic), 화면(Visual), 사운드(Sound)로 나눈다.

```
TaskSetter/
├─ Data/
│  ├─ Definitions/   데이터 정의 (QuickSlotData, ModeData, ThemeData …)
│  └─ Storage/       데이터 저장: JSON 파일로 저장하고 불러오는 코드
├─ Logic/
│  ├─ QuickUI/       단축키, 슬롯 편집, 배치 설정, 설치된 앱 목록, 프로그램 분류
│  ├─ Theme/         테마 적용과 교체, 글자 색 자동 계산
│  ├─ Mode/          모드 전환·편집, 종료·금지 프로그램 확인
│  ├─ Macro/         매크로 실행(바로가기), 실행 중인 프로그램 찾기
│  ├─ Storage/       설정 저장 버튼, 창 크기 기억
│  ├─ Startup/       Windows 시작 프로그램 등록
│  └─ Update/        GitHub 최신 릴리스 확인
├─ Visual/
│  ├─ Views/         창 (Quick UI 팝업, 설정, 편집 창, 경고·알림 창)
│  ├─ Dialogs/       파일·프로그램 선택 대화 상자
│  ├─ Styles/        FUI 스타일과 테마 색 반영
│  └─ Tray/          트레이 아이콘
├─ Sound/            클릭·팝업·팝다운 사운드 (아직 비어 있다)
├─ App.xaml(.cs)     앱 시작: 설정 창을 만들고, 트레이 상주
└─ TaskSetter.csproj
```

- `MainWindow`는 쓰지 않는다. `App.xaml`에 `StartupUri`가 없고, `App.xaml.cs`가 설정 창을 만든다. 창을 모두 닫아도 앱이 꺼지지 않도록 `ShutdownMode="OnExplicitShutdown"`을 쓴다.
- 타이머 같은 확장 기능은 나중에 `Logic/Timer`처럼 같은 방식으로 추가한다.

## 코드 규칙

- **데이터는 값만 가진다.** 실행·편집 같은 동작은 `Logic`이 맡는다.
- **Logic은 인터페이스와 구현을 함께 만든다.** 인터페이스(`IModeSwitcher` 등)를 먼저 쓰고 구현(`ModeSwitcher`)을 쓴다.
- **Visual은 Logic 인터페이스의 public 메서드만 부른다.** 유저가 누르는 버튼도 마찬가지다. 예: Quick UI의 톱니 버튼은 `ISettingsOpener.OpenSettings()`를 부른다.
- **저장은 `Data/Storage`의 인터페이스를 거친다.** 파일 형식(JSON)은 `Json…Storage`만 안다.
- **기획서에 없는 데이터 클래스나 설정 저장 위치는 만들기 전에 먼저 정한다.**
- 색은 하드코딩하지 않고 테마 리소스(`DynamicResource`)로 쓴다. 그래야 테마를 바꾸면 바로 반영된다.
- 코드의 주석과 화면 문구는 한국어로 쓴다.

## 빌드와 배포

### 빌드 결과

Rider로 빌드하면 아래 폴더에 실행 파일이 생긴다. Release로 빌드하면 `Debug`가 `Release`로 바뀐다.

```
C:\Users\kot77\RiderProjects\TaskSetter\TaskSetter\bin\Debug\net10.0-windows\TaskSetter.exe
```

- 설정은 실행 파일 옆 `Data\Storage`에 저장된다. 그래서 Debug와 Release, 배포본은 설정을 따로 가진다.
- TaskSetter가 켜져 있으면 실행 파일이 잠겨서 다시 빌드할 수 없다. 트레이 아이콘의 **종료**로 끄고 빌드한다.

### 배포

설치 파일은 Inno Setup(무료, 6 이상 · 지금은 7.1.1)으로 만든다. 처음 한 번 [공식 사이트](https://jrsoftware.org/isdl.php)에서 받아 설치해 둔다.

새 버전을 낼 때마다:

1. `TaskSetter.csproj`의 `<Version>`을 올린다. 버전은 여기 한 곳에만 적는다.
2. 설치 파일을 만든다. publish(Self-contained라 .NET이 없는 PC에서도 실행)와 Inno Setup 컴파일을 이어서 한다.

   ```powershell
   powershell -ExecutionPolicy Bypass -File installer\build.ps1
   ```

3. GitHub 저장소의 Releases에 `v1.0.0` 형식의 태그로 새 릴리스를 만들고 `installer\output\TaskSetter-Setup-<버전>.exe`를 첨부한다. Pre-release로 올리면 앱이 알리지 않는다.

- 설치 위치는 `%LocalAppData%\Programs\TaskSetter`다. 관리자 권한이 필요 없고, 실행 폴더에 설정을 저장할 수 있다. 새 버전을 덮어 설치하거나 제거해도 설정(`Data\Storage`)은 남는다.
- `installer/TaskSetter.iss`의 `AppId`는 바꾸지 않는다. 바꾸면 업데이트가 아니라 다른 앱으로 설치된다.
- 시작 프로그램 등록은 등록할 때 실행한 exe 경로를 기록한다. 배포본을 쓰기 시작하면 배포본에서 토글을 다시 켜야 한다.

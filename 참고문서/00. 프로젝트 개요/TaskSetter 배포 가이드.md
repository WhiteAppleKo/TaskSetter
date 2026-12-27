# TaskSetter 배포 가이드

Dec 23, 2026 · @KWT

설치 파일을 만들어 GitHub Releases에 올리는 방법이다. 상황에 맞는 쪽만 따라 하면 된다.

- [.csproj 파일이란](#csproj-파일이란)
- [A. 처음 만들 때](#a-처음-만들-때-v100)
- [B. 버전을 업데이트할 때](#b-버전을-업데이트할-때)

명령은 모두 Rider 터미널에서 솔루션 폴더(`TaskSetter.sln`이 있는 곳)를 기준으로 실행한다.

## .csproj 파일이란

`TaskSetter/TaskSetter.csproj`는 C# 프로젝트의 설정 파일이다. 앱을 어떤 형태로, 어떤 버전으로 빌드할지가 적혀 있고, Rider와 `dotnet` 명령이 이 파일을 읽어 앱을 만든다. 소스 코드가 아니라 XML 형식의 텍스트 파일이다.

여는 방법: Rider 솔루션 창에서 `TaskSetter` 프로젝트(솔루션이 아니라 그 아래 항목)를 우클릭하고 **Edit → Edit 'TaskSetter.csproj'**를 고른다. 메모장 같은 텍스트 편집기로 열어도 된다.

| 항목 | 지금 값 | 뜻 |
| --- | --- | --- |
| `OutputType` | `WinExe` | 콘솔 창 없이 뜨는 Windows 앱(exe)으로 만든다 |
| `Version` | `1.0.0` | 앱 버전. **배포할 때 고치는 것은 이 값뿐이다** |
| `TargetFramework` | `net10.0-windows` | .NET 10의 Windows용으로 빌드한다 |
| `Nullable` | `enable` | null이 될 수 있는 값을 잘못 쓰면 빌드할 때 경고한다 |
| `ImplicitUsings` | `enable` | 자주 쓰는 `using`을 자동으로 넣는다 |
| `UseWPF` | `true` | 화면을 WPF로 만든다 |
| `UseWindowsForms` | `true` | 트레이 아이콘에 필요한 Windows Forms를 함께 쓴다 |
| `Using Remove` | `System.Windows.Forms`, `System.Drawing` | WPF와 이름이 겹치는 자동 `using`을 뺀다 |

`Version`에 적은 값은 세 곳에 쓰인다.

- 앱의 현재 버전: 업데이트를 확인할 때 GitHub 릴리스 태그와 비교한다.
- 설치 파일 이름: `TaskSetter-Setup-1.0.0.exe`
- Windows의 앱 목록에 표시되는 버전

GitHub 릴리스 태그는 자동으로 바뀌지 않으므로 직접 맞춰야 한다. 나머지 항목은 배포할 때 건드리지 않는다. 잘못 바꾸면 빌드가 안 될 수 있다.

## A. 처음 만들 때 (v1.0.0)

### 1. 준비 (한 번만)

- [Inno Setup](https://jrsoftware.org/isdl.php)을 설치한다. 6 이상이면 된다.
- GitHub에 프로젝트 관리자 계정으로 로그인한다. 저장소에 쓰기 권한이 없는 계정이면 릴리스 만들기 버튼이 보이지 않는다.

### 2. 버전 확인

`TaskSetter/TaskSetter.csproj`의 버전이 `1.0.0`인지 확인한다.

```xml
<Version>1.0.0</Version>
```

### 3. 설치 파일 만들기

```powershell
powershell -ExecutionPolicy Bypass -File installer\build.ps1
```

마지막에 `완료: …`가 나오면 `installer\output\TaskSetter-Setup-1.0.0.exe`가 생긴 것이다.

### 4. 설치해 보기

1. 켜져 있는 TaskSetter를 트레이 메뉴의 **종료**로 끈다.
2. 만든 설치 파일을 실행해 설치하고, 앱이 잘 켜지는지 확인한다.
3. **Windows 시작 시 실행**을 쓰려면 설치한 앱에서 토글을 켠다. 개발 중인 빌드에서 켠 것은 설치한 앱에 적용되지 않는다.

### 5. 커밋하고 푸시

소스를 커밋하고 푸시한다. 릴리스 태그는 GitHub에 올라간 소스에 붙으므로 릴리스보다 먼저 해야 한다. 설치 파일은 `.gitignore`에 있어 커밋되지 않는다.

### 6. GitHub에 릴리스 올리기

1. GitHub 저장소의 **Code** 탭 오른쪽에서 **Releases**를 누르고, **Create a new release**(릴리스가 이미 있으면 **Draft a new release**)를 누른다.
2. 태그에 `v1.0.0`을 입력하고 새로 만든다. Target은 방금 푸시한 브랜치로 둔다.
3. 제목과 설명을 적는다.
4. `installer\output\TaskSetter-Setup-1.0.0.exe`를 첨부하고 업로드가 끝날 때까지 기다린다.
5. **Set as a pre-release**는 체크하지 않고 **Publish release**를 누른다.

## B. 버전을 업데이트할 때

예: 1.0.0 → 1.1.0

### 1. 버전 올리기

`TaskSetter/TaskSetter.csproj`에서 이 한 줄만 바꾼다. `installer/TaskSetter.iss`는 고치지 않는다.

```xml
<Version>1.1.0</Version>
```

| 바뀐 내용 | 올리는 자리 | 예 |
| --- | --- | --- |
| 버그 수정 | 셋째 | 1.0.0 → 1.0.1 |
| 기능 추가 | 둘째 | 1.0.1 → 1.1.0 |
| 크게 바뀜 | 첫째 | 1.1.0 → 2.0.0 |

### 2. 설치 파일 만들기

```powershell
powershell -ExecutionPolicy Bypass -File installer\build.ps1
```

`installer\output\TaskSetter-Setup-1.1.0.exe`가 생긴다.

### 3. 덮어 설치해 보기

1. 설치해 둔 이전 버전을 트레이 메뉴의 **종료**로 끈다.
2. 제거하지 않고 새 설치 파일을 그대로 실행한다.
3. 앱이 잘 켜지고 이전 설정(모드·슬롯·테마)이 남아 있는지 확인한다.

### 4. 커밋하고 푸시

버전을 올린 `TaskSetter.csproj`까지 함께 커밋하고 푸시한다.

### 5. GitHub에 릴리스 올리기

A의 6번과 같다. 태그는 `v1.1.0`, 첨부 파일은 `TaskSetter-Setup-1.1.0.exe`로 한다. 이전 릴리스는 지우지 않아도 된다.

### 6. 쓰는 사람에게 보이는 것

이전 버전을 쓰는 사람이 앱을 켜면 "새 버전 1.1.0이 나왔습니다" 문구가 뜬다. **다운로드** 버튼을 누르면 새 설치 파일이 다운로드 폴더에 받아진다(1.1.3 이하는 릴리스 페이지가 열리므로 직접 받는다). 릴리스에 첨부한 파일 이름이 `TaskSetter-Setup-`으로 시작하는 `.exe`여야 한다. 받은 뒤에는 앱을 종료하고 덮어 설치하면 된다.

이미 켜져 있는 앱에는 저절로 뜨지 않는다. 앱을 다시 켜거나 설정 창의 **업데이트 확인** 버튼을 누르면 확인한다.

## 꼭 지킬 것

- **태그와 csproj의 버전을 맞춘다.** 앱은 태그의 버전과 자기 버전을 비교한다. 태그만 올리고 csproj를 올리지 않으면 새로 설치해도 업데이트 문구가 계속 뜬다.
- **태그는 `v1.1.0` 형식으로 쓴다.** `v1.1.0-beta`나 `최신버전` 같은 태그는 앱이 읽지 못한다.
- **`installer/TaskSetter.iss`의 `AppId`는 바꾸지 않는다.** 바꾸면 업데이트가 아니라 다른 앱으로 설치된다.
- **올린 릴리스에 문제가 있으면 파일을 바꿔치기하지 말고 버전을 올려 다시 낸다.** 이미 설치한 사람은 버전이 같으면 알림을 받지 못한다.

## 문제가 생겼을 때

| 증상 | 해결 |
| --- | --- |
| `Inno Setup이 없습니다` | Inno Setup을 기본 위치에 설치하고 다시 실행한다 |
| `csproj의 Version은 1.2.3 형식이어야 합니다` | `<Version>`을 숫자 세 자리로 적는다 |
| `publish에 실패했습니다` | 바로 위에 나온 빌드 오류를 고친다. 파일이 사용 중이라고 나오면 켜져 있는 TaskSetter를 종료한다 |
| Inno Setup 창에서 컴파일하면 `AppVersion이 필요합니다` | iss를 직접 컴파일하지 말고 `build.ps1`을 실행한다 |
| 설치할 때 TaskSetter가 실행 중이라고 나온다 | 창의 X가 아니라 트레이 메뉴의 **종료**로 끈다 |
| 설치할 때 "Windows의 PC 보호"가 뜬다 | 코드 서명이 없어서 뜬다. **추가 정보 → 실행**을 누른다 |
| 업데이트 문구가 안 뜬다 | 앱을 다시 켠다. 태그가 설치된 버전보다 높은지, Pre-release나 Draft로 올리지 않았는지 확인한다 |
| 릴리스 만들기 버튼이 없다 | 프로젝트 관리자 계정(저장소에 쓰기 권한이 있는 계정)으로 로그인했는지 확인한다 |

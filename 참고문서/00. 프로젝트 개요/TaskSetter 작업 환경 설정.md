# TaskSetter 작업 환경 설정

Dec 7, 2026 · @KWT

## 개요

TaskSetter는 Windows PC의 편의 기능을 모아 두는 트레이 상주형 데스크톱 프로그램이다. 첫 기능은 단축키나 바탕화면 우클릭으로 여는 바로가기 모음 런처다.

UI 프레임워크는 MAUI가 아니라 WPF를 쓴다. 전역 단축키, 트레이 아이콘, 커서 위치 팝업 같은 Windows 전용 기능을 다루기 쉽기 때문이다.

## 개발 환경

Rider와 .NET 10 SDK만 있으면 개발을 시작할 수 있다. 솔루션과 프로젝트는 서로 다른 폴더에 생성한다.

| 항목 | 값 | 비고 |
| --- | --- | --- |
| OS | Windows | WPF는 Windows에서만 실행된다 |
| IDE | JetBrains Rider (최신 버전) | .NET 10 프로젝트를 인식하려면 최신 버전을 유지한다 |
| SDK | .NET 10 SDK (LTS) | 2028년 11월까지 지원된다 |
| 언어 | C# |  |
| UI 프레임워크 | WPF |  |
| 버전 관리 | Git | 프로젝트를 만들 때 저장소도 같이 생성한다 |
| 솔루션 폴더 | `C:\Users\kot77\RiderProjects\TaskSetter` | `TaskSetter.sln`이 있는 곳 |
| 프로젝트 폴더 | `C:\Users\kot77\RiderProjects\TaskSetter\TaskSetter` | `TaskSetter.csproj`와 소스 코드가 있는 곳 |

.NET 8과 .NET 9는 2026년 11월 10일에 지원이 끝나서 쓰지 않는다 ([.NET 지원 정책](https://dotnet.microsoft.com/platform/support/policy/dotnet-core)).

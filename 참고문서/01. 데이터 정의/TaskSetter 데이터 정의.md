# TaskSetter 데이터 정의

Dec 9, 2026 · 갱신 Dec 31, 2026 · @KWT

## 개요

`TaskSetter/Data/Definitions`에 정의된 데이터 목록이다. 데이터는 값만 가지고, 실행·편집 같은 동작은 `Logic`이 맡는다. 기능 전체의 흐름은 [TaskSetter 기획 개요](../00.%20프로젝트%20개요/TaskSetter%20기획%20개요.md)에 있다.

### 문서 목록

| 문서 | 내용 |
| --- | --- |
| [01. Quick UI 데이터](./01.%20Quick%20UI%20데이터.md) | 슬롯, 저장된 슬롯, 아이콘, 단축키, 배치 |
| [02. 모드 데이터](./02.%20모드%20데이터.md) | 모드, 종료·금지 프로그램, 경고 주기 |
| [03. 프로그램 분류 데이터](./03.%20프로그램%20분류%20데이터.md) | 프로그램 선택 창의 분류 |
| [04. 테마 데이터](./04.%20테마%20데이터.md) | 테마 색과 자동 계산되는 색 |
| [05. 창 크기 데이터](./05.%20창%20크기%20데이터.md) | 창의 마지막 크기 |
| [06. 데이터 저장](./06.%20데이터%20저장.md) | 저장 폴더·파일, 저장 시점, `modes.json` 예시 |
| [07. 앱 설정 데이터](./07.%20앱%20설정%20데이터.md) | 앱 공통 설정과, 용도별 설정을 모두 가진 `AppSettingData` |

### 데이터 목록

| 데이터 | 종류 | 한 줄 설명 | 파일 |
| --- | --- | --- | --- |
| [`AppSettingData`](./07.%20앱%20설정%20데이터.md#appsettingdata) | 클래스 | 앱 전체 설정 (트레이로 숨기기 + 용도별 설정 데이터) | `AppSettingData.cs` |
| [`QuickSlotData`](./01.%20Quick%20UI%20데이터.md#quickslotdata) | 클래스 | Quick UI 슬롯 하나 = 매크로 1개 (바로가기) | `QuickSlotData.cs` |
| [`SavedSlotData`](./01.%20Quick%20UI%20데이터.md#savedslotdata) | 클래스 | 저장된 슬롯 목록 (다른 모드에서 골라 추가) | `SavedSlotData.cs` |
| [`Icon`](./01.%20Quick%20UI%20데이터.md#icon) | 클래스 | 아이콘 하나 (파일 경로 또는 이미지 직접 삽입) | `Icon.cs` |
| [`ModeData`](./02.%20모드%20데이터.md#modedata) | 클래스 | 모드 하나 (실행 매크로 + 슬롯 목록 + 종료·금지 프로그램) | `ModeData.cs` |
| [`ProgramData`](./02.%20모드%20데이터.md#programdata) | 클래스 | 프로그램 하나 (모드의 종료 프로그램·금지 프로그램에 같이 쓴다) | `ProgramData.cs` |
| [`WarningData`](./02.%20모드%20데이터.md#warningdata) | 클래스 | 금지 프로그램 경고 설정 (다시 알림 주기) | `WarningData.cs` |
| [`CategoryData`](./03.%20프로그램%20분류%20데이터.md#categorydata) | 클래스 | 프로그램 분류 하나 (예: "게임")와 그 분류에 넣은 프로그램 목록 | `CategoryData.cs` |
| [`ProgramCategoryData`](./03.%20프로그램%20분류%20데이터.md#programcategorydata) | 클래스 | 프로그램 분류 설정 (분류 목록) | `ProgramCategoryData.cs` |
| [`WindowSizeData`](./05.%20창%20크기%20데이터.md#windowsizedata) | 클래스 | 크기를 바꿀 수 있는 창의 마지막 크기 | `WindowSizeData.cs` |
| [`HotkeyData`](./01.%20Quick%20UI%20데이터.md#hotkeydata) | 클래스 | Quick UI를 띄우는 전역 단축키와 팝업 위치 | `HotkeyData.cs` |
| [`QuickSlotLayoutData`](./01.%20Quick%20UI%20데이터.md#quickslotlayoutdata) | 클래스 | Quick UI 슬롯 배치 (리스트/격자, 한 화면 칸 수) | `QuickSlotLayoutData.cs` |
| [`ThemeData`](./04.%20테마%20데이터.md#themedata) | 클래스 | 이름 붙은 테마 색상 (네온·배경·경고, 배경 불투명도). 여러 개 저장 | `ThemeData.cs` |
| [`E_Data`](#e_data) | enum | 데이터 종류 구분 | `E_Data.cs` |
| [`E_IconSource`](./01.%20Quick%20UI%20데이터.md#e_iconsource) | enum | 아이콘을 어디서 가져오는지 | `E_IconSource.cs` |
| [`E_SlotLayout`](./01.%20Quick%20UI%20데이터.md#e_slotlayout) | enum | 슬롯 배치 형태 (리스트/격자) | `E_SlotLayout.cs` |
| [`E_RunningAction`](./01.%20Quick%20UI%20데이터.md#e_runningaction) | enum | 관리자 권한 실행 시 프로그램이 이미 켜져 있으면 할 일 | `E_RunningAction.cs` |

### 관계

```
ModeData (여러 개, 그중 하나가 현재 모드)
 ├─ StartMacros     : List<QuickSlotData>
 ├─ Slots           : List<QuickSlotData>
 │                      └─ Icon : Icon
 ├─ EndPrograms     : List<ProgramData>
 └─ BlockedPrograms : List<ProgramData>

AppSettingData (앱 전체 1개, 모든 모드 공통)
 ├─ HideToTray  : bool
 ├─ Hotkey      : HotkeyData
 ├─ Layout      : QuickSlotLayoutData
 ├─ Warning     : WarningData
 ├─ Categories  : ProgramCategoryData
 │                 └─ Categories : List<CategoryData>
 │                                   └─ Programs : List<ProgramData>
 ├─ SavedSlots  : SavedSlotData
 │                 └─ Slots : List<QuickSlotData>
 ├─ WindowSizes : WindowSizeData
 └─ Theme       : ThemeData (지금 쓰는 테마)
```

## E_Data

데이터 종류를 구분한다.

| 값 | 설명 |
| --- | --- |
| `E_QuickSlotData` | `QuickSlotData` |
| `E_ThemeData` | `ThemeData` |
| `E_ModeData` | `ModeData` |
| `E_HotkeyData` | `HotkeyData` |
| `E_ProgramData` | `ProgramData` |
| `E_WarningData` | `WarningData` |
| `E_CategoryData` | `CategoryData` |
| `E_ProgramCategoryData` | `ProgramCategoryData` |
| `E_WindowSizeData` | `WindowSizeData` |
| `E_AppSettingData` | `AppSettingData` |
| `E_SavedSlotData` | `SavedSlotData` |

## 아직 정하지 않은 것

- `ThemeData`의 사운드 (클릭·팝업·팝다운)
- 저장한 설정을 마지막 저장 상태로 되돌리는 기능 (지금은 앱을 다시 켜야 한다)
- `ModeData.StartMacros`의 프로그램이 이미 켜져 있을 때: 관리자 권한 실행을 켠 슬롯이 아니면 그대로 다시 실행한다(프로그램에 따라 창이 하나 더 뜬다). 일단 그대로 두기로 했다.

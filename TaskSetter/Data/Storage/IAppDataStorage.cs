using TaskSetter.Data.Definitions;

namespace TaskSetter.Data.Storage;

/// <summary>한 번에 저장하는 설정 묶음: 모드 목록(+현재 모드), 단축키, 슬롯 배치, 금지 프로그램 경고, 프로그램 분류.</summary>
public record AppData(IReadOnlyList<ModeData> Modes, ModeData Current, HotkeyData Hotkey, QuickSlotLayoutData Layout,
    WarningData Warning, ProgramCategoryData Categories);

/// <summary>
/// 모드·단축키·슬롯 배치를 실행 폴더의 Data\Storage 아래 종류별 폴더에 저장한다.
/// 슬롯 아이콘 중 직접 삽입한 이미지는 크기를 줄여 Icon 폴더에 따로 저장한다.
/// </summary>
public interface IAppDataStorage
{
    /// <summary>저장 폴더(Data\Storage).</summary>
    string RootPath { get; }

    /// <summary>저장된 모드 목록과 현재 모드 위치. 없거나 읽지 못하면 null.</summary>
    (List<ModeData> Modes, int CurrentIndex)? LoadModes();

    /// <summary>저장된 단축키 설정. 없거나 읽지 못하면 null.</summary>
    HotkeyData? LoadHotkey();

    /// <summary>저장된 슬롯 배치. 없거나 읽지 못하면 null.</summary>
    QuickSlotLayoutData? LoadLayout();

    /// <summary>저장된 금지 프로그램 경고 설정. 없거나 읽지 못하면 null.</summary>
    WarningData? LoadWarning();

    /// <summary>저장된 프로그램 분류. 없거나 읽지 못하면 null.</summary>
    ProgramCategoryData? LoadCategories();

    /// <returns>모두 저장했으면 true.</returns>
    bool Save(AppData data);

    /// <summary>저장하면 파일에 쓰일 내용(비교용). 저장된 것과 같으면 바뀐 게 없다.</summary>
    string Describe(AppData data);
}

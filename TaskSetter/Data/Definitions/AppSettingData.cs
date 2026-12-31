namespace TaskSetter.Data.Definitions;

/// <summary>
/// 앱 전체 설정. 앱에 하나만 있고 모든 모드에 공통이다.
/// 어느 용도에도 속하지 않는 앱 공통 설정은 직접 가지고, 용도별 설정은 그 데이터 클래스로 가진다.
/// 모드(ModeData)는 설정이 아니라 유저가 만드는 내용이라 여기에 넣지 않는다.
/// </summary>
public class AppSettingData
{
    public E_Data DataType { get; } = E_Data.E_AppSettingData;

    /// <summary>설정 창의 X를 눌렀을 때 트레이로 숨길지. false면 종료할지 확인하는 창을 띄운다.</summary>
    public bool HideToTray { get; set; } = true;

    /// <summary>Quick UI 단축키와 팝업 위치.</summary>
    public HotkeyData Hotkey { get; init; } = new();

    /// <summary>Quick UI 슬롯 배치.</summary>
    public QuickSlotLayoutData Layout { get; init; } = new();

    /// <summary>금지 프로그램 경고.</summary>
    public WarningData Warning { get; init; } = new();

    /// <summary>프로그램 분류.</summary>
    public ProgramCategoryData Categories { get; init; } = new();

    /// <summary>저장된 슬롯 목록. 모드에 슬롯을 추가할 때 고른다.</summary>
    public SavedSlotData SavedSlots { get; init; } = new();

    /// <summary>창의 마지막 크기.</summary>
    public WindowSizeData WindowSizes { get; init; } = new();

    /// <summary>지금 화면에 쓰는 테마. 저장해 둔 테마 목록은 IThemeSettings가 관리한다.</summary>
    public ThemeData Theme { get; init; } = new();
}

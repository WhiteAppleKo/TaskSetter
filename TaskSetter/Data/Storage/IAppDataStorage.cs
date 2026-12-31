using TaskSetter.Data.Definitions;

namespace TaskSetter.Data.Storage;

/// <summary>
/// 저장 버튼으로 한 번에 저장하는 묶음: 모드 목록(+현재 모드)과 앱 설정.
/// 앱 설정 중 단축키·슬롯 배치·금지 프로그램 경고·프로그램 분류·저장된 슬롯만 저장 버튼으로 저장한다.
/// </summary>
public record AppData(IReadOnlyList<ModeData> Modes, ModeData Current, AppSettingData Settings);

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

    /// <summary>
    /// 저장된 앱 설정. 용도별 파일을 읽어 채우고, 없거나 읽지 못한 것은 기본값으로 둔다.
    /// 테마는 기본값이며 IThemeSettings가 저장된 테마로 채운다.
    /// </summary>
    AppSettingData LoadSettings();

    /// <summary>저장된 슬롯 목록 파일이 있는지. 없으면(이 기능이 생기기 전의 설정) 모드의 슬롯으로 목록을 채운다.</summary>
    bool HasSavedSlots { get; }

    /// <summary>앱 설정이 직접 가진 값(트레이로 숨기기)만 저장한다. 용도별 설정은 저장하지 않는다.</summary>
    /// <returns>저장했으면 true.</returns>
    bool SaveAppSetting(AppSettingData settings);

    /// <returns>모두 저장했으면 true.</returns>
    bool Save(AppData data);

    /// <summary>
    /// 저장된 모드 목록에서 현재 모드 위치만 바꿔 저장한다. 저장하지 않은 모드 편집 내용은 쓰지 않는다.
    /// </summary>
    /// <param name="name">현재 모드 이름.</param>
    /// <param name="index">지금 목록에서의 위치. 저장된 목록에 이름이 같은 모드가 여럿이면 이 위치의 것을 고른다.</param>
    /// <returns>저장했으면 true. 저장된 목록에 그 모드가 없거나 저장에 실패하면 false.</returns>
    bool SaveCurrentMode(string name, int index);

    /// <summary>
    /// 저장하면 파일에 쓰일 내용(비교용). 저장된 것과 같으면 바뀐 게 없다.
    /// 현재 모드는 넣지 않는다(모드를 바꾸는 것은 설정 변경이 아니다).
    /// </summary>
    string Describe(AppData data);
}

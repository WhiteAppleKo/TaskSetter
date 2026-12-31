namespace TaskSetter.Logic.Storage;

/// <summary>
/// 모드·단축키·슬롯 배치·금지 프로그램 경고 주기·프로그램 분류·저장된 슬롯을 저장 버튼으로 저장한다. 바꾸기만 하고 저장하지 않으면 앱을 끌 때 사라진다.
/// 테마는 IThemeSettings가, 앱 공통 설정(트레이로 숨기기)은 IAppSettings가 따로 저장한다.
/// </summary>
public interface ISettingsSaver
{
    /// <summary>저장 폴더(Data\Storage).</summary>
    string FolderPath { get; }

    /// <summary>마지막으로 저장(또는 불러온) 뒤 바뀐 것이 있는지. 현재 모드를 바꾼 것은 치지 않는다(전환할 때 따로 기억한다).</summary>
    bool HasUnsavedChanges { get; }

    /// <summary>지금 설정을 모두 저장한다.</summary>
    /// <returns>저장했으면 true. 쓰기 권한이 없는 등으로 실패하면 false.</returns>
    bool Save();
}

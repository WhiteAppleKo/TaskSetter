using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.Storage;

/// <summary>
/// 앱 전체 설정(AppSettingData). 트레이로 숨기기처럼 AppSettingData가 직접 가진 설정은 여기서 바꾸고, 바꾸면 바로 저장한다.
/// 용도별 설정(단축키·배치 등)은 각자의 인터페이스로 바꾼다.
/// </summary>
public interface IAppSettings
{
    /// <summary>용도별 설정을 모두 가진 앱 설정. 앱이 켜져 있는 동안 같은 객체다.</summary>
    AppSettingData Data { get; }

    /// <summary>설정 창의 X를 눌렀을 때 트레이로 숨길지 정하고 바로 저장한다.</summary>
    /// <returns>저장했으면 true. 저장에 실패해도 앱을 끌 때까지는 바꾼 값을 쓴다.</returns>
    bool SetHideToTray(bool hide);
}

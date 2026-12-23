namespace TaskSetter.Logic.Startup;

/// <summary>
/// Windows를 켤 때 TaskSetter가 자동으로 실행되게(시작 프로그램) 등록하거나 뺀다.
/// 따로 저장하는 파일은 없고, 현재 사용자의 Windows 시작 프로그램 목록(레지스트리) 자체가 설정이다.
/// 시작 프로그램으로 켜질 때는 StartupArgument가 붙고, 이때는 설정 창 없이 트레이에만 뜬다.
/// </summary>
public interface IStartupRegistration
{
    /// <summary>
    /// 이 실행 파일이 시작 프로그램으로 등록돼 있고 켜져 있는지.
    /// 작업 관리자 "시작 앱"에서 꺼 두었거나, 다른 위치의 TaskSetter가 등록돼 있으면 false.
    /// </summary>
    bool IsEnabled { get; }

    /// <summary>시작 프로그램에 등록하거나(true) 뺀다(false).</summary>
    /// <returns>바꿨으면 true. 레지스트리에 쓸 수 없으면 false.</returns>
    bool SetEnabled(bool enabled);
}

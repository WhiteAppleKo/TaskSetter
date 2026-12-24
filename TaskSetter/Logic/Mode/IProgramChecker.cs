using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.Mode;

/// <summary>
/// 실행 중인 프로그램을 찾는 것에 더해 끝내는 일까지 한다. 프로그램을 끄는 곳은 여기 하나이며,
/// 종료 프로그램 알림 창과 매크로의 재시작이 함께 쓴다.
/// </summary>
public interface IProgramChecker : IProgramFinder
{
    /// <summary>보이는 창이 있으면 true. 트레이에만 있으면 false.</summary>
    bool HasWindow(ProgramData program);

    /// <summary>
    /// 등록한 것과 다른 프로그램을 꺼야 할 때, 실제로 꺼질 프로그램의 이름들. 폴더로 찾은 것이라 끄기 전에 유저에게 보여 주고 물어야 한다.
    /// 등록한 프로그램 자신을 끄면 되는 경우는 빈 목록.
    /// </summary>
    IReadOnlyList<string> OtherProgramsToExit(ProgramData program);

    /// <summary>일반 권한으로 실행 중이면 true. 실행 중이 아니거나 이미 관리자 권한이면 false.</summary>
    bool IsRunningWithoutAdmin(ProgramData program);

    /// <summary>
    /// 프로그램을 끝낸다(트레이에만 있어도). 그 프로그램이 켠 같은 설치 폴더의 프로그램도 함께 끝낸다.
    /// 관리자 권한 프로그램이면 Windows 권한 확인 창이 뜬다.
    /// </summary>
    /// <param name="force">
    /// true면 창이 열려 있어도 강제로 끝낸다(저장하지 않은 내용은 사라지므로 유저가 고른 때만 쓴다).
    /// false면 창부터 닫아 보고, 저장 확인 등으로 닫히지 않으면 그대로 둔다.
    /// </param>
    /// <returns>끝냈으면 true. 창이 닫히지 않거나, 권한 확인을 거절했거나, 끌 수 없는 프로그램이면 false.</returns>
    bool Exit(ProgramData program, bool force);

    /// <summary>화면이 멈추지 않게 다른 스레드에서 Exit를 한다.</summary>
    Task<bool> ExitAsync(ProgramData program, bool force);
}

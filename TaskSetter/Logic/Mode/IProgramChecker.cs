using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.Mode;

/// <summary>
/// 프로그램(ProgramData)이 실행 중인지 확인하고, 실행 중인 프로그램의 창을 앞으로 가져온다.
/// 프로그램을 직접 닫지는 않는다. 종료 프로그램 알림 창이 쓴다.
/// </summary>
public interface IProgramChecker
{
    /// <summary>목록 중 지금 실행 중인 프로그램만 순서대로 돌려준다.</summary>
    IReadOnlyList<ProgramData> FindRunning(IEnumerable<ProgramData> programs);

    /// <summary>실행 중인 프로그램의 창을 앞으로 가져온다(최소화돼 있으면 복원).</summary>
    /// <returns>가져왔으면 true. 실행 중이 아니거나 창이 없으면(트레이에만 있는 등) false.</returns>
    bool BringToFront(ProgramData program);
}

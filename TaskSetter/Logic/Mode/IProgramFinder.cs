using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.Mode;

/// <summary>
/// 등록한 프로그램이 실행 중인지 찾는다. 금지 프로그램 경고·종료 프로그램 알림·매크로의 재시작이 모두 이것으로 찾는다.
/// 등록한 바로가기가 실제 프로그램을 가리키지 않으면(주소나 런처) 폴더 안의 프로그램이 켜졌는지로 찾는다.
/// </summary>
public interface IProgramFinder
{
    /// <summary>목록 중 지금 실행 중인 프로그램만(트레이에만 있는 것도 포함) 순서대로 돌려준다.</summary>
    IReadOnlyList<ProgramData> FindRunning(IEnumerable<ProgramData> programs);

    /// <summary>실행 중인 프로그램의 창을 앞으로 가져온다(최소화돼 있으면 복원).</summary>
    /// <returns>가져왔으면 true. 실행 중이 아니거나 창이 없으면(트레이에만 있는 등) false.</returns>
    bool BringToFront(ProgramData program);

    /// <summary>실행 중인지 알아낼 방법이 있으면 true. false면 등록해도 경고나 알림이 뜨지 않는다.</summary>
    bool CanFind(ProgramData program);
}

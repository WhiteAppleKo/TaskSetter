using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.QuickUI;

/// <summary>지금 실행 중인 프로그램 목록을 알려 준다.</summary>
public interface IRunningProgramProvider
{
    /// <summary>
    /// 지금 실행 중인 프로그램. 창이 떠 있는 것이 먼저, 그 안에서는 이름순이다. 부를 때마다 새로 읽는다.
    /// 같은 프로그램의 프로세스는 하나로 묶고, 창 없이 도는 Windows 구성 요소와 이 앱은 뺀다.
    /// </summary>
    IReadOnlyList<(ProgramData Program, bool HasWindow)> GetRunningPrograms();
}

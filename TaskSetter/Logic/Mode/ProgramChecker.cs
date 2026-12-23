using TaskSetter.Data.Definitions;
using TaskSetter.Logic.Macro;

namespace TaskSetter.Logic.Mode;

/// <summary>IProgramChecker 구현. RunningProgram으로 실행 중인 프로세스를 찾는다.</summary>
public class ProgramChecker : IProgramChecker
{
    public IReadOnlyList<ProgramData> FindRunning(IEnumerable<ProgramData> programs) =>
        programs.Where(IsRunning).ToList();

    public bool BringToFront(ProgramData program) => RunningProgram.BringToFront(program.AppLink);

    /// <summary>프로그램이 실행 중이면 true.</summary>
    public static bool IsRunning(ProgramData program)
    {
        var processes = RunningProgram.Find(program.AppLink);
        processes.ForEach(p => p.Dispose());
        return processes.Count > 0;
    }
}

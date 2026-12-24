using TaskSetter.Data.Definitions;
using TaskSetter.Logic.Macro;

namespace TaskSetter.Logic.Mode;

/// <summary>IProgramChecker 구현. 찾는 일은 ProgramFinder가, 프로세스를 끝내는 일은 RunningProgram.Exit가 한다.</summary>
public class ProgramChecker : ProgramFinder, IProgramChecker
{
    public ProgramChecker()
        : this(new RunningFolderFinder())
    {
    }

    /// <param name="folders">폴더로 찾아야 하는 프로그램이면 그 폴더를 알려 준다.</param>
    public ProgramChecker(IProgramFolderFinder folders)
        : base(folders)
    {
    }

    public bool HasWindow(ProgramData program) => RunningProgram.HasWindow(program.AppLink, FolderOf(program));

    public IReadOnlyList<string> OtherProgramsToExit(ProgramData program) => FolderOf(program) is { } folder
        ? RunningProgram.RunningPaths()
            .Where(path => ProgramFolder.Contains(folder, path))
            .Select(RunningProgram.NameOf)
            .Distinct(StringComparer.CurrentCultureIgnoreCase)
            .ToList()
        : [];

    public bool IsRunningWithoutAdmin(ProgramData program) =>
        RunningProgram.IsRunningWithoutAdmin(program.AppLink, FolderOf(program));

    public bool Exit(ProgramData program, bool force) => RunningProgram.Exit(program.AppLink, FolderOf(program), force);

    // 권한 확인과 종료를 기다리는 동안 화면이 멈추지 않게 한다. 앱 링크를 셸(COM)에 묻는 일은 STA 스레드에서 한다.
    public Task<bool> ExitAsync(ProgramData program, bool force)
    {
        var folder = FolderOf(program);
        var done = new TaskCompletionSource<bool>();
        var thread = new Thread(() =>
        {
            try
            {
                done.SetResult(RunningProgram.Exit(program.AppLink, folder, force));
            }
            catch (Exception e)
            {
                done.SetException(e);
            }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return done.Task;
    }
}

using TaskSetter.Data.Definitions;
using TaskSetter.Logic.Macro;

namespace TaskSetter.Logic.Mode;

/// <summary>
/// IProgramFinder 구현. 폴더로 찾아야 하는 프로그램은 그 폴더 안의 프로그램으로, 나머지는 바로가기의 실행 파일이나 앱 ID로 찾는다.
/// 어디까지 폴더로 찾을지는 쓰는 쪽이 정한다(금지 프로그램은 WatchFolderFinder, 종료는 RunningFolderFinder).
/// </summary>
public class ProgramFinder : IProgramFinder
{
    private readonly IProgramFolderFinder _folders;

    /// <param name="folders">폴더로 찾아야 하는 프로그램이면 그 폴더를 알려 준다.</param>
    public ProgramFinder(IProgramFolderFinder folders)
    {
        _folders = folders;
    }

    public IReadOnlyList<ProgramData> FindRunning(IEnumerable<ProgramData> programs)
    {
        // 프로그램마다 전체 프로세스를 다시 읽으면 느리므로, 폴더로 찾을 것이 있을 때 한 번만 읽는다.
        IReadOnlyList<string>? running = null;
        return programs
            .Where(p => FolderOf(p) is { } folder
                ? (running ??= RunningProgram.RunningPaths()).Any(path => ProgramFolder.Contains(folder, path))
                : RunningProgram.IsRunning(p.AppLink))
            .ToList();
    }

    public bool BringToFront(ProgramData program) => FolderOf(program) is { } folder
        ? RunningProgram.BringFolderToFront(folder)
        : RunningProgram.BringToFront(program.AppLink);

    public bool CanFind(ProgramData program) =>
        FolderOf(program) != null || RunningProgram.CanFind(program.AppLink);

    /// <summary>폴더로 찾아야 하면 그 폴더. 바로가기의 실행 파일이나 앱 ID로 찾으면 되면 null.</summary>
    protected string? FolderOf(ProgramData program) => _folders.FindFolder(program);
}

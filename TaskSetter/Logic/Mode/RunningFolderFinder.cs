using TaskSetter.Data.Definitions;
using TaskSetter.Logic.Macro;

namespace TaskSetter.Logic.Mode;

/// <summary>
/// 프로그램을 끌 때 폴더로 찾아야 하면 그 폴더를 돌려준다. ProgramChecker가 쓴다. 찾는 순서:
/// <list type="number">
/// <item>바로가기가 주소이거나 여러 프로그램이 함께 쓰는 런처면 설치 폴더(WatchFolderFinder).</item>
/// <item>바로가기의 실행 파일이나 앱이 켜져 있으면 그것만 보면 되므로 null.</item>
/// <item>그래도 없고 바로가기가 런처로 보이면 런처의 폴더(LauncherFolderFinder).</item>
/// </list>
/// </summary>
public class RunningFolderFinder : IProgramFolderFinder
{
    private readonly IProgramFolderFinder _installFolders;
    private readonly IProgramFolderFinder _launcherFolders;

    public RunningFolderFinder()
        : this(new WatchFolderFinder(), new LauncherFolderFinder())
    {
    }

    /// <param name="installFolders">설치 폴더로 찾아야 하는 프로그램이면 그 폴더를 알려 준다.</param>
    /// <param name="launcherFolders">바로가기가 런처로 보이면 런처의 폴더를 알려 준다.</param>
    public RunningFolderFinder(IProgramFolderFinder installFolders, IProgramFolderFinder launcherFolders)
    {
        _installFolders = installFolders;
        _launcherFolders = launcherFolders;
    }

    public string? FindFolder(ProgramData program) =>
        _installFolders.FindFolder(program)
        ?? (_launcherFolders.FindFolder(program) is { } folder && !RunningProgram.IsRunning(program.AppLink) ? folder : null);
}

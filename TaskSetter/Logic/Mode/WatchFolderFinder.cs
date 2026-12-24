using TaskSetter.Data.Definitions;
using TaskSetter.Logic.Macro;

namespace TaskSetter.Logic.Mode;

/// <summary>
/// 바로가기만으로는 실행 여부를 알 수 없는 프로그램의 설치 폴더를 찾는다. 폴더를 돌려주는 경우:
/// <list type="bullet">
/// <item>바로가기가 실행 파일이 아니라 주소일 때(steam://…, https://…)</item>
/// <item>바로가기의 실행 파일이 설치 폴더 밖에 있을 때(여러 프로그램이 함께 쓰는 런처)</item>
/// </list>
/// 바로가기의 실행 파일이나 앱 ID로 찾으면 되는 프로그램은 null이다.
/// </summary>
public class WatchFolderFinder : IProgramFolderFinder
{
    /// <summary>찾은 설치 폴더를 다시 쓰는 시간. 앱을 켜 둔 채 새로 설치하거나 옮긴 것도 이 시간이 지나면 반영된다.</summary>
    private static readonly TimeSpan CacheTime = TimeSpan.FromMinutes(5);

    private readonly IReadOnlyList<IProgramFolderFinder> _finders;
    private readonly Dictionary<string, string?> _folders = new(StringComparer.OrdinalIgnoreCase);
    private DateTime _cachedAt = DateTime.UtcNow;

    /// <summary>번호로 정확히 찾는 Steam 기록을 먼저, 이름으로 찾는 Windows 설치 정보를 다음에 본다.</summary>
    public WatchFolderFinder()
        : this([new SteamFolderFinder(), new InstalledProgramFolderFinder()])
    {
    }

    /// <param name="finders">설치 폴더를 찾는 방법. 앞의 것부터 쓴다.</param>
    public WatchFolderFinder(IReadOnlyList<IProgramFolderFinder> finders)
    {
        _finders = finders;
    }

    public string? FindFolder(ProgramData program)
    {
        if (DateTime.UtcNow - _cachedAt > CacheTime)
        {
            _folders.Clear();
            _cachedAt = DateTime.UtcNow;
        }

        if (!_folders.TryGetValue(program.AppLink, out var folder))
            _folders[program.AppLink] = folder = Read(program);
        return folder;
    }

    private string? Read(ProgramData program)
    {
        var exe = RunningProgram.ExePathOf(program.AppLink);
        if (exe == null && RunningProgram.CanFind(program.AppLink))
            return null; // Store 앱은 앱 ID로 정확히 찾는다.

        var folder = _finders.Select(f => f.FindFolder(program)).FirstOrDefault(f => f != null);
        if (folder == null)
            return null;

        folder = ProgramFolder.Normalize(folder);
        return exe != null && ProgramFolder.Contains(folder, exe) ? null : folder;
    }
}

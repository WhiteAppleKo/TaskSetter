using System.IO;

namespace TaskSetter.Logic.Mode;

/// <summary>프로그램 폴더를 다루는 공통 규칙.</summary>
public static class ProgramFolder
{
    private static readonly string WindowsFolder = Environment.GetFolderPath(Environment.SpecialFolder.Windows);

    private static readonly string[] SharedFolders = new[]
        {
            Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86,
            Environment.SpecialFolder.CommonApplicationData, Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolder.ApplicationData, Environment.SpecialFolder.DesktopDirectory,
        }
        .Select(Environment.GetFolderPath)
        .Where(p => p.Length > 0)
        .ToArray();

    /// <summary>
    /// 프로그램 하나의 폴더로 볼 수 있으면 true. 드라이브나 Program Files, Windows 폴더처럼 여러 프로그램이 함께 든 폴더는
    /// 엉뚱한 프로그램까지 걸리므로 false. 없는 폴더도 false.
    /// </summary>
    public static bool IsUsable(string folder)
    {
        if (!Path.IsPathFullyQualified(folder) || !Directory.Exists(folder))
            return false;

        var path = Normalize(folder);
        return Path.GetPathRoot(path) != path
               && !path.Equals(WindowsFolder, StringComparison.OrdinalIgnoreCase)
               && !Contains(WindowsFolder, path)
               && !SharedFolders.Any(s => s.Equals(path, StringComparison.OrdinalIgnoreCase) || Contains(path, s));
    }

    /// <summary>파일이나 폴더가 folder 안(하위 폴더 포함)에 있으면 true.</summary>
    public static bool Contains(string folder, string path) =>
        path.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

    /// <summary>끝의 \와 / 구분자를 정리한 전체 경로.</summary>
    public static string Normalize(string folder) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
}

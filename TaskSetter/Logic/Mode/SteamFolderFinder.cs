using System.IO;
using System.Security;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.Mode;

/// <summary>
/// Steam 바로가기(steam://rungameid/{번호})의 설치 폴더를 Steam이 남긴 설치 기록에서 찾는다.
/// Steam이 Windows 설치 정보의 폴더 칸을 비워 두는 경우가 많아 따로 읽는다.
/// 특정 프로그램 전용 코드는 넣지 않는 것이 원칙이며, 많이 쓰는 대형 프로그램만 예외로 둔다.
/// <code>
/// {Steam}\steamapps\libraryfolders.vdf              라이브러리 폴더 목록(드라이브마다 있을 수 있다)
/// {라이브러리}\steamapps\appmanifest_{번호}.acf     설치한 프로그램 하나. installdir가 폴더 이름
/// {라이브러리}\steamapps\common\{installdir}        설치 폴더
/// </code>
/// </summary>
public partial class SteamFolderFinder : IProgramFolderFinder
{
    public string? FindFolder(ProgramData program)
    {
        if (SteamLink().Match(program.AppLink) is not { Success: true } link || SteamPath() is not { } steam)
            return null;

        foreach (var library in Libraries(steam))
        {
            var apps = Path.Combine(library, "steamapps");
            var manifest = Read(Path.Combine(apps, $"appmanifest_{link.Groups[1].Value}.acf"));
            if (InstallDir().Match(manifest) is not { Success: true } name)
                continue;

            var folder = Path.Combine(apps, "common", Unescape(name.Groups[1].Value));
            if (name.Groups[1].Length > 0 && Directory.Exists(folder))
                return folder;
        }
        return null;
    }

    private static string? SteamPath()
    {
        try
        {
            return Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
        }
        catch (Exception e) when (e is IOException or SecurityException)
        {
            return null;
        }
    }

    private static IEnumerable<string> Libraries(string steam) =>
        LibraryPath().Matches(Read(Path.Combine(steam, "steamapps", "libraryfolders.vdf")))
            .Select(m => Unescape(m.Groups[1].Value))
            .Prepend(steam);

    /// <summary>파일 내용. 없거나 읽을 수 없으면 빈 글자.</summary>
    private static string Read(string path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllText(path) : "";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return "";
        }
    }

    private static string Unescape(string value) => value.Replace(@"\\", @"\");

    [GeneratedRegex(@"steam://rungameid/(\d+)$", RegexOptions.IgnoreCase)]
    private static partial Regex SteamLink();

    [GeneratedRegex("\"path\"\\s+\"([^\"]+)\"", RegexOptions.IgnoreCase)]
    private static partial Regex LibraryPath();

    [GeneratedRegex("\"installdir\"\\s+\"([^\"]*)\"", RegexOptions.IgnoreCase)]
    private static partial Regex InstallDir();
}

using System.IO;
using System.Security;
using Microsoft.Win32;
using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.Mode;

/// <summary>
/// Windows 설치 정보(제어판 "프로그램 및 기능"의 목록)에서 같은 이름의 설치 폴더를 찾는다.
/// 폴더 칸은 설치 프로그램이 스스로 적는 것이라 비어 있을 수 있다.
/// </summary>
public class InstalledProgramFolderFinder : IProgramFolderFinder
{
    private const string UninstallKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";

    private static readonly (RegistryHive Hive, RegistryView View)[] Places =
    [
        (RegistryHive.LocalMachine, RegistryView.Registry64),
        (RegistryHive.LocalMachine, RegistryView.Registry32),
        (RegistryHive.CurrentUser, RegistryView.Default),
    ];

    public string? FindFolder(ProgramData program)
    {
        var name = Simplify(program.Name);
        return name.Length == 0
            ? null
            : Places.SelectMany(p => FoldersOf(p.Hive, p.View, name)).FirstOrDefault(ProgramFolder.IsUsable);
    }

    private static List<string> FoldersOf(RegistryHive hive, RegistryView view, string name)
    {
        var folders = new List<string>();
        try
        {
            using var root = RegistryKey.OpenBaseKey(hive, view);
            using var list = root.OpenSubKey(UninstallKey);
            foreach (var keyName in list?.GetSubKeyNames() ?? [])
            {
                using var key = list!.OpenSubKey(keyName);
                if (key?.GetValue("DisplayName") is string displayName && Simplify(displayName) == name
                    && key.GetValue("InstallLocation") is string folder && !string.IsNullOrWhiteSpace(folder))
                    folders.Add(folder.Trim().Trim('"'));
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SecurityException)
        {
            // 읽을 수 없는 곳은 건너뛴다.
        }
        return folders;
    }

    /// <summary>글자와 숫자만 남긴 이름. 바로가기 이름에는 / : 같은 기호를 쓸 수 없어 설치 정보의 이름과 조금 다를 수 있다.</summary>
    private static string Simplify(string name) =>
        string.Concat(name.Where(char.IsLetterOrDigit)).ToUpperInvariant();
}

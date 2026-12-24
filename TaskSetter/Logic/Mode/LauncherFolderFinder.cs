using System.IO;
using TaskSetter.Data.Definitions;
using TaskSetter.Logic.Macro;

namespace TaskSetter.Logic.Mode;

/// <summary>
/// 바로가기가 런처로 보이면 런처가 있는 폴더를 돌려준다. 런처는 다른 프로그램을 켜 주고 꺼지므로,
/// 실제로 도는 프로그램은 같은 폴더(하위 포함)에서 찾는다.
/// 런처인지는 바로가기에 "무엇을 켜라"는 명령(인수)이 붙어 있는지로 짐작한다. 확실하지 않으므로
/// 런처 자신이 켜져 있지 않을 때만 쓰고, 이 폴더에서 찾은 것을 끌 때는 유저에게 먼저 묻는다.
/// </summary>
public class LauncherFolderFinder : IProgramFolderFinder
{
    public string? FindFolder(ProgramData program) =>
        RunningProgram.HasArguments(program.AppLink)
        && RunningProgram.ExePathOf(program.AppLink) is { } exe
        && Path.GetDirectoryName(exe) is { } folder && ProgramFolder.IsUsable(folder)
            ? ProgramFolder.Normalize(folder)
            : null;
}

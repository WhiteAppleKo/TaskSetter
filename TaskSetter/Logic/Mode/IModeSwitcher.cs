using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.Mode;

/// <summary>매크로 하나를 실행한 결과.</summary>
public record MacroResult(QuickSlotData Macro, bool Success);

/// <summary>
/// 모드 목록을 들고, 현재 모드를 바꾼다.
/// 바꿀 때는 새 모드의 StartMacros를 위에서부터 실행한다.
/// 이전 모드의 종료 프로그램(EndPrograms) 확인은 바꾸기 전에 IProgramChecker로 따로 한다.
/// </summary>
public interface IModeSwitcher
{
    IReadOnlyList<ModeData> Modes { get; }

    /// <summary>현재 모드. Quick UI는 이 모드의 Slots를 보여 준다.</summary>
    ModeData Current { get; }

    /// <summary>현재 모드가 바뀌면 발생한다.</summary>
    event Action<ModeData>? CurrentChanged;

    /// <summary>새 모드를 목록 끝에 추가한다. 현재 모드는 바뀌지 않는다.</summary>
    ModeData AddMode(string name);

    /// <summary>모드를 목록에서 지운다. 현재 모드나 마지막 하나 남은 모드는 지울 수 없다.</summary>
    /// <returns>지웠으면 true.</returns>
    bool RemoveMode(ModeData mode);

    /// <summary>모드를 바꾸고 새 모드의 실행 매크로를 순서대로 실행한다. 이미 현재 모드면 아무것도 하지 않는다.</summary>
    /// <returns>실행한 매크로마다의 결과(실행 순서대로).</returns>
    IReadOnlyList<MacroResult> SwitchTo(ModeData mode);
}

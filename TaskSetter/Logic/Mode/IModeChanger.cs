using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.Mode;

/// <summary>모드를 바꾼 결과.</summary>
public record ModeChange(ModeData From, ModeData To, IReadOnlyList<MacroResult> Results)
{
    /// <summary>실행하지 못한 매크로의 이름들.</summary>
    public IReadOnlyList<string> FailedNames => Results.Where(r => !r.Success).Select(r => r.Macro.Name).ToList();
}

/// <summary>
/// 유저가 모드를 바꾸는 과정 전체. 이전 모드의 종료 프로그램을 알리고, 알림이 닫히면 모드를 바꾸고 실행 매크로를 실행한다.
/// 설정 창과 Quick UI가 모두 이것으로 모드를 바꾼다.
/// </summary>
public interface IModeChanger
{
    /// <summary>바꾸는 중(종료 프로그램 알림이 떠 있는 동안 포함)이면 true. 이때는 또 바꿀 수 없다.</summary>
    bool IsChanging { get; }

    /// <summary>모드를 바꾸고 실행 매크로까지 실행한 뒤 발생한다.</summary>
    event Action<ModeChange>? Changed;

    /// <returns>바꾼 결과. 이미 현재 모드이거나 바꾸는 중이면 null.</returns>
    ModeChange? Change(ModeData target);
}

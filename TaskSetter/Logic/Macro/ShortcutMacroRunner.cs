using TaskSetter.Data.Definitions;
using TaskSetter.Logic.Mode;

namespace TaskSetter.Logic.Macro;

/// <summary>
/// 지금 지원하는 유일한 매크로인 바로가기(ShortcutMacro)로 실행한다.
/// 다른 종류의 매크로가 생기면 여기서 종류에 따라 나눈다.
/// </summary>
public class ShortcutMacroRunner : IMacroRunner
{
    private readonly IProgramChecker _programs;

    /// <param name="programs">재시작할 프로그램을 찾아 끝낼 때 쓴다.</param>
    public ShortcutMacroRunner(IProgramChecker programs)
    {
        _programs = programs;
    }

    public bool Execute(QuickSlotData macro) => ShortcutMacro.Execute(macro, _programs);
}

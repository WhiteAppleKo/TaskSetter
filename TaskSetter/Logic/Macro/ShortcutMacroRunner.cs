using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.Macro;

/// <summary>
/// 지금 지원하는 유일한 매크로인 바로가기(ShortcutMacro)로 실행한다.
/// 다른 종류의 매크로가 생기면 여기서 종류에 따라 나눈다.
/// </summary>
public class ShortcutMacroRunner : IMacroRunner
{
    public bool Execute(QuickSlotData macro) => ShortcutMacro.Execute(macro);
}

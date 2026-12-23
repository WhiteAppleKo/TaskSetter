using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.Macro;

/// <summary>
/// 매크로(QuickSlotData)를 실행한다. 슬롯 실행·숫자 키·모드 전환 매크로가 모두 이 인터페이스를 거친다.
/// </summary>
public interface IMacroRunner
{
    /// <returns>실행에 성공하면 true, 경로가 비었거나 열 수 없으면 false.</returns>
    bool Execute(QuickSlotData macro);
}

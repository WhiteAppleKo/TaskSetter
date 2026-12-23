using System.Windows;

namespace TaskSetter.Data.Definitions;

/// <summary>
/// 크기를 바꿀 수 있는 창의 마지막 크기. 다시 실행해도 그 크기로 연다. 위치·최대화 상태는 기억하지 않는다.
/// </summary>
public class WindowSizeData
{
    public E_Data DataType { get; } = E_Data.E_WindowSizeData;

    /// <summary>창 이름(예: "Settings", "ModeEditor") → 마지막 크기(최대화했으면 최대화 전 크기). 대소문자 무시.</summary>
    public Dictionary<string, Size> Sizes { get; } = new(StringComparer.OrdinalIgnoreCase);
}

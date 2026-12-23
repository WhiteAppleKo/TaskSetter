namespace TaskSetter.Data.Definitions;

/// <summary>
/// 금지 프로그램 경고 설정. 모든 모드에 공통이다.
/// </summary>
public class WarningData
{
    public const int MinRepeatMinutes = 1;
    public const int MaxRepeatMinutes = 60;

    private int _repeatMinutes = 5;

    public E_Data DataType { get; } = E_Data.E_WarningData;

    /// <summary>금지 프로그램을 닫지 않고 계속 실행 중이면 경고를 다시 띄우는 주기(분). 1~60.</summary>
    public int RepeatMinutes
    {
        get => _repeatMinutes;
        set => _repeatMinutes = Math.Clamp(value, MinRepeatMinutes, MaxRepeatMinutes);
    }
}

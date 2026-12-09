namespace TaskSetter.Data.Definitions;

/// <summary>
/// 모드 하나. PC 사용 상황(작업·게임 등)에 맞춘 설정 묶음.
/// 모드를 바꾸면 이전 모드의 종료 매크로 → 이 모드의 실행 매크로 순서로 실행되고,
/// Quick UI는 이 모드의 Slots로 교체된다.
/// </summary>
public class ModeData
{
    public E_Data DataType { get; } = E_Data.E_ModeData;

    /// <summary>모드 이름. 설정 창과 Quick UI 상단에 표시된다.</summary>
    public string Name { get; set; }

    /// <summary>모드를 실행할 때 위에서부터 순서대로 실행할 매크로(예: 켜야 하는 프로그램).</summary>
    public List<QuickSlotData> StartMacros { get; } = new();

    /// <summary>다른 모드로 바꿔 이 모드를 끝낼 때 위에서부터 순서대로 실행할 매크로.</summary>
    public List<QuickSlotData> EndMacros { get; } = new();

    /// <summary>이 모드의 Quick UI 슬롯 목록.</summary>
    public List<QuickSlotData> Slots { get; } = new();

    public ModeData(string name)
    {
        Name = name;
    }
}

namespace TaskSetter.Data.Definitions;

/// <summary>
/// 저장된 슬롯 목록. 한 번 등록한 슬롯을 다른 모드에서도 골라 추가할 수 있게 보관한다. 모든 모드에 공통이다.
/// 모드의 슬롯과는 별개의 사본이라, 모드에서 슬롯을 지워도 남는다.
/// </summary>
public class SavedSlotData
{
    public E_Data DataType { get; } = E_Data.E_SavedSlotData;

    /// <summary>저장된 슬롯(등록한 순서). 실행 대상이 같은 슬롯은 하나만 둔다.</summary>
    public List<QuickSlotData> Slots { get; } = new();
}

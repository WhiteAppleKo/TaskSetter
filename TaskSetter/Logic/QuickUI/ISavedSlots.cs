using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.QuickUI;

/// <summary>
/// 저장된 슬롯 목록을 관리한다. 슬롯을 등록하거나 고치면 여기에도 남겨, 다른 모드에서 골라 추가할 수 있게 한다.
/// 슬롯은 실행 대상(ShortcutLink)으로 구분한다(대소문자 무시). 바꾼 내용은 설정 저장 버튼(ISettingsSaver)으로 저장한다.
/// </summary>
public interface ISavedSlots
{
    /// <summary>저장된 슬롯(등록한 순서).</summary>
    IReadOnlyList<QuickSlotData> Slots { get; }

    /// <summary>슬롯의 사본을 목록에 남긴다. 실행 대상이 같은 슬롯이 이미 있으면 그 내용을 새 내용으로 바꾼다.</summary>
    void Remember(QuickSlotData slot);

    /// <summary>목록에서 지운다. 모드에 등록된 슬롯은 그대로다.</summary>
    /// <returns>지웠으면 true.</returns>
    bool Remove(QuickSlotData slot);
}

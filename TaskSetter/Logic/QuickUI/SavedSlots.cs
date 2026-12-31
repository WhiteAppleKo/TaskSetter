using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.QuickUI;

/// <summary>ISavedSlots 구현. SavedSlotData를 직접 고친다.</summary>
public class SavedSlots : ISavedSlots
{
    private readonly SavedSlotData _data;

    public SavedSlots(SavedSlotData data)
    {
        _data = data;
    }

    public IReadOnlyList<QuickSlotData> Slots => _data.Slots;

    public void Remember(QuickSlotData slot)
    {
        var existing = _data.Slots.FirstOrDefault(s =>
            s.ShortcutLink.Equals(slot.ShortcutLink, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
            existing.CopyFrom(slot);
        else
            _data.Slots.Add(slot.Copy());
    }

    public bool Remove(QuickSlotData slot) => _data.Slots.Remove(slot);
}

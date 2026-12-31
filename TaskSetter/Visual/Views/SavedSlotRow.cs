using System.Windows.Media;
using TaskSetter.Data.Definitions;
using TaskSetter.Logic.QuickUI;

namespace TaskSetter.Visual.Views;

/// <summary>저장된 슬롯 선택 창 목록 한 줄. 아이콘은 화면에 보일 때 처음 읽는다.</summary>
public class SavedSlotRow : CheckableRow
{
    private readonly Lazy<ImageSource?> _icon;

    /// <param name="inMode">추가하려는 모드에 실행 대상이 같은 슬롯이 이미 있는지.</param>
    public SavedSlotRow(QuickSlotData slot, bool inMode)
    {
        Slot = slot;
        InMode = inMode;
        _icon = new Lazy<ImageSource?>(() => IconLoader.LoadSlotIcon(slot));
    }

    public QuickSlotData Slot { get; }
    public bool InMode { get; }
    public string Name => Slot.Name;
    public string Link => Slot.ShortcutLink;
    public ImageSource? Icon => _icon.Value;
}

using System.Windows.Media;
using TaskSetter.Data.Definitions;

namespace TaskSetter.Visual.Views;

/// <summary>슬롯 목록 한 줄에 표시할 값.</summary>
/// <param name="Number">숫자 키 단축키 표시(1~9). 10번째부터는 빈 문자열.</param>
public record QuickSlotRow(string Number, QuickSlotData Slot, ImageSource? Icon)
{
    public string Name => Slot.Name;
    public string Description => Slot.Description;
    public string Link => Slot.ShortcutLink;
    public bool HasDescription => !string.IsNullOrWhiteSpace(Slot.Description);
}

using System.Windows.Media;
using TaskSetter.Data.Definitions;

namespace TaskSetter.Visual.Views;

/// <summary>슬롯 칸 하나에 표시할 값. Slot이 null이면 빈 칸이다.</summary>
/// <param name="Number">숫자 키 단축키 표시(1~9). 화면의 10번째 칸부터는 빈 문자열.</param>
/// <param name="Index">전체 슬롯 중 몇 번째인지(1부터). 화면 구석에 작게 표시한다.</param>
public record QuickSlotRow(string Number, int Index, QuickSlotData? Slot, ImageSource? Icon)
{
    public bool HasSlot => Slot != null;
    public bool HasNumber => Number != "";
    public string IndexText => Index.ToString("00");
    public string Name => Slot?.Name ?? "EMPTY";
    public string Description => Slot?.Description ?? "";
    public string Link => Slot?.ShortcutLink ?? "";
    public bool HasDescription => !string.IsNullOrWhiteSpace(Slot?.Description);
}

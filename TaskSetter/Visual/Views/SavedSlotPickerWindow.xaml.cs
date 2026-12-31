using System.Windows;
using System.Windows.Controls;
using TaskSetter.Data.Definitions;
using TaskSetter.Logic.QuickUI;

namespace TaskSetter.Visual.Views;

/// <summary>
/// 저장된 슬롯 목록에서 모드에 추가할 슬롯을 체크로 여러 개 고르는 창. 필요 없는 슬롯은 여기서 목록에서 지운다.
/// </summary>
public partial class SavedSlotPickerWindow : Window
{
    private readonly ISavedSlots _savedSlots;
    private readonly List<SavedSlotRow> _rows;

    private SavedSlotPickerWindow(ISavedSlots savedSlots, ModeData mode)
    {
        InitializeComponent();
        WindowSizeKeeper.Attach(this, "SavedSlotPicker"); // 지난번 크기로 연다
        Title = $"저장된 슬롯 → '{mode.Name}' 모드";

        _savedSlots = savedSlots;
        var links = mode.Slots.Select(s => s.ShortcutLink).ToHashSet(StringComparer.OrdinalIgnoreCase);
        _rows = savedSlots.Slots.Select(s => new SavedSlotRow(s, links.Contains(s.ShortcutLink))).ToList();

        _ = new RowChecker(SlotList, RefreshSelection, () => DialogResult = true);
        ApplyFilter();
        Loaded += (_, _) => SearchBox.Focus();
    }

    /// <summary>모드에 추가할 슬롯을 고르는 창을 띄운다.</summary>
    /// <returns>고른 저장된 슬롯(목록 순서). 취소하면 빈 목록. 모드에 넣을 때는 사본을 넣어야 한다.</returns>
    public static IReadOnlyList<QuickSlotData> ShowFor(Window owner, ISavedSlots savedSlots, ModeData mode)
    {
        var window = new SavedSlotPickerWindow(savedSlots, mode) { Owner = owner };
        return window.ShowDialog() == true ? window.CheckedRows.Select(r => r.Slot).ToList() : [];
    }

    private List<SavedSlotRow> CheckedRows => _rows.Where(r => r.IsChecked).ToList();

    private void OnSearchChanged(object sender, TextChangedEventArgs e) => ApplyFilter();

    private void ApplyFilter()
    {
        var keyword = SearchBox.Text.Trim();
        var filtered = _rows
            .Where(r => r.Name.Contains(keyword, StringComparison.CurrentCultureIgnoreCase)
                        || r.Link.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            .ToList();
        SlotList.ItemsSource = filtered;
        CountText.Text = _rows.Count == 0 ? "저장된 슬롯이 없습니다." : $"{filtered.Count} / {_rows.Count}개";
        RefreshSelection();
    }

    private void RefreshSelection()
    {
        var count = CheckedRows.Count;
        SelectButton.IsEnabled = ClearButton.IsEnabled = DeleteButton.IsEnabled = count > 0;
        SelectButton.Content = count > 0 ? $"{count}개 추가" : "추가";
        CheckAllButton.IsEnabled = SlotList.Items.Cast<CheckableRow>().Any(r => !r.IsChecked);
    }

    /// <summary>검색으로 걸러 지금 보이는 줄만 모두 체크한다.</summary>
    private void OnCheckAll(object sender, RoutedEventArgs e)
    {
        foreach (CheckableRow row in SlotList.Items)
            row.IsChecked = true;
        RefreshSelection();
    }

    private void OnClearChecks(object sender, RoutedEventArgs e)
    {
        CheckedRows.ForEach(r => r.IsChecked = false);
        RefreshSelection();
    }

    private void OnDelete(object sender, RoutedEventArgs e)
    {
        var rows = CheckedRows;
        var answer = MessageBox.Show(this,
            $"슬롯 {rows.Count}개를 저장된 목록에서 삭제할까요?\n모드에 등록된 슬롯은 그대로 남습니다.\n\n{string.Join("\n", rows.Take(10).Select(r => r.Name))}{(rows.Count > 10 ? "\n…" : "")}",
            "목록에서 삭제", MessageBoxButton.OKCancel, MessageBoxImage.Warning);
        if (answer != MessageBoxResult.OK)
            return;

        foreach (var row in rows)
        {
            _savedSlots.Remove(row.Slot);
            _rows.Remove(row);
        }
        ApplyFilter();
    }

    private void OnSelect(object sender, RoutedEventArgs e) => DialogResult = true;
}

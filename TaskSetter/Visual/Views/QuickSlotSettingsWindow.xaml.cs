using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TaskSetter.Data.Definitions;
using TaskSetter.Logic.Macro;
using TaskSetter.Logic.QuickUI;
using TaskSetter.Visual.Dialogs;

namespace TaskSetter.Visual.Views;

/// <summary>
/// 슬롯 설정 창(테스트용). 슬롯 목록을 보여 주고 추가·편집·삭제·실행을 해 볼 수 있다.
/// (ModeData가 생기면 슬롯 목록은 그쪽으로 옮긴다.)
/// </summary>
public partial class QuickSlotSettingsWindow : Window
{
    private readonly IQuickSlotEditor _editor = new QuickSlotEditor(new WpfFileSelector(new ShellInstalledAppProvider()));
    private readonly List<QuickSlotData> _slots = new();

    public QuickSlotSettingsWindow()
    {
        InitializeComponent();

        // 테스트용 기본 슬롯
        _slots.Add(new QuickSlotData("메모장", "notepad.exe", "Windows 메모장을 연다."));
        _slots.Add(new QuickSlotData("사용자 폴더",
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "내 사용자 폴더를 연다."));

        RefreshList();
    }

    // ── 목록 표시 ─────────────────────────────

    private void RefreshList(QuickSlotData? select = null)
    {
        SlotList.ItemsSource = _slots
            .Select((slot, i) => new QuickSlotRow(i < 9 ? (i + 1).ToString() : "", slot, IconLoader.LoadSlotIcon(slot)))
            .ToList();

        if (select != null)
            SlotList.SelectedIndex = _slots.IndexOf(select);

        UpdateButtons();
    }

    private QuickSlotData? SelectedSlot => (SlotList.SelectedItem as QuickSlotRow)?.Slot;

    private void UpdateButtons()
    {
        var hasSelection = SelectedSlot != null;
        EditButton.IsEnabled = hasSelection;
        DeleteButton.IsEnabled = hasSelection;
        RunButton.IsEnabled = hasSelection;
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateButtons();

    // ── 추가·편집·삭제 ────────────────────────

    private void OnAdd(object sender, RoutedEventArgs e)
    {
        var slot = QuickSlotEditorWindow.ShowCreate(this, _editor);
        if (slot == null)
            return;

        _slots.Add(slot);
        RefreshList(slot);
        StatusText.Text = $"'{slot.Name}' 슬롯을 추가했습니다.";
    }

    private void OnEdit(object sender, RoutedEventArgs e)
    {
        if (SelectedSlot is not { } selected)
            return;

        var slot = QuickSlotEditorWindow.ShowEdit(this, _editor, selected);
        if (slot == null)
            return;

        RefreshList(slot);
        StatusText.Text = $"'{slot.Name}' 슬롯을 수정했습니다.";
    }

    private void OnDelete(object sender, RoutedEventArgs e)
    {
        if (SelectedSlot is not { } selected)
            return;

        _slots.Remove(selected);
        RefreshList();
        StatusText.Text = $"'{selected.Name}' 슬롯을 삭제했습니다.";
    }

    // ── 실행 ──────────────────────────────────

    private void OnRun(object sender, RoutedEventArgs e)
    {
        if (SelectedSlot is { } selected)
            Run(selected);
    }

    private void OnSlotDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (SelectedSlot is { } selected)
            Run(selected);
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        var number = e.Key switch
        {
            >= Key.D1 and <= Key.D9 => e.Key - Key.D1 + 1,
            >= Key.NumPad1 and <= Key.NumPad9 => e.Key - Key.NumPad1 + 1,
            _ => 0,
        };
        if (number == 0 || number > _slots.Count)
            return;

        Run(_slots[number - 1]);
        e.Handled = true;
    }

    private void Run(QuickSlotData slot)
    {
        StatusText.Text = ShortcutMacro.Execute(slot)
            ? $"'{slot.Name}' 실행: {slot.ShortcutLink}"
            : $"'{slot.Name}' 실행 실패: {slot.ShortcutLink}";
    }
}

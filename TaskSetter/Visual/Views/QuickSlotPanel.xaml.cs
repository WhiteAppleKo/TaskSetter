using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TaskSetter.Data.Definitions;
using TaskSetter.Logic.QuickUI;

namespace TaskSetter.Visual.Views;

/// <summary>
/// 슬롯을 리스트/격자로 늘어놓는 영역. 설정 창과 Quick UI 팝업이 함께 쓴다.
/// 한 화면 칸 수는 QuickSlotLayoutData로 정하고, 칸 크기는 이 영역 크기를 칸 수로 나눠 정한다.
/// 칸보다 슬롯이 많으면 페이지로 나눈다.
/// </summary>
public partial class QuickSlotPanel : UserControl
{
    public static readonly DependencyProperty PanelRowsProperty =
        DependencyProperty.Register(nameof(PanelRows), typeof(int), typeof(QuickSlotPanel), new PropertyMetadata(1));

    public static readonly DependencyProperty PanelColumnsProperty =
        DependencyProperty.Register(nameof(PanelColumns), typeof(int), typeof(QuickSlotPanel), new PropertyMetadata(1));

    private IReadOnlyList<QuickSlotData> _slots = Array.Empty<QuickSlotData>();
    private QuickSlotLayoutData _layout = new();
    private int _page;

    public QuickSlotPanel()
    {
        InitializeComponent();
    }

    /// <summary>슬롯 칸을 더블클릭하거나 Enter를 누르면 발생한다. 빈 칸이면 Slot이 null이다.</summary>
    public event Action<QuickSlotRow>? RowActivated;

    /// <summary>선택한 칸이 바뀌면 발생한다.</summary>
    public event Action? SelectionChanged;

    /// <summary>UniformGrid가 바인딩하는 행 수.</summary>
    public int PanelRows
    {
        get => (int)GetValue(PanelRowsProperty);
        set => SetValue(PanelRowsProperty, value);
    }

    /// <summary>UniformGrid가 바인딩하는 열 수.</summary>
    public int PanelColumns
    {
        get => (int)GetValue(PanelColumnsProperty);
        set => SetValue(PanelColumnsProperty, value);
    }

    /// <summary>선택한 칸의 슬롯. 빈 칸이거나 선택이 없으면 null.</summary>
    public QuickSlotData? SelectedSlot => (SlotList.SelectedItem as QuickSlotRow)?.Slot;

    private int PageCount => Math.Max(1, (int)Math.Ceiling(_slots.Count / (double)_layout.SlotsPerPage));

    /// <summary>슬롯 목록과 배치 설정을 화면에 반영한다.</summary>
    /// <param name="select">선택할 슬롯. 그 슬롯이 있는 페이지로 이동한다.</param>
    public void Show(IReadOnlyList<QuickSlotData> slots, QuickSlotLayoutData layout, QuickSlotData? select = null)
    {
        var isNewList = !ReferenceEquals(_slots, slots);
        _slots = slots;
        _layout = layout;
        if (isNewList && select == null)
            _page = 0;

        PanelRows = layout.Rows;
        PanelColumns = layout.Columns;
        SlotList.ItemTemplate = (DataTemplate)FindResource(
            layout.Layout == E_SlotLayout.List ? "ListSlotTemplate" : "GridSlotTemplate");

        Refresh(select ?? SelectedSlot);
    }

    /// <summary>숫자 키 1~9에 해당하는, 현재 페이지의 슬롯.</summary>
    /// <returns>숫자 키가 아니거나 그 칸이 비어 있으면 null.</returns>
    public QuickSlotData? SlotForNumberKey(Key key)
    {
        var number = key switch
        {
            >= Key.D1 and <= Key.D9 => key - Key.D1 + 1,
            >= Key.NumPad1 and <= Key.NumPad9 => key - Key.NumPad1 + 1,
            _ => 0,
        };
        if (number == 0 || number > _layout.SlotsPerPage)
            return null;

        var index = _page * _layout.SlotsPerPage + number - 1;
        return index < _slots.Count ? _slots[index] : null;
    }

    /// <summary>슬롯 영역에 키보드 포커스를 준다(방향키로 칸 이동).</summary>
    public void FocusSlots()
    {
        if (SlotList.SelectedIndex < 0 && SlotList.Items.Count > 0)
            SlotList.SelectedIndex = 0;

        var container = SlotList.ItemContainerGenerator.ContainerFromIndex(Math.Max(0, SlotList.SelectedIndex)) as UIElement;
        (container ?? SlotList).Focus();
    }

    private void Refresh(QuickSlotData? select)
    {
        var perPage = _layout.SlotsPerPage;
        if (select != null && IndexOf(select) is >= 0 and var index)
            _page = index / perPage;
        _page = Math.Clamp(_page, 0, PageCount - 1);

        var start = _page * perPage;
        SlotList.ItemsSource = Enumerable.Range(0, perPage)
            .Select(i =>
            {
                var slotIndex = start + i;
                var slot = slotIndex < _slots.Count ? _slots[slotIndex] : null;
                var number = i < 9 ? (i + 1).ToString() : "";
                var icon = slot != null ? IconLoader.LoadSlotIcon(slot) : null;
                return new QuickSlotRow(number, slotIndex + 1, slot, icon);
            })
            .ToList();

        if (select != null && IndexOf(select) is >= 0 and var selectIndex)
            SlotList.SelectedIndex = selectIndex - start;

        PageText.Text = $"PAGE {_page + 1:00}/{PageCount:00}";
        PrevPageButton.IsEnabled = _page > 0;
        NextPageButton.IsEnabled = _page < PageCount - 1;
        SelectionChanged?.Invoke();
    }

    private int IndexOf(QuickSlotData slot)
    {
        for (var i = 0; i < _slots.Count; i++)
            if (ReferenceEquals(_slots[i], slot))
                return i;
        return -1;
    }

    private void ChangePage(int delta)
    {
        var next = Math.Clamp(_page + delta, 0, PageCount - 1);
        if (next == _page)
            return;

        // 칸을 새로 만들면 포커스가 사라지므로, 방향키를 계속 쓸 수 있게 목록으로 되돌린다.
        var hadFocus = SlotList.IsKeyboardFocusWithin;
        _page = next;
        Refresh(null);
        if (hadFocus)
            SlotList.Focus();
    }

    /// <summary>방향키로 칸을 옮긴다. 페이지 끝을 넘으면 다음/이전 페이지로 이어진다.</summary>
    /// <param name="step">옮길 칸 수. 좌우는 ±1, 위아래는 ±열 수.</param>
    private void MoveSelection(int step)
    {
        var perPage = _layout.SlotsPerPage;
        var current = SlotList.SelectedIndex;
        var target = current < 0 ? 0 : current + step;

        if (target < 0)
        {
            if (_page == 0)
                return;
            ChangePage(-1);
            target += perPage;
        }
        else if (target >= perPage)
        {
            if (_page >= PageCount - 1)
                return;
            ChangePage(1);
            // 다음 페이지의 그 칸이 비어 있으면 마지막 슬롯에 놓는다.
            target = Math.Min(target - perPage, _slots.Count - 1 - _page * perPage);
        }

        SlotList.SelectedIndex = target;
        SlotList.UpdateLayout(); // 새 페이지의 칸이 만들어져야 포커스를 줄 수 있다.
        FocusSlots();
    }

    private void OnPrevPage(object sender, RoutedEventArgs e) => ChangePage(-1);

    private void OnNextPage(object sender, RoutedEventArgs e) => ChangePage(1);

    private void OnSlotWheel(object sender, MouseWheelEventArgs e)
    {
        ChangePage(e.Delta > 0 ? -1 : 1);
        e.Handled = true;
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e) => SelectionChanged?.Invoke();

    private void OnSlotDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (SlotList.SelectedItem is QuickSlotRow row)
            RowActivated?.Invoke(row);
    }

    /// <summary>ListBox 기본 방향키 이동은 페이지 안에서 멈추므로 먼저 받아 처리한다.</summary>
    private void OnSlotPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.None)
            return;

        var step = e.Key switch
        {
            Key.Right => 1,
            Key.Left => -1,
            Key.Down => _layout.Columns,
            Key.Up => -_layout.Columns,
            _ => 0,
        };
        if (step == 0)
            return;

        MoveSelection(step);
        e.Handled = true;
    }

    private void OnSlotKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && SlotList.SelectedItem is QuickSlotRow row)
        {
            RowActivated?.Invoke(row);
            e.Handled = true;
        }
    }
}

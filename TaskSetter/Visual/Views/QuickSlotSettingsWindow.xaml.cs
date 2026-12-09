using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TaskSetter.Data.Definitions;
using TaskSetter.Data.Storage;
using TaskSetter.Logic.Macro;
using TaskSetter.Logic.Mode;
using TaskSetter.Logic.QuickUI;
using TaskSetter.Logic.Theme;
using TaskSetter.Visual.Dialogs;
using TaskSetter.Visual.Styles;

namespace TaskSetter.Visual.Views;

/// <summary>
/// 설정 창(테스트용).
/// <list type="bullet">
/// <item>모드: 드롭다운에서 고른 모드의 슬롯을 편집하고, "이 모드로 전환"으로 현재 모드를 바꾼다.</item>
/// <item>Quick UI 단축키(HotkeyData): 키 조합과 팝업 위치(화면 중앙 / 마우스 위치)를 정한다.</item>
/// <item>슬롯 배치(QuickSlotLayoutData): 리스트/격자와 한 화면 칸 수. 모든 모드에 공통.</item>
/// <item>테마 색상(ThemeData): 저장된 테마를 드롭다운으로 고르고, 편집하기·새로 추가하기는 테마 컬러 창에서 한다.</item>
/// </list>
/// 버튼 등 유저 조작은 모두 인터페이스(IQuickSlotEditor, IModeSwitcher, IModeEditor, IMacroRunner,
/// ILayoutSettings, IGlobalHotkey, IQuickUIPopup, IThemeSettings)의 public 메서드로만 처리한다.
/// (지금 파일에 저장되는 것은 테마뿐이다. 모드·단축키·배치 설정은 저장소가 생기면 그쪽에서 읽고 쓴다.)
/// </summary>
public partial class QuickSlotSettingsWindow : Window, ISettingsOpener
{
    /// <summary>저장된 테마를 읽어 바로 반영한다. 창을 그리기 전에 색이 정해지도록 맨 먼저 만든다.</summary>
    private readonly IThemeSettings _theme = new ThemeSettings(new JsonThemeStorage(), new ThemeResourceApplier());

    private readonly IQuickSlotEditor _slotEditor = new QuickSlotEditor(new WpfFileSelector(new ShellInstalledAppProvider()));
    private readonly IMacroRunner _runner = new ShortcutMacroRunner();
    private readonly IModeEditor _modeEditor = new ModeEditor();
    private readonly IModeSwitcher _switcher;
    private readonly ILayoutSettings _layoutSettings = new LayoutSettings(new QuickSlotLayoutData());
    private readonly IGlobalHotkey _globalHotkey = new GlobalHotkey(new HotkeyData());
    private readonly IQuickUIPopup _popup;

    /// <summary>설정 창에서 보고 있는(편집 중인) 모드. 현재 모드와 다를 수 있다.</summary>
    private ModeData _viewMode;

    private bool _capturingHotkey;
    private bool _initialized;

    /// <summary>모드 드롭다운을 코드로 채우는 중이면 true. 이때 생기는 SelectionChanged는 무시한다.</summary>
    private bool _refreshingModes;

    public QuickSlotSettingsWindow()
    {
        InitializeComponent();

        _switcher = new ModeSwitcher(CreateTestModes(), _runner);
        _popup = new QuickUIPopup(_switcher, _layoutSettings, _globalHotkey, _runner, this);
        _viewMode = _switcher.Current;

        SlotPanel.SelectionChanged += UpdateButtons;
        SlotPanel.RowActivated += OnRowActivated;
        _globalHotkey.Pressed += _popup.Toggle;
        Closed += OnClosed;

        (Layout.Layout == E_SlotLayout.List ? ListModeRadio : GridModeRadio).IsChecked = true;
        PopupAtCursorToggle.IsChecked = _globalHotkey.Hotkey.PopupAtCursor;
        _initialized = true;

        RefreshHotkey(_globalHotkey.IsRegistered ? null : _globalHotkey.Hotkey.ToString());
        RefreshModes();
        ApplyLayout();
        RefreshPopupPosition();

        _theme.Changed += RefreshTheme;
        RefreshTheme();
    }

    private QuickSlotLayoutData Layout => _layoutSettings.Layout;

    // ── 테마 색상 ─────────────────────────────

    /// <summary>테마 드롭다운을 다시 채우는 동안 선택 이벤트를 무시한다.</summary>
    private bool _refreshingThemes;

    private void RefreshTheme()
    {
        _refreshingThemes = true;
        try
        {
            ThemeCombo.Items.Clear();
            foreach (var theme in _theme.Themes)
            {
                var item = new ComboBoxItem { Content = theme.Name, Tag = theme.Name };
                ThemeCombo.Items.Add(item);
                if (theme == _theme.Selected)
                    ThemeCombo.SelectedItem = item;
            }
        }
        finally
        {
            _refreshingThemes = false;
        }

        ThemeStatusText.Text = _theme.HasUnsavedChanges
            ? "저장하지 않은 색 변경이 있습니다."
            : $"테마 {_theme.Themes.Count}개 · 글자 색은 자동으로 맞춰집니다.";
    }

    private void OnThemeSelected(object sender, SelectionChangedEventArgs e)
    {
        if (_refreshingThemes || (ThemeCombo.SelectedItem as FrameworkElement)?.Tag is not string name
            || name == _theme.Selected.Name)
            return;

        StatusText.Text = _theme.Select(name)
            ? $"'{name}' 테마로 바꿨습니다."
            : $"'{name}' 테마로 바꿨지만 선택을 파일에 저장하지 못했습니다.";
    }

    private void OnEditTheme(object sender, RoutedEventArgs e) => ThemeEditorWindow.ShowEdit(this, _theme);

    private void OnAddTheme(object sender, RoutedEventArgs e) => ThemeEditorWindow.ShowNew(this, _theme);

    /// <summary>테스트용 기본 모드.</summary>
    private static IEnumerable<ModeData> CreateTestModes()
    {
        var basic = new ModeData("기본");
        basic.Slots.Add(new QuickSlotData("메모장", "notepad.exe", "Windows 메모장을 연다."));
        basic.Slots.Add(new QuickSlotData("사용자 폴더",
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "내 사용자 폴더를 연다."));

        var work = new ModeData("작업");
        return new[] { basic, work };
    }

    /// <inheritdoc />
    public void OpenSettings()
    {
        if (!IsVisible)
            Show();
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;

        Activate();
        // 다른 프로그램 뒤에 있어도 맨 앞으로 오도록 잠깐 Topmost를 켰다 끈다.
        Topmost = true;
        Topmost = false;
        Focus();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _popup.Close();
        _globalHotkey.Dispose();
    }

    // ── 모드 ──────────────────────────────────

    /// <summary>모드 드롭다운을 다시 채운다. 현재 모드에는 ● 표시를 붙이고, 보고 있는 모드를 선택해 둔다.</summary>
    private void RefreshModes()
    {
        _refreshingModes = true;
        try
        {
            ModeCombo.Items.Clear();
            foreach (var mode in _switcher.Modes)
            {
                var item = new ComboBoxItem
                {
                    Content = mode == _switcher.Current ? $"● {mode.Name}" : $"   {mode.Name}",
                    Tag = mode,
                };
                ModeCombo.Items.Add(item);
                if (mode == _viewMode)
                    ModeCombo.SelectedItem = item;
            }
        }
        finally
        {
            _refreshingModes = false;
        }

        SwitchModeButton.IsEnabled = _viewMode != _switcher.Current;
        DeleteModeButton.IsEnabled = _viewMode != _switcher.Current && _switcher.Modes.Count > 1;
    }

    private void OnModeSelected(object sender, SelectionChangedEventArgs e)
    {
        if (_refreshingModes || (ModeCombo.SelectedItem as FrameworkElement)?.Tag is not ModeData mode
                             || mode == _viewMode)
            return;

        _viewMode = mode;
        RefreshModes();
        RefreshSlots();
    }

    private void OnAddMode(object sender, RoutedEventArgs e)
    {
        var mode = _switcher.AddMode($"모드 {_switcher.Modes.Count + 1}");
        ModeEditorWindow.ShowFor(this, _modeEditor, _slotEditor, mode);

        _viewMode = mode;
        RefreshModes();
        RefreshSlots();
        StatusText.Text = $"'{mode.Name}' 모드를 추가했습니다.";
    }

    private void OnEditMode(object sender, RoutedEventArgs e)
    {
        ModeEditorWindow.ShowFor(this, _modeEditor, _slotEditor, _viewMode);
        RefreshModes();
        RefreshSlots();
        StatusText.Text = $"'{_viewMode.Name}' 모드를 수정했습니다.";
    }

    private void OnDeleteMode(object sender, RoutedEventArgs e)
    {
        var mode = _viewMode;
        var answer = MessageBox.Show(this,
            $"'{mode.Name}' 모드를 삭제할까요?\n슬롯 {mode.Slots.Count}개와 실행·종료 매크로도 함께 삭제됩니다.",
            "모드 삭제", MessageBoxButton.OKCancel, MessageBoxImage.Warning);
        if (answer != MessageBoxResult.OK || !_switcher.RemoveMode(mode))
            return;

        _viewMode = _switcher.Current;
        RefreshModes();
        RefreshSlots();
        StatusText.Text = $"'{mode.Name}' 모드를 삭제했습니다.";
    }

    private void OnSwitchMode(object sender, RoutedEventArgs e)
    {
        var results = _switcher.SwitchTo(_viewMode);
        RefreshModes();

        var failed = results.Count(r => !r.Success);
        StatusText.Text = $"'{_viewMode.Name}' 모드로 전환했습니다. 매크로 {results.Count}개 실행"
                          + (failed > 0 ? $", 실패 {failed}개: {string.Join(", ", results.Where(r => !r.Success).Select(r => r.Macro.Name))}" : "");
    }

    // ── Quick UI 단축키 ───────────────────────

    /// <summary>단축키 표시와 안내 문구를 갱신한다.</summary>
    /// <param name="failedCombo">등록에 실패한 조합. 실패가 없으면 null.</param>
    private void RefreshHotkey(string? failedCombo = null)
    {
        var hotkey = _globalHotkey.Hotkey;
        HotkeyText.Text = hotkey.ToString();

        if (failedCombo == null)
        {
            HotkeyStatusText.Text = "어디서든 이 키를 누르면 Quick UI가 뜹니다.";
            HotkeyStatusText.SetResourceReference(TextBlock.ForegroundProperty, "Fui.TextDim");
        }
        else
        {
            HotkeyStatusText.Text = $"'{failedCombo}'는 다른 프로그램이 쓰고 있어 등록하지 못했습니다."
                                    + (_globalHotkey.IsRegistered ? " 이전 단축키를 그대로 씁니다." : " 다른 조합으로 바꿔 주세요.");
            HotkeyStatusText.SetResourceReference(TextBlock.ForegroundProperty, "Fui.Warning");
        }
    }

    private void OnChangeHotkey(object sender, RoutedEventArgs e)
    {
        _capturingHotkey = !_capturingHotkey;
        HotkeyChangeButton.Content = _capturingHotkey ? "취소" : "단축키 변경";
        if (_capturingHotkey)
        {
            HotkeyText.Text = "키 조합을 누르세요…";
            HotkeyStatusText.Text = "Ctrl·Alt·Shift·Win 중 하나 이상과 함께 누르세요. Esc: 취소";
        }
        else
        {
            RefreshHotkey(_globalHotkey.IsRegistered ? null : _globalHotkey.Hotkey.ToString());
        }
    }

    /// <summary>단축키 변경 중에 눌린 키를 처리한다.</summary>
    private void CaptureHotkey(KeyEventArgs e)
    {
        e.Handled = true;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;

        if (key == Key.Escape)
        {
            OnChangeHotkey(this, e);
            return;
        }

        // 조합 키만 눌린 상태면 일반 키를 기다린다.
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin)
            return;

        var modifiers = Keyboard.Modifiers;
        if (modifiers == ModifierKeys.None)
        {
            HotkeyStatusText.Text = "Ctrl·Alt·Shift·Win 중 하나 이상과 함께 눌러야 합니다.";
            return;
        }

        _capturingHotkey = false;
        HotkeyChangeButton.Content = "단축키 변경";
        var combo = new HotkeyData { Modifiers = modifiers, Key = key }.ToString();
        RefreshHotkey(_globalHotkey.Register(modifiers, key) ? null : combo);
    }

    private void OnPopupAtCursorChanged(object sender, RoutedEventArgs e)
    {
        if (!_initialized)
            return;

        _globalHotkey.SetPopupAtCursor(PopupAtCursorToggle.IsChecked == true);
        RefreshPopupPosition();
    }

    private void RefreshPopupPosition()
    {
        PopupPositionText.Text = _globalHotkey.Hotkey.PopupAtCursor
            ? "켜짐: 마우스 커서 위치에 뜹니다."
            : "꺼짐: 화면 중앙에 뜹니다.";
    }

    private void OnPreviewPopup(object sender, RoutedEventArgs e) => _popup.Toggle();

    // ── 슬롯 배치 ─────────────────────────────

    private void OnLayoutModeChecked(object sender, RoutedEventArgs e)
    {
        if (!_initialized)
            return;

        _layoutSettings.SetLayout(ListModeRadio.IsChecked == true ? E_SlotLayout.List : E_SlotLayout.Grid);
        ApplyLayout();
    }

    private void OnStep(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not string tag)
            return;

        var parts = tag.Split(':');
        var delta = int.Parse(parts[1]);
        switch (parts[0])
        {
            case "List": _layoutSettings.SetListCount(Layout.ListCount + delta); break;
            case "Columns": _layoutSettings.SetGridSize(Layout.GridColumns + delta, Layout.GridRows); break;
            case "Rows": _layoutSettings.SetGridSize(Layout.GridColumns, Layout.GridRows + delta); break;
        }
        ApplyLayout();
    }

    /// <summary>배치 설정을 설정 패널과 슬롯 영역에 반영한다.</summary>
    private void ApplyLayout()
    {
        var isList = Layout.Layout == E_SlotLayout.List;
        ListOptions.Visibility = isList ? Visibility.Visible : Visibility.Collapsed;
        GridOptions.Visibility = isList ? Visibility.Collapsed : Visibility.Visible;
        ListCountText.Text = Layout.ListCount.ToString();
        GridColumnsText.Text = Layout.GridColumns.ToString();
        GridRowsText.Text = Layout.GridRows.ToString();

        RefreshSlots();
    }

    // ── 슬롯 ──────────────────────────────────

    private void RefreshSlots(QuickSlotData? select = null)
    {
        SlotPanel.Show(_viewMode.Slots, Layout, select);
        CapacityText.Text = $"한 화면 {Layout.SlotsPerPage}칸 · '{_viewMode.Name}' 슬롯 {_viewMode.Slots.Count}개";
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        var hasSelection = SlotPanel.SelectedSlot != null;
        EditButton.IsEnabled = hasSelection;
        DeleteButton.IsEnabled = hasSelection;
        RunButton.IsEnabled = hasSelection;
    }

    private void OnAdd(object sender, RoutedEventArgs e)
    {
        var slot = QuickSlotEditorWindow.ShowCreate(this, _slotEditor);
        if (slot == null)
            return;

        _modeEditor.AddSlot(_viewMode, slot);
        RefreshSlots(slot);
        StatusText.Text = $"'{_viewMode.Name}' 모드에 '{slot.Name}' 슬롯을 추가했습니다.";
    }

    private void OnEdit(object sender, RoutedEventArgs e)
    {
        if (SlotPanel.SelectedSlot is not { } selected)
            return;

        var slot = QuickSlotEditorWindow.ShowEdit(this, _slotEditor, selected);
        if (slot == null)
            return;

        RefreshSlots(slot);
        StatusText.Text = $"'{slot.Name}' 슬롯을 수정했습니다.";
    }

    private void OnDelete(object sender, RoutedEventArgs e)
    {
        if (SlotPanel.SelectedSlot is not { } selected || !_modeEditor.RemoveSlot(_viewMode, selected))
            return;

        RefreshSlots();
        StatusText.Text = $"'{selected.Name}' 슬롯을 삭제했습니다.";
    }

    private void OnRun(object sender, RoutedEventArgs e)
    {
        if (SlotPanel.SelectedSlot is { } selected)
            Run(selected);
    }

    /// <summary>칸을 더블클릭하면 실행하고, 빈 칸이면 새 슬롯을 만든다.</summary>
    private void OnRowActivated(QuickSlotRow row)
    {
        if (row.Slot is { } slot)
            Run(slot);
        else
            OnAdd(this, new RoutedEventArgs());
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_capturingHotkey)
        {
            CaptureHotkey(e);
            return;
        }

        if (SlotPanel.SlotForNumberKey(e.Key) is { } slot)
        {
            Run(slot);
            e.Handled = true;
        }
    }

    private void Run(QuickSlotData slot)
    {
        StatusText.Text = _runner.Execute(slot)
            ? $"'{slot.Name}' 실행: {slot.ShortcutLink}"
            : $"'{slot.Name}' 실행 실패: {slot.ShortcutLink}";
    }
}

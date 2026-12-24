using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TaskSetter.Data.Definitions;
using TaskSetter.Logic.Mode;
using TaskSetter.Logic.QuickUI;

namespace TaskSetter.Visual.Views;

/// <summary>
/// 모드 하나의 이름, 실행 매크로, 종료·금지 프로그램을 고치는 창. 바꾼 내용은 바로 모드에 반영된다.
/// 이름·매크로 목록·프로그램 목록은 IModeEditor로, 매크로 하나의 내용은 슬롯 편집 창(IQuickSlotEditor)으로 바꾼다.
/// </summary>
public partial class ModeEditorWindow : Window
{
    private readonly ModeData _mode;
    private readonly IModeEditor _modeEditor;
    private readonly IQuickSlotEditor _slotEditor;
    private readonly string _originalName;

    private ModeEditorWindow(ModeData mode, IModeEditor modeEditor, IQuickSlotEditor slotEditor)
    {
        InitializeComponent();
        WindowSizeKeeper.Attach(this, "ModeEditor"); // 지난번 크기로 연다

        _mode = mode;
        _modeEditor = modeEditor;
        _slotEditor = slotEditor;
        _originalName = mode.Name;

        NameBox.Text = mode.Name;
        RefreshLists();
        RefreshEnd();
        RefreshBlocked();
        Loaded += (_, _) => NameBox.Focus();
    }

    /// <summary>모드 편집 창을 띄운다. 닫을 때까지 기다린다.</summary>
    public static void ShowFor(Window owner, IModeEditor modeEditor, IQuickSlotEditor slotEditor, ModeData mode)
    {
        new ModeEditorWindow(mode, modeEditor, slotEditor) { Owner = owner }.ShowDialog();
    }

    // ── 이름 ──────────────────────────────────

    private void OnNameChanged(object sender, TextChangedEventArgs e) => _modeEditor.Rename(_mode, NameBox.Text);

    private void OnClose(object sender, RoutedEventArgs e)
    {
        // 이름을 비워 둔 채 닫으면 원래 이름으로 되돌린다.
        if (string.IsNullOrWhiteSpace(NameBox.Text))
            _modeEditor.Rename(_mode, _originalName);
        Close();
    }

    // ── 매크로 목록 ───────────────────────────

    private void RefreshLists(QuickSlotData? select = null) => Fill(StartList, _mode.StartMacros, select);

    // ── 종료·금지 프로그램 ────────────────────

    /// <summary>프로그램 목록 한 줄. MacroTemplate과 같은 항목 이름을 쓴다.</summary>
    private record ProgramRow(string Number, System.Windows.Media.ImageSource? Icon, string Name, string Link,
        ProgramData Program);

    private void RefreshEnd(ProgramData? select = null) =>
        RefreshPrograms(EndList, _mode.EndPrograms,
            p => _modeEditor.CanNotify(p) ? p.AppLink : "⚠ 위치를 찾지 못함, 알림 없음", select);

    private void RefreshBlocked(ProgramData? select = null) =>
        RefreshPrograms(BlockedList, _mode.BlockedPrograms,
            p => _modeEditor.CanWarn(p) ? p.AppLink : "⚠ 위치를 찾지 못함, 경고 없음", select);

    /// <param name="detail">이름 아래에 작게 보일 글자.</param>
    private static void RefreshPrograms(ListBox list, List<ProgramData> programs, Func<ProgramData, string> detail,
        ProgramData? select)
    {
        var rows = programs
            .Select((p, i) => new ProgramRow((i + 1).ToString(), ShellIconReader.Read(p.AppLink), p.Name, detail(p), p))
            .ToList();
        list.ItemsSource = rows;
        list.SelectedItem = rows.FirstOrDefault(r => r.Program == select);
    }

    private void OnAddEnd(object sender, RoutedEventArgs e)
    {
        if (_modeEditor.PickEndPrograms(_mode) is { Count: > 0 } picked)
            RefreshEnd(picked[^1]);
    }

    private void OnAddInstalledEnd(object sender, RoutedEventArgs e)
    {
        if (_modeEditor.PickInstalledEndPrograms(_mode) is { Count: > 0 } picked)
            RefreshEnd(picked[^1]);
    }

    private void OnDeleteEnd(object sender, RoutedEventArgs e)
    {
        if (EndList.SelectedItem is ProgramRow row && _modeEditor.RemoveEndProgram(_mode, row.Program))
            RefreshEnd();
    }

    private void OnAddBlocked(object sender, RoutedEventArgs e)
    {
        if (_modeEditor.PickBlockedPrograms(_mode) is { Count: > 0 } picked)
            RefreshBlocked(picked[^1]);
    }

    private void OnDeleteBlocked(object sender, RoutedEventArgs e)
    {
        if (BlockedList.SelectedItem is ProgramRow row && _modeEditor.RemoveBlockedProgram(_mode, row.Program))
            RefreshBlocked();
    }

    private static void Fill(ListBox list, List<QuickSlotData> macros, QuickSlotData? select)
    {
        list.ItemsSource = macros
            .Select((m, i) => new QuickSlotRow((i + 1).ToString(), i + 1, m, IconLoader.LoadSlotIcon(m)))
            .ToList();
        if (select != null && macros.Contains(select))
            list.SelectedIndex = macros.IndexOf(select);
    }

    private static QuickSlotData? Selected(ListBox list) => (list.SelectedItem as QuickSlotRow)?.Slot;

    private void OnAddMacro(object sender, RoutedEventArgs e)
    {
        var macro = QuickSlotEditorWindow.ShowCreate(this, _slotEditor);
        if (macro == null)
            return;

        _modeEditor.AddStartMacro(_mode, macro);
        RefreshLists(macro);
    }

    private void OnAddPrograms(object sender, RoutedEventArgs e)
    {
        if (_modeEditor.PickStartMacros(_mode) is { Count: > 0 } picked)
            RefreshLists(picked[^1]);
    }

    private void OnEditMacro(object sender, RoutedEventArgs e)
    {
        if (Selected(StartList) is not { } selected)
            return;

        if (QuickSlotEditorWindow.ShowEdit(this, _slotEditor, selected) is { } macro)
            RefreshLists(macro);
    }

    private void OnMacroDoubleClick(object sender, MouseButtonEventArgs e) => OnEditMacro(sender, e);

    private void OnDeleteMacro(object sender, RoutedEventArgs e)
    {
        if (Selected(StartList) is { } selected && _modeEditor.RemoveMacro(_mode, selected))
            RefreshLists();
    }

    private void OnMoveMacro(object sender, RoutedEventArgs e)
    {
        if (Selected(StartList) is not { } selected)
            return;

        var offset = int.Parse(((string)((FrameworkElement)sender).Tag).Split(':')[1]);
        if (_modeEditor.MoveMacro(_mode, selected, offset))
            RefreshLists(selected);
    }
}

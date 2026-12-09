using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TaskSetter.Data.Definitions;
using TaskSetter.Logic.Mode;
using TaskSetter.Logic.QuickUI;

namespace TaskSetter.Visual.Views;

/// <summary>
/// 모드 하나의 이름과 실행·종료 매크로를 고치는 창. 바꾼 내용은 바로 모드에 반영된다.
/// 이름과 매크로 목록은 IModeEditor로, 매크로 하나의 내용은 슬롯 편집 창(IQuickSlotEditor)으로 바꾼다.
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

        _mode = mode;
        _modeEditor = modeEditor;
        _slotEditor = slotEditor;
        _originalName = mode.Name;

        NameBox.Text = mode.Name;
        RefreshLists();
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

    private ListBox ListFor(object sender)
        => (((FrameworkElement)sender).Tag as string ?? "").StartsWith("End") ? EndList : StartList;

    private void RefreshLists(QuickSlotData? select = null)
    {
        Fill(StartList, _mode.StartMacros, select);
        Fill(EndList, _mode.EndMacros, select);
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

        if (ListFor(sender) == EndList)
            _modeEditor.AddEndMacro(_mode, macro);
        else
            _modeEditor.AddStartMacro(_mode, macro);
        RefreshLists(macro);
    }

    private void OnEditMacro(object sender, RoutedEventArgs e)
    {
        if (Selected(ListFor(sender)) is not { } selected)
            return;

        if (QuickSlotEditorWindow.ShowEdit(this, _slotEditor, selected) is { } macro)
            RefreshLists(macro);
    }

    private void OnMacroDoubleClick(object sender, MouseButtonEventArgs e) => OnEditMacro(sender, e);

    private void OnDeleteMacro(object sender, RoutedEventArgs e)
    {
        if (Selected(ListFor(sender)) is { } selected && _modeEditor.RemoveMacro(_mode, selected))
            RefreshLists();
    }

    private void OnMoveMacro(object sender, RoutedEventArgs e)
    {
        if (Selected(ListFor(sender)) is not { } selected)
            return;

        var offset = int.Parse(((string)((FrameworkElement)sender).Tag).Split(':')[1]);
        if (_modeEditor.MoveMacro(_mode, selected, offset))
            RefreshLists(selected);
    }
}

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using TaskSetter.Data.Definitions;
using TaskSetter.Logic.QuickUI;

namespace TaskSetter.Visual.Views;

/// <summary>
/// 지금 실행 중인 프로그램 목록에서 체크로 하나 이상을 고르는 창(모드의 종료 프로그램). 창이 떠 있는 것이 위에 나온다.
/// 실제로 도는 프로그램이 등록되므로, 바로가기가 다른 실행기를 가리키는 앱도 나중에 정확히 찾을 수 있다.
/// </summary>
public partial class RunningProgramPickerWindow : Window
{
    private readonly IRunningProgramProvider _provider;
    private IReadOnlyList<Row> _rows = [];

    private RunningProgramPickerWindow(IRunningProgramProvider provider)
    {
        InitializeComponent();
        AppList.Tag = true; // 체크 칸 표시
        _ = new RowChecker(AppList, RefreshSelection, () => DialogResult = true);
        WindowSizeKeeper.Attach(this, "RunningProgramPicker"); // 지난번 크기로 연다
        _provider = provider;
        Reload();
        Loaded += (_, _) => SearchBox.Focus();
    }

    /// <summary>목록 한 줄. 아이콘은 화면에 보일 때 읽는다.</summary>
    private class Row(ProgramData program, bool hasWindow) : CheckableRow
    {
        public ProgramData Program => program;
        public string Name => Program.Name;
        public string Link => Program.AppLink;
        public string StateText => hasWindow ? "창 열림" : "트레이·백그라운드";
        public ImageSource? Icon => ShellIconReader.Read(Program.AppLink, 32);
    }

    /// <summary>선택 창을 띄운다.</summary>
    /// <returns>고른 프로그램(목록 순서). 취소하면 빈 목록.</returns>
    public static IReadOnlyList<ProgramData> Show(Window? owner, IRunningProgramProvider provider)
    {
        var window = new RunningProgramPickerWindow(provider) { Owner = owner };
        return window.ShowDialog() == true ? window.SelectedPrograms : [];
    }

    private Row? Selected => AppList.SelectedItem as Row;

    private List<Row> CheckedRows => _rows.Where(r => r.IsChecked).ToList();

    /// <summary>체크한 프로그램. 체크한 것이 없으면 목록에서 짚은 프로그램 하나.</summary>
    private IReadOnlyList<ProgramData> SelectedPrograms =>
        CheckedRows is { Count: > 0 } rows ? rows.Select(r => r.Program).ToList()
        : Selected is { } row ? [row.Program] : [];

    private void Reload()
    {
        var previousCursor = Mouse.OverrideCursor;
        Mouse.OverrideCursor = Cursors.Wait;
        try
        {
            // 새로 읽어도 체크는 유지한다(그사이 꺼진 프로그램은 빠진다).
            var links = CheckedRows.Select(r => r.Link).ToHashSet(StringComparer.OrdinalIgnoreCase);
            _rows = _provider.GetRunningPrograms()
                .Select(p => new Row(p.Program, p.HasWindow) { IsChecked = links.Contains(p.Program.AppLink) })
                .ToList();
        }
        finally
        {
            Mouse.OverrideCursor = previousCursor;
        }
        ApplyFilter();
    }

    private void OnRefresh(object sender, RoutedEventArgs e) => Reload();

    /// <summary>이름이나 경로에 검색어가 든 것만 보여 준다.</summary>
    private void ApplyFilter()
    {
        var keyword = SearchBox.Text.Trim();
        var previous = Selected?.Link;
        var filtered = _rows.Where(r =>
                r.Name.Contains(keyword, StringComparison.CurrentCultureIgnoreCase)
                || r.Link.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            .ToList();

        AppList.ItemsSource = filtered;
        AppList.SelectedItem = filtered.FirstOrDefault(r => r.Link == previous) ?? filtered.FirstOrDefault();
        if (AppList.SelectedItem != null)
            AppList.ScrollIntoView(AppList.SelectedItem);
        CountText.Text = $"{filtered.Count} / {_rows.Count}개";
        RefreshSelection();
    }

    private void OnSearchChanged(object sender, TextChangedEventArgs e) => ApplyFilter();

    /// <summary>검색 칸에서 ↑↓로 목록 선택을 옮긴다.</summary>
    private void OnSearchKeyDown(object sender, KeyEventArgs e)
    {
        var offset = e.Key switch { Key.Down => 1, Key.Up => -1, _ => 0 };
        if (offset == 0 || AppList.Items.Count == 0)
            return;

        AppList.SelectedIndex = Math.Clamp(AppList.SelectedIndex + offset, 0, AppList.Items.Count - 1);
        AppList.ScrollIntoView(AppList.SelectedItem);
        e.Handled = true;
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e) => RefreshSelection();

    private void RefreshSelection()
    {
        var count = CheckedRows.Count;
        SelectButton.IsEnabled = count > 0 || Selected != null;
        SelectButton.Content = count > 0 ? $"{count}개 선택" : "선택";
        ClearButton.IsEnabled = count > 0;
        CheckAllButton.IsEnabled = AppList.Items.Cast<CheckableRow>().Any(r => !r.IsChecked);
    }

    /// <summary>검색·분류로 걸러 지금 보이는 줄만 모두 체크한다. 가려진 줄의 체크는 그대로 둔다.</summary>
    private void OnCheckAll(object sender, RoutedEventArgs e)
    {
        foreach (CheckableRow row in AppList.Items)
            row.IsChecked = true;
        RefreshSelection();
    }

    private void OnClearChecks(object sender, RoutedEventArgs e)
    {
        CheckedRows.ForEach(r => r.IsChecked = false);
        RefreshSelection();
    }

    private void OnSelect(object sender, RoutedEventArgs e)
    {
        if (SelectedPrograms.Count > 0)
            DialogResult = true;
    }
}

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TaskSetter.Logic.QuickUI;

namespace TaskSetter.Visual.Views;

/// <summary>
/// 설치된 앱 목록에서 프로그램 하나를 고르는 창. 분류로 거르고, 이름으로 검색할 수 있다.
/// 분류는 "편집"으로 여는 분류 편집 창(CategoryEditorWindow)에서 만들고 프로그램을 넣는다.
/// </summary>
public partial class InstalledAppPickerWindow : Window
{
    private const int FilterAll = 0, FilterNone = 1, FilterFirstCategory = 2;

    private readonly IReadOnlyList<InstalledApp> _apps;
    private readonly IReadOnlyList<InstalledAppRow> _allApps;
    private readonly IProgramCategories _categories;
    private IReadOnlyList<string> _categoryNames = [];

    /// <summary>필터 드롭다운을 코드로 채우는 중이면 true. 이때 생기는 SelectionChanged는 무시한다.</summary>
    private bool _refreshing;

    private InstalledAppPickerWindow(IReadOnlyList<InstalledApp> apps, IProgramCategories categories)
    {
        InitializeComponent();
        WindowSizeKeeper.Attach(this, "ProgramPicker"); // 지난번 크기로 연다
        _apps = apps;
        _categories = categories;
        _allApps = apps.Select(app => new InstalledAppRow(app)).ToList();
        RefreshCategories(null);
        ApplyFilter();
        Loaded += (_, _) => SearchBox.Focus();
    }

    /// <summary>앱 선택 창을 띄운다.</summary>
    /// <returns>고른 앱. 취소하면 null.</returns>
    public static InstalledApp? Show(Window? owner, IInstalledAppProvider provider, IProgramCategories categories)
    {
        IReadOnlyList<InstalledApp> apps;
        var previousCursor = Mouse.OverrideCursor;
        Mouse.OverrideCursor = Cursors.Wait; // 처음 읽을 때 잠깐 걸릴 수 있다.
        try
        {
            apps = provider.GetInstalledApps();
        }
        finally
        {
            Mouse.OverrideCursor = previousCursor;
        }

        var window = new InstalledAppPickerWindow(apps, categories) { Owner = owner };
        return window.ShowDialog() == true ? window.SelectedApp : null;
    }

    private InstalledApp? SelectedApp => (AppList.SelectedItem as InstalledAppRow)?.App;

    /// <summary>필터에서 고른 분류 이름. 전체·분류 없음이면 null.</summary>
    private string? FilterCategory =>
        FilterCombo.SelectedIndex >= FilterFirstCategory ? _categoryNames[FilterCombo.SelectedIndex - FilterFirstCategory] : null;

    // ── 분류 ──────────────────────────────────

    /// <summary>분류가 바뀐 뒤 필터 드롭다운과 각 줄의 분류 표시를 다시 채운다.</summary>
    /// <param name="select">필터에서 고를 분류. 없으면(또는 null) 전체.</param>
    private void RefreshCategories(string? select)
    {
        _refreshing = true;
        _categoryNames = _categories.Categories;
        FilterCombo.ItemsSource = new[] { "전체", "분류 없음" }.Concat(_categoryNames).ToList();
        var index = select == null ? -1 : _categoryNames.ToList().IndexOf(select);
        FilterCombo.SelectedIndex = index >= 0 ? index + FilterFirstCategory : FilterAll;
        foreach (var row in _allApps)
            row.CategoryText = InstalledAppRow.JoinCategories(_categories.CategoriesOf(row.App.LaunchLink));
        _refreshing = false;
    }

    private void OnEditCategories(object sender, RoutedEventArgs e)
    {
        if (!CategoryEditorWindow.Show(this, _apps, _categories, FilterCategory))
            return;

        RefreshCategories(FilterCategory);
        ApplyFilter();
    }

    // ── 검색·필터 ─────────────────────────────

    private void ApplyFilter()
    {
        var keyword = SearchBox.Text.Trim();
        var filterIndex = FilterCombo.SelectedIndex;
        var filterLinks = FilterCategory is { } category
            ? _categories.ProgramsOf(category).Select(p => p.AppLink).ToHashSet(StringComparer.OrdinalIgnoreCase)
            : null;
        var previous = AppList.SelectedItem;

        var filtered = _allApps.Where(row =>
                (keyword.Length == 0 || row.Name.Contains(keyword, StringComparison.CurrentCultureIgnoreCase))
                && filterIndex switch
                {
                    FilterNone => row.CategoryText == null,
                    >= FilterFirstCategory => filterLinks!.Contains(row.App.LaunchLink),
                    _ => true,
                })
            .ToList();

        AppList.ItemsSource = filtered;
        if (previous is InstalledAppRow row && filtered.Contains(row))
            AppList.SelectedItem = row;
        else if (filtered.Count > 0)
            AppList.SelectedIndex = 0;
        if (AppList.SelectedItem != null)
            AppList.ScrollIntoView(AppList.SelectedItem);

        CountText.Text = _allApps.Count == 0
            ? "설치된 앱 목록을 읽지 못했습니다."
            : $"{filtered.Count} / {_allApps.Count}개";
    }

    private void OnSearchChanged(object sender, TextChangedEventArgs e) => ApplyFilter();

    private void OnFilterChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_refreshing)
            ApplyFilter();
    }

    /// <summary>검색 칸에서 ↑↓로 목록 선택을 옮긴다.</summary>
    private void OnSearchKeyDown(object sender, KeyEventArgs e)
    {
        var count = AppList.Items.Count;
        if (count == 0)
            return;

        if (e.Key == Key.Down)
        {
            AppList.SelectedIndex = Math.Min(AppList.SelectedIndex + 1, count - 1);
            e.Handled = true;
        }
        else if (e.Key == Key.Up)
        {
            AppList.SelectedIndex = Math.Max(AppList.SelectedIndex - 1, 0);
            e.Handled = true;
        }
        else
        {
            return;
        }

        AppList.ScrollIntoView(AppList.SelectedItem);
    }

    // ── 선택 ──────────────────────────────────

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        SelectButton.IsEnabled = SelectedApp != null;
    }

    private void OnAppDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (SelectedApp != null)
            DialogResult = true;
    }

    private void OnSelect(object sender, RoutedEventArgs e)
    {
        if (SelectedApp != null)
            DialogResult = true;
    }
}

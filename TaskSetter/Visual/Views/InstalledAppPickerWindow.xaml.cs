using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TaskSetter.Logic.QuickUI;

namespace TaskSetter.Visual.Views;

/// <summary>
/// 설치된 앱 목록에서 프로그램 하나를 고르는 창. 이름으로 검색할 수 있다.
/// </summary>
public partial class InstalledAppPickerWindow : Window
{
    private readonly IReadOnlyList<InstalledAppRow> _allApps;

    private InstalledAppPickerWindow(IReadOnlyList<InstalledApp> apps)
    {
        InitializeComponent();
        _allApps = apps.Select(app => new InstalledAppRow(app)).ToList();
        ApplyFilter();
        Loaded += (_, _) => SearchBox.Focus();
    }

    /// <summary>앱 선택 창을 띄운다.</summary>
    /// <returns>고른 앱. 취소하면 null.</returns>
    public static InstalledApp? Show(Window? owner, IInstalledAppProvider provider)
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

        var window = new InstalledAppPickerWindow(apps) { Owner = owner };
        return window.ShowDialog() == true ? window.SelectedApp : null;
    }

    private InstalledApp? SelectedApp => (AppList.SelectedItem as InstalledAppRow)?.App;

    // ── 검색 ──────────────────────────────────

    private void ApplyFilter()
    {
        var keyword = SearchBox.Text.Trim();
        var filtered = keyword.Length == 0
            ? _allApps
            : _allApps.Where(row => row.Name.Contains(keyword, StringComparison.CurrentCultureIgnoreCase)).ToList();

        AppList.ItemsSource = filtered;
        if (filtered.Count > 0)
            AppList.SelectedIndex = 0;

        CountText.Text = _allApps.Count == 0
            ? "설치된 앱 목록을 읽지 못했습니다."
            : $"{filtered.Count} / {_allApps.Count}개";
    }

    private void OnSearchChanged(object sender, TextChangedEventArgs e) => ApplyFilter();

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

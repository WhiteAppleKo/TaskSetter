using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using TaskSetter.Data.Definitions;
using TaskSetter.Logic.QuickUI;

namespace TaskSetter.Visual.Views;

/// <summary>
/// 분류 편집 창.
/// <list type="bullet">
/// <item>위: 편집할 분류를 고르고, 분류를 만들고·이름 바꾸고·지운다.</item>
/// <item>왼쪽: 고른 분류에 등록된 프로그램.</item>
/// <item>오른쪽: 전체 설치된 앱 중 그 분류에 등록하지 않은 프로그램.</item>
/// </list>
/// 두 목록 사이로 프로그램을 드래그 앤 드롭·더블 클릭·Enter·가운데 버튼으로 옮긴다. 여러 개를 골라 한 번에 옮길 수 있다.
/// 같은 프로그램을 여러 분류에 넣을 수 있다. 사본(IProgramCategories.Copy)을 고치다가
/// 확인을 누르면 적용하고, 취소하면 버린다. 파일 저장은 설정 창의 저장 버튼으로 한다.
/// </summary>
public partial class CategoryEditorWindow : Window
{
    private const string DragFormat = "TaskSetter.CategoryEditor.Programs";
    private const string AppsFolderPrefix = @"shell:AppsFolder\";

    /// <summary>드래그 중인 프로그램과 꺼낸 목록.</summary>
    private sealed record DragPayload(ListBox Source, IReadOnlyList<InstalledAppRow> Rows);

    private readonly IProgramCategories _draft;
    private readonly IReadOnlyList<InstalledAppRow> _allApps;

    /// <summary>등록돼 있지만 설치된 앱 목록에 없는(지운) 프로그램의 줄. 다시 만들지 않도록 둔다.</summary>
    private readonly Dictionary<string, InstalledAppRow> _missingRows = new(StringComparer.OrdinalIgnoreCase);

    private bool _refreshing;

    // 드래그 시작 판단
    private ListBox? _pressedList;
    private Point _pressedAt;

    /// <summary>여러 개 고른 상태에서 그중 하나를 누르면 드래그일 수 있어 선택을 미뤘다가, 그냥 떼면 그 하나만 고른다.</summary>
    private InstalledAppRow? _pendingSelect;

    private CategoryEditorWindow(IReadOnlyList<InstalledApp> apps, IProgramCategories categories, string? select)
    {
        InitializeComponent();
        WindowSizeKeeper.Attach(this, "CategoryEditor"); // 지난번 크기로 연다
        _draft = categories.Copy();
        _allApps = apps.Select(app => new InstalledAppRow(app)).ToList();
        HintText.Text = "프로그램을 드래그하거나 더블 클릭해서 옮깁니다. Ctrl·Shift로 여러 개를 골라 한 번에 옮길 수 있습니다.";
        RefreshCategoryCombo(select ?? _draft.Categories.FirstOrDefault());
        Loaded += (_, _) => (SelectedCategory == null ? NameBox : AvailableSearch).Focus();
    }

    /// <summary>분류 편집 창을 띄운다.</summary>
    /// <param name="select">처음에 고를 분류. null이면 첫 분류.</param>
    /// <returns>확인을 눌러 적용했으면 true. 취소하면 false(바뀐 것 없음).</returns>
    public static bool Show(Window? owner, IReadOnlyList<InstalledApp> apps, IProgramCategories categories, string? select)
    {
        var window = new CategoryEditorWindow(apps, categories, select) { Owner = owner };
        if (window.ShowDialog() != true)
            return false;

        categories.ReplaceWith(window._draft);
        return true;
    }

    private string? SelectedCategory => CategoryCombo.SelectedItem as string;

    private void OnConfirm(object sender, RoutedEventArgs e) => DialogResult = true;

    // ── ① 분류 설정 ───────────────────────────

    /// <param name="select">고를 분류 이름. 없으면 아무것도 고르지 않는다.</param>
    private void RefreshCategoryCombo(string? select)
    {
        _refreshing = true;
        var names = _draft.Categories;
        CategoryCombo.ItemsSource = names;
        CategoryCombo.SelectedItem = names.FirstOrDefault(n => n == select);
        _refreshing = false;
        RefreshPrograms();
    }

    private void OnCategorySelected(object sender, SelectionChangedEventArgs e)
    {
        if (_refreshing)
            return;
        RegisteredSearch.Clear();
        RefreshPrograms();
    }

    private void OnNameKeyDown(object sender, KeyEventArgs e)
    {
        // Enter는 확인 대신 분류를 만든다.
        if (e.Key != Key.Enter)
            return;
        e.Handled = true;
        AddCategory();
    }

    private void OnAddCategory(object sender, RoutedEventArgs e) => AddCategory();

    private void AddCategory()
    {
        var name = NameBox.Text.Trim();
        if (!_draft.AddCategory(name))
        {
            HintText.Text = name.Length == 0 ? "새 분류 이름을 입력해 주세요." : $"'{name}' 분류가 이미 있습니다.";
            return;
        }

        NameBox.Clear();
        RefreshCategoryCombo(name);
        HintText.Text = $"'{name}' 분류를 만들었습니다. 오른쪽에서 넣을 프로그램을 왼쪽으로 옮기세요.";
    }

    private void OnRenameCategory(object sender, RoutedEventArgs e)
    {
        if (SelectedCategory is not { } oldName)
            return;

        var newName = NameBox.Text.Trim();
        if (!_draft.RenameCategory(oldName, newName))
        {
            HintText.Text = newName.Length == 0
                ? "새 이름을 '+ 추가' 왼쪽 칸에 입력한 뒤 이름 변경을 눌러 주세요."
                : $"'{newName}' 분류가 이미 있습니다.";
            return;
        }

        NameBox.Clear();
        RefreshCategoryCombo(newName);
        HintText.Text = $"'{oldName}' 분류를 '{newName}'(으)로 바꿨습니다.";
    }

    private void OnDeleteCategory(object sender, RoutedEventArgs e)
    {
        if (SelectedCategory is not { } name)
            return;

        var count = _draft.ProgramsOf(name).Count;
        var message = count > 0
            ? $"'{name}' 분류를 지울까요? 이 분류에 등록된 프로그램 {count}개의 분류 표시가 빠집니다(프로그램은 그대로)."
            : $"'{name}' 분류를 지울까요?";
        if (MessageBox.Show(this, message, "분류 삭제", MessageBoxButton.YesNo, MessageBoxImage.Question)
            != MessageBoxResult.Yes)
            return;

        _draft.RemoveCategory(name);
        RefreshCategoryCombo(_draft.Categories.FirstOrDefault());
        HintText.Text = $"'{name}' 분류를 지웠습니다.";
    }

    // ── ②③ 프로그램 목록 ─────────────────────

    /// <summary>고른 분류에 맞춰 두 목록을 다시 채운다.</summary>
    /// <param name="moved">방금 옮긴 프로그램. target 목록에서 골라 둔다.</param>
    private void RefreshPrograms(IReadOnlyList<InstalledAppRow>? moved = null, ListBox? target = null)
    {
        var category = SelectedCategory;
        var hasCategory = category != null;
        RenameButton.IsEnabled = DeleteButton.IsEnabled = hasCategory;
        RegisteredList.IsEnabled = AvailableList.IsEnabled = hasCategory;
        RegisteredSearch.IsEnabled = AvailableSearch.IsEnabled = hasCategory;

        var registered = hasCategory ? _draft.ProgramsOf(category!).Select(RowOf).ToList() : [];
        var registeredSet = registered.ToHashSet();
        var available = hasCategory ? _allApps.Where(row => !registeredSet.Contains(row)).ToList() : [];

        foreach (var row in registered.Concat(available))
        {
            row.CategoryText = InstalledAppRow.JoinCategories(
                _draft.CategoriesOf(row.App.LaunchLink).Where(c => c != category));
        }

        Fill(RegisteredList, registered, RegisteredSearch.Text);
        Fill(AvailableList, available, AvailableSearch.Text);

        RegisteredLabel.Text = hasCategory
            ? $"// '{category}'에 등록된 프로그램 · {registered.Count}개"
            : "// 위에서 분류를 고르거나 새로 만드세요";
        AvailableLabel.Text = hasCategory ? $"// 등록하지 않은 프로그램 · {available.Count}개" : "// 전체 프로그램";

        if (moved != null && target != null)
            SelectRows(target, moved);
        RefreshMoveButtons();
    }

    /// <summary>등록된 프로그램의 줄. 설치된 앱 목록에 없으면(지운 프로그램) 저장된 이름으로 줄을 만든다.</summary>
    private InstalledAppRow RowOf(ProgramData program)
    {
        var row = _allApps.FirstOrDefault(r => r.App.LaunchLink.Equals(program.AppLink, StringComparison.OrdinalIgnoreCase));
        if (row != null)
            return row;

        if (!_missingRows.TryGetValue(program.AppLink, out row))
        {
            var appId = program.AppLink.StartsWith(AppsFolderPrefix, StringComparison.OrdinalIgnoreCase)
                ? program.AppLink[AppsFolderPrefix.Length..]
                : program.AppLink;
            row = new InstalledAppRow(new InstalledApp(program.Name, appId));
            _missingRows[program.AppLink] = row;
        }
        return row;
    }

    private static void Fill(ListBox list, IEnumerable<InstalledAppRow> rows, string keyword)
    {
        keyword = keyword.Trim();
        list.ItemsSource = keyword.Length == 0
            ? rows.ToList()
            : rows.Where(r => r.Name.Contains(keyword, StringComparison.CurrentCultureIgnoreCase)).ToList();
    }

    private static void SelectRows(ListBox list, IReadOnlyList<InstalledAppRow> rows)
    {
        list.SelectedItems.Clear();
        foreach (var row in rows.Where(list.Items.Contains))
            list.SelectedItems.Add(row);
        if (list.SelectedItem != null)
            list.ScrollIntoView(list.SelectedItem);
    }

    private void OnSearchChanged(object sender, TextChangedEventArgs e)
    {
        if (IsLoaded)
            RefreshPrograms();
    }

    private void OnListSelectionChanged(object sender, SelectionChangedEventArgs e) => RefreshMoveButtons();

    private void RefreshMoveButtons()
    {
        RegisterButton.IsEnabled = SelectedCategory != null && AvailableList.SelectedItems.Count > 0;
        UnregisterButton.IsEnabled = SelectedCategory != null && RegisteredList.SelectedItems.Count > 0;
    }

    // ── 옮기기 ────────────────────────────────

    /// <param name="register">true면 분류에 넣고(오른쪽 → 왼쪽), false면 뺀다(왼쪽 → 오른쪽).</param>
    private void Move(IReadOnlyList<InstalledAppRow> rows, bool register)
    {
        if (SelectedCategory is not { } category || rows.Count == 0)
            return;

        foreach (var row in rows)
        {
            var link = row.App.LaunchLink;
            if (register)
                _draft.AddProgram(category, new ProgramData(row.Name, link));
            else
                _draft.RemoveProgram(category, link);
        }

        RefreshPrograms(rows, register ? RegisteredList : AvailableList);
        var what = rows.Count == 1 ? $"'{rows[0].Name}'" : $"프로그램 {rows.Count}개";
        HintText.Text = register ? $"{what}을(를) '{category}'에 넣었습니다." : $"{what}을(를) '{category}'에서 뺐습니다.";
    }

    private static IReadOnlyList<InstalledAppRow> SelectedRows(ListBox list) =>
        list.SelectedItems.Cast<InstalledAppRow>().ToList();

    private void OnRegister(object sender, RoutedEventArgs e) => Move(SelectedRows(AvailableList), register: true);

    private void OnUnregister(object sender, RoutedEventArgs e) => Move(SelectedRows(RegisteredList), register: false);

    /// <summary>목록에서 Enter를 누르면 고른 프로그램을 반대쪽으로 옮긴다.</summary>
    private void OnListKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || sender is not ListBox list)
            return;
        e.Handled = true;
        Move(SelectedRows(list), register: list == AvailableList);
    }

    // ── 마우스: 더블 클릭 · 드래그 시작 ───────

    /// <summary>누른 곳의 줄. 줄이 아닌 곳(스크롤 막대, 빈 곳)이면 null.</summary>
    private static InstalledAppRow? RowAt(ListBox list, object source)
    {
        if (source is not DependencyObject element)
            return null;
        // 스크롤 막대를 누른 것은 줄이 아니다.
        for (var d = element; d != null && d != list; d = VisualTreeHelper.GetParent(d))
        {
            if (d is System.Windows.Controls.Primitives.ScrollBar)
                return null;
        }
        return (ItemsControl.ContainerFromElement(list, element) as ListBoxItem)?.DataContext as InstalledAppRow;
    }

    private void OnListMouseDown(object sender, MouseButtonEventArgs e)
    {
        _pressedList = null;
        _pendingSelect = null;
        if (sender is not ListBox list || RowAt(list, e.OriginalSource) is not { } row)
            return;

        // 더블 클릭: 그 프로그램을 반대쪽으로 옮긴다.
        if (e.ClickCount == 2)
        {
            e.Handled = true;
            Move([row], register: list == AvailableList);
            return;
        }

        _pressedList = list;
        _pressedAt = e.GetPosition(this);

        // 여러 개 고른 것 중 하나를 그냥 누르면, 같이 드래그할 수 있게 선택을 바로 바꾸지 않는다.
        if (Keyboard.Modifiers == ModifierKeys.None && list.SelectedItems.Count > 1 && list.SelectedItems.Contains(row))
        {
            _pendingSelect = row;
            list.Focus();
            e.Handled = true;
        }
    }

    private void OnListMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (_pendingSelect != null && sender is ListBox list)
            list.SelectedItem = _pendingSelect;
        _pendingSelect = null;
        _pressedList = null;
    }

    private void OnListMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || sender is not ListBox list || list != _pressedList)
            return;

        var moved = e.GetPosition(this) - _pressedAt;
        if (Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance
            && Math.Abs(moved.Y) < SystemParameters.MinimumVerticalDragDistance)
            return;

        _pressedList = null;
        _pendingSelect = null;
        var rows = SelectedRows(list);
        if (rows.Count == 0)
            return;

        DragDrop.DoDragDrop(list, new DataObject(DragFormat, new DragPayload(list, rows)), DragDropEffects.Move);
        SetDropHighlight(RegisteredFrame, false);
        SetDropHighlight(AvailableFrame, false);
    }

    // ── 드롭 ──────────────────────────────────

    /// <returns>이 목록에 놓을 수 있는 드래그면 그 내용. 아니면(같은 목록 등) null.</returns>
    private DragPayload? PayloadFor(object target, DragEventArgs e) =>
        SelectedCategory != null && e.Data.GetData(DragFormat) is DragPayload payload && payload.Source != target
            ? payload
            : null;

    private void OnListDragOver(object sender, DragEventArgs e)
    {
        var canDrop = PayloadFor(sender, e) != null;
        e.Effects = canDrop ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;
        SetDropHighlight(FrameOf(sender), canDrop);
    }

    private void OnListDragLeave(object sender, DragEventArgs e) => SetDropHighlight(FrameOf(sender), false);

    private void OnListDrop(object sender, DragEventArgs e)
    {
        SetDropHighlight(FrameOf(sender), false);
        if (PayloadFor(sender, e) is not { } payload)
            return;

        e.Handled = true;
        Move(payload.Rows, register: sender == RegisteredList);
    }

    private Border FrameOf(object list) => list == RegisteredList ? RegisteredFrame : AvailableFrame;

    private void SetDropHighlight(Border frame, bool on)
    {
        frame.BorderBrush = on ? (Brush)FindResource("Fui.Neon") : Brushes.Transparent;
        frame.Background = on ? (Brush)FindResource("Fui.HoverFill") : Brushes.Transparent;
    }
}

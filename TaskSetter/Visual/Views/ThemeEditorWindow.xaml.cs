using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TaskSetter.Logic.Theme;

namespace TaskSetter.Visual.Views;

/// <summary>
/// 테마 컬러 창. 두 가지로 연다.
/// <list type="bullet">
/// <item>편집: 드롭다운에서 고른 테마의 색을 바꿔 덮어쓰거나, 그 테마를 지운다.</item>
/// <item>새로 추가: 고른 테마의 색에서 시작해 색을 바꾸고, 이름을 붙여 새 테마로 추가한다.</item>
/// </list>
/// 색은 고르는 즉시 화면에 반영되고, 저장(추가)하지 않고 닫으면 저장된 색으로 되돌린다.
/// 모든 조작은 IThemeSettings로 한다.
/// </summary>
public partial class ThemeEditorWindow : Window
{
    private const string NewNameBase = "새 테마";

    private readonly IThemeSettings _theme;
    private readonly bool _isNew;

    private ThemeEditorWindow(IThemeSettings theme, bool isNew)
    {
        InitializeComponent();

        _theme = theme;
        _isNew = isNew;

        Title = isNew ? "새 테마 추가" : "테마 컬러 편집";
        var edit = isNew ? Visibility.Collapsed : Visibility.Visible;
        var add = isNew ? Visibility.Visible : Visibility.Collapsed;
        EditHeader.Visibility = EditButtons.Visibility = DeleteButton.Visibility = edit;
        NewHeader.Visibility = NewButtons.Visibility = add;

        if (isNew)
        {
            NewBaseText.Text = $"'{theme.Selected.Name}' 테마의 색에서 시작합니다. 추가하기 전에는 저장되지 않습니다.";
            NewNameBox.Text = SuggestName();
            Loaded += (_, _) => { NewNameBox.Focus(); NewNameBox.SelectAll(); };
        }

        _theme.Changed += Refresh;
        Closing += OnClosing;
        Closed += (_, _) => _theme.Changed -= Refresh;
        Refresh();
    }

    /// <summary>드롭다운에서 고른 테마를 편집하는 창을 띄운다. 닫을 때까지 기다린다.</summary>
    public static void ShowEdit(Window owner, IThemeSettings theme)
        => new ThemeEditorWindow(theme, isNew: false) { Owner = owner }.ShowDialog();

    /// <summary>새 테마를 추가하는 창을 띄운다. 닫을 때까지 기다린다.</summary>
    public static void ShowNew(Window owner, IThemeSettings theme)
        => new ThemeEditorWindow(theme, isNew: true) { Owner = owner }.ShowDialog();

    /// <summary>쓸 수 있는 이름 중 "새 테마", "새 테마 2", … 순으로 처음 것.</summary>
    private string SuggestName()
    {
        if (_theme.CanUseName(NewNameBase))
            return NewNameBase;
        for (var i = 2; ; i++)
            if (_theme.CanUseName($"{NewNameBase} {i}"))
                return $"{NewNameBase} {i}";
    }

    private void Refresh()
    {
        var theme = _theme.Theme;
        ThemeNameText.Text = theme.Name;
        SetSwatch(NeonSwatch, NeonHexText, theme.NeonColor);
        SetSwatch(BackgroundSwatch, BackgroundHexText, theme.BackgroundColor);
        SetSwatch(WarningSwatch, WarningHexText, theme.WarningColor);
        OpacityText.Text = $"{Math.Round(_theme.BackgroundOpacity * 100)}%";

        var unsaved = _theme.HasUnsavedChanges;
        SaveButton.IsEnabled = unsaved;
        RevertButton.IsEnabled = unsaved;
        DeleteButton.IsEnabled = _theme.Themes.Count > 1;
        AddButton.IsEnabled = _theme.CanUseName(NewNameBox.Text);
    }

    private static void SetSwatch(Border swatch, TextBlock hexText, Color color)
    {
        swatch.Background = new SolidColorBrush(Color.FromRgb(color.R, color.G, color.B));
        hexText.Text = $"#{color.R:X2}{color.G:X2}{color.B:X2}";
    }

    private string KeepHint => _isNew ? "추가해야 유지됩니다." : "저장해야 유지됩니다.";

    // ── 색 ────────────────────────────────────

    private void OnPickColor(object sender, RoutedEventArgs e)
    {
        var theme = _theme.Theme;
        var (title, initial, set) = (sender as FrameworkElement)?.Tag switch
        {
            "Background" => ("배경 색", theme.BackgroundColor, (Action<Color>)_theme.SetBackgroundColor),
            "Warning" => ("경고 색", theme.WarningColor, _theme.SetWarningColor),
            _ => ("네온 색", theme.NeonColor, (Action<Color>)_theme.SetNeonColor),
        };

        // 피커에서 고르는 동안 IThemeSettings로 바로 반영(미리 보기)하고, 취소하면 처음 색으로 되돌린다.
        if (ColorPickerWindow.Show(this, title, initial, set) is { } picked)
            StatusText.Text = $"{title}을 #{picked.R:X2}{picked.G:X2}{picked.B:X2}로 바꿨습니다. {KeepHint}";
    }

    private void OnStepOpacity(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not string tag
            || !double.TryParse(tag, NumberStyles.Float, CultureInfo.InvariantCulture, out var step))
            return;

        // 10% 단위로 맞춘다(불러온 값이 단위에 안 맞아도 다음 단계로 정리됨).
        _theme.SetBackgroundOpacity(Math.Round((_theme.BackgroundOpacity + step) * 10) / 10);
    }

    private void OnReset(object sender, RoutedEventArgs e)
    {
        _theme.ResetToDefault();
        StatusText.Text = $"기본 색으로 바꿨습니다. {KeepHint}";
    }

    // ── 편집: 저장 · 되돌리기 · 삭제 ──────────

    private void OnSave(object sender, RoutedEventArgs e)
    {
        StatusText.Text = _theme.Save()
            ? $"'{_theme.Selected.Name}' 테마에 저장했습니다."
            : "저장하지 못했습니다. 실행 폴더에 쓰기 권한이 있는지 확인해 주세요.";
    }

    private void OnRevert(object sender, RoutedEventArgs e)
    {
        _theme.RevertToSaved();
        StatusText.Text = "저장된 색으로 되돌렸습니다.";
    }

    private void OnDelete(object sender, RoutedEventArgs e)
    {
        var name = _theme.Selected.Name;
        var answer = MessageBox.Show(this, $"'{name}' 테마를 삭제할까요? 되돌릴 수 없습니다.",
            "테마 삭제", MessageBoxButton.OKCancel, MessageBoxImage.Warning);
        if (answer != MessageBoxResult.OK)
            return;

        StatusText.Text = _theme.Delete(name)
            ? $"'{name}' 테마를 삭제했습니다. 지금 테마: '{_theme.Selected.Name}'"
            : "삭제하지 못했습니다.";
    }

    // ── 새로 추가 ─────────────────────────────

    private void OnNewNameChanged(object sender, TextChangedEventArgs e)
    {
        var usable = _theme.CanUseName(NewNameBox.Text);
        AddButton.IsEnabled = usable;
        StatusText.Text = usable || NewNameBox.Text.Trim().Length == 0 ? "" : "이미 있는 테마 이름입니다.";
    }

    /// <summary>입력한 이름으로 새 테마를 추가하고 선택한 뒤 창을 닫는다.</summary>
    private void OnAdd(object sender, RoutedEventArgs e)
    {
        var name = NewNameBox.Text.Trim();
        if (!_theme.CanUseName(name))
        {
            StatusText.Text = "이름이 비어 있거나 이미 있는 테마 이름입니다.";
            return;
        }

        if (_theme.SaveAs(name))
            Close();
        else
            StatusText.Text = "저장하지 못했습니다. 실행 폴더에 쓰기 권한이 있는지 확인해 주세요.";
    }

    // ── 닫기 ──────────────────────────────────

    private void OnClose(object sender, RoutedEventArgs e) => Close();

    /// <summary>저장(추가)하지 않은 색 변경이 있으면 버릴지 묻고, 버리면 저장된 색으로 되돌린다.</summary>
    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (!_theme.HasUnsavedChanges)
            return;

        var message = _isNew
            ? "새 테마를 추가하지 않았습니다. 바꾼 색을 버리고 닫을까요?"
            : "저장하지 않은 색 변경이 있습니다. 버리고 닫을까요?";
        var answer = MessageBox.Show(this, message, Title, MessageBoxButton.OKCancel, MessageBoxImage.Question);
        if (answer == MessageBoxResult.OK)
            _theme.RevertToSaved();
        else
            e.Cancel = true;
    }
}

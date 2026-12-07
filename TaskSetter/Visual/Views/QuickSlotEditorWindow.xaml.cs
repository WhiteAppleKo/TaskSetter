using System.Windows;
using System.Windows.Controls;
using TaskSetter.Data.Definitions;
using TaskSetter.Logic.QuickUI;

namespace TaskSetter.Visual.Views;

/// <summary>
/// 슬롯 하나를 만들거나 고치는 창.
/// 입력은 모두 IQuickSlotEditor로 넘기고, 화면은 DraftChanged를 받아 다시 그린다.
/// </summary>
public partial class QuickSlotEditorWindow : Window
{
    private readonly IQuickSlotEditor _editor;

    /// <summary>Draft를 화면에 옮기는 중이면 true. 이때 생기는 TextChanged는 무시한다.</summary>
    private bool _refreshing;

    private QuickSlotEditorWindow(IQuickSlotEditor editor)
    {
        InitializeComponent();

        _editor = editor;
        _editor.DraftChanged += OnDraftChanged;
        Closed += OnClosed;

        Title = editor.IsNew ? "새 슬롯" : "슬롯 편집";
        if (editor.Draft != null)
            OnDraftChanged(editor.Draft);

        Loaded += (_, _) => NameBox.Focus();
    }

    /// <summary>새 슬롯 만들기 창을 띄운다.</summary>
    /// <returns>저장한 새 슬롯. 취소하면 null.</returns>
    public static QuickSlotData? ShowCreate(Window owner, IQuickSlotEditor editor)
    {
        editor.BeginCreate();
        return ShowFor(owner, editor);
    }

    /// <summary>기존 슬롯 편집 창을 띄운다.</summary>
    /// <returns>저장하면 수정된 원본 슬롯. 취소하면 null.</returns>
    public static QuickSlotData? ShowEdit(Window owner, IQuickSlotEditor editor, QuickSlotData slot)
    {
        editor.BeginEdit(slot);
        return ShowFor(owner, editor);
    }

    private static QuickSlotData? ShowFor(Window owner, IQuickSlotEditor editor)
    {
        var window = new QuickSlotEditorWindow(editor) { Owner = owner };
        return window.ShowDialog() == true ? window._result : null;
    }

    private QuickSlotData? _result;

    // ── Draft → 화면 ──────────────────────────

    private void OnDraftChanged(QuickSlotData draft)
    {
        _refreshing = true;
        try
        {
            SetTextIfDifferent(NameBox, draft.Name);
            SetTextIfDifferent(DescriptionBox, draft.Description);
            SetTextIfDifferent(LinkBox, draft.ShortcutLink);
            RefreshIcon(draft);
            ErrorText.Visibility = Visibility.Collapsed;
        }
        finally
        {
            _refreshing = false;
        }
    }

    private void RefreshIcon(QuickSlotData draft)
    {
        var icon = draft.Icon;
        var customImage = IconLoader.Load(icon);
        // 지정한 아이콘이 없거나 불러올 수 없으면 실행 대상(프로그램·파일·폴더)의 아이콘을 보여 준다.
        var image = IconLoader.LoadSlotIcon(draft);

        IconImage.Source = image;
        IconPlaceholder.Visibility = image == null ? Visibility.Visible : Visibility.Collapsed;
        IconClearButton.IsEnabled = !icon.IsEmpty;

        var fallbackNote = image != null && customImage == null ? " · 실행 대상의 아이콘 표시 중" : "";
        IconInfoText.Text = icon.Source switch
        {
            E_IconSource.FilePath when customImage == null => $"파일 경로 (불러올 수 없음): {icon.Path}{fallbackNote}",
            E_IconSource.FilePath => $"파일 경로: {icon.Path}",
            E_IconSource.Embedded => $"직접 삽입한 이미지 ({(icon.Bytes?.Length ?? 0) / 1024.0:0.#} KB)",
            _ => $"지정한 아이콘 없음{fallbackNote}",
        };
    }

    /// <summary>값이 같으면 건드리지 않는다. 입력 중 커서 위치가 튀지 않게 하기 위함.</summary>
    private static void SetTextIfDifferent(TextBox box, string text)
    {
        if (box.Text != text)
            box.Text = text;
    }

    // ── 화면 입력 → Editor ────────────────────

    private void OnNameChanged(object sender, TextChangedEventArgs e)
    {
        if (!_refreshing) _editor.SetName(NameBox.Text);
    }

    private void OnDescriptionChanged(object sender, TextChangedEventArgs e)
    {
        if (!_refreshing) _editor.SetDescription(DescriptionBox.Text);
    }

    private void OnLinkChanged(object sender, TextChangedEventArgs e)
    {
        if (!_refreshing) _editor.SetShortcutLink(LinkBox.Text);
    }

    private void OnPickIconPath(object sender, RoutedEventArgs e) => _editor.PickIcon(E_IconSource.FilePath);

    private void OnPickIconEmbed(object sender, RoutedEventArgs e) => _editor.PickIcon(E_IconSource.Embedded);

    private void OnClearIcon(object sender, RoutedEventArgs e) => _editor.ClearIcon();

    private void OnPickApp(object sender, RoutedEventArgs e) => _editor.PickInstalledApp();

    private void OnPickFile(object sender, RoutedEventArgs e) => _editor.PickShortcutFile();

    private void OnPickFolder(object sender, RoutedEventArgs e) => _editor.PickShortcutFolder();

    private void OnSave(object sender, RoutedEventArgs e)
    {
        var errors = _editor.Validate();
        if (errors.Count > 0)
        {
            ErrorText.Text = string.Join("\n", errors);
            ErrorText.Visibility = Visibility.Visible;
            return;
        }

        _result = _editor.Commit();
        DialogResult = _result != null;
    }

    // ── 닫기 ──────────────────────────────────

    private void OnClosed(object? sender, EventArgs e)
    {
        _editor.DraftChanged -= OnDraftChanged;

        // 저장하지 않고 닫았으면(취소 버튼·Esc·X) 편집을 버린다.
        if (_editor.IsEditing)
            _editor.Cancel();
    }
}

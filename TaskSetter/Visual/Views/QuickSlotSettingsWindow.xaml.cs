using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using TaskSetter.Data.Definitions;
using TaskSetter.Data.Storage;
using TaskSetter.Logic.Macro;
using TaskSetter.Logic.Mode;
using TaskSetter.Logic.Startup;
using TaskSetter.Logic.QuickUI;
using TaskSetter.Logic.Storage;
using TaskSetter.Logic.Theme;
using TaskSetter.Logic.Update;
using TaskSetter.Visual.Dialogs;
using TaskSetter.Visual.Styles;
using TaskSetter.Visual.Tray;

namespace TaskSetter.Visual.Views;

/// <summary>
/// 설정 창(테스트용).
/// <list type="bullet">
/// <item>모드: 드롭다운에서 고른 모드의 슬롯을 편집하고, "이 모드로 전환"으로 현재 모드를 바꾼다.</item>
/// <item>Quick UI 단축키(HotkeyData): 키 조합과 팝업 위치(화면 중앙 / 마우스 위치)를 정한다.</item>
/// <item>슬롯 배치(QuickSlotLayoutData): 리스트/격자와 한 화면 칸 수. 모든 모드에 공통.</item>
/// <item>금지 프로그램 경고(WarningData): 다시 알림 주기. 감시는 IBlockedProgramWatcher가 한다.</item>
/// <item>프로그램 분류(ProgramCategoryData): 프로그램 선택 창에서 만들고 붙이며, 저장 버튼으로 함께 저장한다.</item>
/// <item>저장된 슬롯(SavedSlotData): 등록하거나 고친 슬롯이 자동으로 남고, "+ 저장된 슬롯"으로 다른 모드에 추가한다.</item>
/// <item>닫기 버튼(AppSettingData.HideToTray): X를 누르면 트레이로 숨길지, 종료할지 물을지. 바꾸면 바로 저장한다.</item>
/// <item>테마 색상(ThemeData): 저장된 테마를 드롭다운으로 고르고, 편집하기·새로 추가하기는 테마 컬러 창에서 한다.</item>
/// </list>
/// 버튼 등 유저 조작은 모두 인터페이스(IQuickSlotEditor, IModeSwitcher, IModeEditor, IMacroRunner,
/// ILayoutSettings, IGlobalHotkey, IQuickUIPopup, IThemeSettings, IProgramCategories, ISavedSlots, IAppSettings, IInstallFolder, IUpdateChecker)의 public 메서드로만 처리한다.
/// 모드·단축키·배치·분류·저장된 슬롯은 시작할 때 Data\Storage에서 읽고, 저장 버튼(ISettingsSaver)을 눌러야 저장된다.
/// 테마는 IThemeSettings가 따로 저장한다.
/// </summary>
public partial class QuickSlotSettingsWindow : Window, ISettingsOpener
{
    /// <summary>앱 전체 설정. 용도별 설정 데이터(단축키·배치·경고·분류·창 크기·테마)를 모두 가진다.</summary>
    private readonly IAppSettings _appSettings;

    private readonly IThemeSettings _theme;
    private readonly IProgramCategories _categories;
    private readonly ISavedSlots _savedSlots;
    private readonly IQuickSlotEditor _slotEditor;
    private readonly IMacroRunner _runner;
    private readonly IModeEditor _modeEditor;
    private readonly IProgramChecker _programChecker = new ProgramChecker();
    private readonly IStartupRegistration _startup = new StartupRegistration();
    private readonly IInstallFolder _installFolder = new InstallFolder();
    private readonly IUpdateChecker _updateChecker = new GitHubUpdateChecker();
    private readonly IProgramFinder _blockedFinder = new ProgramFinder(new WatchFolderFinder());
    private readonly IBlockedProgramWatcher _blockedWatcher;
    private readonly IModeSwitcher _switcher;
    private readonly IModeChanger _modeChanger;
    private readonly ILayoutSettings _layoutSettings;
    private readonly IGlobalHotkey _globalHotkey;
    private readonly IQuickUIPopup _popup;
    private readonly ISettingsSaver _saver;

    /// <summary>알림 영역 아이콘. X로 창을 닫아도 앱은 여기에 남는다.</summary>
    private readonly TrayIcon _tray;

    /// <summary>정말 끄는 중(종료를 골랐거나 Windows 로그오프)이면 true. 이때는 닫기를 막지 않는다.</summary>
    private bool _exiting;

    /// <summary>종료할지 묻는 창(종료 확인·저장 확인)이 떠 있으면 true. 겹쳐 묻지 않는다.</summary>
    private bool _askingExit;

    /// <summary>저장하지 않은 변경이 있는지 주기적으로 확인해 표시한다.</summary>
    private readonly DispatcherTimer _saveStateTimer = new() { Interval = TimeSpan.FromMilliseconds(400) };

    /// <summary>설정 창에서 보고 있는(편집 중인) 모드. 현재 모드와 다를 수 있다.</summary>
    private ModeData _viewMode;

    private bool _capturingHotkey;
    private bool _initialized;

    /// <summary>모드 드롭다운을 코드로 채우는 중이면 true. 이때 생기는 SelectionChanged는 무시한다.</summary>
    private bool _refreshingModes;

    public QuickSlotSettingsWindow()
    {
        // 저장된 설정을 읽는다. 없으면 기본값(모드는 테스트용 기본 모드).
        var storage = new JsonAppDataStorage();
        _appSettings = new AppSettings(storage);
        var settings = _appSettings.Data;

        // 창을 그리기 전에 테마 색과 창 크기가 정해지도록 먼저 만든다.
        _theme = new ThemeSettings(new JsonThemeStorage(), new ThemeResourceApplier(), settings.Theme);
        WindowSizeKeeper.Use(new WindowSizes(new JsonWindowSizeStorage(), settings.WindowSizes));

        InitializeComponent();
        WindowSizeKeeper.Attach(this, "Settings"); // 지난번 크기로 연다

        _runner = new ShortcutMacroRunner(_programChecker);
        var savedModes = storage.LoadModes();
        _switcher = savedModes is { } saved
            ? new ModeSwitcher(saved.Modes, _runner, saved.CurrentIndex)
            : new ModeSwitcher(CreateTestModes(), _runner);
        _modeChanger = new ModeChanger(_switcher, _programChecker);
        _layoutSettings = new LayoutSettings(settings.Layout);
        _globalHotkey = new GlobalHotkey(settings.Hotkey);
        _blockedWatcher = new BlockedProgramWatcher(_switcher, settings.Warning, _blockedFinder);
        _categories = new ProgramCategories(settings.Categories);
        _savedSlots = new SavedSlots(settings.SavedSlots);
        // 아직 저장한 목록이 없으면 이미 모드에 등록된 슬롯으로 채운다. 저장할 변경으로 치지 않도록 _saver보다 먼저 한다.
        if (!storage.HasSavedSlots)
            _switcher.Modes.SelectMany(m => m.Slots)
                .DistinctBy(s => s.ShortcutLink, StringComparer.OrdinalIgnoreCase) // 겹치면 앞의 것을 남긴다
                .ToList().ForEach(_savedSlots.Remember);
        _saver = new SettingsSaver(storage, _switcher, settings);

        // 프로그램 선택 창은 분류로 목록을 거른다.
        IFileSelector fileSelector = new WpfFileSelector(new ShellInstalledAppProvider(), _categories);
        _slotEditor = new QuickSlotEditor(fileSelector);
        _modeEditor = new ModeEditor(fileSelector, _blockedFinder, _programChecker);
        _popup = new QuickUIPopup(_switcher, _modeChanger, _layoutSettings, _globalHotkey, _runner, this);
        _viewMode = _switcher.Current;

        SlotPanel.SelectionChanged += UpdateButtons;
        SlotPanel.RowActivated += OnRowActivated;
        SlotPanel.CanReorder = true;
        SlotPanel.SlotDropped += OnSlotDropped;
        _modeChanger.Changed += OnModeChanged;
        _globalHotkey.Pressed += _popup.Toggle;
        Closing += OnClosing;
        Closed += OnClosed;
        _tray = new TrayIcon(OpenSettings, ExitApp, _theme.Theme.NeonColor);
        Application.Current.SessionEnding += (_, _) => _exiting = true;
        _saveStateTimer.Tick += (_, _) => RefreshSaveState();
        _saveStateTimer.Start();

        (Layout.Layout == E_SlotLayout.List ? ListModeRadio : GridModeRadio).IsChecked = true;
        PopupAtCursorToggle.IsChecked = _globalHotkey.Hotkey.PopupAtCursor;
        _initialized = true;

        RefreshHotkey(_globalHotkey.IsRegistered ? null : _globalHotkey.Hotkey.ToString());
        RefreshModes();
        ApplyLayout();
        RefreshPopupPosition();

        _theme.Changed += RefreshTheme;
        RefreshTheme();
        RefreshSaveState();

        // 금지 프로그램 감시: 경고 창은 BlockedWarningWindow가 띄운다. 창이 뜬 뒤 시작해 처음 경고가 설정 창 위에 오게 한다.
        BlockedWarningWindow.Attach(_blockedWatcher);
        RefreshRepeatMinutes();
        ContentRendered += (_, _) => StartWatcher();

        // 작업 관리자 등에서 시작 프로그램을 바꿨을 수 있으므로 창을 볼 때마다 다시 읽는다.
        RefreshHideToTray();
        RefreshStartup();
        Activated += (_, _) => RefreshStartup();

        CheckUpdateText.Text = $"현재 버전 {_updateChecker.CurrentVersion}. 앱을 켤 때마다 자동으로 확인합니다.";
        _ = CheckUpdateAsync();
    }

    // ── 업데이트 확인 ─────────────────────────

    /// <summary>
    /// 앱을 켤 때 새 버전을 확인해, 있으면 창 위쪽에 안내를 띄운다. 창이 숨겨져 있으면 트레이 풍선으로도 알린다.
    /// Windows 시작 직후에는 인터넷이 아직 안 될 수 있어 실패하면 1분 간격으로 3번까지 시도한다.
    /// </summary>
    private async Task CheckUpdateAsync()
    {
        for (var attempt = 1; !await _updateChecker.CheckAsync(); attempt++)
        {
            if (attempt == 3)
                return;
            await Task.Delay(TimeSpan.FromMinutes(1));
        }

        if (_exiting)
            return;

        RefreshUpdate();
        if (_updateChecker.NewVersion is { } version && !IsVisible)
            _tray.ShowUpdate($"새 버전 {version}이 나왔습니다. 눌러서 설정 창을 여세요.");
    }

    /// <summary>업데이트 확인 버튼. 앱을 다시 켜지 않고 지금 확인한다.</summary>
    private async void OnCheckUpdate(object sender, RoutedEventArgs e)
    {
        CheckUpdateButton.IsEnabled = false;
        CheckUpdateText.Text = "확인하는 중…";
        var succeeded = await _updateChecker.CheckAsync();
        CheckUpdateButton.IsEnabled = true;

        if (succeeded)
            RefreshUpdate();
        else
            CheckUpdateText.Text = $"확인하지 못했습니다. 인터넷 연결을 확인해 주세요. (현재 {_updateChecker.CurrentVersion})";
    }

    /// <summary>확인한 결과를 버튼 아래와 창 위쪽 안내에 보여 준다.</summary>
    private void RefreshUpdate()
    {
        var current = _updateChecker.CurrentVersion;
        if (_updateChecker.NewVersion is not { } version)
        {
            UpdateBanner.Visibility = Visibility.Collapsed;
            CheckUpdateText.Text = $"최신 버전입니다. (현재 {current})";
            return;
        }

        var text = $"새 버전 {version}이 나왔습니다. (현재 {current})";
        if (UpdateText.Text != text && DownloadUpdateButton.IsEnabled)
            DownloadUpdateButton.Content = "다운로드"; // 이전에 받은 것보다 더 새로운 버전일 수 있다.
        UpdateText.Text = text;
        UpdateBanner.Visibility = Visibility.Visible;
        CheckUpdateText.Text = $"{text} 창 위쪽의 '다운로드'로 받을 수 있습니다.";
    }

    /// <summary>설치 파일을 받아 탐색기에서 보여 준다. 받지 못하면 직접 받을 수 있게 다운로드 페이지를 연다.</summary>
    private async void OnDownloadUpdate(object sender, RoutedEventArgs e)
    {
        DownloadUpdateButton.IsEnabled = false;
        DownloadUpdateButton.Content = "받는 중…";
        string? path;
        try
        {
            path = await _updateChecker.DownloadAsync(
                new Progress<int>(percent =>
                {
                    if (!DownloadUpdateButton.IsEnabled)
                        DownloadUpdateButton.Content = $"받는 중 {percent}%";
                }));
        }
        finally
        {
            DownloadUpdateButton.IsEnabled = true;
            DownloadUpdateButton.Content = "다운로드";
        }

        if (path == null)
        {
            StatusText.Text = _updateChecker.OpenDownloadPage()
                ? "설치 파일을 받지 못해 다운로드 페이지를 열었습니다."
                : "설치 파일을 받지 못했습니다. 인터넷 연결을 확인해 주세요.";
            return;
        }

        DownloadUpdateButton.Content = "설치 파일 보기";
        StatusText.Text = $"설치 파일을 받았습니다: {path} — 트레이 메뉴의 '종료'로 앱을 끈 뒤 실행하세요.";
        _updateChecker.ShowInFolder(path);
    }

    // ── 시작 프로그램 ─────────────────────────

    private void RefreshStartup()
    {
        var enabled = _startup.IsEnabled;
        StartupToggle.IsChecked = enabled;
        StartupToggle.Content = enabled ? "Windows 시작 시 실행: 켜짐" : "Windows 시작 시 실행: 꺼짐";
    }

    private void OnStartupToggle(object sender, RoutedEventArgs e)
    {
        var enable = StartupToggle.IsChecked == true;
        var changed = _startup.SetEnabled(enable);
        RefreshStartup();
        StatusText.Text = !changed
            ? "시작 프로그램 설정을 바꾸지 못했습니다."
            : enable ? "시작 프로그램에 등록했습니다. Windows에 로그인하면 트레이에서 실행됩니다." : "시작 프로그램에서 뺐습니다.";
    }

    // ── 닫기 버튼 ─────────────────────────────

    private void RefreshHideToTray()
    {
        var hide = _appSettings.Data.HideToTray;
        HideToTrayToggle.IsChecked = hide;
        HideToTrayToggle.Content = hide ? "트레이로 숨기기: 켜짐" : "트레이로 숨기기: 꺼짐";
    }

    private void OnHideToTrayToggle(object sender, RoutedEventArgs e) => SetHideToTray(HideToTrayToggle.IsChecked == true);

    private void SetHideToTray(bool hide)
    {
        var saved = _appSettings.SetHideToTray(hide);
        RefreshHideToTray();
        StatusText.Text = !saved
            ? "바꿨지만 파일에 저장하지 못했습니다. 앱을 다시 켜면 이전 값으로 돌아갑니다."
            : hide ? "X를 누르면 트레이로 숨깁니다." : "X를 누르면 종료할지 묻습니다.";
    }

    // ── 설치 폴더 ─────────────────────────────

    private void OnOpenInstallFolder(object sender, RoutedEventArgs e)
    {
        StatusText.Text = _installFolder.Open()
            ? $"설치 폴더를 열었습니다: {_installFolder.FolderPath}"
            : $"설치 폴더를 열지 못했습니다: {_installFolder.FolderPath}";
    }

    private void RefreshRepeatMinutes() => RepeatMinutesText.Text = $"{_blockedWatcher.Warning.RepeatMinutes}분";

    // ── 설정 저장 ─────────────────────────────

    private void RefreshSaveState()
    {
        var unsaved = _saver.HasUnsavedChanges;
        SaveSettingsButton.IsEnabled = unsaved;
        SaveStateText.Text = unsaved ? "● 저장하지 않은 변경" : "저장됨";
        SaveStateText.Foreground = (System.Windows.Media.Brush)FindResource(unsaved ? "Fui.Warning" : "Fui.TextDim");
    }

    private void OnSaveSettings(object sender, RoutedEventArgs e) => SaveSettings();

    private bool SaveSettings()
    {
        var saved = _saver.Save();
        StatusText.Text = saved
            ? $"설정을 저장했습니다: {_saver.FolderPath}"
            : "저장하지 못했습니다. 실행 폴더에 쓰기 권한이 있는지 확인해 주세요.";
        RefreshSaveState();
        return saved;
    }

    /// <summary>
    /// X 버튼(Alt+F4). 트레이로 숨기기가 켜져 있으면 창만 숨기고 앱은 알림 영역 아이콘으로 남는다(단축키·감시는 계속 동작).
    /// 꺼져 있으면 종료할지 묻는다. 닫히는 중인 창에서는 다른 창을 띄우거나 다시 보일 수 없으므로, 닫기를 취소한 뒤에 묻는다.
    /// </summary>
    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (_exiting)
            return;

        e.Cancel = true;
        if (_appSettings.Data.HideToTray)
            HideToTray();
        else
            Dispatcher.BeginInvoke(AskExit);
    }

    private void HideToTray()
    {
        Hide();
        _tray.ShowHiddenHintOnce();
    }

    /// <summary>종료할지 묻고 고른 대로 한다: 종료 / 취소 / 트레이로 숨기기를 켜고 숨기기.</summary>
    private void AskExit()
    {
        if (_askingExit || _exiting)
            return;

        OpenSettings(); // 최소화된 채 닫아도 무엇을 묻는지 보이게 한다.
        ExitConfirmWindow.Answer answer;
        _askingExit = true;
        try
        {
            answer = ExitConfirmWindow.Ask(this);
        }
        finally
        {
            _askingExit = false;
        }

        switch (answer)
        {
            case ExitConfirmWindow.Answer.Exit:
                ExitApp();
                break;
            case ExitConfirmWindow.Answer.HideToTray:
                SetHideToTray(true);
                HideToTray();
                break;
        }
    }

    /// <summary>앱을 끈다(트레이 메뉴의 "종료", 종료 확인 창의 "종료"). 저장하지 않은 변경이 있으면 먼저 묻고, 취소하면 끄지 않는다.</summary>
    private void ExitApp()
    {
        if (_askingExit)
        {
            Activate(); // 이미 묻고 있으면 그 창에서 고르게 한다.
            return;
        }

        if (_exiting || !ConfirmUnsavedChanges())
            return;

        _exiting = true;
        Close();
    }

    /// <summary>저장하지 않은 변경이 있으면 저장할지 묻는다.</summary>
    /// <returns>계속 꺼도 되면 true. 취소했거나 저장에 실패하면 false.</returns>
    private bool ConfirmUnsavedChanges()
    {
        if (!_saver.HasUnsavedChanges)
            return true;

        OpenSettings(); // 숨겨져 있어도 무엇을 묻는지 보이게 한다.
        _askingExit = true;
        try
        {
            var answer = MessageBox.Show(this, "저장하지 않은 설정 변경이 있습니다. 저장하고 끌까요?",
                "종료", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            return answer == MessageBoxResult.No || (answer == MessageBoxResult.Yes && SaveSettings());
        }
        finally
        {
            _askingExit = false;
        }
    }

    private QuickSlotLayoutData Layout => _layoutSettings.Layout;

    // ── 테마 색상 ─────────────────────────────

    /// <summary>테마 드롭다운을 다시 채우는 동안 선택 이벤트를 무시한다.</summary>
    private bool _refreshingThemes;

    private void RefreshTheme()
    {
        _tray.SetColor(_theme.Theme.NeonColor);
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

    /// <summary>창을 띄우지 않고 트레이에만 둔 채 시작한다(Windows 시작 프로그램으로 켜졌을 때).</summary>
    public void StartInTray() => StartWatcher();

    private bool _watcherStarted;

    /// <summary>금지 프로그램 감시를 한 번만 시작한다.</summary>
    private void StartWatcher()
    {
        if (_watcherStarted)
            return;
        _watcherStarted = true;
        _blockedWatcher.Start();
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
        _saveStateTimer.Stop();
        _blockedWatcher.Dispose();
        foreach (var window in Application.Current.Windows.OfType<BlockedWarningWindow>().ToList())
            window.Close();
        _popup.Close();
        _globalHotkey.Dispose();
        _tray.Dispose();
        // 숨겨진 창이 남아 있어도 앱을 끝낸다.
        Application.Current.Shutdown();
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
            $"'{mode.Name}' 모드를 삭제할까요?\n슬롯 {mode.Slots.Count}개와 실행 매크로, 종료·금지 프로그램도 함께 삭제됩니다.",
            "모드 삭제", MessageBoxButton.OKCancel, MessageBoxImage.Warning);
        if (answer != MessageBoxResult.OK || !_switcher.RemoveMode(mode))
            return;

        _viewMode = _switcher.Current;
        RefreshModes();
        RefreshSlots();
        StatusText.Text = $"'{mode.Name}' 모드를 삭제했습니다.";
    }

    private void OnSwitchMode(object sender, RoutedEventArgs e) => _modeChanger.Change(_viewMode);

    /// <summary>모드가 바뀐 뒤(이 창이나 Quick UI에서) 화면을 맞춘다.</summary>
    private void OnModeChanged(ModeChange change)
    {
        // 바뀌기 전의 현재 모드를 보고 있었으면 새 모드로 따라간다. 다른 모드를 보거나 편집하는 중이면 그대로 둔다.
        if (_viewMode == change.From && OwnedWindows.Count == 0)
            _viewMode = change.To;
        RefreshModes();
        RefreshSlots();

        var failed = change.FailedNames;
        StatusText.Text = $"'{change.To.Name}' 모드로 전환했습니다. 매크로 {change.Results.Count}개 실행"
                          + (failed.Count > 0 ? $", 실패 {failed.Count}개: {string.Join(", ", failed)}" : "");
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
            case "Repeat":
                _blockedWatcher.SetRepeatMinutes(_blockedWatcher.Warning.RepeatMinutes + delta);
                RefreshRepeatMinutes();
                return;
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
        _savedSlots.Remember(slot);
        RefreshSlots(slot);
        StatusText.Text = $"'{_viewMode.Name}' 모드에 '{slot.Name}' 슬롯을 추가했습니다.";
    }

    /// <summary>저장된 슬롯 목록에서 골라 보고 있는 모드에 추가한다.</summary>
    private void OnAddSaved(object sender, RoutedEventArgs e)
    {
        var picked = SavedSlotPickerWindow.ShowFor(this, _savedSlots, _viewMode);
        if (picked.Count == 0)
            return;

        var before = _viewMode.Slots.Count;
        var slots = _modeEditor.AddSavedSlots(_viewMode, picked);
        var added = _viewMode.Slots.Count - before;
        RefreshSlots(slots[^1]);
        StatusText.Text = $"'{_viewMode.Name}' 모드에 저장된 슬롯 {added}개를 추가했습니다."
                          + (added < picked.Count ? $" 이미 있는 {picked.Count - added}개는 건너뛰었습니다." : "");
    }

    private void OnEdit(object sender, RoutedEventArgs e)
    {
        if (SlotPanel.SelectedSlot is not { } selected)
            return;

        var slot = QuickSlotEditorWindow.ShowEdit(this, _slotEditor, selected);
        if (slot == null)
            return;

        _savedSlots.Remember(slot);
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

    /// <summary>슬롯을 끌어 놓은 칸의 슬롯과 자리를 바꾼다. 빈 칸에 놓으면 맨 뒤로 옮긴다.</summary>
    private void OnSlotDropped(QuickSlotData slot, QuickSlotData? target)
    {
        if (!_modeEditor.SwapSlot(_viewMode, slot, target))
            return;

        RefreshSlots(slot);
        StatusText.Text = target != null
            ? $"'{slot.Name}'과(와) '{target.Name}'의 자리를 바꿨습니다."
            : $"'{slot.Name}' 슬롯을 맨 뒤로 옮겼습니다.";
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

        if (e.Key == Key.S && Keyboard.Modifiers == ModifierKeys.Control)
        {
            SaveSettings();
            e.Handled = true;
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

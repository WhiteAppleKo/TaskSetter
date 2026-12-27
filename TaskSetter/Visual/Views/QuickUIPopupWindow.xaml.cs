using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using TaskSetter.Data.Definitions;
using TaskSetter.Logic.Macro;
using TaskSetter.Logic.QuickUI;

namespace TaskSetter.Visual.Views;

/// <summary>
/// 단축키로 띄우는 Quick UI. 현재 모드의 슬롯을 보여 주고, 하나를 실행하면 닫힌다.
/// X 버튼이나 Esc를 누르거나 다른 곳을 클릭해도 닫힌다. 슬롯 실행은 IMacroRunner, 톱니 버튼은 ISettingsOpener로 한다.
/// 모드 이름을 눌러 다른 모드를 고르면 전환할지 묻고, 전환을 누르면 닫히고 ModeSelected로 알린다.
/// 위치는 HotkeyData.PopupAtCursor에 따라 화면 중앙 또는 마우스 위치(커서가 있는 모니터 기준).
/// </summary>
public partial class QuickUIPopupWindow : Window
{
    private const double GridCellSize = 84;
    private const double ListRowHeight = 58;
    private const double ListWidth = 400;
    private const double ChromeWidth = 22;   // 좌우 여백 + 테두리
    private const double ChromeHeight = 80;  // 상단 모드 표시 + 페이지 표시 + 여백

    private const double MinWindowWidth = 240; // 칸이 적어도 모드 이름과 버튼이 들어갈 너비
    private const double NoticeHeight = 24;

    private readonly ModeData _mode;
    private readonly IMacroRunner _runner;
    private readonly ISettingsOpener _settingsOpener;
    private bool _closing;

    /// <summary>전환할지 묻고 있는 모드. 묻고 있지 않으면 null.</summary>
    private ModeData? _pendingMode;

    /// <summary>연 직후 게임이 포커스를 되찾아가도 팝업을 닫지 않고 다시 앞으로 가져오는 시간.</summary>
    private static readonly TimeSpan OpeningTime = TimeSpan.FromSeconds(1);

    /// <summary>자신을 계속 맨 위로 올리는 게임에 가려지지 않도록, 떠 있는 동안 맨 위로 다시 올린다.</summary>
    private readonly DispatcherTimer _topTimer = new(DispatcherPriority.Normal) { Interval = TimeSpan.FromMilliseconds(50) };

    private DateTime _openedAt;

    /// <summary>다른 모드로 전환을 눌러 팝업이 닫힌 뒤 발생한다.</summary>
    public event Action<ModeData>? ModeSelected;

    private QuickUIPopupWindow(IReadOnlyList<ModeData> modes, ModeData mode, bool canChangeMode,
        QuickSlotLayoutData layout, IMacroRunner runner, ISettingsOpener settingsOpener, string notice)
    {
        InitializeComponent();

        _runner = runner;
        _settingsOpener = settingsOpener;
        _mode = mode;
        foreach (var item in modes)
            ModeCombo.Items.Add(new ComboBoxItem { Content = item.Name, Tag = item, IsSelected = item == mode });
        ModeCombo.IsEnabled = canChangeMode;
        SlotPanel.Show(mode.Slots, layout);
        SlotPanel.RowActivated += row =>
        {
            if (row.Slot is { } slot)
                Run(slot);
        };

        if (layout.Layout == E_SlotLayout.List)
        {
            Width = ListWidth + ChromeWidth;
            Height = layout.Rows * ListRowHeight + ChromeHeight;
        }
        else
        {
            Width = Math.Max(layout.Columns * GridCellSize + ChromeWidth, MinWindowWidth);
            Height = layout.Rows * GridCellSize + ChromeHeight;
        }

        if (notice.Length > 0)
        {
            NoticeText.Text = notice;
            NoticeText.ToolTip = notice;
            NoticeText.Visibility = Visibility.Visible;
            Height += NoticeHeight;
        }

        _topTimer.Tick += (_, _) => KeepOnTop();
        Closing += (_, _) =>
        {
            _closing = true;
            _topTimer.Stop();
        };
    }

    /// <summary>Quick UI를 띄운다.</summary>
    /// <param name="modes">고를 수 있는 모드 전체.</param>
    /// <param name="mode">현재 모드. 이 모드의 슬롯을 보여 준다.</param>
    /// <param name="canChangeMode">false면 모드를 고를 수 없다(이미 바꾸는 중).</param>
    /// <param name="atCursor">true면 마우스 위치, false면 화면 중앙.</param>
    /// <param name="runner">슬롯을 실행할 때 쓴다.</param>
    /// <param name="settingsOpener">톱니 버튼을 누르면 설정 창을 여는 접점.</param>
    /// <param name="notice">아래쪽에 보여 줄 경고. 없으면 빈 문자열.</param>
    /// <param name="position">띄울 위치(왼쪽 위). 모드를 바꾼 뒤 같은 자리에 다시 띄울 때 쓴다. null이면 atCursor를 따른다.</param>
    public static QuickUIPopupWindow Open(IReadOnlyList<ModeData> modes, ModeData mode, bool canChangeMode,
        QuickSlotLayoutData layout, bool atCursor, IMacroRunner runner, ISettingsOpener settingsOpener,
        string notice = "", System.Windows.Point? position = null)
    {
        var popup = new QuickUIPopupWindow(modes, mode, canChangeMode, layout, runner, settingsOpener, notice);
        if (position is { } point)
            (popup.Left, popup.Top) = (point.X, point.Y);
        else
            popup.PlaceOnCursorMonitor(atCursor);
        popup._openedAt = DateTime.UtcNow;
        popup.Show();
        popup.Activate();
        popup._topTimer.Start();
        popup.SlotPanel.FocusSlots();
        return popup;
    }

    // ── 위치 ──────────────────────────────────

    /// <summary>커서가 있는 모니터의 작업 영역 안에, 중앙 또는 커서 위치로 놓는다.</summary>
    private void PlaceOnCursorMonitor(bool atCursor)
    {
        GetCursorPos(out var cursor);
        var monitor = MonitorFromPoint(cursor, MonitorDefaultToNearest);
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        GetMonitorInfo(monitor, ref info);

        // 픽셀 → WPF 단위(DIP)
        var dpi = VisualTreeHelper.GetDpi(Application.Current.MainWindow ?? this);
        double ToX(int px) => px / dpi.DpiScaleX;
        double ToY(int px) => px / dpi.DpiScaleY;

        var workLeft = ToX(info.Work.Left);
        var workTop = ToY(info.Work.Top);
        var workRight = ToX(info.Work.Right);
        var workBottom = ToY(info.Work.Bottom);

        double left, top;
        if (atCursor)
        {
            left = ToX(cursor.X) - Width / 2;
            top = ToY(cursor.Y) - Height / 2;
        }
        else
        {
            left = (workLeft + workRight - Width) / 2;
            top = (workTop + workBottom - Height) / 2;
        }

        Left = Math.Clamp(left, workLeft, Math.Max(workLeft, workRight - Width));
        Top = Math.Clamp(top, workTop, Math.Max(workTop, workBottom - Height));
    }

    // ── 입력 ──────────────────────────────────

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        // 모드 목록이 펼쳐져 있으면 Esc는 목록만 접고, 다른 키로 슬롯이 실행되지 않게 한다.
        if (ModeCombo.IsDropDownOpen)
        {
            if (e.Key == Key.Escape)
                ModeCombo.IsDropDownOpen = false;
            e.Handled = true;
            return;
        }

        // 전환할지 묻는 동안에는 가려진 슬롯이 실행되지 않게 한다.
        if (_pendingMode != null)
        {
            if (e.Key == Key.Escape)
                CancelMode();
            else if (e.Key == Key.Enter && !e.IsRepeat)
                ConfirmMode();
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Escape)
        {
            CloseOnce();
            e.Handled = true;
            return;
        }

        if (SlotPanel.SlotForNumberKey(e.Key) is { } slot)
        {
            Run(slot);
            e.Handled = true;
        }
    }

    /// <summary>다른 곳을 클릭하는 등 포커스를 잃으면 닫는다. 연 직후 클릭 없이 잃었으면 게임이 되찾아간 것이므로 다시 가져온다.</summary>
    private void OnDeactivated(object? sender, EventArgs e)
    {
        if (DateTime.UtcNow - _openedAt < OpeningTime && !IsMouseDown())
            Dispatcher.BeginInvoke(TakeFocusBack, DispatcherPriority.Input);
        else
            CloseOnce();
    }

    private void TakeFocusBack()
    {
        if (_closing || IsActive)
            return;

        RunningProgram.Activate(new WindowInteropHelper(this).Handle);
        Activate();
        SlotPanel.FocusSlots();
    }

    private void KeepOnTop()
    {
        SetWindowPos(new WindowInteropHelper(this).Handle, HwndTopmost, 0, 0, 0, 0, SwpNoSize | SwpNoMove | SwpNoActivate);

        if (IsActive)
            return;

        // 포커스를 받지 못한 채 떠 있으면 다시 가져온다. 끝내 받지 못해도 바깥을 클릭하면 닫는다.
        if (IsMouseDown() && !IsMouseOver && !ModeCombo.IsDropDownOpen)
            CloseOnce();
        else if (DateTime.UtcNow - _openedAt < OpeningTime)
            TakeFocusBack();
    }

    private static bool IsMouseDown() =>
        new[] { VkLeftButton, VkRightButton, VkMiddleButton }.Any(b => GetAsyncKeyState(b) < 0);

    private void OnClose(object sender, RoutedEventArgs e) => CloseOnce();

    /// <summary>모드 목록이 접혔을 때 다른 모드를 골랐으면 전환할지 묻는다. 아직 전환하지 않는다.</summary>
    private void OnModeDropDownClosed(object? sender, EventArgs e)
    {
        if (_closing)
            return;

        if ((ModeCombo.SelectedItem as ComboBoxItem)?.Tag is not ModeData mode || mode == _mode)
        {
            CancelMode();
            return;
        }

        _pendingMode = mode;
        ConfirmText.Text = $"'{mode.Name}' 모드로 전환할까요?";
        ConfirmDetailText.Text = mode.StartMacros.Count > 0
            ? $"실행 매크로 {mode.StartMacros.Count}개를 실행합니다."
            : "실행 매크로가 없습니다.";
        ConfirmPanel.Visibility = Visibility.Visible;
    }

    private void OnConfirmMode(object sender, RoutedEventArgs e) => ConfirmMode();

    private void OnCancelMode(object sender, RoutedEventArgs e) => CancelMode();

    private void ConfirmMode()
    {
        if (_pendingMode is not { } mode || _closing)
            return;

        CloseOnce();
        ModeSelected?.Invoke(mode);
    }

    /// <summary>전환하지 않고 현재 모드의 슬롯으로 돌아간다.</summary>
    private void CancelMode()
    {
        _pendingMode = null;
        ConfirmPanel.Visibility = Visibility.Collapsed;
        ModeCombo.SelectedItem = ModeCombo.Items.OfType<ComboBoxItem>().First(i => i.Tag == _mode);
        SlotPanel.FocusSlots();
    }

    /// <summary>톱니 버튼: 팝업을 닫고 설정 창을 연다.</summary>
    private void OnOpenSettings(object sender, RoutedEventArgs e)
    {
        CloseOnce();
        _settingsOpener.OpenSettings();
    }

    private void Run(QuickSlotData slot)
    {
        CloseOnce();
        _runner.Execute(slot);
    }

    private void CloseOnce()
    {
        if (_closing)
            return;

        _closing = true;
        Close();
    }

    // ── Win32 ─────────────────────────────────

    private const uint MonitorDefaultToNearest = 2;
    private const uint SwpNoSize = 0x1, SwpNoMove = 0x2, SwpNoActivate = 0x10;
    private const int VkLeftButton = 0x01, VkRightButton = 0x02, VkMiddleButton = 0x04;
    private static readonly IntPtr HwndTopmost = new(-1);

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X, Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public Rect Monitor;
        public Rect Work;
        public uint Flags;
    }

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int key);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out Point point);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(Point point, uint flags);

    [DllImport("user32.dll")]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
}

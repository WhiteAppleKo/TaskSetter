using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using TaskSetter.Data.Definitions;
using TaskSetter.Logic.Macro;
using TaskSetter.Logic.QuickUI;

namespace TaskSetter.Visual.Views;

/// <summary>
/// 단축키로 띄우는 Quick UI. 현재 모드의 슬롯을 보여 주고, 하나를 실행하면 닫힌다.
/// Esc를 누르거나 다른 곳을 클릭해도 닫힌다. 슬롯 실행은 IMacroRunner, 톱니 버튼은 ISettingsOpener로 한다.
/// 위치는 HotkeyData.PopupAtCursor에 따라 화면 중앙 또는 마우스 위치(커서가 있는 모니터 기준).
/// </summary>
public partial class QuickUIPopupWindow : Window
{
    private const double GridCellSize = 84;
    private const double ListRowHeight = 58;
    private const double ListWidth = 400;
    private const double ChromeWidth = 22;   // 좌우 여백 + 테두리
    private const double ChromeHeight = 80;  // 상단 모드 표시 + 페이지 표시 + 여백

    private readonly IMacroRunner _runner;
    private readonly ISettingsOpener _settingsOpener;
    private bool _closing;

    private QuickUIPopupWindow(ModeData mode, QuickSlotLayoutData layout, IMacroRunner runner,
        ISettingsOpener settingsOpener)
    {
        InitializeComponent();

        _runner = runner;
        _settingsOpener = settingsOpener;
        ModeText.Text = mode.Name;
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
            Width = layout.Columns * GridCellSize + ChromeWidth;
            Height = layout.Rows * GridCellSize + ChromeHeight;
        }

        Closing += (_, _) => _closing = true;
    }

    /// <summary>Quick UI를 띄운다.</summary>
    /// <param name="atCursor">true면 마우스 위치, false면 화면 중앙.</param>
    /// <param name="runner">슬롯을 실행할 때 쓴다.</param>
    /// <param name="settingsOpener">톱니 버튼을 누르면 설정 창을 여는 접점.</param>
    public static QuickUIPopupWindow Open(ModeData mode, QuickSlotLayoutData layout, bool atCursor,
        IMacroRunner runner, ISettingsOpener settingsOpener)
    {
        var popup = new QuickUIPopupWindow(mode, layout, runner, settingsOpener);
        popup.PlaceOnCursorMonitor(atCursor);
        popup.Show();
        popup.Activate();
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

    private void OnDeactivated(object? sender, EventArgs e) => CloseOnce();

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
    private static extern bool GetCursorPos(out Point point);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(Point point, uint flags);

    [DllImport("user32.dll")]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
}

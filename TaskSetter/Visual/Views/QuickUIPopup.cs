using System.Windows;
using System.Windows.Threading;
using TaskSetter.Data.Definitions;
using TaskSetter.Logic.Macro;
using TaskSetter.Logic.Mode;
using TaskSetter.Logic.QuickUI;

namespace TaskSetter.Visual.Views;

/// <summary>
/// Quick UI 팝업 창(QuickUIPopupWindow)을 열고 닫는다. 열 때마다 현재 모드·배치·위치 설정을 새로 읽는다.
/// </summary>
public class QuickUIPopup : IQuickUIPopup
{
    private readonly IModeSwitcher _switcher;
    private readonly IModeChanger _modeChanger;
    private readonly ILayoutSettings _layoutSettings;
    private readonly IGlobalHotkey _hotkey;
    private readonly IMacroRunner _runner;
    private readonly ISettingsOpener _settingsOpener;

    private QuickUIPopupWindow? _window;

    public QuickUIPopup(IModeSwitcher switcher, IModeChanger modeChanger, ILayoutSettings layoutSettings,
        IGlobalHotkey hotkey, IMacroRunner runner, ISettingsOpener settingsOpener)
    {
        _switcher = switcher;
        _modeChanger = modeChanger;
        _layoutSettings = layoutSettings;
        _hotkey = hotkey;
        _runner = runner;
        _settingsOpener = settingsOpener;
    }

    public bool IsOpen => _window is { IsVisible: true };

    public void Toggle()
    {
        if (IsOpen)
        {
            Close();
            return;
        }

        Open();
    }

    private void Open(string notice = "", Point? position = null)
    {
        var window = QuickUIPopupWindow.Open(_switcher.Modes, _switcher.Current, !_modeChanger.IsChanging,
            _layoutSettings.Layout, _hotkey.Hotkey.PopupAtCursor, _runner, _settingsOpener, notice, position);
        _window = window;
        window.Closed += (_, _) =>
        {
            if (_window == window)
                _window = null;
        };
        // 팝업이 화면에서 사라진 뒤에 바꾼다. 종료 프로그램 알림을 가리거나 멈춘 채 남아 있지 않게 한다.
        window.ModeSelected += mode => window.Dispatcher.BeginInvoke(
            () => ChangeMode(mode, new Point(window.Left, window.Top)), DispatcherPriority.Background);
    }

    /// <summary>모드를 바꾸고, 새 모드의 슬롯으로 같은 자리에 다시 띄운다.</summary>
    private void ChangeMode(ModeData mode, Point position)
    {
        if (_modeChanger.Change(mode) is not { } change)
            return;

        Close(); // 종료 프로그램 알림이 떠 있는 동안 단축키로 다시 열었을 수 있다.
        Open(change.FailedNames.Count > 0 ? $"실행 실패: {string.Join(", ", change.FailedNames)}" : "", position);
    }

    public void Close() => _window?.Close();
}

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
    private readonly ILayoutSettings _layoutSettings;
    private readonly IGlobalHotkey _hotkey;
    private readonly IMacroRunner _runner;
    private readonly ISettingsOpener _settingsOpener;

    private QuickUIPopupWindow? _window;

    public QuickUIPopup(IModeSwitcher switcher, ILayoutSettings layoutSettings, IGlobalHotkey hotkey,
        IMacroRunner runner, ISettingsOpener settingsOpener)
    {
        _switcher = switcher;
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

        _window = QuickUIPopupWindow.Open(_switcher.Current, _layoutSettings.Layout, _hotkey.Hotkey.PopupAtCursor,
            _runner, _settingsOpener);
        _window.Closed += (_, _) => _window = null;
    }

    public void Close() => _window?.Close();
}

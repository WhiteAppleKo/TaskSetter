using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;
using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.QuickUI;

/// <summary>
/// Win32 RegisterHotKey로 만든 전역 단축키. 화면에 보이지 않는 메시지 전용 창으로 WM_HOTKEY를 받는다.
/// UI 스레드에서 만들어야 한다.
/// </summary>
public sealed class GlobalHotkey : IGlobalHotkey
{
    private const int WmHotkey = 0x0312;
    private const int HotkeyId = 0x5453; // 이 창 안에서만 쓰는 임의의 ID
    private const uint ModAlt = 0x1, ModControl = 0x2, ModShift = 0x4, ModWin = 0x8, ModNoRepeat = 0x4000;

    private readonly HwndSource _source;

    /// <param name="hotkey">처음 등록할 단축키 설정. 등록에 실패해도 설정은 그대로 가진다(IsRegistered로 확인).</param>
    public GlobalHotkey(HotkeyData hotkey)
    {
        // HWND_MESSAGE(-3)를 부모로 두면 화면에 나타나지 않는 메시지 전용 창이 된다.
        _source = new HwndSource(new HwndSourceParameters("TaskSetter.GlobalHotkey") { ParentWindow = new IntPtr(-3) });
        _source.AddHook(WndProc);

        Hotkey = hotkey;
        IsRegistered = TryRegister(hotkey.Modifiers, hotkey.Key);
    }

    public event Action? Pressed;

    public HotkeyData Hotkey { get; }

    public bool IsRegistered { get; private set; }

    public bool Register(ModifierKeys modifiers, Key key)
    {
        if (modifiers == ModifierKeys.None)
            return false;

        var wasRegistered = IsRegistered;
        UnregisterCurrent();

        if (TryRegister(modifiers, key))
        {
            Hotkey.Modifiers = modifiers;
            Hotkey.Key = key;
            IsRegistered = true;
            return true;
        }

        // 실패하면 이전 단축키를 다시 등록한다.
        IsRegistered = wasRegistered && TryRegister(Hotkey.Modifiers, Hotkey.Key);
        return false;
    }

    public void SetPopupAtCursor(bool atCursor) => Hotkey.PopupAtCursor = atCursor;

    public void Dispose()
    {
        UnregisterCurrent();
        _source.RemoveHook(WndProc);
        _source.Dispose();
    }

    private bool TryRegister(ModifierKeys modifiers, Key key)
    {
        var vk = (uint)KeyInterop.VirtualKeyFromKey(key);
        return vk != 0 && RegisterHotKey(_source.Handle, HotkeyId, ToNative(modifiers) | ModNoRepeat, vk);
    }

    private void UnregisterCurrent()
    {
        if (IsRegistered)
            UnregisterHotKey(_source.Handle, HotkeyId);
        IsRegistered = false;
    }

    private static uint ToNative(ModifierKeys modifiers)
    {
        uint result = 0;
        if (modifiers.HasFlag(ModifierKeys.Alt)) result |= ModAlt;
        if (modifiers.HasFlag(ModifierKeys.Control)) result |= ModControl;
        if (modifiers.HasFlag(ModifierKeys.Shift)) result |= ModShift;
        if (modifiers.HasFlag(ModifierKeys.Windows)) result |= ModWin;
        return result;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam.ToInt32() == HotkeyId)
        {
            Pressed?.Invoke();
            handled = true;
        }
        return IntPtr.Zero;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}

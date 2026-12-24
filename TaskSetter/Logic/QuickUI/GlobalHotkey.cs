using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.QuickUI;

/// <summary>
/// Win32 RegisterHotKey로 만든 전역 단축키. 화면에 보이지 않는 메시지 전용 창으로 WM_HOTKEY를 받는다.
/// 일부 게임은 앞에 있는 동안 이 단축키를 막는다. 그래서 키 입력도 직접 확인해(RawKeyListener), 눌렸는데 WM_HOTKEY가 오지 않으면 대신 알린다.
/// UI 스레드에서 만들어야 한다.
/// </summary>
public sealed class GlobalHotkey : IGlobalHotkey
{
    private const int WmHotkey = 0x0312;
    private const int HotkeyId = 0x5453; // 이 창 안에서만 쓰는 임의의 ID
    private const uint ModAlt = 0x1, ModControl = 0x2, ModShift = 0x4, ModWin = 0x8, ModNoRepeat = 0x4000;

    /// <summary>키 입력을 직접 확인한 뒤 WM_HOTKEY를 기다리는 시간. 이 안에 오지 않으면 막힌 것으로 본다.</summary>
    private static readonly TimeSpan HotkeyWait = TimeSpan.FromMilliseconds(60);

    /// <summary>두 방법이 같은 누름을 두 번 알리지 않도록, 한 번 알린 뒤 다른 방법의 알림을 무시하는 시간.</summary>
    private static readonly TimeSpan SamePress = TimeSpan.FromMilliseconds(300);

    private readonly HwndSource _source;
    private readonly RawKeyListener _rawKeys;
    private readonly DispatcherTimer _hotkeyWait = new(DispatcherPriority.Input) { Interval = HotkeyWait };
    private DateTime _hotkeyAt, _rawAt;

    /// <param name="hotkey">처음 등록할 단축키 설정. 등록에 실패해도 설정은 그대로 가진다(IsRegistered로 확인).</param>
    public GlobalHotkey(HotkeyData hotkey)
    {
        // HWND_MESSAGE(-3)를 부모로 두면 화면에 나타나지 않는 메시지 전용 창이 된다.
        _source = new HwndSource(new HwndSourceParameters("TaskSetter.GlobalHotkey") { ParentWindow = new IntPtr(-3) });
        _source.AddHook(WndProc);

        Hotkey = hotkey;
        IsRegistered = TryRegister(hotkey.Modifiers, hotkey.Key);

        _hotkeyWait.Tick += (_, _) => OnHotkeyMissing();
        _rawKeys = new RawKeyListener(_source, () => (Hotkey.Modifiers, Hotkey.Key));
        _rawKeys.Pressed += OnRawPressed;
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
        _hotkeyWait.Stop();
        _rawKeys.Dispose();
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

    /// <summary>보통 때: Windows가 단축키를 알려 주었다.</summary>
    private void OnHotkey()
    {
        _hotkeyWait.Stop();
        _hotkeyAt = DateTime.UtcNow;
        if (_hotkeyAt - _rawAt > SamePress)
            Pressed?.Invoke();
    }

    /// <summary>조합이 눌린 것을 직접 확인했다. 단축키가 오는지 잠깐 기다린다. 다른 프로그램이 쓰는 조합이면 무시한다.</summary>
    private void OnRawPressed()
    {
        if (!IsRegistered || DateTime.UtcNow - _hotkeyAt < HotkeyWait)
            return;

        _hotkeyWait.Stop();
        _hotkeyWait.Start();
    }

    /// <summary>눌렸는데 단축키가 오지 않았다. 앞에 있는 게임이 막은 것이므로 대신 알린다.</summary>
    private void OnHotkeyMissing()
    {
        _hotkeyWait.Stop();
        _rawAt = DateTime.UtcNow;
        Pressed?.Invoke();
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam.ToInt32() == HotkeyId)
        {
            OnHotkey();
            handled = true;
        }
        return IntPtr.Zero;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}

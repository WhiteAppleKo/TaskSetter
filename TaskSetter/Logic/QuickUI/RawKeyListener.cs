using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;

namespace TaskSetter.Logic.QuickUI;

/// <summary>
/// 다른 프로그램이 앞에 있어도 키보드 입력을 직접 받아(Raw Input) 정해진 키 조합이 눌렸는지 확인한다.
/// 일부 게임은 앞에 있는 동안 전역 단축키(RegisterHotKey)를 막기 때문에, 그때 대신 쓴다.
/// 찾는 조합인지만 확인하며, 누른 키를 저장하거나 막지 않는다.
/// 관리자 권한 프로그램이 앞에 있으면 Windows가 입력을 주지 않는다. UI 스레드에서 만들어야 한다.
/// </summary>
public sealed class RawKeyListener : IDisposable
{
    private const int WmInput = 0x00FF;
    private const uint RidInput = 0x10000003, RidevInputSink = 0x100, RidevRemove = 0x1, TypeKeyboard = 1;
    private const ushort GenericDesktop = 1, Keyboard = 6, KeyUp = 1;
    private const int VkShift = 0x10, VkControl = 0x11, VkAlt = 0x12, VkLeftWin = 0x5B, VkRightWin = 0x5C;

    private readonly HwndSource _source;
    private readonly Func<(ModifierKeys Modifiers, Key Key)> _combo;
    private bool _down;

    /// <param name="source">입력을 받을 창.</param>
    /// <param name="combo">찾을 키 조합. 누를 때마다 다시 읽는다.</param>
    public RawKeyListener(HwndSource source, Func<(ModifierKeys Modifiers, Key Key)> combo)
    {
        _source = source;
        _combo = combo;
        _source.AddHook(WndProc);
        Register(RidevInputSink, source.Handle);
    }

    /// <summary>조합이 눌리면 발생한다. 누르고 있는 동안에는 한 번만 발생한다.</summary>
    public event Action? Pressed;

    public void Dispose()
    {
        Register(RidevRemove, IntPtr.Zero);
        _source.RemoveHook(WndProc);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmInput && Read(lParam) is { } key)
            OnKey(key.VirtualKey, (key.Flags & KeyUp) == 0);
        return IntPtr.Zero;
    }

    private void OnKey(int virtualKey, bool down)
    {
        var (modifiers, key) = _combo();
        if (virtualKey != KeyInterop.VirtualKeyFromKey(key))
            return;

        var started = down && !_down;
        _down = down;
        if (started && CurrentModifiers() == modifiers)
            Pressed?.Invoke();
    }

    private static ModifierKeys CurrentModifiers()
    {
        var result = ModifierKeys.None;
        if (IsDown(VkShift)) result |= ModifierKeys.Shift;
        if (IsDown(VkControl)) result |= ModifierKeys.Control;
        if (IsDown(VkAlt)) result |= ModifierKeys.Alt;
        if (IsDown(VkLeftWin) || IsDown(VkRightWin)) result |= ModifierKeys.Windows;
        return result;
    }

    private static bool IsDown(int virtualKey) => GetAsyncKeyState(virtualKey) < 0;

    private static (int VirtualKey, ushort Flags)? Read(IntPtr input)
    {
        var size = (uint)Marshal.SizeOf<RawKeyboardInput>();
        var read = GetRawInputData(input, RidInput, out var data, ref size, (uint)Marshal.SizeOf<RawInputHeader>());
        return read != uint.MaxValue && data.Header.Type == TypeKeyboard ? (data.VirtualKey, data.Flags) : null;
    }

    private static void Register(uint flags, IntPtr window)
    {
        var device = new RawInputDevice { UsagePage = GenericDesktop, Usage = Keyboard, Flags = flags, Target = window };
        RegisterRawInputDevices([device], 1, (uint)Marshal.SizeOf<RawInputDevice>());
    }

    // ── Win32 ─────────────────────────────────

    [StructLayout(LayoutKind.Sequential)]
    private struct RawInputDevice
    {
        public ushort UsagePage, Usage;
        public uint Flags;
        public IntPtr Target;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RawInputHeader
    {
        public uint Type, Size;
        public IntPtr Device, WParam;
    }

    /// <summary>RAWINPUT 중 키보드 부분. 마우스 정보가 더 커서 뒤를 비워 크기를 맞춘다.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct RawKeyboardInput
    {
        public RawInputHeader Header;
        public ushort MakeCode, Flags, Reserved, VirtualKey;
        public uint Message, ExtraInformation;
        private readonly ulong _padding;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterRawInputDevices(RawInputDevice[] devices, uint count, uint size);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetRawInputData(IntPtr input, uint command, out RawKeyboardInput data, ref uint size,
        uint headerSize);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int virtualKey);
}

using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;
using TaskSetter.Logic.QuickUI;

namespace TaskSetter.Logic.Macro;

/// <summary>
/// 슬롯이 실행할 프로그램이 이미 켜져 있는지 찾고, 앞으로 가져오거나 닫는다.
/// 찾을 수 있는 대상: .exe 경로, "notepad" 같은 이름, .exe를 가리키는 .lnk, 설치된 앱 링크
/// (일반 프로그램은 실행 파일 경로로, Store 앱은 앱 ID로 찾는다). 스크립트(.bat 등)는 찾지 않는다.
/// </summary>
public static class RunningProgram
{
    private static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(5);

    /// <summary>실행 대상과 같은 프로그램의 켜져 있는 프로세스. 없거나 찾을 수 없는 대상이면 빈 목록.</summary>
    public static List<Process> Find(string link)
    {
        link = link.Trim();
        if (ResolveExe(link) is not { } exe)
            return InstalledApp.IsAppLink(link) && AppIdOf(link).Contains('!') ? FindByAppId(AppIdOf(link)) : [];

        var self = Environment.ProcessId;
        var sameName = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(exe))
            .Where(p => p.Id != self)
            .ToList();

        // 경로까지 같은 것을 우선한다. 경로를 모르거나(이름만 적은 경우) 별칭으로 실행돼 경로가 다르면 이름으로 찾는다.
        var samePath = Path.IsPathRooted(exe)
            ? sameName.Where(p => string.Equals(ImagePath(p), exe, StringComparison.OrdinalIgnoreCase)).ToList()
            : [];
        return samePath.Count > 0 ? samePath : sameName;
    }

    /// <summary>
    /// 관리자 권한으로 실행 중인지. 권한이 높은 프로세스는 정보를 읽을 수 없으므로, 읽지 못하면 관리자로 본다.
    /// </summary>
    public static bool IsElevated(Process process)
    {
        var handle = OpenProcess(ProcessQueryLimitedInformation, false, process.Id);
        if (handle == IntPtr.Zero)
            return true;

        try
        {
            if (!OpenProcessToken(handle, TokenQuery, out var token))
                return true;
            try
            {
                return !GetTokenInformation(token, TokenElevation, out var elevated, sizeof(int), out _) || elevated != 0;
            }
            finally
            {
                CloseHandle(token);
            }
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    /// <summary>
    /// 실행 대상의 켜져 있는 창을 앞으로 가져온다(최소화돼 있으면 복원).
    /// 계산기 같은 Store 앱은 보이는 창의 주인이 앱이 아니라 Windows(ApplicationFrameHost)라서,
    /// 창에 붙은 앱 ID로 먼저 찾는다.
    /// </summary>
    /// <returns>가져왔으면 true. 실행 중이 아니거나 창이 없으면(트레이에만 있는 등) false.</returns>
    public static bool BringToFront(string link)
    {
        link = link.Trim();
        if (InstalledApp.IsAppLink(link) && AppIdOf(link) is var appId && appId.Contains('!')
            && FindAppFrameWindow(appId) is var frame && frame != IntPtr.Zero)
            return Activate(frame);

        var processes = Find(link);
        try
        {
            return BringToFront(processes);
        }
        finally
        {
            processes.ForEach(p => p.Dispose());
        }
    }

    /// <summary>창이 있는 첫 프로세스의 창을 앞으로 가져온다(최소화돼 있으면 복원).</summary>
    /// <returns>가져왔으면 true. 창이 없으면(트레이에만 있는 등) false.</returns>
    public static bool BringToFront(IEnumerable<Process> processes)
    {
        var window = processes.Select(p => p.MainWindowHandle).FirstOrDefault(h => h != IntPtr.Zero);
        return window != IntPtr.Zero && Activate(window);
    }

    /// <summary>창을 앞으로 가져온다(최소화돼 있으면 복원).</summary>
    private static bool Activate(IntPtr window)
    {
        if (IsIconic(window))
            ShowWindow(window, SwRestore);

        // 다른 프로그램을 앞으로 가져오는 것은 Windows가 막을 수 있어, 지금 앞에 있는 창의 입력에 잠시 붙어서 요청한다.
        var foregroundThread = GetWindowThreadProcessId(GetForegroundWindow(), out _);
        var myThread = GetCurrentThreadId();
        var attached = foregroundThread != myThread && AttachThreadInput(myThread, foregroundThread, true);
        try
        {
            SetForegroundWindow(window);
        }
        finally
        {
            if (attached)
                AttachThreadInput(myThread, foregroundThread, false);
        }

        // 관리자 권한 창은 일반 권한에서 ShowWindow로 복원할 수 없다. Alt+Tab과 같은 방식으로 한 번 더 전환한다.
        if (IsIconic(window))
            SwitchToThisWindow(window, true);
        return true;
    }

    /// <summary>창을 닫아 프로세스를 끝낸다(강제 종료는 하지 않는다). 저장 확인 등은 그 프로그램이 직접 묻는다.</summary>
    /// <returns>모두 끝났으면 true. 창이 없거나 제한 시간 안에 끝나지 않으면 false.</returns>
    public static bool Close(IReadOnlyList<Process> processes)
    {
        var withWindow = processes.Where(p => p.MainWindowHandle != IntPtr.Zero).ToList();
        if (withWindow.Count == 0)
            return false;

        foreach (var process in withWindow)
            process.CloseMainWindow();

        var deadline = DateTime.UtcNow + CloseTimeout;
        foreach (var process in processes)
        {
            var left = deadline - DateTime.UtcNow;
            if (!process.WaitForExit(left > TimeSpan.Zero ? left : TimeSpan.Zero))
                return false;
        }
        return true;
    }

    // ── 실행 파일 알아내기 ─────────────────────

    /// <summary>실행 대상이 가리키는 .exe. 경로를 모르면 파일 이름만, 알아낼 수 없으면 null.</summary>
    private static string? ResolveExe(string link)
    {
        if (InstalledApp.IsAppLink(link))
            return ResolveAppLink(link);

        if (link.Contains("://"))
            return null;

        var extension = Path.GetExtension(link);
        if (extension.Equals(".lnk", StringComparison.OrdinalIgnoreCase))
            return ResolveShortcut(link);
        if (extension.Length == 0 && link.IndexOfAny(['\\', '/', ':']) < 0)
            return ResolveByName(link + ".exe");
        if (!extension.Equals(".exe", StringComparison.OrdinalIgnoreCase))
            return null;

        return Path.IsPathRooted(link) ? Path.GetFullPath(link) : ResolveByName(link);
    }

    private static string AppIdOf(string appLink) => appLink[(appLink.IndexOf('\\') + 1)..];

    /// <summary>설치된 앱 링크마다 알아낸 실행 파일(없으면 null). 셸에 묻는 일은 느려서 한 번만 한다.</summary>
    private static readonly Dictionary<string, string?> AppTargetCache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 일반 프로그램의 앱 ID는 실행 파일 경로("{알려진 폴더 GUID}\폴더\app.exe" 형식일 수 있다)이거나,
    /// "Chrome" 같은 이름이다. 이름이면 셸에 실행 파일 경로를 묻는다. Store 앱 ID(이름!App)는 null.
    /// </summary>
    private static string? ResolveAppLink(string link)
    {
        var appId = AppIdOf(link);
        if (!appId.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            if (appId.Contains('!'))
                return null;
            if (!AppTargetCache.TryGetValue(appId, out var target))
                AppTargetCache[appId] = target = ShellTargetOf(appId);
            return target;
        }

        if (appId.StartsWith('{') && appId.IndexOf('}') is > 0 and var end
            && Guid.TryParse(appId[..(end + 1)], out var folderId)
            && SHGetKnownFolderPath(folderId, 0, IntPtr.Zero, out var folder) == 0)
            return Path.Combine(folder, appId[(end + 1)..].TrimStart('\\'));

        return Path.IsPathRooted(appId) ? appId : null;
    }

    /// <summary>설치된 앱 목록(shell:AppsFolder) 항목이 가리키는 .exe. 모르면 null.</summary>
    private static string? ShellTargetOf(string appId)
    {
        if (Type.GetTypeFromProgID("Shell.Application") is not { } shellType)
            return null;

        object? shell = null;
        try
        {
            shell = Activator.CreateInstance(shellType);
            dynamic folder = ((dynamic)shell!).NameSpace("shell:AppsFolder");
            dynamic? item = folder?.ParseName(appId);
            string? target = item?.ExtendedProperty("System.Link.TargetParsingPath") as string;
            return target != null && target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? target : null;
        }
        catch (Exception e) when (e is COMException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
        {
            return null;
        }
        finally
        {
            if (shell != null)
                Marshal.FinalReleaseComObject(shell);
        }
    }

    /// <summary>
    /// Store 앱의 보이는 창(ApplicationFrameWindow) 중 앱 ID가 appId인 것. 최소화돼 있어도 찾는다. 없으면 IntPtr.Zero.
    /// </summary>
    private static IntPtr FindAppFrameWindow(string appId)
    {
        var found = IntPtr.Zero;
        EnumWindows((window, _) =>
        {
            var className = new StringBuilder(64);
            if (GetClassName(window, className, className.Capacity) > 0
                && className.ToString() == "ApplicationFrameWindow"
                && string.Equals(AppIdOfWindow(window), appId, StringComparison.OrdinalIgnoreCase))
            {
                found = window;
                return false;
            }
            return true;
        }, IntPtr.Zero);
        return found;
    }

    /// <summary>창에 붙은 앱 ID(System.AppUserModel.ID). 없으면 null.</summary>
    private static string? AppIdOfWindow(IntPtr window)
    {
        var iid = typeof(IPropertyStore).GUID;
        if (SHGetPropertyStoreForWindow(window, ref iid, out var store) != 0 || store == null)
            return null;

        try
        {
            var key = AppUserModelIdKey;
            if (store.GetValue(ref key, out var value) != 0)
                return null;
            try
            {
                return value.Type == VtLpwstr ? Marshal.PtrToStringUni(value.Pointer) : null;
            }
            finally
            {
                PropVariantClear(ref value);
            }
        }
        finally
        {
            Marshal.ReleaseComObject(store);
        }
    }

    /// <summary>Store 앱처럼 앱 ID(AUMID)를 가진 프로세스 중 appId와 같은 것.</summary>
    private static List<Process> FindByAppId(string appId)
    {
        var found = new List<Process>();
        foreach (var process in Process.GetProcesses())
        {
            if (string.Equals(AppIdOfProcess(process), appId, StringComparison.OrdinalIgnoreCase))
                found.Add(process);
            else
                process.Dispose();
        }
        return found;
    }

    private static string? AppIdOfProcess(Process process)
    {
        var handle = OpenProcess(ProcessQueryLimitedInformation, false, process.Id);
        if (handle == IntPtr.Zero)
            return null;

        try
        {
            var length = 256;
            var buffer = new StringBuilder(length);
            return GetApplicationUserModelId(handle, ref length, buffer) == 0 ? buffer.ToString() : null;
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    /// <summary>.lnk 바로가기가 가리키는 .exe.</summary>
    private static string? ResolveShortcut(string path)
    {
        if (!File.Exists(path) || Type.GetTypeFromProgID("WScript.Shell") is not { } shellType)
            return null;

        object? shell = null;
        try
        {
            shell = Activator.CreateInstance(shellType);
            dynamic shortcut = ((dynamic)shell!).CreateShortcut(path);
            string target = shortcut.TargetPath;
            Marshal.FinalReleaseComObject(shortcut);
            return target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? target : null;
        }
        catch (COMException)
        {
            return null;
        }
        finally
        {
            if (shell != null)
                Marshal.FinalReleaseComObject(shell);
        }
    }

    /// <summary>"notepad.exe"처럼 이름만 적은 프로그램을 Windows와 같은 순서로 찾는다. 못 찾으면 이름 그대로.</summary>
    private static string ResolveByName(string fileName)
    {
        foreach (var root in new[] { Registry.CurrentUser, Registry.LocalMachine })
        {
            using var key = root.OpenSubKey($@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\{fileName}");
            if (key?.GetValue(null) is string registered && registered.Trim('"') is var path && File.Exists(path))
                return path;
        }

        var found = new StringBuilder(260);
        return SearchPath(null, fileName, null, found.Capacity, found, IntPtr.Zero) > 0 ? found.ToString() : fileName;
    }

    private static string? ImagePath(Process process)
    {
        var handle = OpenProcess(ProcessQueryLimitedInformation, false, process.Id);
        if (handle == IntPtr.Zero)
            return null;

        try
        {
            var buffer = new StringBuilder(1024);
            var size = buffer.Capacity;
            return QueryFullProcessImageName(handle, 0, buffer, ref size) ? buffer.ToString() : null;
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    // ── Win32 ─────────────────────────────────

    private const uint ProcessQueryLimitedInformation = 0x1000;
    private const uint TokenQuery = 0x0008;
    private const int TokenElevation = 20;
    private const int SwRestore = 9;

    [DllImport("kernel32.dll")]
    private static extern IntPtr OpenProcess(uint access, bool inherit, int processId);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr handle);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern bool QueryFullProcessImageName(IntPtr process, uint flags, StringBuilder name, ref int size);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern uint SearchPath(string? path, string fileName, string? extension, int bufferLength,
        StringBuilder buffer, IntPtr filePart);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetApplicationUserModelId(IntPtr process, ref int length, StringBuilder appId);

    [DllImport("advapi32.dll")]
    private static extern bool OpenProcessToken(IntPtr process, uint access, out IntPtr token);

    [DllImport("advapi32.dll")]
    private static extern bool GetTokenInformation(IntPtr token, int infoClass, out int info, int length, out int returned);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid id, uint flags,
        IntPtr token, out string path);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr window, int command);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr window);

    [DllImport("user32.dll")]
    private static extern void SwitchToThisWindow(IntPtr window, bool altTab);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [DllImport("user32.dll")]
    private static extern bool AttachThreadInput(uint attach, uint attachTo, bool doAttach);

    private delegate bool EnumWindowsProc(IntPtr window, IntPtr param);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr param);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr window, StringBuilder name, int length);

    [DllImport("shell32.dll")]
    private static extern int SHGetPropertyStoreForWindow(IntPtr window, ref Guid iid,
        [MarshalAs(UnmanagedType.Interface)] out IPropertyStore? store);

    [DllImport("ole32.dll")]
    private static extern int PropVariantClear(ref PropVariant value);

    private const ushort VtLpwstr = 31;

    /// <summary>System.AppUserModel.ID</summary>
    private static readonly PropertyKey AppUserModelIdKey = new(new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), 5);

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct PropertyKey(Guid formatId, uint propertyId)
    {
        public Guid FormatId = formatId;
        public uint PropertyId = propertyId;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PropVariant
    {
        public ushort Type;
        private ushort _reserved1, _reserved2, _reserved3;
        public IntPtr Pointer;
        private IntPtr _extra;
    }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetAt(uint index, out PropertyKey key);
        [PreserveSig] int GetValue(ref PropertyKey key, out PropVariant value);
        [PreserveSig] int SetValue(ref PropertyKey key, ref PropVariant value);
        [PreserveSig] int Commit();
    }
}

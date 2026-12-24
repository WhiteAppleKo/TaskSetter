using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;
using TaskSetter.Logic.Mode;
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

    /// <summary>창이 닫힌 프로그램이 스스로 끝나기를 기다리는 시간. 지나면 트레이에 남은 것으로 본다.</summary>
    private static readonly TimeSpan ExitGrace = TimeSpan.FromSeconds(2);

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

    /// <summary>실행 중이면 true(트레이에만 있어도).</summary>
    public static bool IsRunning(string link)
    {
        var processes = Find(link);
        processes.ForEach(p => p.Dispose());
        return processes.Count > 0;
    }

    /// <summary>실행 중인지 알아낼 수 있는 대상이면 true. 주소(steam://… 등)처럼 프로그램을 가리키지 않으면 false.</summary>
    public static bool CanFind(string link) => IsStoreAppLink(link.Trim()) || ResolveExe(link.Trim()) != null;

    /// <summary>실행 대상이 가리키는 .exe의 전체 경로. Store 앱이거나 알아낼 수 없으면 null.</summary>
    public static string? ExePathOf(string link) =>
        ResolveExe(link.Trim()) is { } exe && Path.IsPathRooted(exe) ? exe : null;

    /// <summary>설치된 앱의 바로가기에 명령(인수)이 붙어 있으면 true. 런처에 무엇을 켤지 알려 주는 경우가 많다.</summary>
    public static bool HasArguments(string link)
    {
        link = link.Trim();
        return InstalledApp.IsAppLink(link) && ResolveAppLink(link) != null
               && AppTargetCache.TryGetValue(AppIdOf(link), out var target) && target.HasArguments;
    }

    /// <summary>이 Windows 사용자가 실행 중인 프로그램의 실행 파일 경로(백그라운드 서비스와 이 앱은 뺀다).</summary>
    public static IReadOnlyList<string> RunningPaths()
    {
        var paths = new List<string>();
        foreach (var (process, path) in UserProcesses())
        {
            paths.Add(path);
            process.Dispose();
        }
        return paths;
    }

    /// <summary>폴더 안에서 실행 중인 프로그램의 창을 앞으로 가져온다(최소화돼 있으면 복원).</summary>
    /// <returns>가져왔으면 true. 실행 중인 것이 없거나 창이 없으면 false.</returns>
    public static bool BringFolderToFront(string folder)
    {
        var processes = InFolder(folder);
        try
        {
            return BringToFront(processes);
        }
        finally
        {
            processes.ForEach(p => p.Dispose());
        }
    }

    /// <summary>폴더 안(하위 포함)의 프로그램을 실행 중인 프로세스. 이 Windows 사용자의 것만 찾는다.</summary>
    private static List<Process> InFolder(string folder)
    {
        var found = new List<Process>();
        foreach (var (process, path) in UserProcesses())
        {
            if (path.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                found.Add(process);
            else
                process.Dispose();
        }
        return found;
    }

    /// <summary>실행 파일에 적힌 프로그램 이름. 없으면 파일 이름.</summary>
    public static string NameOf(string path)
    {
        try
        {
            if (FileVersionInfo.GetVersionInfo(path).FileDescription?.Trim() is { Length: > 0 } name)
                return name;
        }
        catch (IOException)
        {
            // 그사이 지워졌거나 읽을 수 없다.
        }
        return Path.GetFileNameWithoutExtension(path);
    }

    /// <summary>이 Windows 사용자의 프로세스와 실행 파일 경로. 받은 쪽에서 Process를 정리한다.</summary>
    private static IEnumerable<(Process Process, string Path)> UserProcesses()
    {
        using var self = Process.GetCurrentProcess();
        foreach (var process in Process.GetProcesses())
        {
            if (process.SessionId == self.SessionId && process.Id != self.Id && ImagePath(process) is { } path)
                yield return (process, path);
            else
                process.Dispose();
        }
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
    public static bool Activate(IntPtr window)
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

    /// <summary>일반 권한으로 실행 중이면 true. 실행 중이 아니거나 이미 관리자 권한이면 false.</summary>
    /// <param name="folder">폴더로 찾아야 하는 프로그램이면 그 폴더.</param>
    public static bool IsRunningWithoutAdmin(string link, string? folder)
    {
        var processes = folder != null ? InFolder(folder) : Find(link);
        var found = processes.Any(p => !IsElevated(p));
        processes.ForEach(p => p.Dispose());
        return found;
    }

    /// <summary>
    /// 프로그램을 끝낸다. 프로그램을 끄는 코드는 이것 하나다. 창 없이 남은 것(트레이 등)은 강제로 끝낸다.
    /// 함께 끝낼 프로그램은 FindToExit가 정하고, 관리자 권한 프로세스는 Windows 권한 확인 창을 거쳐 끝낸다.
    /// </summary>
    /// <param name="folder">폴더로 찾아야 하는 프로그램이면 그 폴더. 폴더 안(하위 포함)의 프로그램을 모두 끝낸다.</param>
    /// <param name="force">
    /// true면 창이 열려 있어도 바로 강제로 끝낸다(저장하지 않은 내용은 사라진다).
    /// false면 창부터 닫아 보고, 저장 확인 등으로 닫히지 않으면 그대로 둔다.
    /// </param>
    /// <returns>모두 끝났으면 true. 실행 중이 아니거나, 창이 닫히지 않거나, 권한 확인을 거절했거나, 끌 수 없으면 false.</returns>
    public static bool Exit(string link, string? folder, bool force)
    {
        link = link.Trim();
        var (processes, sameProgram) = FindToExit(link, folder);
        if (processes.Count == 0)
            return false;
        if (processes.Any(IsWindowsShell))
        {
            processes.ForEach(p => p.Dispose());
            return false;
        }

        if (!force && RequestClose(link, processes))
        {
            var deadline = DateTime.UtcNow + CloseTimeout;
            while (HasOpenWindow(link, processes))
            {
                if (DateTime.UtcNow > deadline)
                {
                    processes.ForEach(p => p.Dispose());
                    return false;
                }
                Thread.Sleep(50);
            }

            // 창을 닫은 뒤 설정을 저장하고 스스로 끝날 시간을 준다.
            deadline = DateTime.UtcNow + ExitGrace;
            while (processes.Any(p => IsAlive(p.Id)) && DateTime.UtcNow < deadline)
                Thread.Sleep(50);
        }

        var alive = processes.Where(p => IsAlive(p.Id)).ToList();
        processes.Except(alive).ToList().ForEach(p => p.Dispose());
        if (alive.Count == 0)
            return true;
        if (force || sameProgram)
            return Kill(alive);

        // 파일 이름만 같은 다른 프로그램일 수 있으므로, 유저가 직접 고른 것이 아니면 강제로 끝내지 않는다.
        alive.ForEach(p => p.Dispose());
        return false;
    }

    /// <summary>
    /// 끝낼 프로세스. 다른 Windows 사용자가 켠 것은 뺀다.
    /// 이 프로그램이 켠 같은 설치 폴더의 프로그램도 넣는다. 남아 있으면 예전 권한으로 계속 돌기 때문이다.
    /// </summary>
    /// <returns>SameProgram은 등록한 실행 파일과 경로까지 같으면 true, 파일 이름만 같으면 false.</returns>
    private static (List<Process> Processes, bool SameProgram) FindToExit(string link, string? folder)
    {
        if (folder != null)
            return (InFolder(folder), true);

        using var self = Process.GetCurrentProcess();
        var found = Find(link);
        foreach (var other in found.Where(p => p.SessionId != self.SessionId).ToList())
        {
            found.Remove(other);
            other.Dispose();
        }

        var sameProgram = ExePathOf(link) is not { } exe
                          || found.All(p => string.Equals(ImagePath(p), exe, StringComparison.OrdinalIgnoreCase));
        if (sameProgram)
            found.AddRange(HelpersOf(found));
        return (found, sameProgram);
    }

    /// <summary>열린 창마다 닫기를 요청한다.</summary>
    /// <returns>열린 창이 하나라도 있었으면 true.</returns>
    private static bool RequestClose(string link, List<Process> processes)
    {
        var windows = processes.Select(p => p.MainWindowHandle).ToList();
        if (IsStoreAppLink(link))
            windows.Add(FindAppFrameWindow(AppIdOf(link)));
        windows.RemoveAll(w => w == IntPtr.Zero);

        windows.ForEach(w => PostMessage(w, WmClose, IntPtr.Zero, IntPtr.Zero));
        return windows.Count > 0;
    }

    private static bool HasOpenWindow(string link, List<Process> processes)
    {
        processes.ForEach(p => p.Refresh()); // 창 핸들은 처음 읽은 값이 남아 있다.
        return processes.Any(p => p.MainWindowHandle != IntPtr.Zero)
               || (IsStoreAppLink(link) && FindAppFrameWindow(AppIdOf(link)) != IntPtr.Zero);
    }

    /// <summary>
    /// 이 프로그램이 켠(그 아래까지) 프로세스 중 같은 설치 폴더의 것. 실행 파일이 하위 폴더에 있는 경우가 있어
    /// 한 단계 위 폴더까지 본다. 다른 곳에 설치된 프로그램은 이 프로그램이 켰어도 넣지 않는다.
    /// </summary>
    private static List<Process> HelpersOf(List<Process> processes)
    {
        var folders = processes
            .Select(ImagePath)
            .Select(Path.GetDirectoryName)
            .SelectMany(folder => new[] { folder, Path.GetDirectoryName(folder) })
            .Where(folder => folder != null && ProgramFolder.IsUsable(folder))
            .Select(folder => folder!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var family = processes.Select(p => p.Id).ToHashSet();
        var helpers = new List<Process>();
        if (folders.Count == 0)
            return helpers;

        var parents = ParentIds();
        var queue = new Queue<Process>(processes);
        while (queue.TryDequeue(out var parent))
        {
            foreach (var id in parents.Where(p => p.Value == parent.Id).Select(p => p.Key))
            {
                if (family.Contains(id) || ProcessById(id) is not { } child)
                    continue;

                // 부모가 끝난 뒤 같은 번호를 다른 프로세스가 받았을 수 있어, 부모보다 나중에 켜진 것만 자식으로 본다.
                if (child.SessionId == parent.SessionId && StartedAfter(child, parent)
                    && ImagePath(child) is { } path && folders.Any(folder => ProgramFolder.Contains(folder, path)))
                {
                    family.Add(id);
                    helpers.Add(child);
                    queue.Enqueue(child);
                }
                else
                {
                    child.Dispose();
                }
            }
        }
        return helpers;
    }

    private static Process? ProcessById(int id)
    {
        try
        {
            return Process.GetProcessById(id);
        }
        catch (ArgumentException)
        {
            return null; // 그사이 끝났다.
        }
    }

    private static bool StartedAfter(Process child, Process parent)
    {
        try
        {
            return child.StartTime >= parent.StartTime;
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException)
        {
            return false;
        }
    }

    /// <summary>프로세스 번호마다 그것을 켠 프로세스의 번호.</summary>
    private static Dictionary<int, int> ParentIds()
    {
        var parents = new Dictionary<int, int>();
        var snapshot = CreateToolhelp32Snapshot(SnapProcess, 0);
        if (snapshot == new IntPtr(-1))
            return parents;

        try
        {
            var entry = new ProcessEntry { Size = (uint)Marshal.SizeOf<ProcessEntry>() };
            for (var found = Process32First(snapshot, ref entry); found; found = Process32Next(snapshot, ref entry))
                parents[(int)entry.ProcessId] = (int)entry.ParentProcessId;
            return parents;
        }
        finally
        {
            CloseHandle(snapshot);
        }
    }

    /// <summary>끝낼 프로그램에 보이는 창이 있으면 true. 트레이에만 있으면 false.</summary>
    /// <param name="folder">폴더로 찾아야 하는 프로그램이면 그 폴더.</param>
    public static bool HasWindow(string link, string? folder)
    {
        link = link.Trim();
        var (processes, _) = FindToExit(link, folder);
        var hasWindow = HasOpenWindow(link, processes);
        processes.ForEach(p => p.Dispose());
        return hasWindow;
    }

    private static bool IsStoreAppLink(string link) => InstalledApp.IsAppLink(link) && AppIdOf(link).Contains('!');

    /// <summary>
    /// 지금 실행 중인 프로그램. 같은 프로그램의 프로세스는 하나로 묶는다.
    /// 다른 사용자의 것, 이 앱, 바탕 화면, 창 없이 도는 Windows 구성 요소는 뺀다.
    /// Link는 Store 앱이면 앱 링크(업데이트하면 파일 경로가 바뀌므로), 아니면 실행 파일 경로다.
    /// </summary>
    public static List<(string Link, string Path, bool HasWindow)> ListRunning()
    {
        using var self = Process.GetCurrentProcess();
        var windowsFolder = Environment.GetFolderPath(Environment.SpecialFolder.Windows) + Path.DirectorySeparatorChar;
        var found = new Dictionary<string, (string Path, bool HasWindow)>(StringComparer.OrdinalIgnoreCase);

        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                if (process.SessionId != self.SessionId || process.Id == self.Id || IsWindowsShell(process)
                    || ImagePath(process) is not { } path)
                    continue;

                var appId = AppIdOfProcess(process);
                var isStoreApp = appId?.Contains('!') == true;
                var hasWindow = IsProgramWindow(process.MainWindowHandle)
                                || (isStoreApp && FindAppFrameWindow(appId!) is var frame && IsProgramWindow(frame, true));
                if (!hasWindow && path.StartsWith(windowsFolder, StringComparison.OrdinalIgnoreCase))
                    continue;

                var link = isStoreApp ? InstalledApp.LinkOf(appId!) : path;
                found[link] = found.TryGetValue(link, out var other)
                    ? (other.Path, other.HasWindow || hasWindow)
                    : (path, hasWindow);
            }
        }
        return found.Select(p => (p.Key, p.Value.Path, p.Value.HasWindow)).ToList();
    }

    /// <summary>
    /// 유저에게 실제로 보이는 창인지. Windows가 가려 둔 창은 아니고,
    /// Store 앱의 창틀(ApplicationFrameWindow)은 그 앱의 창으로 셀 때만(allowFrame) 센다.
    /// </summary>
    private static bool IsProgramWindow(IntPtr window, bool allowFrame = false)
    {
        if (window == IntPtr.Zero
            || (DwmGetWindowAttribute(window, DwmaCloaked, out var cloaked, sizeof(int)) == 0 && cloaked != 0))
            return false;

        var className = new StringBuilder(64);
        return allowFrame || GetClassName(window, className, className.Capacity) == 0
                          || className.ToString() != FrameWindowClass;
    }

    /// <summary>프로세스를 강제로 끝낸다. Exit만 부른다.</summary>
    private static bool Kill(List<Process> processes)
    {
        try
        {
            if (processes.Count == 0 || processes.Any(IsWindowsShell))
                return false;

            var denied = new List<int>();
            foreach (var process in processes)
            {
                try
                {
                    process.Kill();
                }
                catch (Win32Exception)
                {
                    denied.Add(process.Id);
                }
                catch (InvalidOperationException)
                {
                    // 그사이 스스로 끝났다.
                }
            }

            // 하나가 끝나면 나머지가 따라 끝나는 프로그램이 많다. 그래도 남은 것만 관리자 권한으로 끝낸다.
            if (denied.Count > 0 && !KillAsAdmin(denied))
                return false;

            var deadline = DateTime.UtcNow + CloseTimeout;
            while (processes.Any(p => IsAlive(p.Id)))
            {
                if (DateTime.UtcNow > deadline)
                    return false;
                Thread.Sleep(50);
            }
            return true;
        }
        finally
        {
            processes.ForEach(p => p.Dispose());
        }
    }

    /// <summary>Windows의 바탕 화면과 작업 표시줄을 띄우고 있는 프로세스인지. 끄면 화면이 망가지므로 끄지 않는다.</summary>
    private static bool IsWindowsShell(Process process) =>
        GetWindowThreadProcessId(GetShellWindow(), out var shellId) != 0 && shellId == process.Id;

    private static bool KillAsAdmin(IEnumerable<int> processIds)
    {
        try
        {
            using var taskkill = Process.Start(new ProcessStartInfo(
                Path.Combine(Environment.SystemDirectory, "taskkill.exe"),
                "/F " + string.Join(" ", processIds.Select(id => $"/PID {id}")))
            {
                UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden,
            });
            taskkill?.WaitForExit(CloseTimeout);
            return true;
        }
        catch (Win32Exception)
        {
            return false; // 권한 확인 창에서 거절했다.
        }
    }

    private static bool IsAlive(int processId)
    {
        try
        {
            // 관리자 권한 프로세스는 종료됐는지 직접 물을 수 없어, 목록에 아직 있는지로 확인한다.
            using var process = Process.GetProcessById(processId);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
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

    /// <summary>설치된 앱 링크마다 알아낸 실행 파일(없으면 null)과 명령(인수)이 붙어 있는지. 셸에 묻는 일은 느려서 한 번만 한다.</summary>
    private static readonly ConcurrentDictionary<string, (string? Exe, bool HasArguments)> AppTargetCache =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 일반 프로그램의 앱 ID는 실행 파일 경로("{알려진 폴더 GUID}\폴더\app.exe" 형식일 수 있다)이거나,
    /// "Chrome" 같은 이름이다. 이름이면 셸에 실행 파일 경로를 묻는다. Store 앱 ID(이름!App)는 null.
    /// </summary>
    private static string? ResolveAppLink(string link)
    {
        var appId = AppIdOf(link);
        if (!appId.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            return appId.Contains('!') ? null : AppTargetCache.GetOrAdd(appId, ShellTargetOf).Exe;
        }

        if (appId.StartsWith('{') && appId.IndexOf('}') is > 0 and var end
            && Guid.TryParse(appId[..(end + 1)], out var folderId)
            && SHGetKnownFolderPath(folderId, 0, IntPtr.Zero, out var folder) == 0)
            return Path.Combine(folder, appId[(end + 1)..].TrimStart('\\'));

        return Path.IsPathRooted(appId) ? appId : null;
    }

    /// <summary>설치된 앱 목록(shell:AppsFolder) 항목이 가리키는 .exe(모르면 null)와 명령(인수)이 붙어 있는지.</summary>
    private static (string? Exe, bool HasArguments) ShellTargetOf(string appId)
    {
        if (Type.GetTypeFromProgID("Shell.Application") is not { } shellType)
            return (null, false);

        object? shell = null;
        try
        {
            shell = Activator.CreateInstance(shellType);
            dynamic folder = ((dynamic)shell!).NameSpace("shell:AppsFolder");
            dynamic? item = folder?.ParseName(appId);
            string? target = item?.ExtendedProperty("System.Link.TargetParsingPath") as string;
            string? arguments = item?.ExtendedProperty("System.Link.Arguments") as string;
            return target != null && target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                ? (target, !string.IsNullOrWhiteSpace(arguments))
                : (null, false);
        }
        catch (Exception e) when (e is COMException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
        {
            return (null, false);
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
                && className.ToString() == FrameWindowClass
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
    private const int DwmaCloaked = 14;
    private const int WmClose = 0x0010;
    private const uint SnapProcess = 0x0002;

    /// <summary>Windows가 Store 앱에 씌우는 창틀의 창 종류.</summary>
    private const string FrameWindowClass = "ApplicationFrameWindow";

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr window, int attribute, out int value, int size);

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

    [DllImport("kernel32.dll")]
    private static extern IntPtr CreateToolhelp32Snapshot(uint flags, uint processId);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "Process32FirstW")]
    private static extern bool Process32First(IntPtr snapshot, ref ProcessEntry entry);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "Process32NextW")]
    private static extern bool Process32Next(IntPtr snapshot, ref ProcessEntry entry);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ProcessEntry
    {
        public uint Size;
        private uint _usage;
        public uint ProcessId;
        private IntPtr _heapId;
        private uint _moduleId;
        private uint _threads;
        public uint ParentProcessId;
        private int _priority;
        private uint _flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] private string _exeFile;
    }

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr window);

    [DllImport("user32.dll")]
    private static extern IntPtr GetShellWindow();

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

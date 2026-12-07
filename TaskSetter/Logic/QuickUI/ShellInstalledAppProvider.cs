using System.Runtime.InteropServices;

namespace TaskSetter.Logic.QuickUI;

/// <summary>
/// Windows 시작 메뉴의 "모든 앱"(shell:AppsFolder)에서 설치된 앱 목록을 읽는다.
/// 일반 프로그램과 Microsoft Store 앱이 모두 들어 있다.
/// UI 스레드(STA)에서 호출해야 한다.
/// </summary>
public class ShellInstalledAppProvider : IInstalledAppProvider
{
    private IReadOnlyList<InstalledApp>? _cache;

    public IReadOnlyList<InstalledApp> GetInstalledApps(bool refresh = false)
    {
        if (_cache == null || refresh)
            _cache = ReadAppsFolder();
        return _cache;
    }

    private static IReadOnlyList<InstalledApp> ReadAppsFolder()
    {
        var shellType = Type.GetTypeFromProgID("Shell.Application");
        if (shellType == null)
            return Array.Empty<InstalledApp>();

        dynamic? shell = null;
        try
        {
            shell = Activator.CreateInstance(shellType);
            var folder = shell?.NameSpace("shell:AppsFolder");
            if (folder == null)
                return Array.Empty<InstalledApp>();

            var apps = new List<InstalledApp>();
            foreach (var item in folder.Items())
            {
                string name = item.Name ?? "";
                string appId = item.Path ?? "";
                if (name.Length > 0 && appId.Length > 0)
                    apps.Add(new InstalledApp(name, appId));
            }

            return apps
                .DistinctBy(app => app.AppId, StringComparer.OrdinalIgnoreCase)
                .OrderBy(app => app.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }
        catch (COMException)
        {
            return Array.Empty<InstalledApp>();
        }
        finally
        {
            if (shell != null)
                Marshal.FinalReleaseComObject(shell);
        }
    }
}

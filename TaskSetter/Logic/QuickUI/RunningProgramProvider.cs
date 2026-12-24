using TaskSetter.Data.Definitions;
using TaskSetter.Logic.Macro;

namespace TaskSetter.Logic.QuickUI;

/// <summary>IRunningProgramProvider 구현. UI 스레드(STA)에서 호출해야 한다.</summary>
public class RunningProgramProvider : IRunningProgramProvider
{
    private readonly IInstalledAppProvider _installedApps;

    /// <param name="installedApps">Store 앱의 이름을 찾을 때 쓴다.</param>
    public RunningProgramProvider(IInstalledAppProvider installedApps)
    {
        _installedApps = installedApps;
    }

    public IReadOnlyList<(ProgramData Program, bool HasWindow)> GetRunningPrograms()
    {
        var appNames = _installedApps.GetInstalledApps()
            .ToDictionary(a => a.LaunchLink, a => a.Name, StringComparer.OrdinalIgnoreCase);

        return RunningProgram.ListRunning()
            .Select(p => (Program: new ProgramData(appNames.GetValueOrDefault(p.Link) ?? RunningProgram.NameOf(p.Path), p.Link), p.HasWindow))
            .OrderByDescending(p => p.HasWindow)
            .ThenBy(p => p.Program.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }
}

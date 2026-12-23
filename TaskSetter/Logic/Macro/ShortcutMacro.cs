using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using TaskSetter.Data.Definitions;
using TaskSetter.Logic.QuickUI;

namespace TaskSetter.Logic.Macro;

/// <summary>
/// 가장 단순한 매크로: 슬롯의 ShortcutLink(파일·폴더·프로그램·URL)를 연다.
/// </summary>
public static class ShortcutMacro
{
    /// <summary>Windows가 "관리자 권한으로 실행"을 지원하는 파일 형식.</summary>
    private static readonly string[] AdminExtensions = [".exe", ".bat", ".cmd", ".msc", ".cpl", ".lnk"];

    /// <summary>관리자 권한으로 실행할 수 있는 대상인지. 프로그램만 되고 문서·폴더·URL은 안 된다.</summary>
    public static bool CanRunAsAdmin(string link)
    {
        link = link.Trim();
        if (InstalledApp.IsAppLink(link))
            return true;
        if (link.Length == 0 || link.Contains("://"))
            return false;

        // "notepad"처럼 확장자 없이 이름만 적은 프로그램도 허용한다.
        var extension = Path.GetExtension(link);
        return extension.Length == 0
            ? link.IndexOfAny(['\\', '/', ':']) < 0
            : AdminExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// 슬롯을 실행한다. 관리자 권한 슬롯은 그 프로그램이 이미 켜져 있으면 WhenRunning에 따라
    /// 앞으로 가져오거나, 새로 실행하거나, 닫고 관리자 권한으로 다시 실행한다.
    /// </summary>
    /// <returns>
    /// 실행(또는 앞으로 가져오기)에 성공하면 true. 경로가 비었거나 열 수 없거나, 권한 확인 창(UAC)에서 거절하거나,
    /// 다시 실행하려는 프로그램이 닫히지 않으면 false.
    /// </returns>
    public static bool Execute(QuickSlotData slot)
    {
        if (string.IsNullOrWhiteSpace(slot.ShortcutLink))
            return false;

        if (slot.RunAsAdmin && slot.WhenRunning != E_RunningAction.RunNew && CanRunAsAdmin(slot.ShortcutLink))
        {
            var running = RunningProgram.Find(slot.ShortcutLink);
            try
            {
                if (running.Count > 0)
                {
                    if (slot.WhenRunning == E_RunningAction.Restart && running.Any(p => !RunningProgram.IsElevated(p)))
                    {
                        // 켜져 있는 프로그램의 권한은 올릴 수 없으므로 닫고 새로 실행한다. 닫히지 않으면 실행하지 않는다.
                        if (!RunningProgram.Close(running))
                            return false;
                    }
                    else if (RunningProgram.BringToFront(running))
                    {
                        return true;
                    }
                    // 창이 없으면(트레이에만 있는 등) 새로 실행해서 프로그램이 직접 창을 띄우게 한다.
                }
            }
            finally
            {
                running.ForEach(p => p.Dispose());
            }
        }

        try
        {
            Process.Start(CreateStartInfo(slot));
            return true;
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException)
        {
            return false;
        }
    }

    /// <summary>슬롯을 어떻게 실행할지 정한다(실행은 하지 않는다).</summary>
    public static ProcessStartInfo CreateStartInfo(QuickSlotData slot)
    {
        // runas: 탐색기의 "관리자 권한으로 실행"과 같다. 설치된 앱도 탐색기를 거치면 권한이 전달되지 않아 직접 연다.
        if (slot.RunAsAdmin && CanRunAsAdmin(slot.ShortcutLink))
            return new ProcessStartInfo(slot.ShortcutLink) { UseShellExecute = true, Verb = "runas" };

        return InstalledApp.IsAppLink(slot.ShortcutLink)
            // 설치된 앱(shell:AppsFolder\…)은 탐색기에 넘겨야 Store 앱까지 확실히 열린다.
            ? new ProcessStartInfo("explorer.exe", slot.ShortcutLink)
            // UseShellExecute = true: 탐색기에서 더블클릭한 것처럼 연결된 프로그램으로 연다.
            : new ProcessStartInfo(slot.ShortcutLink) { UseShellExecute = true };
    }
}

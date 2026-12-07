using System.ComponentModel;
using System.Diagnostics;
using TaskSetter.Data.Definitions;
using TaskSetter.Logic.QuickUI;

namespace TaskSetter.Logic.Macro;

/// <summary>
/// 가장 단순한 매크로: 슬롯의 ShortcutLink(파일·폴더·프로그램·URL)를 연다.
/// </summary>
public static class ShortcutMacro
{
    /// <returns>실행에 성공하면 true, 경로가 비었거나 열 수 없으면 false.</returns>
    public static bool Execute(QuickSlotData slot)
    {
        if (string.IsNullOrWhiteSpace(slot.ShortcutLink))
            return false;

        try
        {
            var startInfo = InstalledApp.IsAppLink(slot.ShortcutLink)
                // 설치된 앱(shell:AppsFolder\…)은 탐색기에 넘겨야 Store 앱까지 확실히 열린다.
                ? new ProcessStartInfo("explorer.exe", slot.ShortcutLink)
                // UseShellExecute = true: 탐색기에서 더블클릭한 것처럼 연결된 프로그램으로 연다.
                : new ProcessStartInfo(slot.ShortcutLink) { UseShellExecute = true };
            Process.Start(startInfo);
            return true;
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException)
        {
            return false;
        }
    }
}

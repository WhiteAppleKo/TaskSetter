using System.IO;
using System.Security;
using Microsoft.Win32;

namespace TaskSetter.Logic.Startup;

/// <summary>
/// IStartupRegistration 구현. 현재 사용자의 Run 키에 "TaskSetter" 값을 쓴다:
/// <code>HKCU\Software\Microsoft\Windows\CurrentVersion\Run  TaskSetter = "C:\…\TaskSetter.exe" --startup</code>
/// 작업 관리자의 "시작 앱"에서 끄면 Windows가 StartupApproved\Run에 꺼짐 표시를 남기므로, 그것도 확인하고 켤 때 지운다.
/// </summary>
public class StartupRegistration : IStartupRegistration
{
    /// <summary>시작 프로그램으로 켜질 때 붙는 실행 인자.</summary>
    public const string StartupArgument = "--startup";

    private const string ValueName = "TaskSetter";
    private const string DefaultRunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string DefaultApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

    private readonly string _runKey;
    private readonly string _approvedKey;
    private readonly string _exePath;

    public StartupRegistration()
        : this(DefaultRunKey, DefaultApprovedKey, Environment.ProcessPath ?? "")
    {
    }

    /// <param name="runKey">HKCU 아래 Run 키 경로(테스트할 때 다른 키를 쓴다).</param>
    /// <param name="approvedKey">HKCU 아래 StartupApproved\Run 키 경로.</param>
    /// <param name="exePath">등록할 실행 파일 경로.</param>
    public StartupRegistration(string runKey, string approvedKey, string exePath)
    {
        _runKey = runKey;
        _approvedKey = approvedKey;
        _exePath = exePath;
    }

    /// <summary>Run 키에 쓰는 명령.</summary>
    public string Command => $"\"{_exePath}\" {StartupArgument}";

    public bool IsEnabled
    {
        get
        {
            try
            {
                using var run = Registry.CurrentUser.OpenSubKey(_runKey);
                if (run?.GetValue(ValueName) is not string command || !PointsToThisExe(command))
                    return false;

                using var approved = Registry.CurrentUser.OpenSubKey(_approvedKey);
                // 첫 바이트가 홀수(03 등)면 작업 관리자에서 꺼 둔 것이다. 값이 없으면 켜져 있다.
                return approved?.GetValue(ValueName) is not byte[] { Length: > 0 } state || (state[0] & 1) == 0;
            }
            catch (Exception e) when (e is SecurityException or UnauthorizedAccessException or IOException)
            {
                return false;
            }
        }
    }

    public bool SetEnabled(bool enabled)
    {
        if (enabled && string.IsNullOrEmpty(_exePath))
            return false;

        try
        {
            using (var run = Registry.CurrentUser.CreateSubKey(_runKey))
            {
                if (enabled)
                    run.SetValue(ValueName, Command, RegistryValueKind.String);
                else
                    run.DeleteValue(ValueName, throwOnMissingValue: false);
            }

            // 켜고 끈 상태는 Run 값 하나로만 정한다. 작업 관리자의 꺼짐 표시는 지운다.
            using (var approved = Registry.CurrentUser.OpenSubKey(_approvedKey, writable: true))
                approved?.DeleteValue(ValueName, throwOnMissingValue: false);

            return IsEnabled == enabled;
        }
        catch (Exception e) when (e is SecurityException or UnauthorizedAccessException or IOException)
        {
            return false;
        }
    }

    /// <summary>등록된 명령이 이 실행 파일을 가리키는지(따옴표·인자 무시, 대소문자 무시).</summary>
    private bool PointsToThisExe(string command)
    {
        command = command.Trim();
        var path = command.StartsWith('"')
            ? command[1..Math.Max(1, command.IndexOf('"', 1))]
            : command.Split(' ')[0];
        try
        {
            return string.Equals(Path.GetFullPath(path), Path.GetFullPath(_exePath), StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false; // 경로가 잘못 적혀 있다.
        }
    }
}

using System.ComponentModel;
using System.Diagnostics;

namespace TaskSetter.Logic.Storage;

/// <inheritdoc />
public class InstallFolder : IInstallFolder
{
    public string FolderPath => AppContext.BaseDirectory;

    public bool Open()
    {
        try
        {
            Process.Start(new ProcessStartInfo(FolderPath) { UseShellExecute = true })?.Dispose();
            return true;
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException)
        {
            return false;
        }
    }
}

using System.Windows;
using System.Windows.Input;

namespace TaskSetter;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        RegisterCaptionCommands();
    }

    /// <summary>
    /// FUI 창은 기본 제목 표시줄을 없애고 직접 그리므로, 최소화·최대화·닫기 버튼 명령을 모든 창에 연결한다.
    /// </summary>
    private static void RegisterCaptionCommands()
    {
        Register(SystemCommands.CloseWindowCommand, SystemCommands.CloseWindow);
        Register(SystemCommands.MinimizeWindowCommand, SystemCommands.MinimizeWindow);
        Register(SystemCommands.MaximizeWindowCommand, SystemCommands.MaximizeWindow);
        Register(SystemCommands.RestoreWindowCommand, SystemCommands.RestoreWindow);
    }

    private static void Register(RoutedCommand command, Action<Window> action)
    {
        CommandManager.RegisterClassCommandBinding(typeof(Window),
            new CommandBinding(command, (sender, _) => action((Window)sender)));
    }
}

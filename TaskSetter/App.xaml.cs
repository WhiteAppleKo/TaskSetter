using System.Windows;
using System.Windows.Input;
using TaskSetter.Logic.Startup;
using TaskSetter.Visual.Views;

namespace TaskSetter;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    /// <summary>
    /// 앱이 켜져 있는 동안 잡고 있는 표시. 설치 프로그램(installer/TaskSetter.iss의 AppMutex)이 이것을 보고
    /// 실행 중이면 먼저 종료하라고 안내한다. 앱의 중복 실행은 막지 않는다.
    /// </summary>
    private Mutex? _runningMutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _runningMutex = new Mutex(false, "TaskSetter_Running");
        RegisterCaptionCommands();

        // Windows 시작 프로그램으로 켜졌으면 설정 창 없이 트레이에만 띄운다. 직접 실행하면 설정 창을 띄운다.
        // 앱은 트레이 메뉴의 "종료"로만 끝난다(ShutdownMode=OnExplicitShutdown).
        var settings = new QuickSlotSettingsWindow();
        MainWindow = settings;
        if (e.Args.Contains(StartupRegistration.StartupArgument, StringComparer.OrdinalIgnoreCase))
            settings.StartInTray();
        else
            settings.Show();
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

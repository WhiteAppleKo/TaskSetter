using System.Windows;
using TaskSetter.Data.Definitions;
using TaskSetter.Logic.Mode;
using TaskSetter.Logic.QuickUI;

namespace TaskSetter.Visual.Views;

/// <summary>
/// 금지 프로그램 경고 창. 창을 닫아 달라는 문구와 실행 중인 금지 프로그램 목록만 보여 준다(프로그램을 닫지는 않는다).
/// 항상 위에 뜬다. 떠 있는 동안 목록이 바뀌면 갱신하고, 모두 닫히면 스스로 닫힌다.
/// 목록의 프로그램을 누르면 그 창을 앞으로 가져온다(IBlockedProgramWatcher.BringToFront).
/// </summary>
public partial class BlockedWarningWindow : Window
{
    private readonly IBlockedProgramWatcher _watcher;

    private BlockedWarningWindow(IBlockedProgramWatcher watcher)
    {
        InitializeComponent();
        _watcher = watcher;
    }

    /// <summary>금지 프로그램 감시를 받아 경고 창을 띄우고 갱신한다. 경고 창은 하나만 뜬다.</summary>
    public static void Attach(IBlockedProgramWatcher watcher)
    {
        BlockedWarningWindow? window = null;

        watcher.WarningRaised += warning =>
        {
            window ??= Create(watcher, () => window = null);
            window.Fill(warning, watcher.Warning.RepeatMinutes);
            window.ShowOnTop();
        };

        watcher.RunningChanged += warning =>
        {
            if (window == null)
                return;
            if (warning.Running.Count == 0)
                window.Close();
            else
                window.Fill(warning, watcher.Warning.RepeatMinutes);
        };
    }

    private static BlockedWarningWindow Create(IBlockedProgramWatcher watcher, Action onClosed)
    {
        var window = new BlockedWarningWindow(watcher);
        window.Closed += (_, _) => onClosed();
        return window;
    }

    private void Fill(BlockedWarning warning, int repeatMinutes)
    {
        MessageText.Text = $"'{warning.Mode.Name}' 모드에서 실행이 금지된 프로그램입니다. 아래 프로그램의 창을 닫아 주세요.";
        ProgramList.ItemsSource = warning.Running
            .Select(p => new { p.Name, Icon = ShellIconReader.Read(p.AppLink), Program = p })
            .ToList();
        RepeatText.Text = $"닫지 않으면 {repeatMinutes}분마다 다시 알립니다.";
        ResultText.Visibility = Visibility.Collapsed;
    }

    private void ShowOnTop()
    {
        if (!IsVisible)
            Show();
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;

        // 다른 프로그램을 쓰는 중이어도 맨 앞에 보이도록 한다.
        Topmost = false;
        Topmost = true;
        Activate();
    }

    private void OnOk(object sender, RoutedEventArgs e) => Close();

    private void OnProgramClick(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not ProgramData program)
            return;

        // 경고 창이 항상 위에 있으면 가져온 창을 가리므로, 다음 경고 때까지 항상 위를 끈다.
        Topmost = false;
        var brought = _watcher.BringToFront(program);
        ResultText.Visibility = brought ? Visibility.Collapsed : Visibility.Visible;
        ResultText.Text = brought ? "" : $"'{program.Name}' 창을 찾지 못했습니다. 트레이(작업 표시줄 알림 영역)에만 떠 있을 수 있습니다.";
        if (!brought)
            Topmost = true;
    }
}

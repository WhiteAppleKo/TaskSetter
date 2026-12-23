using System.Windows;
using System.Windows.Threading;
using TaskSetter.Data.Definitions;
using TaskSetter.Logic.Mode;
using TaskSetter.Logic.QuickUI;

namespace TaskSetter.Visual.Views;

/// <summary>
/// 종료 프로그램 알림 창. 모드를 나갈 때 그 모드의 종료 프로그램 중 실행 중인 것을 보여 준다(직접 닫지는 않는다).
/// 금지 프로그램 경고보다 약한 알림이라 다시 알리지 않는다. 2초마다 목록을 갱신하고, 모두 닫히면 스스로 닫힌다.
/// 이 창이 닫힐 때까지 기다린 뒤에 다음 모드로 바꾼다(종료와 실행이 겹치지 않도록).
/// </summary>
public partial class EndProgramWindow : Window
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(2);

    private readonly IProgramChecker _checker;
    private readonly ModeData _from;
    private readonly DispatcherTimer _timer = new() { Interval = RefreshInterval };

    private EndProgramWindow(IProgramChecker checker, ModeData from, ModeData to, IReadOnlyList<ProgramData> running)
    {
        InitializeComponent();
        _checker = checker;
        _from = from;

        MessageText.Text = $"'{from.Name}' 모드를 끝냅니다. 이 모드에서 쓰던 아래 프로그램의 창을 닫아 주세요.";
        NextText.Text = $"프로그램을 모두 닫으면 '{to.Name}' 모드로 바꿉니다. '그냥 전환'은 켜 둔 채로 바꿉니다.";
        Fill(running);

        _timer.Tick += (_, _) => Refresh();
        Loaded += (_, _) => _timer.Start();
        Closed += (_, _) => _timer.Stop();
    }

    /// <summary>
    /// 이전 모드의 종료 프로그램 중 실행 중인 것이 있으면 알림 창을 띄우고, 닫힐 때까지 기다린다.
    /// 실행 중인 것이 없으면 바로 돌아온다.
    /// </summary>
    public static void ShowAndWait(Window owner, IProgramChecker checker, ModeData from, ModeData to)
    {
        var running = checker.FindRunning(from.EndPrograms);
        if (running.Count == 0)
            return;

        new EndProgramWindow(checker, from, to, running) { Owner = owner }.ShowDialog();
    }

    private void Refresh()
    {
        var running = _checker.FindRunning(_from.EndPrograms);
        if (running.Count == 0)
            Close();
        else
            Fill(running);
    }

    private void Fill(IReadOnlyList<ProgramData> running)
    {
        var current = (ProgramList.ItemsSource as IEnumerable<ProgramRow>)?.Select(r => r.Program) ?? [];
        if (current.SequenceEqual(running))
            return;

        ProgramList.ItemsSource = running
            .Select(p => new ProgramRow(p.Name, ShellIconReader.Read(p.AppLink), p))
            .ToList();
    }

    private record ProgramRow(string Name, System.Windows.Media.ImageSource? Icon, ProgramData Program);

    private void OnContinue(object sender, RoutedEventArgs e) => Close();

    private void OnProgramClick(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not ProgramData program)
            return;

        // 항상 위에 있으면 가져온 창을 가리므로 항상 위를 끈다.
        Topmost = false;
        var brought = _checker.BringToFront(program);
        ResultText.Visibility = brought ? Visibility.Collapsed : Visibility.Visible;
        ResultText.Text = brought ? "" : $"'{program.Name}' 창을 찾지 못했습니다. 트레이(작업 표시줄 알림 영역)에만 떠 있을 수 있습니다.";
        if (!brought)
            Topmost = true;
    }
}

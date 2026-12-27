using System.Windows;
using System.Windows.Threading;
using TaskSetter.Data.Definitions;
using TaskSetter.Logic.Mode;
using TaskSetter.Logic.QuickUI;

namespace TaskSetter.Visual.Views;

/// <summary>
/// 종료 프로그램 알림 창. 모드를 나갈 때 그 모드의 종료 프로그램 중 실행 중인 것을 보여 준다.
/// 스스로 끄지는 않고, 유저가 "완전히 종료"를 누른 프로그램만 끈다(X를 눌러도 트레이에 남는 프로그램용).
/// 금지 프로그램 경고보다 약한 알림이라 다시 알리지 않는다. 2초마다 목록을 갱신하고, 모두 닫히면 스스로 닫힌다.
/// 이 창이 닫힐 때까지 기다린 뒤에 다음 모드로 바꾼다(종료와 실행이 겹치지 않도록).
/// </summary>
public partial class EndProgramWindow : Window
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(2);

    /// <summary>끄기 전에 물을 때 보여 줄 프로그램 이름의 최대 개수.</summary>
    private const int MaxNames = 5;

    private readonly IProgramChecker _checker;
    private readonly ModeData _from;
    private readonly DispatcherTimer _timer = new() { Interval = RefreshInterval };

    private EndProgramWindow(IProgramChecker checker, ModeData from, ModeData to, IReadOnlyList<ProgramData> running)
    {
        InitializeComponent();
        _checker = checker;
        _from = from;

        MessageText.Text = $"'{from.Name}' 모드를 끝냅니다. 이 모드에서 쓰던 아래 프로그램을 닫아 주세요.";
        NextText.Text = $"모두 닫으면 '{to.Name}' 모드로 바꿉니다. 창을 닫아도 트레이에 남는 프로그램은 '완전히 종료'를 누르세요. '그냥 전환'은 켜 둔 채로 바꿉니다.";
        Fill(running);

        _timer.Tick += (_, _) => Refresh();
        Loaded += (_, _) => _timer.Start();
        Closed += (_, _) => _timer.Stop();
    }

    /// <summary>
    /// 이전 모드의 종료 프로그램 중 실행 중인 것이 있으면 알림 창을 띄우고, 닫힐 때까지 기다린다.
    /// 실행 중인 것이 없으면 바로 돌아온다.
    /// </summary>
    public static void ShowAndWait(Window? owner, IProgramChecker checker, ModeData from, ModeData to)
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
        ShowResult(brought ? "" : $"'{program.Name}' 창을 찾지 못했습니다. 트레이에만 떠 있으면 '완전히 종료'로 끌 수 있습니다.");
        if (!brought)
            Topmost = true;
    }

    private void ShowResult(string text)
    {
        ResultText.Text = text;
        ResultText.Visibility = text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>끄기 전에 물어야 하면 묻는다. 끄면 되면 true.</summary>
    private bool ConfirmExit(ProgramData program)
    {
        // 런처로 켠 프로그램처럼 다른 프로그램을 꺼야 하면, 무엇이 꺼지는지 항상 보여 주고 묻는다.
        if (_checker.OtherProgramsToExit(program) is { Count: > 0 } others)
        {
            var names = string.Join("\n", others.Take(MaxNames).Select(n => $"· {n}"))
                        + (others.Count > MaxNames ? $"\n· 그 외 {others.Count - MaxNames}개" : "");
            return Ask($"'{program.Name}'을(를) 끄려면 아래 프로그램을 종료해야 합니다.\n\n{names}\n\n저장하지 않은 내용은 사라집니다. 끌까요?");
        }

        // 창이 떠 있으면 작업 중일 수 있으므로 한 번 묻는다. 트레이에만 있으면 바로 끈다.
        return !_checker.HasWindow(program)
               || Ask($"'{program.Name}' 창이 아직 열려 있습니다. 강제로 끄면 저장하지 않은 내용이 사라집니다. 끌까요?");
    }

    private bool Ask(string text) =>
        MessageBox.Show(this, text, "완전히 종료", MessageBoxButton.OKCancel, MessageBoxImage.Warning,
            MessageBoxResult.Cancel) == MessageBoxResult.OK;

    private async void OnExitProgram(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not ProgramData program)
            return;

        // 묻거나 끄는 동안 목록이 갱신되어 창이 닫히지 않게 멈춘다.
        _timer.Stop();
        ProgramList.IsEnabled = false;
        try
        {
            if (!ConfirmExit(program))
                return;

            ShowResult($"'{program.Name}'을(를) 끄는 중입니다…");
            ShowResult(await _checker.ExitAsync(program, force: true)
                ? ""
                : $"'{program.Name}'을(를) 끄지 못했습니다. 권한 확인을 거절했거나 강제로 끌 수 없는 프로그램입니다.");
        }
        finally
        {
            ProgramList.IsEnabled = true;
            if (IsVisible) // 끄는 동안 "그냥 전환"으로 닫았을 수 있다.
            {
                _timer.Start();
                Refresh();
            }
        }
    }
}

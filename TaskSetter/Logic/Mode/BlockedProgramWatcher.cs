using System.Windows.Threading;
using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.Mode;

/// <summary>
/// IBlockedProgramWatcher 구현. 2초마다 실행 중인 프로그램을 확인한다(RunningProgram으로 찾는다).
/// </summary>
public sealed class BlockedProgramWatcher : IBlockedProgramWatcher
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);

    private readonly IModeSwitcher _switcher;
    private readonly Func<ProgramData, bool> _isRunning;
    private readonly ProgramChecker _checker = new();
    private readonly DispatcherTimer _timer = new() { Interval = PollInterval };
    private List<ProgramData> _running = [];

    /// <summary>마지막으로 경고한 때. 실행 중인 금지 프로그램이 없으면 null.</summary>
    private DateTime? _lastWarned;

    /// <param name="switcher">현재 모드와 모드 전환을 알려 준다.</param>
    /// <param name="warning">다시 알림 주기.</param>
    /// <param name="isRunning">금지 프로그램이 실행 중인지 확인하는 방법. 없으면 RunningProgram으로 찾는다(테스트용).</param>
    public BlockedProgramWatcher(IModeSwitcher switcher, WarningData warning,
        Func<ProgramData, bool>? isRunning = null)
    {
        _switcher = switcher;
        Warning = warning;
        _isRunning = isRunning ?? ProgramChecker.IsRunning;
        _timer.Tick += (_, _) => Check(modeEntered: false);
        _switcher.CurrentChanged += OnModeChanged;
    }

    public WarningData Warning { get; }

    public IReadOnlyList<ProgramData> Running => _running;

    public event Action<BlockedWarning>? WarningRaised;

    public event Action<BlockedWarning>? RunningChanged;

    public void Start()
    {
        Check(modeEntered: true);
        _timer.Start();
    }

    public void SetRepeatMinutes(int minutes) => Warning.RepeatMinutes = minutes;

    public bool BringToFront(ProgramData program) => _checker.BringToFront(program);

    public void Dispose()
    {
        _timer.Stop();
        _switcher.CurrentChanged -= OnModeChanged;
    }

    private void OnModeChanged(ModeData mode)
    {
        _running = [];
        _lastWarned = null;
        Check(modeEntered: true);
    }

    /// <param name="modeEntered">모드에 막 들어왔으면 true. 실행 중인 금지 프로그램이 있으면 바로 경고한다.</param>
    private void Check(bool modeEntered)
    {
        var mode = _switcher.Current;
        var running = mode.BlockedPrograms.Where(_isRunning).ToList();
        var started = running.Except(_running).Any();
        var changed = started || _running.Except(running).Any();
        _running = running;

        if (changed || modeEntered)
            RunningChanged?.Invoke(new BlockedWarning(mode, running));

        if (running.Count == 0)
        {
            _lastWarned = null;
            return;
        }

        var now = DateTime.UtcNow;
        var repeatDue = _lastWarned is { } last && now - last >= TimeSpan.FromMinutes(Warning.RepeatMinutes);
        if (modeEntered || started || _lastWarned == null || repeatDue)
        {
            _lastWarned = now;
            WarningRaised?.Invoke(new BlockedWarning(mode, running));
        }
    }
}

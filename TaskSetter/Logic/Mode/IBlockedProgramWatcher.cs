using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.Mode;

/// <summary>경고 한 번의 내용: 어느 모드에서 어떤 금지 프로그램이 실행 중인지.</summary>
public record BlockedWarning(ModeData Mode, IReadOnlyList<ProgramData> Running);

/// <summary>
/// 현재 모드의 금지 프로그램이 실행 중인지 감시하고, 경고를 띄울 때를 알린다. 프로그램을 직접 닫지는 않는다.
/// <list type="bullet">
/// <item>모드를 바꾸면(앱을 켤 때 포함) 바로 확인해서, 실행 중인 금지 프로그램이 있으면 경고한다.</item>
/// <item>금지 프로그램이 새로 실행되면 경고한다.</item>
/// <item>닫지 않고 계속 실행 중이면 WarningData.RepeatMinutes마다 다시 경고한다.</item>
/// </list>
/// UI 스레드에서 만들고 써야 한다.
/// </summary>
public interface IBlockedProgramWatcher : IDisposable
{
    /// <summary>경고 설정(다시 알림 주기). 화면은 이 값을 읽어 그린다.</summary>
    WarningData Warning { get; }

    /// <summary>지금 실행 중인 현재 모드의 금지 프로그램.</summary>
    IReadOnlyList<ProgramData> Running { get; }

    /// <summary>경고를 띄워야 할 때 발생한다(처음 발견, 새로 실행, 다시 알림 주기).</summary>
    event Action<BlockedWarning>? WarningRaised;

    /// <summary>실행 중인 금지 프로그램 목록이 바뀌면 발생한다(모두 닫히면 빈 목록). 떠 있는 경고 창을 갱신할 때 쓴다.</summary>
    event Action<BlockedWarning>? RunningChanged;

    /// <summary>감시를 시작한다. 시작하자마자 현재 모드를 한 번 확인한다.</summary>
    void Start();

    /// <summary>실행 중인 금지 프로그램의 창을 앞으로 가져온다(최소화돼 있으면 복원). 닫는 것은 유저가 한다.</summary>
    /// <returns>가져왔으면 true. 실행 중이 아니거나 창이 없으면(트레이에만 있는 등) false.</returns>
    bool BringToFront(ProgramData program);

    /// <summary>다시 알림 주기(분)를 바꾼다. 범위를 벗어나면 1~60 안으로 맞춘다.</summary>
    void SetRepeatMinutes(int minutes);
}

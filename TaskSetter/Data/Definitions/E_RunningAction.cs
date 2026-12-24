namespace TaskSetter.Data.Definitions;

/// <summary>
/// 관리자 권한으로 실행하는 슬롯에서, 실행할 프로그램이 이미 켜져 있으면 어떻게 할지.
/// 관리자 권한 실행이 꺼진 슬롯에는 쓰지 않는다(늘 더블클릭처럼 실행).
/// </summary>
public enum E_RunningAction
{
    /// <summary>새로 실행하지 않고, 켜져 있는 프로그램 창을 앞으로 가져온다. 기존 권한은 그대로다.</summary>
    BringToFront,

    /// <summary>켜져 있어도 관리자 권한으로 새로 실행한다. 하나만 실행되는 프로그램은 기존 창으로 넘어간다.</summary>
    RunNew,

    /// <summary>
    /// 켜져 있는 프로그램이 일반 권한이면 끝내고(트레이에만 있어도) 관리자 권한으로 다시 실행한다.
    /// 이미 관리자 권한이면 앞으로 가져온다.
    /// </summary>
    Restart,
}

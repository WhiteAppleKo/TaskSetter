using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.Mode;

/// <summary>
/// 모드 하나의 내용(이름, 슬롯 목록, 실행 매크로 목록, 종료·금지 프로그램 목록)을 바꾼다.
/// 슬롯·매크로 하나의 내용(이름·아이콘·경로)을 고치는 일은 IQuickSlotEditor가 맡는다.
/// </summary>
public interface IModeEditor
{
    /// <summary>모드 이름을 바꾼다. 앞뒤 공백은 지운다.</summary>
    /// <returns>바꿨으면 true. 이름이 비어 있으면 바꾸지 않고 false.</returns>
    bool Rename(ModeData mode, string name);

    /// <summary>슬롯을 모드의 슬롯 목록 끝에 추가한다.</summary>
    void AddSlot(ModeData mode, QuickSlotData slot);

    /// <summary>저장된 슬롯의 사본을 모드의 슬롯 목록 끝에 추가한다. 실행 대상이 같은 슬롯이 이미 있으면 추가하지 않는다.</summary>
    /// <returns>고른 슬롯에 해당하는 모드의 슬롯(이미 있던 것 포함).</returns>
    IReadOnlyList<QuickSlotData> AddSavedSlots(ModeData mode, IEnumerable<QuickSlotData> savedSlots);

    /// <summary>슬롯을 모드의 슬롯 목록에서 지운다.</summary>
    /// <returns>지웠으면 true.</returns>
    bool RemoveSlot(ModeData mode, QuickSlotData slot);

    /// <summary>슬롯을 다른 슬롯과 자리를 바꾼다. 나머지 슬롯의 자리는 그대로다.</summary>
    /// <param name="target">자리를 바꿀 슬롯. null(빈 칸)이면 목록 맨 뒤로 옮긴다(슬롯 사이에 빈 칸은 둘 수 없다).</param>
    /// <returns>자리가 바뀌었으면 true.</returns>
    bool SwapSlot(ModeData mode, QuickSlotData slot, QuickSlotData? target);

    /// <summary>모드 시작 시 실행할 매크로를 실행 매크로 목록 끝에 추가한다.</summary>
    void AddStartMacro(ModeData mode, QuickSlotData macro);

    /// <summary>설치된 앱 목록에서 하나 이상 골라, 앱마다 실행 매크로를 만들어 목록 끝에 추가한다.</summary>
    /// <returns>고른 앱의 매크로. 이미 목록에 있는 앱이면 그 매크로를 돌려주고 다시 추가하지 않는다. 취소하면 빈 목록.</returns>
    IReadOnlyList<QuickSlotData> PickStartMacros(ModeData mode);

    /// <summary>매크로를 실행 매크로 목록에서 지운다.</summary>
    /// <returns>지웠으면 true.</returns>
    bool RemoveMacro(ModeData mode, QuickSlotData macro);

    /// <summary>매크로를 실행 매크로 목록 안에서 위(-1)나 아래(+1)로 옮긴다. 실행 순서가 바뀐다.</summary>
    /// <returns>옮겼으면 true. 목록 끝을 넘어가면 false.</returns>
    bool MoveMacro(ModeData mode, QuickSlotData macro, int offset);

    /// <summary>설치된 앱 목록에서 하나 이상 골라 모드의 금지 프로그램 목록 끝에 추가한다.</summary>
    /// <returns>고른 항목. 이미 목록에 있는 앱이면 그 항목을 돌려주고 다시 추가하지 않는다. 취소하면 빈 목록.</returns>
    IReadOnlyList<ProgramData> PickBlockedPrograms(ModeData mode);

    /// <summary>금지 프로그램이 켜졌는지 알아낼 수 있으면 true. false면 등록해도 경고가 뜨지 않는다.</summary>
    bool CanWarn(ProgramData program);

    /// <summary>금지 프로그램 목록에서 지운다.</summary>
    /// <returns>지웠으면 true.</returns>
    bool RemoveBlockedProgram(ModeData mode, ProgramData program);

    /// <summary>지금 실행 중인 프로그램 목록에서 하나 이상 골라 모드의 종료 프로그램 목록 끝에 추가한다.</summary>
    /// <returns>고른 항목. 이미 목록에 있는 앱이면 그 항목을 돌려주고 다시 추가하지 않는다. 취소하면 빈 목록.</returns>
    IReadOnlyList<ProgramData> PickEndPrograms(ModeData mode);

    /// <summary>설치된 앱 목록에서 하나 이상 골라 모드의 종료 프로그램 목록 끝에 추가한다. 꺼져 있는 앱도 고를 수 있다.</summary>
    /// <returns>고른 항목. 이미 목록에 있는 앱이면 그 항목을 돌려주고 다시 추가하지 않는다. 취소하면 빈 목록.</returns>
    IReadOnlyList<ProgramData> PickInstalledEndPrograms(ModeData mode);

    /// <summary>종료 프로그램이 켜져 있는지 알아낼 수 있으면 true. false면 등록해도 알림이 뜨지 않는다.</summary>
    bool CanNotify(ProgramData program);

    /// <summary>종료 프로그램 목록에서 지운다.</summary>
    /// <returns>지웠으면 true.</returns>
    bool RemoveEndProgram(ModeData mode, ProgramData program);
}

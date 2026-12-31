using TaskSetter.Data.Definitions;
using TaskSetter.Logic.QuickUI;

namespace TaskSetter.Logic.Mode;

/// <inheritdoc />
public class ModeEditor : IModeEditor
{
    private readonly IFileSelector _fileSelector;
    private readonly IProgramFinder _blockedFinder;
    private readonly IProgramFinder _endChecker;

    /// <param name="fileSelector">설치된 앱이나 실행 중인 프로그램을 고를 때 쓴다.</param>
    /// <param name="blockedFinder">금지 프로그램이 실행 중인지 알아낼 수 있는지 확인할 때 쓴다.</param>
    /// <param name="endChecker">종료 프로그램이 실행 중인지 알아낼 수 있는지 확인할 때 쓴다.</param>
    public ModeEditor(IFileSelector fileSelector, IProgramFinder blockedFinder, IProgramFinder endChecker)
    {
        _fileSelector = fileSelector;
        _blockedFinder = blockedFinder;
        _endChecker = endChecker;
    }

    public IReadOnlyList<ProgramData> PickBlockedPrograms(ModeData mode) =>
        AddNew(mode.BlockedPrograms, _fileSelector.SelectInstalledApps().Select(a => new ProgramData(a.Name, a.LaunchLink)),
            p => p.AppLink);

    public bool CanWarn(ProgramData program) => _blockedFinder.CanFind(program);

    public bool RemoveBlockedProgram(ModeData mode, ProgramData program) => mode.BlockedPrograms.Remove(program);

    public IReadOnlyList<ProgramData> PickEndPrograms(ModeData mode) =>
        AddNew(mode.EndPrograms, _fileSelector.SelectRunningPrograms(), p => p.AppLink);

    public IReadOnlyList<ProgramData> PickInstalledEndPrograms(ModeData mode) =>
        AddNew(mode.EndPrograms, _fileSelector.SelectInstalledApps().Select(a => new ProgramData(a.Name, a.LaunchLink)),
            p => p.AppLink);

    public bool CanNotify(ProgramData program) => _endChecker.CanFind(program);

    public bool RemoveEndProgram(ModeData mode, ProgramData program) => mode.EndPrograms.Remove(program);

    public IReadOnlyList<QuickSlotData> PickStartMacros(ModeData mode) =>
        AddNew(mode.StartMacros, _fileSelector.SelectInstalledApps().Select(a => new QuickSlotData(a.Name, a.LaunchLink)),
            m => m.ShortcutLink);

    /// <summary>고른 것을 목록 끝에 추가한다. 링크가 같은 항목이 이미 있으면 추가하지 않고 그 항목을 쓴다.</summary>
    /// <returns>고른 것에 해당하는 목록의 항목.</returns>
    private static List<T> AddNew<T>(List<T> list, IEnumerable<T> picked, Func<T, string> linkOf) where T : class
    {
        var result = new List<T>();
        foreach (var item in picked)
        {
            var existing = list.FirstOrDefault(x => string.Equals(linkOf(x), linkOf(item), StringComparison.OrdinalIgnoreCase));
            if (existing == null)
                list.Add(item);
            result.Add(existing ?? item);
        }
        return result;
    }

    public bool Rename(ModeData mode, string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return false;

        mode.Name = name.Trim();
        return true;
    }

    public void AddSlot(ModeData mode, QuickSlotData slot) => mode.Slots.Add(slot);

    public IReadOnlyList<QuickSlotData> AddSavedSlots(ModeData mode, IEnumerable<QuickSlotData> savedSlots) =>
        AddNew(mode.Slots, savedSlots.Select(s => s.Copy()), s => s.ShortcutLink);

    public bool RemoveSlot(ModeData mode, QuickSlotData slot) => mode.Slots.Remove(slot);

    public bool SwapSlot(ModeData mode, QuickSlotData slot, QuickSlotData? target)
    {
        var slots = mode.Slots;
        var from = slots.IndexOf(slot);
        var to = target == null ? slots.Count - 1 : slots.IndexOf(target);
        if (from < 0 || to < 0 || from == to)
            return false;

        if (target == null)
        {
            slots.RemoveAt(from);
            slots.Add(slot);
        }
        else
        {
            (slots[from], slots[to]) = (slots[to], slots[from]);
        }
        return true;
    }

    public void AddStartMacro(ModeData mode, QuickSlotData macro) => mode.StartMacros.Add(macro);

    public bool RemoveMacro(ModeData mode, QuickSlotData macro) => mode.StartMacros.Remove(macro);

    public bool MoveMacro(ModeData mode, QuickSlotData macro, int offset)
    {
        var list = mode.StartMacros;
        var index = list.IndexOf(macro);
        var next = index + offset;
        if (index < 0 || next < 0 || next >= list.Count)
            return false;

        list.RemoveAt(index);
        list.Insert(next, macro);
        return true;
    }
}

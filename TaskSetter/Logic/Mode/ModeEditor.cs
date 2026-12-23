using TaskSetter.Data.Definitions;
using TaskSetter.Logic.QuickUI;

namespace TaskSetter.Logic.Mode;

/// <inheritdoc />
public class ModeEditor : IModeEditor
{
    private readonly IFileSelector _fileSelector;

    /// <param name="fileSelector">금지·종료 프로그램을 설치된 앱 목록에서 고를 때 쓴다.</param>
    public ModeEditor(IFileSelector fileSelector)
    {
        _fileSelector = fileSelector;
    }

    public ProgramData? PickBlockedProgram(ModeData mode) => PickProgram(mode.BlockedPrograms);

    public bool RemoveBlockedProgram(ModeData mode, ProgramData program) => mode.BlockedPrograms.Remove(program);

    public ProgramData? PickEndProgram(ModeData mode) => PickProgram(mode.EndPrograms);

    public bool RemoveEndProgram(ModeData mode, ProgramData program) => mode.EndPrograms.Remove(program);

    /// <summary>설치된 앱 목록에서 골라 목록 끝에 추가한다. 이미 있는 앱이면 그 항목을 돌려준다.</summary>
    private ProgramData? PickProgram(List<ProgramData> programs)
    {
        if (_fileSelector.SelectInstalledApp() is not { } app)
            return null;

        var existing = programs.FirstOrDefault(p =>
            string.Equals(p.AppLink, app.LaunchLink, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
            return existing;

        var program = new ProgramData(app.Name, app.LaunchLink);
        programs.Add(program);
        return program;
    }

    public bool Rename(ModeData mode, string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return false;

        mode.Name = name.Trim();
        return true;
    }

    public void AddSlot(ModeData mode, QuickSlotData slot) => mode.Slots.Add(slot);

    public bool RemoveSlot(ModeData mode, QuickSlotData slot) => mode.Slots.Remove(slot);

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

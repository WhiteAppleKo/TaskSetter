using TaskSetter.Data.Definitions;
using TaskSetter.Logic.Macro;

namespace TaskSetter.Logic.Mode;

/// <inheritdoc />
public class ModeSwitcher : IModeSwitcher
{
    private readonly List<ModeData> _modes;
    private readonly IMacroRunner _runner;

    /// <param name="modes">모드 목록. 비어 있으면 안 된다.</param>
    /// <param name="runner">실행 매크로를 실행할 때 쓴다.</param>
    /// <param name="currentIndex">시작 모드의 위치(저장된 현재 모드). 시작할 때는 매크로를 실행하지 않는다.</param>
    public ModeSwitcher(IEnumerable<ModeData> modes, IMacroRunner runner, int currentIndex = 0)
    {
        _modes = modes.ToList();
        _runner = runner;
        if (_modes.Count == 0)
            throw new ArgumentException("모드가 하나 이상 있어야 합니다.", nameof(modes));

        Current = _modes[Math.Clamp(currentIndex, 0, _modes.Count - 1)];
    }

    public IReadOnlyList<ModeData> Modes => _modes;

    public ModeData Current { get; private set; }

    public event Action<ModeData>? CurrentChanged;

    public ModeData AddMode(string name)
    {
        var mode = new ModeData(name);
        _modes.Add(mode);
        return mode;
    }

    public bool RemoveMode(ModeData mode)
    {
        if (mode == Current || _modes.Count <= 1)
            return false;

        return _modes.Remove(mode);
    }

    public IReadOnlyList<MacroResult> SwitchTo(ModeData mode)
    {
        if (mode == Current || !_modes.Contains(mode))
            return Array.Empty<MacroResult>();

        var results = new List<MacroResult>();
        Current = mode;
        RunAll(mode.StartMacros, results);

        CurrentChanged?.Invoke(mode);
        return results;
    }

    private void RunAll(IEnumerable<QuickSlotData> macros, List<MacroResult> results)
    {
        foreach (var macro in macros)
            results.Add(new MacroResult(macro, _runner.Execute(macro)));
    }
}

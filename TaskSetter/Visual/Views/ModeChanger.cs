using System.Windows;
using TaskSetter.Data.Definitions;
using TaskSetter.Logic.Mode;

namespace TaskSetter.Visual.Views;

/// <summary>IModeChanger 구현. 종료 프로그램 알림은 EndProgramWindow로 띄운다.</summary>
public class ModeChanger : IModeChanger
{
    private readonly IModeSwitcher _switcher;
    private readonly IProgramChecker _programs;

    public ModeChanger(IModeSwitcher switcher, IProgramChecker programs)
    {
        _switcher = switcher;
        _programs = programs;
    }

    public bool IsChanging { get; private set; }

    public event Action<ModeChange>? Changed;

    public ModeChange? Change(ModeData target)
    {
        var from = _switcher.Current;
        if (IsChanging || target == from || !_switcher.Modes.Contains(target))
            return null;

        IsChanging = true;
        ModeChange change;
        try
        {
            // 알림이 닫혀야 다음 모드의 실행 매크로를 실행한다(종료와 실행이 겹치지 않도록).
            // 설정 창을 쓰는 중일 때만 그 위에 붙인다. 숨겨져 있거나 뒤에 있으면 알림 때문에 앞으로 나오지 않게 한다.
            var owner = Application.Current.MainWindow is { IsVisible: true, IsActive: true } window ? window : null;
            EndProgramWindow.ShowAndWait(owner, _programs, from, target);
            change = new ModeChange(from, target, _switcher.SwitchTo(target));
        }
        finally
        {
            IsChanging = false;
        }

        Changed?.Invoke(change);
        return change;
    }
}

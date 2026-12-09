using System.Windows.Input;
using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.QuickUI;

/// <summary>
/// Quick UI를 띄우는 전역 단축키(HotkeyData). 다른 프로그램을 쓰는 중에도 동작한다.
/// </summary>
public interface IGlobalHotkey : IDisposable
{
    /// <summary>단축키가 눌리면 발생한다(UI 스레드).</summary>
    event Action? Pressed;

    /// <summary>현재 단축키 설정. 화면은 이 값을 읽어 그린다.</summary>
    HotkeyData Hotkey { get; }

    /// <summary>Hotkey의 키 조합이 실제로 등록되어 동작 중인지.</summary>
    bool IsRegistered { get; }

    /// <summary>키 조합을 바꿔 등록한다. 성공하면 Hotkey에 반영된다.</summary>
    /// <returns>
    /// 등록했으면 true. 조합 키가 없거나 다른 프로그램이 이미 쓰는 조합이면 false이고,
    /// 이때는 이전 단축키가 그대로 유지된다.
    /// </returns>
    bool Register(ModifierKeys modifiers, Key key);

    /// <summary>Quick UI 팝업 위치를 정한다. true면 마우스 위치, false면 화면 중앙.</summary>
    void SetPopupAtCursor(bool atCursor);
}

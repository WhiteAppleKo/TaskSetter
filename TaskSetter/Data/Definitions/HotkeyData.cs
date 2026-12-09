using System.Windows.Input;

namespace TaskSetter.Data.Definitions;

/// <summary>
/// Quick UI를 띄우는 전역 단축키 설정. 모든 모드가 같은 단축키를 쓴다.
/// </summary>
public class HotkeyData
{
    public E_Data DataType { get; } = E_Data.E_HotkeyData;

    /// <summary>함께 누르는 조합 키(Ctrl·Alt·Shift·Win).</summary>
    public ModifierKeys Modifiers { get; set; } = ModifierKeys.Control | ModifierKeys.Alt;

    /// <summary>조합 키와 함께 누르는 일반 키.</summary>
    public Key Key { get; set; } = Key.Q;

    /// <summary>
    /// Quick UI 팝업 위치. false(기본)면 화면 중앙, true면 마우스 커서 위치에 뜬다.
    /// 어느 경우든 마우스 커서가 있는 모니터 기준이다.
    /// </summary>
    public bool PopupAtCursor { get; set; }

    /// <summary>화면 표시용 문자열. 예: "Ctrl + Alt + Q"</summary>
    public override string ToString()
    {
        var parts = new List<string>();
        if (Modifiers.HasFlag(ModifierKeys.Control)) parts.Add("Ctrl");
        if (Modifiers.HasFlag(ModifierKeys.Alt)) parts.Add("Alt");
        if (Modifiers.HasFlag(ModifierKeys.Shift)) parts.Add("Shift");
        if (Modifiers.HasFlag(ModifierKeys.Windows)) parts.Add("Win");
        parts.Add(KeyName(Key));
        return string.Join(" + ", parts);
    }

    private static string KeyName(Key key) => key switch
    {
        >= Key.D0 and <= Key.D9 => ((int)(key - Key.D0)).ToString(),
        _ => key.ToString(),
    };
}

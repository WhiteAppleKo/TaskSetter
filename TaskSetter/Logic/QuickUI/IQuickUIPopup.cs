namespace TaskSetter.Logic.QuickUI;

/// <summary>
/// 현재 모드의 슬롯을 보여 주는 Quick UI 팝업. 단축키와 "팝업 미리 보기" 버튼이 이 인터페이스로 연다.
/// </summary>
public interface IQuickUIPopup
{
    /// <summary>팝업이 열려 있는지.</summary>
    bool IsOpen { get; }

    /// <summary>닫혀 있으면 열고, 열려 있으면 닫는다. 위치는 단축키 설정(화면 중앙 / 마우스 위치)을 따른다.</summary>
    void Toggle();

    /// <summary>열려 있으면 닫는다.</summary>
    void Close();
}

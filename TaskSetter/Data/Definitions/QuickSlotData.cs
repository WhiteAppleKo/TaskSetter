namespace TaskSetter.Data.Definitions;

/// <summary>
/// Quick UI 슬롯 하나 = 매크로 1개.
/// 지금은 가장 단순한 매크로인 바로가기(ShortcutLink)만 지원한다.
/// </summary>
public class QuickSlotData
{
    public E_Data DataType { get; } = E_Data.E_QuickSlotData;

    /// <summary>리스트 형태에서 아이콘 옆에 표시되는 이름.</summary>
    public string Name { get; set; }

    /// <summary>격자 형태에서 슬롯 위에 마우스를 올리면 팝업되는 상세 설명.</summary>
    public string Description { get; set; }

    /// <summary>슬롯 아이콘. 파일 경로 또는 직접 삽입한 이미지.</summary>
    public Icon Icon { get; } = new();

    /// <summary>실행할 대상(파일·폴더·프로그램·URL) 경로.</summary>
    public string ShortcutLink { get; set; }

    public QuickSlotData(string name, string shortcutLink, string description = "")
    {
        Name = name;
        ShortcutLink = shortcutLink;
        Description = description;
    }
}

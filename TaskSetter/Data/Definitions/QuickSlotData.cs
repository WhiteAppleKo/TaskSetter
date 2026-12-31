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

    /// <summary>관리자 권한으로 실행할지. 권한 확인 창(UAC)이 뜨는지는 Windows 설정에 따른다.</summary>
    public bool RunAsAdmin { get; set; }

    /// <summary>관리자 권한으로 실행할 때, 그 프로그램이 이미 켜져 있으면 어떻게 할지.</summary>
    public E_RunningAction WhenRunning { get; set; } = E_RunningAction.BringToFront;

    public QuickSlotData(string name, string shortcutLink, string description = "")
    {
        Name = name;
        ShortcutLink = shortcutLink;
        Description = description;
    }

    /// <summary>내용이 같은 새 슬롯을 만든다.</summary>
    public QuickSlotData Copy()
    {
        var copy = new QuickSlotData("", "");
        copy.CopyFrom(this);
        return copy;
    }

    /// <summary>다른 슬롯의 내용(이름·설명·실행 대상·관리자 권한·아이콘)을 이 슬롯에 복사한다.</summary>
    public void CopyFrom(QuickSlotData from)
    {
        Name = from.Name;
        Description = from.Description;
        ShortcutLink = from.ShortcutLink;
        RunAsAdmin = from.RunAsAdmin;
        WhenRunning = from.WhenRunning;

        switch (from.Icon.Source)
        {
            case E_IconSource.FilePath:
                Icon.SetPath(from.Icon.Path);
                break;
            case E_IconSource.Embedded when from.Icon.Bytes != null:
                Icon.SetBytes(from.Icon.Bytes);
                break;
            default:
                Icon.Clear();
                break;
        }
    }
}

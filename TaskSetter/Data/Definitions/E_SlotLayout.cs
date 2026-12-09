namespace TaskSetter.Data.Definitions;

/// <summary>Quick UI 슬롯을 어떤 형태로 늘어놓는지.</summary>
public enum E_SlotLayout
{
    /// <summary>한 줄에 슬롯 하나. 아이콘과 이름을 함께 표시한다.</summary>
    List,

    /// <summary>N x M 격자. 아이콘만 표시하고, 마우스를 올리면 상세 설명이 팝업된다.</summary>
    Grid,
}

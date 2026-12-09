namespace TaskSetter.Data.Definitions;

/// <summary>
/// Quick UI 슬롯 배치 설정. 리스트/격자 중 무엇으로 보일지, 한 화면(한 페이지)에 몇 칸을 보일지 정한다.
/// 칸 크기는 따로 저장하지 않는다. 창 크기를 칸 수로 나눠 화면에 맞춘다.
/// </summary>
public class QuickSlotLayoutData
{
    public const int MinCount = 1;
    public const int MaxListCount = 20;
    public const int MaxGridSize = 10;

    private int _listCount = 6;
    private int _gridColumns = 4;
    private int _gridRows = 4;

    /// <summary>리스트 형태인지 격자 형태인지.</summary>
    public E_SlotLayout Layout { get; set; } = E_SlotLayout.Grid;

    /// <summary>리스트 형태에서 한 화면에 표시할 줄 수.</summary>
    public int ListCount
    {
        get => _listCount;
        set => _listCount = Math.Clamp(value, MinCount, MaxListCount);
    }

    /// <summary>격자 형태의 가로 칸 수(N).</summary>
    public int GridColumns
    {
        get => _gridColumns;
        set => _gridColumns = Math.Clamp(value, MinCount, MaxGridSize);
    }

    /// <summary>격자 형태의 세로 칸 수(M).</summary>
    public int GridRows
    {
        get => _gridRows;
        set => _gridRows = Math.Clamp(value, MinCount, MaxGridSize);
    }

    /// <summary>한 화면에 표시되는 슬롯 수.</summary>
    public int SlotsPerPage => Layout == E_SlotLayout.List ? ListCount : GridColumns * GridRows;

    /// <summary>화면을 나눌 열 수.</summary>
    public int Columns => Layout == E_SlotLayout.List ? 1 : GridColumns;

    /// <summary>화면을 나눌 행 수.</summary>
    public int Rows => Layout == E_SlotLayout.List ? ListCount : GridRows;
}

namespace TaskSetter.Data.Definitions;

/// <summary>
/// 프로그램 분류 하나(예: "게임")와 그 분류에 넣은 프로그램 목록. 프로그램 선택 창에서 이 분류로 목록을 거른다.
/// 같은 프로그램을 여러 분류에 넣을 수 있다.
/// </summary>
public class CategoryData
{
    public CategoryData(string name)
    {
        Name = name;
    }

    public E_Data DataType { get; } = E_Data.E_CategoryData;

    /// <summary>분류 이름. 분류끼리 겹치지 않는다(대소문자 무시).</summary>
    public string Name { get; set; }

    /// <summary>이 분류에 넣은 프로그램(넣은 순서). 같은 프로그램(AppLink, 대소문자 무시)은 한 번만 들어간다.</summary>
    public List<ProgramData> Programs { get; } = new();
}

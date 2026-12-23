namespace TaskSetter.Data.Definitions;

/// <summary>
/// 프로그램 분류 설정: 분류 목록(분류마다 프로그램 목록). 모든 모드에 공통이다.
/// </summary>
public class ProgramCategoryData
{
    public E_Data DataType { get; } = E_Data.E_ProgramCategoryData;

    /// <summary>만들어 둔 분류(만든 순서). 프로그램이 없는 분류도 남는다.</summary>
    public List<CategoryData> Categories { get; } = new();
}

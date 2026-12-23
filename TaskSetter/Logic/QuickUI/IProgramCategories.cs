using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.QuickUI;

/// <summary>
/// 프로그램 분류를 만들고, 분류마다 프로그램을 넣는다. 같은 프로그램을 여러 분류에 넣을 수 있다.
/// 프로그램 선택 창은 이 분류로 목록을 거른다. 바꾼 내용은 설정 저장 버튼(ISettingsSaver)으로 저장한다.
/// 프로그램은 실행 경로(ProgramData.AppLink, 설치된 앱이면 InstalledApp.LaunchLink)로 구분한다(대소문자 무시).
/// </summary>
public interface IProgramCategories
{
    /// <summary>저장할 분류 설정.</summary>
    ProgramCategoryData Data { get; }

    /// <summary>분류 이름(만든 순서).</summary>
    IReadOnlyList<string> Categories { get; }

    /// <returns>프로그램이 들어 있는 분류 이름(만든 순서). 없으면 빈 목록.</returns>
    IReadOnlyList<string> CategoriesOf(string appLink);

    /// <returns>분류에 넣은 프로그램(넣은 순서). 없는 분류면 빈 목록.</returns>
    IReadOnlyList<ProgramData> ProgramsOf(string category);

    /// <summary>분류를 새로 만든다. 앞뒤 공백은 지운다.</summary>
    /// <returns>만들었으면 true. 이름이 비었거나 같은 이름(대소문자 무시)이 있으면 false.</returns>
    bool AddCategory(string name);

    /// <summary>분류 이름을 바꾼다. 넣어 둔 프로그램은 그대로다.</summary>
    /// <returns>바꿨으면 true. 없는 분류이거나, 새 이름이 비었거나 다른 분류와 겹치면 false.</returns>
    bool RenameCategory(string name, string newName);

    /// <summary>분류를 지운다(넣어 둔 프로그램 목록도 함께). 프로그램 자체는 그대로다.</summary>
    void RemoveCategory(string name);

    /// <summary>분류에 프로그램을 넣는다. 이미 있거나 없는 분류면 아무것도 하지 않는다.</summary>
    void AddProgram(string category, ProgramData program);

    /// <summary>분류에서 프로그램을 뺀다.</summary>
    void RemoveProgram(string category, string appLink);

    /// <summary>편집용 사본. 사본을 고쳐도 이 분류 설정은 바뀌지 않는다(취소할 수 있게).</summary>
    IProgramCategories Copy();

    /// <summary>사본에서 고친 내용으로 이 분류 설정을 바꾼다(편집 확인).</summary>
    void ReplaceWith(IProgramCategories edited);
}

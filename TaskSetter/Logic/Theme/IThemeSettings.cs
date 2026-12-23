using System.Windows.Media;
using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.Theme;

/// <summary>
/// 이름을 붙여 저장해 둔 테마(ThemeData) 목록을 관리하고, 고른 테마를 화면에 반영한다.
/// 색을 바꾸면 바로 화면에 반영되고(미리 보기), Save·SaveAs를 불러야 파일에 저장된다.
/// 글자 색은 고르지 않고 네온·배경에서 자동으로 계산된다(ThemePalette).
/// </summary>
public interface IThemeSettings
{
    /// <summary>배경 불투명도의 최솟값. 이보다 투명하면 글자를 읽기 어렵다.</summary>
    const double MinBackgroundOpacity = 0.2;

    /// <summary>저장된 테마 목록. 항상 하나 이상이다.</summary>
    IReadOnlyList<ThemeData> Themes { get; }

    /// <summary>지금 고른(저장된) 테마. Themes 중 하나다.</summary>
    ThemeData Selected { get; }

    /// <summary>지금 화면에 반영된 테마. 고른 테마에 저장하지 않은 변경이 더해진 값이다.</summary>
    ThemeData Theme { get; }

    /// <summary>배경 불투명도(MinBackgroundOpacity ~ 1). 배경 색의 알파 값이다.</summary>
    double BackgroundOpacity { get; }

    /// <summary>고른 테마와 다르게 바뀐 색이 있는지.</summary>
    bool HasUnsavedChanges { get; }

    /// <summary>색·목록·고른 테마가 바뀌면 발생한다.</summary>
    event Action? Changed;

    /// <summary>
    /// 이름으로 테마를 골라 화면에 반영하고, 고른 테마를 파일에 기록한다. 저장하지 않은 변경은 버린다.
    /// </summary>
    /// <returns>그런 이름의 테마가 없으면 false. 파일 기록에 실패해도 false지만 화면에는 반영된다.</returns>
    bool Select(string name);

    /// <summary>메인 네온 색을 바꾸고 바로 반영한다.</summary>
    void SetNeonColor(Color color);

    /// <summary>배경 색을 바꾸고 바로 반영한다. 알파 값은 무시하고 지금 불투명도를 유지한다.</summary>
    void SetBackgroundColor(Color color);

    /// <summary>배경 불투명도를 바꾸고 바로 반영한다. MinBackgroundOpacity ~ 1로 맞춘다.</summary>
    void SetBackgroundOpacity(double opacity);

    /// <summary>경고 색을 바꾸고 바로 반영한다.</summary>
    void SetWarningColor(Color color);

    /// <summary>지금 색으로 고른 테마를 덮어써서 파일에 저장한다.</summary>
    /// <returns>저장했으면 true.</returns>
    bool Save();

    /// <summary>새 테마 이름으로 쓸 수 있는지. 비어 있거나 이미 있는 이름이면 false.</summary>
    bool CanUseName(string name);

    /// <summary>지금 색을 새 이름의 테마로 추가하고, 그 테마를 고른 뒤 파일에 저장한다.</summary>
    /// <returns>저장했으면 true. 이름을 쓸 수 없거나 파일 저장에 실패하면 false(목록은 그대로).</returns>
    bool SaveAs(string name);

    /// <summary>
    /// 테마를 지우고 파일에 저장한다. 마지막 하나는 지울 수 없다.
    /// 고른 테마를 지우면 목록의 첫 테마를 고른다.
    /// </summary>
    /// <returns>지웠으면 true.</returns>
    bool Delete(string name);

    /// <summary>고른 테마의 저장된 색으로 되돌리고 반영한다.</summary>
    void RevertToSaved();

    /// <summary>색만 기본 색으로 되돌리고 반영한다(이름은 그대로). 파일에는 Save를 불러야 저장된다.</summary>
    void ResetToDefault();
}

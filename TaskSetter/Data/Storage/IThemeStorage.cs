using TaskSetter.Data.Definitions;

namespace TaskSetter.Data.Storage;

/// <summary>저장해 둔 테마(ThemeData) 목록과 지금 고른 테마 이름을 파일에 저장하고 읽는다.</summary>
public interface IThemeStorage
{
    /// <summary>저장 파일 경로.</summary>
    string FilePath { get; }

    /// <summary>저장된 테마 목록과 고른 테마 이름을 읽는다.</summary>
    /// <returns>읽은 목록과 이름. 파일이 없거나 읽지 못하면 null. 고른 이름이 없으면 Selected는 null.</returns>
    (List<ThemeData> Themes, string? Selected)? Load();

    /// <summary>테마 목록과 고른 테마 이름을 파일에 저장한다. 폴더가 없으면 만든다.</summary>
    /// <returns>저장했으면 true. 쓰기 권한이 없는 등으로 실패하면 false.</returns>
    bool Save(IReadOnlyList<ThemeData> themes, string selected);
}

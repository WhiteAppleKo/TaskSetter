using TaskSetter.Data.Definitions;

namespace TaskSetter.Data.Storage;

/// <summary>창 크기(WindowSizeData)를 실행 폴더의 Data\Storage\Window\window.json에 저장하고 읽는다.</summary>
public interface IWindowSizeStorage
{
    /// <summary>저장 파일 경로.</summary>
    string FilePath { get; }

    /// <summary>저장된 창 크기. 파일이 없거나 읽지 못하면 null.</summary>
    WindowSizeData? Load();

    /// <summary>창 크기를 저장한다. 폴더가 없으면 만든다.</summary>
    /// <returns>저장했으면 true. 쓰기 권한이 없는 등으로 실패하면 false.</returns>
    bool Save(WindowSizeData data);
}

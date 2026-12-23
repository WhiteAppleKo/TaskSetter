namespace TaskSetter.Logic.Update;

/// <summary>
/// 새 버전이 나왔는지 확인한다. 알리기만 하고, 내려받거나 설치하지는 않는다.
/// </summary>
public interface IUpdateChecker
{
    /// <summary>지금 실행 중인 버전.</summary>
    Version CurrentVersion { get; }

    /// <summary>지금보다 새로운 버전. 없거나 아직 확인하지 못했으면 null.</summary>
    Version? NewVersion { get; }

    /// <summary>최신 버전을 확인해 NewVersion을 갱신한다.</summary>
    /// <returns>확인했으면 true. 인터넷이 없는 등 확인하지 못했으면 false.</returns>
    Task<bool> CheckAsync();

    /// <summary>새 버전을 내려받는 페이지를 기본 브라우저로 연다.</summary>
    /// <returns>열었으면 true.</returns>
    bool OpenDownloadPage();
}

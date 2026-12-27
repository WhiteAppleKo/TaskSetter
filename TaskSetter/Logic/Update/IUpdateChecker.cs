namespace TaskSetter.Logic.Update;

/// <summary>
/// 새 버전이 나왔는지 확인하고, 유저가 고르면 설치 파일을 내려받는다. 설치 파일을 실행하지는 않는다.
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

    /// <summary>NewVersion의 설치 파일을 유저의 다운로드 폴더에 내려받는다. 이미 받아 둔 같은 파일이 있으면 그것을 쓴다.</summary>
    /// <param name="progress">받은 비율(0~100).</param>
    /// <returns>받은 파일의 경로. 릴리스에 설치 파일이 없거나, 받지 못했거나, 파일이 손상됐으면 null.</returns>
    Task<string?> DownloadAsync(IProgress<int> progress);

    /// <summary>받은 설치 파일을 파일 탐색기에서 선택해 보여 준다.</summary>
    /// <returns>열었으면 true. 파일이 없으면 false.</returns>
    bool ShowInFolder(string path);

    /// <summary>새 버전을 내려받는 페이지를 기본 브라우저로 연다.</summary>
    /// <returns>열었으면 true.</returns>
    bool OpenDownloadPage();
}

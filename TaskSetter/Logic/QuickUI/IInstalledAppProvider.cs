namespace TaskSetter.Logic.QuickUI;

/// <summary>
/// 이 PC에 설치된 앱 목록을 알려 준다.
/// </summary>
public interface IInstalledAppProvider
{
    /// <summary>
    /// 설치된 앱 목록(이름순). 처음 한 번 읽은 뒤에는 저장해 둔 목록을 돌려준다.
    /// </summary>
    /// <param name="refresh">true면 저장해 둔 목록을 버리고 다시 읽는다.</param>
    IReadOnlyList<InstalledApp> GetInstalledApps(bool refresh = false);
}

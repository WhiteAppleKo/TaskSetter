using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.QuickUI;

/// <summary>
/// 유저에게 파일·폴더를 고르게 하는 창.
/// Logic은 이 인터페이스만 알고, 실제 창(WPF 대화상자 등)은 Visual 쪽 구현이 띄운다.
/// </summary>
public interface IFileSelector
{
    /// <returns>고른 이미지 파일 경로. 취소하면 null.</returns>
    string? SelectImageFile();

    /// <returns>고른 파일(프로그램·바로가기·문서 등) 경로. 취소하면 null.</returns>
    string? SelectFile();

    /// <returns>고른 폴더 경로. 취소하면 null.</returns>
    string? SelectFolder();

    /// <returns>설치된 앱 목록에서 고른 앱. 취소하면 null.</returns>
    InstalledApp? SelectInstalledApp();

    /// <returns>설치된 앱 목록에서 고른 앱(여러 개 가능). 취소하면 빈 목록.</returns>
    IReadOnlyList<InstalledApp> SelectInstalledApps();

    /// <returns>지금 실행 중인 프로그램 목록에서 고른 프로그램(여러 개 가능). 취소하면 빈 목록.</returns>
    IReadOnlyList<ProgramData> SelectRunningPrograms();
}

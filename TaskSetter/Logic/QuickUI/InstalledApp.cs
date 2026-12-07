namespace TaskSetter.Logic.QuickUI;

/// <summary>
/// 설치된 앱 하나(시작 메뉴 "모든 앱"의 항목).
/// </summary>
/// <param name="Name">시작 메뉴에 보이는 앱 이름.</param>
/// <param name="AppId">앱 ID. 일반 프로그램은 실행 파일 경로, Store 앱은 앱 사용자 모델 ID(AUMID).</param>
public record InstalledApp(string Name, string AppId)
{
    private const string AppsFolderPrefix = @"shell:AppsFolder\";

    /// <summary>슬롯 ShortcutLink에 저장할 실행 경로. 설치 경로가 바뀌어도 열린다.</summary>
    public string LaunchLink => AppsFolderPrefix + AppId;

    /// <summary>ShortcutLink가 설치된 앱 형식(shell:AppsFolder\…)인지.</summary>
    public static bool IsAppLink(string link) =>
        link.StartsWith(AppsFolderPrefix, StringComparison.OrdinalIgnoreCase);
}

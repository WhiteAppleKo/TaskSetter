namespace TaskSetter.Data.Definitions;

/// <summary>
/// 프로그램 하나. 금지 프로그램은 설치된 앱 목록에서, 종료 프로그램은 실행 중인 프로그램이나 설치된 앱 목록에서 고른다.
/// 모드의 금지 프로그램(BlockedPrograms)과 종료 프로그램(EndPrograms)에 같이 쓴다.
/// 어느 쪽이든 실행 중인지 찾아 알려 주기만 한다. 종료 프로그램은 유저가 알림 창에서 "완전히 종료"를 누르면 끈다.
/// </summary>
public class ProgramData
{
    public E_Data DataType { get; } = E_Data.E_ProgramData;

    /// <summary>알림 창과 모드 편집 창에 표시되는 이름(앱 이름).</summary>
    public string Name { get; set; }

    /// <summary>설치된 앱 링크(shell:AppsFolder\{앱ID}) 또는 실행 파일 경로. 이 앱이 실행 중인지 찾을 때 쓴다.</summary>
    public string AppLink { get; set; }

    public ProgramData(string name, string appLink)
    {
        Name = name;
        AppLink = appLink;
    }
}

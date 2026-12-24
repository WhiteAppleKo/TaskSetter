using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.Mode;

/// <summary>
/// 프로그램이 설치된 폴더를 찾는다. 바로가기가 실행 파일이 아니라 주소(steam://… 등)나 런처를 가리켜도,
/// 설치 폴더를 알면 그 안의 프로그램이 켜졌는지로 실행 여부를 알 수 있다.
/// 찾는 곳마다 구현을 하나씩 둔다(Windows 설치 정보, Steam 기록).
/// </summary>
public interface IProgramFolderFinder
{
    /// <returns>실제로 있는 설치 폴더. 이 방법으로 알 수 없으면 null.</returns>
    string? FindFolder(ProgramData program);
}

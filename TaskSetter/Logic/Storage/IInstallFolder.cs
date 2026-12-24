namespace TaskSetter.Logic.Storage;

/// <summary>앱이 설치된 폴더(실행 파일이 있는 폴더). 설정이 저장되는 Data\Storage도 이 안에 있다.</summary>
public interface IInstallFolder
{
    string FolderPath { get; }

    /// <summary>파일 탐색기로 폴더를 연다.</summary>
    /// <returns>열었으면 true.</returns>
    bool Open();
}

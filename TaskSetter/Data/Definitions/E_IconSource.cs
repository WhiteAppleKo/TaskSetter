namespace TaskSetter.Data.Definitions;

/// <summary>슬롯 아이콘을 어디서 가져오는지.</summary>
public enum E_IconSource
{
    /// <summary>아이콘 없음.</summary>
    None,

    /// <summary>이미지 파일 경로만 저장한다. 원본 파일이 옮겨지거나 지워지면 아이콘이 사라진다.</summary>
    FilePath,

    /// <summary>이미지 데이터를 직접 저장한다. 원본 파일이 없어져도 아이콘이 유지된다.</summary>
    Embedded,
}

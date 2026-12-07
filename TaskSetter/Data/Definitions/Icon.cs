namespace TaskSetter.Data.Definitions;

/// <summary>
/// 아이콘 하나. 이미지 파일 경로를 저장하거나(FilePath), 이미지 데이터를 직접 삽입한다(Embedded).
/// 슬롯·테마 등 아이콘이 필요한 데이터는 이 클래스를 가진다.
/// </summary>
public class Icon
{
    /// <summary>아이콘을 파일 경로로 쓸지, 직접 삽입한 이미지로 쓸지.</summary>
    public E_IconSource Source { get; private set; } = E_IconSource.None;

    /// <summary>Source가 FilePath일 때 쓰는 이미지 파일 경로.</summary>
    public string Path { get; private set; } = "";

    /// <summary>Source가 Embedded일 때 쓰는 이미지 원본 데이터(png·jpg 등 파일 바이트 그대로).</summary>
    public byte[]? Bytes { get; private set; }

    public bool IsEmpty => Source == E_IconSource.None;

    /// <summary>파일 경로 방식으로 설정한다. 삽입된 이미지는 지운다.</summary>
    public void SetPath(string path)
    {
        Source = E_IconSource.FilePath;
        Path = path;
        Bytes = null;
    }

    /// <summary>이미지 직접 삽입 방식으로 설정한다. 파일 경로는 지운다.</summary>
    public void SetBytes(byte[] bytes)
    {
        Source = E_IconSource.Embedded;
        Bytes = bytes;
        Path = "";
    }

    /// <summary>아이콘을 없앤다.</summary>
    public void Clear()
    {
        Source = E_IconSource.None;
        Path = "";
        Bytes = null;
    }
}

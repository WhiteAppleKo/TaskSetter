using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.QuickUI;

/// <summary>
/// Icon(파일 경로 또는 삽입된 이미지)을 화면에 쓸 수 있는 ImageSource로 바꾼다.
/// </summary>
public static class IconLoader
{
    /// <summary>
    /// 슬롯에 표시할 아이콘. 유저가 지정한 아이콘이 있으면 그것을, 없으면 실행 대상(프로그램·파일·폴더)의 아이콘을 쓴다.
    /// </summary>
    /// <returns>아이콘 이미지. 둘 다 없으면 null.</returns>
    public static ImageSource? LoadSlotIcon(QuickSlotData slot)
    {
        return Load(slot.Icon) ?? ShellIconReader.Read(slot.ShortcutLink);
    }

    /// <returns>아이콘 이미지. 아이콘이 없거나 불러오지 못하면 null.</returns>
    public static ImageSource? Load(Icon icon)
    {
        try
        {
            return icon.Source switch
            {
                E_IconSource.FilePath when File.Exists(icon.Path)
                    => FromStream(File.OpenRead(icon.Path)),
                E_IconSource.Embedded when icon.Bytes is { Length: > 0 }
                    => FromStream(new MemoryStream(icon.Bytes)),
                _ => null,
            };
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return null;
        }
    }

    private static BitmapImage FromStream(Stream stream)
    {
        using (stream)
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad; // 바로 메모리에 올려서 스트림을 닫아도 되게 한다.
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }
    }
}

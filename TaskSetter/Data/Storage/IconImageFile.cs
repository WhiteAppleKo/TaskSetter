using System.IO;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TaskSetter.Data.Storage;

/// <summary>
/// 직접 삽입한 아이콘 이미지를 저장용으로 줄인다.
/// 슬롯 아이콘은 화면에서 최대 128 단위로 그려지므로, 화면 배율 200%까지 선명하도록 긴 변을 256픽셀 이하로 줄여 PNG로 바꾼다.
/// 파일 이름은 내용의 해시라서, 같은 이미지는 한 파일만 남는다.
/// </summary>
internal static class IconImageFile
{
    public const int MaxPixels = 256;

    /// <summary>같은 이미지를 매번 다시 줄이지 않도록 원본 배열마다 결과를 기억한다.</summary>
    private static readonly ConditionalWeakTable<byte[], Optimized> Cache = new();

    public record Optimized(byte[] Bytes, string FileName);

    /// <summary>원본 이미지를 줄인 PNG와 그 파일 이름. 이미지로 읽을 수 없으면 원본을 그대로 쓴다.</summary>
    public static Optimized Get(byte[] source) => Cache.GetValue(source, Create);

    private static Optimized Create(byte[] source)
    {
        var bytes = Shrink(source) ?? source;
        var hash = Convert.ToHexString(SHA256.HashData(bytes))[..16].ToLowerInvariant();
        return new Optimized(bytes, hash + ".png");
    }

    private static byte[]? Shrink(byte[] source)
    {
        try
        {
            using var input = new MemoryStream(source);
            BitmapSource image = BitmapFrame.Create(input, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);

            var longest = Math.Max(image.PixelWidth, image.PixelHeight);
            if (longest > MaxPixels)
            {
                var scale = MaxPixels / (double)longest;
                image = new TransformedBitmap(image, new ScaleTransform(scale, scale));
            }

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using var output = new MemoryStream();
            encoder.Save(output);
            return output.ToArray();
        }
        catch (Exception e) when (e is NotSupportedException or FileFormatException or ArgumentException
                                      or InvalidOperationException or OverflowException)
        {
            return null;
        }
    }
}

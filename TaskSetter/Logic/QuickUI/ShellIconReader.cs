using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TaskSetter.Logic.QuickUI;

/// <summary>
/// 탐색기가 보여 주는 아이콘을 그대로 읽는다.
/// 설치된 앱(shell:AppsFolder\…), 프로그램·파일·폴더 경로 모두 된다. URL 등 읽을 수 없는 대상은 null.
/// 읽은 아이콘은 대상별로 저장해 두고 다시 쓴다. UI 스레드(STA)에서 호출해야 한다.
/// </summary>
public static class ShellIconReader
{
    private const int DefaultSize = 48;

    private static readonly Dictionary<string, ImageSource?> Cache = new(StringComparer.OrdinalIgnoreCase);

    /// <param name="target">shell:AppsFolder\앱ID, 파일·폴더 경로, 또는 PATH에 있는 프로그램 이름(notepad.exe 등).</param>
    /// <returns>아이콘 이미지. 읽을 수 없으면 null.</returns>
    public static ImageSource? Read(string target, int size = DefaultSize)
    {
        if (string.IsNullOrWhiteSpace(target))
            return null;

        var key = $"{size}|{target}";
        if (Cache.TryGetValue(key, out var cached))
            return cached;

        var icon = ReadFromShell(ResolveTarget(target.Trim()), size);
        Cache[key] = icon;
        return icon;
    }

    /// <summary>"notepad.exe"처럼 경로 없이 이름만 있으면 PATH에서 실제 파일을 찾는다.</summary>
    private static string ResolveTarget(string target)
    {
        if (InstalledApp.IsAppLink(target) || Path.IsPathRooted(target) || target.Contains("://"))
            return target;

        var searchDirs = (Environment.GetEnvironmentVariable("PATH") ?? "")
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Prepend(Environment.SystemDirectory)
            .Prepend(Environment.GetFolderPath(Environment.SpecialFolder.Windows));

        foreach (var dir in searchDirs)
        {
            try
            {
                var candidate = Path.Combine(dir.Trim(), target);
                if (File.Exists(candidate))
                    return candidate;
            }
            catch (ArgumentException)
            {
                // PATH에 잘못된 항목이 있으면 건너뛴다.
            }
        }

        return target;
    }

    // ── Windows Shell 호출 ─────────────────────

    private static ImageSource? ReadFromShell(string parsingName, int size)
    {
        var iid = typeof(IShellItemImageFactory).GUID;
        if (SHCreateItemFromParsingName(parsingName, IntPtr.Zero, ref iid, out var factory) != 0 || factory == null)
            return null;

        var hBitmap = IntPtr.Zero;
        try
        {
            var hr = factory.GetImage(new NativeSize { Width = size, Height = size }, SIIGBF_ICONONLY, out hBitmap);
            return hr == 0 && hBitmap != IntPtr.Zero ? ToBitmapSource(hBitmap) : null;
        }
        catch (COMException)
        {
            return null;
        }
        finally
        {
            if (hBitmap != IntPtr.Zero)
                DeleteObject(hBitmap);
            Marshal.ReleaseComObject(factory);
        }
    }

    /// <summary>
    /// HBITMAP을 투명도를 살린 채 WPF 이미지로 바꾼다.
    /// (Imaging.CreateBitmapSourceFromHBitmap은 투명 배경이 검게 나와서 직접 픽셀을 읽는다.)
    /// </summary>
    private static BitmapSource? ToBitmapSource(IntPtr hBitmap)
    {
        if (GetObject(hBitmap, Marshal.SizeOf<NativeBitmap>(), out var info) == 0)
            return null;

        int width = info.Width, height = info.Height;
        var header = new BitmapInfoHeader
        {
            Size = Marshal.SizeOf<BitmapInfoHeader>(),
            Width = width,
            Height = -height, // 음수 = 위에서 아래 순서로 받기
            Planes = 1,
            BitCount = 32,
        };

        var stride = width * 4;
        var pixels = new byte[stride * height];
        var hdc = GetDC(IntPtr.Zero);
        try
        {
            if (GetDIBits(hdc, hBitmap, 0, (uint)height, pixels, ref header, 0) == 0)
                return null;
        }
        finally
        {
            ReleaseDC(IntPtr.Zero, hdc);
        }

        // 투명도 정보가 전혀 없는 아이콘(알파가 전부 0)은 불투명으로 바꾼다.
        var hasAlpha = false;
        for (var i = 3; i < pixels.Length; i += 4)
        {
            if (pixels[i] != 0) { hasAlpha = true; break; }
        }
        if (!hasAlpha)
        {
            for (var i = 3; i < pixels.Length; i += 4)
                pixels[i] = 255;
        }

        var bitmap = BitmapSource.Create(width, height, 96, 96, PixelFormats.Pbgra32, null, pixels, stride);
        bitmap.Freeze();
        return bitmap;
    }

    private const int SIIGBF_ICONONLY = 0x4;

    [ComImport]
    [Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemImageFactory
    {
        [PreserveSig]
        int GetImage(NativeSize size, int flags, out IntPtr phbm);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeSize
    {
        public int Width;
        public int Height;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeBitmap
    {
        public int Type;
        public int Width;
        public int Height;
        public int WidthBytes;
        public ushort Planes;
        public ushort BitsPixel;
        public IntPtr Bits;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfoHeader
    {
        public int Size;
        public int Width;
        public int Height;
        public ushort Planes;
        public ushort BitCount;
        public uint Compression;
        public uint SizeImage;
        public int XPelsPerMeter;
        public int YPelsPerMeter;
        public uint ClrUsed;
        public uint ClrImportant;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHCreateItemFromParsingName(
        string path, IntPtr bindContext, ref Guid riid, out IShellItemImageFactory? factory);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    [DllImport("gdi32.dll", EntryPoint = "GetObjectW")]
    private static extern int GetObject(IntPtr hObject, int size, out NativeBitmap bitmap);

    [DllImport("gdi32.dll")]
    private static extern int GetDIBits(IntPtr hdc, IntPtr hBitmap, uint start, uint lines,
        byte[] bits, ref BitmapInfoHeader info, uint usage);

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hWnd, IntPtr hdc);
}

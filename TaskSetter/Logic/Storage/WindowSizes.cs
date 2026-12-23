using System.Windows;
using TaskSetter.Data.Definitions;
using TaskSetter.Data.Storage;

namespace TaskSetter.Logic.Storage;

/// <summary>IWindowSizes 구현. 만들 때 저장된 크기를 읽는다.</summary>
public class WindowSizes : IWindowSizes
{
    private readonly IWindowSizeStorage _storage;
    private readonly WindowSizeData _data;

    /// <param name="data">이미 읽어 둔 창 크기. 없으면 저장 파일에서 읽는다.</param>
    public WindowSizes(IWindowSizeStorage storage, WindowSizeData? data = null)
    {
        _storage = storage;
        _data = data ?? storage.Load() ?? new WindowSizeData();
    }

    public Size? SizeOf(string window) => _data.Sizes.TryGetValue(window, out var size) ? size : null;

    public bool Remember(string window, Size size)
    {
        if (string.IsNullOrWhiteSpace(window) || !IsValid(size.Width) || !IsValid(size.Height))
            return false;

        // 파일에는 반올림해서 쓰므로 1 미만 차이는 같은 크기로 본다.
        var rounded = new Size(Math.Round(size.Width), Math.Round(size.Height));
        if (SizeOf(window) == rounded)
            return true;

        _data.Sizes[window] = rounded;
        return _storage.Save(_data);
    }

    private static bool IsValid(double length) => length > 0 && double.IsFinite(length);
}

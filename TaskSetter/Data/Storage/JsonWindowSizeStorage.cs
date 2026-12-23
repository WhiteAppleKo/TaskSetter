using System.IO;
using System.Text.Json;
using System.Windows;
using TaskSetter.Data.Definitions;

namespace TaskSetter.Data.Storage;

/// <summary>
/// 창 크기를 실행 폴더의 Data\Storage\Window\window.json에 저장한다.
/// <code>{ "Sizes": { "Settings": { "Width": 880, "Height": 640 }, ... } }</code>
/// </summary>
public class JsonWindowSizeStorage : IWindowSizeStorage
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public JsonWindowSizeStorage()
        : this(Path.Combine(AppContext.BaseDirectory, "Data", "Storage", "Window", "window.json"))
    {
    }

    public JsonWindowSizeStorage(string filePath)
    {
        FilePath = filePath;
    }

    public string FilePath { get; }

    public WindowSizeData? Load()
    {
        try
        {
            if (!File.Exists(FilePath))
                return null;

            var file = JsonSerializer.Deserialize<WindowSizeFile>(File.ReadAllText(FilePath), Options);
            if (file == null)
                return null;

            // 크기가 0 이하이거나 숫자가 아니면 건너뛴다(기본 크기로 연다).
            var data = new WindowSizeData();
            foreach (var (name, size) in file.Sizes ?? [])
            {
                if (!string.IsNullOrWhiteSpace(name) && size is { Width: > 0 and < double.PositiveInfinity, Height: > 0 and < double.PositiveInfinity })
                    data.Sizes[name] = new Size(size.Width, size.Height);
            }
            return data;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            return null;
        }
    }

    public bool Save(WindowSizeData data)
    {
        try
        {
            var file = new WindowSizeFile
            {
                Sizes = data.Sizes.ToDictionary(p => p.Key,
                    p => new SizeEntry { Width = Math.Round(p.Value.Width), Height = Math.Round(p.Value.Height) }),
            };
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(file, Options));
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    // ── 파일 모양 ──────────────────────────────

    private class WindowSizeFile
    {
        public Dictionary<string, SizeEntry>? Sizes { get; set; }
    }

    private class SizeEntry
    {
        public double Width { get; set; }
        public double Height { get; set; }
    }
}

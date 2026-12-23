using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using System.Windows.Media;
using TaskSetter.Data.Definitions;

namespace TaskSetter.Data.Storage;

/// <summary>
/// 테마 목록을 실행 폴더의 Data\Storage\Theme\theme.json에 저장한다.
/// 예전 위치(Data\Storage\theme.json)에 있던 파일은 새 위치에 파일이 없을 때 읽고, 새 위치에 저장하면 지운다.
/// 색은 "#RRGGBB" 문자열로, 배경이 투명하면 "#AARRGGBB"로 쓴다.
/// 테마가 하나뿐이던 예전 형식({ "Neon": ... })도 읽어서 "기본" 테마 하나로 바꾼다.
/// </summary>
public class JsonThemeStorage : IThemeStorage
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        // 테마 이름의 한글을 \uXXXX로 바꾸지 않고 그대로 쓴다.
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        // 예전 형식용 최상위 색 항목(null)은 쓰지 않는다.
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public JsonThemeStorage()
        : this(System.IO.Path.Combine(AppContext.BaseDirectory, "Data", "Storage", "Theme", "theme.json"))
    {
        LegacyFilePath = System.IO.Path.Combine(AppContext.BaseDirectory, "Data", "Storage", "theme.json");
    }

    public JsonThemeStorage(string filePath)
    {
        FilePath = filePath;
    }

    public string FilePath { get; }

    /// <summary>테마 폴더가 생기기 전의 저장 위치.</summary>
    private string? LegacyFilePath { get; }

    private string ReadPath => !File.Exists(FilePath) && LegacyFilePath != null && File.Exists(LegacyFilePath)
        ? LegacyFilePath
        : FilePath;

    public (List<ThemeData> Themes, string? Selected)? Load()
    {
        try
        {
            var path = ReadPath;
            if (!File.Exists(path))
                return null;

            var file = JsonSerializer.Deserialize<ThemeListFile>(File.ReadAllText(path));
            if (file == null)
                return null;

            // 예전 형식: 테마 하나가 최상위에 있다.
            if (file.Themes == null)
            {
                return file.Neon == null && file.Background == null && file.Warning == null
                    ? null
                    : ([ToTheme(file)], ThemeData.DefaultName);
            }

            var themes = new List<ThemeData>();
            foreach (var entry in file.Themes)
            {
                var theme = ToTheme(entry);
                if (!string.IsNullOrWhiteSpace(theme.Name) && themes.All(t => t.Name != theme.Name))
                    themes.Add(theme);
            }

            return themes.Count == 0 ? null : (themes, file.Selected);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    public bool Save(IReadOnlyList<ThemeData> themes, string selected)
    {
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(FilePath)!);
            var file = new ThemeListFile
            {
                Selected = selected,
                Themes = themes.Select(t => new ThemeFile
                {
                    Name = t.Name,
                    Neon = ToHex(t.NeonColor),
                    Background = ToHex(t.BackgroundColor),
                    Warning = ToHex(t.WarningColor),
                }).ToList(),
            };
            File.WriteAllText(FilePath, JsonSerializer.Serialize(file, Options));
            if (LegacyFilePath != null && File.Exists(LegacyFilePath))
                File.Delete(LegacyFilePath);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static ThemeData ToTheme(ThemeFile file)
    {
        var theme = new ThemeData();
        theme.Name = string.IsNullOrWhiteSpace(file.Name) ? ThemeData.DefaultName : file.Name.Trim();
        theme.NeonColor = Opaque(Parse(file.Neon, theme.NeonColor));
        theme.BackgroundColor = Parse(file.Background, theme.BackgroundColor);
        theme.WarningColor = Opaque(Parse(file.Warning, theme.WarningColor));
        return theme;
    }

    /// <summary>불투명하면 "#RRGGBB", 투명도가 있으면 "#AARRGGBB".</summary>
    private static string ToHex(Color c) => c.A == 255 ? $"#{c.R:X2}{c.G:X2}{c.B:X2}" : $"#{c.A:X2}{c.R:X2}{c.G:X2}{c.B:X2}";

    private static Color Opaque(Color c) => Color.FromRgb(c.R, c.G, c.B);

    private static Color Parse(string? hex, Color fallback)
    {
        try
        {
            return string.IsNullOrWhiteSpace(hex) ? fallback : (Color)ColorConverter.ConvertFromString(hex);
        }
        catch (FormatException)
        {
            return fallback;
        }
    }

    /// <summary>theme.json 안의 테마 하나.</summary>
    private class ThemeFile
    {
        public string? Name { get; set; }
        public string? Neon { get; set; }
        public string? Background { get; set; }
        public string? Warning { get; set; }
    }

    /// <summary>theme.json 파일 모양. Themes가 없으면 예전 형식(ThemeFile 하나)이다.</summary>
    private class ThemeListFile : ThemeFile
    {
        public string? Selected { get; set; }
        public List<ThemeFile>? Themes { get; set; }
    }
}

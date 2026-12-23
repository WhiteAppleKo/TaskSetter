using System.Windows.Media;
using TaskSetter.Data.Definitions;
using TaskSetter.Data.Storage;

namespace TaskSetter.Logic.Theme;

/// <inheritdoc />
public class ThemeSettings : IThemeSettings
{
    private readonly IThemeStorage _storage;
    private readonly IThemeApplier _applier;
    private readonly List<ThemeData> _themes;

    /// <summary>저장된 테마 목록을 읽어(없으면 "기본" 테마 하나) 고른 테마를 바로 화면에 반영한다.</summary>
    /// <param name="theme">지금 화면에 쓰는 테마를 담을 객체(AppSettingData.Theme). 없으면 새로 만든다.</param>
    public ThemeSettings(IThemeStorage storage, IThemeApplier applier, ThemeData? theme = null)
    {
        _storage = storage;
        _applier = applier;

        var loaded = storage.Load();
        _themes = loaded?.Themes ?? [new ThemeData()];
        foreach (var item in _themes)
            item.BackgroundColor = WithOpacity(item.BackgroundColor, item.BackgroundColor.A / 255.0);

        Selected = _themes.FirstOrDefault(t => t.Name == loaded?.Selected) ?? _themes[0];
        Theme = theme ?? new ThemeData();
        CopyInto(Selected, Theme);
    }

    public IReadOnlyList<ThemeData> Themes => _themes;

    public ThemeData Selected { get; private set; }

    public ThemeData Theme { get; }

    public double BackgroundOpacity => Theme.BackgroundColor.A / 255.0;

    public bool HasUnsavedChanges =>
        Theme.NeonColor != Selected.NeonColor
        || Theme.BackgroundColor != Selected.BackgroundColor
        || Theme.WarningColor != Selected.WarningColor;

    public event Action? Changed;

    public bool Select(string name)
    {
        var theme = _themes.FirstOrDefault(t => t.Name == name);
        if (theme == null)
            return false;

        Selected = theme;
        CopyInto(Selected, Theme);
        return Persist();
    }

    public void SetNeonColor(Color color)
    {
        Theme.NeonColor = Color.FromRgb(color.R, color.G, color.B);
        Apply();
    }

    public void SetBackgroundColor(Color color)
    {
        Theme.BackgroundColor = Color.FromArgb(Theme.BackgroundColor.A, color.R, color.G, color.B);
        Apply();
    }

    public void SetBackgroundOpacity(double opacity)
    {
        Theme.BackgroundColor = WithOpacity(Theme.BackgroundColor, opacity);
        Apply();
    }

    public void SetWarningColor(Color color)
    {
        Theme.WarningColor = Color.FromRgb(color.R, color.G, color.B);
        Apply();
    }

    public bool Save()
    {
        var before = Copy(Selected);
        CopyColors(Theme, Selected);
        if (Persist())
            return true;

        CopyColors(before, Selected);
        return false;
    }

    public bool CanUseName(string name)
        => !string.IsNullOrWhiteSpace(name) && _themes.All(t => t.Name != name.Trim());

    public bool SaveAs(string name)
    {
        if (!CanUseName(name))
            return false;

        var previous = Selected;
        var added = Copy(Theme);
        added.Name = name.Trim();
        _themes.Add(added);
        Selected = added;
        Theme.Name = added.Name;
        if (Persist())
            return true;

        _themes.Remove(added);
        Selected = previous;
        Theme.Name = previous.Name;
        Changed?.Invoke();
        return false;
    }

    public bool Delete(string name)
    {
        var index = _themes.FindIndex(t => t.Name == name);
        if (index < 0 || _themes.Count <= 1)
            return false;

        var removed = _themes[index];
        var previous = Selected;
        _themes.RemoveAt(index);
        if (Selected == removed)
        {
            Selected = _themes[0];
            CopyInto(Selected, Theme);
        }

        if (Persist())
            return true;

        _themes.Insert(index, removed);
        Selected = previous;
        CopyInto(Selected, Theme);
        return false;
    }

    public void RevertToSaved() => CopyInto(Selected, Theme);

    public void ResetToDefault()
    {
        CopyColors(new ThemeData(), Theme);
        Apply();
    }

    /// <summary>테마 목록과 고른 테마를 파일에 저장하고, 바뀌었다고 알린다.</summary>
    private bool Persist()
    {
        var saved = _storage.Save(_themes, Selected.Name);
        Changed?.Invoke();
        return saved;
    }

    /// <summary>알파 값을 opacity(MinBackgroundOpacity ~ 1)로 바꾼 색.</summary>
    private static Color WithOpacity(Color color, double opacity)
    {
        var clamped = Math.Clamp(opacity, IThemeSettings.MinBackgroundOpacity, 1.0);
        return Color.FromArgb((byte)Math.Round(clamped * 255), color.R, color.G, color.B);
    }

    /// <summary>from의 이름과 색을 to에 복사하고 화면에 반영한다.</summary>
    private void CopyInto(ThemeData from, ThemeData to)
    {
        to.Name = from.Name;
        CopyColors(from, to);
        Apply();
    }

    private static void CopyColors(ThemeData from, ThemeData to)
    {
        to.NeonColor = from.NeonColor;
        to.BackgroundColor = from.BackgroundColor;
        to.WarningColor = from.WarningColor;
    }

    private static ThemeData Copy(ThemeData theme)
    {
        var copy = new ThemeData { Name = theme.Name };
        CopyColors(theme, copy);
        return copy;
    }

    private void Apply()
    {
        _applier.Apply(ThemePalette.From(Theme));
        Changed?.Invoke();
    }
}

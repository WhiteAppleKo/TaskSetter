namespace TaskSetter.Logic.Theme;

/// <summary>계산된 색(ThemePalette)을 열려 있는 모든 창에 반영한다.</summary>
public interface IThemeApplier
{
    void Apply(ThemePalette palette);
}

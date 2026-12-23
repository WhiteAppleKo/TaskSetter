using System.ComponentModel;
using System.Windows.Media;
using TaskSetter.Logic.QuickUI;

namespace TaskSetter.Visual.Views;

/// <summary>
/// 프로그램 선택·분류 편집 목록 한 줄. 아이콘은 화면에 보일 때 처음 읽는다(목록이 길어도 창이 바로 뜨도록).
/// </summary>
public class InstalledAppRow : INotifyPropertyChanged
{
    private ImageSource? _icon;
    private bool _iconLoaded;
    private string? _categoryText;

    public InstalledAppRow(InstalledApp app)
    {
        App = app;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public InstalledApp App { get; }
    public string Name => App.Name;
    public string AppId => App.AppId;

    /// <summary>줄 오른쪽에 보일 분류 이름들(예: "게임, 유틸리티"). 없으면 null(표시하지 않음).</summary>
    public string? CategoryText
    {
        get => _categoryText;
        set => Set(ref _categoryText, value, nameof(CategoryText));
    }

    public ImageSource? Icon
    {
        get
        {
            if (!_iconLoaded)
            {
                _icon = ShellIconReader.Read(App.LaunchLink, 32);
                _iconLoaded = true;
            }
            return _icon;
        }
    }

    /// <summary>분류 이름 목록을 줄에 보일 글자로 바꾼다. 비었으면 null.</summary>
    public static string? JoinCategories(IEnumerable<string> categories)
    {
        var text = string.Join(", ", categories);
        return text.Length == 0 ? null : text;
    }

    private void Set<T>(ref T field, T value, string name)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

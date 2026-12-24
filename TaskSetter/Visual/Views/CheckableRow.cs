using System.ComponentModel;

namespace TaskSetter.Visual.Views;

/// <summary>여러 개를 고를 수 있는 목록의 한 줄. 체크는 검색·필터로 줄이 가려져도 유지된다.</summary>
public abstract class CheckableRow : INotifyPropertyChanged
{
    private bool _isChecked;

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool IsChecked
    {
        get => _isChecked;
        set => Set(ref _isChecked, value, nameof(IsChecked));
    }

    protected void Set<T>(ref T field, T value, string name)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

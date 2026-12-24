using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace TaskSetter.Visual.Views;

/// <summary>
/// 목록(ListBox)의 줄을 체크로 여러 개 고르게 한다. 두 프로그램 선택 창이 함께 쓴다.
/// <list type="bullet">
/// <item>줄 클릭·Space: 그 줄의 체크를 켜고 끈다.</item>
/// <item>Shift+클릭: 마지막에 누른 줄부터 이 줄까지를 마지막에 누른 줄과 같은 상태로 맞춘다.</item>
/// <item>더블 클릭: 그 줄까지 체크하고 바로 선택을 끝낸다(체크 칸 위에서는 끝내지 않는다).</item>
/// </list>
/// </summary>
public class RowChecker
{
    /// <summary>줄 왼쪽에서 체크 칸이 차지하는 너비.</summary>
    private const double CheckAreaWidth = 34;

    private readonly ListBox _list;
    private readonly Action _changed;
    private readonly Action _accept;
    private CheckableRow? _anchor;

    /// <param name="list">줄이 CheckableRow인 목록.</param>
    /// <param name="changed">체크가 바뀌면 부른다.</param>
    /// <param name="accept">더블 클릭으로 선택을 끝낼 때 부른다.</param>
    public RowChecker(ListBox list, Action changed, Action accept)
    {
        _list = list;
        _changed = changed;
        _accept = accept;
        list.PreviewMouseLeftButtonDown += OnMouseDown;
        list.PreviewKeyDown += OnKeyDown;
    }

    private void OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (ItemAt(e.OriginalSource) is not { DataContext: CheckableRow row } item)
            return;

        if (e.ClickCount == 2 && e.GetPosition(item).X > CheckAreaWidth)
        {
            row.IsChecked = true;
            _accept();
            e.Handled = true;
            return;
        }
        Click(row, Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));
    }

    /// <summary>줄을 눌렀을 때의 동작.</summary>
    public void Click(CheckableRow row, bool shift)
    {
        var from = shift && _anchor != null ? _list.Items.IndexOf(_anchor) : -1;
        if (from >= 0)
        {
            var to = _list.Items.IndexOf(row);
            for (var i = Math.Min(from, to); i <= Math.Max(from, to); i++)
                ((CheckableRow)_list.Items[i]).IsChecked = _anchor!.IsChecked;
        }
        else
        {
            row.IsChecked = !row.IsChecked;
        }
        _anchor = row;
        _changed();
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Space || _list.SelectedItem is not CheckableRow row)
            return;
        Click(row, false);
        e.Handled = true;
    }

    private static ListBoxItem? ItemAt(object source)
    {
        var element = source as DependencyObject;
        while (element is not null and not ListBoxItem)
            element = element is System.Windows.Media.Visual ? System.Windows.Media.VisualTreeHelper.GetParent(element) : LogicalTreeHelper.GetParent(element);
        return element as ListBoxItem;
    }
}

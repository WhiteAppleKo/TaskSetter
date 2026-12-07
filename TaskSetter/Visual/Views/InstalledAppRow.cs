using System.Windows.Media;
using TaskSetter.Logic.QuickUI;

namespace TaskSetter.Visual.Views;

/// <summary>
/// 프로그램 선택 목록 한 줄. 아이콘은 화면에 보일 때 처음 읽는다(목록이 길어도 창이 바로 뜨도록).
/// </summary>
public class InstalledAppRow
{
    private ImageSource? _icon;
    private bool _iconLoaded;

    public InstalledAppRow(InstalledApp app)
    {
        App = app;
    }

    public InstalledApp App { get; }
    public string Name => App.Name;
    public string AppId => App.AppId;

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
}

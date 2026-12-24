using System.Windows;
using Microsoft.Win32;
using TaskSetter.Data.Definitions;
using TaskSetter.Logic.QuickUI;
using TaskSetter.Visual.Views;

namespace TaskSetter.Visual.Dialogs;

/// <summary>
/// IFileSelector의 WPF 구현. Windows 기본 파일·폴더 선택 창과 설치된 앱·실행 중인 프로그램 선택 창을 띄운다.
/// </summary>
public class WpfFileSelector : IFileSelector
{
    private readonly IInstalledAppProvider _appProvider;
    private readonly IProgramCategories _categories;

    public WpfFileSelector(IInstalledAppProvider appProvider, IProgramCategories categories)
    {
        _appProvider = appProvider;
        _categories = categories;
    }

    private const string ImageFilter =
        "이미지 파일|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.ico|모든 파일|*.*";

    private const string ShortcutFilter =
        "모든 파일|*.*|프로그램·바로가기|*.exe;*.lnk;*.bat;*.cmd;*.url";

    public string? SelectImageFile()
    {
        var dialog = new OpenFileDialog
        {
            Title = "아이콘 이미지 선택",
            Filter = ImageFilter,
            CheckFileExists = true,
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? SelectFile()
    {
        var dialog = new OpenFileDialog
        {
            Title = "실행할 파일 선택",
            Filter = ShortcutFilter,
            CheckFileExists = true,
            // .lnk 바로가기를 골랐을 때 원본 대상이 아니라 바로가기 파일 자체를 저장한다.
            DereferenceLinks = false,
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? SelectFolder()
    {
        var dialog = new OpenFolderDialog
        {
            Title = "열 폴더 선택",
        };
        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }

    public InstalledApp? SelectInstalledApp() => InstalledAppPickerWindow.Show(ActiveWindow, _appProvider, _categories);

    public IReadOnlyList<InstalledApp> SelectInstalledApps() =>
        InstalledAppPickerWindow.ShowMultiple(ActiveWindow, _appProvider, _categories);

    public IReadOnlyList<ProgramData> SelectRunningPrograms() =>
        RunningProgramPickerWindow.Show(ActiveWindow, new RunningProgramProvider(_appProvider));

    private static Window? ActiveWindow => Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive);
}

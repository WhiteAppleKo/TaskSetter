using TaskSetter.Data.Definitions;
using TaskSetter.Data.Storage;
using TaskSetter.Logic.Mode;
using TaskSetter.Logic.QuickUI;

namespace TaskSetter.Logic.Storage;

/// <summary>
/// ISettingsSaver 구현. 저장할 내용을 저장한 때의 내용과 비교해 바뀐 것이 있는지 판단한다
/// (그래서 고쳤다가 원래대로 돌려 놓으면 바뀐 것이 없다고 본다).
/// </summary>
public class SettingsSaver : ISettingsSaver
{
    private readonly IAppDataStorage _storage;
    private readonly IModeSwitcher _modes;
    private readonly IGlobalHotkey _hotkey;
    private readonly ILayoutSettings _layout;
    private readonly WarningData _warning;
    private readonly IProgramCategories _categories;
    private string _saved;

    /// <summary>만든 시점의 설정(불러온 설정)을 저장된 상태로 본다.</summary>
    public SettingsSaver(IAppDataStorage storage, IModeSwitcher modes, IGlobalHotkey hotkey, ILayoutSettings layout,
        WarningData warning, IProgramCategories categories)
    {
        _warning = warning;
        _categories = categories;
        _storage = storage;
        _modes = modes;
        _hotkey = hotkey;
        _layout = layout;
        _saved = _storage.Describe(Current);
    }

    public string FolderPath => _storage.RootPath;

    public bool HasUnsavedChanges => _storage.Describe(Current) != _saved;

    public bool Save()
    {
        var data = Current;
        if (!_storage.Save(data))
            return false;

        _saved = _storage.Describe(data);
        return true;
    }

    private AppData Current => new(_modes.Modes, _modes.Current, _hotkey.Hotkey, _layout.Layout, _warning, _categories.Data);
}

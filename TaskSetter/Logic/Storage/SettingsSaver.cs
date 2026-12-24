using TaskSetter.Data.Definitions;
using TaskSetter.Data.Storage;
using TaskSetter.Logic.Mode;

namespace TaskSetter.Logic.Storage;

/// <summary>
/// ISettingsSaver 구현. 저장할 내용을 저장한 때의 내용과 비교해 바뀐 것이 있는지 판단한다
/// (그래서 고쳤다가 원래대로 돌려 놓으면 바뀐 것이 없다고 본다).
/// </summary>
public class SettingsSaver : ISettingsSaver
{
    private readonly IAppDataStorage _storage;
    private readonly IModeSwitcher _modes;
    private readonly AppSettingData _settings;
    private string _saved;

    /// <summary>만든 시점의 설정(불러온 설정)을 저장된 상태로 본다.</summary>
    public SettingsSaver(IAppDataStorage storage, IModeSwitcher modes, AppSettingData settings)
    {
        _storage = storage;
        _modes = modes;
        _settings = settings;
        _saved = _storage.Describe(Current);

        // 모드를 바꾸면 저장 버튼 없이 마지막 모드만 기억한다(다시 켜면 그 모드로 시작한다).
        _modes.CurrentChanged += mode => _storage.SaveCurrentMode(mode.Name, _modes.Modes.ToList().IndexOf(mode));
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

    private AppData Current => new(_modes.Modes, _modes.Current, _settings);
}

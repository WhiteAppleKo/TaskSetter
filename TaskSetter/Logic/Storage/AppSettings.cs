using TaskSetter.Data.Definitions;
using TaskSetter.Data.Storage;

namespace TaskSetter.Logic.Storage;

/// <summary>IAppSettings 구현. 만들 때 저장된 설정을 읽는다.</summary>
public class AppSettings : IAppSettings
{
    private readonly IAppDataStorage _storage;

    public AppSettings(IAppDataStorage storage)
    {
        _storage = storage;
        Data = storage.LoadSettings();
    }

    public AppSettingData Data { get; }

    public bool SetHideToTray(bool hide)
    {
        Data.HideToTray = hide;
        return _storage.SaveAppSetting(Data);
    }
}

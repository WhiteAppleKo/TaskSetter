namespace TaskSetter.Logic.QuickUI;

/// <summary>
/// TaskSetter 설정 창을 여는 접점. Quick UI 팝업의 톱니 버튼은 이 인터페이스로만 설정 창을 연다.
/// </summary>
public interface ISettingsOpener
{
    /// <summary>
    /// 설정 창을 화면 맨 앞에 보여 준다. 최소화되어 있거나 숨겨져 있으면 다시 띄운다.
    /// </summary>
    void OpenSettings();
}

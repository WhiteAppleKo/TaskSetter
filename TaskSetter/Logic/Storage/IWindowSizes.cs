using System.Windows;

namespace TaskSetter.Logic.Storage;

/// <summary>
/// 크기를 바꿀 수 있는 창의 마지막 크기를 기억한다. 창을 닫을 때 바로 파일에 저장한다
/// (설정 저장 버튼과 상관없다).
/// </summary>
public interface IWindowSizes
{
    /// <param name="window">창 이름(예: "Settings").</param>
    /// <returns>마지막 크기. 기억한 것이 없으면 null(창의 기본 크기로 연다).</returns>
    Size? SizeOf(string window);

    /// <summary>창의 마지막 크기를 기억하고 저장한다. 크기가 그대로면 저장하지 않는다.</summary>
    /// <returns>저장했거나 바뀐 것이 없으면 true. 크기가 올바르지 않거나 저장에 실패하면 false.</returns>
    bool Remember(string window, Size size);
}

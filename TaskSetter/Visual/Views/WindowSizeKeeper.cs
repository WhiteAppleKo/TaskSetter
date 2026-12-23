using System.Windows;
using TaskSetter.Data.Storage;
using TaskSetter.Logic.Storage;

namespace TaskSetter.Visual.Views;

/// <summary>
/// 크기를 바꿀 수 있는 창에 붙여, 지난번 크기로 열고 닫거나 숨길 때 크기를 저장한다(IWindowSizes).
/// 위치는 기억하지 않는다(창마다 정한 대로 가운데에 연다). 최대화한 채 닫으면 최대화 전 크기를 기억한다.
/// </summary>
public static class WindowSizeKeeper
{
    private static IWindowSizes? _sizes;

    /// <summary>모든 창이 함께 쓰는 창 크기 기억. 처음 쓸 때 저장 파일을 읽는다.</summary>
    private static IWindowSizes Sizes => _sizes ??= new WindowSizes(new JsonWindowSizeStorage());

    /// <summary>다른 저장소를 쓰게 한다(테스트용). 창을 만들기 전에 부른다.</summary>
    public static void Use(IWindowSizes sizes) => _sizes = sizes;

    /// <summary>창을 띄우기 전(생성자)에 부른다. 지난번 크기가 있으면 그 크기로 바꾼다.</summary>
    /// <param name="name">저장할 때 쓰는 창 이름. 창마다 달라야 한다.</param>
    public static void Attach(Window window, string name)
    {
        if (Sizes.SizeOf(name) is { } saved)
        {
            // 화면(작업 영역)보다 크면 화면에 맞춘다. 최소 크기보다 작게는 열지 않는다.
            var area = SystemParameters.WorkArea;
            window.Width = Fit(saved.Width, window.MinWidth, area.Width);
            window.Height = Fit(saved.Height, window.MinHeight, area.Height);
        }

        var last = new Size(window.Width, window.Height);
        window.SizeChanged += (_, _) =>
        {
            // 최대화·최소화된 크기는 기억하지 않는다.
            if (window.WindowState == WindowState.Normal)
                last = new Size(window.ActualWidth, window.ActualHeight);
        };
        window.Closed += (_, _) => Sizes.Remember(name, last);
        // 설정 창처럼 닫지 않고 숨기는 창도 숨길 때 저장한다.
        window.IsVisibleChanged += (_, _) =>
        {
            if (!window.IsVisible)
                Sizes.Remember(name, last);
        };
    }

    private static double Fit(double length, double min, double max) => Math.Max(min, Math.Min(length, max));
}

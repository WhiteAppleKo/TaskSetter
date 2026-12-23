using System.Windows;

namespace TaskSetter.Visual.Views;

/// <summary>
/// 트레이로 숨기기가 꺼져 있을 때 설정 창의 X를 누르면 띄우는 종료 확인 창. 고른 것만 돌려주고, 실제 동작은 설정 창이 한다.
/// </summary>
public partial class ExitConfirmWindow : Window
{
    /// <summary>유저가 고른 것. 창을 X나 Esc로 닫으면 Cancel이다.</summary>
    public enum Answer
    {
        Cancel,
        Exit,
        HideToTray,
    }

    private Answer _answer = Answer.Cancel;

    private ExitConfirmWindow()
    {
        InitializeComponent();
    }

    /// <summary>종료할지 묻고, 고를 때까지 기다린다.</summary>
    public static Answer Ask(Window owner)
    {
        var window = new ExitConfirmWindow { Owner = owner };
        window.ShowDialog();
        return window._answer;
    }

    private void OnExit(object sender, RoutedEventArgs e) => CloseWith(Answer.Exit);

    private void OnTray(object sender, RoutedEventArgs e) => CloseWith(Answer.HideToTray);

    private void CloseWith(Answer answer)
    {
        _answer = answer;
        Close();
    }
}

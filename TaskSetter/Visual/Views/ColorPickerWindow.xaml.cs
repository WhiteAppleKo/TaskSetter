using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace TaskSetter.Visual.Views;

/// <summary>
/// FUI 컬러 피커. 색조 막대 + 채도·밝기 사각형 + HEX 입력.
/// 색을 바꿀 때마다 onPreview로 알려 화면에 바로 미리 보이게 하고,
/// 취소하면 처음 색으로 다시 알려 되돌린다.
/// </summary>
public partial class ColorPickerWindow : Window
{
    private readonly Color _initial;
    private readonly Action<Color> _onPreview;

    // HSV: 색조 0~360, 채도·밝기 0~1
    private double _hue, _saturation, _value;
    private bool _applied;
    private bool _updatingHex;

    private ColorPickerWindow(string title, Color initial, Action<Color> onPreview)
    {
        InitializeComponent();

        Title = title;
        _initial = initial;
        _onPreview = onPreview;
        OldFill.Color = initial;
        (_hue, _saturation, _value) = ToHsv(initial);

        Loaded += (_, _) => Refresh(notify: false);
        Closed += (_, _) =>
        {
            if (!_applied)
                _onPreview(_initial);
        };
    }

    /// <summary>컬러 피커를 띄운다.</summary>
    /// <param name="onPreview">색이 바뀔 때마다 불린다. 취소하면 처음 색으로 한 번 더 불린다.</param>
    /// <returns>적용한 색. 취소하면 null.</returns>
    public static Color? Show(Window owner, string title, Color initial, Action<Color> onPreview)
    {
        var window = new ColorPickerWindow(title, initial, onPreview) { Owner = owner };
        window.ShowDialog();
        return window._applied ? window.Current : null;
    }

    private Color Current => FromHsv(_hue, _saturation, _value);

    // ── 마우스 ────────────────────────────────

    private void OnSvDown(object sender, MouseButtonEventArgs e)
    {
        SvArea.CaptureMouse();
        PickSv(e.GetPosition(SvArea));
    }

    private void OnSvMove(object sender, MouseEventArgs e)
    {
        if (SvArea.IsMouseCaptured)
            PickSv(e.GetPosition(SvArea));
    }

    private void OnHueDown(object sender, MouseButtonEventArgs e)
    {
        HueArea.CaptureMouse();
        PickHue(e.GetPosition(HueArea));
    }

    private void OnHueMove(object sender, MouseEventArgs e)
    {
        if (HueArea.IsMouseCaptured)
            PickHue(e.GetPosition(HueArea));
    }

    private void OnDragUp(object sender, MouseButtonEventArgs e) => ((UIElement)sender).ReleaseMouseCapture();

    private void PickSv(Point p)
    {
        _saturation = Math.Clamp(p.X / SvArea.ActualWidth, 0, 1);
        _value = 1 - Math.Clamp(p.Y / SvArea.ActualHeight, 0, 1);
        Refresh();
    }

    private void PickHue(Point p)
    {
        _hue = Math.Clamp(p.Y / HueArea.ActualHeight, 0, 1) * 360;
        Refresh();
    }

    // ── HEX 입력 ──────────────────────────────

    private void OnHexChanged(object sender, TextChangedEventArgs e)
    {
        if (_updatingHex)
            return;

        var text = HexBox.Text.Trim();
        if (!text.StartsWith('#'))
            text = "#" + text;
        if (text.Length != 7)
            return;

        try
        {
            var color = (Color)ColorConverter.ConvertFromString(text);
            (_hue, _saturation, _value) = ToHsv(color);
            Refresh(updateHex: false);
        }
        catch (FormatException)
        {
            // 입력 중인 값은 무시한다.
        }
    }

    // ── 표시 ──────────────────────────────────

    private void Refresh(bool notify = true, bool updateHex = true)
    {
        var color = Current;

        HueFill.Color = FromHsv(_hue, 1, 1);
        NewFill.Color = color;
        Canvas.SetLeft(SvMarker, _saturation * SvArea.ActualWidth - SvMarker.Width / 2);
        Canvas.SetTop(SvMarker, (1 - _value) * SvArea.ActualHeight - SvMarker.Height / 2);
        Canvas.SetTop(HueMarker, _hue / 360 * HueArea.ActualHeight - HueMarker.Height / 2);
        RgbText.Text = $"R {color.R}  G {color.G}  B {color.B}";

        if (updateHex)
        {
            _updatingHex = true;
            HexBox.Text = $"#{color.R:X2}{color.G:X2}{color.B:X2}";
            _updatingHex = false;
        }

        if (notify)
            _onPreview(color);
    }

    private void OnApply(object sender, RoutedEventArgs e)
    {
        _applied = true;
        _onPreview(Current);
        Close();
    }

    // ── HSV 변환 ──────────────────────────────

    private static (double h, double s, double v) ToHsv(Color c)
    {
        double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0;
        var max = Math.Max(r, Math.Max(g, b));
        var min = Math.Min(r, Math.Min(g, b));
        var delta = max - min;

        double h = 0;
        if (delta > 0)
        {
            if (max == r) h = 60 * (((g - b) / delta) % 6);
            else if (max == g) h = 60 * ((b - r) / delta + 2);
            else h = 60 * ((r - g) / delta + 4);
        }
        if (h < 0) h += 360;

        return (h, max == 0 ? 0 : delta / max, max);
    }

    private static Color FromHsv(double h, double s, double v)
    {
        h = h % 360;
        var c = v * s;
        var x = c * (1 - Math.Abs(h / 60 % 2 - 1));
        var m = v - c;
        var (r, g, b) = h switch
        {
            < 60 => (c, x, 0d),
            < 120 => (x, c, 0d),
            < 180 => (0d, c, x),
            < 240 => (0d, x, c),
            < 300 => (x, 0d, c),
            _ => (c, 0d, x),
        };
        return Color.FromRgb(
            (byte)Math.Round((r + m) * 255),
            (byte)Math.Round((g + m) * 255),
            (byte)Math.Round((b + m) * 255));
    }
}

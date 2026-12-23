using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using TaskSetter.Logic.Theme;

namespace TaskSetter.Visual.Styles;

/// <summary>
/// 계산된 색을 앱 리소스(FuiTheme.xaml의 Fui.* 키)에 새 객체로 넣는다.
/// 화면은 이 키들을 DynamicResource로 참조하므로 열려 있는 창에도 바로 반영된다.
/// </summary>
public class ThemeResourceApplier : IThemeApplier
{
    public void Apply(ThemePalette p)
    {
        var r = Application.Current.Resources;

        r["Fui.NeonColor"] = p.Neon;
        r["Fui.NeonTextColor"] = p.NeonText;
        r["Fui.OnNeonColor"] = p.OnNeon;
        r["Fui.NeonSoftColor"] = p.NeonSoft;
        r["Fui.NeonDimColor"] = p.NeonDim;
        r["Fui.NeonFaintColor"] = p.NeonFaint;
        r["Fui.BackgroundColor"] = p.Background;
        r["Fui.BackgroundSolidColor"] = p.BackgroundSolid;
        r["Fui.PanelColor"] = p.Panel;
        r["Fui.TextColor"] = p.Text;
        r["Fui.TextDimColor"] = p.TextDim;
        r["Fui.WarningColor"] = p.Warning;

        r["Fui.Neon"] = Brush(p.Neon);
        r["Fui.NeonText"] = Brush(p.NeonText);
        r["Fui.OnNeon"] = Brush(p.OnNeon);
        r["Fui.NeonSoft"] = Brush(p.NeonSoft);
        r["Fui.NeonDim"] = Brush(p.NeonDim);
        r["Fui.NeonFaint"] = Brush(p.NeonFaint);
        r["Fui.Background"] = Brush(p.Background);
        r["Fui.BackgroundSolid"] = Brush(p.BackgroundSolid);
        r["Fui.Panel"] = Brush(p.Panel);
        r["Fui.Text"] = Brush(p.Text);
        r["Fui.TextDim"] = Brush(p.TextDim);
        r["Fui.Warning"] = Brush(p.Warning);
        r["Fui.HoverFill"] = Brush(p.Neon, 0.10);
        r["Fui.SelectFill"] = Brush(p.Neon, 0.18);

        r["Fui.Glow"] = Glow(p.Neon, 10, 0.9);
        r["Fui.GlowSoft"] = Glow(p.Neon, 6, 0.55);
        r["Fui.GridPattern"] = GridPattern(p.Neon);
        r["Fui.ScanLines"] = ScanLines(p.BackgroundSolid, p.Background.A / 255.0);
    }

    /// <summary>
    /// 가로 스캔라인. 어두운 배경에서는 진하게, 밝은 배경에서는 거의 보이지 않게 해서
    /// 밝은 테마가 회색으로 탁해지지 않도록 한다.
    /// </summary>
    private static DrawingBrush ScanLines(Color background, double backgroundOpacity)
    {
        var luminance = (0.2126 * background.R + 0.7152 * background.G + 0.0722 * background.B) / 255;
        // 배경이 투명할수록 스캔라인도 옅게 해서 투명한 부분이 검게 덮이지 않게 한다.
        var alpha = (byte)Math.Round(255 * (1 - 0.9 * luminance) * backgroundOpacity);
        var drawing = new GeometryDrawing(Brush(Color.FromArgb(alpha, 0, 0, 0)), null, Geometry.Parse("M0,0 H4 V1 H0 Z"));
        var brush = new DrawingBrush(drawing)
        {
            TileMode = TileMode.Tile,
            Viewport = new Rect(0, 0, 4, 4),
            ViewportUnits = BrushMappingMode.Absolute,
        };
        brush.Freeze();
        return brush;
    }

    private static SolidColorBrush Brush(Color color, double opacity = 1)
    {
        var brush = new SolidColorBrush(color) { Opacity = opacity };
        brush.Freeze();
        return brush;
    }

    private static DropShadowEffect Glow(Color color, double blur, double opacity)
    {
        var effect = new DropShadowEffect { Color = color, ShadowDepth = 0, BlurRadius = blur, Opacity = opacity };
        effect.Freeze();
        return effect;
    }

    private static DrawingBrush GridPattern(Color color)
    {
        var drawing = new GeometryDrawing(null, new Pen(Brush(color), 0.5), Geometry.Parse("M0,0 L24,0 M0,0 L0,24"));
        var brush = new DrawingBrush(drawing)
        {
            TileMode = TileMode.Tile,
            Viewport = new Rect(0, 0, 24, 24),
            ViewportUnits = BrushMappingMode.Absolute,
        };
        brush.Freeze();
        return brush;
    }
}

using System.Windows.Media;
using TaskSetter.Data.Definitions;

namespace TaskSetter.Logic.Theme;

/// <summary>
/// 화면에 쓰는 색 전체. ThemeData의 3색(네온·배경·경고)과 배경 투명도에서 나머지를 계산한다.
/// 글자 색은 사용자가 고르지 않는다. 네온 색감을 띠면서 배경과의 대비(WCAG)가
/// 기준 이상이 되도록 밝기를 자동으로 맞춘다.
/// 대비는 배경을 불투명하다고 보고 계산한다. 배경이 투명할수록 뒤 화면에 따라 덜 보일 수 있다.
/// </summary>
public record ThemePalette(
    Color Neon,
    Color NeonText,
    Color OnNeon,
    Color NeonSoft,
    Color NeonDim,
    Color NeonFaint,
    Color Background,
    Color BackgroundSolid,
    Color Panel,
    Color Text,
    Color TextDim,
    Color Warning)
{
    /// <summary>일반 글자가 배경과 가져야 할 대비.</summary>
    public const double TextContrast = 7.0;

    /// <summary>보조 글자·네온 글자·경고 글자가 배경과 가져야 할 대비.</summary>
    public const double MinContrast = 4.5;

    public static ThemePalette From(ThemeData theme)
    {
        var neon = Opaque(theme.NeonColor);
        var bg = Opaque(theme.BackgroundColor);
        var alpha = theme.BackgroundColor.A;

        // 배경이 어두우면 밝은 쪽(흰색), 밝으면 어두운 쪽(검은색)으로 글자를 민다.
        var far = Contrast(bg, Colors.White) >= Contrast(bg, Colors.Black) ? Colors.White : Colors.Black;

        var text = EnsureContrast(Mix(neon, far, 0.5), bg, far, TextContrast);
        var textDim = EnsureContrast(Mix(bg, text, 0.6), bg, far, MinContrast);

        return new ThemePalette(
            Neon: neon,
            NeonText: EnsureContrast(neon, bg, far, MinContrast),  // 네온색 글자(섹션 제목·숫자·선택 항목)
            OnNeon: TextOn(neon, bg),                               // 네온으로 채운 곳 위의 글자
            NeonSoft: Mix(neon, Colors.White, 0.5),                 // 밝은 테두리
            NeonDim: Mix(bg, neon, 0.42),                           // 기본 테두리
            NeonFaint: Mix(bg, neon, 0.15),                         // 아주 흐린 테두리·스크롤바 배경
            Background: WithAlpha(bg, alpha),                       // 창 배경(투명도 반영)
            BackgroundSolid: bg,                                    // 드롭다운 목록·툴팁 배경(항상 불투명)
            Panel: WithAlpha(Mix(bg, neon, 0.04), alpha),           // 패널·입력창 배경(투명도 반영)
            Text: text,                                             // 일반 글자
            TextDim: textDim,                                       // 보조 글자(안내 문구·번호 등)
            Warning: EnsureContrast(Opaque(theme.WarningColor), bg, far, MinContrast));
    }

    /// <summary>
    /// 두 색의 대비 비율(WCAG). 1(같은 밝기) ~ 21(흰색과 검은색).
    /// 일반 글자는 4.5 이상, 큰 글자·아이콘은 3 이상이면 읽기 좋다.
    /// </summary>
    public static double Contrast(Color a, Color b)
    {
        var la = Luminance(a);
        var lb = Luminance(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    /// <summary>
    /// 네온으로 채운 곳 위의 글자. 배경색이 네온과 충분히 대비되면 배경색을 써서 테마 색감을 유지하고,
    /// 아니면 흰색/검은색 중 대비가 큰 쪽을 쓴다.
    /// </summary>
    private static Color TextOn(Color neon, Color bg)
    {
        if (Contrast(neon, bg) >= MinContrast)
            return bg;
        return Contrast(neon, Colors.White) >= Contrast(neon, Colors.Black) ? Colors.White : Colors.Black;
    }

    /// <summary>color가 bg와 target 이상 대비되도록 far(흰색/검은색) 쪽으로 조금씩 민다.</summary>
    private static Color EnsureContrast(Color color, Color bg, Color far, double target)
    {
        for (var t = 0.0; t < 1.0; t += 0.05)
        {
            var c = Mix(color, far, t);
            if (Contrast(c, bg) >= target)
                return c;
        }

        return far;
    }

    /// <summary>상대 휘도(WCAG). 0(검은색) ~ 1(흰색).</summary>
    private static double Luminance(Color c)
    {
        static double Channel(byte value)
        {
            var v = value / 255.0;
            return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
    }

    private static Color Opaque(Color c) => Color.FromRgb(c.R, c.G, c.B);

    private static Color WithAlpha(Color c, byte alpha) => Color.FromArgb(alpha, c.R, c.G, c.B);

    /// <summary>a에서 b 쪽으로 t(0~1)만큼 섞은 색.</summary>
    private static Color Mix(Color a, Color b, double t) => Color.FromRgb(
        (byte)Math.Round(a.R + (b.R - a.R) * t),
        (byte)Math.Round(a.G + (b.G - a.G) * t),
        (byte)Math.Round(a.B + (b.B - a.B) * t));
}

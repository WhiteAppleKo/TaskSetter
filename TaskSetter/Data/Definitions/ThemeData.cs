using System.Windows.Media;

namespace TaskSetter.Data.Definitions;

/// <summary>
/// 테마. Quick UI와 설정 창의 색상을 정한다. ThemeData를 바꾸는 것만으로 전체 색이 바뀐다.
/// 이름을 붙여 여러 개 저장해 두고 그중 하나를 골라 쓴다.
/// 사용자가 고르는 색은 3개(네온·배경·경고)와 배경 투명도이고,
/// 글자 색·테두리·패널 등은 네온과 배경에서 자동으로 계산한다(글자는 배경과 대비가 나도록 맞춘다).
/// (기획서의 클릭·팝업·팝다운 사운드는 아직 없다.)
/// </summary>
public class ThemeData
{
    public E_Data DataType { get; } = E_Data.E_ThemeData;

    /// <summary>기본 테마의 이름.</summary>
    public const string DefaultName = "기본";

    /// <summary>테마 이름. 설정 창의 테마 드롭다운에 표시되고, 테마끼리 겹치지 않는다.</summary>
    public string Name { get; set; } = DefaultName;

    /// <summary>메인 네온 색. 테두리·강조·선택 표시에 쓰이고, 글자 색의 색감도 여기서 나온다.</summary>
    public Color NeonColor { get; set; } = Color.FromRgb(0x00, 0xF0, 0xFF);

    /// <summary>배경 색. 알파 값이 창 배경의 불투명도다(255 = 불투명).</summary>
    public Color BackgroundColor { get; set; } = Color.FromRgb(0x03, 0x08, 0x0A);

    /// <summary>경고 색. 오류 문구·닫기 버튼 등에 쓰인다.</summary>
    public Color WarningColor { get; set; } = Color.FromRgb(0xFF, 0x3B, 0x5C);
}
